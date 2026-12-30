// ignore_for_file: invalid_use_of_internal_member
import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
// ignore: implementation_imports
import 'package:flutter_scene/src/render/render_scene.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

class _Mat implements Material {
  _Mat(this.opaque);
  final bool opaque;
  @override
  bool isOpaque() => opaque;
  @override
  dynamic noSuchMethod(Invocation i) => null;
}

class _Geo implements Geometry {
  _Geo(this.deviceVertexCount);
  @override
  final int deviceVertexCount;
  @override
  bool get sourceWindingFlipped => false;
  @override
  int get localBoundsVersion => 0;
  @override
  Aabb3? get localBounds => Aabb3.minMax(Vector3.all(-1), Vector3.all(1));
  @override
  dynamic noSuchMethod(Invocation i) => null;
}

/// Worldloom (`rendimiento.md` §10.20): una capa quieta se dibuja entera con
/// la copia que guarda la placa; la imagen sale igual.
void main() {
  final budget = RenderItem.deviceBudget;
  tearDown(() => RenderItem.deviceBudget = budget);

  Frustum look(math.Random r) {
    final eye = Vector3(r.nextDouble() * 60, 5, r.nextDouble() * 60);
    final to = eye + Vector3(r.nextDouble() - .5, -.1, r.nextDouble() - .5);
    return Frustum.matrix(makePerspectiveMatrix(1.2, 1.7, .1, 40) *
        makeViewMatrix(eye, to, Vector3(0, 1, 0)) as Matrix4);
  }

  RenderItem layer(math.Random r,
      {int vertices = 40, bool opaque = true, bool mirror = false}) {
    final mats = [
      for (var i = 0; i < 90; i++)
        Matrix4.translation(
            Vector3(r.nextDouble() * 60, 0, r.nextDouble() * 60)),
    ];
    return RenderItem(geometry: _Geo(vertices), material: _Mat(opaque))
      ..cullInstances = true
      ..instanceTransforms = mats
      ..instanceColors = [for (final _ in mats) Vector4.all(1)]
      ..instanceWindingFlipped = [
        for (var i = 0; i < mats.length; i++) mirror && i == 3,
      ]
      ..refreshInstanceData();
  }

  void rest([int frames = 20]) {
    for (var i = 0; i < frames; i++) {
      CullViews.beginFrame();
    }
  }

  test('se dibuja si y solo si el recorte uno por uno vería algo', () {
    var empty = 0;
    for (var seed = 0; seed < 200; seed++) {
      final r = math.Random(seed);
      final item = layer(r);
      final view = look(r);
      rest();
      RenderItem.deviceBudget = 0;
      final some = item.cullVisibleInstances(view, const []);
      RenderItem.deviceBudget = budget;
      CullViews.beginFrame();
      expect(item.cullVisibleInstances(view, const []), some);
      if (some) {
        expect(item.visibleInstanceIndices, isNull, reason: 'entera');
        expect(item.currentCut, isNull);
      } else {
        empty++;
      }
    }
    expect(empty, greaterThan(0));
  });

  bool whole(RenderItem item) {
    final view = Frustum.matrix(makePerspectiveMatrix(1, 1.7, .1, 60) *
        makeViewMatrix(Vector3(30, 5, 0), Vector3(30, 0, 30), Vector3(0, 1, 0))
            as Matrix4);
    expect(item.cullVisibleInstances(view, const []), isTrue);
    return item.visibleInstanceIndices == null;
  }

  test('recién cambiada, muy pesada, transparente o espejada: una por una', () {
    final r = math.Random(4);
    final fresh = layer(r);
    expect(whole(fresh), isFalse);
    rest();
    expect(whole(fresh), isTrue);
    fresh.refreshInstanceData();
    CullViews.beginFrame();
    expect(whole(fresh), isFalse);

    final others = [
      layer(r, vertices: 10000),
      layer(r, opaque: false),
      layer(r, mirror: true),
    ];
    rest();
    for (final item in others) {
      expect(whole(item), isFalse);
    }
  });
}
