import 'dart:async';
import 'dart:io' show Platform;
import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart' show Node;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/math/node_rotation.dart';
import '../../../core/perf/sub_laps.dart';
import '../../../core/session/test_mode.dart';
import '../../audio/domain/sfx_rules.dart' show SfxKind;
import '../../audio/presentation/game_sounds.dart';
import '../../combat/domain/combat_items.dart';
import '../../combat/domain/fixed_step.dart';
import '../../combat/domain/weapon_pose.dart';
import '../../combat/domain/weapons.dart';
import '../../combat/presentation/body_weapon.dart';
import '../../combat/presentation/bow_photo.dart';
import '../../coop/domain/world_owner.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../digging/domain/dig_ops.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/presentation/traveler_model.dart';
import '../../storage/domain/storage_category.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/loot_feed.dart';
import '../../inventory/domain/recipes.dart';
import '../../wildlife/domain/hunt_loot.dart';
import '../../inventory/presentation/icon_atlas.dart';
import '../../inventory/presentation/inventory_ui.dart';
import '../../player/domain/traveler_body.dart';
import '../../player/domain/hand_sway.dart';
import '../../player/presentation/hand_view.dart';
import '../../player/presentation/held_bucket.dart';
import '../../player/presentation/held_food.dart';
import '../../resources/data/scenery_tree_source.dart';
import '../../resources/data/cave_glow.dart';
import '../../resources/data/small_node_field.dart';
import '../../resources/domain/chop_aim.dart';
import '../../resources/domain/chop_swing.dart';
import '../../resources/domain/tool_blade.dart';
import '../../resources/domain/tool_sweep.dart';
import '../../resources/domain/chopping.dart';
import '../../stations/domain/metal_items.dart';
import '../../resources/domain/drop_magnet.dart';
import '../../resources/domain/falling_log.dart';
import '../../resources/domain/glow_lights.dart';
import '../../resources/domain/night_glow.dart';
import '../../resources/domain/planted_trees.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../resources/domain/world_authority.dart';
import '../../resources/domain/world_changes.dart';
import '../../scenery/domain/scenery_presence.dart';
import '../../scenery/presentation/scenery_renderer.dart';
import '../../sky/domain/day_cycle.dart';
import '../../world/data/planet_flight_world.dart';
import '../../world/presentation/world_game.dart';
import '../../world/domain/render_quality.dart';
import '../../vegetation/data/lily_pad_field.dart';
import '../../vegetation/presentation/lily_pad_layer.dart';
import '../data/camp_store.dart';
import '../domain/local_lights.dart';
import '../domain/night.dart';
import '../domain/fire_recall.dart';
import '../domain/respawn.dart';
import 'planted_trees_view.dart';
import '../domain/test_kit.dart';
import '../../interaction/domain/aim_dot.dart';
import '../../interaction/domain/interact_rule.dart';
import '../../interaction/domain/notice_rules.dart';
import '../../interaction/domain/interact_target.dart';
import '../../interaction/domain/point_grid.dart';
import '../../interaction/presentation/target_outline.dart';
import 'camp_view.dart';
import '../../../core/perf/mem_log.dart';

/// Lo que se mira para actuar (§5.1).
class _Target {
  _Target.node(this.node, this.point, this.radius)
      : kind = _TargetKind.node,
        id = node!.id,
        log = null,
        drop = null,
        placed = null,
        felled = null;
  _Target.stump(this.id, Felled this.felled, this.point, this.radius)
      : kind = _TargetKind.stump,
        node = null,
        log = null,
        drop = null,
        placed = null;
  _Target.log(LogRecord this.log, this.point, this.radius)
      : kind = _TargetKind.log,
        id = log.id,
        node = null,
        drop = null,
        placed = null,
        felled = null;
  _Target.drop(DropRecord this.drop, this.point, this.radius)
      : kind = _TargetKind.drop,
        id = drop.id,
        node = null,
        log = null,
        placed = null,
        felled = null;
  _Target.placed(PlacedRecord this.placed, this.point, this.radius)
      : kind = _TargetKind.placed,
        id = placed.id,
        node = null,
        log = null,
        drop = null,
        felled = null;

  final _TargetKind kind;
  final int id;
  final ResourceNode? node;
  final Felled? felled;
  final LogRecord? log;
  final DropRecord? drop;
  final PlacedRecord? placed;
  final vm.Vector3 point;
  final double radius;

  /// Altura del golpe sobre la base (la da el barrido de la hoja, §5.13).
  double? hitHeight;

  /// Lo tocó la hoja del hacha (`recursos.md` §5.14): [point] es donde
  /// entró el filo, en la superficie; ahí se abre la muesca.
  bool byBlade = false;

  bool same(_Target? o) => o != null && o.kind == kind && o.id == id;
}

enum _TargetKind { node, stump, log, drop, placed }

/// El suelo para los troncos: el terreno y las formas de choque de la
/// escenografía (las de lo talado ya no están).
class _Ground implements LogGround {
  _Ground(this.world);
  final PlanetFlightWorld world;

  @override
  double surfaceRadius(vm.Vector3 d) => world.surfaceRadius(d);

  /// Solo lo bajo (troncos de pie, rocas): las formas de las copas son
  /// más anchas que lo que se ve y un tronco quedaba apoyado en el aire
  /// (`recursos.md` §5.10).
  @override
  vm.Vector3? obstaclePush(vm.Vector3 p, double r) {
    final len = p.length;
    if (len < 1e-6) return null;
    final above = len - world.surfaceRadius(p / len);
    if (above > FallingLog.obstacleHeight) return null;
    // Solo lo fijo: los troncos no chocan entre sí ni consigo mismos
    // (`movablePush`, §5.15).
    return world.obstacles.push(p, r);
  }
}

/// Lo talado, para la escenografía (`scenery_v2.md` §8): 1 entero, 0 no
/// se dibuja (el tocón lo pinta la fase 3), entre 0 y 1 rebrotando.
class _Presence implements SceneryPresence {
  _Presence(this.camp);
  final CampController camp;

  @override
  int get revision => camp._presenceRev;

  @override
  double scaleOf(int id) {
    final p = camp._world.presenceOf(id, camp._age);
    return switch (p.show) {
      NodeShow.present => 1,
      NodeShow.growing => p.growth,
      NodeShow.stump || NodeShow.gone => 0,
    };
  }
}

/// La fruta de las matas de bayas, para la escenografía (`recursos.md`
/// §5.7.1): 0 sacudida, 1 puesta, con fundido entre medio.
class _BerryPresence implements SceneryPresence {
  _BerryPresence(this.camp);
  final CampController camp;

  @override
  int get revision => camp._berryRev;

  @override
  double scaleOf(int id) => camp._world.berriesShown(id, camp._age);
}

/// La fase 3 en el juego (`recursos.md`): inventario, barra, recoger,
/// talar, troncos, fogatas, lechos, antorcha, noche, dormir y reaparecer.
/// Se engancha al juego como el loop de plumas (`onCampFrame`).
class CampController implements InventoryUiModel {
  /// El de la partida que se ve (para `--foto-tala`, `recursos.md` §5.11).
  static CampController? live;

