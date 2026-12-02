import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/flight_state.dart';

/// El viajero: un cuerpo pequeño con alas de luz, armado con primitivas
/// (sin modelos externos). Mide ~0,7 unidades de punta a punta de ala.
///
/// Convención del motor: +Z es adelante, +Y arriba y +X derecha.
class FlyerModel {
  FlyerModel() {
    final body = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(0.85, 0.78, 0.62, 1)
      ..roughnessFactor = 0.8;
    final hood = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(0.12, 0.22, 0.45, 1)
      ..roughnessFactor = 0.7;
    final wing = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1.0, 0.85, 0.5, 1)
      ..emissiveFactor = vm.Vector4(1.3, 0.95, 0.42, 1)
      ..roughnessFactor = 0.85;

    root = Node(name: 'flyer')
      // Cuerpo: cápsula acostada a lo largo de +Z.
      ..add(
        Node(
          name: 'body',
          mesh: Mesh(CapsuleGeometry(radius: 0.05, height: 0.12), hood),
        )..rotation = vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), math.pi / 2),
      )
      ..add(
        Node(name: 'head', mesh: Mesh(SphereGeometry(radius: 0.045), body))
          ..position = vm.Vector3(0, 0.02, 0.12),
      );

    _leftWing = _wingPivot(-1, wing);
    _rightWing = _wingPivot(1, wing);
    root
      ..add(_leftWing)
      ..add(_rightWing);
  }

  late final Node root;
  late final Node _leftWing;
  late final Node _rightWing;

  static const _wingSpan = 0.3;

  /// Ala que gira en el hombro. [side] es -1 (izquierda) o +1 (derecha).
  Node _wingPivot(double side, Material material) {
    final pivot = Node(name: side < 0 ? 'wing-l' : 'wing-r')
      ..position = vm.Vector3(side * 0.04, 0.02, 0);
    pivot.add(
      Node(
        mesh: Mesh(CuboidGeometry(vm.Vector3(_wingSpan, 0.012, 0.1)), material),
      )..position = vm.Vector3(side * _wingSpan / 2, 0, -0.01),
    );
    // Estela de luz en la punta del ala.
    pivot.add(
      Node(name: 'tip')
        ..position = vm.Vector3(side * _wingSpan, 0, -0.04)
        ..addComponent(TrailComponent(width: 0.03, lifetime: 1.4)),
    );
    return pivot;
  }

  /// Coloca el modelo según el estado del vuelo; [dt] anima las alas.
  void update(FlightState s, double dt) {
    final up = s.up;
    final right = s.right;

    // Nariz arriba/abajo según el cabeceo.
    final cp = math.cos(s.pitchAngle), sp = math.sin(s.pitchAngle);
    final fwd = s.forward * cp + up * sp;
    final pitchedUp = up * cp - s.forward * sp;

    // Alabeo: al girar a la derecha baja el ala derecha.
    final cb = math.cos(s.bank), sb = math.sin(s.bank);
    final r = right * cb - pitchedUp * sb;
    final u = pitchedUp * cb + right * sb;

    // Al caminar, un leve rebote de pasos.
    final bob = s.isGrounded ? math.sin(s.wingPhase).abs() * 0.025 : 0.0;
    final p = s.position + up * bob;
    root.localTransform = vm.Matrix4(
      r.x,
      r.y,
      r.z,
      0, //
      u.x,
      u.y,
      u.z,
      0,
      fwd.x,
      fwd.y,
      fwd.z,
      0,
      p.x,
      p.y,
      p.z,
      1,
    );

    // En el suelo las alas se pliegan hacia abajo; en el aire se abren.
    // La transición es suave para que aterrizar y despegar se vean bien.
    // Buceando, las alas van medio recogidas hacia atrás, como un ave
    // que se zambulle.
    final target = s.isGrounded ? 1.0 : (s.isDiving ? 0.55 : 0.0);
    _folded += (target - _folded) * (1 - math.exp(-10 * dt));

    // Aleteo: rápido justo después de aletear, ondulación suave al planear.
    final strength = (0.12 + s.lift * 0.18).clamp(0.12, 0.7);
    final flap = math.sin(s.wingPhase) * strength * (1 - _folded);
    final angle = flap + _folded * 1.25;
    final axis = vm.Vector3(0, 0, 1);
    _leftWing.rotation = vm.Quaternion.axisAngle(axis, angle);
    _rightWing.rotation = vm.Quaternion.axisAngle(axis, -angle);
  }

  /// 1 = alas plegadas (en el suelo), 0 = abiertas.
  double _folded = 1;
}
