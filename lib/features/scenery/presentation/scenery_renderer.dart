import 'dart:collection';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter_scene/gpu.dart' as gpu;
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/display/draw_distance.dart';
import '../../../core/perf/sub_laps.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../planet/presentation/terrain_look.dart';
import '../../sky/domain/cloud_field.dart';
import '../../sky/presentation/cel_style.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../data/bush_geometry.dart';
import '../data/impostor_baker.dart';
import '../data/impostor_cache.dart';
import '../data/mesh_arrays.dart';
import '../data/plant_generator.dart';
import '../data/rock_variants.dart';
import '../data/scenery_objects.dart';
import '../data/scenery_place_worker.dart';
import '../data/scenery_placement.dart';
import '../data/scenery_records.dart';
import '../domain/scenery_obstacles.dart';
import '../domain/scenery_presence.dart';
import 'impostor_layer.dart';
import 'instance_layer.dart';
import 'rock_break_view.dart';
import 'tree_cut_view.dart';
import '../../guide/data/practice_site.dart';
import '../../loop/data/home_shrine.dart';
import '../domain/scenery_keepout.dart';

/// Escenografía v2 alrededor de la cámara (`scenery_v2.md`): árboles,
/// matas y piedras instanciados por parches de ~77 u (dos niveles más
/// gruesos que los finos del terreno), repartidos en un isolate por
/// `placeScenery`.
///
/// - Cerca (< [_nearIn]): también el sotobosque y las formas sólidas.
/// - Cada parche carga sus niveles según su distancia ([PatchTier]).
/// - Los árboles lejanos son impostores hasta ~900 u.
///
/// Todo usa la luz del terreno (cel shading, acuarela, sombras de nubes).
class SceneryRenderer {
  SceneryRenderer._(
    this.config,
    this.obstacles,
    this._rocks,
    this._trees,
    this._bushes,
    this._rosettes,
    this._berries,
    this._impostors,
    this._measures,
    PreprocessedMaterial cutMaterial,
    List<MeshArrays?> treeMeshes,
  ) : _level = sceneryPatchLevel(config),
      _sampler = TerrainSampler(config) {
    // La tala en la misma malla (`recursos.md` §5.11).
    cuts = TreeCutView(
      cutMaterial,
      (proto) => proto >= 0 && proto < treeMeshes.length ? treeMeshes[proto] : null,
      plantRecord,
    );
    // El pico en la misma piedra (`recursos.md` §5.12).
    breaks = RockBreakView(cutMaterial, config.seed, rockRecord)
      // El choque de la piedra picada sigue a lo que queda.
      ..solidCuts = obstacles.rockCuts;
    current = this;
    root
      ..add(_rocks.root)
      ..add(_trees.root)
      ..add(_bushes.root)
      ..add(_rosettes.root)
      ..add(_berries.root)
      ..add(_impostors.root)
      ..add(cuts.root)
      ..add(breaks.root);
    // Piedras chicas (≤ 0,5 u de alto) sobre lo picado no se dibujan
    // (`picar.md` §1).
    bool cut(Float32List r, int off) {
      final g = groundCut;
      if (g == null || r[off + 29] > 0.5) return false;
      return g.hides(r[off + 12], r[off + 13], r[off + 14]);
    }

    // Las matas, de cualquier alto, si se picó bajo su centro o el borde
    // de su huella (la cúpula, de ~0,8 u, quedaba flotando sobre el hoyo;
    // el dueño, 2026-12-17). La huella: 0,6 del alto de la ficha.
    bool cutBush(Float32List r, int off) {
      final g = groundCut;
      if (g == null) return false;
      final x = r[off + 12], y = r[off + 13], z = r[off + 14];
      if (g.hides(x, y, z)) return true;
      final rad = 0.6 * r[off + 29];
      final ax = vm.Vector3(r[off], r[off + 1], r[off + 2])..normalize();
      final az = vm.Vector3(r[off + 8], r[off + 9], r[off + 10])..normalize();
      for (final (a, b) in const [(1.0, 0.0), (-1.0, 0.0), (0.0, 1.0), (0.0, -1.0)]) {
        if (g.hides(x + (ax.x * a + az.x * b) * rad, y + (ax.y * a + az.y * b) * rad,
            z + (ax.z * a + az.z * b) * rad)) {
          return true;
        }
      }
      return false;
    }

    _cutRock = cut;
    _cutBush = cutBush;
    _rocks.cutAt = cut;
    _bushes.cutAt = cutBush;
    _rosettes.cutAt = cutBush;
    _berries.cutAt = cutBush;
  }

  /// Qué queda en pie (la tala de la fase 3). Se vuelve a preguntar cuando
  /// cambia su `revision`.
  static SceneryPresence? presence;

  /// Cuánto se ve la fruta de cada mata de bayas (`recursos.md` §5.7.1):
  /// 0 sacudida, 1 puesta. Con su propia [SceneryPresence.revision]: al
  /// cambiar solo se rehace la capa de las bayas de lo cercano.
  static SceneryPresence? berryPresence;
  int _berryRevision = -1;

