import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../building/data/obra_fuse_worker.dart';
import '../../building/presentation/fused_geometry.dart';
import '../../building/data/piece_meshes.dart';
import '../../building/data/piece_records.dart';
import '../../building/domain/pieces.dart';
import '../../mount/data/mesh_arrays.dart' as mount;
import '../../resources/data/resource_meshes.dart';
import '../../scenery/data/mesh_arrays.dart';
import '../../scenery/data/scenery_records.dart';
import '../../scenery/presentation/instance_layer.dart';

/// Las casas de aldea de piezas (`aldeas_y_liga.md` §16.7): las mismas
/// mallas de construcción en una capa instanciada con dos niveles (la
/// pieza entera y su malla simple) que se funden entre 60 y 80 u. Recibe
/// qué mostrar; no decide nada.
class FolkHouseView {
  FolkHouseView._(this.scene, this.material, this.layer) {
    scene.add(layer.root);
  }

  /// [shareLook] engancha el material a la luz y la cámara del mundo
  /// (`WorldGame.shareSceneryLook`): sin la cámara el shader lo descarta.
  static Future<FolkHouseView> create(Scene scene,
      {required void Function(PreprocessedMaterial m) shareLook}) async {
    final material = await loadFmatMaterial('assets/materials/scenery.fmat');
    material.parameters
      ..setFloat('facet', 0.85)
      ..setVec2('lod_band', vm.Vector2(nearFadeStart, nearFadeEnd));
    shareLook(material);
    final meshes = <({MeshData lod0, MeshData lod1})?>[
      for (final p in Pieces.all)
        (
          lod0: _data(PieceMeshes.build(p.id)),
          lod1: _data(PieceMeshes.lod(p.id)),
        ),
      // Las plantas de las macetas: aquí no hay.
      null,
      null,
      for (final id in PieceRecords.leafIds) _pair(_data(PieceMeshes.doorLeaf(id))),
      _pair(_mount(ResourceMeshes.bed())),
    ];
    final layer = InstanceLayer(material, meshes,
        name: 'casas-aldea',
        shadowLods: const {0},
        lodBand: (nearFadeStart, nearFadeEnd));
    return FolkHouseView._(scene, material, layer);
  }

  /// Dónde se funde la pieza entera con su malla simple (u).
  static const nearFadeStart = 60.0, nearFadeEnd = 80.0;

  static ({MeshData lod0, MeshData lod1}) _pair(MeshData d) =>
      (lod0: d, lod1: d);

  static MeshData _data(MeshArrays m) => MeshData.build(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        texCoords: m.uvs,
        indices: m.indices,
      );

  static MeshData _mount(mount.MeshArrays m) {
    final pos = m.positions;
    return MeshData.build(
      positions: pos,
      normals: m.normals,
      colors: m.colors,
      texCoords: Float32List(pos.length ~/ 3 * 2),
      indices: m.indices,
    );
  }

  final Scene scene;
  final PreprocessedMaterial material;
  final InstanceLayer layer;

  /// Reloj del material (nacimientos de las instancias).
  double clock = 0;

  void update(double dt) {
    clock += dt;
    material.parameters.setFloat('clock', clock);
  }

  /// Pone (o cambia) los [count] registros de [key]: con la pieza entera
  /// ([near]) o solo la simple.
  void put(Object key, Float32List records, int count,
          {required double born, required bool near}) =>
      layer.put(key, records, Int64List(count),
          born: born, tier: near ? PatchTier.detail : PatchTier.mid);

  void setNear(Object key, bool near) {
    layer.setTier(key, near ? PatchTier.detail : PatchTier.mid, null);
    _setFusedNear(key, near);
  }

  bool contains(Object key) => layer.contains(key);

  void remove(Object key) {
    layer.remove(key);
    dropFused(key);
  }

  int get liveMeshes =>
      layer.liveMeshes + _fused.values.fold(0, (n, f) => n + f.on.length);

  void dispose() {
    for (final k in _fused.keys.toList()) {
      dropFused(k);
    }
    scene.remove(layer.root);
  }

  // ── Casas unidas (`construccion_v3.md` §10) ────────────────────────

  final Map<Object, _FusedHouse> _fused = {};

  /// Las que se están subiendo, de a un trozo por cuadro ([pumpFused]).
  final Map<Object, _FusedHouse> _incoming = {};

  bool hasFused(Object key) => _fused.containsKey(key);

  /// Encola la malla unida [m] de la casa [key] (marco [frame]): el nivel
  /// 0 (con sombra) de cerca y el 1 siempre, con el fundido de la capa.
  /// [ready] se llama cuando ya se dibuja.
  void putFused(Object key, vm.Matrix4 frame, PackedObra m,
      {required double born,
      required double fadeStart,
      required double fadeEnd,
      required bool near,
      required void Function() ready}) {
    _incoming[key] = _FusedHouse(
        frame.clone(), m, born, fadeStart, fadeEnd, near, ready);
  }

