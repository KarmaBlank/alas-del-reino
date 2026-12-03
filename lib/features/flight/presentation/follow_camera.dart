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
  static const _maxExtraFov = 10 * math.pi / 180;

  vm.Vector3? _eye;

  /// Dónde está la cámara ahora (para decidir el detalle del terreno).
  vm.Vector3 get eye => _eye ?? vm.Vector3.zero();

  /// 0 en el suelo, 1 en el aire (suavizado): acerca la cámara al caminar.
  double _air = 0;

  /// Coloca la cámara de golpe detrás del jugador (al aparecer).
  void snap(FlightState s) {
    _eye = null;
    _air = s.isGrounded ? 0 : 1;
    update(s, 1 / 60);
  }

  void update(FlightState s, double dt) {
    _air += ((s.isGrounded ? 0.0 : 1.0) - _air) * (1 - math.exp(-3 * dt));
    final distance = _lerp(1.5, 2.3, _air);
    final height = _lerp(0.55, 0.7, _air);

    final up = s.up;
    final desired = s.position - s.forward * distance + up * height;
    // Cuanto más rápido, más firme te sigue: si no, a rapidez alta la
    // cámara se queda atrás y el viajero se ve lejísimos.
    final t = 1 - math.exp(-(5 + s.speed.abs() * 0.9) * dt);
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
    final speed01 = ((s.speed.abs() - 4.5) / 17.5).clamp(0.0, 1.0) * _air;
    final fov = _baseFov + _maxExtraFov * speed01;
    _projection.fovRadiansY +=
        (fov - _projection.fovRadiansY) * (1 - math.exp(-3 * dt));
  }

  static double _lerp(double a, double b, double t) => a + (b - a) * t;
}