  /// La escenografía del mundo que se ve (para la tala, `recursos.md`
  /// §5.11).
  static SceneryRenderer? current;

  /// Los registros de los árboles plantados (`recursos.md` §5.16): así la
  /// tala los corta con su propia malla, igual que a los del mundo. Lo
  /// pone el campamento.
  static Float32List? Function(int id)? plantedRecords;

  /// Medidas de las variantes de este mundo (alto, tronco, copa).
  PlantMeasures get measures => _measures;

  /// Los árboles que se talan, con su propia malla cortada.
  late final TreeCutView cuts;
  int _cutsRevision = 0;

  /// Las piedras que se pican, con su propia forma lascada.
  late final RockBreakView breaks;

  /// Lo que se dibuja: lo que queda en pie, menos lo que dibuja [cuts].
  SceneryPresence? get _shown {
    final p = presence;
    if (cuts.ids.isEmpty && breaks.ids.isEmpty) return p;
    return _CutPresence(p, cuts, breaks);
  }

  /// El registro del árbol [id] (cargado cerca), o null.
  Float32List? plantRecord(int id) {
    final planted = plantedRecords?.call(id);
    if (planted != null) return planted;
    for (final b in _built.values) {
      if (!b.near) continue;
      final ids = b.data.plantIds;
      for (var i = 0; i < ids.length; i++) {
        if (ids[i] != id) continue;
        return Float32List.sublistView(
            b.data.plants, i * recordStride, (i + 1) * recordStride);
      }
    }
    return null;
  }

  /// El registro de la piedra [id] (cargada cerca), o null. Solo de los
  /// parches cercanos, como [plantRecord]: el de un parche lejano trae su
  /// fundido de lejos y de cerca no se dibujaría. [far]: también de los
  /// lejanos (para leer su color o su pasto, no para dibujarla).
  Float32List? rockRecord(int id, {bool far = false}) {
    for (final b in _built.values) {
      if (!b.near && !far) continue;
      final ids = b.data.rockIds;
      for (var i = 0; i < ids.length; i++) {
        if (ids[i] != id) continue;
        return Float32List.sublistView(
            b.data.rocks, i * recordStride, (i + 1) * recordStride);
      }
    }
    return null;
  }

  /// `--normales-copa`: las hojas de plano pintan su normal (§26.5).
  static bool debugNormals = false;

  /// Fundido de las hojas sueltas del roble (se suman encima de las
  /// matas), en u desde la cámara (`vegetacion_matematica.md` §3.13 y
  /// §4): Media 6–12, Alta 10–18. Lo fija la calidad
  /// ([WorldGame.setQualityMode]).
  static vm.Vector2 leafBand = vm.Vector2(10, 18);

  /// `--sin-hojas-sueltas`: solo matas (la foto del «antes»).
  static bool noSingleLeaves = false;

  /// La banda de [leafBand] para la calidad: Alta más lejos.
  static vm.Vector2 leafBandFor({required bool high}) => noSingleLeaves
      ? vm.Vector2(-2, -1)
      : (high ? vm.Vector2(10, 18) : vm.Vector2(6, 12));

  /// El sol a través de las copas facetadas (`vegetacion_matematica.md`
  /// §3.17, aprobado por el dueño el 2026-12-26). `--foto-copa` lo apaga
  /// para la foto del «antes» y `--sin-sol-hojas` para medir su costo.
  static double leafGlow = 1;

  /// `--facing-copa`: en vez de la normal, cuánto mira de frente (gris).
  static bool debugFacing = false;

  /// El suelo picado (matas y piedras chicas sobre un hoyo no se dibujan).
  static SceneryGroundCut? groundCut;
  int _cutRevision = -1;

