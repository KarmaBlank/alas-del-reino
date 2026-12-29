// ignore_for_file: invalid_use_of_internal_member
import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
// ignore: implementation_imports
import 'package:flutter_scene/src/render/render_scene.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

class _Mat implements Material {
  @override
  dynamic noSuchMethod(Invocation i) => null;
}

class _Geo implements Geometry {
  _Geo(this.box);
  final Aabb3 box;
  @override
  bool get sourceWindingFlipped => false;
  @override
  int get localBoundsVersion => 0;
  @override
  Aabb3? get localBounds => box;
  @override
  dynamic noSuchMethod(Invocation i) => null;
}

/// Worldloom (`rendimiento.md` §10.14): la caja y los datos de cada instancia,
/// contra la cuenta directa con matrices.
void main() {
  Matrix4 any(math.Random r) {
    double j(double a) => (r.nextDouble() * 2 - 1) * a;
    return Matrix4.compose(
      Vector3(j(60), 12500 + j(20), j(60)),
      Quaternion.axisAngle(Vector3(j(1), j(1), 1).normalized(), j(3)),
      Vector3(0.2 + r.nextDouble(), 0.2 + r.nextDouble(), 0.2 + r.nextDouble()),
    );
  }

  void close(Vector3 a, Vector3 b) =>
      expect((a - b).length, lessThan(0.01), reason: '$a / $b');

  test('cajas y datos iguales a la cuenta directa', () {
    for (var seed = 0; seed < 40; seed++) {
      final r = math.Random(seed);
      final box = Aabb3.minMax(Vector3(-0.5, 0, -1), Vector3(1, 2, 0.3));
      final mesh = InstancedMesh(
          geometry: _Geo(box), material: _Mat(), cullInstances: true);
      final live = <Matrix4>[];
      for (var i = 0; i < 30; i++) {
        final parked = i > 0 && r.nextBool();
        final m = parked ? Matrix4.zero() : any(r);
        mesh.addInstance(m, color: Vector4(i / 30, 0.2, 0.3, 1));
        if (!parked) live.add(m);
      }
      Aabb3? want;
      for (final m in live) {
        final b = Aabb3.copy(box)..transform(m);
        want == null ? want = b : want.hull(b);
      }
      close(mesh.aggregateBounds!.min, want!.min);
      close(mesh.aggregateBounds!.max, want.max);

      final node = seed.isEven ? Matrix4.identity() : any(r);
      final item = RenderItem(geometry: mesh.geometry, material: mesh.material)
        ..cullInstances = true
        ..worldTransform.setFrom(node)
        ..instanceTransforms = mesh.instances
        ..instanceColors = mesh.colors
        ..instanceWindingFlipped = mesh.windingFlipped
        ..refreshInstanceData();
      final data = item.instanceWorldData!;
      for (var i = 0; i < 30; i++) {
        final w = node * mesh.instances[i] as Matrix4;
        for (var k = 0; k < 16; k++) {
          expect(data[i * 20 + k], closeTo(w.storage[k], 0.01));
        }
        expect(data[i * 20 + 16], closeTo(i / 30, 1e-6));
      }
    }
  });

  test('repetir lo mismo no vuelve a mandar la malla', () {
    final mesh = InstancedMesh(
        geometry: _Geo(Aabb3.minMax(Vector3.zero(), Vector3.all(1))),
        material: _Mat())
      ..addInstance(Matrix4.zero(), color: Vector4.zero());
    final before = mesh.revision;
    mesh
      ..setInstanceTransform(0, Matrix4.zero())
      ..setInstanceColor(0, Vector4.zero());
    expect(mesh.revision, before);
    mesh.setInstanceTransform(0, Matrix4.identity());
    expect(mesh.revision, isNot(before));
    expect(mesh.aggregateBounds!.max.x, 1);
  });
}
