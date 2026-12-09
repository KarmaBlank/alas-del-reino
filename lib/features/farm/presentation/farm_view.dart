import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../building/data/piece_meshes.dart';
import '../../building/domain/base_grid.dart';
import '../../scenery/data/mesh_arrays.dart';
import '../../scenery/presentation/instance_layer.dart';
import '../data/farm_meshes.dart';

/// Lo que se dibuja de la granja (`granja.md` §11): tierra arada,
/// cultivos y jaulas en una `InstancedMesh` por prototipo (el material de
/// la escenografía, con su fundido), y el recuadro de la azada. Recibe qué
/// mostrar; no decide nada.
class FarmView {
  FarmView._(this.scene, this.material, this.near, this.far) {
    root
      ..add(near.root)
      ..add(far.root);
    scene.add(root);
  }

  /// Prototipos (índice en las capas).
  static const soil = 0, leaves = 1, fruit = 2, cage = 3, stake = 4,
      border = 5;

  /// [shareLook] engancha el material a la luz y la **cámara** del mundo
  /// (`WorldGame.shareSceneryLook`). Es obligatorio: `scenery.fmat`
  /// funde cada instancia por su distancia a `camera`; sin ella la cámara
  /// queda en el centro del planeta, todo está a 12 500 u (más allá del
  /// fundido de 60–80 u) y el shader lo descarta: no se ve nada.
  static Future<FarmView> create(Scene scene,
      {required void Function(PreprocessedMaterial m) shareLook}) async {
    final material = await loadFmatMaterial('assets/materials/scenery.fmat');
    material.parameters
      ..setFloat('facet', 0.85)
      ..setVec2('lod_band', vm.Vector2(-2, -1));
    shareLook(material);
    final meshes = [
      _pair(FarmMeshes.soil()),
      _pair(PieceMeshes.plantLeaves()),
      _pair(PieceMeshes.plantFruit()),
      _pair(FarmMeshes.cage()),
      _pair(FarmMeshes.stake()),
      _pair(FarmMeshes.border()),
    ];
    // Cerca con sombra; lejos sin sombra. Nada entra al reflejo (§11).
    final near = InstanceLayer(material, meshes,
        name: 'granja-cerca', singleLod: true, shadowLods: const {1});
    final far =
        InstanceLayer(material, meshes, name: 'granja-lejos', singleLod: true);
    return FarmView._(scene, material, near, far);
  }

  static ({MeshData lod0, MeshData lod1}) _pair(MeshArrays m) {
    final d = _data(m);
    return (lod0: d, lod1: d);
  }

  static MeshData _data(MeshArrays m) => MeshData.build(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        texCoords: m.uvs,
        indices: m.indices,
      );

  final Scene scene;
  final PreprocessedMaterial material;
  final InstanceLayer near, far;
  final Node root = Node(name: 'granja');

  /// Reloj del material (nacimientos de las instancias).
  double clock = 0;

  void update(double dt) {
    clock += dt;
    material.parameters.setFloat('clock', clock);
  }

  /// Pone (o cambia) [count] registros bajo la clave [key].
  void put(Object key, Float32List records, int count,
      {required bool shadow, required double born}) {
    (shadow ? far : near).remove(key);
    if (count == 0) {
      (shadow ? near : far).remove(key);
      return;
    }
    (shadow ? near : far).put(key, records, Int64List(count),
        born: born, tier: PatchTier.detail);
  }

  void remove(Object key) {
    near.remove(key);
    far.remove(key);
  }

  Iterable<Object> get keys => {...near.keys, ...far.keys};

  int get liveMeshes => near.liveMeshes + far.liveMeshes;

  // ── Recuadro de la azada, la semilla o la regadera (§4.2) ──────────

  Node? _preview;
  int _previewSig = 0;
  static final _previewMat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..vertexColorWeight = 1;

  /// Muestra placas sobre las celdas: cada una con su centro, sus ejes
  /// (x, arriba, z) y si se puede (verde) o no (naranja). [sig] cambia
  /// cuando cambia lo que se muestra (si no, no se rearma).
  void showCells(
      List<({vm.Vector3 at, vm.Vector3 x, vm.Vector3 up, vm.Vector3 z, bool ok})>
          cells,
      int sig) {
    if (cells.isEmpty) {
      if (_preview != null) root.remove(_preview!);
      _preview = null;
      _previewSig = 0;
      return;
    }
    if (_preview != null && sig == _previewSig) return;
    _previewSig = sig;
    if (_preview != null) root.remove(_preview!);
    final origin = cells.first.at.clone();
    final b = MeshBuilder();
    // La placa cubre la celda (0,7 u desde la obra ×1,75), con un margen.
    const h = BaseRules.cell / 2 - 0.03, lift = 0.07;
    for (final c in cells) {
      // El «no» en rojo intenso y más opaco: el naranja translúcido no se
      // leía sobre la arena ni la nieve (prueba del 2026-12-08).
      final color =
          c.ok ? vm.Vector3(0.45, 1, 0.5) : vm.Vector3(0.95, 0.12, 0.08);
      final alpha = c.ok ? 0.4 : 0.6;
      final o = c.at - origin + c.up * lift;
      final ids = [
        for (final (sx, sz) in const [(-1.0, -1.0), (-1.0, 1.0), (1.0, 1.0), (1.0, -1.0)])
          b.vertex(o + c.x * (sx * h) + c.z * (sz * h), c.up, color, alpha),
      ];
      b
        ..triangle(ids[0], ids[1], ids[2])
        ..triangle(ids[0], ids[2], ids[3]);
      // Borde oscuro de la placa: se ve sobre cualquier suelo.
      const e = 0.035;
      final edge = c.ok ? vm.Vector3(0.05, 0.3, 0.08) : vm.Vector3(0.3, 0.02, 0.01);
      final corners = [
        for (final (sx, sz) in const [(-1.0, -1.0), (-1.0, 1.0), (1.0, 1.0), (1.0, -1.0)])
          (o + c.x * (sx * h) + c.z * (sz * h),
              o + c.x * (sx * (h - e)) + c.z * (sz * (h - e))),
      ];
      for (var k = 0; k < 4; k++) {
        final (p0, q0) = corners[k];
        final (p1, q1) = corners[(k + 1) % 4];
        final up = c.up * 0.002;
        final v = [
          b.vertex(p0 + up, c.up, edge, 0.85),
          b.vertex(p1 + up, c.up, edge, 0.85),
          b.vertex(q1 + up, c.up, edge, 0.85),
          b.vertex(q0 + up, c.up, edge, 0.85),
        ];
        // Las dos caras (la cinta no sabe de qué lado se mira).
        b
          ..triangle(v[0], v[1], v[2])
          ..triangle(v[0], v[2], v[3])
          ..triangle(v[0], v[2], v[1])
          ..triangle(v[0], v[3], v[2]);
      }
    }
    final geo = MeshGeometry.fromMeshData(_data(b.build()));
    _preview = Node(name: 'granja-recuadro', mesh: Mesh(geo, _previewMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..localTransform = vm.Matrix4.translation(origin);
    root.add(_preview!);
  }

  void dispose() => root.parent?.remove(root);
}
