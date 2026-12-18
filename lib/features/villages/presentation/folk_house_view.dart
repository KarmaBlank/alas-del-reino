import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../building/data/obra_mesh.dart';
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
        name: 'casas-aldea', shadowLods: const {0});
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
    final f = _fused[key];
    if (f != null) _attach(f, near);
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

  bool hasFused(Object key) => _fused.containsKey(key);

  /// Pone la malla unida [m] de la casa [key] (marco [frame]): el nivel 0
  /// (con sombra) de cerca y el 1 siempre, con el fundido de la capa.
  void putFused(Object key, vm.Matrix4 frame, FusedObra m,
      {required double born,
      required double fadeStart,
      required double fadeEnd,
      required bool near}) {
    dropFused(key);
    Node? node(MeshArrays? a, int lod, {required bool stone}) {
      if (a == null) return null;
      final mesh = InstancedMesh(
          geometry: MeshGeometry.fromMeshData(_data(a)), material: material);
      final r = PieceRecords.record(frame, 0, moss: stone ? 0.35 : 0);
      final attrs = Float32List(recordAttributesLength);
      for (var i = 0; i < recordAttributesLength; i++) {
        attrs[i] = r[recordAttributesOffset + i];
      }
      attrs[0] = born;
      attrs[1] = fadeStart;
      attrs[2] = fadeEnd;
      attrs[3] = lod.toDouble();
      mesh
        ..addInstance(frame)
        ..setInstanceAttributes(0, attrs);
      return Node(name: 'casa-unida-lod$lod')
        ..addComponent(InstancedMeshComponent(mesh))
        ..shadowCastingMode =
            lod == 0 ? ShadowCastingMode.on : ShadowCastingMode.off
        ..layers = RenderLayers.clouds;
    }

    final f = _FusedHouse(
      [
        ?node(m.stoneNear, 0, stone: true),
        ?node(m.plainNear, 0, stone: false),
      ],
      [
        ?node(m.stoneFar, 1, stone: true),
        ?node(m.plainFar, 1, stone: false),
      ],
    );
    _fused[key] = f;
    _attach(f, near);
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

  void dropFused(Object key) {
    final f = _fused.remove(key);
    if (f == null) return;
    for (final n in f.on) {
      layer.root.remove(n);
    }
  }
}

class _FusedHouse {
  _FusedHouse(this.lod0, this.lod1);
  final List<Node> lod0, lod1;
  List<Node> on = const [];
}