  CampController(this.game, this.coop, {CampStore? store})
      : _store = store ?? CampStore() {
    live = this;
    // Lo que crece al jugar (`rendimiento.md` §9).
    MemLog.size('troncos', () => _world.logs.length);
    MemLog.size('golpesArbol', () => _world.hits.length);
    MemLog.size('talados', () => _world.felled.length);
    MemLog.size('bayas', () => _world.berries.length);
    MemLog.size('plantados', () => _world.planted.length);
    game
      ..onCampFrame = _frame
      ..spawnSpot = _spawnSpot;
    _owner = WorldOwner(coop.gate, () {
      if (_seed != null) _saveWorld();
    });
    final previous = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) previous?.call(from, data);
    };
    _loadPlayer();
    if (TestMode.on) _loadTestKit();
    // Lo que ya está en la mochila (partida guardada, kit de prueba)
    // enseña sus recetas: una partida con arco y sin la receta de la
    // flecha la aprende al cargar (dueño, 2026-12-13).
    for (final r in _crafting.learnFromInventory(inventory)) {
      _toast('Receta nueva: ${Items.of(r.result).name}');
      _playerDirty = true;
    }
    // Todo lo que entra a la mochila avisa abajo a la izquierda (§8.2) y
    // enseña sus recetas, venga de donde venga (recoger, fabricar,
    // comprar, pescar, el kit...): antes solo [receive] y [craft].
    inventory.onGained = (id, n) {
      lootFeed.add(id, n, inventory.count(id), _clock);
      for (final r in _crafting.learnFrom(id)) {
        _toast('Receta nueva: ${Items.of(r.result).name}');
        _playerDirty = true;
      }
      if (id == Items.antorcha && !_torchTipShown) {
        _torchTipShown = true;
        _playerDirty = true;
        _toast('Antorcha: T la prende; alumbra de noche');
      }
    };
    unawaited(IconAtlas.load());
  }

  final WorldGame game;
  final CoopController coop;
  final CampStore _store;
  static const _cycle = DayCycle();

  // ── Estado del jugador ─────────────────────────────────────────────

  @override
  final Inventory inventory = Inventory(size: TestMode.on ? TestKit.bagSize : 40);

  /// Avisos de botín abajo a la izquierda (`recursos.md` §8.2).
  final LootFeed lootFeed = LootFeed();

  /// Sube cuando hay que redibujar los avisos de botín (cada cuadro
  /// mientras haya alguno).
  final ValueNotifier<int> lootFrame = ValueNotifier(0);

  /// El reloj de los avisos de botín.
  double get lootClock => _clock;
  final Crafting _crafting = Crafting();

  @override
  final ValueNotifier<int> revision = ValueNotifier(0);
  @override
  final ValueNotifier<int> selected = ValueNotifier(0);
  @override
  final ValueNotifier<bool> open = ValueNotifier(false);
  @override
  final ValueNotifier<String?> prompt = ValueNotifier(null);
  @override
  final ValueNotifier<List<String>> toasts = ValueNotifier(const []);

  /// Las manos de la vista no se ven (pantalla de inicio, vista de obra
  /// con la cámara libre): bajan y se esconden con su fundido.
  bool Function() hideHands = () => false;

  /// Qué llevas y qué hace, sobre la barra, un momento al elegir la
  /// casilla (§8.2): nunca en el centro ni volando.
  @override
  final ValueNotifier<String?> slotHint = ValueNotifier(null);
  double _slotHintUntil = 0;
  static const slotHintSeconds = 2.2;
  @override
  final ValueNotifier<bool> hudVisible = ValueNotifier(true);
  @override
  final ValueNotifier<bool> barDimmed = ValueNotifier(false);

  /// 0..1: negro al dormir (§9.3).
  final ValueNotifier<double> sleepFade = ValueNotifier(0);

  // ── Volver a la fogata (`volver_a_la_fogata.md`) ───────────────────

  /// El cartel de la habilidad en el HUD (zona E), o null.
  final ValueNotifier<String?> recallHint = ValueNotifier(null);

  /// Los textos (español; inglés cuando haya idioma, slang).
  static const recallText = FireRecallText('es');

  final FireRecall _recall = FireRecall();

  /// Las fogatas usadas (a menos de [usedReach] u), la última manda.
  RespawnBook _usedFires = RespawnBook();

  /// Adónde lleva [game.respawn] al llegar (null: lo de siempre).
  (vm.Vector3, vm.Vector3)? _recallTo;

  /// Al llegar sin fogata usada: el punto de inicio (ni fogata fijada ni
  /// lecho).
  bool _recallStart = false;

  /// El velo al llegar (s desde que llegó; -1 sin velo).
  double _recallFadeT = -1;
  double _usedAt = 0;

  /// A esta distancia (u) de una fogata cuenta como usada.
  static const usedReach = 2.5;
  static const _recallFadeOut = 0.8;

  bool _playerDirty = false;
  double _playerSaveAt = 0;

  // ── Mundo ──────────────────────────────────────────────────────────

  WorldChanges _world = WorldChanges();
  late WorldAuthority _authority = WorldAuthority(_world, floor: _floorOf);

  /// El suelo real para que ningún suelto nazca enterrado (`recursos.md`
  /// §6.1).
  double _floorOf(vm.Vector3 d) => game.flightWorld.floorRadius(d);
  int? _seed;
  SmallNodeField? _field;

  /// Nenúfares (`water.md` §13).
  LilyPadLayer? _lilies;

  /// Las operaciones del pico, con las esferas de las cuevas
  /// (`picar.md` §13): de ahí salen los hongos de cueva
  /// (`scenery_v2.md` §21.4). Lo pone quien arma la página.
  DigOps Function()? caveOps;
  int _caveOpsVersion = -1;
  List<ResourceNode> _caveGlow = const [];

  /// Los hongos de las cuevas de ruido (`cuevas_v2.md` §7): los pone el
  /// pico con las secciones que tiene cargadas; [noiseGlowVersion] cambia
  /// cuando cambian.
  List<ResourceNode> noiseGlow = const [];
  int noiseGlowVersion = 0;
  int _noiseGlowSeen = -1;

  /// Cuánto tardó el último armado de las plantas de cueva (µs) y cuántas
  /// veces corrió (la foto de la cueva lo anota, `picar.md` §5).
  int lastCaveGlowUs = 0, caveGlowCount = 0;
  SceneryTreeSource? _treesV2;

  /// Para la escenografía: sube con cada cambio del mundo y, mientras
  /// algo rebrota, cada 5 s.
  int _presenceRev = 0;
  int _presenceWorldRev = -1;
  double _presenceTickAt = 0;
  late final _Presence _presence = _Presence(this);
  late final _BerryPresence _berryPresence = _BerryPresence(this);

  /// Sube cuando la fruta de alguna mata cambia (§5.7.1).
  int _berryRev = 0;
  int _berryWorldRev = -1;
  bool _berryWasFading = false;
  double _berryTickAt = -1e9;
  CampView? _view;
  RespawnBook _respawn = RespawnBook();

  /// Reloj del mundo para tala y rebrote (s): se guarda con los cambios y
  /// no vuelve a 0 al abrir el juego (el del cielo sí).
  double _age = 0;
  bool _worldDirty = false;
  double _worldSaveAt = 0, _ageSentAt = 0;

  /// Invitado: ya llegó el estado del anfitrión.
  bool _gotWorld = false;
  Object? _sessionSeen;

  double _clock = 0;

  /// Cada cuánto salta polvo deslizando (`flight.md` «Deslizarse con C»).
  double _slideDust = 0;
  final List<(String, double)> _toastList = [];

  // ── Cuadro a cuadro ────────────────────────────────────────────────

  final vm.Vector3 _pos = vm.Vector3.zero();
  vm.Vector3 _up = vm.Vector3(0, 1, 0);
  final vm.Vector3 _fwd = vm.Vector3(1, 0, 0);

  /// Apuntar se recalcula a 20 Hz (presupuesto de lógica, §11).
  double _pickT = 0;
  final Map<int, vm.Vector3> _pull = {};
  bool _onFoot = false, _grounded = false;
  double _night = 0;

  vm.Vector3? _scanAt;
  int _scanWorldRev = -1, _scanFieldRev = -1, _scanTreeRev = -1;
  double _scanClock = -1;
  final Map<int, ResourceNode> _small = {};
  final Map<int, ResourceNode> _trees = {};

  /// Lo mismo en rejillas de 4 u (y los tocones cercanos), para que la E
  /// mire solo lo que está cerca (§5.1). Se arman en `_scan`.
  final PointGrid<ResourceNode> _smallGrid = PointGrid(4), _treeGrid =
      PointGrid(4);
  final List<int> _nearStumps = [];

  _Target? _target;

  /// Apuntas a un árbol, un tocón, un tronco caído o una piedra: el clic
  /// con hacha o pico es talar o picar, no un tajo de pelea (`recursos.md`
  /// §5.11–5.12: el arco blanco del tajo tapaba la vista de cerca).
  bool get aimsAtWood {
    // También si la hoja alcanza madera aunque no salga el aviso (§5.13).
    final t = _target ?? (_onFoot ? _sweep(quiet: true) : null);
    if (t == null) return false;
    return switch (t.kind) {
      _TargetKind.stump || _TargetKind.log => true,
      _TargetKind.node =>
        t.node?.kind == NodeKind.tree || t.node?.kind == NodeKind.rock,
      _ => false,
    };
  }

  /// Apuntas a una piedra del mundo: la pista del pico es la de picarla,
  /// no la del suelo (§5.12).
  bool get aimsAtRock => _target?.node?.kind == NodeKind.rock;

  /// A qué apunta la mano, para el registro de las pruebas de fotos.
  String aimReport(int nodeId) {
    final n = _trees[nodeId];
    final eye = game.cameraPosition;
    return 'suelo=$_grounded pie=$_onFoot foco=${_focus?.name} '
        'objetivo=${_target?.kind.name}/${_target?.node?.kind.name} '
        'nodo=${n == null ? 'no cargado' : '${n.kind.name} a ${n.base.distanceTo(_pos).toStringAsFixed(2)} u'} '
        'ojo=${n == null ? '-' : eye.distanceTo(n.base).toStringAsFixed(2)} '
        'presencia=${_world.presenceOf(nodeId, _age).show.name} '
        'golpes=$rockHits daño=${_world.chipped[nodeId]?.damage}';
  }

  /// Golpes de pico a piedras del mundo (para las pruebas de fotos).
  int rockHits = 0;

  /// El pico en la mano (la herramienta de arriba abajo, `picar.md` §7).
  bool get _pickInHand => _swingTool?.overhead ?? false;

  // Golpe (§5.2): anticipación, golpe a 0,33 s, rebote.
  static const _swingTime = ChopSwing.duration, _impactAt = ChopSwing.impactAt;
  double _swingT = -1;
  bool _swingHit = false;

  /// El tajo pegó en algo (rebota) o siguió de largo (§5.1 de
  /// `primera_persona.md`).
  bool _swingLanded = false;
  final ChopPose _chop = ChopPose();

  /// El tajo avanza a paso fijo (`recursos.md` §5.14, nunca por cuadro):
  /// la hoja se barre de un paso al siguiente.
  final CombatStep _swingStep = CombatStep();

  /// Cuándo tocó la hoja (s del tajo): ahí se queda y rebota.
  double _swingHitAt = ChopSwing.impactAt;

  /// La altura de la hoja sobre los pies, fijada al empezar el tajo por la
  /// mira (§5.13): la usan la hoja y el brazo en 3.ª persona.
  double _bladeHeight = TravelerBody.chopHeight;

  /// Las manos a la vista en 1.ª persona (`primera_persona.md` §4).
  HandView? _hands;

  /// Las manos de la 1.ª persona (el gancho y la tela salen de ellas).
  HandView? get hands => _hands;

  /// La mano se estira hacia algo (acariciar una criatura,
  /// `criaturas.md` §17.10.5): en 1.ª persona, el gesto de agarrar.
  void handTouch() {
    if (game.firstPersonAmount > 0.5) _hands?.grab();
  }

  /// La hoja de la mano de la vista en el mundo (`combate.md` §18.16):
  /// null si no se ve.
  (vm.Vector3, vm.Vector3)? get visibleBlade => _hands?.bladeWorld();

  /// El vaivén de la mano de 1.ª persona (fotos, `--foto-mano-quieta`).
  HandSway? get debugHandSway => _hands?.sway;

  /// La punta de la flecha que se ve en el arco (`combate.md` §18.17): la
  /// de la vista en 1.ª persona o la del cuerpo en 3.ª; null si no hay.
  vm.Vector3? get visibleArrowTip =>
      _hands?.arrowTipWorld() ?? _bodyWeapon?.arrowTipWorld();

  /// La pose del arma para la mano de la vista (`combate.md` §4.6): la pone
  /// el combate cada cuadro; las herramientas usan su propio tajo.
  WeaponPose weaponPose = WeaponPose.rest;

  /// El arma en el cuerpo en 3.ª persona (`combate.md` §17.9).
  BodyWeapon? _bodyWeapon;

  /// El balde colgado del asa (`combate.md` §18.28).
  late final HeldBucket _bucket = HeldBucket((id) => _view?.bodyItem(id));

  /// Bayas o pez en la mano del cuerpo (`primera_persona.md` §12.2).
  late final HeldFood _food = HeldFood((id) => _view?.bodyItem(id));

  /// Al echar el agua del balde: se inclina un rato (§18.28).
  void pourHeld() => _bucket.pour();

  /// La boca del balde que se ve (vista en 1.ª persona o cuerpo en 3.ª):
  /// de ahí sale el chorro (`water.md` §12.12).
  ({vm.Vector3 at, double r})? bucketMouth() =>
      game.firstPersonAmount > 0.5
          ? _hands?.hangMouthWorld()
          : _bucket.mouthWorld();

  /// La mano de hechizos (`combate.md` §17.4): el color del hechizo
  /// elegido y si la Barrera está arriba. Los pone el combate.
  vm.Vector3 spellColor = vm.Vector3(0.7, 0.8, 1);
  bool spellBarrier = false;
  double _handGait = 0;
  _Target? _swingTarget;

  // Agacharse a recoger.
  double _crouchT = -1;

  // Mantener E.
  _Target? _holdTarget;
  double _holdT = -1;
  bool _holdDone = false;

  // Sentado junto al fuego / acostado.
  int? _sittingAt, _lyingOn;
  final SleepVote _votes = SleepVote();
  double _sleepT = -1;
  double _sleepTo = 0;

  // Antorcha.
  bool _torchOn = false;

  /// Ya se avisó qué hace la antorcha (la primera vez que la tienes, §7.3).
  bool _torchTipShown = false;

  // Colocar.
  double _placeYaw = 0;
  vm.Vector3? _ghostAt;
  bool _ghostOk = false;

  // Troncos que caen (física a paso fijo, §5.4).
  final Map<int, FallingLog> _sims = {};

  /// El sacudón de cada tronco golpeado: cuándo y hacia dónde (§5.17.1).
  final Map<int, ({double at, vm.Vector3 dir})> _logJolt = {};

  /// Los árboles en pie que tiemblan por un golpe (§5.18.3).
  final Map<int, ({double at, vm.Vector3 dir})> _treeJolt = {};

  void _shiverTrees() {
    if (_treeJolt.isEmpty) return;
    final cuts = SceneryRenderer.current?.cuts;
    _treeJolt.removeWhere((id, j) {
      final done = _age - j.at >= ChopTuning.joltTime;
      cuts?.lean(id, j.dir, done ? 0 : ChopTuning.shiver(_age - j.at));
      return done;
    });
  }
  double _logAcc = 0;

  /// Los troncos que empujó el viajero (§5.15): al quedar quietos, quien
  /// los empujó manda la pose nueva.
  final Set<int> _pushedLogs = {};

  /// El radio del cuerpo del viajero a pie (`FlightTuning.bodyRadius`).
  static const _bodyRadius = 0.15;

  late final vm.Vector3? Function(vm.Vector3, double) _logPushFn = _logPush;

  /// La pose de un tronco: la de su física si la tiene, si no la guardada.
  (vm.Vector3, vm.Vector3) _logPose(LogRecord l) {
    final s = _sims[l.id];
    return s == null ? (l.center, l.axis) : (s.center, s.axis);
  }

  /// Los troncos y la leña también atajan el cuerpo (§5.15): cuánto sacar
  /// una esfera [p]/[r] de todos los que toca.
  vm.Vector3? _logPush(vm.Vector3 p, double r) {
    vm.Vector3? out;
    for (final l in _world.logs.values) {
      final (c, a) = _logPose(l);
      if (c.distanceToSquared(p) > math.pow(l.length / 2 + l.radius + r, 2)) {
        continue;
      }
      final push = FallingLog.capsulePush(p, r, c, a, l.length, l.radius);
      if (push != null) out = out == null ? push : out + push;
    }
    return out;
  }

  /// A paso fijo: el viajero que camina contra un tronco lo empuja un
  /// poco (§5.15); lo liviano (la leña) se mueve, un tronco entero casi
  /// nada.
  void _shoveLogs() {
    if (!_onFoot) return;
    final rider = game.localState.rider;
    final vel = rider.forward * rider.speed + rider.drift;
    if (vel.length2 < 1e-6) return;
    const reach = _bodyRadius + 0.02;
    for (final l in _world.logs.values) {
      final (c, a) = _logPose(l);
      if (c.distanceToSquared(_pos) >
          math.pow(l.length / 2 + l.radius + reach, 2)) {
        continue;
      }
      final push = FallingLog.capsulePush(
        _pos,
        reach,
        c,
        a,
        l.length,
        l.radius,
      );
      if (push == null || push.length2 < 1e-12) continue;
      final n = push.normalized();
      if (vel.dot(n) >= 0) continue; // no va hacia el tronco
      final ax = a.normalized();
      final at = c + ax * (_pos - c).dot(ax).clamp(-l.length / 2, l.length / 2);
      final sim = _sims[l.id] ??= FallingLog.lying(
        center: c.clone(),
        axis: a.clone(),
        length: l.length,
        radius: l.radius,
      );
      sim.shove(at, n, vel);
      _pushedLogs.add(l.id);
      _logSent.remove(l.id);
    }
  }
  final Set<int> _logSent = {};

  // Sueltos que vuelan hacia el jugador.
  final Map<int, double> _asked = {};

  /// De dónde salió lo que pediste tomar (para que vuele a la mano,
  /// `recursos.md` §5.9): `n<id>` nodos, `i<id>` objetos sueltos.
  final Map<String, vm.Vector3> _pickFrom = {};

  /// Alto de lo que te tapa en [p] (u): la mata de pasto alto o el
  /// arbusto más alto a cuyo lado estás (0: nada). Para esconderse
  /// agachado (`primera_persona.md` §10).
  double _coverAt(vm.Vector3 p) {
    var best = 0.0;
    _smallGrid.near(p, 0.6, (n) {
      if (n.kind != NodeKind.tallGrass) return;
      final r = 0.3 * n.scale;
      if (n.base.distanceToSquared(p) > r * r) return;
      if (_world.presenceOf(n.id, _age).show != NodeShow.present) return;
      best = math.max(best, n.height * n.scale);
    });
    _treeGrid.near(p, 2, (n) {
      if (n.kind != NodeKind.bush) return;
      final r = n.pickRadius * 1.2;
      if (n.base.distanceToSquared(p) > r * r) return;
      best = math.max(best, n.height);
    });
    return best;
  }

  /// Lo recogido llegó a la mano (`recursos.md` §5.9): el enganche del
  /// sonido «en la mano» (lo pone la música; el de entrar a la mochila
  /// sigue en [receive]).
  void Function(String item)? onPickupInHand;
  final vm.Vector3 _pickupChest = vm.Vector3.zero();

  String get _me => '${coop.session?.localId ?? 0}';
  bool get _authorityHere => coop.session == null || coop.session!.isHost;

  double _expireAt = 0, _pruneAt = 0;

  /// La limpieza (`rendimiento.md` §9.6): cada 2 s el anfitrión borra los
  /// troncos y sueltos que nadie tocó en [WorldChanges.expireAfter] (ya
  /// fundidos); cada 10 s cada PC poda de su memoria lo que volvió a su
  /// estado de semilla.
  void _cleanUp() {
    if (_age - _expireAt >= 2) {
      _expireAt = _age;
      if (_authorityHere &&
          (_world.expiredLogs(_age).isNotEmpty ||
              _world.expiredDrops(_age).isNotEmpty)) {
        _request({'k': 'vencer'});
      }
    }
    if (_age - _pruneAt >= 10) {
      _pruneAt = _age;
      _world.prune(_age);
    }
  }

  // ── Guardado del jugador ───────────────────────────────────────────

  void _loadPlayer() {
    final d = _store.loadPlayer();
    if (d == null) return;
    inventory.loadJson(d['inventario']);
    for (final r in (d['recetas'] as List?) ?? const []) {
      _crafting.known.add('$r');
    }
    _torchTipShown = d['avisoAntorcha'] == true;
    game.hunger.load(d['saciedad']);
    selected.value = ((d['barra'] as num?)?.toInt() ?? 0)
        .clamp(0, Inventory.hotbarSize - 1);
    revision.value++;
  }

  /// `--prueba` (`guia.md` §6): la mochila del kit (sin guardarla).
  void _loadTestKit() {
    inventory.loadJson(null);
    for (final (id, n) in TestKit.all) {
      inventory.add(id, n);
    }
    _torchTipShown = true;
    selected.value = 0;
    revision.value++;
  }

  /// `--prueba`: ya se puso la fogata de al lado.
  bool _testFireDone = false;

  /// `--prueba`: una fogata a 1,2 u delante del viajero, la primera vez
  /// que pisa suelo (si no hay otra a menos de 6 u).
  void _testCampfire() {
    _testFireDone = true;
    for (final p in _world.placed.values) {
      if (p.type == Items.fogata && p.position.distanceTo(_pos) < 6) return;
    }
    final d = (_pos + _fwd * 1.2).normalized();
    if (game.flightWorld.isWater(d)) return;
    final at = d * game.flightWorld.surfaceRadius(d);
    final n = _normalAt(at);
    _request({
      'k': 'colocar',
      'o': Items.fogata,
      'p': vecJson(at),
      'u': vecJson(n),
      'g': _yawToward(n),
    });
  }

  /// Pruebas con guion (`--prueba-recluta`): pone [type] (fogata o
  /// lecho) en [at], sin sacarlo de la mochila.
  void placeForProbe(String type, vm.Vector3 at) {
    final n = _normalAt(at);
    _request({
      'k': 'colocar',
      'o': type,
      'p': vecJson(at),
      'u': vecJson(n),
      'g': _yawToward(n),
    });
  }

  void _savePlayer() {
    _playerDirty = false;
    // `--prueba` no guarda: la partida de siempre queda como estaba.
    if (TestMode.on) return;
    _store.savePlayer({
      'inventario': inventory.toJson(),
      'recetas': _crafting.known.toList(),
      'barra': selected.value,
      'avisoAntorcha': _torchTipShown,
      'saciedad': game.hunger.toJson(),
    });
  }

  void _invChanged() {
    _playerDirty = true;
    revision.value++;
  }

  void _loadPlanet(int seed) {
    if (_seed != null) _saveWorld();
    _seed = seed;
    _owner.loaded(seed);
    _detachTools();
    _view?.dispose();
    _view = CampView(game.scene, game.flightWorld.surfaceRadius);
    // Los árboles plantados (`recursos.md` §5.16).
    _planted?.dispose();
    _planted = PlantedTreesView(
        game.flightWorld.sampler.config.seed, () => _world);
    _view!.root.add(_planted!.root);
    _field = SmallNodeField(game.flightWorld.sampler);
    _lilies?.dispose();
    _lilies = LilyPadLayer(game.scene, LilyPadField(_field!));
    // Roce de hierbas al pasar (`audio.md` §10.3).
    // Escondite al agacharse (`primera_persona.md` §10).
    game.coverAt = _coverAt;
    GameSounds.tallPlantsNear = _tallPlantsNear = (p, r) =>
        _field?.near(p, r).any((n) =>
            n.kind == NodeKind.tallGrass || n.kind == NodeKind.bush) ??
        false;
    _treesV2 = SceneryTreeSource(game.flightWorld.sampler);
    _treeSources = MergedNodeSource([_treesV2!, _planted!]);
    SceneryRenderer.presence = _presence;
    SceneryRenderer.berryPresence = _berryPresence;
    _resetWorld();
    final d = _store.loadWorld(seed);
    final mine = _owner.mine && coop.session == null;
    if (d != null && mine) {
      _world.loadJson(d);
      _age = (d['edad'] as num?)?.toDouble() ?? 0;
    }
    _loadExtras(mine ? d : null);
    _respawn = RespawnBook.fromJson(_store.loadRespawn(seed));
    _usedFires = RespawnBook.fromJson(
        _store.readJson(['mundos', '$seed', 'fogatas_usadas.json'])?['puntos']);
    _attachTools();
  }

  void _resetWorld() {
    _world = WorldChanges();
    _authority = WorldAuthority(_world, floor: _floorOf);
    _presenceRev++;
    _sims.clear();
    _logSent.clear();
    _asked.clear();
    _scanAt = null;
    final v = _view;
    if (v != null) {
      for (final id in v.logIds.toList()) {
        v.removeLog(id);
      }
    }
  }

  /// Guarda ya lo pendiente (Esc › Guardar y salir, `ui.md` §13.2).
  void saveNow() {
    if (_playerDirty) _savePlayer();
    if (_worldDirty) _saveWorld();
  }

  /// Si este mundo es del jugador (`coop.md` §9).
  late final WorldOwner _owner;

  void _saveWorld() {
    final seed = _seed;
    _worldDirty = false;
    if (seed == null || !_authorityHere || !_owner.mine || TestMode.on) {
      return;
    }
    _store.saveWorld(
        seed, {..._world.toJson(_age), 'edad': _age, ..._extrasJson()});
  }

  // ── Partes del mundo de otros (flechas clavadas, fuego; `coop.md`) ──

  final Map<String, (Object? Function(), void Function(Object?))> _extras =
      {};
  Map<String, Object?> _extraData = const {};

  /// Otra parte del mundo que se guarda con él y viaja al que entra a la
  /// sala (en `f3mundo`): [save] da su JSON; [load] lo pone (null: nada
  /// guardado, empezar de cero). Si el mundo ya se cargó, [load] se llama
  /// ya.
  void worldExtra(String name,
      {required Object? Function() save,
      required void Function(Object? json) load}) {
    _extras[name] = (save, load);
    load(_extraData[name]);
  }

  /// Algo de una parte de [worldExtra] cambió: guardar el mundo.
  void markWorldDirty() => _worldDirty = true;

  Map<String, Object?> _extrasJson() => {
        'extra': {for (final e in _extras.entries) e.key: e.value.$1()},
      };

  void _loadExtras(Map<String, Object?>? d) {
    _extraData = (d?['extra'] as Map?)?.cast<String, Object?>() ?? const {};
    for (final e in _extras.entries) {
      e.value.$2(_extraData[e.key]);
    }
  }

  void _attachTools() {
    final v = _view!;
    final t = game.traveler;
    t.elbows[0].add(v.axeInHand);
    t.elbows[1].add(v.torchInHand);
    _hands = HandView(v.root);
    v.onPickupArrived = (item) => onPickupInHand?.call(item);
  }

  void _detachTools() {
    final v = _view;
    if (v == null) return;
    final t = game.traveler;
    t.elbows[0].remove(v.axeInHand);
    t.elbows[1].remove(v.torchInHand);
  }

  /// El gancho del roce de hierbas que puso este campamento.
  bool Function(vm.Vector3, double)? _tallPlantsNear;

  void dispose() {
    if (identical(GameSounds.tallPlantsNear, _tallPlantsNear)) {
      GameSounds.tallPlantsNear = null;
    }
    if (identical(live, this)) live = null;
    if (identical(game.flightWorld.movablePush, _logPushFn)) {
      game.flightWorld.movablePush = null;
    }
    if (_playerDirty) _savePlayer();
    if (_worldDirty) _saveWorld();
    _owner.dispose();
    _detachTools();
    _planted?.dispose();
    _view?.dispose();
    _lilies?.dispose();
    _outline?.dispose();
    if (identical(SceneryRenderer.berryPresence, _berryPresence)) {
      SceneryRenderer.berryPresence = null;
    }
    if (identical(SceneryRenderer.presence, _presence)) {
      SceneryRenderer.presence = null;
    }
    game
      ..onCampFrame = null
      ..spawnSpot = null;
    for (final n in [
      revision,
      selected,
      open,
      prompt,
      toasts,
      lootFrame,
      hudVisible,
      barDimmed,
      sleepFade,
      recallHint,
    ]) {
      n.dispose();
    }
  }

  // ── El cuadro ──────────────────────────────────────────────────────

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _loadPlanet(seed);
    final view = _view!;
    _clock += dt;
    _age += dt;
    _watchSession();
    _cleanUp();

    final ride = game.localState;
    final rider = ride.rider;
    _pos.setFrom(rider.position);
    _up = rider.up;
    _fwd.setFrom(rider.forward);
    _onFoot = !ride.mounted && !ride.mounting;
    // Vadeando (agua de la rodilla al pecho) sigue de pie, con el arma en
    // la mano; solo nadando se guarda (`pesca_y_cocina.md` §5.4.2).
    _grounded = _onFoot && rider.isGrounded && !rider.afloat;
    // Deslizando: polvo o pasto que salta de los pies (`flight.md`).
    if (_onFoot && rider.sliding && rider.isGrounded) {
      _slideDust -= dt;
      if (_slideDust <= 0) {
        _slideDust = 0.09;
        view.particles
            .dust(rider.position - _up * 0.1 + rider.forward * 0.12, _up);
      }
    }
    // Nadando también se busca, pero solo lo de otros sistemas (montar a
    // la acuática, `criaturas.md` §7.3.6).
    final gate = InteractPicker.gate(
      onFoot: _onFoot,
      grounded: rider.isGrounded,
      inWater: rider.afloat,
    );
    _pickOwn = gate.own;
    barDimmed.value = !_grounded;
    if (TestMode.on && !_testFireDone && _grounded && _clock > 1.5) {
      _testCampfire();
    }
    _night = Night.factor(_cycle, _up, game.worldTime);

    // Las partes de «recursos» en `--medir` (rendimiento, 2026-12-14).
    SubLaps.start();
    _updatePresence();
    _checkUndermined();
    SubLaps.mark('recursos:presencia');
    final planted = _planted;
    if (planted != null) view.syncSprouts(planted.update(_age, _pos));
    _scan();
    SubLaps.mark('recursos:barrido');
    _pickT -= dt;
    if (!gate.any || open.value || _sleepT >= 0) {
      _clearFocus();
    } else if (_pickT <= 0) {
      _pickT = 0.05;
      _pick();
    }
    _updateHold(dt);
    _updateSwing(dt);
    _updateRest(dt);
    _updateLogs(dt);
    _updateDrops();
    _updatePlacing();
    _updateTools(dt);
    _updateSleep(dt);
    _updateRecall(dt);
    _updatePrompt();
    _updateToasts();
    if (lootFeed.entries.isNotEmpty) {
      lootFeed.step(_clock);
      lootFrame.value++;
    }
    // El brillo de borde del objetivo único (§5.1).
    final focus = _focus;
    (_outline ??= TargetOutline(game.scene)).update(dt,
        key: focus?.key,
        point: focus?.point,
        radius: focus?.radius ?? 0.1,
        camera: game.cameraPosition);
    SubLaps.mark('recursos:acciones');
    for (final h in frameHooks) {
      h(dt);
      SubLaps.mark('recursos:${frameHookNames[h] ?? 'otros'}');
    }

    // Lo recogido vuela a la mano de la vista o, en 3.ª, al pecho.
    final hands = _hands;
    if (hands != null && hands.showing) {
      view.pickupHand = hands.grabAt;
    } else {
      view.pickupHand = _pickupChest
        ..setFrom(_pos)
        ..addScaled(_up, TravelerBody.chestAboveCenter);
    }
    view.swayGrass(game.cameraPosition, game.worldTime);
    view.update(dt, game.cameraPosition, _night,
        torchAt: _torchFlameAt, torchUp: _up, torchLean: _fwd * -0.05);
    view.updateNight(dt, _pos, _night, quality: game.qualityMode.value);
    _lilies?.update(dt, game.cameraPosition, _pos,
        (p) => game.waterRipples.height(p, game.worldTime));
    _updateLights(dt);
    SubLaps.mark('recursos:vista');

    // Guardados (no en cada cuadro).
    if (_playerDirty && _clock - _playerSaveAt > 5) {
      _playerSaveAt = _clock;
      _savePlayer();
    }
    if (_worldDirty && _clock - _worldSaveAt > 20) {
      _worldSaveAt = _clock;
      _saveWorld();
    }
    final s = coop.session;
    if (s != null && s.isHost && _clock - _ageSentAt > 10) {
      _ageSentAt = _clock;
      s.sendGame({'k': 'f3edad', 'edad': _age});
    }
  }

  // ── Qué hay cerca ──────────────────────────────────────────────────

  static const _showRadius = 25.0;

  ResourceNodeSource get _treeSource => _treeSources!;

  /// Los árboles del mundo y los plantados (§5.16).
  MergedNodeSource? _treeSources;
  int _scanPlantRev = 0;
  PlantedTreesView? _planted;

  void _updatePresence() {
    _updateBerries();
    if (_world.revision != _presenceWorldRev) {
      _presenceWorldRev = _world.revision;
      _presenceRev++;
    }
    if (_clock - _presenceTickAt < 5) return;
    _presenceTickAt = _clock;
    for (final id in _world.felled.keys) {
      if (_world.presenceOf(id, _age).show == NodeShow.growing) {
        _presenceRev++;
        return;
      }
    }
  }

  /// La fruta se va al sacudir y vuelve al día (§5.7.1): mientras alguna
  /// se funde, la capa de las bayas se rehace cada cuadro (solo lo
  /// cercano); si no, al cambiar el mundo y cada 2 s (por si el reloj
  /// saltó al dormir).
  void _updateBerries() {
    var fading = false;
    for (final id in _world.berries.keys) {
      if (_world.berriesFading(id, _age)) {
        fading = true;
        break;
      }
    }
    if (fading ||
        _berryWasFading ||
        _world.revision != _berryWorldRev ||
        _clock - _berryTickAt >= 2) {
      _berryRev++;
      _berryWorldRev = _world.revision;
      _berryTickAt = _clock;
    }
    _berryWasFading = fading;
  }

  void _scan() {
    final field = _field!;
    final view = _view!;
    // Al moverse, a lo sumo 10 veces por segundo (volando rápido pasaba
    // 1 u en cada cuadro); los cambios del mundo se ven enseguida.
    final moved = _scanAt == null ||
        (_scanAt!.distanceTo(_pos) > 1 && _clock - _scanClock >= 0.1);
    final caves = caveOps?.call();
    final cavesChanged = caves != null && caves.version != _caveOpsVersion;
    if (cavesChanged) {
      _caveOpsVersion = caves.version;
      final sw = Stopwatch()..start();
      _caveGlow = CaveGlow.plants(caves.natural,
          open: {for (final o in caves.natural) if (caves.isOpen(o)) o},
          carved: caves.done);
      lastCaveGlowUs = sw.elapsedMicroseconds;
      caveGlowCount++;
    }
    final noiseChanged = noiseGlowVersion != _noiseGlowSeen;
    _noiseGlowSeen = noiseGlowVersion;
    if (!moved &&
        !cavesChanged &&
        !noiseChanged &&
        _scanWorldRev == _world.revision &&
        _scanFieldRev == field.revision &&
        _scanTreeRev == _treesV2!.revision &&
        _scanPlantRev == (_planted?.revision ?? 0)) {
      return;
    }
    _scanClock = _clock;
    if (moved) {
      _scanAt = _pos.clone();
      field.forgetFar(_pos, 200);
      _treesV2!.forgetFar(_pos, 300);
    }
    _scanWorldRev = _world.revision;
    _scanFieldRev = field.revision;
    _scanTreeRev = _treesV2!.revision;
    _scanPlantRev = _planted?.revision ?? 0;

    _small.clear();
    for (final n in field.near(_pos, _showRadius)) {
      if (_world.presenceOf(n.id, _age).show == NodeShow.present) {
        _small[n.id] = n;
      }
    }
    // Las plantas de luz de las cuevas (cientos bajo tierra): una pasada
    // por lista, sin copiarlas (rendimiento, 2026-12-14). El halo se ve
    // más lejos (`scenery_v2.md` §21.1).
    const glowR2 = CampView.haloRange * CampView.haloRange;
    const showR2 = _showRadius * _showRadius;
    final far = <ResourceNode>[];
    for (final n in field.near(_pos, CampView.haloRange)) {
      if (n.kind == NodeKind.glowPlant &&
          n.base.distanceToSquared(_pos) <= glowR2 &&
          _world.presenceOf(n.id, _age).show == NodeShow.present) {
        far.add(n);
      }
    }
    for (final list in [_caveGlow, noiseGlow]) {
      for (final n in list) {
        final d2 = n.base.distanceToSquared(_pos);
        if (d2 > glowR2 && d2 > showR2) continue;
        if (_world.presenceOf(n.id, _age).show != NodeShow.present) continue;
        if (d2 <= showR2) _small[n.id] = n;
        if (n.kind == NodeKind.glowPlant && d2 <= glowR2) far.add(n);
      }
    }
    view
      ..syncSmall(_small)
      ..syncGlowFar(far);
    _smallGrid.clear();
    for (final n in _small.values) {
      _smallGrid.add(n, n.base);
    }

    _trees.clear();
    _treeGrid.clear();
    for (final n in _treeSource.near(_pos, 30)) {
      _trees[n.id] = n;
      _treeGrid.add(n, n.base);
    }
    final stumps = <int, Felled>{};
    for (final e in _world.felled.entries) {
      if (e.value.base.distanceTo(_pos) > 40) continue;
      if (_world.presenceOf(e.key, _age).show == NodeShow.stump) {
        stumps[e.key] = e.value;
      }
    }
    _nearStumps
      ..clear()
      ..addAll(stumps.keys);
    view
      ..syncStumps(stumps)
      ..syncPlaced(_world.placed);
    _syncNotches();
  }

  void _syncNotches() {
    final m = <int, ChoppedTree>{};
    for (final e in _world.hits.entries) {
      final n = _trees[e.key];
      if (n == null || n.kind != NodeKind.tree) continue;
      if (e.value.healed(_age)) continue;
      if (!_world.treeStanding(n.id, _age)) continue;
      m[e.key] = (
        node: n,
        depth: e.value.depth(hitsFor(n)),
        side: e.value.side,
        height: e.value.height ?? n.hitHeight,
        bites: e.value.bites(hitsFor(n), n.hitHeight),
        hits: e.value.hits.length,
      );
    }
    _view!.syncNotches(m);
    _syncRocks();
  }

  /// Las piedras a medio picar cercanas, con el lado de cada lasca
  /// (`recursos.md` §5.12).
  void _syncRocks() {
    final m = <int, ({vm.Vector3 at, List<vm.Vector3> sides})>{};
    for (final e in _world.chipped.entries) {
      final n = _trees[e.key];
      if (n == null || n.kind != NodeKind.rock) continue;
      m[e.key] = _rockChips(n, e.value);
    }
    _view!.syncRocks(m);
  }

  /// Dónde se pica la piedra [n] y el lado de cada lasca (la etapa k la
  /// abre el golpe que la alcanzó): lo mismo en todas las PCs.
  ({vm.Vector3 at, List<vm.Vector3> sides}) _rockChips(
      ResourceNode n, HitState? h) {
    final need = hitsFor(n);
    final stage =
        h == null ? 0 : RockTuning.stageOf(h.damage, need);
    final sides = <vm.Vector3>[];
    for (var k = 1; k <= stage; k++) {
      final i = ((k * need) / RockTuning.stages).ceil() - 1;
      final list = h!.sides;
      if (list.isEmpty) break;
      // Las listas guardan los últimos 16 golpes (más que los de una
      // piedra enorme).
      final j = (i - (h.damage.round() - list.length)).clamp(0, list.length - 1);
      sides.add(dirAt(n.up, list[j]));
    }
    final side = sides.isEmpty
        ? (h == null || h.sides.isEmpty ? n.up.cross(vm.Vector3(0, 1, 0)) : dirAt(n.up, h.side))
        : sides.last;
    if (side.length2 < 1e-8) side.setValues(1, 0, 0);
    return (
      at: n.base + n.up * (n.height * 0.45) + side.normalized() * (0.95 * n.scale),
      sides: sides,
    );
  }

  // ── Apuntar (§5.1) ─────────────────────────────────────────────────

  /// Elige el objetivo único de la E (§5.1): lo propio (nodos, tocones,
  /// troncos, objetos sueltos y lo colocado) y lo que ofrecen los demás
  /// sistemas en [offerSources]; gana lo más centrado en la vista.
  void _pick() {
    final eye = game.cameraPosition;
    final m = game.cameraNode.globalTransform;
    final f = vm.Vector3(m[8], m[9], m[10]);
    if (f.length2 < 1e-12) {
      _clearFocus();
      return;
    }
    f.normalize();
    final me = _pos + _up * TravelerBody.chestAboveCenter;
    final range = InteractPicker.maxRange;
    final prevKey = _focus?.key;

    // Lo propio: se filtra con el cono antes de armar nada.
    _Target? best;
    var bestOff = double.infinity, bestDist = double.infinity;
    _Target? kept;
    var keptOff = double.infinity;
    void consider(_TargetKind kind, int id, vm.Vector3 point, double radius,
        _Target Function() make) {
      final off = InteractPicker.offCenterAt(point, radius,
          eye: eye, forward: f, traveler: me);
      if (off == null) return;
      final d = eye.distanceTo(point);
      final better =
          off < bestOff - 1e-9 || (off <= bestOff + 1e-9 && d < bestDist);
      final isPrev = prevKey == (kind, id);
      if (!better && !isPrev) return;
      final t = make();
      if (isPrev) {
        kept = t;
        keptOff = off;
      }
      if (better) {
        best = t;
        bestOff = off;
        bestDist = d;
      }
    }

    // Solo las celdas de la rejilla cerca del jugador (§5.1).
    _smallGrid.near(_pos, range + 0.5, (n) {
      if (n.base.distanceTo(_pos) > range + 0.5) return;
      if (!_small.containsKey(n.id)) return;
      final at = n.base + n.up * 0.02;
      consider(_TargetKind.node, n.id, at, n.pickRadius,
          () => _Target.node(n, at, n.pickRadius));
    });
    _treeGrid.near(_pos, range + 4, (n) {
      final extra = n.kind == NodeKind.rock ? n.scale : 0.0;
      if (n.base.distanceTo(_pos) > range + 1 + extra) return;
      if (!_trees.containsKey(n.id)) return;
      final p = _world.presenceOf(n.id, _age);
      if (n.kind == NodeKind.rock) {
        if (p.show != NodeShow.present) return;
        // Como un tronco (§5.12): el punto de su eje más cercano a la
        // vista, con el radio de su planta.
        final at = _rockPoint(n, eye, f);
        consider(_TargetKind.node, n.id, at, n.pickRadius,
            () => _Target.node(n, at, n.pickRadius));
      } else if (n.kind == NodeKind.tree) {
        if (!_world.treeStanding(n.id, _age)) return;
        // Por el tronco aunque mires la copa (§5.10): el punto del eje
        // más cercano a la vista; un poco más ancho para el cono.
        final at = _trunkPoint(n, eye, f);
        final r = n.trunkRadius * n.scale + _trunkConeExtra;
        consider(_TargetKind.node, n.id, at, r, () => _Target.node(n, at, r));
      } else if (p.show == NodeShow.present) {
        // El arbusto ya sacudido no se ofrece si no hay nada que hacerle:
        // su fruta ya no se ve (§5.7.1) y no lleva aviso de estado.
        if (n.kind == NodeKind.bush &&
            !_axeInHand &&
            !_world.canShake(n.id, _age)) {
          return;
        }
        final at = n.base + n.up * 0.1;
        consider(_TargetKind.node, n.id, at, n.pickRadius,
            () => _Target.node(n, at, n.pickRadius));
      }
    });
    for (final id in _nearStumps) {
      final fl = _world.felled[id];
      if (fl == null || fl.base.distanceTo(_pos) > range + 0.5) continue;
      if (_world.presenceOf(id, _age).show != NodeShow.stump) continue;
      final at = fl.base + fl.up * (fl.cutHeight / 2);
      consider(_TargetKind.stump, id, at, fl.radius,
          () => _Target.stump(id, fl, at, fl.radius));
    }
    for (final l in _world.logs.values) {
      if (l.center.distanceTo(_pos) > l.length / 2 + range) continue;
      final sim = _sims[l.id];
      final c = sim?.center ?? l.center, a = sim?.axis ?? l.axis;
      // El punto del eje más cercano al rayo de la vista.
      final t = (eye + f * (c - eye).dot(f) - c)
          .dot(a)
          .clamp(-l.length / 2, l.length / 2);
      final at = c + a * t;
      consider(_TargetKind.log, l.id, at, l.radius,
          () => _Target.log(l, at, l.radius));
    }
    for (final d in _world.drops.values) {
      // Donde se ve (donde cayó, §6.1), no donde lo soltaron.
      final at = _view?.dropShownAt(d.id) ?? d.position;
      if (at.distanceTo(_pos) > range + 0.2) continue;
      consider(_TargetKind.drop, d.id, at, 0.05,
          () => _Target.drop(d, at.clone(), 0.05));
    }
    for (final p in _world.placed.values) {
      if (p.position.distanceTo(_pos) > range + 0.5) continue;
      final at = p.position + p.up * 0.04;
      final r = p.type == Items.lecho ? 0.18 : 0.15;
      consider(_TargetKind.placed, p.id, at, r, () => _Target.placed(p, at, r));
    }
    final own = (kept != null && keptOff <= bestOff + InteractPicker.keepMargin)
        ? kept!
        : best;

    final offers = <InteractOffer>[
      if (own != null && _pickOwn) _offerFor(own),
      for (final src in offerSources) ...src(),
    ];
    final focus = InteractPicker.pick(offers,
        eye: eye, forward: f, traveler: me, previous: prevKey);
    _focus = focus;
    _focusInReach = focus != null && focus.inReach(me);
    _target = (focus != null &&
            own != null &&
            focus.key == (own.kind, own.id) &&
            _focusInReach)
        ? own
        : null;
  }

  /// Lo que se agranda el tronco para el cono (§5.10).
  static const _trunkConeExtra = 0.12;

  /// El punto del eje del tronco de [n] (de su base a 0,9 del alto) más
  /// cercano a la línea de la vista desde [eye] hacia [f] (§5.10).
  static vm.Vector3 _trunkPoint(ResourceNode n, vm.Vector3 eye, vm.Vector3 f) {
    final w0 = n.base - eye;
    final b = n.up.dot(f), d = n.up.dot(w0), e = f.dot(w0);
    final den = 1 - b * b;
    final lo = n.hitHeight * 0.5, hi = n.height * 0.9;
    final t = den < 1e-6
        ? n.hitHeight
        : ((b * e - d) / den).clamp(lo, math.max(lo, hi)).toDouble();
    return n.base + n.up * t;
  }

  /// El punto del eje de la piedra [n] (de un 15 a un 70 % de su alto)
  /// más cercano a la línea de la vista (`recursos.md` §5.12).
  static vm.Vector3 _rockPoint(ResourceNode n, vm.Vector3 eye, vm.Vector3 f) {
    final w0 = n.base - eye;
    final b = n.up.dot(f), d = n.up.dot(w0), e = f.dot(w0);
    final den = 1 - b * b;
    final lo = n.height * 0.15, hi = n.height * 0.7;
    final t = den < 1e-6
        ? lo
        : ((b * e - d) / den).clamp(lo, math.max(lo, hi)).toDouble();
    return n.base + n.up * t;
  }

  /// El alcance de la oferta de [t] (§5.1, §5.10): el de siempre, salvo
  /// un árbol en pie, al que se llega a [ChopTuning.treeReach] del borde
  /// del tronco medido de costado (lo alto del punto no cuenta).
  double _reachFor(_Target t) {
    final n = t.node;
    // Con el hacha, el aviso sale solo si el filo llega (§5.18).
    if (_axeInHand) {
      final bark = _barkOf(t);
      if (bark != null && ChopAim.step(_bodyEye, bark, _up) == null) return -9;
    }
    // Una piedra (§5.12): su radio es de 0,8 a 1,2 veces su ancho; el
    // alcance se mide desde su cara, no desde su eje.
    if (t.kind == _TargetKind.node && n?.kind == NodeKind.rock) {
      return TravelerBody.reach + RockTuning.reachExtra * n!.scale;
    }
    if (t.kind != _TargetKind.node || n == null || n.kind != NodeKind.tree) {
      return TravelerBody.reach;
    }
    final me = _pos + _up * TravelerBody.chestAboveCenter;
    final rel = me - n.base;
    final side = (rel - n.up * rel.dot(n.up)).length;
    final trunk = n.trunkRadius * n.scale;
    // inReach: |me − punto| − radio ≤ alcance ⇔ side − tronco ≤ treeReach.
    return ChopTuning.treeReach +
        (me.distanceTo(t.point) - t.radius) -
        (side - trunk);
  }

  void _clearFocus() {
    _focus = null;
    _focusInReach = false;
    _target = null;
  }

  /// Lo propio como oferta (§5.1): alcance 0,35 u desde el pecho hasta el
  /// borde, el de siempre.
  InteractOffer _offerFor(_Target t) => InteractOffer(
        key: (t.kind, t.id),
        point: t.point,
        radius: t.radius,
        reach: _reachFor(t),
        label: _promptFor(t),
        name: _nameFor(t),
        // Lo propio lo atiende interactDown con _target.
        act: () => false,
      );

  String _nameFor(_Target t) {
    switch (t.kind) {
      case _TargetKind.node:
        final n = t.node!;
        return switch (n.kind) {
          NodeKind.tree => 'Árbol',
          NodeKind.bush => 'Arbusto',
          NodeKind.branch => 'Rama',
          NodeKind.pebble =>
            Yields.isFlint(rollOf(n.id, 2)) ? 'Pedernal' : 'Piedra',
          NodeKind.flint => 'Pedernal',
          NodeKind.tallGrass => 'Hierba alta',
          NodeKind.rock => n.scale >= 1.8 ? 'Peñasco' : 'Roca',
          NodeKind.glowPlant => GlowSpecies.of(n.species).label,
        };
      case _TargetKind.stump:
        return 'Tocón';
      case _TargetKind.log:
        return 'Tronco';
      case _TargetKind.drop:
        return Items.of(t.drop!.item).name;
      case _TargetKind.placed:
        return Items.of(t.placed!.type).name;
    }
  }

  // ── Objetivo único (§5.1) ──────────────────────────────────────────

  /// Los demás sistemas que ofrecen objetivos para la E: muebles,
  /// aldeanos, la compañera y el ave. Los registra la página del mundo.
  final List<Iterable<InteractOffer> Function()> offerSources = [];

  /// El objetivo de ahora (con contorno) y si está a su alcance.
  InteractOffer? _focus;

  /// Lo que dice el objetivo de ahora (para las pruebas).
  String? get debugFocusLabel => _focus?.label;

  /// Si [_pick] ofrece lo propio (recoger, sentarse…): no nadando.
  bool _pickOwn = true;
  bool _focusInReach = false;

  /// Lo que está bajo el punto de mira tiene acción a tu alcance (el
  /// punto pasa a dorado, `recursos.md` §5.1.1).
  bool get aimOnAction => _focus != null && _focusInReach;

  /// La cámara te mira la cara (3.ª persona de frente): el centro de la
  /// pantalla no apunta a nada delante tuyo (§5.1.1).
  bool get cameraFacing {
    if (game.firstPersonAmount > 0.5) return false;
    final m = game.cameraNode.globalTransform;
    final look = vm.Vector3(m[8], m[9], m[10]);
    final flat = look - _up * look.dot(_up);
    if (flat.length2 < 1e-8) return false;
    return flat.normalized().dot(_fwd) < -0.5;
  }

  /// Qué hace la E sin objetivo de la fase 3 (y qué dice el aviso).
  InteractChoice get _choice => interactChoice(
    hasTarget: false,
    hasFocus: _focus != null,
    focusInReach: _focusInReach,
  );

  /// El brillo de borde del objetivo.
  TargetOutline? _outline;

  /// Si la E de ahora tiene a qué ir (para quien decide si llama al ave).
  bool get hasTarget => _focus != null && _focusInReach;

  // ── Lo de la mano ──────────────────────────────────────────────────

  ItemStack? get _inHand {
    final s = inventory.slots[selected.value];
    if (s == null || !(handsBusy?.call() ?? false)) return s;
    // Con la izquierda en la espadilla, la derecha solo lleva la varita o
    // el bastón (`balsa_y_viento.md` §4).
    return Weapons.of(s.id).isCaster ? s : null;
  }

  /// Lo que de verdad llevas en la mano.
  ItemStack? get heldStack => _inHand;

  /// Lo que agarra la izquierda, en el mundo (o null).
  vm.Vector3? Function()? handGrip;

  /// Las manos están en otra cosa (la espadilla de una balsa).
  bool Function()? handsBusy;
  bool get _axeInHand => ToolPower.isAxe(_inHand?.id);

  /// Lo que vale un golpe con lo de la mano: el hierro, 1,6
  /// (`estaciones.md` §2.1).
  double get _power => ToolPower.of(_inHand?.id);

  /// Herramientas de otros sistemas que se blanden con el mismo tajo que
  /// el hacha (el pico, `picar.md` §6): id del objeto → herramienta.
  final Map<String, SwingTool> swingTools = {};
  SwingTool? get _swingTool => swingTools[_inHand?.id];
  bool get _placing =>
      _grounded &&
      !game.localState.rider.inWater &&
      !open.value &&
      _inHand != null &&
      (_inHand!.def.kind == ItemKind.placeable || _seedInHand);

  /// Una semilla de árbol en la mano: se planta como se coloca una pieza
  /// (§5.16).
  bool get _seedInHand => TreeSeeds.speciesOf(_inHand?.id) != null;

  /// Clic izquierdo / RT: usar lo de la mano (§4.3).
  void use() {
    if (open.value || _sleepT >= 0) return;
    _standUp();
    final hand = _inHand;
    if (onUse?.call(hand) ?? false) return;
    // La antorcha elegida en la barra: clic la prende o la guarda, igual
    // que la T (§7.3).
    if (hand?.id == Items.antorcha) {
      toggleTorch();
      return;
    }
    if (_placing) {
      _place();
      return;
    }
    if (hand != null && hand.def.kind == ItemKind.food) {
      if (inventory.remove(hand.id, 1)) {
        // Lo crudo llena poco (`progresion_y_automatizacion.md` §3.1).
        game.hunger.eatRaw();
        _invChanged();
        _toast('Ñam: ${hand.def.name}');
      }
      return;
    }
    if (!_onFoot || !_grounded) return;
    if (_axeInHand || _swingTool != null) {
      if (_swingT >= 0) return;
      _swingT = 0;
      _swingHit = false;
      _swingLanded = false;
      _swingHitAt = ChopSwing.impactAt;
      // La altura de la hoja: donde la mira cruza lo que apuntas (el
      // tronco); sin nada a la vista, al alcance del filo (§5.13, §5.14).
      final aim = _bladeAim();
      _bladeHeight = aim.heightAt(
          _target?.point ?? _pos + aim.forward * (ChopBlade.outer * 0.8));
      _swingTarget = _target;
      _torsoBase = null;
      _swingBark = null;
      _planStepIn();
      return;
    }
    // Mano vacía: recoge lo que mira, igual que E.
    if (hand == null && _target != null) _interactTap(_target!);
  }

  /// Clic derecho / B: cancela colocar.
  void cancel() {
    if (onCancel?.call() ?? false) return;
    if (_placing) {
      selected.value = (selected.value + 1) % Inventory.hotbarSize;
      _invChanged();
    }
  }

  /// Para las fotos (`--foto-filo`): cuántos s se queda quieto el tajo
  /// en el cuadro en que el filo toca (0: nada).
  static double photoHoldOnHit = 0;
  double _swingHold = 0;

  /// Lo que tocó el último tajo, para medir el filo dibujado (§5.18).
  ({vm.Vector3 a, vm.Vector3 b, double radius})? _hitWood;

  /// A cuánto de la corteza está el filo que se ve en 1.ª persona (u).
  double? get edgeGap {
    final e = _hands?.axeEdgeWorld(), w = _hitWood;
    if (e == null || w == null) return null;
    final (x, y, _) = ChopBlade.closestSegments(e.$1, e.$2, w.a, w.b);
    return x.distanceTo(y) - w.radius;
  }

  /// Hay un tajo en curso.
  bool get swinging => _swingT >= 0;

  /// El tronco caído más cercano a [p] (a ≤ [range] u), quieto.
  ({vm.Vector3 at, vm.Vector3 axis, double radius})? nearestLog(
      vm.Vector3 p, double range) {
    ({vm.Vector3 at, vm.Vector3 axis, double radius})? best;
    var bestD = range;
    for (final l in _world.logs.values) {
      final s = _sims[l.id];
      final c = s?.center ?? l.center;
      final d = c.distanceTo(p);
      if (d > bestD) continue;
      bestD = d;
      best = (at: c, axis: (s?.axis ?? l.axis).normalized(), radius: l.radius);
    }
    return best;
  }

  /// Dónde tocó el filo en el último tajo que conectó (para las fotos).
  static vm.Vector3? lastFiloHit;

  void _updateSwing(double dt) {
    if (_swingHold > 0) {
      _swingHold -= dt;
      _swingStep.take(dt);
      return;
    }
    if (_swingT < 0) {
      _swingStep.take(dt); // sin acumular tiempo de antes del tajo
      return;
    }
    for (var n = _swingStep.take(dt); n > 0 && _swingT >= 0; n--) {
      _stepSwing(CombatStep.dt);
    }
  }

  /// Un paso fijo del tajo.
  void _stepSwing(double dt) {
    final t0 = _swingT;
    _swingT += dt * (_swingTool?.speed ?? 1);
    // El paso corto hacia el tronco, durante la carga (§5.17).
    final step = _stepIn;
    if (step != null && t0 < ChopSwing.cutFrom) {
      final k = (math.min(_swingT, ChopSwing.cutFrom) - t0) / ChopSwing.cutFrom;
      game.localState.rider.position.addScaled(step, k);
      _pos.addScaled(step, k);
    }
    // El hacha: la hoja barre lo del mundo mientras corta (§5.14), del
    // ángulo del paso anterior al de este.
    if (_swingTool == null &&
        !_swingLanded &&
        _swingT > ChopSwing.cutFrom &&
        t0 < ChopSwing.cutTo) {
      final a = math.max(t0, ChopSwing.cutFrom);
      final b = math.min(_swingT, ChopSwing.cutTo);
      if (_bladeSweep(a, b) case (final target, final at)?) {
        _swingLanded = true;
        _swingHit = true;
        _swingHitAt = at;
        _swingHold = photoHoldOnHit;
        lastFiloHit = target.point.clone();
        _hitWood = _woodOf(target);
        _hit(target);
        game.cameraKick(-0.035, 0.02);
      }
    }
    if (!_swingHit && _swingT >= _impactAt) {
      _swingHit = true;
      final t = _swingTarget;
      final tool = _swingTool;
      if (tool != null &&
          tool.overhead &&
          t != null &&
          t.same(_target) &&
          t.node?.kind == NodeKind.rock) {
        // El pico en una piedra del mundo (`recursos.md` §5.12): pica la
        // piedra, no el suelo.
        _swingLanded = true;
        _hit(t);
        game.cameraKick(0.006, -0.045);
      } else if (tool != null &&
          tool.overhead &&
          t != null &&
          t.same(_target) &&
          (t.node?.kind == NodeKind.tree ||
              t.kind == _TargetKind.stump ||
              t.kind == _TargetKind.log)) {
        // El pico en un árbol, un tocón o un tronco: no cava al pie; dice
        // una vez qué hace falta (`ui.md` §12, punto 2).
        _toast('Necesitas un hacha');
      } else if (tool != null) {
        // Herramienta de otro sistema: ella decide a qué pegó.
        final m = game.cameraNode.globalTransform;
        final look = vm.Vector3(m[8], m[9], m[10]);
        if (look.length2 > 1e-12) look.normalize();
        _swingLanded = tool.impact(game.cameraPosition, look);
        if (_swingLanded) {
          tool.overhead
              ? game.cameraKick(0.004, -0.035)
              : game.cameraKick(-0.035, 0.02);
        }
      } else if (onSwingImpact?.call(_strikePoint()) ?? false) {
        // Le pegó a un animal (fase 8).
        _swingLanded = true;
      } else if (t != null &&
          t.same(_target) &&
          _hitByAim(t)) {
        // Solo lo chico del suelo. A un tronco se le pega con el filo o
        // no se le pega (`recursos.md` §5.18).
        _swingLanded = true;
        _hit(t);
      }
      // Sacudida de la cámara al pegar (`primera_persona.md` §3); al
      // aire, el silbido del hacha que no tocó nada.
      if (_swingLanded && tool == null) game.cameraKick(-0.035, 0.02);
      if (!_swingLanded && tool == null && _axeInHand) {
        GameSounds.combat(SfxKind.swish, gain: 0.45, pitch: 1.1);
      }
    }
    if (_swingT >= _swingTime) _swingT = -1;
  }

  /// Dónde cae el golpe sin objetivo: sobre el rayo del punto de mira,
  /// delante del viajero (`recursos.md` §5.1.1). De frente (F3) la cámara
  /// mira tu cara: ahí, hacia donde mira el cuerpo, como antes.
  vm.Vector3 _strikePoint() {
    final body = _pos +
        _fwd * TravelerBody.strikeForward +
        _up * TravelerBody.strikeUp;
    if (cameraFacing) return body;
    final m = game.cameraNode.globalTransform;
    final look = vm.Vector3(m[8], m[9], m[10]);
    if (look.length2 < 1e-12) return body;
    look.normalize();
    return AimDot.strikePoint(
      game.cameraPosition,
      look,
      _pos + _up * TravelerBody.chestAboveCenter,
      ahead: TravelerBody.strikeForward,
    );
  }

  /// La hoja del hacha como volumen (§5.14): barre del tajo a [t0] s al
  /// de [t1] s contra los volúmenes de lo cercano (troncos en pie,
  /// arbustos, matas, tocones y troncos caídos) y devuelve lo primero que
  /// toca y cuándo. La altura de la hoja la da la mira (§5.13).
  (_Target, double)? _bladeSweep(double t0, double t1) {
    final blade = ChopBlade(
      center: _pos,
      up: _up,
      forward: _bladeAim().forward,
      height: _bladeHeight,
    );
    final s0 = ChopSwing.sweepAt(t0), s1 = ChopSwing.sweepAt(t1);
    // El filo del hacha que se ve, pose por pose (§5.18), guiado hacia la
    // corteza que apuntas.
    final n = ChopBlade.stepsFor(s0, s1) * 3;
    final frame = _viewFrame();
    final shift = _chopShift(frame);
    final path = [
      for (var i = 0; i <= n; i++)
        (
          k: i / n,
          sweep: s0 + (s1 - s0) * i / n,
          seg: _edgeAt(t0 + (t1 - t0) * i / n, frame, shift),
        ),
    ];
    BladeHit? best;
    _Target Function(BladeHit h)? make;
    void offer(BladeTarget v, _Target Function(BladeHit h) build) {
      final h = blade.sweepPath(path, v, edge: _filoEdge);
      if (h == null || (best != null && h.k >= best!.k)) return;
      best = h;
      make = build;
    }

    const r = ChopBlade.outer + 0.5;
    _treeGrid.near(_pos, r + 0.5, (n) {
      if (!_trees.containsKey(n.id)) return;
      if (n.kind == NodeKind.tree) {
        if (!_world.treeStanding(n.id, _age)) return;
        final rad = n.trunkRadius * n.scale;
        offer((a: n.base, b: n.base + n.up.normalized() * n.height, radius: rad),
            (h) => _Target.node(n, h.point, rad)..hitHeight = h.along);
      } else if (n.kind == NodeKind.bush) {
        if (_world.presenceOf(n.id, _age).show != NodeShow.present) return;
        final rad = n.pickRadius * 0.8;
        offer(
            (a: n.base, b: n.base + n.up.normalized() * n.height, radius: rad),
            (h) => _Target.node(n, h.point, n.pickRadius)..hitHeight = h.along);
      }
    });
    _smallGrid.near(_pos, r, (n) {
      // Con un tronco en la mira, la hierba alta no se roba el golpe.
      if (shift != null) return;
      if (n.kind != NodeKind.tallGrass || !_small.containsKey(n.id)) return;
      if (_world.presenceOf(n.id, _age).show != NodeShow.present) return;
      offer(
          (
            a: n.base,
            b: n.base + n.up.normalized() * (n.height * n.scale),
            radius: 0.08,
          ),
          (h) => _Target.node(n, h.point, 0.08)..hitHeight = h.along);
    });
    for (final id in _nearStumps) {
      final fl = _world.felled[id];
      if (fl == null || fl.base.distanceTo(_pos) > r) continue;
      if (_world.presenceOf(id, _age).show != NodeShow.stump) continue;
      offer((a: fl.base, b: fl.base + fl.up * fl.cutHeight, radius: fl.radius),
          (h) => _Target.stump(id, fl, h.point, fl.radius));
    }
    for (final l in _world.logs.values) {
      if (l.center.distanceTo(_pos) > l.length / 2 + r) continue;
      final sim = _sims[l.id];
      final c = sim?.center ?? l.center, ax = sim?.axis ?? l.axis;
      final half = ax.normalized() * (l.length / 2);
      offer((a: c - half, b: c + half, radius: l.radius),
          (h) => _Target.log(l, h.point, l.radius));
    }
    final h = best, build = make;
    if (h == null || build == null) return null;
    final target = build(h)..byBlade = true;
    final at = t0 + (t1 - t0) * h.k;
    final line = '[tajo] ${target.kind.name} ${target.id} '
        'altura ${h.along.toStringAsFixed(2)} '
        'lado ${(_sideOf(target) * 180 / math.pi).toStringAsFixed(0)}° '
        'barrido ${(h.sweep * 180 / math.pi).toStringAsFixed(0)}° '
        'en ${at.toStringAsFixed(3)} s';
    debugPrint(line);
    hitLog?.call(line);
    return (target, at);
  }

  /// Hacia dónde va el tajo y a qué altura lo pone la mira (§5.13): la
  /// vista desde los ojos del viajero; de frente (F3), el cuerpo.
  ToolSweep _bladeAim() {
    final m = game.cameraNode.globalTransform;
    final look = vm.Vector3(m[8], m[9], m[10]);
    final facing = cameraFacing || look.length2 < 1e-12;
    if (!facing) look.normalize();
    return ToolSweep(
      center: _pos,
      up: _up,
      forward: facing ? _fwd : look,
      eye: facing ? null : _pos + _up * TravelerBody.eyeAboveCenter(),
      look: facing ? null : look,
    );
  }

  /// Cuánto sube (+) o baja el brazo para que el hacha vaya a la altura
  /// de la hoja (§5.14), desde el hombro a ~0,5 u.
  double get _bladeTilt => math.atan2(
      _bladeHeight -
          (TravelerBody.chestAboveCenter + TravelerBody.feetBelowCenter),
      0.5);

  /// El torso del modelo antes del giro del tajo (lo guarda la pose de
  /// cada cuadro; al empezar el tajo, el de ahora).
  vm.Quaternion? _torsoBase;
  final ChopPose _filoPose = ChopPose();

  /// El paso corto hacia el tronco de este tajo (u, todo; null: ninguno).
  vm.Vector3? _stepIn;

  /// El filo del hacha (`ResourceMeshes.axe`: el borde de la cabeza, en
  /// la malla de la mano) y su medio grosor (u).
  static final vm.Vector3 _filoTop = vm.Vector3(0.035, -0.05, 0),
      _filoBottom = vm.Vector3(0.035, -0.094, 0);
  static const _filoEdge = 0.02;

  /// Dónde está el filo del hacha a los [time] s del tajo (§5.17, dueño
  /// 2026-12-15: «todavía está por aproximación… el filo no toca el
  /// tronco»): pone el brazo y el torso del modelo como los pone la
  /// animación, lee la malla del hacha en la mano y los deja como
  /// estaban. Así pega solo lo que la hoja que se ve toca. Null sin
  /// modelo o sin el hacha colgada de la mano.
  (vm.Vector3, vm.Vector3)? _filoAt(double time) {
    final axe = _view?.axeInHand;
    if (axe == null || axe.parent == null) return null;
    final t = game.traveler;
    ChopSwing.pose(time, false, _filoPose);
    final s0 = t.shoulders[0].rotation,
        e0 = t.elbows[0].rotation,
        r0 = t.torso.rotation;
    final base = _torsoBase ??= r0;
    t.shoulders[0].rotation =
        vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), -_filoPose.sweep) *
            vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0),
                -(math.pi / 2 + _bladeTilt) * _filoPose.raise - 0.2);
    t.elbows[0].rotation = vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), -0.25);
    t.torso.rotation =
        vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), -_filoPose.twist) * base;
    final g = axe.globalTransform;
    final a = g.transformed3(_filoTop.clone()),
        b = g.transformed3(_filoBottom.clone());
    t.shoulders[0].rotation = s0;
    t.elbows[0].rotation = e0;
    t.torso.rotation = r0;
    return (a, b);
  }

  /// El filo ahora (para las fotos y los registros): null sin tajo.
  /// Si ya tocó, el de ese instante.
  (vm.Vector3, vm.Vector3)? get filoNow => _swingT < 0
      ? null
      : _filoAt(_swingLanded && _swingTool == null ? _swingHitAt : _swingT);

  /// El tronco de [t] como segmento con radio, si es de talar: un árbol en
  /// pie (hasta donde corta el hacha), un tocón o un tronco caído.
  ({vm.Vector3 a, vm.Vector3 b, double radius})? _woodOf(_Target t) {
    switch (_chopKind(t)) {
      case ChopAimKind.tree:
        final n = t.node!;
        final up = n.up.normalized();
        // Entre lo más bajo y lo más alto que alcanza el hacha (§5.13).
        final feet = _pos - _up * TravelerBody.feetBelowCenter;
        final rel = (n.base - feet).dot(_up), along = up.dot(_up);
        double at(double h) =>
            ((h - rel) / math.max(0.2, along)).clamp(0.0, n.height).toDouble();
        return (
          a: n.base + up * at(ToolSweep.minHeight),
          b: n.base + up * at(ToolSweep.maxHeight),
          radius: n.trunkRadius * n.scale,
        );
      case ChopAimKind.stump:
        final f = t.felled!;
        return (a: f.base, b: f.base + f.up * f.cutHeight, radius: f.radius);
      case ChopAimKind.log:
        final l = t.log!;
        final s = _sims[l.id];
        final c = s?.center ?? l.center;
        final half = (s?.axis ?? l.axis).normalized() * (l.length / 2);
        return (a: c - half, b: c + half, radius: l.radius);
      case ChopAimKind.other:
        return null;
    }
  }

  vm.Vector3 get _bodyEye => _pos + _up * TravelerBody.eyeAboveCenter();

  /// El punto de la corteza de [t] al que va el filo (§5.18).
  vm.Vector3? _barkOf(_Target t) {
    final w = _woodOf(t);
    if (w == null) return null;
    return ChopAim.bark(w.a, w.b, w.radius, t.point, _bodyEye);
  }

  /// El paso corto hacia lo que apuntas, para que el filo llegue (§5.18).
  void _planStepIn() {
    _stepIn = null;
    _aimFrom = null;
    final t = _swingTarget;
    final bark = t == null ? null : _barkOf(t);
    if (bark == null) return;
    final s = ChopAim.step(_bodyEye, bark, _up);
    if (s == null || s == 0) return;
    final to = bark - _pos;
    to.sub(_up * to.dot(_up));
    if (to.length2 < 1e-10) return;
    _stepIn = to.normalized() * s;
  }

  /// Los ejes de la vista (derecha, arriba, adelante) y el ojo: los de la
  /// cámara en 1.ª persona; en 3.ª, los del cuerpo hacia donde miras.
  (vm.Vector3, vm.Vector3, vm.Vector3, vm.Vector3) _viewFrame() {
    final m = game.cameraNode.globalTransform;
    final first = game.firstPersonAmount > 0.5;
    var f = vm.Vector3(m[8], m[9], m[10]);
    if (cameraFacing || f.length2 < 1e-12) f = _fwd.clone();
    f.normalize();
    var u = first ? vm.Vector3(m[4], m[5], m[6]) : _up.clone();
    u.sub(f * u.dot(f));
    if (u.length2 < 1e-8) u = _fwd - f * _fwd.dot(f);
    u.normalize();
    final r = u.cross(f)..normalize();
    return (r, u, f, first ? game.cameraPosition.clone() : _bodyEye);
  }

  /// Dónde estaba el blanco en la vista al empezar a guiar el tajo.
  vm.Vector3? _aimFrom;

  /// Cuánto se guía la mano para que el filo pase por la corteza que
  /// apuntas (ejes de la cámara, §5.18). Null sin nada que talar.
  vm.Vector3? _chopShift(
      (vm.Vector3, vm.Vector3, vm.Vector3, vm.Vector3) frame) {
    final t = _swingTarget;
    if (t == null || _swingTool != null || _swingT < 0) return null;
    // Lo tocado manda: el filo se queda clavado ahí.
    final bark = _swingBark ??= _barkOf(t);
    if (bark == null) return null;
    final (r, u, f, eye) = frame;
    final v = bark - eye;
    final d = v.length;
    if (d > ChopAim.reach) v.scale(ChopAim.reach / d);
    final at = vm.Vector3(v.dot(r), v.dot(u), v.dot(f));
    // Hasta el fin de la carga la mano sigue al blanco; después, solo un
    // poco: si giras mucho, el filo pasa de largo.
    final from = _aimFrom;
    if (_swingT <= ChopSwing.cutFrom || from == null) {
      _aimFrom = at.clone();
    } else {
      final dx = at.x - from.x, dy = at.y - from.y;
      final off = math.sqrt(dx * dx + dy * dy);
      if (off > ChopAim.follow) {
        final k = ChopAim.follow / off;
        at
          ..x = from.x + dx * k
          ..y = from.y + dy * k;
      }
    }
    final k = HandView.viewStretch(game.fovY);
    ChopSwing.pose(ChopSwing.impactAt, false, _aimPose);
    final (a, b) = HandView.axeEdge(_aimPose, overhead: _chopDown);
    return vm.Vector3(at.x / k - (a.x + b.x) / 2, at.y / k - (a.y + b.y) / 2,
        at.z - (a.z + b.z) / 2);
  }

  final ChopPose _aimPose = ChopPose();

  /// A un tronco caído se le pega de arriba abajo, como partiendo leña: de
  /// lado, el filo lo encontraba lejos de donde apuntas (§5.18.2).
  bool get _chopDown => _swingTarget?.kind == _TargetKind.log;

  /// La corteza a la que va este tajo, fija desde que termina la carga.
  vm.Vector3? _swingBark;

  /// El filo que se ve, a los [time] s del tajo, en el mundo (§5.18).
  (vm.Vector3, vm.Vector3) _edgeAt(
      double time,
      (vm.Vector3, vm.Vector3, vm.Vector3, vm.Vector3) frame,
      vm.Vector3? shift) {
    ChopSwing.pose(time, false, _filoPose);
    final (a, b) = HandView.axeEdge(_filoPose,
        shift: shift,
        stretch: HandView.viewStretch(game.fovY),
        overhead: _chopDown);
    final (r, u, f, eye) = frame;
    vm.Vector3 w(vm.Vector3 p) => eye + r * p.x + u * p.y + f * p.z;
    return (w(a), w(b));
  }

  /// El lado del golpe alrededor del tronco (§5.14): donde entró el filo
  /// si lo tocó la hoja; si no, desde donde está el viajero.
  double _sideOf(_Target t) {
    final n = t.node;
    if (n == null) return 0;
    return angleAround(n.base, n.up, t.byBlade ? t.point : _pos);
  }

  /// Lo que la hoja del hacha toca en su barrido (§5.13): árboles en pie,
  /// arbustos, matas, tocones y troncos caídos. Gana lo más centrado en el
  /// arco; a la par, lo más cerca.
  _Target? _sweep({bool quiet = false}) {
    final m = game.cameraNode.globalTransform;
    final look = vm.Vector3(m[8], m[9], m[10]);
    final facing = cameraFacing || look.length2 < 1e-12;
    if (!facing) look.normalize();
    // Hacia donde mira la cámara (de frente, F3: hacia donde mira el
    // cuerpo). La altura del tajo (§5.13) es la de la vista desde los
    // ojos del viajero, no desde la cámara: en 3.ª persona la cámara va
    // atrás y arriba, y su rayo caía al pie del tronco. Mirar arriba pega
    // alto; mirar abajo, al pie.
    final sweep = ToolSweep(
      center: _pos,
      up: _up,
      forward: facing ? _fwd : look,
      eye: facing ? null : _pos + _up * TravelerBody.eyeAboveCenter(),
      look: facing ? null : look,
    );
    _Target? best;
    var bestOff = double.infinity, bestDist = double.infinity;
    void offer(ToolHit? h, _Target Function() make) {
      if (h == null) return;
      final d = h.point.distanceTo(_pos);
      if (h.off > bestOff + 1e-6 ||
          (h.off > bestOff - 1e-6 && d >= bestDist)) {
        return;
      }
      best = make()..hitHeight = h.height;
      bestOff = h.off;
      bestDist = d;
    }

    const r = ToolSweep.reach + 0.5;
    _treeGrid.near(_pos, r + 0.5, (n) {
      if (!_trees.containsKey(n.id)) return;
      if (n.kind == NodeKind.tree) {
        if (!_world.treeStanding(n.id, _age)) return;
        final h = sweep.trunk(n.base, n.up, n.trunkRadius * n.scale, n.height);
        offer(h, () => _Target.node(n, h!.point, n.trunkRadius * n.scale));
      } else if (n.kind == NodeKind.bush) {
        if (_world.presenceOf(n.id, _age).show != NodeShow.present) return;
        final h = sweep.round(n.base, n.pickRadius * 0.8, n.height);
        offer(h, () => _Target.node(n, h!.point, n.pickRadius));
      }
    });
    _smallGrid.near(_pos, r, (n) {
      if (n.kind != NodeKind.tallGrass || !_small.containsKey(n.id)) return;
      if (_world.presenceOf(n.id, _age).show != NodeShow.present) return;
      final h = sweep.round(n.base, 0.08, n.height * n.scale);
      offer(h, () => _Target.node(n, h!.point, 0.08));
    });
    for (final id in _nearStumps) {
      final fl = _world.felled[id];
      if (fl == null || fl.base.distanceTo(_pos) > r) continue;
      if (_world.presenceOf(id, _age).show != NodeShow.stump) continue;
      final top = fl.base + fl.up * fl.cutHeight;
      final h = sweep.segment(fl.base, top, fl.radius);
      offer(h, () => _Target.stump(id, fl, h!.point, fl.radius));
    }
    for (final l in _world.logs.values) {
      if (l.center.distanceTo(_pos) > l.length / 2 + r) continue;
      final sim = _sims[l.id];
      final c = sim?.center ?? l.center, a = sim?.axis ?? l.axis;
      final half = a.normalized() * (l.length / 2);
      final h = sweep.segment(c - half, c + half, l.radius);
      offer(h, () => _Target.log(l, h!.point, l.radius));
    }
    final b = best;
    if (b != null && !quiet) {
      final line = '[tajo] ${b.kind.name} ${b.id} '
          'altura ${b.hitHeight?.toStringAsFixed(2)} '
          'fuera ${(bestOff * 180 / math.pi).toStringAsFixed(0)}° '
          'a ${bestDist.toStringAsFixed(2)} u';
      debugPrint(line);
      hitLog?.call(line);
    }
    return b;
  }

  /// Registro de los tajos que conectan (§5.13): lo engancha una prueba.
  static void Function(String line)? hitLog;

  /// La altura de la muesca abierta del árbol [id], o la de su corte si ya
  /// cayó (§5.13; para `--foto-tala`). Null: ni muesca ni corte.
  double? cutHeightOf(int id) =>
      _world.felled[id]?.cutHeight ?? _world.hits[id]?.height;

  /// Dónde se ve el suelto [id] (§6.1), para las pruebas.
  vm.Vector3? dropShownAt(int id) => _view?.dropShownAt(id);

  /// Lo que se golpea por la mira aunque la hoja no lo barra: lo chico del
  /// suelo (rama, guijarro), que el tajo recoge como la E.
  /// Qué es [t] para el hacha (`recursos.md` §5.17.1).
  ChopAimKind _chopKind(_Target t) => switch (t.kind) {
        _TargetKind.log => ChopAimKind.log,
        _TargetKind.stump => ChopAimKind.stump,
        _TargetKind.node when t.node!.kind == NodeKind.tree &&
                _world.treeStanding(t.node!.id, _age) =>
          ChopAimKind.tree,
        _ => ChopAimKind.other,
      };

  static bool _hitByAim(_Target t) =>
      t.kind == _TargetKind.node &&
      (t.node!.kind == NodeKind.branch ||
          t.node!.kind == NodeKind.pebble ||
          t.node!.kind == NodeKind.flint);

  void _hit(_Target t) {
    final view = _view!;
    final out = (_pos - t.point)..sub(_up * (_pos - t.point).dot(_up));
    if (out.length2 > 1e-8) out.normalize();
    switch (t.kind) {
      case _TargetKind.node:
        final n = t.node!;
        if (n.kind == NodeKind.branch ||
            n.kind == NodeKind.pebble ||
            n.kind == NodeKind.flint) {
          _interactTap(t);
          return;
        }
        if (n.kind == NodeKind.rock) {
          _hitRock(t, n, out);
          return;
        }
        // En un árbol, las astillas salen de donde entró el filo (§5.14).
        final axis = n.base + n.up * (t.hitHeight ?? n.hitHeight);
        if (n.kind == NodeKind.tree && t.byBlade) {
          final side = t.point - axis;
          side.sub(_up * side.dot(_up));
          if (side.length2 > 1e-8) out.setFrom(side.normalized());
        }
        final chipAt = n.kind == NodeKind.tree
            ? (t.byBlade ? t.point : axis + out * (n.trunkRadius * n.scale))
            : t.point;
        view.particles.chips(chipAt, out, _up,
            color: n.kind == NodeKind.tree ? null : vm.Vector3(0.35, 0.5, 0.22));
        if (n.kind == NodeKind.tree) {
          _chopSound(n.id, hitsFor(n));
          _treeJolt[n.id] = (at: _age, dir: -out);
          // La copa acusa el golpe: caen 4–8 hojas, el doble en el último
          // tercio de los golpes (`primera_persona.md` §5.2).
          final depth = _world.hits[n.id]?.depth(hitsFor(n)) ?? 0;
          final h = n.height;
          view.particles.leaves(n.base + n.up * (h * 0.7), h * 0.25, n.up,
              (4 + (n.id + (depth * 97).round()) % 5) * (depth > 0.66 ? 2 : 1),
              color: n.isPine ? vm.Vector3(0.2, 0.38, 0.2) : null);
        }
        _request({
          'k': 'golpe',
          'n': n.id,
          'node': nodeJson(n),
          // Del lado donde entró el filo (§5.14).
          'a': _sideOf(t),
          'd': _power,
          // Donde pegó la hoja: ahí nace la muesca (§5.13).
          if (t.hitHeight != null) 'y': t.hitHeight,
        });
      case _TargetKind.stump:
        final f = t.felled!;
        view.particles.chips(t.point, out, _up);
        _chopSoundFor(f.stumpHits, ChopTuning.stumpHits);
        _request({
          'k': 'golpe',
          'n': t.id,
          'node': nodeJson(ResourceNode(
            id: t.id,
            kind: NodeKind.tree,
            base: f.base,
            up: f.up,
            height: f.height,
            trunkRadius: f.radius,
            species: f.pine ? 0 : 1,
          )),
          'a': angleAround(f.base, f.up, _pos),
          'd': _power,
        });
      case _TargetKind.log:
        final l = t.log!;
        view.particles.chips(t.point, out, _up);
        _chopSoundFor(
            l.hits, l.short ? ChopTuning.logHits : ChopTuning.splitHits);
        final sim = _sims[l.id];
        sim?.wake();
        // El tronco acusa el golpe: un sacudón corto (§5.17.1).
        _logJolt[l.id] = (at: _age, dir: -out);
        _request({
          'k': 'golpeTronco',
          'l': l.id,
          'a': angleAround(t.point, t.point.normalized(), _pos),
          'd': _power,
          // La pose que se ve (§5.14): si la física no se durmió nunca
          // (en pendiente, o el golpe la despertó), el registro seguía con
          // la del árbol de pie y los cortos salían parados en el tocón.
          if (sim != null) 'c': vecJson(sim.center),
          if (sim != null) 'x': vecJson(sim.axis),
        });
      case _TargetKind.drop:
      case _TargetKind.placed:
        break;
    }
  }

  /// Un golpe de pico a una piedra del mundo (`recursos.md` §5.12):
  /// lascas grises de su color desde donde pegó, el «tock» de piedra y
  /// el pedido. Con el hacha no se pica.
  void _hitRock(_Target t, ResourceNode n, vm.Vector3 out) {
    if (!_pickInHand) {
      _toast('Necesitas un pico');
      return;
    }
    rockHits++;
    final view = _view!;
    final at = n.base +
        n.up * (n.height * 0.45) +
        (out.length2 > 1e-8 ? out : _fwd * -1) * (0.95 * n.scale);
    final color = SceneryRenderer.current?.breaks.stoneColor(n.id) ??
        vm.Vector3.all(0.45);
    view.particles.chips(at, out, _up, color: color, count: 8, speed: 0.7, size: 2);
    final h = _world.chipped[n.id];
    final last = (h?.damage ?? 0) + _power >= hitsFor(n);
    GameSounds.combat(SfxKind.hitHard, gain: 0.65, pitch: last ? 0.75 : 0.9);
    GameSounds.combat(SfxKind.thump, gain: last ? 0.9 : 0.45);
    _request({
      'k': 'golpe',
      'n': n.id,
      'node': nodeJson(n),
      'a': angleAround(n.base, n.up, _pos),
      'd': _power,
      'p': vecJson(at),
    });
  }

  /// El «tock» de la madera (§5.10): agudo en cada golpe y grave en el
  /// que lo termina.
  void _chopSound(int treeId, int need) =>
      _chopSoundFor(_world.hits[treeId], need);

  void _chopSoundFor(HitState? h, int need) {
    final done = h == null || h.healed(_age) ? 0.0 : h.damage;
    final last = done + 1 >= need;
    GameSounds.combat(SfxKind.hitHard, gain: 0.7, pitch: last ? 0.8 : 1.25);
    GameSounds.combat(SfxKind.thump, gain: last ? 0.9 : 0.45);
  }

  /// La barra de golpes del aviso (§5.10): «▰▰▱▱▱».
  String _bar(HitState? h, int need) {
    final done = h == null || h.healed(_age)
        ? 0
        : h.damage.floor().clamp(0, need);
    return '${'▰' * done}${'▱' * (need - done)}';
  }

  // ── E: recoger, arrancar, sentarse, acostarse, desarmar ───────────

  /// E apretada: devuelve true si la fase 3 la usó (si no, sigue siendo
  /// montar o llamar al ave).
  bool interactDown() {
    if (open.value || _sleepT >= 0) return false;
    if (onInteractFirst?.call() ?? false) return true;
    if (_sittingAt != null || _lyingOn != null) {
      _standUp();
      return true;
    }
    final t = _target;
    if (t == null) {
      // La misma regla que el aviso (`InteractChoice`): lo que dice el
      // aviso es lo que hace la E.
      switch (_choice) {
        case InteractChoice.focus:
          // El objetivo es de otro sistema (§5.1): solo su acción.
          _focus!.act();
          return true;
        case InteractChoice.approach:
          // Algo delante pero lejos («acércate»): la E no hace nada; no
          // cae en llamar al ave (`mount.md` §15).
          return true;
        case InteractChoice.call:
        case InteractChoice.target:
          // Llamar al ave (si está lejos): lo hace el juego.
          return false;
      }
    }
    final needsHold = (t.kind == _TargetKind.node &&
            t.node!.kind == NodeKind.tallGrass) ||
        t.kind == _TargetKind.placed;
    if (needsHold) {
      _holdTarget = t;
      _holdT = 0;
      _holdDone = false;
      return true;
    }
    _interactTap(t);
    return true;
  }

  void interactUp() {
    final t = _holdTarget;
    _holdTarget = null;
    if (t == null || _holdDone) return;
    // E corto sobre una pieza: sentarse o acostarse.
    if (t.kind == _TargetKind.placed) {
      final p = t.placed!;
      if (p.type == Items.fogata) {
        _sit(p);
      } else if (p.type == Items.lecho) {
        _lie(p);
      } else {
        onPlacedTap?.call(p);
      }
    }
    _holdT = -1;
  }

  void _updateHold(double dt) {
    final t = _holdTarget;
    if (t == null || _holdDone) return;
    if (!t.same(_target)) {
      _holdTarget = null;
      _holdT = -1;
      return;
    }
    _holdT += dt;
    final need = t.kind == _TargetKind.placed ? 1.0 : 0.5;
    if (_holdT < need) return;
    _holdDone = true;
    _holdT = -1;
    if (t.kind == _TargetKind.placed) {
      _request({'k': 'desarmar', 'i': t.id});
    } else {
      _crouchT = 0;
      _pickFrom['n${t.id}'] = t.point.clone();
      _request(_takeRequest(t.node!));
    }
  }

  void _interactTap(_Target t) {
    switch (t.kind) {
      case _TargetKind.node:
        final n = t.node!;
        _crouchT = 0;
        if (n.kind == NodeKind.bush) {
          // Ya sacudido: sin fruta a la vista y sin aviso (§5.7.1).
          if (!_world.canShake(n.id, _age)) return;
        } else if (n.kind == NodeKind.tree) {
          // Con el hacha, el aviso ya dice «Clic  Talar»: la E calla
          // (`ui.md` §12, punto 3).
          if (!_axeInHand) _toast('Necesitas un hacha');
          return;
        } else if (n.kind == NodeKind.rock) {
          if (!_pickInHand) _toast('Necesitas un pico');
          return;
        }
        _pickFrom['n${n.id}'] = t.point.clone();
        _request(_takeRequest(n));
      case _TargetKind.drop:
        _crouchT = 0;
        _pickDrop(t.drop!);
      case _TargetKind.placed:
        final p = t.placed!;
        if (p.type == Items.fogata) {
          _sit(p);
        } else if (p.type == Items.lecho) {
          _lie(p);
        } else {
          onPlacedTap?.call(p);
        }
      case _TargetKind.stump:
      case _TargetKind.log:
        if (!_axeInHand) _toast('Necesitas un hacha');
    }
  }

  /// Pedido de tomar [n]. Una rama bajo la copa de un árbol en pie lleva
  /// su especie (`bajo`): a veces trae su semilla (§5.16).
  Map<String, Object?> _takeRequest(ResourceNode n) {
    int? under;
    if (n.kind == NodeKind.branch) {
      var best = TreeSeeds.crownReach;
      for (final t in _trees.values) {
        if (t.kind != NodeKind.tree) continue;
        final d = t.base.distanceTo(n.base);
        if (d < best && _world.treeStanding(t.id, _age)) {
          best = d;
          under = t.species;
        }
      }
    }
    return {'k': 'tomar', 'n': n.id, 'node': nodeJson(n), 'bajo': ?under};
  }

  void _pickDrop(DropRecord d, [vm.Vector3? shownAt]) {
    if (inventory.roomFor(d.item) <= 0) {
      _toast('Mochila llena');
      return;
    }
    final at = _asked[d.id];
    if (at != null && _clock - at < 2) return;
    _asked[d.id] = _clock;
    _pickFrom['i${d.id}'] =
        (shownAt ?? _view?.dropShownAt(d.id) ?? d.position).clone();
    _request({'k': 'recoger', 'i': d.id});
  }

  // ── Fogata y lecho (§7.5, §7.6, §9.3) ─────────────────────────────

  void _sit(PlacedRecord p) {
    _sittingAt = p.id;
  }

  /// R mirando una fogata: la fija como punto de reaparición, con el
  /// aviso de confirmación (`recursos.md` §9.4). False si no miras una.
  bool fixRespawnHere() {
    final t = _target;
    if (t == null ||
        t.kind != _TargetKind.placed ||
        t.placed!.type != Items.fogata) {
      return false;
    }
    if (_respawn.isCurrent(t.placed!.id, _world.placed.containsKey)) {
      _toast('Ya reapareces aquí');
      return true;
    }
    _setRespawn(t.placed!);
    return true;
  }

  /// El brote o arbolito plantado más cerca de [at] (a menos de 0,6 u) y
  /// al alcance [reach] de [me], o null (§5.16).
  PlantedTree? saplingAt(vm.Vector3 at, vm.Vector3 me, double reach) {
    PlantedTree? best;
    var bestD = 0.6;
    for (final t in _world.planted.values) {
      if (t.isAdult(_age)) continue;
      final d = t.position.distanceTo(at);
      if (d < bestD && t.position.distanceTo(me) <= reach + 0.6) {
        bestD = d;
        best = t;
      }
    }
    return best;
  }

  /// Riega el plantado [id] (una carga de la regadera la gasta quien
  /// llama). False si ya no está o ya es árbol.
  bool waterSapling(int id) {
    final t = _world.planted[id];
    if (t == null || t.isAdult(_age)) return false;
    _request({'k': 'regarArbol', 'i': id});
    final up = t.position.normalized();
    _view?.particles.chips(t.position + up * 0.12, t.up.cross(up.x.abs() < 0.9
        ? vm.Vector3(1, 0, 0)
        : vm.Vector3(0, 0, 1))..normalize(), up,
        color: vm.Vector3(0.6, 0.8, 1.0));
    return true;
  }

  // ── Fotos de las semillas (`--foto-semillas`, §5.16) ───────────────

  /// Pone [n] de [id] en la última casilla de la barra y la elige.
  void debugHold(String id, int n) {
    const slot = Inventory.hotbarSize - 1;
    inventory.slots[slot] = ItemStack(id, n);
    inventory.revision++;
    selected.value = slot;
    _invChanged();
  }

  /// Adelanta el reloj del mundo [seconds] (como dormir, solo).
  void debugAdvanceAge(double seconds) => _age += seconds;

  /// Un hachazo al árbol [id] (como el golpe de la hoja, §5.13), si está
  /// cerca. False si no hay tal árbol.
  bool debugChop(int id) {
    final n = _trees[id];
    if (n == null) return false;
    _request({
      'k': 'golpe',
      'n': id,
      'a': angleAround(n.base, n.up, _pos),
      'd': 1.0,
      'node': nodeJson(n),
    });
    return true;
  }

  /// El árbol [id] está en pie (no talado ni brote).
  bool treeStandingDebug(int id) =>
      _world.treeStanding(id, _age) &&
      _world.presenceOf(id, _age).show == NodeShow.present;

  /// Lo plantado en este mundo.
  Iterable<PlantedTree> get planted => _world.planted.values;

  /// Las semillas sueltas en el suelo (id del objeto → cuántas).
  Map<String, int> get seedDrops {
    final out = <String, int>{};
    for (final d in _world.drops.values) {
      if (TreeSeeds.speciesOf(d.item) != null) {
        out[d.item] = (out[d.item] ?? 0) + d.count;
      }
    }
    return out;
  }

  /// La fogata o lecho donde reaparecerías (null: el prado inicial).
  RespawnSpot? get respawnSpot =>
      _respawn.current(_world.placed.containsKey);

  void _lie(PlacedRecord p) {
    _lyingOn = p.id;
    _setRespawn(p);
    _sendBed(true);
    if (!Night.isNight(_cycle, _up, game.worldTime)) {
      _toast('Solo se puede dormir de noche');
    }
  }

  void _standUp() {
    _sittingAt = null;
    if (_lyingOn != null) {
      _lyingOn = null;
      _sendBed(false);
    }
  }

  void _setRespawn(PlacedRecord p) {
    final seed = _seed;
    if (seed == null) return;
    if (_respawn.isCurrent(p.id, _world.placed.containsKey)) return;
    _respawn.set(RespawnSpot(p.id, p.type, p.position, p.up));
    if (_owner.mine) _store.saveRespawn(seed, _respawn.toJson());
    _toast(p.type == Items.fogata
        ? 'Reaparecerás aquí  ·  si te quedas sin vida vuelves a esta fogata'
        : 'Reaparecerás aquí');
  }

  void _updateRest(double dt) {
    final sit = _sittingAt, lie = _lyingOn;
    if (sit != null) {
      final p = _world.placed[sit];
      if (p == null || p.position.distanceTo(_pos) > 2 || !_grounded) {
        _sittingAt = null;
      } else {
        game.health.step(dt * 2); // 3× más rápido (el juego ya suma 1×)
        // Descansar ya no fija la reaparición: se fija con R (§9.4).
      }
    }
    if (lie != null && !_world.placed.containsKey(lie)) _standUp();
    _checkSleep();
  }

  void _sendBed(bool on) {
    _votes.set(_me, on);
    coop.session?.sendGame({'k': 'f3cama', 'j': _me, 'on': on});
  }

  Iterable<String> get _room => [
        _me,
        for (final id in coop.session?.players.keys ?? const <int>[]) '$id',
      ];

  /// Anfitrión (o solo): si todos están acostados y es de noche, pasa la
  /// noche.
  void _checkSleep() {
    if (!_authorityHere || _sleepT >= 0) return;
    if (!_votes.everyone(_room)) return;
    if (!Night.isNight(_cycle, _up, game.worldTime)) return;
    final to = Night.wakeTime(_cycle, _up, game.worldTime);
    final delta = to - game.worldTime;
    coop.session?.sendGame({'k': 'f3dormir', 'tiempo': to, 'delta': delta});
    _startSleep(to, delta);
  }

  double _sleepDelta = 0;

  void _startSleep(double to, double delta) {
    _sleepT = 0;
    _sleepTo = to;
    _sleepDelta = delta;
  }

  void _updateSleep(double dt) {
    if (_sleepT < 0) return;
    final before = _sleepT;
    _sleepT += dt;
    // 1,5 s a negro, 2 s quieto, 1,5 s de vuelta (§9.3).
    if (before < 1.5 && _sleepT >= 1.5) {
      game.setWorldTime(_sleepTo);
      _age += _sleepDelta;
      _worldDirty = true;
      _votes.inBed.clear();
      _lyingOn = null;
      _scanAt = null;
    }
    sleepFade.value = _sleepT < 1.5
        ? _sleepT / 1.5
        : _sleepT < 3.5
            ? 1
            : (1 - (_sleepT - 3.5) / 1.5).clamp(0.0, 1.0);
    if (_sleepT >= 5) {
      _sleepT = -1;
      sleepFade.value = 0;
      _toast('Buenos días');
    }
  }

  /// P: empieza a volver a la fogata (`volver_a_la_fogata.md`).
  void startRecall() {
    final rider = game.localState.rider;
    final r = _recall.start(
      at: rider.position,
      health: game.health.value,
      grounded: rider.isGrounded && !rider.inWater,
      mounted: game.birdBusy || game.onCreature,
    );
    switch (r) {
      case RecallStart.ok:
      case RecallStart.already:
        break;
      case RecallStart.cooling:
        _toast(recallText.cooling(_recall.cooldownLeft));
      case RecallStart.mounted:
        _toast(recallText.mounted);
      case RecallStart.notGrounded:
        _toast(recallText.notGrounded);
    }
  }

  void _updateRecall(double dt) {
    final rider = game.localState.rider;
    // La fogata usada: cerca de una, cada medio segundo (§1).
    _usedAt -= dt;
    if (_usedAt <= 0) {
      _usedAt = 0.5;
      _noteUsedFire(rider.position);
    }
    final ev = _recall.step(dt, at: rider.position, health: game.health.value);
    switch (ev) {
      case RecallEvent.none:
        break;
      case RecallEvent.movedAway:
        _toast(recallText.movedAway);
      case RecallEvent.hurt:
        _toast(recallText.hurt);
      case RecallEvent.arrive:
        _arrive();
    }
    if (_recall.channeling) {
      game.whiteout.value = _recall.glow;
    } else if (_recallFadeT >= 0) {
      _recallFadeT += dt;
      final k = 1 - _recallFadeT / _recallFadeOut;
      game.whiteout.value = k.clamp(0.0, 1.0);
      if (k <= 0) _recallFadeT = -1;
    } else if (ev == RecallEvent.movedAway || ev == RecallEvent.hurt) {
      game.whiteout.value = 0;
    }
    final String? hint;
    if (_recall.channeling) {
      hint = recallText.channeling(_recall.channelLeft);
    } else if (_recall.ready && game.deepCave > 0.5) {
      // Hondo en la cueva, donde más se necesita (§1).
      hint = recallText.prompt;
    } else {
      hint = null;
    }
    if (recallHint.value != hint) recallHint.value = hint;
  }

  void _noteUsedFire(vm.Vector3 me) {
    for (final p in _world.placed.values) {
      if (p.type != Items.fogata || p.position.distanceTo(me) > usedReach) {
        continue;
      }
      final cur = _usedFires.current(_world.placed.containsKey);
      if (cur?.placeId == p.id) return;
      _usedFires.set(RespawnSpot(p.id, p.type, p.position, p.up));
      final seed = _seed;
      if (seed != null && _owner.mine) {
        _store.writeJson(['mundos', '$seed', 'fogatas_usadas.json'],
            {'version': 1, 'puntos': _usedFires.toJson()});
      }
      return;
    }
  }

  void _arrive() {
    final s = _usedFires.current(_world.placed.containsKey);
    if (s != null) {
      final (t1, _) = tangentFrame(s.up);
      _recallTo = (s.position + t1 * 0.45, s.position);
    } else {
      _recallStart = true;
    }
    game.respawn();
    _recallTo = null;
    _recallStart = false;
    _recallFadeT = 0;
    game.whiteout.value = 1;
    _toast(s != null ? recallText.arrivedFire : recallText.arrivedStart);
  }

  /// Dónde se reaparece (lo pide el juego al reaparecer).
  (vm.Vector3, vm.Vector3)? _spawnSpot() {
    if (_recallStart) return null;
    if (_recallTo case final to?) return to;
    final s = _respawn.current(_world.placed.containsKey);
    if (s == null) return null;
    final (t1, _) = tangentFrame(s.up);
    final at = s.position + t1 * 0.45;
    return (at, s.position);
  }

  // ── Troncos (§5.4–5.5) ─────────────────────────────────────────────

  void _updateLogs(double dt) {
    final view = _view!;
    final ground = _Ground(game.flightWorld);
    // Quita lo que ya no está.
    for (final id in view.logIds.toList()) {
      if (!_world.logs.containsKey(id)) {
        final l = _sims.remove(id);
        view.removeLog(id);
        if (l != null) view.particles.dust(l.center, l.center.normalized());
      }
    }
    _sims.removeWhere((id, _) => !_world.logs.containsKey(id));

    for (final l in _world.logs.values) {
      if (l.center.distanceTo(_pos) > 60) {
        if (view.logIds.contains(l.id)) view.removeLog(l.id);
        continue;
      }
      if (!l.settled && !_sims.containsKey(l.id)) {
        final fall = l.fall;
        _sims[l.id] = fall != null
            ? FallingLog.standing(
                pivot: l.center - l.axis * (l.length / 2),
                up: l.axis,
                fall: fall,
                length: l.length,
                radius: l.radius)
            : FallingLog.lying(
                center: l.center.clone(),
                axis: l.axis.clone(),
                length: l.length,
                radius: l.radius);
      }
    }

    game.flightWorld.movablePush = _logPushFn;
    _logAcc = math.min(_logAcc + dt, 0.1);
    const step = 1 / 120;
    while (_logAcc >= step) {
      _logAcc -= step;
      _shoveLogs();
      for (final s in _sims.values) {
        s.step(step, ground);
      }
    }

    _shiverTrees();
    _logJolt.removeWhere(
        (id, j) => _age - j.at > ChopTuning.joltTime || !_world.logs.containsKey(id));
    for (final l in _world.logs.values) {
      if (l.center.distanceTo(_pos) > 60) continue;
      final s = _sims[l.id];
      final j = _logJolt[l.id];
      final c = s?.center ?? l.center;
      final shown = j == null
          ? c
          : c + j.dir * (ChopTuning.jolt(_age - j.at) * l.radius);
      // Sin tocarlo, se funde antes de borrarse (§9.6).
      final k = WorldChanges.fadeOf(l.touched, _age);
      if (s == null) {
        view.showLog(l.id, shown, l.axis, l.length, l.radius, fade: k);
        continue;
      }
      view.showLog(l.id, shown, s.axis, l.length, l.radius,
          record: l, fade: k);
      if (s.landedNow) {
        final tip = s.center + s.axis * (l.length / 2);
        view.particles
          ..dust(tip, tip.normalized())
          ..leaves(tip, 0.4, tip.normalized(), 40);
      }
      // Quieto: el anfitrión fija la pose para todos.
      // Empujado por el viajero (§5.15): lo manda quien lo empujó.
      final pushed = _pushedLogs.contains(l.id);
      if (s.asleep &&
          (pushed || (!l.settled && _authorityHere)) &&
          _logSent.add(l.id)) {
        _pushedLogs.remove(l.id);
        _request({
          'k': 'tronco',
          'l': l.id,
          'c': vecJson(s.center),
          'x': vecJson(s.axis),
        });
      }
    }
  }

  // ── Sueltos: imán y recoger (§6) ───────────────────────────────────

  void _updateDrops() {
    final view = _view!;
    view.syncDrops(_world.drops, _pos, 30);
    final pull = _pull..clear();
    // Imán contra el cuerpo y desde donde se ve el objeto (§6.2): antes
    // se medía desde donde lo soltó el anfitrión (la copa, en el aire) y
    // lo caído quedaba lejos de esa cuenta.
    if (_onFoot && _sleepT < 0) {
      final chest = _pos + _up * 0.08;
      for (final d in _world.drops.values) {
        final at = view.dropShownAt(d.id) ?? d.position;
        if (at.distanceToSquared(_pos) > 1) continue;
        final dist = DropMagnet.distance(at, _pos, _up);
        if (dist > DropMagnet.pullRadius) continue;
        if (inventory.roomFor(d.item) <= 0) continue;
        pull[d.id] = at + (chest - at) * (DropMagnet.pull(dist) * 0.8);
        if (DropMagnet.picks(dist)) _pickDrop(d, at);
      }
    }
    view.animateDrops(_world.drops, pull, _age);
    _asked.removeWhere((id, at) => _clock - at > 5);
  }

  // ── Colocar (§7.4) ─────────────────────────────────────────────────

  void rotatePlacing(double steps) => _placeYaw += steps * math.pi / 12;

  void _updatePlacing() {
    final view = _view!;
    if (!_placing) {
      view.showGhost(null, _pos, _up, 0, false);
      _ghostAt = null;
      return;
    }
    final type = _inHand!.id;
    final ahead = _pos + _fwd * 0.6;
    final d = ahead.normalized();
    final at = d * game.flightWorld.surfaceRadius(d);
    final n = _normalAt(at);
    final slope = math.acos(n.dot(d).clamp(-1.0, 1.0));
    var ok = slope < PlaceRules.maxSlope && !game.flightWorld.isWater(d);
    for (final p in _world.placed.values) {
      if (p.position.distanceTo(at) < PlaceRules.minGap) ok = false;
    }
    if (_seedInHand) {
      // Lejos de otros plantados y de las piezas (§5.16).
      for (final t in _world.planted.values) {
        if (t.position.distanceTo(at) < PlantTuning.minGap) ok = false;
      }
      for (final p in _world.placed.values) {
        if (p.position.distanceTo(at) < PlantTuning.minGap) ok = false;
      }
      // Ni encima ni pegado a un árbol del mundo, en pie o talado: el
      // tocón rebrota en su lugar y quedaban dos árboles en el mismo
      // lugar (`recursos.md` §5.16; dueño, 2026-12-18).
      for (final t in _treeSources?.near(at, PlantTuning.minGap) ??
          const <ResourceNode>[]) {
        if (t.kind == NodeKind.tree) ok = false;
      }
    }
    if (game.flightWorld.obstaclePush(at + n * 0.05, 0.08) != null) ok = false;
    if (placeBlocked?.call(at) ?? false) ok = false;
    final yaw = _yawToward(n) + _placeYaw;
    _ghostAt = at;
    _ghostOk = ok;
    view.showGhost(type, at, n, yaw, ok);
  }

  /// Ángulo para que la pieza mire al jugador.
  double _yawToward(vm.Vector3 up) {
    final (t1, t2) = tangentFrame(up);
    final back = -_fwd;
    return math.atan2(back.dot(t1), back.dot(t2));
  }

  vm.Vector3 _normalAt(vm.Vector3 at) {
    final up = at.normalized();
    final (t1, t2) = tangentFrame(up);
    vm.Vector3 s(vm.Vector3 p) {
      final d = p.normalized();
      return d * game.flightWorld.surfaceRadius(d);
    }

    const e = 0.1;
    final a = s(at + t1 * e) - s(at - t1 * e);
    final b = s(at + t2 * e) - s(at - t2 * e);
    final n = a.cross(b)..normalize();
    return n.dot(up) < 0 ? -n : n;
  }

  void _place() {
    final at = _ghostAt;
    final type = _inHand?.id;
    if (at == null || type == null) return;
    if (!_ghostOk) {
      _toast('Aquí no se puede');
      return;
    }
    if (_seedInHand) {
      if (_world.planted.length >= PlantTuning.maxPerWorld) {
        _toast('Ya hay demasiados árboles plantados');
        return;
      }
      final n = _normalAt(at);
      _request({
        'k': 'plantar',
        'o': type,
        'p': vecJson(at),
        'u': vecJson(n),
        'g': _yawToward(n) + _placeYaw,
      });
      return;
    }
    final cap = WorldChanges.capOf(type);
    if (_world.count(type) >= cap) {
      _toast('Ya hay demasiadas en este mundo');
      return;
    }
    final n = _normalAt(at);
    _request({
      'k': 'colocar',
      'o': type,
      'p': vecJson(at),
      'u': vecJson(n),
      'g': _yawToward(n) + _placeYaw,
    });
  }

  // ── Herramientas, brazos y antorcha ────────────────────────────────

  vm.Vector3? _torchFlameAt;

  /// Modo de fotos (`--foto-cielo`): pide la antorcha prendida (si hay
  /// una) o apagada; null: lo decide el jugador.
  static bool? photoTorch;

  /// La antorcha está prendida (`fuego.md` §5: también prende fuego).
  bool get torchLit => _torchOn;

  int _cutSeen = -1;

  /// Árboles socavados (`recursos.md` §5.11.4): cuando cambia lo picado,
  /// los árboles de pie a ≤ 8 u del viajero cuyo suelo bajo el tronco
  /// bajó ≥ 0,25 u caen como talados, hacia afuera del hoyo.
  void _checkUndermined() {
    final cut = SceneryRenderer.groundCut;
    final rev = cut?.revision ?? -1;
    if (rev == _cutSeen) return;
    _cutSeen = rev;
    if (cut == null) return;
    _treeGrid.near(_pos, 8, (n) {
      if (n.kind != NodeKind.tree || !_world.treeStanding(n.id, _age)) return;
      final d = n.base.normalized();
      final sink = n.base.length - _floorOf(d);
      if (sink < 0.25) return;
      // Cae hacia afuera de donde está el viajero (que picó).
      final away = n.base - _pos;
      _request({
        'k': 'socavado',
        'n': n.id,
        'node': nodeJson(n),
        'fd': vecJson(away),
      });
    });
  }

  /// El fuego terminó de quemar en [p] (`fuego.md` §7.1): el árbol de pie
  /// cuyo tronco está a ≤ [reach] u se quema (queda chamuscado, suelta
  /// carbón y rebrota). Lo decide quien manda en el mundo.
  void burnTreeNear(vm.Vector3 p, {double reach = 0.9}) {
    ResourceNode? best;
    var bestD = reach * reach;
    _treeGrid.near(p, reach + 1, (n) {
      if (n.kind != NodeKind.tree) return;
      final d = n.base.distanceToSquared(p);
      if (d > bestD || !_world.treeStanding(n.id, _age)) return;
      bestD = d;
      best = n;
    });
    final n = best;
    if (n == null) return;
    _request({'k': 'quemar', 'n': n.id, 'node': nodeJson(n)});
  }

  /// La base del árbol de pie más cercano a [p] (a ≤ [range] u y no más
  /// cerca que [beyond]; con [broadleaf], no un pino), o null.
  /// Para el guion de `--foto-flecha` (`combate.md` §18.32).
  vm.Vector3? nearestTreeBase(vm.Vector3 p, double range,
          {double beyond = 0, bool broadleaf = false}) =>
      nearestTree(p, range, beyond: beyond, broadleaf: broadleaf)
          ?.base
          .clone();

  /// El árbol de pie más cercano a [p] (como [nearestTreeBase]).
  ResourceNode? nearestTree(vm.Vector3 p, double range,
      {double beyond = 0,
      bool broadleaf = false,
      bool Function(ResourceNode n)? where}) {
    ResourceNode? best;
    var bestD = range * range;
    if (_treesV2 == null) return null;
    for (final n in _treeSource.near(p, range)) {
      if (n.kind != NodeKind.tree || (broadleaf && n.isPine)) continue;
      if (where != null && !where(n)) continue;
      final d = n.base.distanceToSquared(p);
      if (d < beyond * beyond) continue;
      if (d > bestD || !_world.treeStanding(n.id, _age)) continue;
      bestD = d;
      best = n;
    }
    return best;
  }

  /// T: prende o apaga la antorcha (si tienes una).
  void toggleTorch() {
    if (!_torchOn && inventory.count(Items.antorcha) == 0) {
      _toast('No tienes antorcha');
      return;
    }
    _torchOn = !_torchOn;
    if (slotHint.value != null) _showSlotHint();
  }

  void _updateTools(double dt) {
    final view = _view!;
    final t = game.traveler;
    final first = game.firstPersonAmount > 0.5;
    if (photoTorch case final want?) {
      _torchOn = want && inventory.count(Items.antorcha) > 0;
    }
    if (_torchOn && inventory.count(Items.antorcha) == 0) _torchOn = false;
    // Espada y escudo, mandoble, arco o bastón ocupan la izquierda
    // (`combate.md` §17.1): la antorcha se apaga.
    final kind = _onFoot ? Weapons.of(_inHand?.id).kind : WeaponKind.oneHand;
    if (_torchOn && kind.usesLeftHand) {
      _torchOn = false;
      _toast('Necesitas la mano izquierda');
    }
    final rider = game.localState.rider;
    // Nadando o buceando a pie las manos van libres (`pesca_y_cocina.md`
    // §5.4.1): nada en la mano, ni en 1.ª ni en 3.ª persona.
    final swim = _onFoot && (rider.afloat || rider.isDiving);
    if (_torchOn && rider.isDiving) {
      _torchOn = false;
      view.particles.steam(_pos + _up * 0.15, _up);
      _toast('Se apagó la antorcha');
    }

    final axe = _axeInHand && _onFoot && !swim;
    view.axeInHand.visible = axe && !first;
    final tool = _onFoot && !swim ? _swingTool : null;
    for (final s in swingTools.values) {
      s.inHand.visible = identical(s, tool) && !first;
    }
    view.torchInHand.visible = _torchOn && !first && !swim;

    // Brazo derecho: hacha (golpe) o agacharse a recoger.
    if (_crouchT >= 0) {
      _crouchT += dt;
      if (_crouchT > 0.45) _crouchT = -1;
    }
    if (_onFoot && !first) {
      if (_swingT >= 0) {
        // Tajo horizontal (`primera_persona.md` §5.1): el brazo sube al
        // frente y barre de derecha a izquierda (en el modelo, +X es la
        // izquierda); el torso acompaña el giro.
        ChopSwing.pose(_swingT, _swingLanded, _chop, hitAt: _swingHitAt);
        t.shoulders[0].rotation = tool != null && tool.overhead
            // Golpe de arriba abajo (el pico, `picar.md` §6): el brazo
            // sube por encima de la cabeza y baja al frente.
            ? vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0),
                -(math.pi / 2 + 0.9 * _chop.sweep) * _chop.raise - 0.2)
            : vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), -_chop.sweep) *
                vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0),
                    -(math.pi / 2 + _bladeTilt) * _chop.raise - 0.2);
        t.elbows[0].rotation =
            vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), -0.25);
        _torsoBase = t.torso.rotation;
        t.torso.rotation = vm.Quaternion.axisAngle(
                vm.Vector3(0, 1, 0), -_chop.twist) *
            _torsoBase!;
      } else if (_crouchT >= 0) {
        final k = math.sin(_crouchT / 0.45 * math.pi);
        t.shoulders[0].rotation =
            vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), -1.1 * k);
      }
      if (_torchOn) {
        // Antorcha (§7.3): codo doblado, la mano a la altura del pecho y
        // un poco al costado; se mece con el paso.
        final speed = rider.speed.abs();
        _torchGait += dt * 2 * math.pi * (0.6 + 0.5 * speed);
        final walk = (speed / 2.2).clamp(0.0, 1.0);
        final sway = math.sin(_torchGait) * walk;
        t.shoulders[1].rotation =
            vm.Quaternion.axisAngle(vm.Vector3(0, 0, 1), 0.3) *
                vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), -0.35 - 0.1 * sway);
        t.elbows[1].rotation =
            vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), -1.6 + 0.08 * sway);
        _torchSway = sway;
      }
      _restPose(t);
    }
    // El arma en el cuerpo en 3.ª persona (`combate.md` §17.9).
    final held = _inHand?.id;
    // Montado con arco o bastón, el jinete dispara o lanza (§17.10).
    final heldKind = Weapons.of(held).kind;
    // Con espada y demás, el jinete da tajos desde la silla (parte 2).
    final riderRanged = !_onFoot &&
        held != null &&
        BodyWeapon.shown.contains(held);
    if ((_onFoot || riderRanged) &&
        !first &&
        !swim &&
        _swingT < 0 &&
        tool == null &&
        _sittingAt == null &&
        _lyingOn == null &&
        held != null &&
        BodyWeapon.shown.contains(held)) {
      (_bodyWeapon ??= BodyWeapon(
        itemFor: view.bodyItem,
        shield: view.bodyShield,
        orb: view.bodyOrb,
        bowFor: view.bodyBowFor,
        bowString: view.bodyBowString,
        bowArrow: view.bodyBowArrow,
      )).apply(t, riderRanged ? heldKind : kind, held, weaponPose,
          pitch: game.lookPitch,
          // Como en la vista: la flecha se encaja al tensar (§18.21).
          loaded: inventory.count(CombatItems.flecha) > 0 &&
              weaponPose.off > 0);
    } else {
      _bodyWeapon?.hide();
    }
    // El balde cuelga del asa con la boca arriba (§18.28).
    // El agua del balde lleno chapotea (`water.md` §12.4).
    _view?.sloshBuckets(dt, _up);
    _bucket
      ..step(dt)
      ..body(t, held,
          tilt: BowPhoto.pourTilt,
          show: _onFoot &&
              !swim &&
              !first &&
              _swingT < 0 &&
              tool == null &&
              _sittingAt == null &&
              _lyingOn == null,
          up: _up,
          fwd: _fwd);
    // Bayas o pez en la mano, para dárselos a una criatura (§12.2).
    _food.body(t, held,
        show: _onFoot &&
            !swim &&
            !first &&
            _swingT < 0 &&
            tool == null &&
            _sittingAt == null &&
            _lyingOn == null);
    // La antorcha siempre derecha, con la llama arriba (§7.3): se ubica en
    // el mundo y se pasa al espacio del codo, sea cual sea la pose.
    if (view.torchInHand.visible) _uprightTorch(view, t);

    final cam = game.cameraNode.globalTransform;
    // Las manos a la vista (`primera_persona.md` §4): el hacha en la
    // derecha, la antorcha en la izquierda.
    final hands = _hands;
    if (hands != null) {
      final speed = rider.speed.abs();
      if (_onFoot) _handGait += dt * 2 * math.pi * (0.6 + 0.5 * speed);
      // Con la tela, las dos manos; con el gancho, la izquierda
      // (`santuarios_y_mazmorras.md` §3).
      final cloth = _onFoot && rider.gliding;
      final pull = _onFoot ? game.traveler.threadPull : null;
      final busy = cloth || pull != null;
      hands
        ..clothHeld = cloth
        ..threadPull = pull
        ..gripAt = _onFoot ? handGrip?.call() : null
        ..bodyFwd.setFrom(rider.forward)
        ..rightItem = swim || cloth
            ? null
            : axe
            ? view.handAxe
            : tool?.firstPerson ??
                // El arco va en la izquierda (`combate.md` §17.3).
                ((_onFoot || riderRanged) &&
                        _inHand != null &&
                        kind != WeaponKind.bow
                    ? view.heldView(_inHand!.id)
                    : null)
        ..overhead = tool?.overhead ?? (axe && _swingT >= 0 && _chopDown)
        ..hangTilt = BowPhoto.pourTilt ?? _bucket.tilt
        // La luz del mundo: de noche los brazos se oscurecen con él (§4).
        ..light = 0.92 - (_torchOn ? 0.3 : 0.55) * _night
        ..leftItem = swim || busy
            ? null
            : _torchOn
            ? view.handTorch
            : switch (kind) {
                WeaponKind.shield => view.handShield,
                WeaponKind.bow => view.heldView(_inHand!.id),
                WeaponKind.caster => (view..tintOrb(spellColor)).handOrb,
                _ => null,
              }
        ..offHand = busy ? OffHand.free : switch (kind) {
          WeaponKind.shield => OffHand.shield,
          WeaponKind.twoHand => OffHand.twoHand,
          WeaponKind.bow => OffHand.bow,
          WeaponKind.caster => OffHand.spell,
          _ => OffHand.free,
        }
        ..barrier = kind == WeaponKind.caster && spellBarrier
        ..bowLoaded = inventory.count(CombatItems.flecha) > 0
        ..weapon = _swingT >= 0 || tool != null || axe
            ? WeaponPose.rest
            : weaponPose
        ..update(dt, cam, hideHands() ? 0 : game.firstPersonAmount,
            gait: _handGait,
            walk: _onFoot ? (speed / 2.2).clamp(0.0, 1.0) : 0,
            run: _onFoot ? ((speed - 2.2) / 2).clamp(0.0, 1.0) : 0,
            grounded: rider.isGrounded,
            // Deslizando con C, la mano quieta (`primera_persona.md` §12.1).
            sliding: _onFoot && rider.sliding,
            // Con `--foto-armas`, el golpe del guion (§18.23).
            swingT: BowPhoto.swingT ?? _swingT,
            swingHit: _swingLanded,
            swingHitAt: _swingHitAt,
            chopShift: axe && _swingT >= 0 ? _chopShift(_viewFrame()) : null,
            fovY: game.fovY);
      // En el tajo, el hacha va en su lugar de verdad: encogida hacia los
      // ojos no llegaría a la corteza (§5.18). En pantalla se ve igual.
      game.handsTucked =
          !(axe && _swingT >= 0) && _tuckHands(hands) < 1;
    }

    // La antorcha alumbra con una luz de verdad (§9.2, `_updateLights`).
    _torchFlameAt = !_torchOn
        ? null
        : first && hands != null && hands.leftItem != null
            ? hands.flameAt
            : view.torchFlameAnchor.globalTransform.getTranslation();
    // Plato para ver de noche (fase 8): el charco pegado al suelo, sin
    // antorcha.
    view.torchPool(
        !_torchOn && nightSight && _night > 0.05 ? _pos : null, _up, _night,
        dt: dt);
    // Sombra falsa del viajero de noche (§7.3): a pie y con la antorcha.
    view.torchShadow(_torchOn && _onFoot ? _pos : null, _torchFlameAt, _up,
        _night, dt);
  }

  /// Encoge las manos de 1.ª persona para que no entren en el mundo
  /// (`combate.md` §18.27): el suelo (o el agua), una piedra, un tronco,
  /// una pared o un coloso. Sin suelo ni nada a ~1 u de los ojos (en
  /// vuelo) ni se mira.
  double _tuckHands(HandView hands) {
    final world = game.flightWorld;
    final eye = game.cameraPosition;
    final nearGround = _aboveGround(eye) < 1.2;
    // Bajo tierra las paredes no se ven desde el ojo con una esfera grande:
    // ahí se mira punto por punto.
    final nearSolid = (game.cameraBuried?.call() ?? false) ||
        world.obstaclePush(eye, 1.2) != null;
    if (!nearGround && !nearSolid) return hands.tuckAway((_) => false);
    return hands.tuckAway(
      nearSolid ? _handSolid : (_) => false,
      ground: _aboveHand,
    );
  }

  double _aboveGround(vm.Vector3 p) {
    final len = p.length;
    return len - game.flightWorld.surfaceRadius(p / len);
  }

  double _aboveHand(vm.Vector3 p) => _aboveGround(p) - 0.01;

  bool _handSolid(vm.Vector3 p) => game.flightWorld.obstaclePush(p, 0.01) != null;

  double _torchGait = 0, _torchSway = 0;

  /// Luces de verdad de la antorcha y las fogatas (§9.2): hasta 4, las de
  /// mayor intensidad / distancia² a la cámara, con fundido.
  final LocalLightPicker _lightPicker = LocalLightPicker();

  /// Otras luces breves que piden su lugar entre las 4 (la del impacto de
  /// un hechizo, `combate.md` §18.31): se llaman cada cuadro.
  final List<void Function(LocalLightPicker lights)> lightHooks = [];

  /// `WL_LUZ_VIEJA=1`: las luces de antes (4, sin plantas, enjambres ni
  /// criaturas), para comparar fotos y FPS con el mismo exe.
  static final legacyLights = Platform.environment['WL_LUZ_VIEJA'] == '1';

  /// Luces a la vez según la calidad (`lighting.md`, «Luz de verdad»).
  static int lightsFor(QualityMode q) => switch (q) {
        QualityMode.low => LocalLightPicker.defaultLimit,
        QualityMode.medium => 8,
        _ => LocalLightPicker.maxLights,
      };

  /// Qué tan oscuro está donde mira la cámara (0..1): la noche o el techo
  /// de roca de una cueva, lo que sea más.
  double get darkness => math.max(_night, game.cover);

  void _updateLights(double dt) {
    final view = _view;
    if (view == null) return;
    final cam = game.cameraPosition;
    final quality = game.qualityMode.value;
    _lightPicker.limit =
        legacyLights ? LocalLightPicker.defaultLimit : lightsFor(quality);
    // En la cueva, la antorcha y la fogata alumbran como de noche (§9.2).
    final dark = legacyLights ? _night : darkness;
    double byHour(double day, double night) => day + (night - day) * dark;
    final flame = _torchFlameAt;
    if (flame != null) {
      _lightPicker.ask('antorcha')
        ..position.setFrom(flame)
        ..range = FireLook.torchRange
        ..color.setValues(1, 0.62, 0.3)
        ..intensity = byHour(FireLook.torchDay, FireLook.torchNight) *
            FireLook.flicker(_clock * 1.3);
    }
    for (final p in _world.placed.values) {
      if (p.type != Items.fogata) continue;
      if (p.position.distanceToSquared(cam) > 80 * 80) continue;
      _lightPicker.ask(p.id)
        ..position.setFrom(p.position)
        ..position.addScaled(p.up, 0.08)
        ..range = FireLook.fireRange
        ..color.setValues(1, 0.58, 0.26)
        ..intensity = byHour(FireLook.fireDay, FireLook.fireNight) *
            FireLook.flicker(_clock + p.position.x);
    }
    if (!legacyLights) {
      view.glowLights(_lightPicker, GlowPlants.strength(_night), quality);
    }
    for (final h in lightHooks) {
      h(_lightPicker);
    }
    _lightPicker.step(dt, cam);
    view.showLights(_lightPicker.slots);
  }

  /// Pone la antorcha de la mano izquierda en el mundo: la llama (el −Y de
  /// la malla) hacia arriba, apenas inclinada con el paso, y la mano
  /// agarrándola a un cuarto del palo.
  void _uprightTorch(CampView view, TravelerModel t) {
    final g = t.elbows[1].globalTransform;
    final cx = vm.Vector3(g[0], g[1], g[2]),
        cy = vm.Vector3(g[4], g[5], g[6]),
        cz = vm.Vector3(g[8], g[9], g[10]);
    if (cx.length2 < 1e-12 || cy.length2 < 1e-12 || cz.length2 < 1e-12) return;
    final elbowRot = vm.Quaternion.fromRotation(vm.Matrix3.columns(
        cx..normalize(), cy..normalize(), cz..normalize()));
    final want = (_up + _fwd * (0.12 * _torchSway))..normalize();
    final world = vm.Quaternion.fromTwoVectors(vm.Vector3(0, -1, 0), want);
    final local = elbowRot.conjugated() * world;
    view.torchInHand
      ..rotation = local
      // Como gira el nodo (no `rotated`, que gira al revés).
      ..position = vm.Vector3(0, -0.044, 0) +
          rotateLikeNode(local, vm.Vector3(0, 0.02, 0));
  }

  /// Sentado o acostado: piernas y cuerpo (procedural, simple).
  void _restPose(TravelerModel t) {
    final sitting = _sittingAt != null, lying = _lyingOn != null;
    if (!sitting && !lying) return;
    final x = vm.Vector3(1, 0, 0), z = vm.Vector3(0, 0, 1);
    for (var i = 0; i < 2; i++) {
      final side = i == 0 ? -1.0 : 1.0;
      t.hips[i].rotation = vm.Quaternion.axisAngle(z, side * 0.5) *
          vm.Quaternion.axisAngle(x, lying ? -0.2 : -1.45);
      t.knees[i].rotation = vm.Quaternion.axisAngle(x, lying ? 0.3 : 2.3);
      t.shoulders[i].rotation = vm.Quaternion.axisAngle(z, side * 0.3) *
          vm.Quaternion.axisAngle(x, lying ? -0.4 : -1.0);
      t.elbows[i].rotation = vm.Quaternion.axisAngle(x, lying ? -1.6 : -0.6);
    }
    final root = game.traveler.root;
    final m = root.localTransform.clone()
      ..translateByVector3(vm.Vector3(0, -0.075, 0));
    if (lying) m.rotateX(-1.45);
    root.localTransform = m;
  }

  // ── Avisos ─────────────────────────────────────────────────────────

  void _updatePrompt() {
    String? text;
    final t = _target;
    if (_sleepT >= 0) {
      text = null;
    } else if (_lyingOn != null) {
      text = 'E  Levantarte';
    } else if (_sittingAt != null) {
      text = 'E  Levantarte';
    } else if (_placing) {
      text = _seedInHand
          ? (_ghostOk
              ? 'Clic  Plantar ${_inHand!.def.name}'
              : 'No se puede plantar aquí')
          : _ghostOk
              ? 'Clic  Colocar ${_inHand!.def.name}  ·  Rueda  Girar'
              : 'No se puede colocar aquí';
    } else if (t != null) {
      text = _promptFor(t);
    } else {
      // La misma regla que la E (`InteractChoice`).
      text = switch (_choice) {
        // Lo de otro sistema (§5.1).
        InteractChoice.focus => _focus!.label,
        // Lejos no hay aviso (`ui.md` §12, punto 1).
        InteractChoice.approach ||
        InteractChoice.call ||
        InteractChoice.target =>
          null,
      };
    }
    if (_sleepT < 0 && _lyingOn == null && _sittingAt == null && !_placing) {
      text = promptFirst?.call() ?? text;
    }
    // Lo de la casilla elegida va sobre la barra un momento (no aquí).
    if (slotHint.value != null && (!_onFoot || _clock > _slotHintUntil)) {
      slotHint.value = null;
    }
    if (_holdTarget != null && _holdT >= 0 && !_holdDone) {
      final need = _holdTarget!.kind == _TargetKind.placed ? 1.0 : 0.5;
      final dots = '●' * (1 + (_holdT / need * 4).floor().clamp(0, 4));
      text = '${text ?? ''}  $dots';
    }
    // Solo acciones posibles ahora, con su tecla (`ui.md` R11, §12): lo
    // de todos los sistemas pasa por aquí.
    text = NoticeRules.prompt(text);
    if (prompt.value != text) prompt.value = text;
  }

  String _promptFor(_Target t) {
    final axe = _axeInHand;
    switch (t.kind) {
      case _TargetKind.node:
        final n = t.node!;
        return switch (n.kind) {
          NodeKind.tree => axe
              ? 'Clic  Talar  ${_bar(_world.hits[n.id], hitsFor(n))}'
              : 'Necesitas un hacha (Tab: armarla)',
          NodeKind.bush => _world.canShake(n.id, _age)
              ? 'E  Sacudir (${n.hasBerries ? 'bayas y ramas' : 'ramas'})'
                  '${axe ? '  ·  Clic  ${n.isDryBush ? 'Arrancar' : 'Cortar'}' : ''}'
              // Ya sacudido solo se ofrece con el hacha (§5.7.1).
              : 'Clic  ${n.isDryBush ? 'Arrancar' : 'Cortar'} arbusto',
          NodeKind.branch => 'E  Recoger rama',
          NodeKind.pebble =>
            Yields.isFlint(rollOf(n.id, 2)) ? 'E  Recoger pedernal' : 'E  Recoger piedra',
          NodeKind.flint => 'E  Recoger pedernal',
          NodeKind.tallGrass => 'Mantén E  Arrancar hierba',
          NodeKind.rock => _pickInHand
              ? 'Clic  Picar  ${_bar(_world.chipped[n.id], hitsFor(n))}'
              : 'Necesitas un pico',
          NodeKind.glowPlant => 'E  Recoger brote de luz',
        };
      case _TargetKind.stump:
        final st = t.felled!.stumpHits;
        return axe
            ? 'Clic  Sacar tocón  ${_bar(st, ChopTuning.stumpHits)}'
            : 'Tocón';
      case _TargetKind.log:
        final l = t.log!;
        final need = l.short ? ChopTuning.logHits : ChopTuning.splitHits;
        return axe
            ? '${l.short ? 'Clic  Hacer leña' : 'Clic  Partir tronco'}'
                '  ${_bar(l.hits, need)}'
            : 'Tronco';
      case _TargetKind.drop:
        final d = t.drop!;
        return 'E  Recoger ${Items.of(d.item).name}'
            '${d.count > 1 ? ' ×${d.count}' : ''}';
      case _TargetKind.placed:
        return switch (t.placed!.type) {
          // R la fija como reaparición (`recursos.md` §9.4); si ya lo es,
          // no se ofrece.
          Items.fogata =>
            _respawn.isCurrent(t.placed!.id, _world.placed.containsKey)
                ? 'E  Descansar  ·  Mantén E  Desarmar'
                : 'E  Descansar  ·  R  Fijar reaparición  ·  Mantén E  Desarmar',
          Items.lecho => 'E  Acostarte  ·  Mantén E  Desarmar',
          Items.trampa => 'E  Revisar trampa  ·  Mantén E  Desarmar',
          _ => 'Mantén E  Desarmar',
        };
    }
  }

  /// Lo que ya se dijo arriba: no se repite mientras sigas en lo mismo
  /// (`ui.md` §12, punto 4).
  final NoticeLog _said = NoticeLog();

  void _toast(String text) {
    if (!_said.admit(text, _clock)) return;
    _toastList.add((text, _clock));
    if (_toastList.length > 4) _toastList.removeAt(0);
    toasts.value = [for (final t in _toastList) t.$1];
  }

  void _updateToasts() {
    final before = _toastList.length;
    _toastList.removeWhere((t) => _clock - t.$2 > 2.5);
    if (_toastList.length != before) {
      toasts.value = [for (final t in _toastList) t.$1];
    }
  }

  // ── Pedidos y cambios (§10.2) ──────────────────────────────────────

  /// Pide algo al mundo: solo o anfitrión lo decide aquí; el invitado se
  /// lo manda al anfitrión.
  void _request(Map<String, Object?> req) {
    final r = {...req, 'j': _me};
    final s = coop.session;
    if (s == null || s.isHost) {
      final changes = _authority.handle(r, _age);
      _applyAll(changes);
      if (s != null && changes.isNotEmpty) {
        s.sendGame({'k': 'f3cambios', 'c': changes});
      }
    } else {
      s.sendGame({'k': 'f3pedido', 'r': r});
    }
  }

  void _applyAll(List<Map<String, Object?>> changes) {
    for (final c in changes) {
      final s = (c['s'] as num?)?.toInt();
      if (s != null && s <= _world.seq) continue;
      _apply(c);
    }
  }

  void _apply(Map<String, Object?> c) {
    // La piedra que se parte (§5.12): sus lascas, antes de que el cambio
    // las borre.
    ({vm.Vector3 at, List<vm.Vector3> sides})? rock;
    if (c['k'] == 'roca') {
      final n = _trees[(c['n'] as num?)?.toInt()];
      if (n != null) rock = _rockChips(n, _world.chipped[n.id]);
    }
    final gained = _world.apply(c, me: _me);
    if (rock != null) {
      _view?.breakRock((c['n'] as num).toInt(), rock.sides);
      _presenceRev++;
    }
    _worldDirty = true;
    if ((c['k'] == 'colocado' || c['k'] == 'plantado') && c['j'] == _me) {
      inventory.remove(c['o'] as String, 1);
      _invChanged();
      _view?.particles.dust(vecFromJson(c['p']), vecFromJson(c['u']));
    }
    // «¡Cae el árbol!» ya no se dice: se ve (`ui.md` R11, §12).
    if (gained.isEmpty) return;
    _flyGained(c, gained);
    receive(gained);
  }

  /// Lo que tomaste vuela a tu mano (`recursos.md` §5.9): el primer
  /// objeto, desde donde estaba; en 1.ª persona la mano lo agarra.
  void _flyGained(Map<String, Object?> c, Map<String, int> gained) {
    final k = c['k'];
    if (c['j'] != _me || (k != 'tomado' && k != 'recogido' && k != 'bayas')) {
      return;
    }
    final from =
        _pickFrom.remove(k == 'recogido' ? 'i${c['i']}' : 'n${c['n']}');
    if (from == null) return;
    _view?.flyPickup(gained.keys.first, from, _up);
    if (game.firstPersonAmount > 0.5) _hands?.grab();
  }

  /// Suma [items] al inventario con sus avisos y recetas nuevas; lo que no
  /// cabe cae a los pies (lo usa también la fase 9).
  void receive(Map<String, int> items) {
    if (items.isEmpty) return;
    GameSounds.pickup(); // `audio.md` §10.5
    final spill = <String, int>{};
    for (final e in items.entries) {
      final left = inventory.add(e.key, e.value);
      // El «+N» lo avisa la pila de botín (Inventory.onGained, §8.2).
      if (left > 0) spill[e.key] = left;
      for (final r in _crafting.learnFrom(e.key)) {
        _toast('Receta nueva: ${Items.of(r.result).name}');
      }
    }
    _invChanged();
    if (spill.isNotEmpty) {
      _toast('Mochila llena');
      for (final e in spill.entries) {
        _dropAtFeet(e.key, e.value);
      }
    }
  }

  /// Quita [items] del inventario (lo que cobra la fase 9).
  void spend(Map<String, int> items) {
    if (items.isEmpty) return;
    for (final e in items.entries) {
      inventory.remove(e.key, e.value);
    }
    _invChanged();
  }

  /// Un aviso corto abajo (lo usa también la fase 9).
  void say(String text) => _toast(text);

  /// Enseña recetas por su id (premio del Códice, `codice_v2.md` §2).
  /// Avisa las nuevas y devuelve cuántas eran nuevas.
  int learnRecipes(Iterable<String> ids) {
    var n = 0;
    for (final id in ids) {
      final r = Recipes.byId(id);
      if (r == null || !_crafting.known.add(id)) continue;
      _toast('Receta nueva: ${Items.of(r.result).name}');
      n++;
    }
    if (n > 0) _playerDirty = true;
    return n;
  }

  /// Un golpe de trabajo en una estación (`estaciones.md` §3): el mismo
  /// vaivén del hacha, sin pegarle a nada. false si ya estaba golpeando
  /// o no está de pie.
  bool workStroke() {
    if (!_onFoot || !_grounded || _swingT >= 0 || open.value) return false;
    _swingT = 0;
    _swingHit = true;
    _swingLanded = true;
    _swingHitAt = ChopSwing.impactAt;
    _swingTarget = null;
    return true;
  }

  /// Las fogatas y lechos del mundo (fase 9: fundar bases y viajar).
  Iterable<PlacedRecord> get placed => _world.placed.values;

  /// Los objetos sueltos del mundo: la corriente del agua de celdas los
  /// arrastra (`water.md` §12.3).
  Map<int, DropRecord> get drops => _world.drops;

  /// Los troncos y la leña con la pose que se ve (§5.15; para las
  /// pruebas).
  List<
    ({
      int id,
      bool short,
      vm.Vector3 center,
      vm.Vector3 axis,
      double length,
      double radius,
    })
  >
  get logPoses => [
    for (final l in _world.logs.values)
      (
        id: l.id,
        short: l.short,
        center: _logPose(l).$1.clone(),
        axis: _logPose(l).$2.normalized(),
        length: l.length,
        radius: l.radius,
      ),
  ];
  PlacedRecord? placedById(int id) => _world.placed[id];

  /// La fogata donde estás sentado (null: ninguna).
  int? get sittingAt => _sittingAt;

  /// Reloj del mundo (s): el de la tala, igual en toda la sala.
  double get worldAge => _age;

  /// Sin inventario abierto, sin dormir, a pie y en el suelo.
  bool get freeOnFoot => _grounded && !open.value && _sleepT < 0;

  /// Mesa de trabajo a menos de 2 u de [at] (la pone la fase 9,
  /// `construccion.md` §4).
  bool Function(vm.Vector3 at)? workbenchNear;

  /// Si no se puede poner nada en [at] (sobre un titán: lo puesto no
  /// viaja con él, `colosales.md` §11.3; ahí se construye con el martillo).
  bool Function(vm.Vector3 at)? placeBlocked;

  // ── Puertas de la fase 8 (`pesca_y_cocina.md`) ─────────────────────

  /// Cada cuadro, después de lo de la fase 3.
  final List<void Function(double dt)> frameHooks = [];

  /// El nombre de cada gancho en las partes de `--medir` (los que no lo
  /// tienen salen como «recursos:otros»).
  final Map<void Function(double dt), String> frameHookNames = {};

  /// Clic: true si la fase 8 lo usó (caña, platos, dar de comer).
  bool Function(ItemStack? hand)? onUse;

  /// Soltar el clic (cargar el lance).
  void Function()? onUseUp;

  /// Clic derecho: true si lo usó (recoger la línea).
  bool Function()? onCancel;

  /// Golpe del hacha en [at]: true si pegó a un animal (antes que a los
  /// árboles).
  bool Function(vm.Vector3 at)? onSwingImpact;

  /// E corto sobre una pieza que no es fogata ni lecho (la trampa).
  void Function(PlacedRecord p)? onPlacedTap;

  /// E antes que todo lo demás (agarrar un pez buceando).
  bool Function()? onInteractFirst;

  /// Rueda antes que la barra (girar la brocheta, revolver la olla).
  bool Function(double steps)? onWheelFirst;

  /// El aviso de otro sistema que manda sobre el de aquí (la cocina en
  /// la fogata, `pesca_y_cocina.md` §6): null, el de siempre.
  String? Function()? promptFirst;

  /// Halo para ver de noche (un plato).
  bool nightSight = false;

  void useUp() => onUseUp?.call();
  double get nightFactor => _night;

  /// Para las fotos: el grupo de plantas de luz más notorio desde la
  /// cámara (fuerza / distancia²; con o sin luces nuevas), o null.
  vm.Vector3? get nearestGlowLight {
    final cam = game.cameraPosition;
    vm.Vector3? best;
    var score = 0.0;
    for (final c in _view?.glowClusters ?? const <GlowCluster>[]) {
      final p = c.position;
      final k = c.intensity / math.max(p.distanceToSquared(cam), 0.5);
      if (k > score) {
        score = k;
        best = p;
      }
    }
    return best?.clone();
  }

  /// Para las fotos: luces locales encendidas ahora y sus nombres.
  String get localLightsLine => '${_lightPicker.slots.length} luces: ${[
        for (final l in _lightPicker.slots)
          '${l.key.runtimeType}(${l.shownIntensity.toStringAsFixed(2)})'
      ].join(', ')}';
  CampView? get campView => _view;
  ItemStack? get inHand => _inHand;
  bool get groundedOnFoot => _grounded;
  bool get busy => open.value || _sleepT >= 0;

  /// Salió un hechizo: la luz de la mano de la vista se infla
  /// (`combate.md` §18.31).
  void castFlash() => _hands?.castFlash();

  /// Deja [count] de [item] sueltos en el suelo bajo [at] (la flecha que
  /// cae en tierra, `combate.md` §18.30): se recogen como los demás.
  void dropAt(String item, int count, vm.Vector3 at) {
    final d = at.normalized();
    _request({
      'k': 'soltar',
      'o': item,
      'c': count,
      'p': vecJson(d * (game.flightWorld.surfaceRadius(d) + 0.02)),
    });
  }

  /// Deja [loot] suelto donde está el cuerpo [body] de un animal cazado
  /// (`HuntLoot`): apoyado en el suelo de ahí, no en la mochila.
  void dropLoot(Map<String, int> loot, vm.Vector3 body, {int seed = 0}) {
    final items = [
      for (final e in loot.entries)
        if (e.value > 0) e,
    ];
    final spots = HuntLoot.spots(
        body, items.length, game.flightWorld.surfaceRadius,
        seed: seed);
    for (var i = 0; i < items.length; i++) {
      dropAt(items[i].key, items[i].value, spots[i]);
    }
  }

  void _dropAtFeet(String item, int count) {
    final at = _pos + _fwd * 0.2;
    final d = at.normalized();
    _request({
      'k': 'soltar',
      'o': item,
      'c': count,
      'p': vecJson(d * (game.flightWorld.surfaceRadius(d) + 0.02)),
    });
  }

  void _watchSession() {
    final s = coop.session;
    if (identical(s, _sessionSeen)) return;
    _sessionSeen = s;
    _votes.inBed.clear();
    if (s == null) {
      // Se salió de la sala: se sigue con lo que había.
      _gotWorld = false;
      return;
    }
    if (!s.isHost) {
      _gotWorld = false;
      s.sendGame({'k': 'f3hola', 'j': '${s.localId}'});
    }
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !k.startsWith('f3')) return false;
    final s = coop.session;
    if (s == null) return true;
    switch (k) {
      case 'f3pedido':
        if (!s.isHost) return true;
        final r = (d['r'] as Map?)?.cast<String, Object?>();
        if (r == null) return true;
        final changes = _authority.handle({...r, 'j': '$from'}, _age);
        _applyAll(changes);
        if (changes.isNotEmpty) s.sendGame({'k': 'f3cambios', 'c': changes});
      case 'f3cambios':
        if (s.isHost) return true;
        _applyAll([
          for (final c in (d['c'] as List?) ?? const [])
            (c as Map).cast<String, Object?>(),
        ]);
      case 'f3hola':
        if (!s.isHost) return true;
        s.sendGame({
          'k': 'f3mundo',
          'para': '$from',
          'w': {..._world.toJson(_age), ..._extrasJson()},
          'edad': _age,
        });
      case 'f3mundo':
        if (s.isHost || d['para'] != '${s.localId}' || _gotWorld) return true;
        _gotWorld = true;
        _resetWorld();
        final w = (d['w'] as Map?)?.cast<String, Object?>();
        if (w != null) _world.loadJson(w);
        _loadExtras(w);
        _age = (d['edad'] as num?)?.toDouble() ?? _age;
      case 'f3edad':
        if (s.isHost) return true;
        final a = (d['edad'] as num?)?.toDouble();
        if (a != null && (a - _age).abs() > 2) _age = a;
      case 'f3cama':
        _votes.set('${d['j']}', d['on'] == true);
      case 'f3dormir':
        if (s.isHost) return true;
        _startSleep((d['tiempo'] as num).toDouble(),
            (d['delta'] as num).toDouble());
    }
    return true;
  }

  // ── Teclas y botones (los llama la página) ────────────────────────

  void toggleInventory() {
    open.value = !open.value;
    if (open.value) _standUp();
  }

  @override
  void closeInventory() => open.value = false;

  void toggleHud() => hudVisible.value = !hudVisible.value;

  /// Rueda: a pie recorre la barra (o gira lo que se coloca), también
  /// corriendo, saltando o nadando (`primera_persona.md` §3.2). Devuelve
  /// true si la usó.
  bool wheel(double steps) {
    if (!_onFoot || open.value || steps == 0) return false;
    // Cocinando, gira la brocheta o revuelve (`pesca_y_cocina.md` §6.3).
    if (onWheelFirst?.call(steps) ?? false) return true;
    if (_placing) {
      rotatePlacing(steps.sign);
      return true;
    }
    final n = Inventory.hotbarSize;
    select((selected.value + (steps > 0 ? 1 : -1)) % n);
    return true;
  }

  /// Ajusta lo que manda el jugador: con el inventario abierto o
  /// durmiendo, quieto; sentado o acostado, moverse lo levanta.
  FlightInput filterInput(FlightInput i) {
    if (open.value || _sleepT >= 0) return const FlightInput();
    if (_sittingAt != null || _lyingOn != null) {
      final moving = i.pitch.abs() > 0.1 ||
          i.turn.abs() > 0.1 ||
          (i.walk?.length2 ?? 0) > 0.01 ||
          i.action;
      if (!moving) return const FlightInput();
      _standUp();
    }
    return i;
  }

  // ── InventoryUiModel ───────────────────────────────────────────────

  @override
  List<Recipe> get knownRecipes => _crafting.knownRecipes;

  /// Lo pone el mundo: el equipo es del combate.
  ({String? armor, String? trinket}) Function()? wornGear;

  @override
  ({String? armor, String? trinket}) get worn =>
      wornGear?.call() ?? (armor: null, trinket: null);

  /// Luces que alejan a las nocturnas (`combate.md` §9): fogatas a 8 u y
  /// tu antorcha encendida a 5 u.
  List<(vm.Vector3, double)> get creatureLights => [
        for (final p in _world.placed.values)
          if (p.type == Items.fogata) (p.position, 8.0),
        if (_torchOn) (_pos, 5.0),
      ];

  @override
  bool nearCampfire() => _world.placed.values.any(
      (p) => p.type == Items.fogata && p.position.distanceTo(_pos) < 2);

  @override
  bool nearWorkbench() => workbenchNear?.call(_pos) ?? false;

  @override
  void craft(Recipe r) {
    // Lo de estación se encarga en ella (`estaciones.md` §2).
    if (!Crafting.inTab(r)) return;
    final left = Crafting.craft(r, inventory,
        nearCampfire: nearCampfire(), nearWorkbench: nearWorkbench());
    if (left == null) return;
    _toast('+${r.count - left} ${Items.of(r.result).name}');
    for (final x in _crafting.learnFrom(r.result)) {
      _toast('Receta nueva: ${Items.of(x.result).name}');
    }
    if (left > 0) {
      _toast('Mochila llena');
      _dropAtFeet(r.result, left);
    }
    _invChanged();
  }

  @override
  void select(int slot) {
    if (slot < 0 || slot >= Inventory.hotbarSize) return;
    if (selected.value != slot) _placeYaw = 0;
    selected.value = slot;
    _playerDirty = true;
    _showSlotHint();
  }

  /// El nombre de lo elegido y qué hace (la antorcha: cómo prenderla),
  /// sobre la barra por [slotHintSeconds]; a pie solamente.
  void _showSlotHint() {
    final hand = _inHand;
    if (hand == null || !_onFoot) {
      slotHint.value = null;
      return;
    }
    final name = hand.def.name;
    slotHint.value = hand.id == Items.antorcha
        ? _torchOn
              ? '$name  ·  Clic / T: guardar  ·  Clic mirando al pasto: prenderlo'
              : '$name  ·  Clic / T: prender'
        : name;
    _slotHintUntil = _clock + slotHintSeconds;
  }

  @override
  void moveSlot(int from, int to) {
    inventory.move(from, to);
    _invChanged();
  }

  @override
  void splitSlot(int i) {
    inventory.split(i);
    _invChanged();
  }

  @override
  void quickMoveSlot(int i) {
    inventory.quickMove(i);
    _invChanged();
  }

  @override
  void dropSlot(int i) {
    final s = inventory.takeSlot(i);
    if (s == null) return;
    _invChanged();
    _dropAtFeet(s.id, s.count);
  }

  @override
  /// Ordena la mochila sin la barra (`inventario.md` §3).
  @override
  void sortBag([StorageSort key = StorageSort.type]) {
    StorageQuery.sort(inventory, key, from: Inventory.hotbarSize);
    _invChanged();
  }
}

/// Una herramienta que se blande con el tajo de la tala (`picar.md` §6):
/// su malla en la mano del viajero (3.ª persona, colgada del codo), su
/// malla en la vista (1.ª persona) y qué pasa al pegar.
class SwingTool {
  SwingTool({
    required this.inHand,
    required this.firstPerson,
    required this.impact,
    this.overhead = true,
    this.speed = 1,
  });

  /// En la mano del modelo (lo cuelga quien la registra).
  final Node inHand;

  /// En la mano de la vista (`HandView.rightItem`).
  final Node firstPerson;

  /// En el instante del golpe: desde [eye] mirando a [look] (unitario).
  /// Devuelve si pegó (rebote, sacudida).
  final bool Function(vm.Vector3 eye, vm.Vector3 look) impact;

  /// De arriba abajo (pico) en vez de horizontal (hacha).
  final bool overhead;

  /// Cuánto más rápido va el tajo (el pico, ~1,8: `picar.md` §7).
  final double speed;
}
