import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../data/scenery_records.dart';
import '../domain/scenery_presence.dart';

/// Cuánto de un parche se carga, según su distancia (`scenery_v2.md` §4):
///
/// - [detail]: nivel 0 y nivel 1 de todo;
/// - [mid]: solo el nivel 1;
/// - [far]: solo el nivel 1 de lo que se ve de muy lejos (las rocas
///   enormes: fin del fundido > [farOutEnd]).
enum PatchTier { detail, mid, far }

/// Registros con el fin del fundido más allá de esto siguen en [PatchTier.far]
/// (que empieza a 280 u del centro del parche: lo de menos alcance ya no se
/// ve ahí).
const farOutEnd = 180.0;

/// Una capa de objetos instanciados de `scenery.fmat` (piedras, árboles o
/// matas): un [InstancedMesh] por prototipo y nivel, con los objetos de
/// todos los parches cargados. Cada instancia decide en el shader cuánto
/// se ve (fundido por distancia y de entrada); aquí solo se agregan y se
/// quitan objetos cuando un parche aparece, cambia de [PatchTier] o se
/// olvida, o cuando cambia lo talado ([SceneryPresence]).
class InstanceLayer {
  InstanceLayer(
    this.material,
    List<({MeshData lod0, MeshData lod1})> meshes, {
    required String name,
    required bool shadows,
    this.firstPrototype = 0,
  }) : _prototypes = meshes.length,
       root = Node(name: name) {
    for (var lod = 0; lod < 2; lod++) {
      for (final m in meshes) {
        final slots = _Slots(
          InstancedMesh(
            geometry: MeshGeometry.fromMeshData(lod == 0 ? m.lod0 : m.lod1),
            material: material,
            cullInstances: true,
          ),
          lod,
        );
        _slots.add(slots);
        root.add(
          Node(name: '$name-lod$lod')
            ..addComponent(InstancedMeshComponent(slots.mesh))
            ..shadowCastingMode =
                shadows ? ShadowCastingMode.on : ShadowCastingMode.off,
        );
      }
    }
  }

  final PreprocessedMaterial material;
  final Node root;

  /// Prototipo (de los registros) de la primera malla de [meshes].
  final int firstPrototype;
  final int _prototypes;

  /// [_prototypes] del nivel 0 y luego los del nivel 1.
  final List<_Slots> _slots = [];
  final Map<Object, _Entry> _entries = {};

  /// Objetos del nivel 1 cargados.
  int get count => _slots
      .skip(_prototypes)
      .fold(0, (n, s) => n + s.mesh.instanceCount);

  Iterable<Object> get keys => _entries.keys;

  bool contains(Object key) => _entries.containsKey(key);

  PatchTier? tierOf(Object key) => _entries[key]?.tier;

  /// Agrega los objetos [records] (con sus [ids]) del parche [key],
  /// nacidos en [born] (reloj `clock`).
  void put(Object key, Float32List records, Int64List ids,
      {required double born,
      required PatchTier tier,
      SceneryPresence? presence}) {
    remove(key);
    if (ids.isEmpty) return;
    final e = _Entry(records, ids, born, tier);
    _entries[key] = e;
    _add(key, e, presence);
  }

  void setTier(Object key, PatchTier tier, SceneryPresence? presence) {
    final e = _entries[key];
    if (e == null || e.tier == tier) return;
    _clear(key, e);
    e.tier = tier;
    _add(key, e, presence);
  }

  /// Vuelve a preguntar qué queda en pie en [key].
  void refresh(Object key, SceneryPresence? presence) {
    final e = _entries[key];
    if (e == null) return;
    _clear(key, e);
    _add(key, e, presence);
  }

  void remove(Object key) {
    final e = _entries.remove(key);
    if (e != null) _clear(key, e);
  }

  void _add(Object key, _Entry e, SceneryPresence? presence) {
    final r = e.records;
    for (var i = 0; i < e.ids.length; i++) {
      final off = i * recordStride;
      final k = presence?.scaleOf(e.ids[i]) ?? 1.0;
      if (k <= 0) continue;
      final proto = prototypeOf(r, off) - firstPrototype;
      if (proto < 0 || proto >= _prototypes) continue;
      if (e.tier == PatchTier.far && r[off + 18] <= farOutEnd) continue;
      if (e.tier == PatchTier.detail) {
        _slots[proto].add(key, r, off, e.born, k);
        e.used.add(proto);
      }
      _slots[_prototypes + proto].add(key, r, off, e.born, k);
      e.used.add(_prototypes + proto);
    }
  }

  void _clear(Object key, _Entry e) {
    for (final s in e.used) {
      _slots[s].removeKey(key);
    }
    e.used.clear();
  }
}

class _Entry {
  _Entry(this.records, this.ids, this.born, this.tier);

  final Float32List records;
  final Int64List ids;
  final double born;
  PatchTier tier;

  /// Qué mallas tienen objetos de este parche.
  final Set<int> used = {};
}

/// Las instancias de una malla y de qué parche es cada una.
class _Slots {
  _Slots(this.mesh, this.lod);

  final InstancedMesh mesh;
  final int lod;
  final List<Object> _keys = [];
  final List<Float32List> _records = [];
  final List<int> _offsets = [];
  final List<double> _borns = [];
  final List<double> _scales = [];
  final Float32List _attrs = Float32List(recordAttributesLength);

  void add(Object key, Float32List r, int off, double born, double scale) {
    mesh.addInstance(_matrix(r, off, scale));
    _keys.add(key);
    _records.add(r);
    _offsets.add(off);
    _borns.add(born);
    _scales.add(scale);
    _setAttributes(mesh.instanceCount - 1);
  }

  /// Quita las instancias de [key] pasando las últimas a sus lugares.
  void removeKey(Object key) {
    for (var slot = _keys.length - 1; slot >= 0; slot--) {
      if (_keys[slot] != key) continue;
      final last = _keys.length - 1;
      if (slot != last) {
        _keys[slot] = _keys[last];
        _records[slot] = _records[last];
        _offsets[slot] = _offsets[last];
        _borns[slot] = _borns[last];
        _scales[slot] = _scales[last];
        mesh.setInstanceTransform(
            slot, _matrix(_records[slot], _offsets[slot], _scales[slot]));
        _setAttributes(slot);
      }
      mesh.removeInstanceAt(last);
      _keys.removeLast();
      _records.removeLast();
      _offsets.removeLast();
      _borns.removeLast();
      _scales.removeLast();
    }
  }

  void _setAttributes(int slot) {
    final r = _records[slot], off = _offsets[slot] + recordAttributesOffset;
    for (var i = 0; i < recordAttributesLength; i++) {
      _attrs[i] = r[off + i];
    }
    _attrs[0] = _borns[slot];
    _attrs[3] = lod.toDouble();
    mesh.setInstanceAttributes(slot, _attrs);
  }
}

/// La matriz del registro en [off], achicada [scale] alrededor de su pie
/// (lo que rebrota).
vm.Matrix4 _matrix(Float32List r, int off, double scale) {
  final m = vm.Matrix4.fromFloat32List(
      Float32List.fromList(Float32List.sublistView(r, off, off + 16)));
  if (scale != 1) {
    for (var i = 0; i < 12; i++) {
      m.storage[i] *= scale;
    }
  }
  return m;
}
