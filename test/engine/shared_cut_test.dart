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

/// Worldloom (`rendimiento.md` §10.17): la pasada de profundidad y la de
/// color comparten el recorte; ninguna otra vista lo ensucia.
void main() {
  // Aquí se mira el recorte uno por uno; dibujar la capa entera es de
  // `device_layer_test.dart`.
  final budget = RenderItem.deviceBudget;
  setUp(() => RenderItem.deviceBudget = 0);
  tearDown(() {
    CullViews.share = true;
    RenderItem.deviceBudget = budget;
  });

  Frustum look(math.Random r) {
    final eye = Vector3(r.nextDouble() * 40, 5, r.nextDouble() * 40);
    final to = eye + Vector3(r.nextDouble() - .5, -.1, r.nextDouble() - .5);
    return Frustum.matrix(makePerspectiveMatrix(1.2, 1.7, .1, 60) *
        makeViewMatrix(eye, to, Vector3(0, 1, 0)) as Matrix4);
  }

  Frustum twin(Frustum f) => Frustum.copy(f);

  test('compartir da siempre lo mismo que recortar cada vez', () {
    var reused = 0;
    for (var seed = 0; seed < 80; seed++) {
      final r = math.Random(seed);
      final mats = [
        for (var i = 0; i < 90; i++)
          Matrix4.translation(
              Vector3(r.nextDouble() * 60 - 10, 0, r.nextDouble() * 60 - 10)),
      ];
      final item = RenderItem(geometry: _Geo(), material: _Mat())
        ..cullInstances = true
        ..instanceRange = seed.isEven ? InstanceRange(Vector3(20, 5, 20), max: 25) : null
        ..instanceTransforms = mats
        ..instanceColors = [for (final _ in mats) Vector4.all(1)]
        ..instanceWindingFlipped = [for (final _ in mats) false]
        ..refreshInstanceData();
      List<int>? cut(Frustum f, bool share) {
        CullViews.share = share;
        return item.cullVisibleInstances(f, const [])
            ? [...item.visibleInstanceIndices ?? [for (var i = 0; i < mats.length; i++) i]]
            : null;
      }

      CullViews.beginFrame();
      final views = [look(r), look(r), look(r)];
      for (var i = 0; i < 12; i++) {
        final f = views[r.nextInt(3)];
        if (r.nextInt(5) == 0) {
          // Algo se movió a mitad de camino: el recorte viejo no vale.
          mats[r.nextInt(90)].setTranslationRaw(20, 0, 20);
          item.refreshInstanceData();
        }
        final shared = cut(twin(f), true);
        final before = item.currentCut;
        final again = cut(twin(f), true);
        if (before != null && identical(before, item.currentCut)) reused++;
        CullViews.beginFrame();
        final alone = cut(twin(f), false);
        expect(shared, alone);
        expect(again, alone);
      }
    }
    expect(reused, greaterThan(500));
  });

  test('buscar una vez por cámara encuentra lo mismo que cada vez', () {
    for (var seed = 0; seed < 40; seed++) {
      final r = math.Random(seed);
      final scene = RenderScene();
      final items = <RenderItem>[];
      void put(RenderItem i) {
        i.worldTransform.setTranslationRaw(
            r.nextDouble() * 60 - 10, 0, r.nextDouble() * 60 - 10);
        i.refreshWorldBounds();
      }

      for (var i = 0; i < 60; i++) {
        final it = RenderItem(geometry: _Geo(), material: _Mat())
          ..frustumCulled = i % 9 != 0;
        put(it);
        items.add(it);
        scene.add(it);
      }
      scene.rebuildIfDirty();
      CullViews.beginFrame();
      final views = [look(r), look(r)];
      for (var step = 0; step < 20; step++) {
        // En medio del cuadro algo se mueve, se va o llega.
        final it = items[r.nextInt(60)];
        switch (r.nextInt(5)) {
          case 0 when it.sceneSlot >= 0 && it.frustumCulled:
            put(it);
            scene.markBvhBoundsDirty(it);
          case 1 when it.sceneSlot >= 0:
            scene.remove(it);
          case 2 when it.sceneSlot < 0:
            scene.add(it);
        }
        scene.rebuildIfDirty();
        final f = views[r.nextInt(2)];
        (List<RenderItem>, int) find(bool share) {
          CullViews.share = share;
          final out = <RenderItem>[];
          return (out, scene.cull(twin(f), out.add));
        }

        final shared = find(true), alone = find(false);
        expect(shared.$1, alone.$1);
        expect(shared.$2, alone.$2);
      }
    }
  });

  test('en el cuadro siguiente nada queda del anterior', () {
    final f = look(math.Random(3));
    CullViews.beginFrame();
    final a = CullViews.of(f, const []);
    expect(CullViews.of(twin(f), const []), same(a));
    CullViews.beginFrame();
    expect(CullViews.of(f, const []).id, isNot(a.id));
  });
}
