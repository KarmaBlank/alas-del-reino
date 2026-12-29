import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:flutter_scene/scene.dart'
    show Mesh, MeshGeometry, Node, PhysicallyBasedMaterial, ShadowCastingMode;
import 'package:vector_math/vector_math.dart' as vm;

import '../../creatures/domain/companion.dart';
import '../../../app/render_layers.dart';
import '../../camp/domain/night.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../coop/domain/world_owner.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../creatures/data/creature_world_adapter.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_state.dart';
import '../../interaction/domain/interact_target.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';
import '../../loop/data/home_shrine.dart';
import '../../loop/data/progress_store.dart';
import '../../mount/data/mesh_arrays.dart' as mount;
import '../../mount/domain/mount_stamina.dart';
import '../../scenery/data/mesh_arrays.dart';
import '../../scenery/domain/scenery_obstacles.dart';
import '../../player/domain/traveler_body.dart';
import '../../loop/domain/shrine_field.dart';
import '../../sky/domain/day_cycle.dart';
import '../../weather/domain/wind_field.dart';
import '../../world/presentation/world_game.dart';
import '../../../core/session/test_mode.dart';
import '../data/building_store.dart';
import '../data/fuse_swap.dart';
import '../data/obra_fuse_worker.dart';
import '../data/obra_laps.dart';
import '../data/obra_mesh.dart';
import '../data/obra_probe.dart';
import '../domain/town_houses.dart';
import '../data/plan_meshes.dart';
import '../data/piece_records.dart';
import '../domain/base_grid.dart';
import '../domain/blueprints.dart';
import '../domain/build_drag.dart';
import '../domain/build_fire.dart';
import '../domain/wall_joints.dart';
import '../domain/build_authority.dart';
import '../domain/build_grid.dart';
import '../domain/build_support.dart';
import '../domain/build_materials.dart';
import '../domain/build_state.dart';
import '../../creatures/domain/gear.dart';
import '../domain/pieces.dart';
import '../domain/pillar_depth.dart';
import '../domain/plants.dart';
import '../domain/stable_help.dart';
import '../../raft/domain/raft_rules.dart';
import '../domain/travel.dart';
import '../domain/walk_surfaces.dart';
import '../domain/wall_holes.dart';
import '../../storage/domain/storage_category.dart';
import '../../storage/presentation/chest_storage.dart';
import 'building_view.dart';
import 'stable_helpers.dart';
import '../../../core/session/paused_features.dart';
import '../../../core/input/held_keys.dart';
import '../../../core/perf/mem_log.dart';

part 'build_hammer.dart';
part 'obra_probe_run.dart';
part 'town_probe_run.dart';

/// Qué panel de la fase 9 está abierto.
enum BuildPanel {
  chest,
  travel,
  gear,
  bags,

  /// El panel de una estación (`estaciones.md` §4).
  station,
}

/// Una pieza mostrada: su registro, en qué capa y desde cuándo.
class _Shown {
  _Shown(this.base, this.piece, this.born);
  final int base;
  PieceRecord piece;
  final double born;

  /// Animación de entrada (0..1) o de salida (−1: no se va).
  double grow = 1, dying = -1;
  bool shadow = false;
  double plantGrowth = -1;
  bool lit = false;

  /// El giro de la flecha de la veleta (`construccion.md` §5.4).
  double vane = 0;
}