  /// [obstacles]: donde se anotan las formas sólidas de lo cercano, para
  /// que el viajero choque con ellas.
  static Future<SceneryRenderer> create(
    PlanetConfig config,
    SceneryObstacles obstacles,
  ) async {
    final assets = await compute(_buildAssets, config.seed);
    // El atlas de matas del roble (§26.5), con mipmaps: lineal, que el
    // borde del SDF quede limpio y no titile de lejos.
    final clumps = Texture2D.fromPixels(
        assets.clumps.rgba, assets.clumps.size, assets.clumps.size,
        content: TextureContent.data,
        sampling: const TextureSampling(
            maxMipmapLevels: 5, addressMode: gpu.SamplerAddressMode.clampToEdge));

    final rosettes = Texture2D.fromPixels(
        assets.rosettes.rgba, assets.rosettes.size, assets.rosettes.size,
        content: TextureContent.data,
        sampling: const TextureSampling(
            maxMipmapLevels: 5, addressMode: gpu.SamplerAddressMode.clampToEdge));

    Future<PreprocessedMaterial> material(double lodStart, double lodEnd,
        {Texture2D? atlas}) async {
      final tex = atlas ?? clumps;
      final m = await loadFmatMaterial('assets/materials/scenery.fmat');
      // Redondeado pero tallado.
      m.parameters
        ..setFloat('facet', 0.3)
        ..setVec2('lod_band', vm.Vector2(lodStart, lodEnd))
        ..setTexture('clump_atlas', tex.gpuTexture,
            sampler: tex.sampledSampler)
        ..setFloat('debug_normals', debugFacing ? 2 : (debugNormals ? 1 : 0))
        // Bandas toon duras en todas las hojas de plano (§3.15): el pino
        // WW y el roble simplificado.
        ..setFloat('toon_bands', 1);
      return m;
    }

    // El sólido exacto de cada variante de piedra (§20.6).
    obstacles
      ..rockHulls = buildRockHulls(config.seed)
      ..rockFaces = buildRockHullFaces(config.seed);
    // Presupuesto de dibujos (`scenery_v2.md` §13): cada malla viva es un
    // dibujo por pase. Piedras y matas, un solo nivel (banda de detalle
    // vacía), sin sombra y fuera del reflejo; los árboles dan sombra con
    // sus dos niveles y solo el simple entra en el reflejo.
    final rocks = InstanceLayer(
      await material(-2, -1),
      assets.rocks,
      name: 'rocks',
      singleLod: true,
    );
    final trees = InstanceLayer(
      await material(treeLodStart, treeLodEnd),
      assets.plants.sublist(0, treePrototypeCount),
      name: 'trees',
      // La sombra la da el sustituto (nivel simple, solo sombra; §14).
      shadowProxy: true,
      reflectLods: const {1},
      // Media mata (§3.10 de vegetacion_matematica.md).
      boundsPad: 2,
      lodBand: (treeLodStart, treeLodEnd),
    );
    // El arbusto redondo de rosetas (§3.14 de vegetacion_matematica.md)
    // va en su capa: dos niveles y el atlas de rosetas. Las demás matas,
    // en la de un nivel.
    final bushPlants = assets.plants.sublist(treePrototypeCount);
    // PlantKind.roundBush es la primera de las matas; -1: interruptor apagado.
    final rosette = rosetteBushInGame ? 0 : -1;
    final bushes = InstanceLayer(
      await material(-2, -1),
      [for (var i = 0; i < bushPlants.length; i++) i == rosette ? null : bushPlants[i]],
      name: 'bushes',
      singleLod: true,
      firstPrototype: treePrototypeCount,
    );
    final rosetteBushes = InstanceLayer(
      await material(bushLodStart, bushLodEnd, atlas: rosettes),
      [for (var i = 0; i < bushPlants.length; i++) i == rosette ? bushPlants[i] : null],
      name: 'rosettes',
      firstPrototype: treePrototypeCount,
      boundsPad: 0.5,
      lodBand: (bushLodStart, bushLodEnd),
    );
    // La fruta de las matas de bayas, aparte (`recursos.md` §5.7.1): con el
    // material de las matas (el mismo viento) y un prototipo por mata; las
    // que no dan fruta no tienen malla aquí.
    final berries = InstanceLayer(
      bushes.material,
      assets.berries,
      name: 'berries',
      singleLod: true,
      firstPrototype: treePrototypeCount,
    );
    final impostors = await ImpostorLayer.create(assets.atlas);
    return SceneryRenderer._(config, obstacles, rocks, trees, bushes, rosetteBushes, berries,
        impostors, assets.measures, await material(-2, -1), assets.treeMeshes);
  }

  final PlanetConfig config;
  final SceneryObstacles obstacles;
  final InstanceLayer _rocks, _trees, _bushes, _rosettes, _berries;
  final ImpostorLayer _impostors;
  final PlantMeasures _measures;

  /// Las capas, para el desglose de la prueba de rendimiento (§9.8).
  Iterable<InstanceLayer> get debugLayers => _layers;

  Iterable<InstanceLayer> get _layers =>
      [_rocks, _trees, _bushes, _rosettes, _berries];

  Iterable<PreprocessedMaterial> get _materials => [
    // Las bayas usan el material de las matas.
    for (final l in [_rocks, _trees, _bushes, _rosettes]) l.material,
    _impostors.material,
    cuts.material,
  ];

  /// Reloj que solo avanza (s): nacimiento de lo que aparece (fundido de
  /// entrada, `scenery_v2.md` §4).
  double _clock = 0;
  final int _level;
  final TerrainSampler _sampler;

  /// Centro de cada parche sobre el terreno (con su altura: en una ladera
  /// el centro sin altura engaña por cientos de u).
  final Map<PatchKey, vm.Vector3> _centers = {};

  /// Cuándo aparecieron las matas de cada parche (llegan con la versión
  /// cercana, a veces después que el parche).
  final Map<PatchKey, double> _bushBorn = {};
  final Node root = Node(name: 'scenery');

  /// Lo repartido de cada parche (y si trae lo cercano).
  final Map<PatchKey, ({SceneryPatch data, bool near})> _built = {};

  /// Cuándo apareció cada parche que se muestra.
  final Map<PatchKey, double> _born = {};

  /// Cuánto carga cada parche que se muestra.
  final Map<PatchKey, PatchTier> _tiers = {};

  /// Parches con sus formas sólidas cargadas.
  final Set<PatchKey> _solid = {};

