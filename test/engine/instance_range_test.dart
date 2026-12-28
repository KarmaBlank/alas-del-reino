// ignore_for_file: invalid_use_of_internal_member
import 'dart:math' as math;
import 'dart:typed_data';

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
  @override
  bool get sourceWindingFlipped => false;
  @override
  int get localBoundsVersion => 0;
  @override
  Aabb3? get localBounds => Aabb3.minMax(Vector3.all(-1), Vector3.all(1));
  @override
  dynamic noSuchMethod(Invocation i) => null;
}

/// La cobertura de `scenery.fmat` (`Vertex`) para un nivel y una distancia,
/// sin el fundido de salida (que solo quita más).
double coverage(int lod, double d, double a, double b) {
  final w = 1 - ((d - a) / (b - a)).clamp(0.0, 1.0);
  if (lod == 0) return w;
  return w > 0 ? -(1 - w) : 1;
}

/// Worldloom (`rendimiento.md` §10.8): lo que el motor se salta por su
/// distancia es solo lo que el shader pinta en cero.
void main() {
  test('nunca se salta algo que se ve, y se salta casi todo lo que no', () {
    var skipped = 0, blank = 0;
    for (var seed = 0; seed < 60; seed++) {
      final r = math.Random(seed);
      double j(double a) => (r.nextDouble() * 2 - 1) * a;
      final center = Vector3(12500, 300, -200); // lejos del origen, como el mundo
      final eye = center + Vector3(j(20), j(5), j(20));
      final node = Matrix4.translation(center)..rotateY(j(3));
      final mats = [
        for (var i = 0; i < 1 + r.nextInt(120); i++)
          Matrix4.translation(Vector3(j(90), j(10), j(90))),
      ];
      final view = makeViewMatrix(eye, eye + Vector3(j(1), j(0.3), j(1) + 0.01),
          Vector3(0, 1, 0));
      final frustum = Frustum.matrix(
          makePerspectiveMatrix(1.4, 1.7, 0.1, 500) * view as Matrix4);
      const a = 24.0, b = 30.0;
      for (final lod in [0, 1]) {
        RenderItem item(InstanceRange? range) =>
            RenderItem(geometry: _Geo(), material: _Mat())
              ..cullInstances = seed.isEven
              ..instanceRange = range
              ..worldTransform.setFrom(node)
              ..instanceTransforms = mats
              ..instanceColors = [for (final _ in mats) Vector4.all(1)]
              ..instanceWindingFlipped = [for (final _ in mats) false]
              ..refreshInstanceData();
        final all = item(null);
        final some = item(lod == 0
            ? InstanceRange(eye, max: b + 0.5)
            : InstanceRange(eye, min: a - 0.5));
        List<int> kept(RenderItem x) => x.cullVisibleInstances(frustum, const [])
            ? [...x.visibleInstanceIndices ?? [for (var i = 0; i < mats.length; i++) i]]
            : [];
        final before = kept(all), after = kept(some).toSet();
        expect(before.toSet().containsAll(after), isTrue);
        for (final i in before) {
          final at = (node * mats[i] as Matrix4).getTranslation();
          // Lo que ve la GPU: 32 bits.
          final o = Float32List.fromList([at.x, at.y, at.z, eye.x, eye.y, eye.z]);
          final d = math.sqrt(math.pow(o[0] - o[3], 2) +
              math.pow(o[1] - o[4], 2) + math.pow(o[2] - o[5], 2));
          final c = coverage(lod, d, a, b);
          if (c == 0) blank++;
          if (!after.contains(i)) {
            expect(c, 0);
            skipped++;
          }
        }
      }
    }
    expect(skipped, greaterThan(blank * 0.9));
  });

  test('sin cámara todavía no se salta nada', () {
    final item = RenderItem(geometry: _Geo(), material: _Mat())
      ..instanceRange = InstanceRange(Vector3.all(double.nan), max: 1)
      ..instanceTransforms = [Matrix4.identity()]
      ..instanceColors = [Vector4.all(1)]
      ..instanceWindingFlipped = [false]
      ..refreshInstanceData();
    expect(
        item.cullVisibleInstances(Frustum.matrix(Matrix4.identity()), const []),
        isTrue);
    expect(item.visibleInstanceIndices, isNull);
  });
}