  /// Sube un trozo (lo llama la aldea cada cuadro).
  void pumpFused() {
    for (final t in _townsFar.values) {
      if (t.ready) continue;
      t.nodes.add(_node(t.mesh, t.mesh.meshes.far[t.nodes.length], 1.25));
      return;
    }
    if (_incoming.isEmpty) return;
    final key = _incoming.keys.first;
    final f = _incoming[key]!;
    if (f.buildOne(this)) return;
    _incoming.remove(key);
    final old = _fused.remove(key);
    if (!identical(old, f)) _detach(old);
    _fused[key] = f;
    _attach(f, f.near);
    if (f.pendingSwitch) {
      f.pendingSwitch = false;
    } else {
      f.ready();
    }
  }

  // ── Aldeas lejanas en pocas mallas (`rendimiento.md` §10.8) ────────

  final Map<Object, _FarTown> _townsFar = {};

  bool hasTown(Object key) => _townsFar[key]?.ready ?? false;

  /// Deja lista la malla [m] de la aldea entera (marco [frame]); se sube de
  /// a un trozo por cuadro y no se ve hasta [showTown].
  void putTown(Object key, vm.Matrix4 frame, PackedObra m,
          {required double fadeStart, required double fadeEnd}) =>
      _townsFar[key] =
          _FarTown(_FusedHouse(frame, m, -1e3, fadeStart, fadeEnd, false, () {}));

  /// Cambia entre la malla de la aldea y las de lejos de [houses], en el
  /// mismo cuadro. Las dos pintan lo mismo: no hay fundido que hacer.
  void showTown(Object key, bool on, Iterable<Object> houses) {
    final t = _townsFar[key];
    if (t == null || t.on == on) return;
    t.on = on;
    for (final n in t.nodes) {
      on ? layer.root.add(n) : layer.root.remove(n);
    }
    for (final h in houses) {
      for (final n in _fused[h]?.lod1 ?? const <Node>[]) {
        n.visible = !on;
      }
    }
  }

  void dropTown(Object key) {
    final t = _townsFar.remove(key);
    if (t == null || !t.on) return;
    t.nodes.forEach(layer.root.remove);
  }

  Node _node(_FusedHouse h, PackedChunk c, double lod) {
    final mesh = InstancedMesh(
        geometry: fusedGeometry(c),
        material: material)
      ..range = lodRange(material, lod.round(), (nearFadeStart, nearFadeEnd));
    final r = PieceRecords.record(h.frame, 0, moss: c.stone ? 0.35 : 0);
    final attrs = Float32List(recordAttributesLength);
    for (var i = 0; i < recordAttributesLength; i++) {
      attrs[i] = r[recordAttributesOffset + i];
    }
    attrs[0] = h.born;
    attrs[1] = h.fadeStart;
    attrs[2] = h.fadeEnd;
    attrs[3] = lod;
    mesh
      ..addInstance(h.frame)
      ..setInstanceAttributes(0, attrs);
    return Node(name: 'casa-unida-lod$lod')
      ..addComponent(InstancedMeshComponent(mesh))
      ..shadowCastingMode =
          lod == 0 ? ShadowCastingMode.on : ShadowCastingMode.off
      ..layers = RenderLayers.clouds;
  }

  void _setFusedNear(Object key, bool near) {
    _incoming[key]?.near = near;
    final f = _fused[key];
    if (f == null || f.near == near) return;
    f.near = near;
    if (f.complete) {
      _attach(f, near);
    } else {
      _incoming[key] ??= f..pendingSwitch = true;
    }
  }

  void _attach(_FusedHouse f, bool near) {
    final want = [...f.lod1, if (near) ...f.lod0];
    for (final n in f.on) {
      if (!want.contains(n)) layer.root.remove(n);
    }
    for (final n in want) {
      if (!f.on.contains(n)) layer.root.add(n);
    }
    f.on = want;
  }

  void _detach(_FusedHouse? f) {
    if (f == null) return;
    for (final n in f.on) {
      layer.root.remove(n);
    }
    f.on = const [];
  }

  void dropFused(Object key) {
    _incoming.remove(key);
    _detach(_fused.remove(key));
  }
}

class _FarTown {
  _FarTown(this.mesh);
  final _FusedHouse mesh;
  final List<Node> nodes = [];
  bool on = false;
  bool get ready => nodes.length == mesh.meshes.far.length;
}

class _FusedHouse {
  _FusedHouse(this.frame, this.meshes, this.born, this.fadeStart,
      this.fadeEnd, this.near, this.ready);

  final vm.Matrix4 frame;
  final PackedObra meshes;
  final double born, fadeStart, fadeEnd;
  bool near;
  final void Function() ready;
  bool pendingSwitch = false;
  final List<Node> lod0 = [], lod1 = [];
  List<Node> on = const [];

  /// Lo que hace falta para su distancia ya está subido.
  bool get complete =>
      lod1.length == meshes.far.length &&
      (!near || lod0.length == meshes.near.length);

  /// Sube el próximo trozo que falta (primero el nivel 1, que se ve
  /// siempre); false si ya estaba lo de su distancia.
  bool buildOne(FolkHouseView v) {
    if (lod1.length < meshes.far.length) {
      lod1.add(v._node(this, meshes.far[lod1.length], 1));
      return true;
    }
    if (near && lod0.length < meshes.near.length) {
      lod0.add(v._node(this, meshes.near[lod0.length], 0));
      return true;
    }
    return false;
  }
}
