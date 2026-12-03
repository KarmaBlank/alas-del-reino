import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/flight_state.dart';
import '../domain/flight_world.dart';

/// Cámara en tercera persona que sigue al viajero con suavidad.
///
/// No usa `FollowCameraController` del motor porque ese asume que "arriba"
/// es siempre +Y; aquí arriba depende de dónde estás en el planeta.
class FollowCamera {
  FollowCamera({required this.world, required double far}) {
    _projection = PerspectiveProjection(far: far, fovRadiansY: _baseFov);
    component = CameraComponent(projection: _projection);
    node = Node(name: 'follow-camera')..addComponent(component);
  }

  /// Se reemplaza al cambiar de planeta.
  FlightWorld world;
  late final Node node;
  late final CameraComponent component;
  late final PerspectiveProjection _projection;

  static const _baseFov = 50 * math.pi / 180;
  static const _maxExtraFov = 16 * math.pi / 180;

  vm.Vector3? _eye;

  /// Dónde está la cámara ahora (para decidir el detalle del terreno).
  vm.Vector3 get eye => _eye ?? vm.Vector3.zero();

  /// 0 en el suelo, 1 en el aire (suavizado): acerca la cámara al caminar.
  double _air = 0;

  /// Tiempo acumulado, para la vibración del viento.
  double _clock = 0;

  /// Coloca la cámara de golpe detrás del jugador (al aparecer).
  void snap(FlightState s) {
    _eye = null;
    _air = s.isGrounded ? 0 : 1;
    update(s, 1 / 60);
  }

  void update(FlightState s, double dt) {
    _air += ((s.isGrounded ? 0.0 : 1.0) - _air) * (1 - math.exp(-3 * dt));
    _clock += dt;
    // 0 a rapidez de crucero, 1 a la máxima (solo en el aire).
    final speed01 = ((s.speed.abs() - 4.5) / 17.5).clamp(0.0, 1.0) * _air;
    // Pegada al viajero, como en la referencia del dueño (más inmersivo);
    // a toda velocidad, todavía más cerca: el campo de visión se abre y
    // así el viajero no se ve lejos.
    final distance = _lerp(1.3, 1.5, _air) - 0.35 * speed01;
    final height = _lerp(0.5, 0.45, _air) - 0.1 * speed01;

    final up = s.up;
    var desired = s.position - s.forward * distance + up * height;
    // El viento sacude un poco la cámara a toda velocidad.
    if (speed01 > 0) {
      final side = s.forward.cross(up);
      final shake = 0.012 * speed01 * speed01;
      desired += side * (math.sin(_clock * 23) * shake) +
          up * (math.sin(_clock * 31 + 1.7) * shake);
    }
    // Firme: casi no se queda atrás aunque vayas rapidísimo.
    final t = 1 - math.exp(-(8 + s.speed.abs() * 1.4) * dt);
    final eye = _eye == null ? desired : _eye! + (desired - _eye!) * t;

    // Que la cámara no se meta bajo tierra al pasar cerca de colinas.
    final dir = eye.normalized();
    // Buceando, la cámara puede bajar al agua (solo no atraviesa el fondo).
    final minR =
        (s.isDiving ? world.floorRadius(dir) : world.surfaceRadius(dir)) + 0.25;
    if (eye.length < minR) eye.setFrom(dir * minR);
    _eye = eye;

    final target = s.position + up * 0.25 + s.forward * 0.4;
    node.lookAtFrom(eye, target, up: up);

    // Más rapidez, campo de visión más abierto: sensación de velocidad.
    final fov = _baseFov + _maxExtraFov * speed01;
    _projection.fovRadiansY +=
        (fov - _projection.fovRadiansY) * (1 - math.exp(-3 * dt));
  }

  static double _lerp(double a, double b, double t) => a + (b - a) * t;
}
