import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../building/domain/build_state.dart';
import '../../world/presentation/world_game.dart' show NameTag;
import '../domain/craft_crew.dart';
import '../domain/craft_trips.dart';
import '../domain/helper_jobs.dart';

/// Lo que se ve de las ayudantes que fabrican (`granja.md` §9.7): adónde
/// caminan (la pieza que dice [CraftCrew], como punto del mundo), el
/// bulto y el cartelito. Los paseos los mueven `StableWalkers` y
/// `FarmHandsView`.
class FarmCrafting {
  FarmCrafting(this.scene, this.build) {
    _bundles = InstancedMesh(
      geometry: MeshGeometry.fromMeshData(_cube()),
      material: PhysicallyBasedMaterial()
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
        ..vertexColorWeight = 1
        ..roughnessFactor = 0.9,
      cullInstances: true,
    );
    _root.add(Node(name: 'bultos')
      ..addComponent(InstancedMeshComponent(_bundles))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds);
    scene.add(_root);
  }

  final Scene scene;
  final BuildState Function() build;

  /// Los viajes (sin motor gráfico).
  final CraftCrew crew = CraftCrew();

  final Node _root = Node(name: 'granja-fabricar');
  late final InstancedMesh _bundles;
  double _t = 0;

  /// Adónde va [who] (ver [CraftCrew.target]), como punto del mundo.
  vm.Vector3? point(String who, String name, int seed, int base,
      Set<FarmJob> jobs, {required bool mine}) {
    crew.chests = (b) => [for (final (id, _) in build().chestsOf(b)) id];
    return _pieceAt(crew.target(who, name, seed, base, jobs, mine: mine));
  }

  /// Cada cuadro: el reloj de los viajes y los bultos de [shown].
  void update(double dt, Iterable<({String who, vm.Vector3 at})> shown) {
    _t += dt;
    crew.tick(dt);
    _draw(shown);
  }

  /// Los cartelitos (≤ 10 u de [camera], tope 6): «Lila · Lingote».
  List<NameTag> tags(
      Iterable<({String who, vm.Vector3 at})> shown, vm.Vector3 camera) {
    final out = <({double d, NameTag tag})>[];
    for (final s in shown) {
      final t = crew.tripOf(s.who);
      if (t == null) continue;
      final d = s.at.distanceTo(camera);
      if (d > CraftTrips.labelReach) continue;
      out.add((
        d: d,
        tag: (
          at: s.at + s.at.normalized() * 0.32,
          name: t.label,
          far: CraftTrips.labelReach,
        ),
      ));
    }
    out.sort((a, b) => a.d.compareTo(b.d));
    return [for (final o in out.take(CraftTrips.maxLabels)) o.tag];
  }

  void dispose() => _root.parent?.remove(_root);

  vm.Vector3? _pieceAt(int? id) {
    final b = build();
    final p = id == null ? null : b.pieces[id];
    final base = p == null ? null : b.bases[p.base];
    if (p == null || base == null) return null;
    // Delante de la pieza, del lado del centro de la base.
    final at = base.frame.toWorld(p.x, p.z, p.h);
    final toCenter = base.center - at;
    toCenter.addScaled(at.normalized(), -toCenter.dot(at.normalized()));
    if (toCenter.length2 > 1e-8) at.addScaled(toCenter.normalized(), 0.35);
    return at;
  }

  // ── El bulto ────────────────────────────────────────────────────

  final List<vm.Matrix4> _mats = [];
  final List<String> _order = [];

  static vm.Vector3 _color(CraftStation k) => switch (k) {
        CraftStation.kiln => vm.Vector3(0.36, 0.30, 0.26),
        CraftStation.anvil => vm.Vector3(0.42, 0.45, 0.50),
        CraftStation.loom => vm.Vector3(0.80, 0.76, 0.66),
        CraftStation.bench => vm.Vector3(0.45, 0.28, 0.14),
        CraftStation.woodpile => vm.Vector3(0.52, 0.34, 0.18),
        CraftStation.haul => vm.Vector3(0.62, 0.5, 0.32),
      };