/// La fase 9 en el juego (`construccion.md`): bases, modo construcción con
/// cámara libre, deshacer de la sala, cofres, macetas, establo con
/// compañeras que ayudan, viaje rápido y equipo del ave. Se engancha como
/// la fase 3 (`onBuildFrame`) y usa su inventario.
class BuildingController implements ChestHost {
  BuildingController(this.game, this.coop, this.camp, this.creatures,
      {BuildingStore? store})
      : _store = store ?? BuildingStore() {
    live = this;
    // Lo que crece al jugar (`rendimiento.md` §9).
    MemLog.size('bases', () => _state.bases.length);
    MemLog.size('piezas', () => _state.pieces.length);
    game.onBuildFrame = _frame;
    final previousSpawn = game.spawnSpot;
    game.spawnSpot = () => _travelTo ?? previousSpawn?.call();
    camp.workbenchNear = _workbenchNear;
    Crafting.nearStation = _stationNear;
    _hookHammer();
    // Se incuba junto a una fogata (`criaturas.md` §16.5).
    creatures.campfires = () => [
          for (final p in camp.placed)
            if (p.type == Items.fogata) (p.id, p.position),
        ];
    _owner = WorldOwner(coop.gate, () {
      if (_worldDirty) _saveWorld();
    });
    final previous = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) previous?.call(from, data);
    };
    _loadPlayer();
    unawaited(BuildingView.create(game.scene).then((v) {
      if (_disposed) {
        v.dispose();
        return;
      }
      _view = v;
      game.shareSceneryLook(v.material);
      _shownRev = _shownLayout = -1;
    }));
  }

  /// El borde de las bases y el aviso al cruzarlo (§4.1).

  final WorldGame game;
  final CoopController coop;
  final CampController camp;
  final CreatureController creatures;
  final BuildingStore _store;
  static const _cycle = DayCycle();

  // ── Lo que mira la UI ──────────────────────────────────────────────

  /// Modo construcción (B).
  final ValueNotifier<bool> active = ValueNotifier(false);

  /// Sube cuando hay que rearmar la barra o un panel.
  final ValueNotifier<int> revision = ValueNotifier(0);

  /// Aviso de la tecla E (o del modo construcción) abajo.
  final ValueNotifier<String?> hint = ValueNotifier(null);

  /// Panel abierto (cofre, viaje, ave, alforjas).
  final ValueNotifier<BuildPanel?> panel = ValueNotifier(null);

  /// 0..1: negro del viaje rápido.
  final ValueNotifier<double> fade = ValueNotifier(0);

  /// Pieza elegida (índice en [Pieces.all]).
  final ValueNotifier<int> selected = ValueNotifier(0);

  static const pageSize = 9;

  // ── Estado ─────────────────────────────────────────────────────────

  BuildState _state = BuildState();
  late BuildAuthority _authority = _newAuthority();
  int? _seed;
  BuildingView? _view;
  StableWalkers? _walkers;
  bool _disposed = false;
  bool _worldDirty = false, _playerDirty = false;
  double _clock = 0, _worldSaveAt = 0;
  Object? _sessionSeen;
  bool _gotWorld = false;

  final Gear gear = Gear();

  /// En qué base está tu establo, por semilla.
  final Map<int, int> _stableBase = {};

  /// Hasta qué hora del mundo ya se contaron las ayudas.
  double _helpedUntil = -1;

  @override
  BuildState get state => _state;
  @override
  Inventory get inventory => camp.inventory;

  String get _me => '${coop.session?.localId ?? 0}';
  bool get _authorityHere => coop.session == null || coop.session!.isHost;
  double get _age => camp.worldAge;

  /// La autoridad de la obra. Engancha también el terreno de cada obra
  /// al estado nuevo, para el apoyo (`construccion_v3.md` §4).
  BuildAuthority _newAuthority() {
    _state.supportGround = (id) {
      final f = _state.bases[id]?.frame;
      return f == null
          ? (x, z) => -1e9
          : (x, z) => ObraLaps.time('apoyo (terreno)',
              () => _hammer._groundH(f, x, z));
    };
    return BuildAuthority(_state);
  }

  // ── Guardado ───────────────────────────────────────────────────────

  void _loadPlayer() {
    final d = _store.loadPlayer();
    if (d == null) return;
    gear.loadJson(d['equipo']);
    final s = d['establos'];
    if (s is Map) {
      for (final e in s.entries) {
        final k = int.tryParse('${e.key}'), v = e.value;
        if (k != null && v is num) _stableBase[k] = v.toInt();
      }
    }
    // Planos propios (`construccion.md` §9.3): son del jugador.
    for (final p in (d['planos'] as List?) ?? const []) {
      final bp = Blueprint.fromJson(p);
      if (bp != null && myPlans.length < maxPlans) myPlans.add(bp);
    }
  }

  void _savePlayer() {
    _playerDirty = false;
    _store.savePlayer({
      'equipo': gear.toJson(),
      'establos': {for (final e in _stableBase.entries) '${e.key}': e.value},
      'planos': [for (final p in myPlans) p.toJson()],
    });
  }

  /// Si este mundo es del jugador (`coop.md` §9).
  late final WorldOwner _owner;

  void _saveWorld() {
    _worldDirty = false;
    final seed = _seed;
    if (seed == null || !_authorityHere || !_owner.mine) return;
    _store.saveWorld(seed, _state.toJson());
  }

  void _loadPlanet(int seed) {
    if (_seed != null && _worldDirty) _saveWorld();
    _seed = seed;
    _owner.loaded(seed);
    _resetState();
    final d = _store.loadWorld(seed);
    if (d != null && _owner.mine && coop.session == null) _state.loadJson(d);
    _walkers?.dispose();
    _walkers = StableWalkers(game.scene, FlightCreatureWorld(game.flightWorld))
      ..workPoint = ((c) => helperWorkPoint?.call(c))
      ..onWork = ((c, at) => helperOnWork?.call(c, at));
    _helpedUntil = -1;
  }

  double _vanesAt = 0;

  /// Las veletas cercanas siguen el viento y se mecen con las ráfagas
  /// (§5.4), 5 veces por segundo y a menos de 60 u.
  void _updateVanes(double dt) {
    final v = _view;
    if (v == null || _clock - _vanesAt < 0.2) return;
    _vanesAt = _clock;
    final cam = game.cameraPosition;
    for (final s in _alive) {
      if (s.piece.type != Pieces.veletaCobre || s.dying >= 0) continue;
      final b = _state.bases[s.base];
      if (b == null || b.center.distanceTo(cam) > 60 + _state.radiusOf(b.id)) {
        continue;
      }
      if ((_vaneAngle(b, s) - s.vane).abs() > 0.01) _put(v, s);
    }
  }

  /// A dónde mira la flecha de la veleta [s]: de donde viene el viento,
  /// con un vaivén que crece con la ráfaga.
  double _vaneAngle(BuildBase b, _Shown s) {
    final at = b.frame.toWorld(s.piece.x, s.piece.z, s.piece.h);
    final gust = game.weather?.windGustAt(at, _clock) ?? 0;
    final sway = (0.08 + 0.35 * gust.clamp(0.0, 1.0)) *
        math.sin(_clock * 2.3 + s.piece.id);
    return PieceRecords.vaneAngle(b, s.piece, WindField.direction,
        sway: sway);
  }

  void _resetState() {
    _clearView();
    _state = BuildState();
    // Los andamios del otro mundo se rearman aunque coincidan.
    _scaffoldSeen
      ..clear()
      ..[-1] = 0;
    _scaffoldShown.updateAll((_, _) => -1);
    _authority = _newAuthority();
    _shownRev = _shownLayout = -1;
    revision.value++;
  }

  void dispose() {
    _disposed = true;
    if (_worldDirty) _saveWorld();
    _owner.dispose();
    if (_playerDirty) _savePlayer();
    _clearView();
    _view?.dispose();
    _walkers?.dispose();
    game
      ..onBuildFrame = null
      ..followOverride(null, null, 0);
    camp.workbenchNear = null;
    if (Crafting.nearStation == _stationNear) Crafting.nearStation = null;
    if (identical(live, this)) live = null;
    camp.swingTools.remove(BuildMaterials.martillo);
    _hammerNode?.parent?.remove(_hammerNode!);
    game.flightWorld.floors.remove(_floorKey);
    game.rainRoofs.remove(_rainKey);
    for (final n in [active, revision, hint, panel, fade, selected, catalog]) {
      n.dispose();
    }
  }

  // ── El cuadro ──────────────────────────────────────────────────────

  final vm.Vector3 _pos = vm.Vector3.zero();
  vm.Vector3 _up = vm.Vector3(0, 1, 0);
  double _pickT = 0;

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _loadPlanet(seed);
    _clock += dt;
    // Lo que el equipo del ave cambia de su estamina (§4.2).
    final fx = gear.effects;
    game.birdStaminaGear = StaminaGear(
        max: fx.maxStamina, cost: fx.sprintCost, regen: fx.staminaRegen);
    game.birdGlideScale = fx.glideSink;
    _watchSession();
    final rider = game.localState.rider;
    _pos.setFrom(rider.position);
    _up = rider.up;

    _watchFire(dt);
    _updateFreeCam(dt);
    if (probe) {
      (_probeRun ??= _ObraProbeRun(this)).tick(dt);
      _probeRun!.camera();
    }
    // El martillo apunta cada cuadro (`construccion.md` §2); sin él, lo
    // que se usa con E, a 30 Hz.
    _hammer.frame(dt);
    if (!_hammer.live) {
      _pickT -= dt;
      if (_pickT <= 0) {
        _pickT = 1 / 30;
        _aimUse();
      }
    } else if (catalog.value && !_hammer.inHand && !active.value) {
      catalog.value = false;
    }
    _updateFloors(dt);
    _updateRainRoof();
    _updateTravel(dt);
    _updateHelp();
    ObraLaps.time('obras', () => _syncView(dt));
    _syncScaffolds();
    _updateGear();
    _walkers?.update(
        dt, creatures.party.stable, _stablePosition(), game.cameraPosition);
    _view?.update(dt, game.cameraPosition);
    _updateVanes(dt);

    if (_worldDirty && _clock - _worldSaveAt > 20) {
      _worldSaveAt = _clock;
      _saveWorld();
    }
    if (_playerDirty) _savePlayer();
    for (final f in afterFrame.toList()) {
      f(dt);
    }
  }

  /// Otros sistemas de la base que corren tras su cuadro (las estaciones,
  /// `estaciones.md`).
  final List<void Function(double dt)> afterFrame = [];

  /// Otro sistema tocó los cofres (las colas de las estaciones): rearmar
  /// la vista y guardar el mundo de la obra.
  void chestsChanged() {
    _worldDirty = true;
    revision.value++;
  }

  /// `--foto-estaciones` (`estaciones.md` §6): jugando solo, funda una
  /// base al pie del viajero y pone las piezas [items] (tipo, x, z, giro)
  /// sobre el suelo, sin pagar. Devuelve la base, o null.
  /// Con [onWater], sobre el agua, como apunta el martillo.
  int? placeForPhoto(List<(String, double, double, double)> items,
      {bool onWater = false}) {
    if (coop.session != null) return null;
    final w = game.flightWorld;
    final dir = _pos.normalized();
    double foot(vm.Vector3 d) =>
        onWater ? w.surfaceRadius(d) : w.floorRadius(d);
    final center = dir * foot(dir);
    var seq = _state.seq;
    final base = _state.nextId;
    final changes = <Map<String, Object?>>[
      {
        'k': 'fundada',
        'b': base,
        'c': buildVecJson(center),
        'u': buildVecJson(dir),
        'nombre': 'Taller de prueba',
        's': ++seq,
      },
    ];
    final frame = BuildBase(base, center, dir, '').frame;
    var id = base + 1;
    for (final (type, x, z, yaw) in items) {
      final at = frame.toWorld(x, z);
      final d = at.normalized();
      changes.add({
        'k': 'construida',
        'i': id++,
        'b': base,
        'o': type,
        'x': x,
        'z': z,
        'h': (d * foot(d) - center).dot(dir),
        'g': yaw,
        'l': true,
        's': ++seq,
      });
    }
    _applyAll(changes);
    return base;
  }

  // ── Tomas para las redes (`trailer.md` §6.2.1) ─────────────────────

  /// Proyecta [bp] delante de [from] mirando hacia [ahead] y, con [build],
  /// lo construye entero. null si se pudo; si no, por qué.
  String? shotPlan(Blueprint bp, vm.Vector3 from, vm.Vector3 ahead,
      {required bool build, bool front = false}) {
    // Con [front], el giro que deja la puerta hacia quien mira.
    final f = BaseFrame(from, from.normalized());
    final e = ahead.dot(f.east), n = ahead.dot(f.north);
    _hammer
      ..hideGhost = true
      ..shotTurn = !front
          ? 0
          : n.abs() >= e.abs()
              ? (n > 0 ? 2 : 0)
              : (e > 0 ? 1 : 3);
    var why = _hammer.buildPlanAhead(bp,
        search: true, from: from, ahead: ahead, build: false);
    // La búsqueda pudo girar el rumbo: si la puerta quedó atrás, al revés.
    final all = shotPending();
    final door = all.where((p) => p.type.startsWith('marco_puerta'));
    if (front && why == null && door.isNotEmpty) {
      final mid = all.fold(vm.Vector3.zero(), (s, p) => s + p.at) /
          all.length.toDouble();
      if (door.first.at.distanceTo(from) > mid.distanceTo(from)) {
        _request({'k': 'quitar_andamio', 'i': _hammer.testScaffold});
        _hammer.shotTurn = (_hammer.shotTurn + 2) % 4;
        why = _hammer.buildPlanAhead(bp,
            search: true, from: from, ahead: ahead, build: false);
      }
    }
    _hammer.shotTurn = 0;
    final sc = _state.scaffolds[_hammer.testScaffold];
    if (why == null && build && sc != null) _hammer.buildAll(only: sc);
    return why;
  }

  /// Los ejes de la obra de la toma (sus lados van a lo largo de ellos).
  (vm.Vector3, vm.Vector3)? shotAxes() {
    final f = _state.bases[_hammer.testBase]?.frame;
    return f == null ? null : (f.east.clone(), f.north.clone());
  }

  /// Lo que falta del andamio de la toma, con su lugar en el mundo.
  List<({int index, String type, double h, vm.Vector3 at})> shotPending() {
    final sc = _state.scaffolds[_hammer.testScaffold];
    final f = _state.bases[sc?.base]?.frame;
    if (sc == null || f == null) return [];
    return [
      for (final e in sc.pending.entries)
        (
          index: e.key,
          type: e.value.type,
          h: e.value.h,
          at: f.toWorld(e.value.x, e.value.z, e.value.h),
        ),
    ];
  }

  /// El medio de la obra de la toma.
  vm.Vector3? shotCenter() {
    final b = _state.bases[_hammer.testBase];
    if (b == null) return null;
    final all = _state.piecesOf(b.id).toList();
    if (all.isEmpty) return null;
    return all.fold(vm.Vector3.zero(),
            (s, p) => s + b.frame.toWorld(p.x, p.z, p.h)) /
        all.length.toDouble();
  }

  /// Construye la pieza [index] del andamio, como el clic del martillo.
  void shotBuild(int index) => _hammer.buildIndex(index);

  // ── Prueba de obra (§7.2) ──────────────────────────────────────────

  /// `--prueba-obra`: arma la obra de prueba, la recorre y saca las vistas.
  static bool probe = false;

  /// `--prueba-casas <carpeta>`: en vez de la obra de prueba, arma las
  /// casas de [TownHouses] y las fotografía (`aldeas_y_liga.md` §17.6).
  static bool townProbe = false;

  /// Carpeta de `prueba_obra.txt` y de las vistas (null: donde se abrió).
  static String? probeDir;
  _ObraProbeRun? _probeRun;

  /// `--prueba-aplanar` (`picar.md` §12): funda una base en [at] con un
  /// andamio de una cerca, que se quita enseguida. El id de la base, o
  /// null si no se pudo.
  int? foundProbeBase(vm.Vector3 at) {
    final before = _state.scaffolds.keys.toSet();
    _request({
      'k': 'proyectar',
      'fb': {'c': buildVecJson(at), 'u': buildVecJson(at.normalized())},
      'nombre': 'Prueba',
      'p': [
        [Pieces.cerca, 6.3, 0.0, 0.0, 0.0],
      ],
    });
    for (final e in _state.scaffolds.entries) {
      if (before.contains(e.key)) continue;
      _request({'k': 'quitar_andamio', 'i': e.key});
      return e.value.base;
    }
    return null;
  }

  /// Mayús+F12 en `--prueba`: la obra de prueba delante (un suelo, una
  /// escalera a un piso alto, una pared con puerta y una cerca). false si
  /// no es `--prueba`.
  bool testYard() {
    if (!TestMode.on) return false;
    if (game.localState.mounted) {
      camp.say('Shift+F12 es a pie: baja de la montura');
      return true;
    }
    final why = _hammer.buildTestYard();
    if (why != null) camp.say('Obra de prueba: $why');
    return true;
  }

  // ── Modo construcción y cámara libre (§5) ─────────────────────────

  double _freeAmount = 0;
  final vm.Vector3 _camEye = vm.Vector3.zero();
  double _camYaw = 0, _camPitch = -0.4;
  int? _activeBase;

  BuildBase? get activeBase =>
      _activeBase == null ? null : _state.bases[_activeBase];

  /// B: entra o sale de la vista de obra (cámara libre, §2). Pide una
  /// fogata a menos de 40 u (`construccion_v3.md` §7.1); la primera pieza
  /// sigue fundando la obra (§4).
  void toggleBuild() {
    if (active.value) {
      active.value = false;
      _fireAt = null;
      _hammer.release();
      _view?.showGhost(null, null, false);
      hint.value = null;
      return;
    }
    if (!camp.freeOnFoot || game.localState.mounted) {
      camp.say('Construye a pie');
      return;
    }
    final fire = fireNear;
    if (fire == null) {
      camp.say(BuildFire.warning);
      return;
    }
    _fireAt = fire.clone();
    _activeBase = _state.baseAt(_pos, extra: 2)?.id;
    // La cámara libre arranca donde está la de seguir, mirando igual.
    _camEye.setFrom(game.cameraPosition);
    final f = _cameraForward();
    final frame = _frameHere();
    final local = vm.Vector3(f.dot(frame.east), f.dot(frame.up), f.dot(frame.north));
    _camYaw = math.atan2(local.z, local.x);
    _camPitch = math.asin(local.y.clamp(-1.0, 1.0)).clamp(-1.4, 1.4);
    _clampCam();
    active.value = true;
    revision.value++;
  }

  // ── El modo obra completo, cerca de una fogata (§7.1) ──────────────

  /// La fogata con la que se entró a B: la cámara libre no sale de su
  /// esfera.
  vm.Vector3? _fireAt;
  double _fireCheckT = 0;

  /// Las fogatas puestas en el mundo (de cualquier jugador).
  Iterable<vm.Vector3> get _fires => [
        for (final p in camp.placed)
          if (p.type == Items.fogata) p.position,
      ];

  /// La fogata más cercana a menos de 40 u del viajero (null: no hay
  /// modo obra completo aquí).
  vm.Vector3? get fireNear => BuildFire.nearest(_fires, _pos);

  /// true (y el aviso) si las teclas del modo obra no valen aquí.
  bool _needFire() {
    if (fireNear != null) return false;
    camp.say(BuildFire.warning);
    return true;
  }

  /// Salir del radio o quitar la fogata: fuera B, V, la selección y lo
  /// copiado o movido en la mano. 4 veces por segundo.
  void _watchFire(double dt) {
    _fireCheckT -= dt;
    if (_fireCheckT > 0) return;
    _fireCheckT = 0.25;
    final h = _hammer;
    final pasted = h.plan != null && identical(h.plan, h.clipboard);
    if (!active.value && !h.selecting && h.selected.isEmpty && !pasted) {
      return;
    }
    if (fireNear != null) return;
    if (active.value) toggleBuild();
    if (h.selecting) {
      h.selecting = false;
      h.plan = null;
    }
    h.clearSelection();
    if (pasted) h.plan = null;
    camp.say(BuildFire.warning);
    revision.value++;
  }

  BaseFrame _frameHere() =>
      activeBase?.frame ?? BaseFrame(_pos.clone(), _pos.normalized());

  vm.Vector3 _cameraForward() {
    final m = game.cameraNode.globalTransform;
    return vm.Vector3(m[8], m[9], m[10])..normalize();
  }

  vm.Vector3 get _freeView {
    final f = _frameHere();
    return (f.east * (math.cos(_camYaw) * math.cos(_camPitch)) +
            f.north * (math.sin(_camYaw) * math.cos(_camPitch)) +
            f.up * math.sin(_camPitch))
        .normalized();
  }

  /// Mouse o stick derecho, construyendo.
  void look(double dx, double dy) {
    _camYaw -= dx * 0.0022;
    _camPitch = (_camPitch - dy * 0.0022).clamp(-1.45, 1.45);
  }

  /// Rueda: en la vista de obra acerca o aleja; con el martillo, gira.
  void wheel(double steps) {
    if (!active.value) {
      if (steps != 0) _hammer.turn(steps > 0 ? 1 : -1);
      return;
    }
    _camEye.add(_freeView * (-steps * 0.6));
    _clampCam();
  }

  void _updateFreeCam(double dt) {
    final target = active.value ? 1.0 : 0.0;
    // Hacia el objetivo sin pasarse: con `target > amount ? +dt : -dt`,
    // ya en 1 bajaba a ~0,96 y volvía cada cuadro, y la cámara libre
    // temblaba entre su ojo y el del jugador (hasta 40 u de distancia).
    final stepAmt = dt / 0.4;
    _freeAmount = target > _freeAmount
        ? math.min(target, _freeAmount + stepAmt)
        : math.max(target, _freeAmount - stepAmt);
    if (_freeAmount <= 0) {
      game.followOverride(null, null, 0);
      return;
    }
    if (active.value) {
      final keys = HeldKeys.pressed;
      bool down(LogicalKeyboardKey k) => keys.contains(k);
      final f = _frameHere();
      final view = _freeView;
      final flat = (view - f.up * view.dot(f.up));
      final fwd = flat.length2 > 1e-8 ? flat.normalized() : f.north;
      // El marco es (este, arriba, norte) con norte = este × arriba: la
      // derecha de lo que se mira es arriba × adelante (con adelante ×
      // arriba, A y D iban al revés).
      final right = f.up.cross(fwd)..normalize();
      final move = vm.Vector3.zero();
      if (down(LogicalKeyboardKey.keyW)) move.add(fwd);
      if (down(LogicalKeyboardKey.keyS)) move.sub(fwd);
      if (down(LogicalKeyboardKey.keyD)) move.add(right);
      if (down(LogicalKeyboardKey.keyA)) move.sub(right);
      // Espacio sube; Ctrl o C bajan; Mayús más rápido (pedido del
      // dueño, 2026-12-18; `construccion_v3.md` §7).
      if (down(LogicalKeyboardKey.space)) move.add(f.up);
      if (down(LogicalKeyboardKey.controlLeft) ||
          down(LogicalKeyboardKey.controlRight) ||
          down(LogicalKeyboardKey.keyC)) {
        move.sub(f.up);
      }
      final fast = down(LogicalKeyboardKey.shiftLeft) ||
          down(LogicalKeyboardKey.shiftRight);
      if (move.length2 > 0) {
        _camEye.add(move.normalized() * ((fast ? 6.0 : 3.0) * dt));
        _clampCam();
      }
    }
    game.followOverride(_camEye, _freeView, _freeAmount);
  }

  void _clampCam() {
    final f = _frameHere();
    final b = activeBase;
    // Cámara libre de la obra (`construccion_v3.md` §7): se vuela
    // alrededor y por encima (hasta 40 u) para elegir desde arriba.
    final reach = (b == null ? 6.0 : _state.radiusOf(b.id)) + 24;
    final l = f.toLocal(_camEye);
    var x = l.x, z = l.z;
    final r = math.sqrt(x * x + z * z);
    if (r > reach) {
      x *= reach / r;
      z *= reach / r;
    }
    var h = l.h.clamp(-20.0, 40.0);
    // Y dentro de la esfera de la fogata (§7.1).
    final fire = _fireAt;
    if (fire != null) {
      final inside = f.toLocal(BuildFire.clampToSphere(fire, f.toWorld(x, z, h)));
      x = inside.x;
      z = inside.z;
      h = inside.h;
    }
    final p = f.toWorld(x, z, h);
    final d = p.normalized();
    final ground = game.flightWorld.surfaceRadius(d) + 0.2;
    if (p.length < ground) h += ground - p.length;
    _camEye.setFrom(f.toWorld(x, z, h));
  }

  /// Lo que deja el jugador quieto mientras se construye.
  FlightInput filterInput(FlightInput i) {
    final out = active.value || panel.value != null || catalog.value
        ? const FlightInput()
        : i;
    _lastInput = out;
    return out;
  }

  FlightInput _lastInput = const FlightInput();

  // ── Apuntar y colocar ──────────────────────────────────────────────

  late final _Hammer _hammer = _Hammer(this);

  /// El catálogo de piezas (Q con el martillo, C en la vista de obra).
  final ValueNotifier<bool> catalog = ValueNotifier(false);

  PieceDef get selectedPiece => Pieces.all[selected.value];

  /// Con el martillo o en la vista de obra: los clics son de la obra.
  bool get building => _hammer.live;

  /// Grilla sí / no (para la UI).
  bool get gridOn => _hammer.grid;

  void selectSlot(int i) {
    final page = selected.value ~/ pageSize;
    final k = page * pageSize + i;
    if (k < Pieces.all.length) select(k);
  }

  /// Elige la pieza [index] de [Pieces.all] (catálogo).
  void select(int index) {
    if (index < 0 || index >= Pieces.all.length) return;
    // El altar de carreras, en pausa (dueño 2026-12-11).
    if (Paused.races && Pieces.all[index].id == Pieces.altar) return;
    if (!Pieces.placeable(Pieces.all[index].id)) return;
    selected.value = index;
    _hammer.rotate = 0;
    _hammer.plan = null;
    revision.value++;
  }

  // ── Planos (§9) ────────────────────────────────────────────────────

  /// Los planos propios del jugador (§9.3), hasta [maxPlans].
  final List<Blueprint> myPlans = [];
  static const maxPlans = 40;

  /// El plano elegido (null: una pieza).
  Blueprint? get plan => _hammer.plan;

  /// Elige un plano del catálogo: el martillo muestra su fantasma.
  void selectPlan(Blueprint b) {
    _hammer
      ..plan = b
      ..planTurn = 0;
    revision.value++;
  }

  /// Lo que falta de [cost] (inventario y cofres de [base], o de la obra
  /// donde estás): §9.2.
  Map<String, int> missingFor(Map<String, int> cost, {int? base}) =>
      _state.missing(cost, inventory, base ?? _state.baseAt(_pos)?.id);

  /// «Faltan: 12 tabla, 4 sillar» o «Tienes todo».
  String missingText(Map<String, int> cost, [int? base]) {
    final m = missingFor(cost, base: base);
    if (m.isEmpty) return 'Tienes todo';
    return 'Faltan: ${[
      for (final e in m.entries)
        '${e.value} ${Items.of(e.key).name.toLowerCase()}',
    ].join(', ')}';
  }

  void addPlan(Blueprint b) {
    if (myPlans.length >= maxPlans) {
      camp.say('Ya tienes $maxPlans planos: borra uno');
      return;
    }
    myPlans.add(b);
    _playerDirty = true;
    camp.say('Guardaste ${b.name} (${b.pieces.length} piezas)');
    revision.value++;
  }

  void removePlan(Blueprint b) {
    if (myPlans.remove(b)) {
      _playerDirty = true;
      revision.value++;
    }
  }

  final Map<(int, int), int> _scaffoldShown = {};
  final Map<int, int> _scaffoldSeen = {};

  /// Los andamios como mallas unidas azules (se rearman al cambiar).
  void _syncScaffolds() {
    final v = _view;
    if (v == null) return;
    final all = _state.scaffolds;
    if (all.length == _scaffoldSeen.length &&
        all.values.every((s) => _scaffoldSeen[s.id] == s.pending.length)) {
      return;
    }
    _scaffoldSeen
      ..clear()
      ..addAll({
        for (final s in all.values)
          if (_state.bases.containsKey(s.base)) s.id: s.pending.length,
      });
    // Por grupos de piezas: subir una rehace su grupo, no el andamio
    // entero (`obras_grandes.md` §6: una torre tiene casi 300 pendientes).
    final want = <(int, int), int>{};
    for (final sc in _state.scaffolds.values) {
      if (!_state.bases.containsKey(sc.base)) continue;
      for (final i in sc.pending.keys) {
        final k = (sc.id, i ~/ _scaffoldGroup);
        want[k] = (want[k] ?? 0) + 1;
      }
    }
    for (final k in _scaffoldShown.keys.toList()) {
      if (want.containsKey(k)) continue;
      _scaffoldShown.remove(k);
      v.setPlanMesh(('andamio', k), null);
    }
    for (final MapEntry(key: k, value: n) in want.entries) {
      if (_scaffoldShown[k] == n) continue;
      final sc = _state.scaffolds[k.$1]!;
      final b = _state.bases[sc.base]!;
      _scaffoldShown[k] = n;
      v.setPlanMesh(
        ('andamio', k),
        PlanMeshes.merge([
          for (final MapEntry(key: i, value: p) in sc.pending.entries)
            if (i ~/ _scaffoldGroup == k.$2)
              (p.type, PieceRecords.matrix(b, _Hammer._planRecord(b.id, p))),
        ]),
      );
    }
  }

  static const _scaffoldGroup = 32;

  void nextPage() {
    final pages = (Pieces.all.length / pageSize).ceil();
    final page = (selected.value ~/ pageSize + 1) % pages;
    selected.value = page * pageSize;
    revision.value++;
  }

  void cyclePiece(int dir) {
    final n = Pieces.all.length;
    selected.value = (selected.value + dir + n) % n;
    revision.value++;
  }

  void rotate(int dir) => _hammer.turn(dir);

  void toggleCatalog() {
    catalog.value = !catalog.value;
    revision.value++;
  }

  /// Clic izquierdo: coloca (mantenido, pinta).
  void primary() => _hammer.primary();

  /// Soltar el clic.
  void release() {
    _hammer.selectRelease();
    _hammer.release();
    _hammer.holeRelease();
  }

  /// Clic derecho: desarma lo apuntado.
  void secondary() => _hammer.secondary();

  /// Clic medio: abre o cierra el cuadro de la pared (`construccion_v3.md`
  /// §5); mantenido, pinta.
  void middle() => _hammer.hole(middle: true);

  /// Teclas del martillo (§2). true si la usó.
  bool hammerKey(LogicalKeyboardKey key,
      {required bool shift, required bool ctrl}) {
    if (catalog.value && key == LogicalKeyboardKey.escape) {
      catalog.value = false;
      return true;
    }
    if (!_hammer.live) return false;
    // El modo obra completo pide una fogata a menos de 40 u (§7.1): fuera
    // del radio, estas teclas solo dan el aviso.
    final full = switch (key) {
      LogicalKeyboardKey.keyV => true,
      LogicalKeyboardKey.keyS || LogicalKeyboardKey.keyC => ctrl,
      LogicalKeyboardKey.keyM => _hammer.selected.isNotEmpty,
      _ => false,
    };
    if (full && _needFire()) return true;
    switch (key) {
      // Selección (`construccion_v3.md` §7).
      case LogicalKeyboardKey.keyV when ctrl:
        return _hammer.paste();
      case LogicalKeyboardKey.keyV:
        _hammer.toggleSelect();
      case LogicalKeyboardKey.keyS when ctrl:
        return _hammer.saveSelection();
      case LogicalKeyboardKey.keyM when _hammer.selected.isNotEmpty:
        return _hammer.moveSelection();
      case LogicalKeyboardKey.escape when _hammer.selected.isNotEmpty:
        return _hammer.clearSelection();
      case LogicalKeyboardKey.delete when _hammer.selected.isNotEmpty:
        return _hammer.deleteSelection();
      case LogicalKeyboardKey.keyC when ctrl && _hammer.selected.isNotEmpty:
        return _hammer.copySelection();
      case LogicalKeyboardKey.keyC when ctrl:
        return _hammer.copyCorner();
      case LogicalKeyboardKey.enter || LogicalKeyboardKey.numpadEnter:
        return _hammer.buildAll();
      case LogicalKeyboardKey.delete:
        return _hammer.removeScaffold();
      // Q abre el catálogo también en la vista de obra: C baja.
      case LogicalKeyboardKey.keyQ:
        toggleCatalog();
      case LogicalKeyboardKey.keyG:
        _hammer.toggleGrid();
      case LogicalKeyboardKey.keyR:
        _hammer.turn(shift ? -1 : 1);
      case LogicalKeyboardKey.keyF:
        return _hammer.pick();
      // Paredes editables (`construccion_v3.md` §5).
      case LogicalKeyboardKey.keyX:
        return _hammer.hole(glass: shift);
      case LogicalKeyboardKey.keyZ when ctrl:
        undo();
      default:
        return false;
    }
    return true;
  }

  // ── El martillo en la mano y las estaciones (§2, §5) ───────────────

  Node? _hammerNode;

  void _hookHammer() {
    final mat = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..roughnessFactor = 0.9
      // Sin esto es metálico (1 por defecto) y en 1.ª persona se ve negro.
      ..metallicFactor = 0;
    final m = _hammerMesh();
    final geo = MeshGeometry.fromArrays(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      indices: m.indices,
      bounds: m.bounds,
    );
    final inHand = _hammerNode = Node(name: 'martillo', mesh: Mesh(geo, mat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..position = vm.Vector3(0, -0.044, 0)
      ..visible = false;
    game.traveler.elbows[0].add(inHand);
    final view = Node(name: 'martillo-vista', mesh: Mesh(geo, mat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..scale = vm.Vector3.all(TravelerBody.scale);
    // Se ve en la mano como el pico; sus clics los toma la obra.
    camp.swingTools[BuildMaterials.martillo] =
        SwingTool(inHand: inHand, firstPerson: view, impact: (_, _) => false);
  }

  /// El horno y la mesa de cantero a menos de 3 u (`construccion.md` §5).
  bool _stationNear(Station s) {
    final use = switch (s) {
      Station.kiln => PieceUse.kiln,
      Station.mason => PieceUse.mason,
      _ => null,
    };
    if (use == null) return false;
    final b = _state.baseAt(_pos);
    if (b == null) return false;
    for (final p in _state.pieces.withUse(b.id, use)) {
      if (b.frame.toWorld(p.x, p.z, p.h).distanceTo(_pos) < 3) return true;
    }
    return false;
  }

  // ── Pisar lo construido (§7) ───────────────────────────────────────

  static const _floorKey = ('obra', 0);
  int _walkBase = -1, _walkRev = -1;
  WalkSurfaces? _walk;

  /// Suelos, bloques, escaleras y techos se pisan; la escalera de mano
  /// sube y baja con adelante / atrás. Un piso de la base donde estás, a
  /// través de `FlightWorld.floors`.
  void _updateFloors(double dt) {
    final floors = game.flightWorld.floors;
    // Montado, la montura (de tierra, o el ave en el suelo) también pisa
    // la obra y sube escaleras (§7.3): sus pies, bajo su cuerpo.
    final mounted = game.localState.mounted;
    final body = mounted ? game.localState.bird.body : game.localState.rider;
    final at = body.position;
    final b = _state.baseAt(at, extra: 1);
    if (b == null) {
      floors.remove(_floorKey);
      return;
    }
    if (_walk == null ||
        _walkBase != b.id ||
        _walkRev != _state.pieces.revOf(b.id)) {
      _walkBase = b.id;
      _walkRev = _state.pieces.revOf(b.id);
      _walk = WalkSurfaces([
        for (final p in _state.piecesOf(b.id))
          if (p.def.walk != WalkShape.none && !p.def.isPath)
            (id: p.id, x: p.x, z: p.z, h: p.h, yaw: p.yaw, shape: p.def.walk),
      ]);
    }
    final w = _walk!;
    final f = b.frame;
    final me = f.toLocal(at);
    final feet = me.h -
        (mounted
            ? game.localState.bird.genome.groundOffset
            : TravelerBody.feetBelowCenter);
    final r = at.length;
    // Escalera de mano: adelante sube, atrás baja (§7.2); solo a pie.
    final ladder = mounted ? null : w.ladderAt(me.x, me.z, feet);
    double? climbed;
    if (ladder != null) {
      final toward = f.east * ladder.fx + f.north * ladder.fz;
      final walk = _lastInput.walk;
      final push = walk != null && walk.length2 > 0.01
          ? walk.dot(toward).clamp(-1.0, 1.0)
          : _lastInput.pitch;
      climbed = WalkSurfaces.climb(ladder, feet, push, dt);
    }
    // Saltando bajo un piso alto o un techo, la cabeza da contra él y se
    // vuelve a caer (§7.1).
    final rider = game.localState.rider;
    if (!mounted && rider.mode != MotionMode.grounded && climbed == null) {
      final most = w.headroom(me.x, me.z, feet);
      if (most != null && feet > most) {
        game.carry(-_pos.normalized() * (feet - most));
        rider.climb = math.min(rider.climb, 0);
      }
    }
    floors[_floorKey] = (d) {
      final l = f.toLocal(d * r);
      var top = w.floorAt(l.x, l.z, feet);
      if (climbed != null && (top == null || climbed > top)) top = climbed;
      if (top == null) return null;
      return f.toWorld(l.x, l.z, top).length;
    };
  }

  static const _rainKey = ('obra', 'lluvia');
  int _rainBase = -1, _rainRev = -1;
  WalkSurfaces? _rainWalk;

  /// Los techos y pisos altos de la base donde está la cámara: bajo ellos
  /// no llueve (`clima.md` §10.11). Lo más alto que se pisa en cada
  /// columna (un techo, un piso alto, un bloque) es el techo de la lluvia.
  void _updateRainRoof() {
    final roofs = game.rainRoofs;
    final cam = game.cameraPosition;
    final b = _state.baseAt(cam, extra: 6);
    if (b == null) {
      roofs.remove(_rainKey);
      return;
    }
    if (_rainWalk == null ||
        _rainBase != b.id ||
        _rainRev != _state.pieces.revOf(b.id)) {
      _rainBase = b.id;
      _rainRev = _state.pieces.revOf(b.id);
      _rainWalk = WalkSurfaces([
        for (final p in _state.piecesOf(b.id))
          if (p.def.walk != WalkShape.none && !p.def.isPath)
            (id: p.id, x: p.x, z: p.z, h: p.h, yaw: p.yaw, shape: p.def.walk),
      ]);
    }
    final w = _rainWalk!;
    if (w.isEmpty) {
      roofs.remove(_rainKey);
      return;
    }
    final f = b.frame;
    final r = f.center.length;
    roofs[_rainKey] = (d) {
      final l = f.toLocal(d * r);
      final top = w.floorAt(l.x, l.z, double.infinity);
      return top == null ? null : f.toWorld(l.x, l.z, top).length;
    };
  }

  /// Ctrl + Z: deshace la última acción de la sala que todavía vale.
  void undo() {
    final t = _state.undoTarget();
    if (t == null) {
      camp.say('Nada que deshacer');
      return;
    }
    final e = t.entry;
    final req = <String, Object?>{'k': 'deshacer', 'e': e.id};
    if (!e.placed) {
      final plan = BuildState.planPayment(
          e.piece.def.cost, inventory, _state.chestsOf(e.piece.base));
      if (plan == null) {
        camp.say('Te faltan materiales para deshacer');
        return;
      }
      req['inv'] = plan.inv;
      req['cofres'] = {
        for (final x in plan.chests.entries) '${x.key}': x.value,
      };
    }
    _request(req);
  }

  int get undoCount => _state.undo.length;

  /// Cuántas bases hay fundadas (para la guía, `guia.md`).
  int get baseCount => _state.bases.length;

  // ── Usar piezas a pie (E) ──────────────────────────────────────────

  PieceRecord? _usable;

  void _aimUse() {
    _usable = null;
    if (helmHint case final h?) {
      if (hint.value != h) hint.value = h;
      return;
    }
    if (panel.value != null || !camp.freeOnFoot) {
      if (hint.value != null) hint.value = null;
      return;
    }
    final base = _state.baseAt(_pos);
    String? text;
    if (base != null) {
      var best = 0.6;
      final fwd = game.localState.rider.forward;
      final probe = _pos + fwd * 0.15;
      for (final p in _state.pieces.usable(base.id)) {
        final at = base.frame.toWorld(p.x, p.z, p.h);
        final d = at.distanceTo(probe) - p.def.radius;
        if (d < best) {
          best = d;
          _usable = p;
        }
      }
    }
    final u = _usable;
    if (u != null) {
      // Las acciones con E van en el aviso del objetivo único
      // (`recursos.md` §5.1); aquí quedan solo los avisos sin E.
      final t = _promptFor(u);
      if (t != null && !t.startsWith('E  ')) text = t;
    }
    if (text == null && _canTravelHere() != null) text = 'Y  Viaje rápido';
    if (text == null && nearCreature) text = 'G  Equipo de tu criatura';
    // Con el martillo en la mano, que se vea cómo abrir el modo obra
    // (`construccion_v3.md` §7.1; pedido del dueño, 2026-12-18).
    if (text == null && _hammer.live) {
      text = fireNear != null
          ? 'B  Cámara libre  ·  V  Seleccionar'
          : 'Cerca de una fogata: B cámara libre y V seleccionar';
    }
    if (hint.value != text) hint.value = text;
  }

  String? _promptFor(PieceRecord p) {
    switch (p.def.use) {
      case PieceUse.chest:
        return 'E  Abrir cofre  ·  K  Depositar';
      case PieceUse.pot:
        final pot = _state.pots[p.id];
        final def = pot?.def;
        if (pot == null || def == null) {
          return Plants.ofSeed(_handItem ?? '') != null
              ? 'E  Plantar ${Items.of(_handItem!).name.toLowerCase()}'
              : 'Maceta vacía: lleva una semilla en la mano';
        }
        if (pot.ripe(_age)) return 'E  Cosechar ${def.name.toLowerCase()}';
        final pct = (pot.growth(_age) * 100).round();
        return pot.wateredAt(_age)
            ? '${def.name}  $pct %  (regada)'
            : 'E  Regar  ·  ${def.name}  $pct %';
      case PieceUse.stable:
        return _stableBase[_seed] == p.base
            ? 'Establo: tus criaturas viven aquí'
            : 'E  Llevar a tus criaturas aquí';
      // Las estaciones abren su panel (`estaciones.md` §4).
      case PieceUse.workbench:
      case PieceUse.kiln:
      case PieceUse.mason:
      case PieceUse.loom:
      case PieceUse.anvil:
      case PieceUse.woodpile:
        return onStation == null ? null : 'E  Usar ${p.def.name.toLowerCase()}';
      case PieceUse.nest:
        return creatures.incubatorPrompt('nido:${p.id}');
      case PieceUse.altar:
        return onAltar == null
            ? 'Altar de carreras'
            : 'E  Altar de carreras: abrir pistas y correr';
      case PieceUse.door:
        return _state.openDoors.contains(p.id)
            ? 'E  Cerrar la puerta'
            : 'E  Abrir la puerta';
      case PieceUse.oar:
        return onOar == null ? null : 'E  Tomar la espadilla';
      case PieceUse.lantern:
      case PieceUse.pen: // lo atiende la granja (`granja.md` §6)
      case PieceUse.none:
        return null;
    }
  }

  /// Las casas de aldea más cerca de [me] (su aldea, su marco y sus
  /// piezas), para la vista `v3_aldea` de `--prueba-obra`
  /// (`construccion_v3.md` §11). Lo engancha la página.
  List<({String name, BaseFrame frame, List<PlanPiece> pieces})> Function(
      vm.Vector3 me)? folkHousesNear;

  /// Mallas de las casas de aldea en la escena (para medir los dibujos en
  /// `--prueba-obra`, `construccion_v3.md` §10). Lo engancha la página.
  int Function()? folkMeshes;

  /// La espadilla de una balsa (`balsa_y_viento.md` §4): E la toma. Lo
  /// engancha el controlador de las balsas.
  bool Function(PieceRecord p)? onOar;

  /// Para `--foto-balsa`: elegir la pieza, por qué no va donde se mira,
  /// el clic del martillo y la balsa que hay.
  void debugPick(String id) =>
      selected.value = Pieces.all.indexWhere((p) => p.id == id);
  String? get debugAim {
    final a = _hammer.aim;
    return !_hammer.live ? 'sin martillo' : a == null ? 'sin blanco' : a.why;
  }

  void debugClick() {
    _hammer.primary();
    _hammer.release();
  }

  /// Para `--foto-postes`: elegir y copiar la obra entera [base].
  void debugCopy(int base) {
    _hammer.selected
      ..clear()
      ..addAll([for (final p in _state.piecesOf(base)) p.id]);
    _hammer.copySelection();
    _hammer.selected.clear();
  }

  bool debugBuildAll() =>
      _state.scaffolds.isNotEmpty &&
      _hammer.buildAll(only: _state.scaffolds.values.last);

  BuildBase? get raftBase => _state.bases.values
      .where((b) => RaftRules.isRaft(b.carrier))
      .firstOrNull;
  int get raftPieces =>
      raftBase == null ? 0 : _state.piecesOf(raftBase!.id).length;
  PieceRecord? get raftOar => raftBase == null
      ? null
      : _state
          .piecesOf(raftBase!.id)
          .where((p) => p.type == Pieces.espadilla)
          .firstOrNull;

  /// Lo que hacen las teclas llevando la espadilla (null: no la llevas).
  String? helmHint;

  /// Algo que viaja se movió: hay que volver a guardar.
  void movedCarried() => _worldDirty = true;

  /// El altar de carreras (`carreras_tierra_agua.md` §5): abre las pistas
  /// cercanas y larga una carrera. Lo engancha la página.
  void Function(vm.Vector3 at)? onAltar;

  /// Abre el panel de la estación [id] (`estaciones.md` §4); true si lo
  /// abrió. Lo engancha el controlador de las estaciones.
  bool Function(int id)? onStation;

  String? get _handItem => inventory.slots[camp.selected.value]?.id;

  /// Los muebles con uso que la E puede tomar como objetivo único
  /// (`recursos.md` §5.1): cofre, maceta y establo.
  /// Por qué el lugar no sirve para una pieza (una rueda fuera del río, un
  /// taladro sin veta), y qué piezas ceden la E (`energia_y_maquinas.md`).
  String? Function(PieceDef def, vm.Vector3 at)? siteGuard;
  bool Function(PieceRecord p)? offerBlocked;

  /// Lo que daría la pieza ahí («Aquí genera 6 pulsos»), o null.
  String? Function(PieceDef def, vm.Vector3 at)? siteHint;

  /// Lo que muestra el martillo ahora: la pieza y dónde caería.
  ({PieceDef def, vm.Vector3 at, BaseFrame frame, double yaw})? get ghost {
    final a = _hammer.live && !_hammer.hideGhost ? _hammer.aim : null;
    if (a == null || a.plan != null || a.pending != null || _hammer.selecting) {
      return null;
    }
    return (
      def: _hammer.def,
      at: a.frame.toWorld(a.place.x, a.place.z, a.place.h),
      frame: a.frame,
      yaw: a.place.yaw,
    );
  }

  Iterable<InteractOffer> interactOffers() sync* {
    if (active.value || panel.value != null || !camp.freeOnFoot) return;
    if (helmHint != null) return;
    final base = _state.baseAt(_pos, extra: InteractPicker.maxRange);
    if (base == null) return;
    for (final p in _state.pieces.usable(base.id)) {
      final label = _promptFor(p);
      if (label == null || !label.startsWith('E  ')) continue;
      if (offerBlocked?.call(p) ?? false) continue;
      final at = base.frame.toWorld(p.x, p.z, p.h);
      final r = p.def.radius;
      yield InteractOffer(
        key: ('pieza', p.id),
        point: at + at.normalized() * (r * 0.6),
        radius: r,
        reach: 0.6,
        label: label,
        name: p.def.name,
        act: () {
          _usable = p;
          return interact();
        },
      );
    }
  }

  /// E a pie: usa la pieza de delante. true si la usó.
  bool interact() {
    if (active.value || panel.value != null) return false;
    final p = _usable;
    if (p == null) return false;
    switch (p.def.use) {
      case PieceUse.chest:
        _chestOpen = p.id;
        storage.opened();
        panel.value = BuildPanel.chest;
        revision.value++;
        return true;
      case PieceUse.pot:
        final pot = _state.pots[p.id];
        if (pot == null) return false;
        if (pot.plant == null) {
          final seed = _handItem;
          if (seed == null || Plants.ofSeed(seed) == null) {
            camp.say('Lleva una semilla en la mano');
            return true;
          }
          _request({'k': 'plantar', 'm': p.id, 'o': seed});
        } else if (pot.ripe(_age)) {
          _request({'k': 'cosechar', 'm': p.id});
        } else if (!pot.wateredAt(_age)) {
          _request({'k': 'regar', 'm': p.id});
        }
        return true;
      case PieceUse.stable:
        final seed = _seed;
        if (seed != null) {
          _stableBase[seed] = p.base;
          _playerDirty = true;
          camp.say('Tus criaturas del establo vivirán aquí');
        }
        return true;
      case PieceUse.nest:
        final b = _state.bases[p.base];
        if (b == null) return false;
        return creatures.incubateAt(
            'nido:${p.id}', b.frame.toWorld(p.x, p.z, p.h) + b.up * 0.15);
      case PieceUse.altar:
        final b = _state.bases[p.base];
        final open = onAltar;
        if (b == null || open == null) return false;
        open(b.frame.toWorld(p.x, p.z, p.h));
        return true;
      case PieceUse.door:
        _request(
            {'k': 'puerta', 'p': p.id, 'a': !_state.openDoors.contains(p.id)});
        return true;
      case PieceUse.workbench:
      case PieceUse.kiln:
      case PieceUse.mason:
      case PieceUse.loom:
      case PieceUse.anvil:
      case PieceUse.woodpile:
        return onStation?.call(p.id) ?? false;
      case PieceUse.oar:
        return onOar?.call(p) ?? false;
      default:
        return false;
    }
  }

  // ── Cofres (§21.1 del paraguas) ────────────────────────────────────

  /// El panel de cofres con filtro, orden, pila, nivel y depósito
  /// (`inventario.md`).
  late final ChestStorage storage = ChestStorage(this);

  @override
  vm.Vector3 get playerPos => _pos;

  @override
  int? get openChestId => panel.value == BuildPanel.chest ? _chestOpen : null;

  @override
  set openChestId(int? id) {
    _chestOpen = id;
    revision.value++;
  }

  @override
  void sendRequest(Map<String, Object?> req) => _request(req);

  @override
  void say(String text) => camp.say(text);

  @override
  void sortBag(StorageSort key) => camp.sortBag(key);

  /// K a pie junto a los cofres de la base: depósito rápido
  /// (`inventario.md` §5). false si no hay cofres cerca.
  bool depositNearby() {
    if (active.value || !camp.freeOnFoot) return false;
    if (storage.nearbyChests().isEmpty) return false;
    storage.deposit();
    return true;
  }

  int? _chestOpen;
  final Map<String, int> _pendingDeposit = {};

  Inventory? get openChest => switch (panel.value) {
        BuildPanel.chest => _chestOpen == null ? null : _state.chests[_chestOpen],
        BuildPanel.bags => shownGear.bags,
        _ => null,
      };

  String get openChestName =>
      panel.value == BuildPanel.bags ? 'Alforjas de $shownName' : 'Cofre';

  /// Clic en la casilla [i] del cofre o las alforjas: a la mochila.
  @override
  void takeFromChest(int i) {
    final c = openChest;
    final s = c?.slots[i];
    if (c == null || s == null) return;
    if (panel.value == BuildPanel.bags) {
      final left = inventory.add(s.id, s.count);
      c.remove(s.id, s.count - left);
      _gearChanged();
      camp.receive(const {});
      revision.value++;
      return;
    }
    final room = inventory.roomFor(s.id);
    final n = math.min(room, s.count);
    if (n <= 0) {
      camp.say('Mochila llena');
      return;
    }
    _request({'k': 'cofre', 'c': _chestOpen, 'o': s.id, 'n': -n});
  }

  /// Clic en la casilla [i] de la mochila: al cofre o a las alforjas.
  @override
  void putInChest(int i) {
    final c = openChest;
    final s = inventory.slots[i];
    if (c == null || s == null) return;
    if (panel.value == BuildPanel.bags) {
      // Las alforjas: 4 casillas más con una compañera de carga
      // (`granja.md` §9.2).
      final room = shownGear.putInBags(s.id, s.count);
      if (room <= 0) return;
      camp.spend({s.id: room});
      _gearChanged();
      return;
    }
    final pending = _pendingDeposit[s.id] ?? 0;
    final n = math.min(c.roomFor(s.id), inventory.count(s.id) - pending);
    final give = math.min(n, s.count);
    if (give <= 0) return;
    _pendingDeposit[s.id] = pending + give;
    _request({'k': 'cofre', 'c': _chestOpen, 'o': s.id, 'n': give});
  }

  /// «Dejar todo lo que ya hay en el cofre».
  void depositMatching() {
    final c = openChest;
    if (c == null) return;
    final ids = {for (final s in c.slots) if (s != null) s.id};
    for (var i = 0; i < inventory.size; i++) {
      final s = inventory.slots[i];
      if (s != null && ids.contains(s.id) && !s.def.isTool) putInChest(i);
    }
  }

  void closePanel() {
    panel.value = null;
    _chestOpen = null;
    revision.value++;
  }

  // ── Viaje rápido (§7) ──────────────────────────────────────────────

  (vm.Vector3, vm.Vector3)? _travelTo;
  double _travelT = -1;
  TravelSpot? _travelDest;
  ShrineField? _shrines;
  Set<int> _awake = {};
  double _awakeReadAt = -99;

  /// Se puede salir de viaje aquí: la posición del lugar (fogata o
  /// santuario), o null.
  vm.Vector3? _canTravelHere() {
    final sit = camp.sittingAt;
    if (sit != null) return camp.placedById(sit)?.position;
    for (final s in _shrineSpots()) {
      if (s.position.distanceTo(_pos) < TravelRules.shrineReach) {
        return s.position;
      }
    }
    return null;
  }

  List<TravelSpot> _shrineSpots() {
    final seed = _seed;
    if (seed == null) return const [];
    if (_clock - _awakeReadAt > 10) {
      _awakeReadAt = _clock;
      _awake = ProgressStore().load(seed).shrines;
    }
    final field = _shrines ??= shrineFieldOf(game.flightWorld.sampler);
    return [
      for (final id in _awake)
        if (field.at(((id >> 16) & 255) - 128, ((id >> 8) & 255) - 128,
                (id & 255) - 128)
            case final s?)
          TravelSpot('s:$id', 'Santuario', s.position, shrine: true),
    ];
  }

  /// Los destinos desde aquí (para el panel), con su costo.
  List<(TravelSpot, int)> get destinations {
    final from = _canTravelHere();
    if (from == null) return const [];
    final spots = <TravelSpot>[
      for (final p in camp.placed)
        if (p.type == Items.fogata)
          TravelSpot('f:${p.id}', _fireName(p.id, p.position), p.position),
      ..._shrineSpots(),
    ];
    return [
      for (final s in TravelRules.destinations(from, spots))
        (s, TravelRules.costTo(from, s)),
    ];
  }

  /// Distancia sobre la superficie hasta [spot] (para el panel).
  double distanceTo(TravelSpot spot) =>
      TravelRules.surfaceDistance(_pos, spot.position);

  String _fireName(int id, vm.Vector3 at) {
    for (final b in _state.bases.values) {
      if (b.campfire == id) return b.name;
    }
    final b = _state.baseAt(at);
    return b == null ? 'Fogata' : 'Fogata de ${b.name}';
  }

  /// Y: abre el viaje rápido (en una fogata o un santuario).
  void openTravel() {
    if (panel.value == BuildPanel.travel) {
      closePanel();
      return;
    }
    if (_canTravelHere() == null) {
      camp.say('Siéntate en una fogata o ve a un santuario despierto');
      return;
    }
    panel.value = BuildPanel.travel;
    revision.value++;
  }

  /// Bloquea el viaje (zona de pelea, carrera; fases 6 y 12).
  bool Function()? travelBlocked;

  void travel(TravelSpot to, int cost) {
    if (travelBlocked?.call() ?? false) {
      camp.say('Ahora no se puede viajar');
      return;
    }
    final have = inventory.count(TravelRules.crystal);
    if (have < cost) {
      camp.say('Necesitas $cost ${cost == 1 ? 'cristal' : 'cristales'} de viaje');
      return;
    }
    if (cost > 0) camp.spend({TravelRules.crystal: cost});
    closePanel();
    _travelDest = to;
    _travelT = 0;
  }

  void _updateTravel(double dt) {
    if (_travelT < 0) return;
    final before = _travelT;
    _travelT += dt;
    // 0,6 s a negro, se aparece, 0,6 s de vuelta.
    if (before < 0.6 && _travelT >= 0.6) {
      final to = _travelDest!;
      final up = to.position.normalized();
      final ref = up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
      final side = up.cross(ref)..normalize();
      final at = to.position + side * (to.shrine ? 2.5 : 0.45);
      _travelTo = (at, to.position);
      game.respawn();
      _travelTo = null;
    }
    fade.value = _travelT < 0.6
        ? _travelT / 0.6
        : (1 - (_travelT - 0.6) / 0.6).clamp(0.0, 1.0);
    if (_travelT >= 1.2) {
      _travelT = -1;
      fade.value = 0;
      camp.say('Llegaste: ${_travelDest?.name ?? ''}');
    }
  }

  // ── Equipo de tu criatura (`fauna_por_planeta.md` §5) ─────────────

  /// A quién le abrió G el equipo: null el ave; si no, la compañera.
  Companion? _gearOf;

  /// El equipo que muestra el panel: el del ave o el de la compañera.
  Gear get shownGear => _gearOf?.gear ?? gear;

  /// Para qué cuerpo es lo que se pone ahora.
  GearBody get shownBody =>
      _gearOf == null ? GearBody.bird : GearBody.of(_gearOf!.species);

  /// El nombre de la criatura del panel.
  String get shownName => _gearOf?.name ?? game.birdTitle;

  /// A quién le abriría G el equipo ahora (§5): la montada; si no, la
  /// más cercana a mano entre tu ave y tu compañera de afuera. `bird`:
  /// es el ave; null: nadie cerca.
  ({bool bird, Companion? pal})? _gearTarget() {
    final pal = creatures.party.out;
    final at = creatures.companionAt;
    if (creatures.riding && pal != null) return (bird: false, pal: pal);
    final s = game.localState;
    final hasBird = creatures.hasBird;
    if (s.mounted && hasBird) return (bird: true, pal: null);
    var best = double.infinity;
    ({bool bird, Companion? pal})? out;
    if (hasBird) {
      final d = s.bird.body.position.distanceTo(_pos);
      if (d < 2 + s.bird.genome.size) {
        best = d;
        out = (bird: true, pal: null);
      }
    }
    if (pal != null && at != null) {
      final d = at.$1.distanceTo(_pos);
      if (d < 2 + 2 * at.$2 && d < best) out = (bird: false, pal: pal);
    }
    return out;
  }

  /// Hay una criatura a mano para G.
  bool get nearCreature => _gearTarget() != null;

  /// G: abre «Equipo de tu criatura» con la montada o la más cercana.
  void openGear() {
    if (panel.value == BuildPanel.gear || panel.value == BuildPanel.bags) {
      closePanel();
      return;
    }
    final t = _gearTarget();
    if (t == null) {
      camp.say('Acércate a tu criatura');
      return;
    }
    _gearOf = t.pal;
    panel.value = BuildPanel.gear;
    revision.value++;
  }

  /// El de la partida que se ve (para `--foto-equipo`).
  static BuildingController? live;

  /// Solo `--foto-equipo`: abre el equipo de [pal] (null: el ave) sin
  /// mirar la distancia.
  void debugOpenGear(Companion? pal) {
    _gearOf = pal;
    panel.value = BuildPanel.gear;
    revision.value++;
  }

  /// Cambió el equipo del panel: guarda al dueño que toque.
  void _gearChanged() {
    if (_gearOf == null) {
      _playerDirty = true;
    } else {
      creatures.saveSoon();
    }
    revision.value++;
  }

  void openBags() {
    if (!shownGear.hasBags) return;
    panel.value = BuildPanel.bags;
    revision.value++;
  }

  /// Pone el objeto de la casilla [i] de la mochila.
  void equipFromSlot(int i) {
    final s = inventory.slots[i];
    if (s == null) return;
    final r = shownGear.equip(s.id, shownBody);
    if (!r.ok) {
      final p = GearItems.byId(s.id);
      camp.say(switch (r.why) {
        GearRefusal.duplicate => 'Ya lleva ese amuleto',
        GearRefusal.doesNotFit when p?.slot == GearSlot.saddle &&
            !shownBody.rideable =>
          'No se monta: no lleva silla',
        GearRefusal.doesNotFit => 'No le va: ${p?.forWhom ?? ''}',
        _ => 'Eso no se pone',
      });
      return;
    }
    camp.spend({s.id: 1});
    final prev = r.previous;
    if (prev != null) camp.receive({prev: 1});
    _gearChanged();
  }

  void unequip(GearSlot slot, [int index = 0]) {
    final g = shownGear;
    final id = g.unequip(slot, index);
    if (id == null) {
      if (slot == GearSlot.bags && g.hasBags) {
        camp.say('Vacía las alforjas primero');
      }
      return;
    }
    camp.receive({id: 1});
    _gearChanged();
  }

  static final Map<String, vm.Vector4> _amuletColor = {
    GearItems.amuletoSaciedad: vm.Vector4(0.9, 0.35, 0.4, 1),
    GearItems.amuletoAliento: vm.Vector4(0.45, 0.8, 0.95, 1),
    GearItems.amuletoPlaneo: vm.Vector4(0.6, 0.9, 0.45, 1),
  };

  void _updateGear() {
    final view = _view;
    if (view == null) return;
    final bird = game.viewState.bird;
    final b = bird.body;
    final size = bird.genome.size;
    final up = b.up;
    final fwd = (b.forward - up * b.forward.dot(up));
    if (fwd.length2 < 1e-8) return;
    fwd.normalize();
    final right = fwd.cross(up)..normalize();
    final rot = vm.Quaternion.fromRotation(vm.Matrix3.columns(right, up, fwd));
    final near = b.position.distanceTo(game.cameraPosition) < 60;
    for (final e in view.gear.entries) {
      final worn = gear.worn(e.key);
      final n = e.value;
      n.visible = worn != null && near;
      if (!n.visible) continue;
      final at = switch (e.key) {
        GearSlot.saddle || GearSlot.bags => bird.saddle - up * (0.02 * size),
        GearSlot.amulet => b.position + fwd * (0.35 * size) + up * (0.05 * size),
      };
      n
        ..position = at
        ..rotation = rot
        ..scale = vm.Vector3.all(size);
      if (e.key == GearSlot.amulet && worn != null) {
        view.setAmuletColor(_amuletColor[worn] ?? vm.Vector4(1, 1, 1, 1));
      }
    }
  }

  // ── Establo y ayudas (§9) ──────────────────────────────────────────

  /// La base de tu establo: ahí trabajan tus compañeras también en la
  /// granja (`granja.md` §9).
  BuildBase? get stableBase => _myStableBase;

  /// Deja [items] en el primer cofre de [base] (lo que traen las
  /// ayudantes de la granja; lo que no cabe se queda afuera).
  void helpToChest(int base, Map<String, int> items) {
    if (items.isNotEmpty) _request({'k': 'ayuda', 'b': base, 'o': items});
  }

  /// Adónde va a trabajar cada compañera del establo (la huerta o el
  /// corral, `granja.md` §9.1); null: pasea. Lo engancha la granja.
  WorkPoint? helperWorkPoint;

  /// La compañera llegó a su trabajo (`granja.md` §9.3); la engancha la
  /// granja, que hace ahí el trabajo.
  void Function(Companion c, vm.Vector3 at)? helperOnWork;

  /// Las compañeras del establo que se ven y dónde están (para la E).
  Iterable<({Companion c, vm.Vector3 at})> get helpersShown =>
      _walkers?.shown ?? const [];

  BuildBase? get _myStableBase {
    final id = _stableBase[_seed];
    BuildBase? b = id == null ? null : _state.bases[id];
    if (b == null || !_state.hasUse(b.id, PieceUse.stable)) {
      // Por defecto, la del primer establo.
      PieceRecord? first;
      for (final o in _state.bases.keys) {
        final p = _state.pieces.withUse(o, PieceUse.stable).firstOrNull;
        if (p != null && (first == null || p.id < first.id)) first = p;
      }
      b = first == null ? null : _state.bases[first.base];
    }
    return b;
  }

  vm.Vector3? _stablePosition() {
    final b = _myStableBase;
    if (b == null) return null;
    final p = _state.pieces.withUse(b.id, PieceUse.stable).firstOrNull;
    return p == null ? null : b.frame.toWorld(p.x, p.z, p.h);
  }

  void _updateHelp() {
    final b = _myStableBase;
    final now = _age;
    if (b == null || creatures.party.stable.isEmpty) {
      _helpedUntil = now;
      return;
    }
    if (_helpedUntil < 0) _helpedUntil = now;
    final trips = StableHelp.tripsBetween(_helpedUntil, now);
    if (trips <= 0) return;
    _helpedUntil = now;
    if (b.center.distanceTo(_pos) > StableHelp.awakeReach) return;
    final items = <String, int>{};
    var water = false;
    for (final c in creatures.party.stable) {
      final jobs = StableHelp.jobsFor(c.species.elements);
      if (jobs.contains(HelpJob.water)) water = true;
      for (var k = 0; k < math.min(trips, 5); k++) {
        final got = StableHelp.trip(
            jobs, mixRoll(c.genome.seed, (now / StableHelp.interval).floor() - k));
        for (final e in got.entries) {
          items[e.key] = (items[e.key] ?? 0) + e.value;
        }
      }
    }
    if (items.isEmpty && !water) return;
    _request({'k': 'ayuda', 'b': b.id, 'o': items, 'regar': water});
  }

  bool _lightHelp(int base) {
    final b = _myStableBase;
    if (b == null || b.id != base) return false;
    for (final c in creatures.party.stable) {
      final jobs = StableHelp.jobsFor(c.species.elements);
      if (jobs.contains(HelpJob.light)) return true;
    }
    return false;
  }

  bool _workbenchNear(vm.Vector3 at) {
    final b = _state.baseAt(at);
    if (b == null) return false;
    for (final p in _state.piecesOf(b.id)) {
      if (p.def.use == PieceUse.workbench &&
          b.frame.toWorld(p.x, p.z, p.h).distanceTo(at) < 2) {
        return true;
      }
    }
    return false;
  }

  // ── Mostrar (§11) ──────────────────────────────────────────────────

  final Map<int, _Shown> _shown = {};
  int _shownRev = -1, _shownLayout = -1;

  /// Las que entran o salen con su animación (lo demás está quieto).
  final Set<int> _moving = {};

  /// Las que cambian solas: veletas, macetas y faroles.
  final List<_Shown> _alive = [];

  /// Hay que mirar qué unir: algo cambió desde el último repaso.
  bool _bakeDirty = true;
  final Set<int> _bakeSelected = {};
  final Map<int, bool> _baseNear = {};
  double _plantT = 0;
  bool _nightLit = false;

  void _clearView() {
    final v = _view;
    for (final id in _shown.keys) {
      v?.remove(id);
      v?.remove(-id);
    }
    _shown.clear();
    _moving.clear();
    _alive.clear();
    _bakeDirty = true;
    for (final id in v?.fusedBases.toList() ?? const <int>[]) {
      v?.dropFused(id);
    }
    _baked.clear();
    _baking.clear();
    _bakeGen++;
    for (final id in _carriedSolids.keys) {
      v?.dropCarried(id);
    }
    _carriedSolids.clear();
    _localBases.clear();
    for (final b in _baseNear.keys) {
      game.flightWorld.obstacles.remove(('base', b));
      game.flightWorld.creatureObstacles.remove(('base', b));
    }
    _baseNear.clear();
    _solidSig.clear();
  }

  void _syncView(double dt) {
    final v = _view;
    if (v == null) return;
    final cam = game.cameraPosition;
    // Un cofre que recibe algo no toca lo construido (`rendimiento.md`
    // §10.12): solo avisa a quien escucha.
    var changed = _state.layoutRev != _shownLayout;
    final told = _state.revision != _shownRev;
    _shownRev = _state.revision;
    // Las obras cuyas piezas hay que volver a poner (corrida 16: antes,
    // todas las de todas las obras en cada cambio).
    final dirty = <int>{};

    // Cerca o lejos por base (con margen para no alternar).
    for (final b in _state.bases.values) {
      final d = b.center.distanceTo(cam);
      final was = _baseNear[b.id];
      final near = was == true ? d < 70 : d < 60;
      if (was != near) {
        _baseNear[b.id] = near;
        v.setFusedNear(b.id, near);
        for (final s in _shown.values) {
          if (s.base == b.id) s.shadow = near;
        }
        changed = true;
        dirty.add(b.id);
      }
    }

    if (changed) {
      _shownLayout = _state.layoutRev;
      _bakeDirty = true;
      // Polvo: como mucho 12 nubes por cambio (un plano entero no echa
      // 130 de golpe).
      var dust = 12;
      final w0 = Stopwatch()..start();
      // Nuevas.
      for (final p in _state.pieces.values) {
        final s = _shown[p.id];
        // La misma pieza con otros huecos (§5 v3): el registro nuevo.
        if (s != null && s.dying < 0 && !identical(s.piece, p)) s.piece = p;
        if (s == null) {
          final fresh = _age - p.born < 2;
          _shown[p.id] = _Shown(p.base, p, v.clock)
            ..grow = fresh ? 0 : 1
            ..shadow = _baseNear[p.base] ?? false;
          if (fresh) _moving.add(p.id);
          if (fresh && dust > 0) {
            final b = _state.bases[p.base];
            if (b != null) {
              dust--;
              v.particles.dust(b.frame.toWorld(p.x, p.z, p.h), b.up);
            }
          }
        }
      }
      // Se van: se achican.
      for (final e in _shown.entries) {
        if (!_state.pieces.containsKey(e.key) && e.value.dying < 0) {
          e.value.dying = 0;
          _moving.add(e.key);
          final b = _state.bases[e.value.base];
          final p = e.value.piece;
          if (b != null && dust > 0) {
            dust--;
            v.particles.dust(b.frame.toWorld(p.x, p.z, p.h), b.up);
          }
        }
      }
      // Lo que choca, por base: solo las obras que cambiaron (corrida 16:
      // se rearmaban todas, con el terreno bajo cada cimiento, en cada
      // cambio). La obra que viaja lo arma en su marco local y lo pasa al
      // mundo cada vez que se mueve.
      ObraLaps.add('nuevas+polvo', w0.elapsedMicroseconds / 1000);
      final touched = ObraLaps.time('huella', () => <int>{
        for (final b in _state.bases.values)
          if (_solidsChanged(b.id)) b.id,
      });
      dirty.addAll(touched);
      w0.reset();
      var put = 0;
      for (final s in _shown.values) {
        if (dirty.contains(s.base) || !_state.bases.containsKey(s.base)) {
          _put(v, s);
          put++;
        }
      }
      ObraLaps.add('poner piezas', w0.elapsedMicroseconds / 1000);
      ObraLaps.add('#puestas', put.toDouble());
      w0.reset();
      for (final b in _state.bases.values) {
        if (!touched.contains(b.id)) continue;
        if (b.carrier != null) {
          _carriedSolids[b.id] = PieceRecords.solids(
              _localOf(b), _state.piecesOf(b.id),
              open: _state.openDoors);
          _placeCarriedSolids(b);
          continue;
        }
        game.flightWorld.obstacles.put(
            ('base', b.id),
            PieceRecords.solids(b, _state.piecesOf(b.id),
                open: _state.openDoors,
                groundAt: (x, z) => _terrainH(b.frame, x, z)));
        // Pisos altos y techos: solo para las criaturas (§4.7.5 de
        // `criaturas.md`).
        game.flightWorld.creatureObstacles.put(('base', b.id),
            PieceRecords.creatureSolids(b, _state.piecesOf(b.id)));
      }
      ObraLaps.add('choques', w0.elapsedMicroseconds / 1000);
      for (final id in _carriedSolids.keys.toList()) {
        if (_state.bases[id]?.carrier == null) {
          _carriedSolids.remove(id);
          _localBases.remove(id);
          v.dropCarried(id);
        }
      }
      for (final id in _baseNear.keys.toList()) {
        if (!_state.bases.containsKey(id)) {
          game.flightWorld.obstacles.remove(('base', id));
          game.flightWorld.creatureObstacles.remove(('base', id));
          _baseNear.remove(id);
          _solidSig.remove(id);
          v.dropFused(id);
          _baked.remove(id);
        }
      }
      _alive
        ..clear()
        ..addAll(_shown.values.where((s) =>
            s.piece.type == Pieces.veletaCobre ||
            s.piece.def.use == PieceUse.pot ||
            s.piece.def.use == PieceUse.lantern));
    }
    // Quien escucha la revisión (paneles, huertas…) corre aquí.
    if (changed || told) ObraLaps.time('revisión', () => revision.value++);

    // Animaciones de entrada y salida, pieza por pieza.
    final anim = Stopwatch()..start();
    final gone = <int>[];
    if (_moving.isNotEmpty) _bakeDirty = true;
    for (final id in _moving.toList()) {
      final s = _shown[id];
      if (s == null) {
        _moving.remove(id);
      } else if (s.dying >= 0) {
        s.dying += dt / 0.35;
        if (s.dying >= 1) {
          gone.add(id);
        } else {
          _put(v, s);
        }
      } else if (s.grow < 1) {
        s.grow = math.min(1, s.grow + dt / 0.4);
        _put(v, s);
      } else {
        _moving.remove(id);
      }
    }
    for (final id in gone) {
      _moving.remove(id);
      _shown.remove(id);
      v.remove(id);
      v.remove(-id);
    }
    ObraLaps.add('crecer', anim.elapsedMicroseconds / 1000);

    // Las obras unidas (§10 de v3): un trozo subido por cuadro; lo que
    // hay que hornear, cada 0,1 s.
    ObraLaps.time('subir trozo', v.pumpFused);
    _variantBudget = 1;
    if (_variantLater.isNotEmpty) {
      final id = _variantLater.first;
      _variantLater.remove(id);
      final s = _shown[id];
      if (s != null && s.dying < 0) ObraLaps.time('variante', () => _put(v, s));
    }
    _bakeT -= dt;
    if (_bakeT <= 0) {
      _bakeT = 0.1;
      final picked = _hammer.selected;
      if (picked.length != _bakeSelected.length ||
          !_bakeSelected.containsAll(picked)) {
        _bakeDirty = true;
        _bakeSelected
          ..clear()
          ..addAll(picked);
      }
      if (_bakeDirty) ObraLaps.time('hornear (pedir)', () => _bakeTick(v));
    }

    // Plantas que crecen y faroles de noche, cada 1 s.
    _plantT -= dt;
    if (_plantT <= 0) {
      _plantT = 1;
      final night = Night.isNight(_cycle, _up, game.worldTime);
      final relight = night != _nightLit;
      _nightLit = night;
      for (final s in _alive) {
        if (s.dying >= 0) continue;
        if (s.piece.def.use == PieceUse.pot) {
          final g = _state.pots[s.piece.id]?.growth(_age) ?? -1;
          if ((g - s.plantGrowth).abs() > 0.01) _put(v, s);
        } else if (s.piece.def.use == PieceUse.lantern &&
            (relight || s.lit != (night && _lightHelp(s.base)))) {
          _put(v, s);
        }
      }
    }
  }

  /// La marca de lo que choca de cada obra (sus piezas y sus puertas) la
  /// última vez que se armó.
  final Map<int, int> _solidSig = {};

  bool _solidsChanged(int base) {
    final rev = _state.solidRevOf(base);
    if (_solidSig[base] == rev) return false;
    _solidSig[base] = rev;
    return true;
  }

  /// Sube la pieza (y su planta) a la capa que toca.
  /// El alto del terreno (sin la obra) en (x, z) del marco [f].
  double _terrainH(BaseFrame f, double x, double z) {
    if (f.afloat) return 0;
    final d = f.toWorld(x, z).normalized();
    return f.toLocal(d * game.flightWorld.floorRadius(d)).h;
  }

  /// Vuelve a poner las piezas [ids] (cambió su tinte de selección).
  void _refreshPieces(Iterable<int> ids) {
    final v = _view;
    if (v == null) return;
    for (final id in ids) {
      final s = _shown[id];
      if (s != null && s.dying < 0) _put(v, s);
    }
  }

  // ── Obras unidas (`construccion_v3.md` §10) ──────────────────────

  /// Lo horneado en la malla unida de cada obra: id → la pieza tal como
  /// entró (otra máscara es otra pieza).
  final Map<int, Map<int, PieceRecord>> _baked = {};

  /// Obras con un horneado en marcha, y desde cuándo cada obra quiere uno.
  final Set<int> _baking = {};
  final Map<int, double> _bakeWanted = {};
  int _bakeGen = 0;
  double _bakeT = 0;

  /// Capas de variante nuevas que se pueden armar en este cuadro (corrida
  /// 16: un plano con 40 cimientos armaba 40 de golpe).
  int _variantBudget = 1;

  /// Lo que tardó el último horneado (ms) y cuántas piezas llevaba.
  double lastBakeMs = 0;
  int lastBakePieces = 0;

  /// Una pieza quieta: sin animación, sin elegir, que no cambia de luz y
  /// de una obra que no viaja.
  bool _bakeable(_Shown s) {
    final b = _state.bases[s.base];
    return b != null &&
        b.carrier == null &&
        s.dying < 0 &&
        s.grow >= 1 &&
        s.piece.def.use != PieceUse.lantern &&
        !_hammer.selected.contains(s.piece.id);
  }

  void _bakeTick(BuildingView v) {
    // Hasta que algo cambie no hay que mirar otra vez; lo que queda a
    // medias (en el isolate, o esperando sus 0,3 s) lo vuelve a pedir.
    _bakeDirty = false;
    final want = <int, Map<int, PieceRecord>>{};
    for (final s in _shown.values) {
      if (_bakeable(s)) (want[s.base] ??= {})[s.piece.id] = s.piece;
    }
    for (final base in {...want.keys, ..._baked.keys}) {
      if (_baking.contains(base)) {
        _bakeDirty = true;
        continue;
      }
      final w = want[base] ?? const <int, PieceRecord>{};
      final have = _baked[base] ?? const <int, PieceRecord>{};
      var same = w.length == have.length;
      // Una horneada que ya no va (se fue, se eligió, cambió): enseguida;
      // si solo hay nuevas, espera 0,3 s quietas (se arma de a muchas).
      var urgent = false;
      for (final e in have.entries) {
        if (!identical(w[e.key], e.value)) {
          same = false;
          urgent = true;
          break;
        }
      }
      if (same) {
        _bakeWanted.remove(base);
        continue;
      }
      _bakeDirty = true;
      final since = _bakeWanted[base] ??= _clock;
      if (!urgent && _clock - since < 0.3) continue;
      _bakeWanted.remove(base);
      _bake(v, base, Map.of(w));
    }
  }

  void _bake(BuildingView v, int base, Map<int, PieceRecord> w) {
    final b = _state.bases[base];
    if (b == null || w.isEmpty) {
      v.dropFused(base);
      _baked.remove(base);
      for (final s in _shown.values) {
        if (s.base == base) _put(v, s);
      }
      return;
    }
    final local = BuildBase(base, vm.Vector3.zero(), vm.Vector3(0, 1, 0), '',
        east: vm.Vector3(1, 0, 0));
    // Paredes apiladas: sin la viga ni la solera que se juntan (§2.4).
    final joints = WallJoints.of(_state.piecesOf(base));
    final parts = [
      for (final p in w.values)
        FusePart(p.type, p.mask,
            Float32List.fromList(PieceRecords.matrix(local, p).storage),
            joints: joints[p.id] ?? 0),
    ];
    _baking.add(base);
    final gen = _bakeGen;
    final watch = Stopwatch()..start();
    ObraFuseWorker.instance.fuse(parts).then((m) {
      final arrived = Stopwatch()..start();
      ObraLaps.add('#horneado llega', 1);
      // Lo que tardó desde pedirlo (en el isolate, no en este hilo).
      ObraLaps.add('horneado isolate', watch.elapsedMicroseconds / 1000);
      try {
      if (_disposed || gen != _bakeGen || !identical(_view, v)) {
        _baking.remove(base);
        return;
      }
      final bb = _state.bases[base];
      if (bb == null) {
        _baking.remove(base);
        return;
      }
      lastBakeMs = watch.elapsedMicroseconds / 1000;
      final f = bb.frame;
      v.putFused(
          base,
          vm.Matrix4.columns(
            vm.Vector4(f.east.x, f.east.y, f.east.z, 0),
            vm.Vector4(f.up.x, f.up.y, f.up.z, 0),
            vm.Vector4(f.north.x, f.north.y, f.north.z, 0),
            vm.Vector4(f.center.x, f.center.y, f.center.z, 1),
          ),
          m,
          near: _baseNear[base] ?? false, ready: () {
        // Ya se dibuja la malla unida (subida de a un trozo por cuadro):
        // recién ahora salen las piezas sueltas.
        _baking.remove(base);
        if (_disposed || gen != _bakeGen) return;
        _baked[base] = w;
        lastBakePieces = w.length;
        ObraLaps.time('cambio a unida', () {
          for (final s in _shown.values) {
            if (s.base == base) _put(v, s);
          }
        });
      });
      } finally {
        ObraLaps.add('horneado llega', arrived.elapsedMicroseconds / 1000);
      }
    }, onError: (Object e) {
      _baking.remove(base);
      debugPrint('obra unida $base: $e');
    });
  }

  /// Si [s] va ya con la capa de su variante. Lo que se va a hornear en
  /// un momento (recién puesto, quieto) va con la malla de siempre hasta
  /// entonces: no se arma una capa por cada pilar de un plano (corrida
  /// 16). Lo que queda suelto (elegido) la arma, de a una por cuadro; las
  /// demás esperan en [_variantLater].
  bool _variantNow(BuildingView v, _Shown s) {
    if (v.hasVariant(s.piece.type, s.piece.mask)) return true;
    if (!_hammer.selected.contains(s.piece.id)) return false;
    if (_variantBudget > 0) {
      _variantBudget--;
      _variantLater.remove(s.piece.id);
      return true;
    }
    _variantLater.add(s.piece.id);
    return false;
  }

  final Set<int> _variantLater = {};

  void _put(BuildingView v, _Shown s) {
    final b = _state.bases[s.base];
    if (b == null) {
      v.remove(s.piece.id);
      v.remove(-s.piece.id);
      return;
    }
    final scale = s.dying >= 0
        ? math.max(0.001, 1 - s.dying)
        : 0.85 + 0.15 * (s.grow * s.grow * (3 - 2 * s.grow));
    // La obra que viaja: en su marco local, en su capa (§11.3).
    final carried = b.carrier != null;
    final rec = PieceRecords.pieceRecord(
      carried ? _localOf(b) : b,
      s.piece,
      scale: scale,
    );
    // Lo elegido (`construccion_v3.md` §7): un tinte claro y azulado.
    if (_hammer.selected.contains(s.piece.id)) {
      rec[20] = 1.25;
      rec[21] = 1.35;
      rec[22] = 1.6;
    }
    if (s.piece.def.use == PieceUse.lantern) {
      s.lit = _nightLit && _lightHelp(s.base);
      final k = _nightLit ? (s.lit ? 1.5 : 1.2) : 1.0;
      rec[20] = k;
      rec[21] = k;
      rec[22] = k;
    }
    // En la malla unida de su obra (§10), o la versión de antes ahí
    // hasta que llegue la nueva (un hueco con X sin parpadeo, §5).
    final inFused = _baked[s.base]?[s.piece.id];
    final show = FuseSwap.of(
        baked: identical(inFused, s.piece),
        older: inFused != null && !identical(inFused, s.piece),
        bakeable: _bakeable(s));
    if (carried) {
      v.putCarried(b.id, s.piece.id, rec, shadow: s.shadow, born: s.born);
    } else if (show != FuseShow.loose) {
      v.remove(s.piece.id);
    } else if (PieceMasks.variant(s.piece.type, s.piece.mask) &&
        _variantNow(v, s)) {
      // Pared con huecos (`construccion_v3.md` §5) o pilar a la medida del
      // terreno (§2.1): la capa de su variante.
      v.putVariant(s.piece.id, s.piece.type, s.piece.mask, rec,
          shadow: s.shadow, born: s.born);
    } else {
      v.put(s.piece.id, rec, shadow: s.shadow, born: s.born);
    }
    // La flecha de la veleta (§5.4): la clave negativa, como la hoja.
    if (s.piece.type == Pieces.veletaCobre) {
      s.vane = _vaneAngle(b, s);
      final arrow = PieceRecords.vaneRecord(
          carried ? _localOf(b) : b, s.piece, s.vane,
          scale: scale);
      if (carried) {
        v.putCarried(b.id, -s.piece.id, arrow, shadow: s.shadow, born: s.born);
      } else {
        v.put(-s.piece.id, arrow, shadow: s.shadow, born: s.born);
      }
      return;
    }
    // La hoja de la puerta (§7.3): la clave negativa (una puerta no es
    // maceta).
    if (s.piece.def.use == PieceUse.door) {
      final leaf = PieceRecords.leafRecord(
          carried ? _localOf(b) : b, s.piece,
          open: _state.openDoors.contains(s.piece.id), scale: scale);
      if (carried) {
        v.putCarried(b.id, -s.piece.id, leaf, shadow: s.shadow, born: s.born);
      } else {
        v.put(-s.piece.id, leaf, shadow: s.shadow, born: s.born);
      }
      return;
    }
    // La planta de la maceta: la clave negativa.
    final pot = _state.pots[s.piece.id];
    final def = pot?.def;
    if (pot == null || def == null || s.dying >= 0) {
      v.remove(-s.piece.id);
      s.plantGrowth = -1;
      return;
    }
    final g = pot.growth(_age);
    s.plantGrowth = g;
    final recs =
        PieceRecords.plantRecords(carried ? _localOf(b) : b, s.piece, def, g);
    final all = Float32List(recs.length * recs.first.$2.length);
    for (var i = 0; i < recs.length; i++) {
      all.setAll(i * recs.first.$2.length, recs[i].$2);
    }
    if (carried) {
      v.putManyCarried(b.id, -s.piece.id, all, recs.length,
          shadow: s.shadow, born: s.born);
    } else {
      v.putMany(-s.piece.id, all, recs.length, shadow: s.shadow, born: s.born);
    }
  }

  // ── Obras que viajan sobre un titán (`colosales.md` §11.3) ─────────

  /// La copia de cada obra que viaja con el marco local (origen, x, y, z):
  /// sus registros y choques se arman ahí.
  final Map<int, BuildBase> _localBases = {};

  /// Lo que choca de cada obra que viaja, en su marco local.
  final Map<int, Float32List> _carriedSolids = {};

  BuildBase _localOf(BuildBase b) => _localBases[b.id] ??= BuildBase(
        b.id,
        vm.Vector3.zero(),
        vm.Vector3(0, 1, 0),
        b.name,
        carrier: b.carrier,
        east: vm.Vector3(1, 0, 0),
      );

  /// Si hay una obra que viaja sobre [carrier] (la especie del titán).
  bool hasCarried(String carrier) =>
      _state.bases.values.any((b) => b.carrier == carrier);

  /// El titán [carrier] se movió: su obra toma el marco nuevo (centro,
  /// arriba y x en el mundo). Lo llama el titán cada cuadro, después de
  /// caminar, así las piezas, los pisos y el martillo no se atrasan.
  void moveCarrier(
      String carrier, vm.Vector3 center, vm.Vector3 up, vm.Vector3 east) {
    for (final b in _state.bases.values) {
      if (b.carrier != carrier) continue;
      b.frame.moveTo(center, up, east);
      final f = b.frame;
      _view?.carry(
        b.id,
        vm.Matrix4.columns(
          vm.Vector4(f.east.x, f.east.y, f.east.z, 0),
          vm.Vector4(f.up.x, f.up.y, f.up.z, 0),
          vm.Vector4(f.north.x, f.north.y, f.north.z, 0),
          vm.Vector4(f.center.x, f.center.y, f.center.z, 1),
        ),
      );
      _placeCarriedSolids(b);
    }
  }

  /// Pasa lo que choca de la obra que viaja [b] de su marco al mundo.
  void _placeCarriedSolids(BuildBase b) {
    final local = _carriedSolids[b.id];
    if (local == null) return;
    game.flightWorld.obstacles
        .put(('base', b.id), PieceRecords.carrySolids(local, b.frame));
  }

  /// Funda la obra del lomo del titán [carrier] recién domado, con su
  /// marco ahora (la sala la valida: una por titán).
  void foundCarried(String carrier, String name, vm.Vector3 center,
      vm.Vector3 up, vm.Vector3 east) {
    if (hasCarried(carrier)) return;
    _request({
      'k': 'fundar_lomo',
      'lomo': carrier,
      'nombre': name,
      'c': buildVecJson(center),
      'u': buildVecJson(up),
      'e': buildVecJson(east),
    });
  }

  // ── Pedidos y cambios (§12) ────────────────────────────────────────

  // ── Obras grandes (`obras_grandes.md`): solo el anfitrión ──────────

  /// Hace [req] a nombre de la obra. Lo que cambió, vacío si no se pudo.
  List<Map<String, Object?>> _asWork(Map<String, Object?> req) {
    final s = coop.session;
    if (s != null && !s.isHost) return const [];
    final changes =
        _authority.handle({...req, 'j': BuildState.worksAuthor}, _age);
    if (changes.isEmpty) return changes;
    _applyAll(changes);
    s?.sendGame({'k': 'f9cambios', 'c': changes});
    return changes;
  }

  /// Funda una obra en [at] con [piece] en el medio, a [h] del suelo.
  ({int base, int piece})? foundWork(vm.Vector3 at, String piece, double h) {
    final got = _asWork({
      'k': 'proyectar',
      'fb': {'c': buildVecJson(at), 'u': buildVecJson(at.normalized())},
      'nombre': 'Torre del hilo',
      'p': [
        [piece, 0.0, 0.0, h, 0.0],
      ],
    });
    final plan = got.where((c) => c['k'] == 'proyectado').firstOrNull;
    if (plan == null) return null;
    final base = (plan['b'] as num).toInt();
    if (!raiseWork((plan['i'] as num).toInt(), 0)) return null;
    return (base: base, piece: _state.piecesOf(base).first.id);
  }

  bool projectWork(int base, String name, List<List<Object>> rows) =>
      _asWork({'k': 'proyectar', 'b': base, 'nombre': name, 'p': rows})
          .isNotEmpty;

  /// Sube la pieza [index] del andamio [scaffold]: la pagó la obra.
  bool raiseWork(int scaffold, int index) {
    final sc = _state.scaffolds[scaffold];
    final p = sc?.pending[index];
    if (sc == null || p == null) return false;
    return _asWork({
      'k': 'construir',
      'b': sc.base,
      'o': p.type,
      'x': p.x,
      'z': p.z,
      'h': p.h,
      'g': p.yaw,
      'a': [scaffold, index],
      'inv': p.type == Pieces.corazonTorre
          ? const <String, int>{}
          : Pieces.of(p.type)!.cost,
      'cofres': const <String, Object>{},
    }).isNotEmpty;
  }

  /// Saca del andamio una pieza que no entra.
  void dropWork(int scaffold, int index) =>
      _asWork({'k': 'quitar_pendiente', 'i': scaffold, 'x': index});

  void _request(Map<String, Object?> req) {
    final r = {...req, 'j': _me};
    final s = coop.session;
    if (s == null || s.isHost) {
      final changes = _authority.handle(r, _age);
      _applyAll(changes);
      if (s != null && changes.isNotEmpty) {
        s.sendGame({'k': 'f9cambios', 'c': changes});
      }
      if (changes.isEmpty) _refused(r);
    } else {
      s.sendGame({'k': 'f9pedido', 'r': r});
    }
  }

  void _refused(Map<String, Object?> r) {
    if (r['k'] == 'cofre') _pendingDeposit.remove(r['o']);
    switch (r['k']) {
      case 'construir':
        camp.say('No se pudo colocar');
      case 'deshacer':
        camp.say('No se pudo deshacer');
    }
  }

  void _applyAll(List<Map<String, Object?>> changes) {
    for (final c in changes) {
      final s = (c['s'] as num?)?.toInt();
      if (s != null && s <= _state.seq) continue;
      _apply(c);
    }
  }

  void _apply(Map<String, Object?> c) {
    final fx = _state.apply(c, me: _me);
    _worldDirty = true;
    if (c['k'] == 'cofre' && c['j'] == _me) {
      final id = c['o'] as String? ?? '';
      final n = (c['n'] as num?)?.toInt() ?? 0;
      if (n > 0) {
        final left = (_pendingDeposit[id] ?? 0) - n;
        left > 0 ? _pendingDeposit[id] = left : _pendingDeposit.remove(id);
      }
    }
    if (fx.spent.isNotEmpty) camp.spend(fx.spent);
    if (fx.gained.isNotEmpty) camp.receive(fx.gained);
    if (c['j'] == _me) {
      switch (c['k']) {
        case 'fundada':
          _activeBase = (c['b'] as num).toInt();
          // La del lomo la anuncia el titán (`colosales.md` §11.2).
          if (c['lomo'] == null) camp.say('Fundaste ${c['nombre']}');
        case 'deshecha':
          break;
      }
    }
    if (c['k'] == 'borrada' && _activeBase == (c['b'] as num?)?.toInt()) {
      _activeBase = null;
      if (active.value) toggleBuild();
    }
    revision.value++;
  }

  void _watchSession() {
    final s = coop.session;
    if (identical(s, _sessionSeen)) return;
    _sessionSeen = s;
    if (s == null) {
      _gotWorld = false;
      return;
    }
    if (!s.isHost) {
      _gotWorld = false;
      // Con la versión de obra: una v2 y una v3 no se mezclan
      // (`construccion_v3.md` §9).
      s.sendGame({
        'k': 'f9hola',
        'j': '${s.localId}',
        'v': BuildState.formatVersion,
      });
    }
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !k.startsWith('f9')) return false;
    final s = coop.session;
    if (s == null) return true;
    switch (k) {
      case 'f9pedido':
        if (!s.isHost) return true;
        final r = (d['r'] as Map?)?.cast<String, Object?>();
        if (r == null) return true;
        final changes = _authority.handle({...r, 'j': '$from'}, _age);
        _applyAll(changes);
        if (changes.isNotEmpty) s.sendGame({'k': 'f9cambios', 'c': changes});
      case 'f9cambios':
        if (s.isHost) return true;
        _applyAll([
          for (final c in (d['c'] as List?) ?? const [])
            (c as Map).cast<String, Object?>(),
        ]);
      case 'f9hola':
        if (!s.isHost) return true;
        if (d['v'] != BuildState.formatVersion) return true;
        s.sendGame({'k': 'f9mundo', 'para': '$from', 'w': _state.toJson()});
      case 'f9mundo':
        if (s.isHost || d['para'] != '${s.localId}' || _gotWorld) return true;
        _gotWorld = true;
        _resetState();
        final w = (d['w'] as Map?)?.cast<String, Object?>();
        if (w != null) _state.loadJson(w);
    }
    return true;
  }
}
