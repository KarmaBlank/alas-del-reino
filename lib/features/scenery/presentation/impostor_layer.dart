import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/gpu.dart' as gpu;
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/domain/terrain_lod.dart';
import '../data/impostor_baker.dart';
import '../data/scenery_placement.dart' show treeOutEnd, treeOutStart;
import '../data/scenery_records.dart';
import '../domain/scenery_presence.dart';
import 'instance_layer.dart' show sceneryMatrix, sceneryScratch;

/// Impostores de los árboles (`scenery_v2.md` §5): un cuadro por árbol
/// con su imagen del atlas (`impostor.fmat`), de los 110–125 u (donde
/// sale el árbol simple, [treeOutStart]–[treeOutEnd]) hasta los 820–900 u.
///
/// **Pocas** [InstancedMesh] para todos (§13: cada malla es un dibujo por
/// pase), sin recorte por instancia (son decenas de miles y cada una
/// cuesta dos triángulos) y sin sombra. Los parches se agregan y se
/// quitan de a uno (las últimas instancias pasan a los lugares libres),
/// sin rearmar la malla.
///
/// Repartidos en [buckets] mallas por parche (§23): el motor rehace los
/// datos de **todas** las instancias de una malla cuando cambia una sola,
/// y con una única malla de ~55 000 eso costaba 10–15 ms en cada cuadro
/// en que entraba o salía un parche (al llegar a un lugar nuevo, decenas
/// de cuadros seguidos).
class ImpostorLayer {
  /// [geometry] arma el cuadro: **uno por malla**. Con la misma geometría en
  /// todas, la pasada de profundidad del motor las junta en un solo dibujo y
  /// para eso copia y sube los datos de todas las instancias (~20 000) en
  /// cada cuadro, en vez de usar los que ya están en la GPU
  /// (`rendimiento.md` §4.9).
  ImpostorLayer._(
      this.material, this._tiles, MeshGeometry Function() geometry) {
    for (var i = 0; i < buckets; i++) {
      final b = _Bucket(_AlwaysVisibleMesh(geometry(), material));
      _buckets.add(b);
      root.add(
        Node(name: 'impostors-$i')
          ..addComponent(InstancedMeshComponent(b.mesh))
          // De canto al sol, la sombra de un cuadro sería una raya; la
          // sombra lejana ya la da la copa oscura de la imagen.
          ..shadowCastingMode = ShadowCastingMode.off,
      );
    }
  }

  /// Cuántas mallas (dibujos por pase) se reparten los parches: con 8,
  /// un parche que cambia rehace ~1/8 de las instancias (~1–2 ms en el
  /// peor caso) y se pagan 7 dibujos más por pase.
  static const buckets = 8;

  /// [atlas]: los impostores de los prototipos de árbol, en orden (el
  /// prototipo es el índice de su cuadro).
  static Future<ImpostorLayer> create(ImpostorAtlas atlas) async {
    final material = await loadFmatMaterial('assets/materials/impostor.fmat');
    const sampling = TextureSampling(
      // Que las vistas no se mezclen con las vecinas al achicarse.
      maxMipmapLevels: 4,
      addressMode: gpu.SamplerAddressMode.clampToEdge,
    );
    final color = Texture2D.fromPixels(atlas.color, atlas.width, atlas.height,
        content: TextureContent.data, sampling: sampling);
    final normal = Texture2D.fromPixels(
        atlas.normal, atlas.width, atlas.height,
        content: TextureContent.data, sampling: sampling);
    material.parameters
      ..setTexture('impostor_color', color.gpuTexture,
          sampler: color.sampledSampler)
      ..setTexture('impostor_normal', normal.gpuTexture,
          sampler: normal.sampledSampler)
      ..setVec2('frame_uv',
          vm.Vector2(atlas.frame / atlas.width, atlas.frame / atlas.height))
      ..setFloat('facet', 0.3)
      // Entra donde se va el árbol simple.
      ..setVec2('near_band', vm.Vector2(treeOutStart, treeOutEnd));
    var reach = 1.0;
    final tiles = <Float32List>[];
    for (final t in atlas.tiles) {
      reach = math.max(reach, t.center.length + t.radius);
      tiles.add(Float32List.fromList([
        t.radius,
        t.x / atlas.width,
        t.y / atlas.height,
        t.center.x,
        t.center.y,
        t.center.z,
      ]));
    }
    // La esquina va en uv; la posición solo da un volumen (no se recorta).
    final r = reach;
    MeshGeometry geometry() => MeshGeometry.fromMeshData(MeshData.build(
      positions: Float32List.fromList(
          [-r, -0.2 * r, -r, r, 2 * r, r, r, 0, -r, -r, 0, r]),
      normals: Float32List.fromList([0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1]),
      texCoords: Float32List.fromList([-1, -1, 1, -1, 1, 1, -1, 1]),
      indices: const [0, 1, 2, 0, 2, 3],
    ));
    return ImpostorLayer._(material, tiles, geometry);
  }

