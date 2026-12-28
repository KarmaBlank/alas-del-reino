// The pre-pass that enters only what changed must leave every render item as
// the full walk does (Worldloom). Fake materials and geometry, no GPU.
import 'dart:math';

import 'package:flutter_scene/scene.dart';
// ignore: implementation_imports
import 'package:flutter_scene/src/render/draw_owner.dart';
// ignore: implementation_imports
import 'package:flutter_scene/src/render/render_scene.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

class _Mat implements Material {
  @override
  bool get drawsNothing => false;
  @override
  Set<RenderInput> get sceneInputs => const {};
  @override
  dynamic noSuchMethod(Invocation i) => null;
}

class _Geo implements Geometry {
  @override
  bool get sourceWindingFlipped => false;
  int version = 0;
  double size = 1;
  @override
  final Set<DrawOwner> drawnBy = Set.identity();
  @override
  int get localBoundsVersion => version;
  @override
  Aabb3? get localBounds =>
      Aabb3.minMax(Vector3.all(-size), Vector3.all(size));
  void grow(double s) {
    size = s;
    version++;
    for (final o in drawnBy) {
      o.markSourceDirty();
    }
  }

  @override
  dynamic noSuchMethod(Invocation i) => null;
}

class _Ticker extends Component {
  int n = 0;
  @override
  void update(double dt) {
    n++;
    node.position = Vector3(n.toDouble(), 0, 0);
  }
}

/// One of the two worlds that get the same edits.
class _World {
  _World(this.full) {
    root.debugMountInto(render);
    all.add(root);
  }
  final bool full;
  final render = RenderScene();
  final root = Node();
  final all = <Node>[];
  final detached = <Node>[];
  final mats = [for (var i = 0; i < 4; i++) _Mat()];
  final geos = [for (var i = 0; i < 4; i++) _Geo()];
  final insts = <InstancedMesh>[];

  void pass() {
    Node.debugFullPrePass = full;
    root.scenePrePass(1 / 60);
    Node.debugFullPrePass = false;
  }

  String describe() {
    final out = StringBuffer();
    void walk(Node n, String path) {
      for (final i in render.items.where((i) => identical(i.sourceNode, n))) {
        out.writeln('$path v=${i.visible} pv=${i.primitiveVisible} '
            'm=${mats.indexWhere((m) => identical(m, i.material))} '
            'g=${geos.indexWhere((g) => identical(g, i.geometry))} '
            'fc=${i.frustumCulled} l=${i.layers} o=${i.renderOrder} '
            'ch=${i.lightChannelMask} ss=${i.shadowStatic} '
            'sm=${i.shadowCastingMode} cs=${i.castsShadows} mv=${i.isMoving} '
            't=${i.worldTransform.storage.map((x) => x.toStringAsFixed(4)).join(',')} '
            'p=${i.instanceTransforms == null ? i.previousWorldTransform.storage.map((x) => x.toStringAsFixed(4)).join(',') : ''} '
            'n=${i.instanceTransforms?.length} b=${i.worldBounds?.min}/${i.worldBounds?.max}');
      }
      for (var k = 0; k < n.children.length; k++) {
        walk(n.children[k], '$path/$k');
      }
    }

    walk(root, '');
    return '${render.items.length}\n$out';
  }
}

