import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../combat/domain/gear_look.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/traveler_model.dart';
import '../../mount/presentation/bird_model.dart';
import '../domain/remote_player.dart';

/// Otro jugador dibujado (`coop.md` §6): el mismo viajero y la misma ave
/// que los nuestros, animados desde su estado.
///
/// Nada aparece de golpe: al entrar crece de 0 a 1 en [fadeTime] y al
/// irse se encoge; más allá de [farDistance] también se encoge (el
/// material no tiene transparencia, así que el fundido es de tamaño).
class RemoteAvatar {
  RemoteAvatar(this.scene, RemotePlayer player) : _seed = player.birdSeed {
    _travelerFrame.add(_traveler.root);
    _bird = BirdModel(player.genome);
    _birdFrame.add(_bird.root);
    scene
      ..add(_travelerFrame)
      ..add(_birdFrame);
  }

  final Scene scene;
  final TravelerModel _traveler = TravelerModel();
  late BirdModel _bird;
  int _seed;

  // Marcos que encogen o agrandan cada modelo alrededor de su posición.
  final Node _travelerFrame = Node(name: 'remoto-viajero');
  final Node _birdFrame = Node(name: 'remoto-ave');

  static const fadeTime = 0.5;
  static const farDistance = 2000.0;

  /// Su viajero y su estado, si se le ve entero (la tela del planeo,
  /// `santuarios_y_mazmorras.md` §3.1).
  (FlightState, TravelerModel)? get figure =>
      _appear > 0.999 && !leaving && _rider != null
          ? (_rider!, _traveler)
          : null;
  FlightState? _rider;

  double _appear = 0;
  bool leaving = false;

  /// Ya se encogió del todo tras [leaving]: se puede quitar.
  bool get gone => leaving && _appear <= 0;

  void update(RemotePlayer p, vm.Vector3 camera, double dt) {
    if (p.birdSeed != _seed) {
      // Cambió de ave: se rehace el modelo (pasa pocas veces).
      _seed = p.birdSeed;
      _birdFrame.remove(_bird.root);
      _bird = BirdModel(p.genome);
      _birdFrame.add(_bird.root);
    }
    final s = p.view;
    final far = s.active.position.distanceTo(camera) > farDistance;
    final want = !p.hasState || leaving || far ? 0.0 : 1.0;
    final step = dt / fadeTime;
    _appear = want > _appear
        ? (_appear + step).clamp(0.0, want)
        : (_appear - step).clamp(want, 1.0);
    final k = _appear * _appear * (3 - 2 * _appear);
    final visible = k > 0.001;
    _travelerFrame.visible = visible;
    _birdFrame.visible = visible;
    if (!visible || !p.hasState) return;

    final riding = s.mounted || s.mounting;
    _rider = s.rider;
    _traveler.setGear(GearLook.of(p.armor, p.trinket));
    _traveler.update(s.rider, dt,
        riding: riding, birdSpeed: s.bird.body.speed.abs());
    _bird.update(s.bird, dt);
    _lastRider.setFrom(s.rider.position);
    _lastBird.setFrom(s.bird.body.position);
    _travelerFrame.localTransform = _scaleAround(s.rider.position, k);
    _birdFrame.localTransform = _scaleAround(s.bird.body.position, k);
  }

  /// Sin datos del jugador (se fue): se encoge donde quedó.
  void shrink(double dt) {
    leaving = true;
    _appear = (_appear - dt / fadeTime).clamp(0.0, 1.0);
    final visible = _appear > 0.001;
    _travelerFrame.visible = visible;
    _birdFrame.visible = visible;
    if (!visible) return;
    final k = _appear * _appear * (3 - 2 * _appear);
    _travelerFrame.localTransform = _scaleAround(_lastRider, k);
    _birdFrame.localTransform = _scaleAround(_lastBird, k);
  }

  final vm.Vector3 _lastRider = vm.Vector3.zero();
  final vm.Vector3 _lastBird = vm.Vector3.zero();

  /// Escala [k] alrededor de [p] (los modelos ya vienen en coordenadas del
  /// mundo): T(p)·S(k)·T(−p).
  static vm.Matrix4 _scaleAround(vm.Vector3 p, double k) {
    final m = vm.Matrix4.identity();
    if (k >= 0.999) return m;
    final t = p * (1 - k);
    return vm.Matrix4(
      k, 0, 0, 0, //
      0, k, 0, 0,
      0, 0, k, 0,
      t.x, t.y, t.z, 1,
    );
  }

  void dispose() {
    scene
      ..remove(_travelerFrame)
      ..remove(_birdFrame);
  }
}