  /// Lo que falta poner de cada parche, por capa (0 piedras, 1 árboles,
  /// 2 matas, 3 impostores, 4 formas sólidas): se pone de a poco, con un
  /// tope de instancias por cuadro ([_putBudget]), para que un parche que
  /// llega no se pague entero en un cuadro.
  final ListQueue<(PatchKey, int)> _pending = ListQueue();

  /// Instancias por cuadro que se ponen en las capas (al menos una capa
  /// de un parche por cuadro, aunque se pase).
  static const _putBudget = 450;

  /// Parches por rehacer (otro nivel de detalle, o cambió lo que queda en
  /// pie): de a poco, con [_redoBudget] instancias por cuadro, el más
  /// cercano primero. Antes se rehacían todos en un cuadro: 40–46 ms al
  /// cambiar la presencia o al pasar muchos de nivel (`rendimiento.md`
  /// §4.4).
  final Map<PatchKey, bool> _redo = {};

  /// Instancias por cuadro que se rehacen (al menos un parche).
  static const _redoBudget = 600;

  /// Lo que muestra cada parche (`scenery_v2.md` §8.1): la escala de cada
  /// objeto (lo talado, lo que dibujan [cuts] y [breaks]) y, cerca, qué
  /// piedras y matas esconde lo picado. Cuando cambia la presencia o lo
  /// picado, se revisa de a poco ([_scan]) y solo se rehacen los parches
  /// cuya firma cambió. Antes se rehacía todo a 300 u con cada cambio del
  /// mundo (cada hachazo, cada golpe del pico): el dueño perdía teclas.
  final Map<PatchKey, Float32List> _sigShown = {};
  final Map<PatchKey, Uint8List> _sigCut = {};

  /// Parches por revisar; true: también lo picado.
  final Map<PatchKey, bool> _scan = {};

  /// Objetos por cuadro que se revisan (al menos un parche).
  static const _scanBudget = 2000;

  late final bool Function(Float32List r, int off) _cutRock, _cutBush;

  int _presenceRevision = -1;
  bool _building = false;
  double _sinceCheck = 0;

  /// Las piedras repartidas a menos de [reach] de [from] (base en el suelo
  /// y ancho), de la más cercana a la más lejana; para `--foto-rocas`.
  List<({vm.Vector3 ground, double width})> rocksNear(
    vm.Vector3 from,
    double reach,
  ) {
    final out = <({vm.Vector3 ground, double width, double d})>[];
    for (final b in _built.values) {
      final r = b.data.rocks;
      for (var i = 0; i + recordStride <= r.length; i += recordStride) {
        final g = vm.Vector3(r[i + 12], r[i + 13], r[i + 14]);
        final d = g.distanceTo(from);
        if (d > reach) continue;
        final w = vm.Vector3(r[i], r[i + 1], r[i + 2]).length;
        out.add((ground: g, width: w, d: d));
      }
    }
    out.sort((a, b) => a.d.compareTo(b.d));
    return [for (final o in out) (ground: o.ground, width: o.width)];
  }

  String get debugStats =>
      'scen=${_built.length}/${_born.length} arb=${_trees.count} '
      'imp=${_impostors.count} mat=${_bushes.count} rocas=${_rocks.count} '
      'mallas=${_trees.liveMeshes + _bushes.liveMeshes + _rocks.liveMeshes + 1}';

  // Nada aparece ni se va a la vista (`scenery_v2.md` §12): cada umbral
  // deja todos los objetos del parche fuera del alcance de lo que carga.
  // Un objeto está a lo sumo a [_patchSlack] del centro del parche (medio
  // parche de ~77 u + lo que sube o baja el terreno dentro de él).
  static const _patchSlack = 95.0;

  /// Parches que traen lo cercano (sotobosque y formas sólidas): las
  /// matas se ven hasta 110 u. Las formas se sueltan pasado [_solidOut].
  static const _nearIn = 110.0 + _patchSlack + 15;
  static const _solidOut = 250.0;

  /// Los parches entran más allá del fin de los impostores (900 u) y se
  /// olvidan algo más lejos.
  static const _farIn = 900.0 + _patchSlack + 45;
  static const _farOut = _farIn + 40;

  /// Distancias de [PatchTier] (centro del parche), con histéresis: el
  /// detalle se ve hasta [treeLodEnd]; el nivel simple, hasta [treeOutEnd].
  static const _detailIn = treeLodEnd + _patchSlack + 20, _detailOut = _detailIn + 30;
  static const _midIn = treeOutEnd + _patchSlack + 25, _midOut = _midIn + 30;

  /// Hasta dónde se vuelve a preguntar por lo talado.
  static const _presenceReach = 300.0;

  static const _maxCache = 900;
  static const _batch = 6;

  /// Al cargar se arma todo el anillo de una vez, en tandas grandes.
  static const _loadBatch = 32;

  /// Ajustes del cel shading (panel de ajustes).
  void applyCel() {
    for (final m in _materials) {
      CelStyle.applyTo(m);
    }
  }