  void _draw(Iterable<({String who, vm.Vector3 at})> shown) {
    final want = <({String who, vm.Vector3 at, CraftStation k})>[
      for (final s in shown)
        if (crew.tripOf(s.who) case final t? when t.carrying)
          (who: s.who, at: s.at, k: t.kind),
    ];
    final ids = [for (final w in want) '${w.who}:${w.k.index}'];
    if (!_same(ids)) {
      _order
        ..clear()
        ..addAll(ids);
      _bundles.clearInstances();
      for (final w in want) {
        final c = _color(w.k);
        _bundles.addInstance(vm.Matrix4.zero(),
            color: vm.Vector4(c.x, c.y, c.z, 1));
      }
      while (_mats.length < want.length) {
        _mats.add(vm.Matrix4.zero());
      }
    }
    if (want.isEmpty) return;
    for (var i = 0; i < want.length; i++) {
      final up = want[i].at.normalized();
      // Sobre el lomo o en los brazos: un poco arriba del centro.
      final at = want[i].at + up * 0.16;
      final ref = up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
      final e = up.cross(ref)..normalize();
      final n = up.cross(e)..normalize();
      final s = 0.05 + 0.006 * math.sin(_t * 3 + i);
      final st = _mats[i].storage;
      st
        ..[0] = e.x * s
        ..[1] = e.y * s
        ..[2] = e.z * s
        ..[3] = 0
        ..[4] = up.x * s * 0.8
        ..[5] = up.y * s * 0.8
        ..[6] = up.z * s * 0.8
        ..[7] = 0
        ..[8] = n.x * s
        ..[9] = n.y * s
        ..[10] = n.z * s
        ..[11] = 0
        ..[12] = at.x
        ..[13] = at.y
        ..[14] = at.z
        ..[15] = 1;
    }
    _bundles.updateInstanceTransforms((out) {
      for (var i = 0; i < out.length && i < _mats.length; i++) {
        out[i].setFrom(_mats[i]);
      }
    }, recomputeWinding: false);
  }

  bool _same(List<String> ids) {
    if (ids.length != _order.length) return false;
    for (var i = 0; i < ids.length; i++) {
      if (ids[i] != _order[i]) return false;
    }
    return true;
  }

  /// Un cubito de lado 1 centrado, con normales por cara.
  static MeshData _cube() {
    final pos = <double>[], nor = <double>[], col = <double>[], uv = <double>[];
    final idx = <int>[];
    const faces = [
      [1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, 1], [0, 0, -1],
    ];
    for (final f in faces) {
      final n = vm.Vector3(f[0].toDouble(), f[1].toDouble(), f[2].toDouble());
      final a = n.x.abs() > 0.5 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
      final b = n.cross(a);
      final base = pos.length ~/ 3;
      for (final (sa, sb) in const [(-1, -1), (1, -1), (1, 1), (-1, 1)]) {
        final p = n * 0.5 + a * (0.5 * sa) + b * (0.5 * sb);
        pos.addAll([p.x, p.y, p.z]);
        nor.addAll([n.x, n.y, n.z]);
        col.addAll([1, 1, 1, 1]);
        uv.addAll([0, 0]);
      }
      // Orden según la normal (que mire hacia afuera).
      final c = a.cross(b).dot(n) > 0;
      idx.addAll(c
          ? [base, base + 1, base + 2, base, base + 2, base + 3]
          : [base, base + 2, base + 1, base, base + 3, base + 2]);
    }
    return MeshData.build(
      positions: Float32List.fromList(pos),
      normals: Float32List.fromList(nor),
      colors: Float32List.fromList(col),
      texCoords: Float32List.fromList(uv),
      indices: Uint16List.fromList(idx),
    );
  }
}
