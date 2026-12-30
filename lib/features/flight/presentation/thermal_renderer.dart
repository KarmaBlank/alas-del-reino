import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/math/far_motion.dart';
import '../../planet/domain/view_cone.dart';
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
      _columns.add(column);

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
  final List<Node> _columns = [];

  /// Las motas de las corrientes cercanas (las únicas que se mueven).
  final List<_MoteSeed> _near = [];
  double _time = 0;
  double _sinceCheck = double.infinity;

  /// Hasta dónde se ven columnas y motas. Antes se movían las ~5900 motas
  /// del planeta entero cada cuadro (2–6 ms de CPU) aunque se vieran
  /// unas pocas.
  static const _reach = 700.0;

  /// Mueve las motas hacia arriba en bucle (solo las cercanas a
  /// [camera]). Con [view], solo si alguna columna queda frente a la cámara
  /// y no más seguido de lo que se nota (`rendimiento.md` §10.19).
  void update(double dt, vm.Vector3 camera, [ViewCone? view]) {
    _time += dt;
    _sinceCheck += dt;
    if (_sinceCheck > 0.5) {
      _sinceCheck = 0;
      _pickNear(camera);
    }
    if (_near.isEmpty) return;
    if (!_fresh && !FarMotion.always && _time - _movedAt < _wait(camera, view)) {
      return;
    }
    _fresh = false;
    _movedAt = _time;
    _motes.updateInstanceTransforms((list) {
      for (var i = 0; i < _near.length; i++) {
        final s = _near[i];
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

  /// Todo a la vista para que el motor precompile sus materiales (luego
  /// el primer [update] deja solo lo cercano).
  void showAllForWarmUp() {
    for (final c in _columns) {
      c.visible = true;
    }
    if (_motes.instanceCount == 0) _motes.addInstance(vm.Matrix4.identity());
    _near.clear();
    _sinceCheck = double.infinity;
  }

  /// Las motas de [_near] se acaban de armar: hay que ponerlas en su lugar.
  bool _fresh = true;

  /// Cuándo se movieron por última vez.
  double _movedAt = double.negativeInfinity;

  /// Cuánto pueden esperar las motas; infinito si no se ve ninguna.
  double _wait(vm.Vector3 camera, ViewCone? view) {
    var wait = double.infinity;
    // De a 14 por columna.
    for (var i = 0; i < _near.length; i += 14) {
      final t = _near[i].thermal;
      final middle = t.direction * (t.baseRadius + t.height / 2);
      final reach = t.height / 2 + t.radius;
      if (view != null && view.hides(middle, reach)) continue;
      final near = math.max(0.0, middle.distanceTo(camera) - reach);
      // La más rápida: 1,2 × 0,08 de la altura por segundo.
      wait = math.min(wait, FarMotion.period(near, t.height * 0.096));
    }
    return wait;
  }

  void _pickNear(vm.Vector3 camera) {
    final near = <_MoteSeed>[];
    for (var i = 0; i < _columns.length; i++) {
      final t = _seeds[i * 14].thermal;
      final base = t.direction * (t.baseRadius + t.height / 2);
      final close = base.distanceToSquared(camera) < _reach * _reach;
      if (_columns[i].visible != close) _columns[i].visible = close;
      if (close) near.addAll(_seeds.getRange(i * 14, i * 14 + 14));
    }
    if (near.length != _near.length) {
      _fresh = true;
      _motes.clearInstances();
      // Siempre al menos una (sin motas a la vista, una en el origen de
      // tamaño cero): con cero instancias el motor no precompila su
      // material y al aparecer la primera daba un congelón.
      _motes.addInstance(vm.Matrix4.zero());
      for (var i = 1; i < near.length; i++) {
        _motes.addInstance(vm.Matrix4.identity());
      }
    }
    _near
      ..clear()
      ..addAll(near);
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