  /// Los árboles cercanos también en el reflejo del agua (`water.md`
  /// §14.5); en Calidad Baja, solo el nivel simple, como antes.
  set reflectNearTrees(bool on) {
    if (on == _reflectNear) return;
    _reflectNear = on;
    _trees.reflectNear = on;
  }

  bool _reflectNear = false;

  void setClouds(CloudField field) {
    for (final m in _materials) {
      setCloudShadowParams(m, field);
    }
  }

  /// Los materiales de piedras, árboles y arbustos (el clima les pone el
  /// viento, `clima.md` §11.3).
  Iterable<PreprocessedMaterial> get materials => _materials;

  /// Arma lo cercano antes de mostrar el mundo.
  Future<void> load(vm.Vector3 camera) async {
    for (var i = 0; i < 80; i++) {
      final wanted = _wanted(camera);
      final ready = wanted.entries.every(
        (e) => e.value > _nearIn
            ? _built.containsKey(e.key)
            : _built[e.key]?.near ?? false,
      );
      if (ready) break;
      await _refresh(wanted, camera, batch: _loadBatch);
    }
    // Al cargar todo de una vez (todavía no se ve el mundo).
    _pump(1 << 30, camera);
    _impostors.flush(all: true);
  }

  void update({
    required vm.Vector3 camera,
    required double dt,
    vm.Vector3? sunDirection,
    vm.Vector3? fillColor,
    vm.Vector3? rimColor,
    vm.Vector3? bounceColor,
    double? time,
    vm.Vector3? sunColor,
  }) {
    _clock += dt;
    for (final m in _materials) {
      setTerrainLook(
        m,
        camera: camera,
        sunDirection: sunDirection,
        fillColor: fillColor,
        rimColor: rimColor,
        bounceColor: bounceColor,
        time: time,
      );
      m.parameters.setFloat('clock', _clock);
      // Solo `scenery.fmat` tiene la banda (§3.9): pedirla a otro material
      // tira una excepción por cuadro y el juego quedaba a 2 FPS.
      if (m.parameters.hasParameter('leaf_band')) {
        m.parameters.setVec2('leaf_band', leafBand);
      }
      if (m.parameters.hasParameter('leaf_glow')) {
        m.parameters.setFloat('leaf_glow', leafGlow);
      }
      // La distancia de dibujado (`rendimiento.md` §9.8, etapa C).
      if (m.parameters.hasParameter('out_scale')) {
        m.parameters.setFloat('out_scale', DrawDistance.scale);
      }
      // Los impostores lejanos solo se acercan (más allá no hay parches).
      if (m.parameters.hasParameter('far_band')) {
        final k = math.min(DrawDistance.scale, 1.0);
        m.parameters.setVec2('far_band', vm.Vector2(820 * k, 900 * k));
      }
    }
    SubLaps.mark('escenario:luz');
    final p = presence;
    final cut = groundCut;
    final cutChanged = cut != null && cut.revision != _cutRevision;
    if (cutChanged) _cutRevision = cut.revision;
    if ((p != null && p.revision != _presenceRevision) ||
        cuts.revision + breaks.revision * 7 != _cutsRevision) {
      _presenceRevision = p?.revision ?? -1;
      _cutsRevision = cuts.revision + breaks.revision * 7;
      _applyPresence(camera);
    } else if (cutChanged) {
      _applyCut(camera);
    }
    SubLaps.mark('escenario:cortes');
    // La fruta sacudida o que vuelve (`recursos.md` §5.7.1).
    final berry = berryPresence;
    _berries.alsoScale = berry;
    if (berry != null && berry.revision != _berryRevision) {
      _berryRevision = berry.revision;
      for (final k in _born.keys) {
        if (_distance(k, camera) <= _cutReach) _berries.refresh(k, _shown);
      }
    }
    SubLaps.mark('escenario:bayas');
    _drainScan(_scanBudget, camera);
    SubLaps.mark('escenario:revisar');
    _drainRedo(_redoBudget, camera);
    SubLaps.mark('escenario:rehacer');
    _pump(_putBudget, camera);
    SubLaps.mark('escenario:poner');
    // De a una malla de impostores por cuadro (`scenery_v2.md` §23).
    _impostors.flush();
    SubLaps.mark('escenario:impostores');
    _sinceCheck += dt;
    if (_building || _sinceCheck < 0.3) return;
    _sinceCheck = 0;
    _refresh(_wanted(camera), camera);
    SubLaps.mark('escenario:pedir');
  }

  double _distance(PatchKey k, vm.Vector3 camera) =>
      _center(k).distanceTo(camera);

  vm.Vector3 _center(PatchKey k) => _centers.putIfAbsent(k, () {
    final d = k.centerDirection..normalize();
    final s = _sampler.sample(d.x, d.y, d.z);
    return d * (config.radius + s.elevation * config.maxElevation);
  });

