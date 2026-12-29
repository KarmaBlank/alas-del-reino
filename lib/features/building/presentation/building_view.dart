import 'dart:typed_data';

import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../mount/data/mesh_arrays.dart' as mount;
import '../../resources/presentation/particles.dart';
import '../../scenery/data/mesh_arrays.dart';
import '../../scenery/data/scenery_records.dart';
import '../../scenery/presentation/instance_layer.dart';
import '../data/obra_fuse_worker.dart';
import '../data/obra_laps.dart';
import 'fused_geometry.dart';
import '../data/piece_meshes.dart';
import '../data/piece_records.dart';
import '../data/plan_meshes.dart';
import '../data/wall_hole_meshes.dart';
import '../../creatures/domain/gear.dart';
import '../domain/pieces.dart';

/// Cómo se ve una malla de planos (§9.2, §9.3).
enum PlanLook { scaffold, ghost, bad, badBox, copyBox, outline }

/// Lo que se dibuja de la fase 9 (`construccion.md` §11): las piezas de
/// todas las bases en una `InstancedMesh` por tipo (el material pintado
/// de la escenografía), las plantas, el fantasma, el equipo del ave y el
/// polvo. Recibe qué mostrar; no decide nada.
class BuildingView {
  BuildingView._(this.scene, this.material, this.near, this.far,
      this._meshes, this._simple) {
    root
      ..add(near.root)
      ..add(far.root);
    particles.root.layers = RenderLayers.clouds;
    for (final c in particles.root.children) {
      c.layers = RenderLayers.clouds;
    }
    root.add(particles.root);
    scene.add(root);
    _buildGear();
  }