  final PreprocessedMaterial material;
  final List<_Bucket> _buckets = [];

  /// Por prototipo: radio, esquina (uv) y centro de la esfera.
  final List<Float32List> _tiles;
  final Node root = Node(name: 'impostor-layer');

  final Map<PatchKey, ({Float32List records, Int64List ids, double born})>
      _patches = {};
  final Float32List _attrs = Float32List(12);

  int get count => _buckets.fold(0, (n, b) => n + b.mesh.instanceCount);

  /// Las instancias de cada malla (para las pruebas y `debugStats`).
  List<int> get bucketCounts =>
      [for (final b in _buckets) b.mesh.instanceCount];

  bool contains(PatchKey key) => _patches.containsKey(key);

  Iterable<PatchKey> get keys => _patches.keys;

  _Bucket _bucketOf(PatchKey key) => _buckets[key.hashCode % buckets];

  /// Los cambios se anotan y llegan a las mallas en [flush], de a una
  /// malla por cuadro: si en un cuadro entraban parches de todas, se
  /// rehacían todas (~55 000 instancias) igual que con una sola.
  void put(PatchKey key, Float32List records, Int64List ids,
      {required double born, SceneryPresence? presence}) {
    _patches[key] = (records: records, ids: ids, born: born);
    _bucketOf(key).pending[key] = presence;
  }

  void remove(PatchKey key) {
    if (_patches.remove(key) != null) _bucketOf(key).pending[key] = null;
  }

  /// Vuelve a preguntar qué queda en pie en [key].
  void refresh(PatchKey key, SceneryPresence? presence) {
    if (!_patches.containsKey(key)) return;
    _bucketOf(key).pending[key] = presence;
  }

  int _turn = 0;

  /// Lleva a su malla los cambios pendientes de una sola malla (la
  /// siguiente que tenga); una vez por cuadro. [all]: todas (al cargar).
  void flush({bool all = false}) {
    for (var i = 0; i < buckets; i++) {
      final b = _buckets[(_turn + i) % buckets];
      if (b.pending.isEmpty) continue;
      final work = Map.of(b.pending);
      b.pending.clear();
      for (final e in work.entries) {
        _drop(e.key);
        if (_patches.containsKey(e.key)) _add(e.key, e.value);
      }
      if (!all) {
        _turn = (_turn + i + 1) % buckets;
        return;
      }
    }
  }

  /// Si quedan cambios sin llevar a las mallas.
  bool get pending => _buckets.any((b) => b.pending.isNotEmpty);

