import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../planet/presentation/terrain_look.dart';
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
///
/// Cada malla es un dibujo por pase (escena, profundidad, sombras,
/// reflejo; `scenery_v2.md` §13), así que:
/// - una malla sin instancias sale de la escena;
/// - con un solo nivel ([singleLod]) todo va a una malla que solo se
///   desvanece a lo lejos (matas y piedras);
/// - [shadowLods] y [reflectLods] dicen qué niveles dan sombra y entran en
///   el reflejo del agua;
/// - con [shadowProxy], la sombra la da un sustituto: la malla simple
///   (pocas tarjetas grandes) que solo se dibuja en el mapa de sombras,
///   entera de cerca (§14). Así la copa de cerca, con sus cientos de
///   tarjetas, no se paga en las cuatro cascadas.
class InstanceLayer {
  InstanceLayer(
    this.material,
    List<({MeshData lod0, MeshData lod1})?> meshes, {
    required String name,
    this.singleLod = false,
    Set<int> shadowLods = const {},
    Set<int> reflectLods = const {},
    this.firstPrototype = 0,
    this.shadowProxy = false,
    bool cullInstances = true,
    double boundsPad = 0,
    (double, double)? lodBand,
  }) : _prototypes = meshes.length,
       root = Node(name: name) {
    for (var lod = 0; lod < 3; lod++) {
      for (final m in meshes) {
        // Con un solo nivel, las mallas del nivel 0 hacen de nivel 1 (el
        // que se va a lo lejos) y el nivel 0 queda sin mallas. El nivel 2
        // es el sustituto de sombra.
        // Un prototipo sin malla (null) no se dibuja en esta capa (las
        // matas sin fruta en la de las bayas).
        final geometry = m == null
            ? null
            : switch (lod) {
                0 => singleLod ? null : m.lod0,
                1 => singleLod ? m.lod0 : m.lod1,
                _ => shadowProxy ? m.lod1 : null,
              };
        if (geometry == null) {
          _slots.add(null);
          continue;
        }
        final geo = MeshGeometry.fromMeshData(geometry);
        // Las matas que miran a la cámara (`vegetacion_matematica.md`
        // §3.10) tienen la posición en su centro: la caja del motor queda
        // corta por media mata y el recorte las comería en el borde.
        final box = geo.localBounds;
        if (boundsPad > 0 && box != null) {
          final pad = vm.Vector3.all(boundsPad);
          final lo = box.min - pad, hi = box.max + pad;
          final c = (lo + hi) * 0.5;
          geo.setLocalBounds(vm.Aabb3.minMax(lo, hi), vm.Sphere.centerRadius(c, (hi - c).length));
        }
        final mesh = InstancedMesh(
          geometry: geo,
          material: material,
          // Sin recorte por instancia si la capa cuelga de un nodo que se
          // mueve (la obra del lomo, `colosales.md` §11.3).
          cullInstances: cullInstances,
        );
        if (lodBand != null) mesh.range = lodRange(material, lod, lodBand);
        final node = Node(name: '$name-lod$lod')
          ..addComponent(InstancedMeshComponent(mesh))
          ..shadowCastingMode = lod == 2
              ? ShadowCastingMode.shadowsOnly
              : shadowLods.contains(lod)
              ? ShadowCastingMode.on
              : ShadowCastingMode.off;
        // Fuera del reflejo del agua (la capa que el espejo no mira, como
        // las criaturas).
        if (lod == 2 || !reflectLods.contains(lod)) {
          node.layers = RenderLayers.clouds;
        }
        _slots.add(_Slots(mesh, node, root, lod));
      }
    }
  }

  final PreprocessedMaterial material;
  final Node root;
  final bool singleLod;
  final bool shadowProxy;

  /// Si el objeto del registro en [off] no se dibuja por el suelo picado
  /// (`picar.md` §1). Null: esta capa no lo mira (los árboles).
  bool Function(Float32List records, int off)? cutAt;

  /// Cuánto más se achica el objeto [id], además de lo talado (la fruta
  /// sacudida, `recursos.md` §5.7.1). Null: nada más.
  SceneryPresence? alsoScale;

  /// Mete también el nivel 0 (el detallado, cerca) en el reflejo del agua
  /// o lo saca (`water.md` §14.5): fuera de Calidad Baja los árboles de la
  /// orilla se reflejan. Solo cambia la capa de los nodos.
  set reflectNear(bool on) {
    for (final s in _slots) {
      if (s == null || s.lod != 0) continue;
      s.node.layers = on ? kRenderLayerDefault : RenderLayers.clouds;
    }
  }

  /// Prototipo (de los registros) de la primera malla de [meshes].
  final int firstPrototype;
  final int _prototypes;

  /// [_prototypes] del nivel 0, los del 1 y los sustitutos de sombra
  /// (null: sin malla).
  final List<_Slots?> _slots = [];
  final Map<Object, _Entry> _entries = {};

  /// Objetos del nivel 1 cargados.
  int get count => _slots
      .skip(_prototypes)
      .take(_prototypes)
      .fold(0, (n, s) => n + (s?.mesh.instanceCount ?? 0));

  /// Instancias por nivel (0 detalle, 1 simple, 2 sombra) y mallas vivas,
  /// para el desglose de la prueba de rendimiento (`rendimiento.md` §9.8).
  String get debugInstances {
    final n = [0, 0, 0];
    var meshes = 0;
    for (final s in _slots) {
      if (s == null || !s.attached) continue;
      n[s.lod] += s.mesh.instanceCount;
      meshes++;
    }
    return '${root.name}=${n.join('/')}m$meshes';
  }

  /// Mallas en la escena ahora (cada una, un dibujo por pase).
  int get liveMeshes => _slots.where((s) => s?.attached ?? false).length;

