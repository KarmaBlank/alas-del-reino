import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/thermal_field.dart';

/// Hace visibles las corrientes ascendentes: una columna de luz muy tenue y
/// motas doradas que suben flotando. Así el jugador aprende solo dónde
/// ganar altura.
class ThermalRenderer {
  ThermalRenderer(ThermalField field) {
    root = Node(name: 'thermals');

    final columnMaterial = UnlitMaterial()
      ..baseColorFactor = vm.Vector4(1.0, 0.9, 0.65, 0.07)
      ..alphaMode = AlphaMode.blend;
    final moteMaterial = UnlitMaterial()
      ..baseColorFactor = vm.Vector4(2.2, 1.8, 1.0, 0.9)
      ..alphaMode = AlphaMode.blend;

    _motes = InstancedMesh(
      geometry: SphereGeometry(radius: 0.06, segments: 8, rings: 6),
      material: moteMaterial,
      cullInstances: true,
    );

    final rng = math.Random(7);
    for (final t in field.thermals) {
      final up = t.direction;
      final basis = _basis(up);

      // Columna: un cilindro alineado con el "arriba" local.
      final column =
          Node(
              mesh: Mesh(
                CylinderGeometry(
                  bottomRadius: t.radius * 0.8,
                  topRadius: t.radius,
                  height: t.height,
                ),
                columnMaterial,
              ),
            )
            ..localTransform = _frame(basis, up * (t.baseRadius + t.height / 2))
            ..shadowCastingMode = ShadowCastingMode.off;
      root.add(column);

      for (var i = 0; i < 14; i++) {
        final angle = rng.nextDouble() * math.pi * 2;
        final dist = math.sqrt(rng.nextDouble()) * t.radius * 0.85;
        _seeds.add((
          thermal: t,
          basis: basis,
          offsetX: math.cos(angle) * dist,
          offsetZ: math.sin(angle) * dist,
          phase: rng.nextDouble(),
          speed: 0.6 + rng.nextDouble() * 0.6,
        ));
        _motes.addInstance(vm.Matrix4.identity());
      }
    }
    root.add(
      Node(name: 'motes')
        ..addComponent(InstancedMeshComponent(_motes))
        ..shadowCastingMode = ShadowCastingMode.off,
    );
  }

  late final Node root;
  late final InstancedMesh _motes;
  final List<_MoteSeed> _seeds = [];
  double _time = 0;

  /// Mueve las motas hacia arriba en bucle.
  void update(double dt) {
    _time += dt;
    _motes.updateInstanceTransforms((list) {
      for (var i = 0; i < _seeds.length; i++) {
        final s = _seeds[i];
        final t = s.thermal;
        final cycle = (s.phase + _time * s.speed * 0.08) % 1.0;
        final h = cycle * t.height;
        final p =
            t.direction * (t.baseRadius + h) +
            s.basis.x * s.offsetX +
            s.basis.z * s.offsetZ;
        // Las motas nacen y se desvanecen encogiéndose.
        final size = math.sin(cycle * math.pi).clamp(0.05, 1.0);
        list[i]
          ..setIdentity()
          ..setTranslation(p)
          ..scaleByDouble(size, size, size, 1);
      }
    });
  }

  /// Dos ejes tangentes y el normal para un punto del planeta.
  static ({vm.Vector3 x, vm.Vector3 y, vm.Vector3 z}) _basis(vm.Vector3 up) {
    final helper = up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
    final x = helper.cross(up)..normalize();
    final z = x.cross(up)..normalize();
    // Que x × y = z con y = up (base derecha, sin espejo).
    return (x: up.cross(z)..normalize(), y: up, z: z);
  }

  static vm.Matrix4 _frame(
    ({vm.Vector3 x, vm.Vector3 y, vm.Vector3 z}) b,
    vm.Vector3 position,
  ) => vm.Matrix4(
    b.x.x,
    b.x.y,
    b.x.z,
    0, //
    b.y.x,
    b.y.y,
    b.y.z,
    0,
    b.z.x,
    b.z.y,
    b.z.z,
    0,
    position.x,
    position.y,
    position.z,
    1,
  );
}

typedef _MoteSeed = ({
  Thermal thermal,
  ({vm.Vector3 x, vm.Vector3 y, vm.Vector3 z}) basis,
  double offsetX,
  double offsetZ,
  double phase,
  double speed,
});