  /// Parches que tocan y su distancia: los que se muestran, hasta
  /// [_farOut]; los nuevos, hasta [_farIn]. Se buscan bajando por el árbol
  /// de parches de cada cara (sin el LOD del terreno: con él, al subir o
  /// bajar la cámara los parches cambiaban de nivel y los árboles se iban
  /// y volvían de golpe).
  Map<PatchKey, double> _wanted(vm.Vector3 camera) {
    final out = <PatchKey, double>{};
    void visit(PatchKey k) {
      if (k.level == _level) {
        final d = _distance(k, camera);
        if (d < (_born.containsKey(k) ? _farOut : _farIn)) out[k] = d;
        return;
      }
      final c = k.centerDirection..normalize();
      final reach = k.size * config.radius + config.maxElevation;
      if (c.scaled(config.radius).distanceTo(camera) - reach > _farOut) return;
      k.children.forEach(visit);
    }

    for (var f = 0; f < 6; f++) {
      visit(PatchKey(f, 0, 0, 0));
    }
    if (_centers.length > _maxCache * 2) {
      _centers.removeWhere((k, _) => !out.containsKey(k));
    }
    return out;
  }

  Future<void> _refresh(Map<PatchKey, double> wanted, vm.Vector3 camera,
      {int batch = _batch}) async {
    // Lo que falta: primero lo cercano sin su versión cercana.
    final missing = [
      for (final e in wanted.entries)
        if (e.value < _nearIn
            ? !(_built[e.key]?.near ?? false)
            : !_built.containsKey(e.key))
          (key: e.key, near: e.value < _nearIn, d: e.value),
    ]..sort((a, b) => (a.d + (a.near ? 0 : 200)).compareTo(b.d + (b.near ? 0 : 200)));
    if (missing.isNotEmpty) {
      _building = true;
      try {
        final pieces = missing.take(batch).toList();
        // En el hilo fijo del reparto: el índice de cuevas queda caliente
        // entre tandas (`scenery_v2.md` §2.2).
        final worker = await SceneryPlaceWorker.of(config);
        final built = await worker.place((
          measures: _measures,
          // El claro de práctica queda despejado (`tutorial_combate.md` §2).
          // y los asentamientos (`aldeas_y_liga.md` §14.10).
          keepouts: [
            ...PracticeSite.keepoutsFor(config),
            ...HomeShrine.keepoutsFor(config),
            ...SceneryClearings.all,
          ],
          pieces: [for (final p in pieces) (key: p.key, near: p.near)],
        ));
        for (var i = 0; i < pieces.length; i++) {
          final key = pieces[i].key;
          _built[key] = (data: built[i], near: pieces[i].near);
          // Si ya se mostraba (versión lejana), se reemplaza sin volver a
          // nacer: no hay fundido de entrada otra vez.
          if (_born.containsKey(key)) _put(key, camera);
        }
      } finally {
        _building = false;
        if (missing.length > batch) _sinceCheck = 1;
      }
    }
    _show(wanted, camera);
  }

  void _show(Map<PatchKey, double> wanted, vm.Vector3 camera) {
    for (final k in _born.keys.where((k) => !wanted.containsKey(k)).toList()) {
      _born.remove(k);
      _bushBorn.remove(k);
      _sigShown.remove(k);
      _sigCut.remove(k);
      _scan.remove(k);
      _tiers.remove(k);
      for (final l in _layers) {
        l.remove(k);
      }
      _impostors.remove(k);
      if (_solid.remove(k)) obstacles.remove(k);
    }
    for (final MapEntry(key: k, value: d) in wanted.entries) {
      if (!_built.containsKey(k)) continue;
      if (!_born.containsKey(k)) {
        _born[k] = _clock;
        _put(k, camera);
        continue;
      }
      final was = _tiers[k];
      final tier = _tiers[k] = _tier(was, d);
      if (tier != was) _redo.putIfAbsent(k, () => false);
      if (d > _solidOut && _solid.remove(k)) obstacles.remove(k);
    }
    _trim();
  }

  /// Pone (o vuelve a poner) el parche [k] en todas las capas: lo anota
  /// en la cola y [_pump] lo pone de a poco.
  void _put(PatchKey k, vm.Vector3 camera) {
    _tiers[k] = _tier(_tiers[k], _distance(k, camera));
    // Las matas nacen con el parche, o al llegar si llegan después.
    final born = _born[k]!;
    if (_built[k]!.data.understoryCount > 0) {
      _bushBorn.putIfAbsent(k, () => born == _clock ? born : _clock);
    }
    _pending.removeWhere((e) => e.$1 == k);
    for (var stage = 0; stage < 5; stage++) {
      _pending.add((k, stage));
    }
  }

