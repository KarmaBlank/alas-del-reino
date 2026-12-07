import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'weather_field.dart';

/// Un rayo: dónde cae ([ground], al nivel del mar bajo su celda), cuándo
/// ([time], reloj del mundo) y su azar ([seed], para el dibujo).
class LightningStrike {
  const LightningStrike({
    required this.ground,
    required this.time,
    required this.seed,
    this.warning = false,
  });

  final Vector3 ground;
  final double time;
  final int seed;

  /// Un rayo de aviso (solo lo ve este jugador; `StormHazard`).
  final bool warning;

  @override
  bool operator ==(Object other) =>
      other is LightningStrike && other.seed == seed && other.time == time;

  @override
  int get hashCode => Object.hash(seed, time);
}

/// Los rayos de las tormentas (`clima.md` §4, §10.4). Deterministas: salen
/// de (semilla, tiempo, lugar) como el resto del clima, así en coop todos
/// ven el mismo rayo en el mismo lugar sin mandarlo por la red.
///
/// El mundo se parte en celdas de [cell] u y el tiempo en turnos de [slot]
/// s. En cada turno, cada celda tira un dado: cae un rayo con
/// probabilidad [rate] × (qué tan de tormenta está ahí).
class LightningField {
  LightningField(this.intensityAt,
      {this.cell = 800, this.slot = 2, this.rate = 0.008});

  /// La intensidad del clima en un lugar y momento (la de
  /// `WeatherState.intensityAt`, con el clima forzado si hay).
  final double Function(Vector3 p, double t) intensityAt;
  final double cell, slot, rate;

  /// Hasta dónde se buscan rayos (u): más lejos el destello ya no se ve.
  static const reach = 2800.0;

  /// Rapidez del trueno (u/s). El sonido real (~69 u/s con 5 m/u) haría
  /// esperar 40 s el trueno de un rayo lejano: se acorta para que se sienta
  /// que es de ese rayo.
  static const soundSpeed = 150.0;

  /// Cuánto dura el destello (s).
  static const flashTime = 0.55;

  /// Los rayos del turno [n] cerca de [viewer], sobre la esfera de radio
  /// [seaRadius].
  List<LightningStrike> strikesInSlot(int n, Vector3 viewer, double seaRadius) {
    final out = <LightningStrike>[];
    final up = viewer.normalized();
    final c = viewer / cell;
    final cx = c.x.floor(), cy = c.y.floor(), cz = c.z.floor();
    final span = (reach / cell).ceil();
    for (var x = cx - span; x <= cx + span; x++) {
      for (var y = cy - span; y <= cy + span; y++) {
        for (var z = cz - span; z <= cz + span; z++) {
          // Solo las celdas que cortan la superficie del planeta.
          final center = Vector3((x + 0.5) * cell, (y + 0.5) * cell,
              (z + 0.5) * cell);
          if ((center.length - seaRadius).abs() > cell * 0.5) continue;
          // Y solo las de este lado (el planeta tapa el resto).
          if (center.normalized().dot(up) < 0.9) continue;
          final roll = _hash(x, y, z, n);
          if (roll > rate) continue;
          final t = (n + _hash(x, y, z, n + 977)) * slot;
          final storm =
              _smooth(WeatherField.stormFrom, 0.95, intensityAt(center, t));
          if (roll > rate * storm) continue;
          // Un punto al azar dentro de la celda, llevado al nivel del mar.
          final p = center +
              Vector3(_hash(x, y, z, n + 11) - 0.5, _hash(x, y, z, n + 23) - 0.5,
                      _hash(x, y, z, n + 37) - 0.5) *
                  cell;
          if ((p - viewer).length > reach) continue;
          out.add(LightningStrike(
            ground: p.normalized() * seaRadius,
            time: t,
            seed: (_hash(x, y, z, n + 51) * 0x7fffffff).toInt(),
          ));
        }
      }
    }
    return out;
  }

  /// El turno de [t].
  int slotOf(double t) => (t / slot).floor();

  /// Cuánto alumbra el rayo [s] a quien está en [viewer] al tiempo [t]
  /// (0..1): dos o tres pulsos rápidos que se apagan; más tenue de lejos.
  static double flash(LightningStrike s, Vector3 viewer, double t) {
    final age = t - s.time;
    if (age < 0 || age > flashTime) return 0;
    final d = (s.ground - viewer).length;
    final near = 1 / (1 + (d / 700) * (d / 700));
    // Pulsos: fuerte, se apaga, vuelve más débil (como un rayo de verdad).
    final k = age / flashTime;
    final pulses = math.exp(-k * 5) *
        (0.55 + 0.45 * math.cos(k * math.pi * (5 + (s.seed % 3))).abs());
    return (near * pulses).clamp(0.0, 1.0);
  }

  /// Segundos que tarda en llegar el trueno de un rayo a [distance] u.
  static double thunderDelay(double distance) => distance / soundSpeed;

  /// Qué tan fuerte suena el trueno a [distance] u (0..1).
  static double thunderLoudness(double distance) =>
      1 / (1 + (distance / 900) * (distance / 900));

