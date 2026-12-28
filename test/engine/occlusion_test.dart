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
  @override
  bool get sourceWindingFlipped => false;
  @override
  int get localBoundsVersion => 0;
  @override
  Aabb3? get localBounds => Aabb3.minMax(Vector3.all(-1), Vector3.all(1));
  @override
  dynamic noSuchMethod(Invocation i) => null;
}

/// Tapa lo que queda entero más allá de x = [wall].
class _Wall extends Occlusion {
  double wall = 0;
  int left = 1 << 30, asked = 0;
  bool old = false;
  @override
  int version = 1;
  @override
  bool granted = false;
  @override
  bool accepts(Vector3 eye) => true;
  @override
  bool stillHolds(int v) => old && v == version - 1;
  @override
  bool spend(int count) {
    granted = left > 0;
    if (granted) left -= count;
    return granted;
  }

  @override
  bool hides(double x0, double y0, double z0, double x1, double y1, double z1) {
    asked++;
    return x0 > wall;
  }
}

/// Worldloom (`rendimiento.md` §10.11): el motor quita justo lo tapado.
void main() {
  final all = Frustum.matrix(makeOrthographicMatrix(-1e3, 1e3, -1e3, 1e3, -1e3, 1e3));
  RenderItem item(List<Matrix4>? mats) {
    final x = RenderItem(geometry: _Geo(), material: _Mat())
      ..cullInstances = mats != null;
    if (mats != null) {
      x
        ..instanceTransforms = mats
        ..instanceColors = [for (final _ in mats) Vector4.all(1)]
        ..instanceWindingFlipped = [for (final _ in mats) false]
        ..refreshInstanceData();
    }
    return x..worldBounds = Aabb3.minMax(Vector3.all(-90), Vector3.all(90));
  }

  test('por instancia queda justo lo que no está tapado, en cada vista', () {
    final r = math.Random(3);
    final mats = [
      for (var i = 0; i < 200; i++)
        Matrix4.translation(Vector3(r.nextDouble() * 160 - 80, 0, 0)),
    ];
    final x = item(mats);
    final w = _Wall();
    for (final at in [0.0, 30.0, -200.0, 200.0]) {
      w
        ..wall = at
        ..version += 2;
      for (var pass = 0; pass < 2; pass++) {
        expect(x.cullVisibleInstances(all, const []), isTrue);
        final some = x.dropHidden(w);
        final want = [
          for (var i = 0; i < 200; i++)
            if (mats[i].getTranslation().x - 1 <= at) i,
        ];
        expect(some, want.isNotEmpty);
        if (some) {
          expect(x.visibleInstanceIndices ?? [for (var i = 0; i < 200; i++) i],
              want);
        }
      }
    }
    // Se pregunta una vez por versión, no por pasada.
    expect(w.asked, 4 * 200);
  });

  test('sin presupuesto: vale lo anterior si sigue siendo cierto, o se dibuja',
      () {
    final x = item(null)
      ..worldBounds = Aabb3.minMax(Vector3.all(5), Vector3.all(6));
    final w = _Wall();
    expect(x.dropHidden(w), isFalse);
    w
      ..left = 0
      ..version = 2
      ..old = true;
    expect(x.dropHidden(w), isFalse);
    w.old = false;
    expect(x.dropHidden(w), isTrue);
    // Lo que se movió no guarda su respuesta.
    w.old = true;
    x.worldBounds = Aabb3.minMax(Vector3.all(-6), Vector3.all(-5));
    expect(x.dropHidden(w), isTrue);
  });

  test('sin caja o siempre visible se dibuja', () {
    final w = _Wall()..wall = -1e9;
    expect((item(null)..worldBounds = null).dropHidden(w), isTrue);
    expect((item(null)..frustumCulled = false).dropHidden(w), isTrue);
  });

  test('solo para la vista de pantalla', () {
    Occlusion.active = _Wall();
    expect(Occlusion.forEye(Vector3.zero(), primaryView: false), isNull);
    expect(Occlusion.forEye(Vector3.zero(), primaryView: true), isNotNull);
    Occlusion.active = null;
  });
}