  static Future<BuildingView> create(Scene scene) async {
    final material = await loadFmatMaterial('assets/materials/scenery.fmat');
    await _loadGhost();
    // Caras planas (tallado de madera y piedra) y un solo nivel.
    material.parameters
      ..setFloat('facet', 0.85)
      ..setVec2('lod_band', vm.Vector2(-2, -1));
    final plants = [
      _pair(PieceMeshes.plantLeaves()),
      _pair(PieceMeshes.plantFruit()),
      // Las hojas de las puertas (`PieceRecords.leafPrototype`, §7.3).
      for (final id in PieceRecords.leafIds) _pair(PieceMeshes.doorLeaf(id)),
    ];
    final meshes = [
      for (final p in Pieces.all) _pair(PieceMeshes.build(p.id)),
      ...plants,
    ];
    // Lejos, la malla simple de cada pieza (caja o cuña, §13).
    final simple = [
      for (final p in Pieces.all) _pair(PieceMeshes.lod(p.id)),
      ...plants,
    ];
    // Cerca, con sombra; lejos, sin sombra (§13). Ninguna entra al reflejo.
    final near = InstanceLayer(material, meshes,
        name: 'bases-cerca', singleLod: true, shadowLods: const {1});
    final far = InstanceLayer(material, simple,
        name: 'bases-lejos', singleLod: true);
    return BuildingView._(scene, material, near, far, meshes, simple);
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
  final List<({MeshData lod0, MeshData lod1})> _meshes, _simple;
  final Node root = Node(name: 'fase9');

  /// Las obras que viajan sobre un titán (`colosales.md` §11.3): cada una
  /// con sus capas colgadas de un nodo cuya matriz es su marco. Las piezas
  /// van en el marco local y no se reescriben al caminar.
  final Map<int, ({Node node, InstanceLayer near, InstanceLayer far})>
      _carried = {};
  final ParticleSystem particles = ParticleSystem();

  /// Reloj del material (nacimientos de las instancias).
  double clock = 0;

  void update(double dt, vm.Vector3 camera) {
    clock += dt;
    material.parameters.setFloat('clock', clock);
    particles.update(dt, camera);
  }

  // ── Paredes con huecos (`construccion_v3.md` §5) ───────────────────

  /// Tope de variantes (tipo, máscara) guardadas.
  static const maxVariants = 256;

  /// Una capa por variante, armada la primera vez que se ve.
  final Map<(String, int),
          ({InstanceLayer near, InstanceLayer far, Set<Object> keys})>
      _variants = {};
  final Map<Object, (String, int)> _variantOf = {};

  /// Cuándo se usó por última vez cada variante (para soltar las viejas).
  final Map<(String, int), int> _variantUse = {};
  int _variantClock = 0;

  int get variantCount => _variants.length;

  /// Si la capa de la variante ya está armada (usarla no cuesta nada).
  bool hasVariant(String type, int mask) => _variants.containsKey((type, mask));

  /// Como [put], para una pared [type] con huecos [mask] (≠ 0): va a la
  /// capa de su variante.
  void putVariant(Object key, String type, int mask, Float32List record,
      {required bool shadow, required double born}) {
    final v = (type, mask);
    if (_variantOf[key] != v) _dropVariantKey(key);
    near.remove(key);
    far.remove(key);
    final layer = _variants[v] ?? _newVariant(v);
    _variantOf[key] = v;
    layer.keys.add(key);
    _variantUse[v] = ++_variantClock;
    (shadow ? layer.far : layer.near).remove(key);
    (shadow ? layer.near : layer.far).put(key, record,
        Int64List.fromList(const [0]),
        born: born, tier: PatchTier.detail);
  }

  ({InstanceLayer near, InstanceLayer far, Set<Object> keys}) _newVariant(
      (String, int) v) {
    if (_variants.length >= maxVariants) {
      // Suelta las que nadie usa, de la más vieja a la más nueva.
      final idle = [
        for (final e in _variants.entries)
          if (e.value.keys.isEmpty) e.key,
      ]..sort((a, b) => (_variantUse[a] ?? 0).compareTo(_variantUse[b] ?? 0));
      for (final k in idle.take(_variants.length - maxVariants + 1)) {
        final l = _variants.remove(k)!;
        _variantUse.remove(k);
        root
          ..remove(l.near.root)
          ..remove(l.far.root);
      }
    }
    final mesh = _pair(WallHoleMeshes.build(v.$1, v.$2));
    final first = Pieces.indexOf(v.$1);
    final n = InstanceLayer(material, [mesh],
        name: 'hueco-cerca', singleLod: true, shadowLods: const {1},
        firstPrototype: first);
    final f = InstanceLayer(material, [mesh],
        name: 'hueco-lejos', singleLod: true, firstPrototype: first);
    root
      ..add(n.root)
      ..add(f.root);
    final l = (near: n, far: f, keys: <Object>{});
    _variants[v] = l;
    return l;
  }

  void _dropVariantKey(Object key) {
    final v = _variantOf.remove(key);
    if (v == null) return;
    final l = _variants[v];
    if (l == null) return;
    l.near.remove(key);
    l.far.remove(key);
    l.keys.remove(key);
  }

  /// Pone (o cambia) una pieza o planta [key] en la capa cercana o lejana.
  void put(Object key, Float32List record, {required bool shadow,
      required double born}) {
    _dropVariantKey(key);
    (shadow ? far : near).remove(key);
    (shadow ? near : far).put(key, record, Int64List.fromList(const [0]),
        born: born, tier: PatchTier.detail);
  }

  /// Pone varios registros ([count]) bajo una sola clave (la planta).
  void putMany(Object key, Float32List records, int count,
      {required bool shadow, required double born}) {
    (shadow ? far : near).remove(key);
    (shadow ? near : far).put(key, records, Int64List(count),
        born: born, tier: PatchTier.detail);
  }

  void remove(Object key) {
    _dropVariantKey(key);
    near.remove(key);
    far.remove(key);
    for (final c in _carried.values) {
      c.near.remove(key);
      c.far.remove(key);
    }
  }

  ({Node node, InstanceLayer near, InstanceLayer far}) _carrier(int base) =>
      _carried[base] ??= () {
        // Sin recorte por instancia: las matrices van en el marco local.
        final n = InstanceLayer(material, _meshes,
            name: 'lomo-cerca', singleLod: true, shadowLods: const {1},
            cullInstances: false);
        final f = InstanceLayer(material, _simple,
            name: 'lomo-lejos', singleLod: true, cullInstances: false);
        final node = Node(name: 'obra-lomo-$base')
          ..add(n.root)
          ..add(f.root);
        root.add(node);
        return (node: node, near: n, far: f);
      }();

  /// Mueve la obra que viaja [base] a su marco [m] (local → mundo).
  void carry(int base, vm.Matrix4 m) => _carrier(base).node.localTransform = m;

  /// Como [put], para una pieza de la obra que viaja [base] (registro en
  /// su marco local).
  void putCarried(int base, Object key, Float32List record,
      {required bool shadow, required double born}) {
    final c = _carrier(base);
    (shadow ? c.far : c.near).remove(key);
    (shadow ? c.near : c.far).put(key, record, Int64List.fromList(const [0]),
        born: born, tier: PatchTier.detail);
  }

  /// Como [putMany], en la obra que viaja [base].
  void putManyCarried(int base, Object key, Float32List records, int count,
      {required bool shadow, required double born}) {
    final c = _carrier(base);
    (shadow ? c.far : c.near).remove(key);
    (shadow ? c.near : c.far).put(key, records, Int64List(count),
        born: born, tier: PatchTier.detail);
  }

  /// Quita las capas de una obra que viaja que ya no está.
  void dropCarried(int base) {
    final c = _carried.remove(base);
    c?.node.parent?.remove(c.node);
  }

  int get liveMeshes =>
      near.liveMeshes +
      far.liveMeshes +
      _variants.values
          .fold<int>(0, (n, l) => n + l.near.liveMeshes + l.far.liveMeshes) +
      _carried.values
          .fold<int>(0, (n, c) => n + c.near.liveMeshes + c.far.liveMeshes) +
      fusedMeshes;

  // ── Obras unidas (`construccion_v3.md` §10) ────────────────────────

  /// Por obra, sus mallas unidas en la escena (de cerca y de lejos, en
  /// trozos): una instancia cada una, en el marco de la obra.
  final Map<int, _Fused> _fused = {};

  /// Las que se están subiendo: un trozo por cuadro ([pumpFused]); la obra
  /// sigue con lo de antes hasta que esté lo que hace falta.
  final Map<int, _Fused> _incoming = {};

  /// Mallas unidas en la escena ahora (cada una, un dibujo por pase).
  int get fusedMeshes =>
      _fused.values.fold(0, (n, f) => n + f.attached.length);

  /// Encola las mallas unidas [m] de la obra [base], con el marco [frame]
  /// (local → mundo). [ready] se llama cuando ya se dibujan (el que llama
  /// saca entonces las piezas sueltas).
  void putFused(int base, vm.Matrix4 frame, PackedObra m,
      {required bool near, required void Function() ready}) {
    _incoming[base] = _Fused(frame.clone(), m, near, ready);
  }

  /// Sube un trozo de malla unida (lo llama la obra cada cuadro): la
  /// placa recibe de a poco y ningún cuadro paga una obra entera.
  void pumpFused() {
    if (_incoming.isEmpty) return;
    final base = _incoming.keys.first;
    final f = _incoming[base]!;
    if (ObraLaps.time('subir trozo: malla', () => f.buildOne(this))) {
      ObraLaps.add('#trozos', 1);
      return;
    }
    // Ya está lo de su distancia: entra y sale la de antes (o, si ya
    // estaba y cambió de distancia, cambia de juego).
    _incoming.remove(base);
    final old = _fused.remove(base);
    if (!identical(old, f)) _dropNodes(old);
    _fused[base] = f;
    f.attach(root);
    if (f.pendingSwitch) {
      f.pendingSwitch = false;
    } else {
      f.ready();
    }
  }

  /// Arma un nodo de malla unida (una instancia, en el marco [frame]).
  Node _fusedNode(PackedChunk a, vm.Matrix4 frame,
      {required bool stone, required bool shadow}) {
    final mesh = InstancedMesh(
        geometry: fusedGeometry(a), material: material);
    final r = PieceRecords.record(frame, 0, moss: stone ? 0.35 : 0);
    final attrs = Float32List(recordAttributesLength);
    for (var i = 0; i < recordAttributesLength; i++) {
      attrs[i] = r[recordAttributesOffset + i];
    }
    // Ya hecha (sin la entrada) y del nivel único.
    attrs[0] = -100;
    attrs[3] = 1;
    mesh
      ..addInstance(frame)
      ..setInstanceAttributes(0, attrs);
    return Node(name: 'obra-unida')
      ..addComponent(InstancedMeshComponent(mesh))
      ..shadowCastingMode = shadow ? ShadowCastingMode.on : ShadowCastingMode.off
      ..layers = RenderLayers.clouds;
  }

  /// Cerca o lejos (§10): cambia qué mallas unidas de [base] se dibujan.
  /// Si el otro juego aún no está subido, sigue el que hay hasta tenerlo.
  void setFusedNear(int base, bool near) {
    _incoming[base]?.near = near;
    final f = _fused[base];
    if (f == null || f.near == near) return;
    f.near = near;
    if (f.complete(near)) {
      f.attach(root);
    } else {
      // Que la cola lo termine; mientras, lo de antes.
      _incoming[base] ??= f..pendingSwitch = true;
    }
  }

  void dropFused(int base) {
    _incoming.remove(base);
    _dropNodes(_fused.remove(base));
  }

  void _dropNodes(_Fused? f) {
    if (f == null) return;
    for (final n in f.attached) {
      root.remove(n);
    }
    f.attached = const [];
  }

  Iterable<int> get fusedBases => _fused.keys;

  // ── Fantasma (§5) ──────────────────────────────────────────────────

  Node? _ghost, _box;
  String? _ghostType;
  int _ghostMask = 0;
  bool? _ghostOk;
  bool _ghostWeak = false;
  final Map<String, MeshGeometry> _ghostGeo = {}, _boxGeo = {};
  static final _good = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(0.45, 1, 0.5, 0.5);
  static final _bad = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 0.35, 0.3, 0.5);
  static final _goodBox = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(0.55, 1, 0.6, 0.9);
  static final _badBox = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 0.4, 0.35, 0.9);

  // Ámbar: se puede, pero al borde del voladizo (`construccion_v3.md` §3).
  static final _weak = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 0.78, 0.25, 0.5);
  static final _weakBox = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 0.8, 0.3, 0.9);

  /// Los mismos colores en `ghost.fmat`, que deja su profundidad a las
  /// nubes (§7.4); null hasta que cargan (o si no cargan: los de arriba).
  static Material? _gGood, _gBad, _gGoodBox, _gBadBox, _gWeak, _gWeakBox;

  static Future<void> _loadGhost() async {
    if (_gGood != null) return;
    Future<Material?> tinted(vm.Vector4 c) async {
      try {
        final m = await loadFmatMaterial('assets/materials/ghost.fmat');
        m.parameters.setVec4('tint', c);
        return m;
      } catch (_) {
        return null;
      }
    }

    _gGood = await tinted(_good.baseColorFactor);
    _gBad = await tinted(_bad.baseColorFactor);
    _gGoodBox = await tinted(_goodBox.baseColorFactor);
    _gBadBox = await tinted(_badBox.baseColorFactor);
    _gWeak = await tinted(_weak.baseColorFactor);
    _gWeakBox = await tinted(_weakBox.baseColorFactor);
  }

  /// Muestra el fantasma de [type] con la matriz [m] (null: lo esconde).
  /// [weak]: se puede, pero al borde del voladizo (ámbar).
  /// [mask]: lo que baja un poste.
  void showGhost(String? type, vm.Matrix4? m, bool ok,
      {bool weak = false, int mask = 0}) {
    weak = weak && ok;
    if (type == null || m == null) {
      if (_ghost != null) root.remove(_ghost!);
      if (_box != null) root.remove(_box!);
      _ghost = _box = null;
      _ghostType = null;
      return;
    }
    if (_ghost == null ||
        _ghostType != type ||
        _ghostMask != mask ||
        _ghostOk != ok ||
        _ghostWeak != weak) {
      if (_ghost != null) root.remove(_ghost!);
      if (_box != null) root.remove(_box!);
      // Alfa pareja (el alfa del vértice es la marca de superficie).
      final geo = _ghostGeo.putIfAbsent(
          mask == 0 ? type : '$type:$mask',
          () => MeshGeometry.fromMeshData(_data(PlanMeshes.opaque(mask == 0
              ? PieceMeshes.build(type)
              : WallHoleMeshes.build(type, mask)))));
      _ghost = Node(
          name: 'fantasma',
          mesh: Mesh(
              geo,
              weak
                  ? (_gWeak ?? _weak)
                  : ok
                      ? (_gGood ?? _good)
                      : (_gBad ?? _bad)))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds;
      // La caja de selección: asoma sobre el pasto aunque sea un suelo.
      final box = _boxGeo.putIfAbsent(type, () {
        final def = Pieces.of(type)!;
        final (lo, hi) = PieceRecords.aimBox(def);
        return MeshGeometry.fromMeshData(
            _data(PlanMeshes.selectionBox(lo, hi)));
      });
      _box = Node(
          name: 'fantasma-caja',
          mesh: Mesh(
              box,
              weak
                  ? (_gWeakBox ?? _weakBox)
                  : ok
                      ? (_gGoodBox ?? _goodBox)
                      : (_gBadBox ?? _badBox)))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds;
      root
        ..add(_ghost!)
        ..add(_box!);
      _ghostType = type;
      _ghostMask = mask;
      _ghostOk = ok;
      _ghostWeak = weak;
    }
    _ghost!.localTransform = m;
    _box!.localTransform = m;
  }

  // ── Planos y andamios (§9.2) ───────────────────────────────────────

  // Opacidad propia (§9.2): las mallas van opacas por vértice y el
  // material pone el alfa.
  static final _scaffold = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(0.45, 0.72, 1, 0.4);
  static final _planGood = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(0.5, 0.8, 1, 0.55);
  static final _copyBox = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(1, 0.82, 0.35, 0.9);
  // Contorno del piso y flecha de la puerta (§9.2): firme, se ve de lejos.
  static final _outline = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..baseColorFactor = vm.Vector4(0.6, 0.9, 1, 0.9);
  final Map<Object, Node> _plans = {};

  static UnlitMaterial _look(PlanLook look) => switch (look) {
        PlanLook.scaffold => _scaffold,
        PlanLook.ghost => _planGood,
        PlanLook.bad => _bad,
        PlanLook.badBox => _badBox,
        PlanLook.copyBox => _copyBox,
        PlanLook.outline => _outline,
      };

  /// Pone (o saca, con [mesh] null) la malla unida [key], ya en el mundo:
  /// un andamio, lo variable del fantasma de un plano, cajas de choque o
  /// la caja de Ctrl + C.
  void setPlanMesh(Object key, MeshArrays? mesh,
      {PlanLook look = PlanLook.scaffold}) {
    final old = _plans.remove(key);
    if (old != null) root.remove(old);
    if (mesh == null || mesh.isEmpty) return;
    final geo = MeshGeometry.fromMeshData(_data(PlanMeshes.opaque(mesh)));
    final n = Node(name: 'plano', mesh: Mesh(geo, _look(look)))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds;
    root.add(n);
    _plans[key] = n;
  }

  // El cuerpo del fantasma de un plano (§13): su geometría se arma una vez
  // por plano y giro; moverlo es cambiar la matriz del nodo.
  Node? _planBody;
  Object? _planBodyKey;
  bool? _planBodyOk;
  final Map<Object, MeshGeometry> _planBodyGeo = {};

  void hidePlanBody() {
    if (_planBody != null) root.remove(_planBody!);
    _planBody = null;
  }

  /// Muestra el cuerpo [key] (armado por [build] si cambió) con la matriz
  /// [m]. La geometría queda guardada para cuando vuelva.
  void showPlanBody(Object key, MeshArrays Function() build, vm.Matrix4 m,
      bool ok) {
    if (key != _planBodyKey) {
      // Los giros de un plano quedan guardados (girar no rearma).
      if (!_planBodyGeo.containsKey(key) && _planBodyGeo.length >= 8) {
        _planBodyGeo.clear();
      }
      _planBodyGeo.putIfAbsent(
          key, () => MeshGeometry.fromMeshData(_data(build())));
      _planBodyKey = key;
      _planBodyOk = null;
    }
    if (_planBody == null || _planBodyOk != ok) {
      if (_planBody != null) root.remove(_planBody!);
      _planBody = Node(
          name: 'fantasma-plano',
          mesh: Mesh(_planBodyGeo[key]!, ok ? _planGood : _bad))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds;
      root.add(_planBody!);
      _planBodyOk = ok;
    }
    _planBody!.localTransform = m;
  }

  /// Las claves de andamios que se ven (para sacar los que ya no están).
  Iterable<Object> get planKeys => _plans.keys;

  // ── Equipo del ave (§8) ────────────────────────────────────────────

  late final Map<GearSlot, Node> gear;

  /// El amuleto tiene su propio material: su piedra cambia de color.
  final PhysicallyBasedMaterial _amulet = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..roughnessFactor = 0.4;

  void setAmuletColor(vm.Vector4 c) => _amulet.baseColorFactor = c;

  void _buildGear() {
    final lit = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..roughnessFactor = 0.85;
    MeshGeometry geo(mount.MeshArrays m) => MeshGeometry.fromArrays(
          positions: m.positions,
          normals: m.normals,
          colors: m.colors,
          indices: m.indices,
          bounds: m.bounds,
        );
    Node node(String name, mount.MeshArrays m,
            [PhysicallyBasedMaterial? mat]) =>
        Node(name: name, mesh: Mesh(geo(m), mat ?? lit))
          ..visible = false
          ..layers = RenderLayers.clouds;
    gear = {
      GearSlot.saddle: node('silla', GearMeshes.saddle()),
      GearSlot.bags: node('alforjas', GearMeshes.bags()),
      GearSlot.amulet: node('amuleto', GearMeshes.amulet(), _amulet),
    };
    for (final n in gear.values) {
      root.add(n);
    }
  }

  void dispose() {
    scene.remove(root);
  }
}