  /// Pone capas pendientes hasta gastar [budget] instancias.
  void _pump(int budget, vm.Vector3 camera) {
    var spent = 0;
    while (_pending.isNotEmpty && spent < budget) {
      final (k, stage) = _pending.removeFirst();
      final b = _built[k];
      final born = _born[k];
      // Ya no se muestra (o se olvidó): nada que poner.
      if (b == null || born == null) continue;
      final tier = _tiers[k] ?? PatchTier.far;
      final p = _shown;
      final data = b.data;
      switch (stage) {
        case 0:
          // La firma de lo que se pone (para no rehacerlo sin cambios).
          _sigShown[k] = _scales(data);
          if (groundCut != null && _distance(k, camera) <= _cutReach + 40) {
            _sigCut[k] = _cutFlags(data);
          } else {
            _sigCut.remove(k);
          }
          _rocks.put(k, data.rocks, data.rockIds,
              born: born, tier: tier, presence: p);
          spent += data.rockCount;
        case 1:
          _trees.put(k, data.plants, data.plantIds,
              born: born, tier: tier, presence: p);
          spent += data.plantCount * (tier == PatchTier.detail ? 3 : 2);
        case 2:
          _bushes.put(k, data.understory, data.understoryIds,
              born: _bushBorn[k] ?? born, tier: tier, presence: p);
          _rosettes.put(k, data.understory, data.understoryIds,
              born: _bushBorn[k] ?? born, tier: tier, presence: p);
          _berries.put(k, data.understory, data.understoryIds,
              born: _bushBorn[k] ?? born, tier: tier, presence: p);
          spent += data.understoryCount;
        case 3:
          _impostors.put(k, data.plants, data.plantIds, born: born, presence: p);
          spent += data.plantCount;
        default:
          if (b.near && _distance(k, camera) <= _solidOut) {
            _putSolids(k, data);
            _solid.add(k);
          }
      }
    }
  }

  static PatchTier _tier(PatchTier? current, double d) {
    if (d < _detailIn) return PatchTier.detail;
    if (current == PatchTier.detail && d < _detailOut) return PatchTier.detail;
    if (d < _midIn) return PatchTier.mid;
    if (current != PatchTier.far && d < _midOut) return PatchTier.mid;
    return PatchTier.far;
  }

  /// Las formas sólidas de lo que sigue en pie, con su id (el de cada
  /// piedra lleva los cortes del pico, `SceneryObstacles.rockCuts`).
  void _putSolids(Object k, SceneryPatch data) {
    final p = presence;
    if (p == null) {
      obstacles.put(k, data.obstacles, data.obstacleIds);
      return;
    }
    final out = <double>[];
    final ids = <int>[];
    const st = Obstacle.stride;
    for (var i = 0; i < data.obstacleIds.length; i++) {
      if (p.scaleOf(data.obstacleIds[i]) <= 0) continue;
      out.addAll(data.obstacles.sublist(i * st, (i + 1) * st));
      ids.add(data.obstacleIds[i]);
    }
    obstacles.put(k, Float32List.fromList(out), Int64List.fromList(ids));
  }

  /// Lo picado cambia cerca del viajero: solo se rehacen las matas y
  /// piedras de los parches cercanos (cada golpe del pico).
  void _applyCut(vm.Vector3 camera) {
    for (final k in _born.keys) {
      if (_distance(k, camera) > _cutReach) continue;
      _scan[k] = true;
    }
  }

  // Parches de ~100 u: el del viajero y sus vecinos.
  static const _cutReach = 110.0;

  void _applyPresence(vm.Vector3 camera) {
    for (final k in _born.keys) {
      if (_distance(k, camera) > _presenceReach) continue;
      _scan[k] = _scan[k] ?? false;
    }
  }

  /// La escala de cada objeto del parche, como la piden las capas.
  Float32List _scales(SceneryPatch d) {
    final p = _shown;
    final out = Float32List(
        d.plantIds.length + d.rockIds.length + d.understoryIds.length);
    if (p == null) return out..fillRange(0, out.length, 1);
    var i = 0;
    for (final ids in [d.plantIds, d.rockIds, d.understoryIds]) {
      for (final id in ids) {
        out[i++] = p.scaleOf(id);
      }
    }
    return out;
  }

  /// Qué piedras y matas del parche esconde lo picado (1: escondida).
  Uint8List _cutFlags(SceneryPatch d) {
    final out = Uint8List(d.rockCount + d.understoryCount);
    if (groundCut == null) return out;
    for (var i = 0; i < d.rockCount; i++) {
      if (_cutRock(d.rocks, i * recordStride)) out[i] = 1;
    }
    for (var i = 0; i < d.understoryCount; i++) {
      if (_cutBush(d.understory, i * recordStride)) out[d.rockCount + i] = 1;
    }
    return out;
  }

  static bool _same(List<num>? a, List<num> b) {
    if (a == null || a.length != b.length) return false;
    for (var i = 0; i < a.length; i++) {
      if (a[i] != b[i]) return false;
    }
    return true;
  }

  /// Revisa parches de [_scan] hasta [budget] objetos, el más cercano
  /// primero: lo que cambió de escala se rehace ([_redo]); lo que solo
  /// cambió por lo picado, solo en sus capas de piedras y matas.
  void _drainScan(int budget, vm.Vector3 camera) {
    if (_scan.isEmpty) return;
    final order = _scan.keys.toList()
      ..sort((a, b) => _distance(a, camera).compareTo(_distance(b, camera)));
    var spent = 0;
    for (final k in order) {
      if (spent >= budget) break;
      final withCut = _scan.remove(k)!;
      final b = _built[k];
      if (b == null || !_born.containsKey(k)) continue;
      final data = b.data;
      final s = _scales(data);
      spent += s.length;
      if (!_same(_sigShown[k], s)) {
        _sigShown[k] = s;
        _redo[k] = true;
      }
      if (!withCut) continue;
      final c = _cutFlags(data);
      spent += data.rockCount + 5 * data.understoryCount;
      if (_same(_sigCut[k], c)) continue;
      _sigCut[k] = c;
      if (_redo[k] == true) continue;
      _rocks.refresh(k, _shown);
      _bushes.refresh(k, _shown);
      _rosettes.refresh(k, _shown);
      _berries.refresh(k, _shown);
    }
  }

