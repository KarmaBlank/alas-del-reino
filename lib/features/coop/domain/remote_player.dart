import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_state.dart';
import '../../mount/domain/bird.dart';
import '../../mount/domain/bird_genome.dart';
import '../../mount/domain/ride.dart';
import 'player_snapshot.dart';

/// Otro jugador de la sala, visto desde aquí (`coop.md` §6).
///
/// Guarda los últimos estados que llegaron y dibuja **100 ms atrás**,
/// entre dos de ellos, igual que el dibujo local entre pasos de física.
/// Si falta un paquete, sigue la última velocidad como mucho 150 ms y
/// luego espera. Si el otro salta lejos (lag), se desliza en 0,3 s.
class RemotePlayer {
  RemotePlayer({required this.id, required this.name, required int birdSeed})
      : _birdSeed = birdSeed,
        genome = BirdGenome.fromSeed(birdSeed) {
    view = _blank();
  }

  final int id;
  String name;

  int _birdSeed;
  int get birdSeed => _birdSeed;
  BirdGenome genome;

  /// Cambió de ave: lo que se dibuja usa la nueva desde ya.
  void setBird(int seed) {
    if (seed == _birdSeed) return;
    _birdSeed = seed;
    genome = BirdGenome.fromSeed(seed);
    view.bird.genome = genome;
    for (final s in _buffer) {
      s.state.bird.genome = genome;
    }
  }

  /// Lo que lleva puesto (`combate.md` §18.34, mensaje `f7equipo`):
  /// armadura y complemento (null: nada).
  String? armor, trinket;

  /// Ida y vuelta con este jugador, en ms (solo si es conexión directa).
  double? pingMs;

  /// Retraso con el que se dibuja.
  static const delay = 0.1;

  /// Cuánto se sigue la última velocidad sin datos nuevos.
  static const maxExtrapolation = 0.15;

  /// Un salto mayor que esto entre estados seguidos se desliza en vez de
  /// teletransportar.
  static const jumpDistance = 30.0;
  static const glideTime = 0.3;

  final List<_Stamped> _buffer = [];
  final List<_Stamped> _spare = [];
  static const _capacity = 32;

  /// Diferencia estimada entre su reloj y el nuestro (suyo − nuestro).
  double? _offset;
  double? _renderTime;
  int _lastSeq = -1;

  /// Lo que se dibuja este cuadro (tras [update]).
  late final RideState view;

  /// Si ya llegó al menos un estado (antes no se dibuja).
  bool get hasState => _buffer.isNotEmpty;

  // Deslizamiento tras un salto grande.
  final Vector3 _glideFrom = Vector3.zero();
  double _glideLeft = 0;
  final Vector3 _lastShown = Vector3.zero();
  bool _shownOnce = false;

  RideState _blank() => RideState(
        rider: FlightState(
            position: Vector3(0, 1, 0), forward: Vector3(1, 0, 0)),
        bird: BirdState(
          genome: genome,
          body: FlightState(
              position: Vector3(0, 1, 0), forward: Vector3(1, 0, 0)),
        ),
      );

  /// Llegó un estado a la hora local [now] (segundos).
  void receive(Uint8List bytes, double now) {
    final slot = _spare.isNotEmpty ? _spare.removeLast() : _Stamped(_blank());
    final meta = PlayerSnapshot.decode(bytes, slot.state);
    if (meta == null) {
      _spare.add(slot);
      return;
    }
    // Viejo o repetido (el canal no garantiza orden): se descarta, salvo
    // que el otro haya reiniciado la cuenta.
    if (meta.seq <= _lastSeq && _lastSeq - meta.seq < 1000) {
      _spare.add(slot);
      return;
    }
    _lastSeq = meta.seq;
    slot
      ..time = meta.time
      ..state.bird.genome = genome;
    // El reloj: lo que menos tardó en llegar es la mejor estimación; si
    // el camino se vuelve más lento, se adapta despacio.
    final sample = meta.time - now;
    final offset = _offset;
    _offset = offset == null || sample > offset
        ? sample
        : offset + (sample - offset) * 0.02;
    var i = _buffer.length;
    while (i > 0 && _buffer[i - 1].time > slot.time) {
      i--;
    }
    _buffer.insert(i, slot);
    while (_buffer.length > _capacity) {
      _spare.add(_buffer.removeAt(0));
    }
  }

  /// Calcula [view] para la hora local [now]; [dt] es el tiempo del cuadro.
  void update(double now, double dt) {
    final offset = _offset;
    if (_buffer.isEmpty || offset == null) return;
    // Reloj de dibujo: avanza con el cuadro y se acerca suave a donde
    // debería ir; si la estimación del reloj del otro cambia de golpe
    // (llegó un paquete más rápido), no salta.
    final want = now + offset - delay;
    final clock = _renderTime;
    if (clock == null || (want - clock).abs() > 0.5) {
      _renderTime = want;
    } else {
      _renderTime = clock + dt + (want - clock - dt) * (2 * dt).clamp(0.0, 1.0);
    }
    final t = _renderTime!;
    // Los dos estados que rodean a t.
    var b = 0;
    while (b < _buffer.length && _buffer[b].time < t) {
      b++;
    }
    if (b == 0) {
      view.setFrom(_buffer.first.state);
    } else if (b == _buffer.length) {
      final last = _buffer.last;
      view.setFrom(last.state);
      final over = (t - last.time).clamp(0.0, maxExtrapolation);
      _extrapolate(view.rider, over);
      _extrapolate(view.bird.body, over);
    } else {
      final a = _buffer[b - 1], c = _buffer[b];
      final span = c.time - a.time;
      view.setLerp(a.state, c.state, span > 1e-6 ? (t - a.time) / span : 1);
      // Lo que ya pasó no hace falta (se deja uno de margen).
      while (b > 2) {
        _spare.add(_buffer.removeAt(0));
        b--;
      }
    }
    view.bird.genome = genome;
    _glide(dt);
  }

  void _extrapolate(FlightState f, double seconds) {
    if (seconds <= 0) return;
    f.position.addScaled(f.velocity, seconds);
  }

  /// Un salto grande (lag, reaparecer) se desliza en [glideTime].
  void _glide(double dt) {
    final active = view.active;
    final target = view.mounted ? view.bird.body.position : view.rider.position;
    if (!_shownOnce) {
      _shownOnce = true;
      _lastShown.setFrom(target);
      return;
    }
    if (_lastShown.distanceTo(target) > jumpDistance && _glideLeft <= 0) {
      _glideFrom.setFrom(_lastShown);
      _glideLeft = glideTime;
    }
    if (_glideLeft > 0) {
      _glideLeft -= dt;
      final k = (1 - (_glideLeft / glideTime)).clamp(0.0, 1.0);
      final ease = k * k * (3 - 2 * k);
      final shown = _glideFrom + (target - _glideFrom) * ease;
      final shift = shown - target;
      view.rider.position.add(shift);
      view.bird.body.position.add(shift);
      _lastShown.setFrom(shown);
    } else {
      _lastShown.setFrom(active == view.bird.body
          ? view.bird.body.position
          : view.rider.position);
    }
  }
}

class _Stamped {
  _Stamped(this.state);
  final RideState state;
  double time = 0;
}