/// Las mallas del equipo del ave, en el marco del lomo (x derecha, y
/// arriba, z adelante), para un ave de tamaño 1.
class _Fused {
  _Fused(this.frame, this.meshes, this.near, this.ready);

  final vm.Matrix4 frame;
  final PackedObra meshes;
  bool near;
  final void Function() ready;

  /// Ya en la escena con su juego armado, esperando el otro juego.
  bool pendingSwitch = false;
  final List<Node?> _near = [], _far = [];
  List<Node> attached = const [];

  bool complete(bool near) =>
      (near ? _near.length == meshes.near.length : _far.length == meshes.far.length);

  /// Sube el próximo trozo del juego de su distancia; false si ya estaba
  /// completo.
  bool buildOne(BuildingView v) {
    final list = near ? meshes.near : meshes.far;
    final built = near ? _near : _far;
    if (built.length >= list.length) return false;
    final c = list[built.length];
    built.add(v._fusedNode(c, frame, stone: c.stone, shadow: near));
    return true;
  }

  void attach(Node root) {
    for (final n in attached) {
      root.remove(n);
    }
    attached = [for (final n in near ? _near : _far) ?n];
    for (final n in attached) {
      root.add(n);
    }
  }
}

abstract final class GearMeshes {
  static final _leather = vm.Vector3(0.55, 0.32, 0.18);
  static final _cloth = vm.Vector3(0.78, 0.3, 0.26);
  static final _gold = vm.Vector3(0.95, 0.78, 0.35);