  /// Rehace parches de [_redo] hasta gastar [budget] instancias, el más
  /// cercano primero.
  void _drainRedo(int budget, vm.Vector3 camera) {
    if (_redo.isEmpty) return;
    final order = _redo.keys.toList()
      ..sort((a, b) => _distance(a, camera).compareTo(_distance(b, camera)));
    var spent = 0;
    for (final k in order) {
      if (spent >= budget) break;
      final presence = _redo.remove(k)!;
      final b = _built[k];
      // Ya no se muestra o todavía no se puso: nada que rehacer.
      if (b == null || !_born.containsKey(k)) continue;
      final shown = _shown;
      final tier = _tiers[k] ?? PatchTier.far;
      for (final l in _layers) {
        l.setTier(k, tier, shown);
        if (presence) l.refresh(k, shown);
      }
      final data = b.data;
      if (presence) {
        _impostors.refresh(k, shown);
        if (_solid.contains(k)) _putSolids(k, data);
      }
      spent += data.rockCount +
          data.plantCount * (presence ? 3 : 2) +
          data.understoryCount * 2;
    }
  }

  /// Olvida lo repartido que no se muestra, si hay demasiado.
  void _trim() {
    final extra = _built.length - _maxCache;
    if (extra <= 0) return;
    final spare = _built.keys.where((k) => !_born.containsKey(k)).take(extra);
    for (final k in spare.toList()) {
      _built.remove(k);
    }
  }
}

// --- Isolates ---------------------------------------------------------------

typedef _Assets = ({
  List<MeshArrays?> treeMeshes,
  List<({MeshData lod0, MeshData lod1})> rocks,
  List<({MeshData lod0, MeshData lod1})> plants,
  List<({MeshData lod0, MeshData lod1})?> berries,
  ImpostorAtlas atlas,
  PlantMeasures measures,
  ({Uint8List rgba, int size}) clumps,
  ({Uint8List rgba, int size}) rosettes,
});

MeshData _meshData(MeshArrays m) => MeshData.build(
  positions: m.positions,
  normals: m.normals,
  colors: m.colors,
  // Hojas: la esquina y el recorte de cada tarjeta.
  texCoords: m.uvs,
  indices: m.indices,
);

/// Las mallas de todas las variantes y el atlas de los impostores.
_Assets _buildAssets(int seed) {
  final plants = buildPlantVariants(seed);
  return (
    // La malla de detalle de cada árbol, en la CPU: la tala la corta.
    treeMeshes: [for (final p in plants) p.kind.isTree ? p.lod0 : null],
    rocks: [
      for (final v in buildRockVariants(seed))
        (lod0: _meshData(v.lod0), lod1: _meshData(v.lod1)),
    ],
    plants: [
      for (final p in plants) (lod0: _meshData(p.lod0), lod1: _meshData(p.lod1)),
    ],
    // La fruta de cada mata (§5.7.1 de `recursos.md`), de las matas en adelante.
    berries: [
      for (final p in plants.skip(treePrototypeCount))
        switch (p.berryMesh) {
          null => null,
          final m => (lod0: _meshData(m), lod1: _meshData(m)),
        },
    ],
    // Desde el disco si ya se horneó este mismo bosque (§19).
    atlas: bakeImpostorsCached([
      for (final p in plants)
        if (p.kind.isTree) p,
    ]),
    clumps: (rgba: sceneryAtlas.rgba, size: sceneryAtlas.size),
    // El atlas del arbusto de rosetas (§3.14 de vegetacion_matematica.md).
    rosettes: (rgba: rosetteClumpAtlas.rgba, size: rosetteClumpAtlas.size),
    measures: [
      for (final p in plants)
        (
          height: p.height,
          trunkRadius: p.trunkRadius,
          crownCenter: p.crownCenter,
          crownRadii: p.crownRadii,
        ),
    ],
  );
}

/// Lo que queda en pie, sin lo que dibuja la tala (§5.11).
class _CutPresence implements SceneryPresence {
  _CutPresence(this._base, this._cuts, this._breaks);
  final SceneryPresence? _base;
  final TreeCutView _cuts;
  final RockBreakView _breaks;

  @override
  int get revision =>
      (_base?.revision ?? 0) * 7919 + _cuts.revision + _breaks.revision * 7;

  @override
  double scaleOf(int id) => _cuts.hides(id) || _breaks.hides(id)
      ? 0
      : (_base?.scaleOf(id) ?? 1.0);
}