void _edit(_World w, Random r) {
  Node pick() => w.all[r.nextInt(w.all.length)];
  MeshPrimitive? prim() {
    final m = pick().mesh;
    return m?.primitives.first;
  }

  final mat = w.mats[r.nextInt(4)], geo = w.geos[r.nextInt(4)];
  switch (r.nextInt(24)) {
    case 0 || 1 || 2:
      final n = Node(mesh: r.nextBool() ? Mesh(geo, mat) : null);
      pick().add(n);
      w.all.add(n);
    case 3:
      final im = InstancedMesh(geometry: geo, material: mat);
      final n = Node()..addComponent(InstancedMeshComponent(im));
      w.insts.add(im);
      pick().add(n);
      w.all.add(n);
    case 4 || 5 || 6:
      pick().position = Vector3(r.nextDouble(), r.nextDouble(), 0) * 9;
    case 7 || 8 || 9:
      final n = pick();
      n.visible = !n.visible;
    case 10:
      pick().mutateLocalTransform((m) => m.setTranslationRaw(1, 2, 3));
    case 11:
      prim()?.material = mat;
    case 12:
      prim()?.geometry = geo;
    case 13:
      final p = prim();
      p?.visible = !p.visible;
    case 14:
      final p = prim();
      p?.castsShadow = !p.castsShadow;
    case 15:
      final n = pick();
      switch (r.nextInt(6)) {
        case 0: n.frustumCulled = !n.frustumCulled;
        case 1: n.layers = r.nextInt(4);
        case 2: n.renderOrder = r.nextInt(3).toDouble();
        case 3: n.lightChannelMask = r.nextInt(4);
        case 4: n.shadowStatic = !n.shadowStatic;
        default: n.shadowCastingMode = ShadowCastingMode.values[r.nextInt(3)];
      }
    case 16:
      geo.grow(1 + r.nextDouble());
    case 17 || 18:
      if (w.insts.isEmpty) return;
      final im = w.insts[r.nextInt(w.insts.length)];
      for (var i = r.nextInt(4); i >= 0; i--) {
        im.addInstance(Matrix4.translationValues(r.nextDouble(), 0, 0));
      }
      if (r.nextInt(3) == 0) im.removeInstanceAt(0);
    case 19:
      final n = pick();
      if (n.parent == null) return;
      n.detach();
      final gone = <Node>[];
      void take(Node x) {
        gone.add(x);
        x.children.forEach(take);
      }

      take(n);
      w.all.removeWhere((x) => gone.any((g) => identical(g, x)));
      w.detached.add(n);
    case 20:
      if (w.detached.isEmpty) return;
      final n = w.detached.removeAt(r.nextInt(w.detached.length));
      pick().add(n);
      void put(Node x) {
        w.all.add(x);
        x.children.forEach(put);
      }

      put(n);
    case 21:
      // A move while out of the scene.
      if (w.detached.isEmpty) return;
      w.detached.last.position = Vector3(5, r.nextDouble(), 0);
    case 22:
      final n = pick();
      if (n.parent != null) n.mesh = r.nextInt(3) == 0 ? null : Mesh(geo, mat);
    default:
      if (r.nextInt(6) == 0) pick().addComponent(_Ticker());
  }
}

void main() {
  test('random edits leave the same items as the full walk', () async {
    for (var seed = 0; seed < 60; seed++) {
      final a = _World(true), b = _World(false);
      final ra = Random(seed), rb = Random(seed), n = Random(seed + 999);
      for (var frame = 0; frame < 150; frame++) {
        for (var k = n.nextInt(5); k > 0; k--) {
          _edit(a, ra);
          _edit(b, rb);
        }
        if (n.nextInt(40) == 0) await Future<void>.delayed(Duration.zero);
        a.pass();
        b.pass();
        expect(b.describe(), a.describe(), reason: 'seed $seed frame $frame');
      }
    }
  });

  test('a still world is not walked', () {
    final w = _World(false);
    final branch = Node();
    w.root.add(branch);
    for (var i = 0; i < 500; i++) {
      branch.add(Node(mesh: Mesh(w.geos[0], w.mats[0])));
    }
    final one = Node(mesh: Mesh(w.geos[1], w.mats[1]));
    w.root.add(one);
    for (var i = 0; i < 3; i++) {
      w.pass();
    }
    var before = Node.debugPrePassVisits;
    w.pass();
    expect(Node.debugPrePassVisits - before, 0);
    one.position = Vector3(1, 0, 0);
    before = Node.debugPrePassVisits;
    w.pass();
    expect(Node.debugPrePassVisits - before, 2, reason: 'the root and the node');
  });

  test('a component that updates keeps running, hidden too', () async {
    final w = _World(false);
    final t = _Ticker();
    final n = Node()..addComponent(t);
    w.root.add(Node()
      ..visible = false
      ..add(n));
    await Future<void>.delayed(Duration.zero);
    for (var i = 0; i < 5; i++) {
      w.pass();
    }
    expect(t.n, 5);
  });
}