  static void _box(mount.MeshArrays m, vm.Vector3 lo, vm.Vector3 hi,
      vm.Vector3 c) {
    final p = [
      for (var i = 0; i < 8; i++)
        vm.Vector3(i & 1 == 0 ? lo.x : hi.x, i & 2 == 0 ? lo.y : hi.y,
            i & 4 == 0 ? lo.z : hi.z),
    ];
    const faces = [
      [0, 4, 6, 2], [1, 3, 7, 5], [0, 1, 5, 4],
      [2, 6, 7, 3], [0, 2, 3, 1], [4, 5, 7, 6],
    ];
    for (final q in faces) {
      m
        ..tri(p[q[0]], p[q[1]], p[q[2]], c, c, c)
        ..tri(p[q[0]], p[q[2]], p[q[3]], c, c, c);
    }
  }

  static mount.MeshArrays saddle() {
    final m = mount.MeshArrays();
    _box(m, vm.Vector3(-0.12, -0.01, -0.16), vm.Vector3(0.12, 0.03, 0.16), _cloth);
    _box(m, vm.Vector3(-0.09, 0.03, -0.13), vm.Vector3(0.09, 0.06, 0.1), _leather);
    _box(m, vm.Vector3(-0.07, 0.06, -0.13), vm.Vector3(0.07, 0.1, -0.09), _leather);
    _box(m, vm.Vector3(-0.03, 0.06, 0.06), vm.Vector3(0.03, 0.11, 0.1), _gold);
    return m;
  }

  static mount.MeshArrays bags() {
    final m = mount.MeshArrays();
    for (final s in [-1.0, 1.0]) {
      final x0 = s * 0.13, x1 = s * 0.21;
      _box(m, vm.Vector3(x0 < x1 ? x0 : x1, -0.16, -0.12),
          vm.Vector3(x0 < x1 ? x1 : x0, -0.01, 0.0), _leather);
      _box(m, vm.Vector3((x0 < x1 ? x0 : x1) - 0.005, -0.04, -0.125),
          vm.Vector3((x0 < x1 ? x1 : x0) + 0.005, -0.01, 0.005), _leather * 0.8);
    }
    _box(m, vm.Vector3(-0.21, -0.012, -0.08), vm.Vector3(0.21, 0.0, -0.04),
        _leather * 0.7);
    return m;
  }

  static mount.MeshArrays amulet() {
    final m = mount.MeshArrays();
    _box(m, vm.Vector3(-0.004, -0.06, -0.004), vm.Vector3(0.004, 0.0, 0.004),
        _leather * 0.6);
    _box(m, vm.Vector3(-0.025, -0.1, -0.012), vm.Vector3(0.025, -0.055, 0.012),
        vm.Vector3(1, 1, 1));
    return m;
  }
}