  Iterable<Object> get keys => _entries.keys;

  bool contains(Object key) => _entries.containsKey(key);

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
    // Con un solo nivel, detalle y medio cargan lo mismo.
    final same = singleLod && e.tier != PatchTier.far && tier != PatchTier.far;
    e.tier = tier;
    if (same) return;
    _clear(key, e);
    _add(key, e, presence);
  }

  /// Vuelve a preguntar qué queda en pie en [key].
  void refresh(Object key, SceneryPresence? presence) {
    final e = _entries[key];
    if (e == null) return;
    _clear(key, e);
    _add(key, e, presence);
  }

  /// Cuántas instancias pondría [records] (para repartir el trabajo).
  static int costOf(Float32List records) => records.length ~/ recordStride;

  void remove(Object key) {
    final e = _entries.remove(key);
    if (e != null) _clear(key, e);
  }

  void _add(Object key, _Entry e, SceneryPresence? presence) {
    final r = e.records;
    for (var i = 0; i < e.ids.length; i++) {
      final off = i * recordStride;
      final proto = prototypeOf(r, off) - firstPrototype;
      if (proto < 0 || proto >= _prototypes) continue;
      if (e.tier == PatchTier.far && r[off + 18] <= farOutEnd) continue;
      var k = presence?.scaleOf(e.ids[i]) ?? 1.0;
      if (k > 0) k *= alsoScale?.scaleOf(e.ids[i]) ?? 1.0;
      if (k <= 0) continue;
      if (cutAt?.call(r, off) ?? false) continue;
      if (e.tier == PatchTier.detail) {
        final s0 = _slots[proto];
        if (s0 != null) {
          s0.add(key, r, off, e.born, k);
          e.used.add(proto);
        }
      }
      final s1 = _slots[_prototypes + proto];
      if (s1 == null) continue;
      s1.add(key, r, off, e.born, k);
      e.used.add(_prototypes + proto);
      final shadow = _slots[2 * _prototypes + proto];
      if (shadow != null && e.tier != PatchTier.far) {
        shadow.add(key, r, off, e.born, k);
        e.used.add(2 * _prototypes + proto);
      }
    }
  }

  void _clear(Object key, _Entry e) {
    for (final s in e.used) {
      _slots[s]!.removeKey(key);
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
/// Entre qué distancias pinta algo el nivel [lod] con la banda [band]
/// (`lod_band` de `scenery.fmat`): el detallado, hasta que termina; el
/// simple, desde que empieza. Fuera de ahí el shader da cobertura 0 y no
/// se manda a dibujar (`rendimiento.md` §10.8). Medio metro de margen.
InstanceRange? lodRange(
        PreprocessedMaterial material, int lod, (double, double) band) =>
    switch (lod) {
      0 => InstanceRange(eyeOf(material), max: band.$2 + 0.5),
      1 => InstanceRange(eyeOf(material), min: band.$1 - 0.5),
      _ => null,
    };

class _Slots {
  _Slots(this.mesh, this.node, this.parent, this.lod);

  final InstancedMesh mesh;
  final Node node, parent;
  final int lod;
  bool attached = false;
  final List<Object> _keys = [];

  /// Dónde está cada instancia de cada parche (para quitarlas sin
  /// recorrer la malla entera).
  final Map<Object, List<int>> _where = {};
  final List<Float32List> _records = [];
  final List<int> _offsets = [];
  final List<double> _borns = [];
  final List<double> _scales = [];
  final Float32List _attrs = Float32List(recordAttributesLength);

  void add(Object key, Float32List r, int off, double born, double scale) {
    mesh.addInstance(sceneryMatrix(r, off, scale, sceneryScratch));
    _keys.add(key);
    _records.add(r);
    _offsets.add(off);
    _borns.add(born);
    _scales.add(scale);
    (_where[key] ??= []).add(_keys.length - 1);
    _setAttributes(mesh.instanceCount - 1);
    if (!attached) {
      parent.add(node);
      attached = true;
    }
  }

  /// Quita las instancias de [key] pasando las últimas a sus lugares.
  void removeKey(Object key) {
    final mine = _where.remove(key);
    if (mine == null) return;
    // De la última a la primera: la que pasa a un lugar libre nunca es
    // de [key] (las de más atrás ya se quitaron).
    mine.sort();
    for (final slot in mine.reversed) {
      final last = _keys.length - 1;
      if (slot != last) {
        final moved = _where[_keys[last]]!;
        moved[moved.indexOf(last)] = slot;
        _keys[slot] = _keys[last];
        _records[slot] = _records[last];
        _offsets[slot] = _offsets[last];
        _borns[slot] = _borns[last];
        _scales[slot] = _scales[last];
        mesh.setInstanceTransform(slot,
            sceneryMatrix(_records[slot], _offsets[slot], _scales[slot], sceneryScratch));
        _setAttributes(slot);
      }
      mesh.removeInstanceAt(last);
      _keys.removeLast();
      _records.removeLast();
      _offsets.removeLast();
      _borns.removeLast();
      _scales.removeLast();
    }
    if (attached && _keys.isEmpty) {
      parent.remove(node);
      attached = false;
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
/// (lo que rebrota). Con [into] la escribe ahí sin reservar nada (el
/// motor copia la matriz al recibirla).
vm.Matrix4 sceneryMatrix(Float32List r, int off, double scale,
    [vm.Matrix4? into]) {
  final m = into ?? vm.Matrix4.zero();
  final st = m.storage;
  for (var i = 0; i < 16; i++) {
    st[i] = i < 12 ? r[off + i] * scale : r[off + i];
  }
  return m;
}

/// Matriz de paso para [sceneryMatrix] (un solo hilo).
final vm.Matrix4 sceneryScratch = vm.Matrix4.zero();