  static double _hash(int x, int y, int z, int s) {
    var h = (x * 374761393 + y * 668265263 + z * 2147483647 + s * 1274126177) &
        0xffffffff;
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff;
    h = (h ^ (h >> 16)) & 0xffffffff;
    return h / 4294967296.0;
  }

  static double _smooth(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}

/// Lo que pasa con el jugador en una tormenta (`clima.md` §9: tormentas
/// bonitas y con poco riesgo). En el suelo los rayos no hacen daño. Solo
/// quien vuela por encima de la base de las nubes en plena tormenta
/// recibe primero dos rayos de aviso cerca y, si sigue ahí, uno que le
/// pega. Es de cada jugador (en coop cada PC decide lo suyo).
class StormHazard {
  /// Segundos expuesto hasta el primer aviso, el segundo y el golpe.
  static const firstWarning = 6.0, secondWarning = 11.0, hitAt = 16.0;

  /// Daño del golpe (de 100): duele pero no mata con vida llena.
  static const damage = 35.0;

  /// Tormenta desde la que hay peligro.
  static const stormFrom = 0.75;

  double _exposed = 0;
  int _step = 0;

  /// Cuánto lleva expuesto (s).
  double get exposed => _exposed;

  /// Avanza [dt] s. [altitude] y [cloudBase] en u sobre el mar. Devuelve
  /// lo que pasó en este paso.
  StormEvent step(double dt,
      {required double altitude,
      required double cloudBase,
      required double storm}) {
    final risky = storm >= stormFrom && altitude > cloudBase - 5;
    if (!risky) {
      // Bajar o salir de la tormenta calma el peligro (el doble de rápido).
      _exposed = math.max(0, _exposed - 2 * dt);
      if (_exposed < firstWarning) _step = 0;
      return StormEvent.none;
    }
    _exposed += dt;
    if (_step == 0 && _exposed >= firstWarning) {
      _step = 1;
      return StormEvent.warning;
    }
    if (_step == 1 && _exposed >= secondWarning) {
      _step = 2;
      return StormEvent.warning;
    }
    if (_step == 2 && _exposed >= hitAt) {
      // Vuelve a empezar: otro golpe solo tras otros dos avisos.
      _step = 0;
      _exposed = 0;
      return StormEvent.hit;
    }
    return StormEvent.none;
  }
}

enum StormEvent { none, warning, hit }

/// Un trueno que acaba de llegar a los oídos del jugador (para el audio,
/// `clima.md` §10.4).
class ThunderCue {
  const ThunderCue({required this.loudness, required this.distance});

  /// 0..1 (cerca, un estallido; lejos, un retumbo bajo).
  final double loudness;

  /// A cuántas u cayó el rayo.
  final double distance;

  /// Cerca (< 400 u): estallido seco; lejos: retumbo.
  bool get close => distance < 400;
}

/// La agenda de rayos que ve un jugador: pide los de cada turno a
/// [LightningField], dice cuáles empiezan, cuánto alumbran ahora y qué
/// truenos llegan (con su retraso por la distancia).
class LightningSchedule {
  LightningSchedule(this.field, this.seaRadius);

  final LightningField field;
  final double seaRadius;

  int? _slot;
  final List<LightningStrike> _pending = [];
  final List<LightningStrike> _recent = [];
  final List<ThunderCue> _thunder = [];

  /// Avanza al tiempo [t] (el anterior era [prevT]) con el jugador en
  /// [viewer]. Devuelve los rayos que empezaron en este paso (para
  /// dibujarlos).
  List<LightningStrike> update(Vector3 viewer, double prevT, double t) {
    final n = field.slotOf(t);
    if (n != _slot) {
      _slot = n;
      // Los del turno que empieza (si se saltó el reloj, solo este).
      _pending
        ..removeWhere((s) => s.time < prevT)
        ..addAll(field.strikesInSlot(n, viewer, seaRadius));
    }
    final started = <LightningStrike>[];
    _pending.removeWhere((s) {
      if (s.time > t) return false;
      if (s.time > prevT - 0.5) started.add(s);
      return true;
    });
    _recent.addAll(started);
    // Truenos que llegan ahora.
    _recent.removeWhere((s) {
      final d = (s.ground - viewer).length;
      final arrive = s.time + LightningField.thunderDelay(d);
      if (arrive > t) return t - s.time > 40;
      if (arrive > prevT - 0.5) {
        _thunder.add(ThunderCue(
            loudness: LightningField.thunderLoudness(d), distance: d));
      }
      return true;
    });
    _flashing
      ..removeWhere((s) => t - s.time > LightningField.flashTime)
      ..addAll(started);
    return started;
  }

  final List<LightningStrike> _flashing = [];

  /// Un rayo que solo ve este jugador (aviso de `StormHazard`); también
  /// destella y truena.
  void addLocal(LightningStrike s) {
    _flashing.add(s);
    _recent.add(s);
  }

  /// Cuánto alumbran ahora los rayos (0..1).
  double flash(Vector3 viewer, double t) {
    var f = 0.0;
    for (final s in _flashing) {
      f = math.max(f, LightningField.flash(s, viewer, t));
    }
    return f;
  }

  /// Los truenos que llegaron desde la última vez (y los olvida).
  List<ThunderCue> takeThunder() {
    final out = List<ThunderCue>.of(_thunder);
    _thunder.clear();
    return out;
  }
}