  void _add(PatchKey key, SceneryPresence? presence) {
    final p = _patches[key]!;
    final b = _bucketOf(key);
    b.shown[key] = (records: p.records, born: p.born);
    final r = p.records;
    for (var i = 0; i < p.ids.length; i++) {
      final off = i * recordStride;
      final proto = prototypeOf(r, off);
      if (proto >= _tiles.length) continue;
      final k = presence?.scaleOf(p.ids[i]) ?? 1.0;
      if (k <= 0) continue;
      final slot = b.mesh.addInstance(sceneryMatrix(r, off, k, sceneryScratch));
      b.owner.add(key);
      b.offOf.add(off);
      b.scaleOf.add(k);
      _setAttributes(b, slot, p.records, off, p.born);
      (b.where[key] ??= []).add(slot);
    }
  }

  /// Quita las instancias de [key]: las últimas de su malla pasan a sus
  /// lugares.
  void _drop(PatchKey key) {
    final b = _bucketOf(key);
    b.shown.remove(key);
    final mine = b.where.remove(key);
    if (mine == null) return;
    mine.sort();
    for (final slot in mine.reversed) {
      final last = b.owner.length - 1;
      if (slot != last) {
        final moved = b.where[b.owner[last]]!;
        moved[moved.indexOf(last)] = slot;
        final owner = b.owner[slot] = b.owner[last];
        final off = b.offOf[slot] = b.offOf[last];
        final k = b.scaleOf[slot] = b.scaleOf[last];
        // La que se mueve nunca es de [key]: su dueño sigue en la malla.
        final rec = b.shown[owner]!;
        b.mesh.setInstanceTransform(
            slot, sceneryMatrix(rec.records, off, k, sceneryScratch));
        _setAttributes(b, slot, rec.records, off, rec.born);
      }
      b.mesh.removeInstanceAt(last);
      b.owner.removeLast();
      b.offOf.removeLast();
      b.scaleOf.removeLast();
    }
  }
}

/// Una de las mallas de [ImpostorLayer] y lo que sabe de sus instancias.
class _Bucket {
  _Bucket(this.mesh);

  final _AlwaysVisibleMesh mesh;

  /// De qué parche es cada instancia (en el orden de la malla), y su
  /// registro y escala: al moverla se rearma de ahí (sin guardar una
  /// matriz ni una lista por instancia).
  final List<PatchKey> owner = [];
  final List<int> offOf = [];
  final List<double> scaleOf = [];

  /// Dónde está cada instancia de cada parche.
  final Map<PatchKey, List<int>> where = {};

  /// Los parches que están en la malla, con lo que se usó para ponerlos
  /// (el de [ImpostorLayer] puede ir adelantado mientras hay cambios
  /// pendientes).
  final Map<PatchKey, ({Float32List records, double born})> shown = {};

  /// Cambios por llevar a la malla: parche → presencia (lo saca si ya no
  /// está en la capa).
  final Map<PatchKey, SceneryPresence?> pending = {};
}

extension on ImpostorLayer {
  void _setAttributes(
      _Bucket b, int slot, Float32List r, int off, double born) {
    final t = _tiles[prototypeOf(r, off)];
    _attrs
      ..[0] = born
      ..[1] = t[0]
      ..[2] = t[1]
      ..[3] = t[2]
      ..[4] = r[off + 20]
      ..[5] = r[off + 21]
      ..[6] = r[off + 22]
      // §24.1: cuánto se mece y su alto en el modelo (el viento del
      // impostor, igual que el de la malla).
      ..[7] = r[off + 27]
      ..[8] = t[3]
      ..[9] = t[4]
      ..[10] = t[5]
      ..[11] = r[off + 24];
    b.mesh.setInstanceAttributes(slot, _attrs);
  }
}

/// Una malla que el motor nunca recorta: los impostores rodean a la
/// cámara, y así no recalcula la caja de decenas de miles de instancias
/// cada vez que cambia un parche.
class _AlwaysVisibleMesh extends InstancedMesh {
  _AlwaysVisibleMesh(MeshGeometry geometry, PreprocessedMaterial material)
    : super(geometry: geometry, material: material);

  static final _everything = vm.Aabb3.minMax(
      vm.Vector3.all(-1e6), vm.Vector3.all(1e6));

  @override
  vm.Aabb3? get aggregateBounds => _everything;
}
