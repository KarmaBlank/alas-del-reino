import 'dart:io';
import '../../../core/input/held_keys.dart';
import '../../../core/gpu/pooled_geometry.dart';
import '../../../core/perf/mem_log.dart';
import 'dart:convert';
import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter/gestures.dart';
import 'package:flutter/services.dart';
import 'package:flutter_scene/scene.dart';
import 'package:material_ui/material_ui.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/native_loading.dart';
import '../../worlds/presentation/world_switch_probe.dart';
import '../../../core/session/test_mode.dart';
import '../../../core/ui/typing_guard.dart';
import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../colossi/domain/protected_zones.dart';
import '../../colossi/domain/terrain_cost_map.dart' show ProtectedZone;
import '../../colossi/domain/titan_bond.dart';
import '../../colossi/presentation/colossus_controller.dart';
import '../../colossi/presentation/titan_panel.dart';
import '../../../app/app_version.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../mount/domain/bird_genome.dart';
import '../../mount/domain/mount_stamina.dart';
import '../../coop/presentation/coop_panels.dart';
import '../../map/domain/map_marks.dart';
import '../../map/presentation/map_controller.dart';
import '../../map/presentation/map_photo.dart';
import '../../map/presentation/map_views.dart';
import '../../digging/presentation/dig_controller.dart';
import '../../digging/presentation/dig_hint_view.dart';
import '../../race/presentation/altar_panel.dart';
import '../../race/presentation/race_hud.dart';
import '../../race/presentation/race_controller.dart';
import '../../race/presentation/track_controller.dart';
import '../../scenery/presentation/rock_photo.dart';
import '../../sky/presentation/cloud_photo.dart';
import '../../weather/presentation/wind_photo.dart';
import '../../weather/presentation/leaf_drift_renderer.dart';
import '../../sky/presentation/sky_photo.dart';
import '../../trailer/presentation/trailer_capture.dart';
import '../../trailer/presentation/trailer_director.dart';
import '../../threads/domain/thread_powers.dart';
import '../../threads/presentation/hilos_photo.dart';
import '../../creatures/presentation/doma_ganada_photo.dart';
import '../../raft/presentation/balsa_photo.dart';
import '../../raft/presentation/raft_controller.dart';
import '../../threads/presentation/thread_controller.dart';
import '../../dungeons/presentation/dungeon_controller.dart';
import '../../dungeons/presentation/templo_photo.dart';
import '../../villages/presentation/arena_controller.dart';
import '../../loop/presentation/loop_controller.dart';
import '../../loop/presentation/loop_hud.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../camp/presentation/hacha_photo.dart';
import '../../camp/presentation/copa_photo.dart';
import '../../planet/presentation/olas_photo.dart';
import '../../camp/presentation/bosque_photo.dart';
import '../../camp/presentation/pareja_photo.dart';
import '../../camp/presentation/flora_photo.dart';
import '../../camp/presentation/piedra_photo.dart';
import '../../villages/presentation/casas_photo.dart';
import '../../villages/presentation/pueblo_photo.dart';
import '../../fishing/presentation/nado_photo.dart';
import '../../cooking/presentation/cocina_photo.dart';
import '../../fishing/presentation/tension_photo.dart';
import '../../flight/presentation/vadeo_photo.dart';
import '../../flight/presentation/correr_photo.dart';
import '../../mount/presentation/bird_photo.dart';
import '../../camp/presentation/filo_photo.dart';
import '../../camp/presentation/tala_photo.dart';
import '../../inventory/presentation/recipe_photo.dart';
import '../../inventory/presentation/inventory_ui.dart';
import '../../creatures/presentation/doma_photo.dart';
import '../../creatures/presentation/companion_wheel_view.dart';
import '../../creatures/presentation/codex_view.dart';
import '../../creatures/presentation/codex_hints_controller.dart';
import '../../creatures/presentation/codex_hints_view.dart';
import '../../creatures/presentation/codice_photo.dart';
import '../../creatures/presentation/taming_view.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../combat/presentation/golpe_photo.dart';
import '../../combat/presentation/arrow_photo.dart';
import '../../combat/presentation/bow_photo.dart';
import '../../combat/presentation/spell_photo.dart';
import '../../combat/presentation/combat_controller.dart';
import '../../combat/presentation/comida_clic_photo.dart';
import '../../camp/presentation/semillas_photo.dart';
import '../../player/presentation/caida_photo.dart';
import '../../creatures/presentation/monturas_photo.dart';
import '../../player/presentation/mano_photo.dart';
import '../../combat/presentation/combat_hud.dart';
import '../../villages/presentation/village_controller.dart';
import '../../villages/presentation/village_view.dart';
import '../../flight/data/camera_settings_store.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/presentation/flight_keyboard.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../flight/presentation/gamepad_input.dart';
import '../../flight/presentation/mouse_capture.dart';
import '../../planet/domain/planet_config.dart';
import '../../voxels/presentation/voxel_lab_page.dart';
import '../domain/render_quality.dart';
import 'key_notice.dart';
import 'perf_probe.dart';
import 'world_game.dart';
import '../../sky/presentation/cel_style.dart';
import '../../update/data/update_service.dart';
import '../../update/presentation/update_controller.dart';
import '../../update/presentation/update_corner.dart';
import '../../wildlife/presentation/wild_controller.dart';
import '../../wildlife/presentation/wild_hud.dart';
import '../../audio/presentation/game_sounds.dart';
import '../../audio/presentation/music_controller.dart';
import '../../building/domain/build_state.dart';
import '../../creatures/domain/gear.dart' show GearBody, GearItems;
import '../../building/presentation/postes_photo.dart';
import '../../building/presentation/building_controller.dart';
import '../../building/presentation/build_catalog.dart';
import '../../building/presentation/building_ui.dart';
import '../../energy/presentation/energia_photo.dart';
import '../../belts/presentation/belts_controller.dart';
import '../../belts/presentation/cintas_photo.dart';
import '../../energy/presentation/energy_controller.dart';
import '../../works/presentation/obra_photo.dart';
import '../../works/presentation/works_controller.dart';
import '../../stations/presentation/station_controller.dart';
import '../../guide/domain/first_tips.dart';
import '../../stations/domain/station_state.dart';
import '../../stations/domain/tool_tiers.dart';
import '../../stations/presentation/tiers_photo.dart';
import '../../building/presentation/gear_photo.dart';
import '../../wildlife/presentation/fauna_photo.dart';
import '../../creatures/presentation/pulido_photo.dart';
import '../../stations/presentation/station_panel.dart';
import '../../digging/domain/dig_materials.dart';
import '../../farm/domain/farm_items.dart';
import '../../farm/presentation/recruit_probe.dart';
import '../../stations/presentation/posts_probe.dart';
import '../../farm/presentation/farm_controller.dart';
import '../../fire/presentation/fire_controller.dart';
import '../../scenery/presentation/obstacle_debug_view.dart';
import '../../farm/presentation/farm_ui.dart';
import '../../creatures/domain/codex_research.dart';
import '../../creatures/domain/codex_hints.dart';
import '../../creatures/domain/creature_family.dart' show speciesByNumber;
import '../../map/domain/map_places.dart';
import '../../villages/domain/village.dart' show Village, VillageKind;
import '../../creatures/domain/planet_diary.dart';
import '../../map/domain/map_grid.dart' show MapGrid;
import '../../guide/domain/guide.dart';
import '../../guide/presentation/guide_controller.dart';
import '../../guide/presentation/guide_photo.dart';
import '../../guide/presentation/muneco_photo.dart';
import '../../guide/presentation/guide_views.dart';
import '../../guide/presentation/practice_controller.dart';
import '../../interaction/domain/aim_dot.dart';
import '../../interaction/presentation/aim_dot_view.dart';
import '../../interaction/presentation/bird_offer.dart';
import '../../farm/domain/craft_trips.dart';
import '../../farm/domain/helper_jobs.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';
import '../../inventory/presentation/loot_feed_view.dart';
import '../../liquid/presentation/liquid_controller.dart';
import '../../menu/domain/pause_menu.dart';
import '../../menu/domain/character_sheet.dart';
import '../../menu/presentation/character_view.dart';
import '../../menu/presentation/pause_menu_controller.dart';
import '../../menu/presentation/pause_menu_view.dart';
import '../../menu/presentation/window_focus.dart';
import '../../planet/presentation/lake_photo.dart';
import '../../worlds/presentation/worlds.dart';
import '../../devtools/domain/dev_tools.dart';
import '../../devtools/presentation/dev_tools_panel.dart';
import '../../flight/domain/flight_physics.dart';
import '../../creatures/domain/planet_codex.dart';
import '../../../core/display/draw_distance.dart';

/// Pantalla principal: volar sobre el planeta, o verlo desde órbita (Tab).
class WorldPage extends StatefulWidget {
  /// `--foto-dev <carpeta>` (`herramientas_dev.md` §7).
  /// Solo pruebas (`--entrar`): cierra el inicio al cargar, para manejar
  /// el juego con teclas de verdad (`ui.md` §13.8.1).
  static bool autoEnter = false;

  static String? devPhotoDir;

  const WorldPage({super.key});

  @override
  State<WorldPage> createState() => _WorldPageState();
}

class _WorldPageState extends State<WorldPage> {
  final WorldGame _game = WorldGame();
  final math.Random _random = math.Random();
  final MouseCapture _mouse = MouseCapture();

  /// La ventana sin foco (`ui.md` §13.8): se suelta lo que se mantenía, el
  /// mundo se detiene en solo y el render baja a 10 cuadros por segundo.
  late final WindowFocus _window = WindowFocus(onLost: _releaseAll);

  /// Las pruebas y la medición corren sin foco (monitor 2): no se pausan,
  /// salvo con `ALAS_FOCO=1` (para probar esto mismo).
  static final bool _awayPauses =
      (!TestMode.on && !WorldGame.autopilot) ||
          Platform.environment['ALAS_FOCO'] == '1';

  /// Si la ventana está afuera y eso cuenta.
  bool get _away => _awayPauses && !_window.focused.value;

  /// Al perder el foco ([WindowFocus] ya pasó las teclas a viejas con
  /// `HeldKeys.forgetAll`): se suelta todo lo que se mantenía.
  void _releaseAll() {
    _creatures.setBondHeld(false);
    _creatures.releaseCompanionKey();
    if (_creatures.wheel.held) {
      _creatures.wheel.cancel();
      _creatures.wheelView.value = null;
    }
    _game.crouchHeld = false;
    FlightPhysics.devFlyDown = false;
    _camp.interactUp();
    _farm.butcherUp();
  }

  void _onWindowFocus() {
    if (mounted && _awayPauses) setState(() {});
  }
  late final CoopController _coop = CoopController(_game);

  /// El buscador de versiones (lo comparten la esquina del inicio y el
  /// panel de ajustes).
  late final UpdateController _updates = UpdateController(
      GitHubUpdateService(currentVersion: appVersion, beforeExit: _coop.leave));

  /// Carreras aéreas (`coop_loop.md` §3): C arma una.
  late final RaceController _race = RaceController(_game, _coop);

  /// Pistas de tierra y agua, cristales y altar
  /// (`carreras_tierra_agua.md`): se engancha a [_race].
  late final TrackController _tracks = TrackController(
    _game,
    _race,
    mountKind: () => _creatures.riding
        ? _creatures.party.out?.genome.species.mount
        : null,
    mountKey: () => _creatures.riding
        ? 'c${_creatures.party.out?.genome.seed}'
        : 'ave',
    say: (t) => _camp.say(t),
  );
  // Después de las carreras: encadena su escucha de eventos de la sala.
  late final LoopController _loop = LoopController(_game, _coop, race: _race)
    // La brisa es de cualquier voladora (`fauna_por_planeta.md` §5).
    ..hasFlyer = () =>
        _creatures.hasBird ||
        _creatures.party.party.any((c) => GearBody.of(c.species).flies);

  /// Recursos, inventario, fogata y noche (`recursos.md`).
  late final CampController _camp = CampController(_game, _coop);

  /// Caza, trampas, pesca, buceo y comidas (`pesca_y_cocina.md`).
  late final WildController _wild = WildController(_game, _camp, _coop)
    ..offerToCreature = _creatures.offerFood;

  /// Picar y rearmar el terreno con voxels (`picar.md`).
  late final DigController _dig = DigController(_game, _coop, _camp);
  late final LiquidController _liquid =
      LiquidController(_game, _coop, _camp, _dig);
  final StreamController<PanelCommand> _panel =
      StreamController<PanelCommand>.broadcast();
  bool _padHolding = false, _padUse = false;

  /// Criaturas, doma y Códice (`criaturas.md`): J, H, V y X.
  late final CreatureController _creatures = CreatureController(_game)
    ..carried = ((id) => _camp.inventory.count(id))
    ..onMagic = _creatureMagic
    // Acariciar: la mano se estira (`criaturas.md` §17.10.5).
    ..onPet = _camp.handTouch
    ..onResearch = _researchDone
    ..onMilestone = _researchMilestone;

  /// Una tarea del Códice cumplida (`codice_v2.md` §1.2): aviso arriba.
  void _researchDone(TaskDone d) {
    final s = d.species;
    _camp.say('Códice · ${s.name}: ${CodexResearch.doneLine(s, d.task)} (+1)');
    if (d.studied) {
      _camp.say('${s.name} estudiada ★');
      // Su pieza rara de equipo, si tiene (`fauna_por_planeta.md` §5).
      final p = GearItems.forSpecies(s.number);
      if (p != null) {
        _camp.say('Equipo raro: ${p.name}, solo para ${s.name}');
        _camp.receive({p.id: 1});
      }
    }
  }

  /// Las pistas cercanas del Códice (`codice_v2.md` §3): en el lugar de
  /// la guía cuando ya terminó.
  late final CodexHintsController _hints = CodexHintsController(
    creatures: _creatures,
    me: () => _game.planetSeed == null
        ? null
        : _game.localState.active.position,
    enabled: () =>
        _guide.idle || CodicePhoto.dir != null,
    legends: _hintLegends,
    seed: () => _game.planetSeed,
  );

  /// La página «Diario» del libro (`codice_v2.md` §4).
  PlanetDiaryData _diary() {
    final seed = _game.planetSeed ?? 0;
    final survey = _hints.survey;
    final world = _villages.world;
    final progress = _villages.progress;
    final towns = [
      for (final v in world?.villages ?? const <Village>[])
        if (v.kind != VillageKind.camp) v.id,
    ];
    final me = _game.localState.active.position;
    final homes = _creatures.codex.hasReward(ResearchReward.legendHint)
        ? [
            for (final h in _hintLegends())
              '${h.text} ${CodexHints.bearingName(me, h.at)} '
                  '(${CodexHints.distanceLabel(h.at.distanceTo(me))})',
          ]
        : const <String>[];
    return (
      seed: seed,
      name: PlanetNames.of(seed),
      possible: survey?.possible,
      surveyProgress: survey?.progress ?? 0,
      exploredCells: _map.explored.value,
      totalCells: 6 * MapGrid.n * MapGrid.n,
      shrinesAwake: _loop.shrineCount,
      villagesVisited: towns.where(progress.visited.contains).length,
      villagesTotal: towns.length,
      legendsSeen: progress.legendSeen.length,
      legendsDefeated: progress.legendDefeated.length,
      legendsTotal: world?.legendHomes.length ?? 0,
      legendHomes: homes,
    );
  }

  /// Lo que el mapa grande anota solo: donde ya entraste
  /// (`mapa_y_marcas.md` §5.3).
  List<MapPlace> _mapPlaces() => MapPlaces.of(
    villages: _villages.world?.villages ?? const [],
    visited: _villages.progress.visited,
    shrines: _loop.awakeShrines(),
  );

  /// Las moradas de los legendarios sin vencer (con su hito, §2).
  List<HintPlace> _hintLegends() {
    final world = _villages.world, config = _game.config;
    if (world == null || config == null) return const [];
    return [
      for (final h in world.legendHomes)
        if (!_villages.progress.legendDefeated.contains(h.number))
          (
            text: '${speciesByNumber(h.number)?.name ?? 'Un legendario'} vive',
            at: h.direction.normalized() * config.radius,
          ),
    ];
  }

  /// El premio de un hito de investigación (`codice_v2.md` §2).
  void _researchMilestone(ResearchMilestone m) {
    final why = 'Códice: ${m.points} puntos';
    switch (m.reward) {
      // Herramientas de tier ya hechas (`progresion_y_automatizacion.md`
      // §2.2): sirven sin ave ni montura.
      case ResearchReward.copperPick:
        _camp.say('$why · ${CodexResearch.rewardLabel(m.reward)}');
        _camp.receive({ToolTiers.picoCobre: 1});
      case ResearchReward.ironFarmTools:
        _camp.say('$why · ${CodexResearch.rewardLabel(m.reward)}');
        _camp.receive({ToolTiers.azadaHierro: 1, ToolTiers.regaderaHierro: 1});
      case ResearchReward.amuletRecipes:
        _camp.say(why);
        _camp.learnRecipes(GearItems.amulets);
      case ResearchReward.rareCoat || ResearchReward.legendHint:
        _camp.say('$why · ${CodexResearch.rewardLabel(m.reward)}');
    }
  }

  /// La magia de guardar, domar o invocar (`criaturas.md` §7.1.1), con
  /// las partículas de la fase 3.
  void _creatureMagic(
    vm.Vector3 body,
    double radius,
    vm.Vector3 hand, {
    required bool absorb,
    required int color,
  }) =>
      _camp.campView?.particles.magic(
        body,
        radius,
        hand,
        absorb: absorb,
        color: color,
      );

  /// Peleas por fases en zona y su coop (`combate.md`): 1–6, Intro, clic.
  late final CombatController _combat =
      CombatController(_game, _coop, _creatures, _camp);

  /// El fuego que se propaga y prende flechas (`fuego.md`).
  late final FireController _fire = FireController(_game, _camp);

  /// Aldeas, entrenadores, liga y legendarios (`aldeas_y_liga.md`).
  late final VillageController _villages = VillageController(
    _game,
    inventory: () => _camp.inventory,
    creatures: _creatures,
  );

  /// Arenas de duelos junto a las aldeas (`carreras_tierra_agua.md` §6).
  late final DungeonController _dungeons = DungeonController(
    game: _game,
    coop: _coop,
    camp: _camp,
    villages: _villages,
    creatures: _creatures,
    combat: _combat,
    fire: _fire,
    dig: _dig,
  );
  late final ArenaController _arenas =
      ArenaController(_game, _villages, say: (t) => _camp.say(t));
  final FocusNode _focus = FocusNode();

  /// La tortuga colosal del continente de inicio (`colosales.md` §7).
  late final ColossusController _colossus = ColossusController(
    _game,
    villages: () => _villages.world,
    scare: _wild.scareFrom,
    // Lo que los jugadores construyeron: el rumbo lo esquiva (§9.2).
    keepouts: () => [
      // La obra del lomo de un titán viaja: no es una zona fija (§11.3).
      for (final b in _building.state.bases.values)
        if (b.carrier == null)
          ProtectedZone.at(
            b.center.normalized(),
            _building.state.radiusOf(b.id) + ProtectedZones.margin,
          ),
      for (final p in _camp.placed)
        ProtectedZone.at(p.position.normalized(), ProtectedZones.margin),
    ],
    // El ¡pum! de cada pisada, más suave lejos (`colosales.md` §9.5).
    step: (d, s) => GameSounds.colossusStep(distance: d, size: s),
    // La gente del pueblo del lomo habla como en las aldeas (§10.1).
    talk: (v, p) => _villages.talkTo(v, p),
    // Los titanes: la sala, los avisos y la obra del lomo (§11).
    coop: _coop,
    say: (t) => _camp.say(t),
    carried: (k, c, u, e) => _building.moveCarrier(k, c, u, e),
    foundBase: (k, n, c, u, e) => _building.foundCarried(k, n, c, u, e),
  );

  /// La música sintetizada (`audio.md` §8).
  late final MusicController _music =
      MusicController(_game, fighting: () => _combat.busy);

  /// Bases, construcción, viaje rápido y equipo del ave (`construccion.md`).
  late final BuildingController _building =
      BuildingController(_game, _coop, _camp, _creatures);

  /// Granja: huerta, animales, corral y ayudantes (`granja.md`).
  /// Estaciones de crafteo y sus colas (`estaciones.md`).
  late final StationController _stations =
      StationController(_game, _coop, _camp, _building);

  late final FarmController _farm =
      FarmController(_game, _coop, _camp, () => _building.state);

  /// Primeros pasos y panel de controles (`guia.md`).
  late final GuideController _guide = GuideController(
    riderPosition: () {
      final s = _game.localState;
      return s.mounted ? null : s.rider.position;
    },
    snapshot: (walked) {
      final inv = _camp.inventory;
      if (_camp.open.value) _bagOpened = true;
      return GuideSnapshot(
        walked: walked,
        items: inv.slots.fold(0, (n, s) => n + (s?.count ?? 0)),
        bagOpened: _bagOpened,
        settled: inv.count(Items.hacha) > 0 ||
            inv.count(Items.fogata) > 0 ||
            _camp.placed.any((p) => p.type == Items.fogata),
      );
    },
    facts: () {
      if (_game.planetLoading || _showStart) return null;
      final s = _game.localState, inv = _camp.inventory;
      final hour = _game.hour.value;
      return TipFacts(
        has: (id) => inv.count(id) > 0,
        held: inv.slots[_camp.selected.value]?.id,
        fighting: _combat.busy,
        health: _game.health.fraction,
        bonded: _creatures.codex.bondedSpecies,
        riding: _game.onCreature,
        flying: s.mounted && !s.bird.body.isGrounded,
        powers: _loop.powers,
        night: hour >= 19.5 || hour < 5,
        bases: _building.baseCount,
        stations: _stationCount(),
        villages: _villages.progress.visited.length,
      );
    },
  );

  /// Ya abrió la mochila en esta sesión (paso 2 del inicio).
  bool _bagOpened = false;

  /// Cuántas estaciones hay puestas; se recuenta solo si cambió la obra.
  int _stationCount() {
    final b = _building.state;
    if (b.revision != _stationsAt) {
      _stationsAt = b.revision;
      _stationsSeen = [
        for (final id in b.pieces.keys)
          if (StationState.stationOf(b, id) != null) id,
      ].length;
    }
    return _stationsSeen;
  }

  int _stationsAt = -1, _stationsSeen = 0;

  /// El claro de práctica y su armero (`tutorial_combate.md`).
  late final PracticeController _practice = PracticeController(
    game: _game,
    combat: _combat,
    camp: _camp,
    guide: _guide,
  );

  /// El gancho y el planeo del viajero (`santuarios_y_mazmorras.md` §3).
  late final ThreadController _threads = ThreadController(
    _game,
    powers: () => TestMode.on ? ThreadPowers.full : _loop.powers,
    groundHit: _dig.raycastFar,
    prey: _creatures.hookPrey,
    hands: () => _camp.hands,
    friends: () => _coop.friends,
  );

  /// Molinos, hilo, taladros y vetas (`energia_y_maquinas.md`).
  late final EnergyController _energy = EnergyController(
    game: _game,
    coop: _coop,
    camp: _camp,
    building: _building,
    stations: _stations,
    villages: _villages,
    handAt: () => _threads.handAt(0),
  );

  /// Las cintas con su carga (`cintas.md`).
  late final BeltsController _belts = BeltsController(
    game: _game,
    coop: _coop,
    camp: _camp,
    building: _building,
    energy: _energy,
    handAt: () => _threads.handAt(0),
    rockAt: (p) => _dig.solidAt(p),
  );

  /// Las torres del hilo (`obras_grandes.md`).
  late final WorksController _works = WorksController(
    game: _game,
    coop: _coop,
    camp: _camp,
    building: _building,
    villages: _villages,
    energy: _energy,
  );

  /// Las balsas y su viento (`balsa_y_viento.md`).
  late final RaftController _rafts = RaftController(_game, _building, _coop);

  /// El mapa, la cartografía, las marcas y el catalejo
  /// (`mapa_y_marcas.md`).
  late final MapController _map = MapController(_game, _camp)
    ..say = _camp.say
    ..placesSource = _mapPlaces;

  /// El control (Xbox, PlayStation…), junto con el teclado.
  late final GamepadInput _pad = GamepadInput(onAction: _onPad);

  void _onPad(PadAction action) {
    if (!mounted || _showStart) return;
    // Menú de pausa abierto (`ui.md` §13.2): Start/B cierra o vuelve,
    // la cruceta elige y A entra.
    if (_menu.open) {
      final key = switch (action) {
        PadAction.menu || PadAction.cancel => LogicalKeyboardKey.escape,
        PadAction.up => LogicalKeyboardKey.arrowUp,
        PadAction.down => LogicalKeyboardKey.arrowDown,
        PadAction.left => LogicalKeyboardKey.arrowLeft,
        PadAction.right => LogicalKeyboardKey.arrowRight,
        PadAction.interact || PadAction.confirm => LogicalKeyboardKey.enter,
        _ => null,
      };
      if (key != null) _menuKey(key);
      return;
    }
    switch (action) {
      case PadAction.interact:
        if (_camp.open.value) {
          _panel.add(PanelCommand.split);
        } else if (_interact()) {
          _padHolding = true;
        }
      case PadAction.power:
        // Y: poder en carrera; si no, el inventario (`recursos.md` §8.3).
        _race.active ? _race.usePower() : _toggleInventory();
      case PadAction.slap:
        _race.slap();
      case PadAction.race:
        // View abandona; se larga cruzando el rayo (`coop_loop.md` §3.1).
        _race.abandon();
      case PadAction.newRace:
        _race.newRace();
      case PadAction.menu:
        if (_game.mode.value == ViewMode.flight) _openMenu();
      case PadAction.dodge:
        if (_combat.canDodge) _game.dodge();
      case PadAction.up:
        _camp.open.value ? _panel.add(PanelCommand.up) : _camp.toggleTorch();
      case PadAction.down:
        if (_camp.open.value) _panel.add(PanelCommand.down);
      case PadAction.left:
        _camp.open.value
            ? _panel.add(PanelCommand.left)
            : _camp.select((_camp.selected.value + 7) % 8);
      case PadAction.right:
        _camp.open.value
            ? _panel.add(PanelCommand.right)
            : _camp.select((_camp.selected.value + 1) % 8);
      case PadAction.confirm:
        if (_camp.open.value) _panel.add(PanelCommand.confirm);
      case PadAction.cancel:
        _camp.open.value ? _toggleInventory() : _camp.cancel();
    }
  }

  /// Abre o cierra el inventario: suelta el mouse al abrir y lo vuelve a
  /// capturar al cerrar si estaba capturado (`recursos.md` §8.3).
  bool _capturedBeforeInventory = false;
  void _toggleInventory() {
    if (!_camp.open.value) {
      _capturedBeforeInventory = _mouse.captured;
      _setCaptured(false);
    }
    _camp.toggleInventory();
    if (!_camp.open.value && _capturedBeforeInventory) _setCaptured(true);
    setState(() {});
  }

  void _onPadConnected() {
    final name = _pad.connected.value;
    _bannerTimer?.cancel();
    setState(() => _banner =
        name == null ? 'Control desconectado' : 'Control conectado: $name');
    _bannerTimer = Timer(const Duration(seconds: 4), () {
      if (mounted) setState(() => _banner = null);
    });
  }

  /// La pantalla de inicio (jugar solo, crear sala, unirse) sobre el mundo.
  /// Tras un cambio de mundo no: ya eligió dónde jugar (`mundos.md` §8.1).
  bool _showStart = !(Worlds.switches > 0 ||
      WorldGame.autopilot ||
      WorldGame.birdDemo ||
      BowPhoto.on ||
      ArrowPhoto.dir != null ||
      SpellPhoto.dir != null ||
      ColossusController.photoDir != null ||
      BuildingController.probe ||
      DigController.probe ||
      RockPhoto.dir != null ||
      TalaPhoto.dir != null ||
      WorldPage.devPhotoDir != null ||
      MunecoPhoto.dir != null ||
      FiloPhoto.dir != null ||
      DomaPhoto.dir != null ||
      ComidaClicPhoto.on != null ||
      ManoPhoto.on != null ||
      CaidaPhoto.on != null ||
      MonturasPhoto.on != null ||
      SemillasPhoto.on != null ||
      PiedraPhoto.dir != null ||
      FloraPhoto.dir != null ||
      BosquePhoto.dir != null ||
      ParejaPhoto.dir != null ||
      NadoPhoto.dir != null ||
      CorrerPhoto.dir != null ||
      HilosPhoto.dir != null ||
      EnergiaPhoto.dir != null ||
      ObraPhoto.dir != null ||
      CintasPhoto.dir != null ||
      TemploPhoto.dir != null ||
      GolpePhoto.dir != null ||
      BalsaPhoto.dir != null ||
      PostesPhoto.dir != null ||
      DomaGanadaPhoto.dir != null ||
      BirdPhoto.dir != null ||
      TensionPhoto.dir != null ||
      VadeoPhoto.dir != null ||
      CocinaPhoto.on != null ||
      CloudPhoto.dir != null ||
      WindPhoto.dir != null ||
      SkyPhoto.dir != null ||
      MapPhoto.dir != null ||
      LakePhoto.dir != null ||
      StationController.photoDir != null ||
      RecipePhoto.dir != null ||
      GuidePhoto.dir != null ||
      TiersPhoto.dir != null ||
      FaunaPhoto.on != null ||
      PulidoPhoto.on != null ||
      GearPhoto.dir != null ||
      CodicePhoto.dir != null ||
      RecruitProbe.dir != null ||
      PerfProbe.dir != null ||
      PostsProbe.dir != null ||
      CasasPhoto.dir != null ||
      PuebloPhoto.dir != null ||
      CopaPhoto.dir != null ||
      OlasPhoto.dir != null ||
      HachaPhoto.dir != null ||
      DigController.cavePhotoDir != null ||
      CoopController.autoCreate ||
      CoopController.autoJoin != null ||
      TrailerDirector.on);

  /// El tráiler (`trailer.md` §1): solo el mundo, sin HUD ni avisos.
  // Las fotos de titanes por planeta, también sin paneles
  // (`fauna_por_planeta.md` §7.1).
  List<Widget> _trailerScene(List<Widget> all) =>
      TrailerDirector.on || ColossusController.planetPhotos ||
              CopaPhoto.dir != null || OlasPhoto.dir != null
          ? all.take(1).toList()
          : all;

  /// El menú de pausa de Esc (`ui.md` §13).
  final PauseMenuController _menu = PauseMenuController();

  /// F4: el panel de desarrollo (viajero, ave, hora, cel shading); nunca
  /// sale solo (`ui.md` §13.4).
  bool _devPanel = false;

  /// El panel de herramientas de desarrollo (F9, `herramientas_dev.md`).
  bool _devTools = false;

  /// El aviso chico de abajo (HUD oculto, herramientas apagadas).
  final KeyNoticeController _notice = KeyNoticeController();

  /// La pestaña con que abre el panel (para `--foto-dev`).
  int _devTab = 0;

  /// Invitado en una sala: sin herramientas de desarrollo (§1).
  bool get _guest => _coop.session?.isHost == false;

  void _toggleDevTools() {
    setState(() => _devTools = !_devTools);
    if (_devTools) _setCaptured(false);
  }

  /// Un punto del suelo [ahead] u delante del jugador, y su frente.
  (vm.Vector3, vm.Vector3) _groundAhead(double ahead) {
    final rider = _game.localState.rider;
    final up = rider.position.normalized();
    var f = rider.forward - up * rider.forward.dot(up);
    if (f.length2 < 1e-8) f = up.cross(vm.Vector3(0, 1, 0));
    f.normalize();
    final d = (rider.position + f * ahead).normalized();
    return (d * _game.flightWorld.surfaceRadius(d), f);
  }

  late final DevHost _devHost = DevHost(
    give: (id, n) => _camp.receive({id: n}),
    spawnWild: (sp) {
      final (at, f) = _groundAhead(5);
      _creatures.devSpawnWild(sp, at + at.normalized() * 0.3, -f);
    },
    tame: _creatures.devTame,
    spawnAnimal: (a) {
      final (at, f) = _groundAhead(4);
      _wild.debugPlace(a, at, -f, id: 991000 + _devAnimals++, frozen: false);
    },
    hour: _game.hour,
    setHour: _game.setHour,
    setWeather: (i) => _game.weather?.force(i, _game.worldTime),
    goCave: _dig.devGoCave,
    goTitan: () => _colossus.testJump(dev: true),
    goVillage: () => _villages.testJump(dev: true),
    say: _camp.say,
  );
  int _devAnimals = 0;

  /// Abre el menú (Esc sin nada que cerrar): suelta el mouse.
  void _openMenu() {
    _setCaptured(false);
    _menu.escape();
  }

  /// Una entrada del menú que sale al juego (§13.2).
  Future<void> _onMenuChoice(PauseEntry e) async {
    switch (e) {
      case PauseEntry.resume:
        _setCaptured(true);
      case PauseEntry.map:
        // El mapa cartografiado (`mapa_y_marcas.md` §4); el planeta, Mayús+M.
        _map.open();
      case PauseEntry.inventory:
        _capturedBeforeInventory = true;
        if (!_camp.open.value) {
          _camp.toggleInventory();
          setState(() {});
        }
      case PauseEntry.codex:
        if (!_creatures.codexOpen.value) _creatures.toggleCodex();
      case PauseEntry.friends:
        setState(() => _showStart = true);
      case PauseEntry.saveQuit:
        _camp.saveNow();
        await _coop.leave();
        exit(0);
      case PauseEntry.options || PauseEntry.character:
        break;
    }
  }

  /// Teclas con el mapa abierto (`mapa_y_marcas.md` §4): M o Esc cierra,
  /// C centra, 1–6 eligen el ícono.
  void _mapKey(LogicalKeyboardKey key) {
    if (key == LogicalKeyboardKey.keyM || key == LogicalKeyboardKey.escape) {
      _map.close();
    } else if (key == LogicalKeyboardKey.keyC) {
      _map.recenter();
    } else {
      const digits = [
        LogicalKeyboardKey.digit1,
        LogicalKeyboardKey.digit2,
        LogicalKeyboardKey.digit3,
        LogicalKeyboardKey.digit4,
        LogicalKeyboardKey.digit5,
        LogicalKeyboardKey.digit6,
      ];
      final i = digits.indexOf(key);
      if (i >= 0) _map.icon.value = MarkIcon.values[i];
    }
  }

  /// Abrir el mapa suelta el ratón; cerrarlo lo vuelve a tomar.
  void _onMapOpen() {
    if (!mounted) return;
    _setCaptured(!_map.isOpen.value);
    setState(() {});
  }

  /// Teclas con el menú abierto: se queda con todas (§13.2).
  void _menuKey(LogicalKeyboardKey key) {
    final s = _menu.state;
    if (key == LogicalKeyboardKey.escape) {
      _menu.escape();
      if (!_menu.open) _setCaptured(true);
    } else if (key == LogicalKeyboardKey.arrowUp ||
        key == LogicalKeyboardKey.keyW) {
      if (s.screen == PauseScreen.main) _menu.move(-1);
    } else if (key == LogicalKeyboardKey.arrowDown ||
        key == LogicalKeyboardKey.keyS) {
      if (s.screen == PauseScreen.main) _menu.move(1);
    } else if (key == LogicalKeyboardKey.arrowLeft ||
        key == LogicalKeyboardKey.arrowRight) {
      if (s.screen == PauseScreen.options) {
        _menu.move(key == LogicalKeyboardKey.arrowLeft ? -1 : 1);
      }
    } else if (key == LogicalKeyboardKey.enter ||
        key == LogicalKeyboardKey.numpadEnter ||
        key == LogicalKeyboardKey.space) {
      if (s.screen == PauseScreen.main) {
        final out = _menu.choose(s.current);
        if (out != null) _onMenuChoice(out);
      }
    } else if (s.screen == PauseScreen.character && _digits.contains(key)) {
      // En Personaje, 1–8 cambian la mano como en el juego (§13.7).
      _camp.select(_digits.indexOf(key));
    }
  }

  /// Aviso del coop arriba al centro (p. ej. «El anfitrión cerró la sala»).
  String? _banner;
  Timer? _bannerTimer;
  String? _lastNotice;

  void _onCoopChange() {
    // Invitado: sin herramientas de desarrollo (`herramientas_dev.md` §1).
    if (_guest && (_devTools || DevTools.anyCheat)) {
      DevTools.reset();
      if (_devTools) setState(() => _devTools = false);
    }
    final notice = _coop.view.value.notice;
    if (notice == _lastNotice) return;
    _lastNotice = notice;
    if (notice == null || _showStart) return;
    _bannerTimer?.cancel();
    setState(() => _banner = notice);
    _bannerTimer = Timer(const Duration(seconds: 6), () {
      if (mounted) setState(() => _banner = null);
    });
  }

  void _closeStart() {
    setState(() => _showStart = false);
    _focus.requestFocus();
  }

  /// Las barras de abajo a la izquierda (vida, estamina, equipo): el panel
  /// de info termina encima de ellas.
  final GlobalKey _barsKey = GlobalKey();
  double _barsHeight = 150;

  /// Cuánto deja libre abajo el panel de info: la altura de las barras
  /// (medida en el cuadro anterior) + márgenes.
  double _barsReserve() {
    WidgetsBinding.instance.addPostFrameCallback((_) {
      final h = _barsKey.currentContext?.size?.height;
      if (h != null && mounted && (h - _barsHeight).abs() > 1) {
        setState(() => _barsHeight = h);
      }
    });
    return 18 + _barsHeight + 12;
  }

  /// El clic derecho está apretado (y ya se usó): no se usa dos veces si
  /// llega por más de un camino.
  bool _rightHeld = false;

  /// Clic derecho con el mouse capturado (no construyendo): bloquear o
  /// apuntar; si no es del combate, cancela (`recursos.md` §4.3).
  void _rightPress() {
    if (_rightHeld) return;
    _rightHeld = true;
    if (!_combat.challenge()) _camp.cancel();
  }

  /// Cada cuadro, el derecho leído de Windows (`combate.md` §4.4): con el
  /// mouse capturado Flutter puede perder el primer clic derecho o el que
  /// llega con el izquierdo apretado. Aprieta y suelta por los bordes.
  void _pollRight(ViewMode mode) {
    if (!_mouse.available || !_mouse.captured) return;
    final b = _mouse.buttons();
    if (b.right && !_rightHeld) {
      if (mode == ViewMode.flight && !_showStart && !_building.building) {
        _rightPress();
      }
    } else if (!b.right && _rightHeld) {
      _rightHeld = false;
      _combat.release(b.left ? kPrimaryMouseButton : 0);
    }
  }

  /// El izquierdo, como el derecho: leído de Windows cada cuadro con el
  /// mouse capturado (`ui.md` §13.8.1). Por eventos, con FPS bajos los
  /// clics llegaban segundos tarde, en cola, igual que las teclas.
  bool _leftHeld = false;

  void _pollLeft(ViewMode mode) {
    if (!_mouse.available || !_mouse.captured) return;
    final b = _mouse.buttons();
    if (b.left && !_leftHeld) {
      _leftHeld = true;
      if (mode == ViewMode.flight && !_showStart && !_menu.open) {
        if (_building.building) {
          _building.primary();
        } else if (!_combat.use()) {
          _camp.use();
        }
      }
    } else if (!b.left && _leftHeld) {
      _leftHeld = false;
      _combat.release(b.right ? kSecondaryMouseButton : 0);
      _building.release();
      if (mode == ViewMode.flight) _camp.useUp();
    }
  }

  /// C (agacharse, deslizarse) y H (vincularse) se mantienen: en Windows
  /// se leen cada cuadro del estado real (`ui.md` §13.8.1). Por eventos,
  /// con FPS bajos llegaban tarde y el deslizamiento fallaba. No en las
  /// pruebas (sus guiones los ponen a mano) ni escribiendo en un campo.
  bool get _holdsPolled => HeldKeys.latch.poll != null && !TestMode.on;
  bool _bondPolled = false;

  /// Jugando con el mouse capturado, las teclas sueltas (1–8, E, B…)
  /// llegan por el foco del juego. Si otro widget se lo quedó (un botón
  /// clicado, un panel que se cerró), el movimiento seguía y la barra no
  /// cambiaba (dueño 2026-12-18): se devuelve el foco cada cuadro, salvo
  /// escribiendo en un campo (`ui.md` §13.8.1).
  void _keepFocus() {
    if (!_mouse.captured || _showStart || _menu.open || _focus.hasFocus) {
      return;
    }
    if (TypingGuard.typingIn(except: _focus) != null) return;
    _focus.requestFocus();
  }

  /// Las teclas sueltas, sin la cola de eventos (`ui.md` §13.8.1).
  /// Solo letras, números, espacio y F1–F12: Esc, Enter, Tab y flechas siguen por
  /// eventos, porque los paneles con foco las usan primero.
  bool get _keysPolled => HeldKeys.latch.poll != null;
  bool _synthKey = false;
  final Set<LogicalKeyboardKey> _synthDown = {};
  static final Set<LogicalKeyboardKey> _synthKeys = {
    for (final k in HeldKeys.latch.polledKeys)
      if (k.keyLabel.length == 1 ||
          k == LogicalKeyboardKey.space ||
          // Esc y Tab también: con FPS bajos se quedaban en la cola y no
          // cerraban el inventario ni la cámara libre.
          k == LogicalKeyboardKey.escape ||
          k == LogicalKeyboardKey.tab ||
          (k.keyId >= LogicalKeyboardKey.f1.keyId &&
              k.keyId <= LogicalKeyboardKey.f12.keyId))
        k,
  };

  bool get _shiftDown => _keysPolled
      ? HeldKeys.isPressed(LogicalKeyboardKey.shiftLeft) ||
          HeldKeys.isPressed(LogicalKeyboardKey.shiftRight)
      : HardwareKeyboard.instance.isShiftPressed;

  bool get _ctrlDown => _keysPolled
      ? HeldKeys.isPressed(LogicalKeyboardKey.controlLeft) ||
          HeldKeys.isPressed(LogicalKeyboardKey.controlRight)
      : HardwareKeyboard.instance.isControlPressed;

  /// Cuándo leyó [_pollKeys] por última vez (ms de [_pollClock]).
  final Stopwatch _pollClock = Stopwatch()..start();
  int _pollAt = -1 << 30;

  /// [_pollKeys] corre ahora mismo: solo entonces se descartan los
  /// eventos de Flutter de sus teclas (si no, no llegaría nada).
  bool get _pollLive => _pollClock.elapsedMilliseconds - _pollAt < 250;

  void _pollKeys() {
    if (!_keysPolled) return;
    if (TypingGuard.typingIn(except: _focus) != null) {
      _pollAt = -1 << 30;
      return;
    }
    // Tras un hueco (sin foco, escribiendo) se toma lo apretado como
    // ya visto: el Tab del Alt+Tab no abre el inventario al volver.
    final gap = !_pollLive;
    _pollAt = _pollClock.elapsedMilliseconds;
    if (gap) {
      _synthDown
        ..clear()
        ..addAll(_synthKeys.where(HeldKeys.isPressed));
      return;
    }
    _synthKey = true;
    try {
      for (final k in _synthKeys) {
        final now = HeldKeys.isPressed(k);
        if (now == _synthDown.contains(k)) continue;
        final phys = PhysicalKeyboardKey(k.keyId);
        if (now) {
          _synthDown.add(k);
          _onKey(_focus, KeyDownEvent(
              physicalKey: phys,
              logicalKey: k,
              timeStamp: Duration.zero));
        } else {
          _synthDown.remove(k);
          _onKey(_focus, KeyUpEvent(
              physicalKey: phys,
              logicalKey: k,
              timeStamp: Duration.zero));
        }
      }
    } finally {
      _synthKey = false;
    }
  }

  void _pollHolds() {
    _keepFocus();
    _pollKeys();
    if (!_holdsPolled) return;
    final free = !_showStart &&
        !_menu.open &&
        !_map.isOpen.value &&
        TypingGuard.typingIn(except: _focus) == null;
    _game.crouchHeld =
        free && HeldKeys.isPressed(LogicalKeyboardKey.keyC);
    _threads.held = free &&
        !_building.building &&
        !_ctrlDown &&
        (HeldKeys.isPressed(LogicalKeyboardKey.keyZ) ||
            _mouse.sideButton ||
            _pad.hook);
    final bond = free && HeldKeys.isPressed(LogicalKeyboardKey.keyH);
    if (bond != _bondPolled) {
      _bondPolled = bond;
      _creatures.setBondHeld(bond);
    }
  }

  /// Con el mouse capturado en Windows, el izquierdo va por [_pollLeft].
  bool get _leftPolled => _mouse.available && _mouse.captured;

  void _setCaptured(bool on) {
    if (on == _mouse.captured) return;
    on ? _mouse.capture() : _mouse.release();
    setState(() {});
  }

  @override
  void dispose() {
    _updates.dispose();
    _mouse.release();
    _bannerTimer?.cancel();
    _coop.view.removeListener(_onCoopChange);
    _threads.dispose();
    _rafts.dispose();
    _wild.dispose();
    _liquid.dispose();
    _dig.dispose();
    _camp.dispose();
    unawaited(_panel.close());
    _loop.dispose();
    _practice.dispose();
    _guide.dispose();
    _hints.dispose();
    _menu.dispose();
    _combat.dispose();
    _creatures.dispose();
    _dungeons.dispose();
    _arenas.dispose();
    _villages.dispose();
    _colossus.dispose();
    _map.isOpen.removeListener(_onMapOpen);
    _map.dispose();
    _farm.dispose();
    if (identical(BuildingOverlay.stationPanel, _stationPanel)) {
      BuildingOverlay.stationPanel = null;
    }
    _works.dispose();
    _belts.dispose();
    _energy.dispose();
    _stations.dispose();
    _building.dispose();
    _music.dispose();
    _tracks.dispose();
    _race.dispose();
    _pad.connected.removeListener(_onPadConnected);
    _window.focused.removeListener(_onWindowFocus);
    _window.dispose();
    _pad.dispose();
    unawaited(_coop.dispose());
    _focus.dispose();
    // El juego, al final: los sistemas ya soltaron lo suyo (`mundos.md`
    // §8.5).
    _game.dispose();
    super.dispose();
  }

  /// El panel de estaciones que puso esta página (`mundos.md` §8.5).
  Widget Function()? _stationPanel;

  bool _ready = false;
  bool _wasCaptured = false;
  bool _generating = false;
  Object? _error;

  /// `ALAS_SIN_HUD=1`: sin HUD ni manos, para las fotos de prueba.
  static final _noHud = Platform.environment['ALAS_SIN_HUD'] == '1';

  @override
  void initState() {
    super.initState();
    if (CodicePhoto.dir != null) {
      CodicePhoto.creatures = _creatures;
      CodicePhoto.hints = _hints;
      CodicePhoto.ready = () => _game.loadTimes.containsKey('shaders');
    }
    final saved = CameraSettingsStore.loadSensitivity();
    if (saved != null) FollowCamera.sensitivity = saved;
    final fov = CameraSettingsStore.loadFirstPersonFov();
    if (fov != null) FollowCamera.firstPersonFov = fov.clamp(40.0, 100.0);
    UiScale.user = (CameraSettingsStore.loadNumber('tamano_interfaz') ?? 1)
        .clamp(UiScale.userMin, UiScale.userMax);
    _menu.addListener(() {
      if (mounted) setState(() {});
    });
    // `--calidad` manda al arrancar; después, los botones de Esc.
    _game.setQualityMode(WorldGame.measureQuality ??
        QualityMode.parse(CameraSettingsStore.loadQuality()));
    WorldGame.preferredBird = CameraSettingsStore.loadBird();
    WorldGame.invertFlight = CameraSettingsStore.loadFlag('invertir_vuelo');
    // `ALAS_FPS=30`: el tope de una prueba, sin tocar lo guardado.
    WorldGame.fpsLimit =
        double.tryParse(Platform.environment['ALAS_FPS'] ?? '') ??
            CameraSettingsStore.loadFpsLimit();
    DrawDistance.current =
        DrawDistance.parse(CameraSettingsStore.loadDrawDistance());
    DevTools.enabled = CameraSettingsStore.loadFlag('herramientas_dev');
    FollowCamera.invertY = CameraSettingsStore.loadFlag('invertir_camara');
    FollowCamera.steerByCamera =
        CameraSettingsStore.loadFlag('ave_con_camara');
    _coop.view.addListener(_onCoopChange);
    _pad.connected.addListener(_onPadConnected);
    _window
      ..start()
      ..focused.addListener(_onWindowFocus);
    _race.hud; // crea el controlador de carreras (se engancha al juego)
    _tracks.crystals; // pistas de tierra y agua, después de las carreras
    // Estaciones (`estaciones.md`): su panel y la luz del horno encendido.
    final stations = _stations;
    BuildingOverlay.stationPanel =
        _stationPanel = () => StationPanel(controller: stations);
    // Las ayudantes de la granja trabajan en las colas (`granja.md` §9.7).
    _farm
      ..stationJobs = ((base) => [
            for (final j in stations.state.openJobs(stations.build, base))
              if (_craftKind(j.kind) case final kind?)
                StationJob(
                  station: j.station,
                  kind: kind,
                  label: Items.of(Recipes.byId(j.recipe)?.result ?? j.recipe)
                      .name,
                  attending: j.workers,
                  missing: j.missing,
                  keep: j.keep,
                  have: j.have,
                ),
          ])
      ..stationRequest = stations.requestFromHelper
      ..stationAxe = ((id) {
        final q = stations.state.queues[id];
        return q != null && q.hasAxe ? q.axe : null;
      });
    stations.onDone = _farm.stationDone;
    // Las criaturas que brillan alumbran (`lighting.md`, «Luz de verdad»).
    _camp.lightHooks.add((lights) {
      if (!CampController.legacyLights) {
        _creatures.glowLights(lights, _camp.darkness);
      }
    });
    // Los faroles de las casas y calles de los pueblos (§16.5).
    _camp.lightHooks.add(_villages.houseLights);
    _camp.lightHooks.add((lights) {
      for (final (id, at, rate) in stations.kilnLights) {
        lights.ask('horno:$id')
          ..position.setFrom(at)
          ..range = 4
          ..color.setValues(1, 0.55, 0.22)
          ..intensity = 5 * rate;
      }
    });
    _building.onAltar = (at) {
      _tracks.openFromAltar(at);
    };
    _loop.hud; // plumas y santuarios (`coop_loop.md` §2, §4)
    _camp.revision; // recursos e inventario (`recursos.md`)
    _wild.hud; // caza, pesca y cocina (`pesca_y_cocina.md`)
    _dig.edits; // pico y cubitos (`picar.md`)
    _liquid.sim; // agua líquida por celdas (`water.md` §12)
    // Las hojas que caen al agua las lleva la misma corriente que lo que
    // flota (`clima.md` §11.6, `water.md` §12.11).
    PlanetLeafWorld.current = (p) => _liquid.floatWater.current(p);
    // El Soplo corre lo que flota (`balsa_y_viento.md` §5).
    _liquid.blow = _rafts.currentAt;
    _creatures.hud; // criaturas y Códice (`criaturas.md`)
    _combat.hud; // peleas (`combate.md`), después de las criaturas
    _villages.hud; // aldeas y liga (`aldeas_y_liga.md`)
    _arenas.wantsE; // arenas junto a las aldeas, después de ellas
    _dungeons.wantsE; // los templos (`mazmorras.md`), después de las peleas
    _energy.state; // la energía (`energia_y_maquinas.md`)
    _belts.state; // las cintas, después de la energía
    _works.state; // las obras grandes, después de la energía
    _colossus.walker; // la tortuga colosal (`colosales.md` §7)
    // Dónde se construye en la obra del lomo de un titán (§11.3).
    BuildState.carrierGuard = TitanDeck.guard;
    // Lo del campamento no viaja: sobre un titán, solo el martillo.
    _camp.placeBlocked =
        (_) => _game.flightWorld.deck != null || _rafts.aboard;
    _villages.duels = _combat; // los duelos pelean de verdad (`combate.md`)
    _building.active; // bases y viaje (`construccion.md`)
    _combat.onBlow = _rafts.blow;
    _threads.holding = _rafts.holding;
    _camp.handsBusy = () => _rafts.steering;
    _camp.handGrip = _rafts.grip;
    // Granja (`granja.md`), después de la fauna y la construcción.
    _farm.rainAt = (p) =>
        _game.weather?.field.sample(p, _game.worldTime).rain ?? 0;
    // Las flechas pegan a la granja y a la caza (`combate.md` §5.0): antes
    // los animales de caza no eran blanco.
    _combat
      ..extraArrowTargets =
          ((p) => [..._farm.arrowTargets(p), ..._wild.arrowTargets(p)])
      ..onExtraArrowHit =
          ((k, at) => _farm.arrowHit(k, at) || _wild.arrowHit(k, at));
    // El fuego (`fuego.md`): la lluvia lo frena, no entra en las bases
    // (§4) y prende las flechas que pasan (§5).
    _fire
      ..rainAt = ((p) =>
          _game.weather?.field.sample(p, _game.worldTime).rain ?? 0)
      ..protectedAt = ((p) =>
          _building.state.baseAt(p, extra: FireController.baseMargin) != null)
      ..burningArrows = (() => _combat.burningArrowTips);
    _combat
      ..fireSources = _fire.sourcesNear
      ..igniteAt = _fire.ignite
      // Los lagos y canales de celdas paran las flechas (`water.md` §12).
      ..cellWaterAt = ((p) => _liquid.levelAt(_liquid.cellAt(p)) > 0);
    // Ayudantes del establo en la granja (`granja.md` §9).
    _farm
      ..party = (() => _creatures.party)
      ..stableBase = (() => _building.stableBase)
      ..toChest = _building.helpToChest;
    _wild.fishing.windowScale = _farm.fishingScale;
    // Afuera contigo (§9.2): la de carga suma casillas a las alforjas y
    // la que mina da un bloque más de cada 3; en la base, las ayudantes
    // caminan a la huerta o al corral (§9.1).
    _farm.gear = _building.gear;
    // Hongos de cueva (`scenery_v2.md` §21.4): salen de las esferas de las
    // cuevas que arma el pico.
    _camp.caveOps = () => _dig.ops;
    final digPrev = _dig.onDig;
    _dig.onDig = (m, broke) {
      digPrev?.call(m, broke);
      _farm.dug(m, broke);
    };
    _building.helperWorkPoint = _farm.workPoint;
    // Picar, aplanar y sumar no tocan el suelo junto a la huerta
    // (`picar.md`, `granja.md` §4.2): el cantero quedaba colgando.
    _dig.guards.add(
        (c, r) => _farm.plotNear(c, r + 0.3) ? 'Hay huerta aquí' : null);
    // Arena y nieve no se aran sin tierra encima (`granja.md` §4.2).
    _farm.groundTop = _dig.topAt;
    // El balde avisa qué hace y también riega la huerta (`water.md`
    // §12.4, `granja.md` §4.4).
    _farm
      ..bucketHint = _liquid.bucketHint
      ..bucketEmptied = _liquid.emptied;
    // `--choques`: las formas sólidas cercanas (`granja.md` §6.1).
    if (ObstacleDebugView.on) {
      final debug = ObstacleDebugView(
          _game.scene,
          () => _game.flightWorld.obstacles,
          () => (at: _game.localState.rider.position, radius: 0.15));
      // Hasta que carga el planeta no hay mundo de vuelo ni viajero.
      _camp.frameHooks.add((dt) {
        if (_game.planetSeed != null) debug.update(dt);
      });
    }
    // Tierra sobre arena o nieve: una capa ancha y baja que cubre la
    // celda (`granja.md` §4.2).
    _camp.frameHooks.add(_threads.frame);
    _creatures.handAt = _threads.handAt;
    _camp.frameHooks.add(_creatures.wildRide.drawReins);
    _farm.addSoil = (at) => _dig.addAt(at, DigMaterial.soil,
        radius: FarmController.soilRadius, amount: FarmController.soilAmount);
    // El pico cambia el suelo: la granja vuelve a medir sus celdas; la
    // prueba de aplanar funda una base y ara (`picar.md` §1.1, §12).
    _dig
      ..groundListeners.add((_) => _farm.groundChanged())
      ..probeFoundBase = _building.foundProbeBase
      ..probeTill = _farm.probeTill
      // La azada aplana con clic derecho (mantener sigue).
      ..levelTool = FarmItems.azada
      ..rightHeld = (() => _rightHeld)
      ..otherHint = (() => _farm.hint.value != null || _camp.aimsAtRock);
    // La vista v3_aldea de --prueba-obra (`construccion_v3.md` §11): las
    // casas de aldea más cerca, con su marco.
    _building.folkMeshes = () => _villages.folk.liveMeshes;
    _building.folkHousesNear = (me) {
      final w = _villages.world, r = _game.config?.radius;
      if (w == null || r == null) return const [];
      final m = me.normalized();
      final near = [...w.villages]..sort((a, b) =>
          b.direction.dot(m).compareTo(a.direction.dot(m)));
      return [
        for (final v in near.take(12))
          for (final p in v.plans)
            (name: v.name, frame: p.frame(v, r), pieces: p.pieces),
      ];
    };
    // Ayudantes que se ven y gente contratada (`granja.md` §9.2–§9.4).
    _building.helperOnWork = _farm.helperOnWork;
    _farm.helpersShown = () => _building.helpersShown;
    _villages.extraOptions.add(_farm.hireOptions);
    // Reclutar aldeanos: se mudan a la base (`aldeas_y_liga.md` §15).
    _villages
      ..recruitCheck = _farm.recruitCheck
      ..recruitMove = _farm.recruitMove
      ..isRecruited = _farm.isRecruited;
    // `--prueba-recluta`: el reclutamiento de punta a punta, con la cámara
    // después de la de la obra (`aldeas_y_liga.md` §15.7).
    // `--foto-casas`: casas en ladera de frente y de lado (§14.11).
    if (CasasPhoto.dir != null) {
      final photo = CasasPhoto(game: _game, villages: _villages);
      var hooked = false;
      _camp.frameHooks.add((_) {
        if (hooked) return;
        hooked = true;
        final previous = _game.onBuildFrame;
        _game.onBuildFrame = (dt) {
          previous?.call(dt);
          photo.frame(dt);
        };
      });
    }
    // `--foto-pueblo`: el pueblo de piezas, por dentro y por fuera (§16.9).
    if (PuebloPhoto.dir != null) {
      final photo = PuebloPhoto(game: _game, villages: _villages);
      var hooked = false;
      _camp.frameHooks.add((_) {
        if (hooked) return;
        hooked = true;
        final previous = _game.onBuildFrame;
        _game.onBuildFrame = (dt) {
          previous?.call(dt);
          photo.frame(dt);
        };
      });
    }
    if (PostsProbe.dir != null) {
      final probe = PostsProbe(
        game: _game,
        farm: _farm,
        building: _building,
        stations: _stations,
      );
      var hooked = false;
      _camp.frameHooks.add((_) {
        if (hooked) return;
        hooked = true;
        final previous = _game.onBuildFrame;
        _game.onBuildFrame = (dt) {
          previous?.call(dt);
          probe.frame(dt);
        };
      });
    }
    if (RecruitProbe.dir != null) {
      final probe = RecruitProbe(
        game: _game,
        villages: _villages,
        farm: _farm,
        building: _building,
        camp: _camp,
        stations: _stations,
      );
      var hooked = false;
      _camp.frameHooks.add((_) {
        if (hooked) return;
        hooked = true;
        final previous = _game.onBuildFrame;
        _game.onBuildFrame = (dt) {
          previous?.call(dt);
          probe.frame(dt);
        };
      });
    }
    _game.farmTags = _farm.craftTags;
    _game.onMusicFrame = _music.frame; // música (`audio.md` §8)
    // Objetivo único de la E (`recursos.md` §5.1): lo de cada sistema.
    _camp.offerSources.addAll([
      _building.interactOffers,
      _villages.interactOffers,
      _colossus.interactOffers,
      _creatures.interactOffers,
      () => birdOffers(_game, feed: _combat.feedBird),
      _practice.interactOffers,
    ]);
    // El minimapa no marca nada que no hayas marcado tú
    // (`mapa_y_marcas.md` §2): ni santuarios, ni titanes, ni aldeas,
    // ni el claro de práctica.
    // El viajero nuevo aparece mirando al santuario más cercano; nadie le
    // dice que vaya (`santuarios_y_mazmorras.md` §1.1).
    _game.spawnLookAt =
        (at) => _guide.starting ? _loop.firstShrine(at) : null;
    _camp.wornGear = () => (
      armor: _combat.equipment.armor,
      trinket: _combat.equipment.trinket,
    );
    // Sin manos en la pantalla de inicio (el juego corre detrás, pero no
    // estás jugando) ni en la vista de obra (cámara libre, B):
    // `primera_persona.md` §4.
    _camp.hideHands = () =>
        _showStart ||
        _building.active.value ||
        _noHud ||
        ColossusController.planetPhotos;
    if (_noHud && _camp.hudVisible.value) _camp.toggleHud();
    _guide.view; // primeros pasos (`guia.md`)
    _map.isOpen.addListener(_onMapOpen); // el mapa (`mapa_y_marcas.md`)
    _start();
  }

  /// La etapa de la carga, también a la ventana de carga del runner.
  void _sendStage() => NativeLoading.stage(_game.loadStage.value);

  Future<void> _start() async {
    _game.loadStage.addListener(_sendStage);
    _sendStage();
    try {
      await _game.init();
      // La semilla del mundo elegido (`mundos.md` §4).
      await _game.loadPlanet(PlanetConfig(seed: Worlds.current.seed));
      if (WorldGame.loadOnly) {
        // `--solo-carga`: anota cuánto tardó cada etapa y se cierra.
        File('perf_carga.json').writeAsStringSync(jsonEncode(_game.loadTimes));
        exit(0);
      }
      _game.loadStage.removeListener(_sendStage);
      if (mounted) setState(() => _ready = true);
      // Cargó: la ventana del juego aparece y la de carga se funde
      // (`rendimiento.md` §7.0.1).
      await NativeLoading.ready(loadTimes: _game.loadTimes);
      // `--prueba-mundos` (`mundos.md` §8.6): sigue en cada página.
      if (WorldSwitchProbe.dir != null) {
        unawaited(WorldSwitchProbe.pageReady(_game));
      }
      // `--prueba-rendimiento` (`rendimiento.md` §9.3).
      if (PerfProbe.dir != null && Worlds.switches == 0) {
        unawaited(PerfProbe.pageReady(_game));
      }
      // Lo de la línea de comandos, una sola vez por proceso: no en cada
      // cambio de mundo (`mundos.md` §8.5).
      if (Worlds.switches > 0) return;
      if (WorldPage.autoEnter && mounted) _closeStart();
      if (WorldPage.devPhotoDir != null) {
        unawaited(_devPhoto(WorldPage.devPhotoDir!));
      }
      if (CoopController.autoCreate) await _coop.createRoom();
      final join = CoopController.autoJoin;
      if (join != null) await _coop.joinRoom(join);
      if (RaceController.autoStart) {
        await Future<void>.delayed(const Duration(seconds: 4));
        _race.toggle();
      }
    } catch (e, st) {
      if (mounted) setState(() => _error = '$e\n$st');
      await NativeLoading.ready();
    }
  }

  /// `--foto-dev`: la pantalla de mundos y las pestañas del panel. Cada
  /// vista va a `estado.txt` (la captura la saca un script de afuera).
  Future<void> _devPhoto(String dir) async {
    final sep = Platform.pathSeparator;
    void shot(String s) {
      try {
        File('$dir${sep}estado.txt').writeAsStringSync(s);
      } catch (_) {}
    }

    Future<void> wait(double s) =>
        Future<void>.delayed(Duration(milliseconds: (s * 1000).round()));
    await wait(10);
    // Dos mundos más en la lista (en el sandbox de la prueba).
    if (Worlds.list.worlds.length < 3) {
      Worlds.create('Pradera nueva', 918273);
      Worlds.create('Islas del sur', 55501);
    }
    CoopStartPanel.openWorlds = true;
    setState(() => _showStart = true);
    _setCaptured(false);
    await wait(2);
    shot('mundos');
    await wait(2.5);
    CoopStartPanel.openWorlds = false;
    setState(() => _showStart = false);
    DevTools.enabled = true;
    for (final (i, name) in const [
      (0, 'dev_objetos'),
      (1, 'dev_criaturas'),
      (2, 'dev_mundo'),
    ]) {
      setState(() {
        _devTab = i;
        _devTools = true;
      });
      _setCaptured(false);
      await wait(2);
      shot(name);
      await wait(2.5);
    }
    // Una salvaje delante, con el sello DEV y sin daño.
    setState(() => _devTools = false);
    DevTools.noDamage = true;
    _camp.receive({'madera': 50});
    final sp = PlanetCodex.active.species.first;
    _devHost.spawnWild(sp);
    await wait(2.5);
    shot('dev_salvaje');
    await wait(2.5);
    shot('fin');
    await wait(1);
    exit(0);
  }

  Future<void> _newPlanet() async {
    setState(() => _generating = true);
    final seed = _random.nextInt(1 << 30);
    await _game.loadPlanet(_game.config!.copyWith(seed: seed));
    if (mounted) setState(() => _generating = false);
  }

  /// Suelta lo mantenido cuya subida no llegó (`KeyLatch.lost`).
  void _releaseLost(List<LogicalKeyboardKey> keys) {
    for (final k in keys) {
      if (k == LogicalKeyboardKey.keyH) _creatures.setBondHeld(false);
      if (k == LogicalKeyboardKey.keyV) _creatures.releaseCompanionKey();
      if (k == LogicalKeyboardKey.keyC) {
        _game.crouchHeld = false;
        FlightPhysics.devFlyDown = false;
      }
      if (k == LogicalKeyboardKey.keyE) _camp.interactUp();
      if (k == LogicalKeyboardKey.keyF) _farm.butcherUp();
    }
  }

  KeyEventResult _onKey(FocusNode node, KeyEvent event) {
    // Letras, números y espacio jugando: los manda [_pollKeys] desde el
    // estado real de Windows; los eventos de Flutter, que con FPS bajos
    // llegan tarde (`ui.md` §13.8.1), se descartan.
    if (!_synthKey &&
        _keysPolled &&
        _pollLive &&
        _synthKeys.contains(event.logicalKey) &&
        TypingGuard.typingIn(except: _focus) == null) {
      return KeyEventResult.handled;
    }
    // Lo mantenido con eventos se anota, para soltarlo si la subida se
    // pierde (`KeyLatch.lost`).
    const tracked = [
      LogicalKeyboardKey.keyH,
      LogicalKeyboardKey.keyV,
      LogicalKeyboardKey.keyC,
      LogicalKeyboardKey.keyE,
      LogicalKeyboardKey.keyF,
    ];
    if (tracked.contains(event.logicalKey)) {
      if (event is KeyDownEvent) HeldKeys.latch.hold(event.logicalKey);
      if (event is KeyUpEvent) HeldKeys.latch.release(event.logicalKey);
    }
    // Escribiendo en un campo (buscador, sala…): nada llega al juego.
    final typing = TypingGuard.typingIn(except: _focus);
    if (typing != null) {
      if (event is KeyDownEvent &&
          event.logicalKey == LogicalKeyboardKey.escape) {
        typing.unfocus();
        return KeyEventResult.handled;
      }
      return KeyEventResult.ignored;
    }
    // El menú de pausa abierto se queda con las teclas (`ui.md` §13.2);
    // las que se sueltan siguen de largo (no quedan apretadas).
    if (_menu.open && !_showStart && event is! KeyUpEvent) {
      if (event is KeyDownEvent) _menuKey(event.logicalKey);
      return KeyEventResult.handled;
    }
    // El mapa abierto se queda con las teclas (`mapa_y_marcas.md` §4).
    if (_map.isOpen.value && event is! KeyUpEvent) {
      if (event is KeyDownEvent) _mapKey(event.logicalKey);
      return KeyEventResult.handled;
    }
    // Esc cierra las herramientas de desarrollo (`herramientas_dev.md`).
    if (_devTools &&
        event is KeyDownEvent &&
        event.logicalKey == LogicalKeyboardKey.escape) {
      setState(() => _devTools = false);
      return KeyEventResult.handled;
    }
    // Con el martillo en la mano, V (seleccionar) y Ctrl+C/V/S van a la
    // obra antes que la compañera y que agacharse (`construccion_v3.md`
    // §7).
    if (event is KeyDownEvent &&
        !_showStart &&
        _building.building &&
        (event.logicalKey == LogicalKeyboardKey.keyV ||
            (_ctrlDown &&
                (event.logicalKey == LogicalKeyboardKey.keyC ||
                    event.logicalKey == LogicalKeyboardKey.keyS))) &&
        _onBuildKey(
            event.logicalKey, _shiftDown)) {
      return KeyEventResult.handled;
    }
    if (event is KeyUpEvent &&
        _building.building &&
        event.logicalKey == LogicalKeyboardKey.keyV) {
      return KeyEventResult.handled;
    }
    // H se mantiene para vincularse (`criaturas.md` §6.3). Leída de
    // Windows, la mantiene [_pollHolds] (sin la cola de eventos).
    if (event.logicalKey == LogicalKeyboardKey.keyH && !_showStart) {
      if (!_holdsPolled) {
        if (event is KeyDownEvent) _creatures.setBondHeld(true);
        if (event is KeyUpEvent) _creatures.setBondHeld(false);
      }
      return KeyEventResult.handled;
    }
    // V: un toque saca o guarda; mantenida, la rueda (`criaturas.md` §7.4).
    if (event.logicalKey == LogicalKeyboardKey.keyV && !_showStart) {
      if (event is KeyDownEvent) _creatures.pressCompanionKey();
      if (event is KeyUpEvent) _creatures.releaseCompanionKey();
      return KeyEventResult.handled;
    }
    // C se mantiene para agacharse y deslizarse (`primera_persona.md`
    // §10). Leída de Windows, la mantiene [_pollHolds].
    if (event.logicalKey == LogicalKeyboardKey.keyC && !_showStart) {
      if (!_holdsPolled) {
        if (event is KeyDownEvent) _game.crouchHeld = true;
        if (event is KeyUpEvent) _game.crouchHeld = false;
      }
      return KeyEventResult.handled;
    }
    // E se suelta: termina lo que se mantenía (arrancar, desarmar).
    if (event is KeyUpEvent && event.logicalKey == LogicalKeyboardKey.keyE) {
      _camp.interactUp();
      return KeyEventResult.ignored;
    }
    // Volar libre (`herramientas_dev.md` §4): C mantenida baja.
    if (event.logicalKey == LogicalKeyboardKey.keyC && DevTools.freeFly) {
      FlightPhysics.devFlyDown = event is! KeyUpEvent;
    }
    // F se suelta: deja de faenar (`fauna_por_planeta.md` §3).
    if (event is KeyUpEvent && event.logicalKey == LogicalKeyboardKey.keyF) {
      _farm.butcherUp();
      return KeyEventResult.ignored;
    }
    if (event is! KeyDownEvent || _showStart) return KeyEventResult.ignored;
    final key = event.logicalKey;
    final shift = _shiftDown;
    // Guía (`guia.md`): F1 controles, F2 primeros pasos; Esc cierra F1.
    if (key == LogicalKeyboardKey.f1) {
      _guide.toggleControls();
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.f2) {
      _guide.toggleHidden();
      _hints.refresh();
      return KeyEventResult.handled;
    }
    // F4: panel de desarrollo (`ui.md` §13.4).
    if (key == LogicalKeyboardKey.f4) {
      setState(() => _devPanel = !_devPanel);
      if (_devPanel) _setCaptured(false);
      return KeyEventResult.handled;
    }
    // F3: cambiar la vista (`primera_persona.md` §3.2).
    if (key == LogicalKeyboardKey.f3) {
      _game.cycleView();
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.escape && _guide.closeControls()) {
      return KeyEventResult.handled;
    }
    // «Entendido» del aviso de cómo se doma (`criaturas.md` §17.10.1).
    if ((key == LogicalKeyboardKey.enter ||
            key == LogicalKeyboardKey.numpadEnter) &&
        _creatures.closeTameIntro()) {
      return KeyEventResult.handled;
    }
    // Esc deja de mirar por el catalejo (`mapa_y_marcas.md` §6.2).
    if (key == LogicalKeyboardKey.escape && _map.spying) {
      _map.stopSpy();
      return KeyEventResult.handled;
    }
    // Bases, viaje y equipo del ave (`construccion.md` §5, §13).
    if (_onBuildKey(key, shift)) return KeyEventResult.handled;
    // Inventario (`recursos.md` §8.3): Tab abre y cierra; abierto, Esc
    // cierra, Q tira y R ordena (lo atiende el panel).
    if (key == LogicalKeyboardKey.tab) {
      _toggleInventory();
      return KeyEventResult.handled;
    }
    if (_camp.open.value) {
      if (key == LogicalKeyboardKey.escape) {
        _toggleInventory();
      } else if (key == LogicalKeyboardKey.keyQ) {
        _panel.add(PanelCommand.drop);
      } else if (key == LogicalKeyboardKey.keyR) {
        _panel.add(PanelCommand.sort);
      } else if (key == LogicalKeyboardKey.slash ||
          key == LogicalKeyboardKey.numpadDivide) {
        _panel.add(PanelCommand.search);
      }
      return KeyEventResult.handled;
    }
    // Libro de la J abierto (`menu_criaturas.md` §1): Q y E pasan
    // página, ← y → eligen criatura, ↑ y ↓ la mejora, Enter la sube y
    // Esc cierra.
    if (_creatures.codexOpen.value) {
      if (key == LogicalKeyboardKey.escape) {
        _creatures.toggleCodex();
        return KeyEventResult.handled;
      }
      if (key == LogicalKeyboardKey.keyQ || key == LogicalKeyboardKey.keyE) {
        _creatures.turnPage(key == LogicalKeyboardKey.keyQ ? -1 : 1);
        return KeyEventResult.handled;
      }
      if (key == LogicalKeyboardKey.arrowLeft ||
          key == LogicalKeyboardKey.arrowRight) {
        _creatures.pickCreature(key == LogicalKeyboardKey.arrowLeft ? -1 : 1);
        return KeyEventResult.handled;
      }
      if (key == LogicalKeyboardKey.arrowUp ||
          key == LogicalKeyboardKey.arrowDown) {
        _creatures.pickUpgrade(key == LogicalKeyboardKey.arrowUp ? -1 : 1);
        return KeyEventResult.handled;
      }
      if (key == LogicalKeyboardKey.enter ||
          key == LogicalKeyboardKey.numpadEnter) {
        _creatures.raiseSelected();
        return KeyEventResult.handled;
      }
      // T: pelaje raro de la elegida (`codice_v2.md` §2).
      if (key == LogicalKeyboardKey.keyT && _creatures.toggleCoat()) {
        return KeyEventResult.handled;
      }
    }
    // El armero del claro de práctica: 1–4 eligen, Esc cierra
    // (`tutorial_combate.md` §5).
    if (_practice.choose(_digits.indexOf(key)) ||
        (key == LogicalKeyboardKey.escape && _practice.close())) {
      return KeyEventResult.handled;
    }
    // Panel de un aldeano: 1–6 eligen, Esc cierra; Esc también dice que
    // no a un entrenador (`aldeas_y_liga.md` §11).
    if (_villages.panelOpen) {
      final pick = _digits.indexOf(key);
      if (pick >= 0) {
        _villages.choose(pick);
        return KeyEventResult.handled;
      }
      if (key == LogicalKeyboardKey.escape) {
        _villages.cancel();
        return KeyEventResult.handled;
      }
    } else if (key == LogicalKeyboardKey.escape && _villages.cancel()) {
      return KeyEventResult.handled;
    }
    // Panel del altar de carreras: 1–3 eligen, Esc cierra
    // (`carreras_tierra_agua.md` §5.1).
    if (_tracks.altarPick(_digits.indexOf(key)) ||
        (key == LogicalKeyboardKey.escape && _tracks.closeAltar())) {
      return KeyEventResult.handled;
    }
    // Panel del titán domado: 1–3 eligen, Esc cierra (`colosales.md` §11.4).
    if (_colossus.panelPick(_digits.indexOf(key)) ||
        (key == LogicalKeyboardKey.escape && _colossus.closePanel())) {
      return KeyEventResult.handled;
    }
    // Junto a un poste de carrera: 1–6 ponen un cristal
    // (`carreras_tierra_agua.md` §4).
    if (_tracks.equip(_digits.indexOf(key))) return KeyEventResult.handled;
    // Rueda de compañeras abierta: 1–5 eligen.
    if (_creatures.wheelNumber(_digits.indexOf(key) + 1)) {
      return KeyEventResult.handled;
    }
    final digit = _digits.indexOf(key);
    if (digit >= 0) {
      _camp.select(digit);
      return KeyEventResult.handled;
    }
    // `--prueba`: una salvaje de práctica delante (`combate.md` §4.8).
    if (key == LogicalKeyboardKey.f6 && _combat.practice()) {
      return KeyEventResult.handled;
    }
    // `--prueba`: el muñeco de práctica (§18.5).
    if (key == LogicalKeyboardKey.f7 && _combat.dummy()) {
      return KeyEventResult.handled;
    }
    // `--prueba`: la salvaje de ritmo para medir guardia y esquiva (§18.10).
    if (key == LogicalKeyboardKey.f8 && _combat.rhythmWild()) {
      return KeyEventResult.handled;
    }
    // `--prueba`: Mayús+F12, la obra de prueba delante (`construccion.md`
    // §7.2).
    if (key == LogicalKeyboardKey.f12 &&
        _shiftDown &&
        _building.testYard()) {
      return KeyEventResult.handled;
    }
    // `--prueba`: volar a un caserío, pueblo, ciudad o ruina cercanos
    // (`aldeas_y_liga.md` §14.9).
    if (key == LogicalKeyboardKey.f12 && _villages.testJump()) {
      return KeyEventResult.handled;
    }
    // F10: siempre el HUD; al ocultarlo, un aviso de cómo volverlo
    // (`ui.md` §13.9; el dueño no encontraba la barra).
    if (key == LogicalKeyboardKey.f10) {
      _camp.toggleHud();
      if (!_camp.hudVisible.value) {
        _notice.show(hudHiddenNotice, const Duration(seconds: 3));
      }
      return KeyEventResult.handled;
    }
    // F9: herramientas de desarrollo (`herramientas_dev.md` §1); apagadas
    // en Ajustes, solo un aviso.
    if (key == LogicalKeyboardKey.f9) {
      if (DevTools.available(guest: _guest)) {
        _toggleDevTools();
      } else {
        _notice.show(devToolsOffNotice, const Duration(seconds: 3));
      }
      return KeyEventResult.handled;
    }
    // Con el HUD oculto, una tecla de la barra recuerda cómo volverlo.
    if (!_camp.hudVisible.value && _digits.contains(key)) {
      _notice.show(hudHiddenNotice, const Duration(seconds: 2));
    }
    // `--prueba`: junto al titán más cercano; otra vez, el siguiente
    // (`colosales.md` §11.8).
    // Mayús+F11: a pie en el centro del lomo del más cercano (§12.6.2).
    if (key == LogicalKeyboardKey.f11 &&
        _shiftDown &&
        _colossus.testDeck()) {
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.f11 && _colossus.testJump()) {
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyM) {
      if (shift) {
        // La vista del planeta (antes M; `mapa_y_marcas.md` §4).
        _setCaptured(false);
        _game.toggleMode();
      } else {
        _map.open();
      }
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyK && _building.depositNearby()) {
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyJ) {
      _creatures.toggleCodex();
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyX) {
      // Con el martillo, X abre o cierra el cuadro de la pared que se mira
      // (`construccion_v3.md` §5); si no mira una pared, silba.
      if (_building.building &&
          _building.hammerKey(key,
              shift: _shiftDown, ctrl: false)) {
        return KeyEventResult.handled;
      }
      _combat.whistled(); // cayendo: cómo silbaste (`combate.md` §17.10)
      _creatures.whistle();
      return KeyEventResult.handled;
    }
    // Esc sin nada que cerrar: el menú de pausa (`ui.md` §13); en la
    // vista del planeta, volver al mundo.
    if (key == LogicalKeyboardKey.escape) {
      if (_game.mode.value == ViewMode.flight) {
        _openMenu();
      } else {
        _game.toggleMode();
      }
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyL) {
      // Parcela de prueba de voxels chiquititos (`micro_voxels.md` §7.1).
      _setCaptured(false);
      Navigator.of(context).push(
        MaterialPageRoute<void>(builder: (_) => const Scaffold(body: VoxelLabPage())),
      );
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyG) {
      // Hierba v2 en prueba: alterna con la de siempre para comparar.
      _game.toggleGrass();
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyT) {
      // T: antorcha; Mayús + T adelanta una hora (prueba).
      shift ? _game.advanceHours(1) : _camp.toggleTorch();
      return KeyEventResult.handled;
    }
    // Mirando una fogata, R la fija como reaparición (`recursos.md` §9.4).
    if (key == LogicalKeyboardKey.keyR && !shift && _camp.fixRespawnHere()) {
      return KeyEventResult.handled;
    }
    // Con bastón o varita, R elige hechizo (Mayús+R el anterior,
    // `combate.md` §17.5); si no, Mayús+R reaparece.
    if (key == LogicalKeyboardKey.keyR && _combat.cycleSpell(shift ? -1 : 1)) {
      return KeyEventResult.handled;
    }
    // P: volver a la fogata (`volver_a_la_fogata.md`).
    if (key == LogicalKeyboardKey.keyP && !shift) {
      _camp.startRecall();
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyR && shift) {
      _game.respawn();
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyB && shift) {
      // TEMPORAL: otra ave generada, para ver variantes.
      _game.nextBird();
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyN) {
      // Corriendo, N abandona; si no, carrera nueva en otro circuito
      // (desde el podio). Las carreras se largan cruzando el rayo de un
      // santuario despierto (`coop_loop.md` §3.1).
      if (_race.abandon()) return KeyEventResult.handled;
      _race.newRace(clean: _shiftDown);
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyQ) {
      // En una pelea, Q suelta la habilidad de tu criatura (`combate.md`).
      if (!_combat.ability()) _race.usePower();
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyF) {
      // Junto a un animal adulto del corral, mantener F lo faena
      // (`fauna_por_planeta.md` §3); si no, lo de siempre.
      if (!_farm.butcherDown()) _race.slap();
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.controlLeft ||
        key == LogicalKeyboardKey.controlRight) {
      // Esquivar (`loop_criaturas.md` §14); aturdido o sin estamina no
      // (`combate.md` §4.7).
      if (_combat.canDodge) {
        _game.dodge();
        _combat.dodge();
      }
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyE) {
      _interact();
      return KeyEventResult.handled;
    }
    return KeyEventResult.ignored;
  }

  /// E o X (`recursos.md` §5.1): la invitación o el panel de la aldea
  /// primero; montado en la compañera, bajar; si no, solo la acción del
  /// objetivo único. Sin objetivo a su alcance, el ave (montar si está al
  /// lado, llamarla si está lejos; `mount.md` §5–7). true: la fase 3
  /// quedó esperando que se suelte (mantener E).
  bool _interact() {
    // Con la espadilla en la mano, E la suelta (`balsa_y_viento.md` §4).
    if (_rafts.steering) {
      _rafts.release();
      return true;
    }
    // Aguantando a la salvaje, E es soltarte (`doma_ganada.md` §2).
    if (_creatures.wildRide.letGo()) return true;
    if (_villages.wantsE) {
      _villages.interact();
      return false;
    }
    // Junto a un poste o muelle de carrera, montado: la E larga antes que
    // bajarse (`carreras_tierra_agua.md` §3).
    if (_tracks.wantsE) {
      _tracks.interact();
      return false;
    }
    if (_dungeons.wantsE) {
      _dungeons.interact();
      return false;
    }
    if (_arenas.wantsE) {
      _arenas.interact();
      return false;
    }
    if (_creatures.riding) {
      _creatures.tryMount();
      return false;
    }
    if (_camp.interactDown()) {
      if (_building.panel.value != null) _setCaptured(false);
      return true;
    }
    _game.interact();
    return false;
  }

  /// Teclas de la fase 9. Construyendo o con un panel abierto se queda
  /// con todas (WASD, E y Q mueven la cámara libre).
  bool _onBuildKey(LogicalKeyboardKey key, bool shift) {
    final b = _building;
    if (b.panel.value == BuildPanel.chest && _chestKey(key, shift)) {
      return true;
    }
    if (b.panel.value != null) {
      if (key == LogicalKeyboardKey.escape ||
          key == LogicalKeyboardKey.tab ||
          key == LogicalKeyboardKey.keyY ||
          key == LogicalKeyboardKey.keyG ||
          key == LogicalKeyboardKey.keyE) {
        b.closePanel();
      }
      return true;
    }
    // El martillo (`construccion.md` §2): Q catálogo, G grilla, R girar,
    // F copiar, Ctrl+Z deshacer.
    final catalogWas = b.catalog.value;
    if (b.hammerKey(key,
        shift: shift, ctrl: _ctrlDown)) {
      if (b.catalog.value != catalogWas) _setCaptured(!b.catalog.value);
      return true;
    }
    if (b.active.value) {
      final ctrl = _ctrlDown;
      final digit = _digits.indexOf(key);
      if (key == LogicalKeyboardKey.escape ||
          (key == LogicalKeyboardKey.keyB && !shift)) {
        b.toggleBuild();
      } else if (ctrl && key == LogicalKeyboardKey.keyZ) {
        b.undo();
      } else if (digit >= 0 || key == LogicalKeyboardKey.digit9) {
        b.selectSlot(digit >= 0 ? digit : 8);
      } else if (key == LogicalKeyboardKey.keyF) {
        b.nextPage();
      } else if (key == LogicalKeyboardKey.keyR) {
        b.rotate(shift ? -1 : 1);
      }
      return true;
    }
    if (_camp.open.value) return false;
    void openPanel() {
      if (b.panel.value != null) _setCaptured(false);
    }

    if (key == LogicalKeyboardKey.keyB && !shift) {
      b.toggleBuild();
      if (b.active.value) _setCaptured(true);
      return true;
    }
    if (key == LogicalKeyboardKey.keyY) {
      b.openTravel();
      openPanel();
      return true;
    }
    if (key == LogicalKeyboardKey.keyG && b.nearCreature) {
      b.openGear();
      openPanel();
      return true;
    }
    return false;
  }

  /// Teclas del panel del cofre (`inventario.md` §4). true si la usó.
  bool _chestKey(LogicalKeyboardKey key, bool shift) {
    final s = _building.storage;
    if (key == LogicalKeyboardKey.escape) {
      if (s.filter.clear()) return true;
      _building.closePanel();
      return true;
    }
    final digit = _digits.indexOf(key);
    if (digit >= 0 && digit < 4) {
      s.openStack(digit);
      return true;
    }
    switch (key) {
      case LogicalKeyboardKey.arrowLeft:
        s.move(-1, 0);
      case LogicalKeyboardKey.arrowRight:
        s.move(1, 0);
      case LogicalKeyboardKey.arrowUp:
        s.move(0, -1);
      case LogicalKeyboardKey.arrowDown:
        s.move(0, 1);
      case LogicalKeyboardKey.tab:
        s.switchSide();
      case LogicalKeyboardKey.enter:
      case LogicalKeyboardKey.numpadEnter:
        s.transfer();
      case LogicalKeyboardKey.keyK:
        s.deposit();
      case LogicalKeyboardKey.keyT:
        s.takeFiltered();
      case LogicalKeyboardKey.keyR:
        s.sort();
      case LogicalKeyboardKey.keyU:
        s.upgrade();
      case LogicalKeyboardKey.slash:
      case LogicalKeyboardKey.numpadDivide:
        s.filter.searchFocus.requestFocus();
      default:
        return false;
    }
    return true;
  }

  static const _digits = [
    LogicalKeyboardKey.digit1,
    LogicalKeyboardKey.digit2,
    LogicalKeyboardKey.digit3,
    LogicalKeyboardKey.digit4,
    LogicalKeyboardKey.digit5,
    LogicalKeyboardKey.digit6,
    LogicalKeyboardKey.digit7,
    LogicalKeyboardKey.digit8,
  ];

  /// Control: RT usa lo de la mano (al apretarlo) y soltar X termina lo
  /// que se mantenía.
  void _padCamp() {
    final rt = _pad.rightTriggerHeld;
    if (rt && !_padUse && _building.building) {
      _building.primary();
    } else if (rt && !_padUse && !_combat.use()) {
      _camp.use();
    }
    if (!rt && _padUse) {
      _building.release();
      _combat.release(0);
      _camp.useUp();
    }
    _padUse = rt;
    if (_padHolding && !_pad.interactHeld) {
      _padHolding = false;
      _camp.interactUp();
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_error != null) {
      return _CenteredText('No se pudo iniciar el motor 3D:\n$_error');
    }
    if (!_ready) {
      return ValueListenableBuilder<String>(
        valueListenable: _game.loadStage,
        builder: (context, stage, _) => _CenteredText(stage, loading: true),
      );
    }
    return Focus(
      focusNode: _focus,
      autofocus: true,
      onKeyEvent: _onKey,
      child: ValueListenableBuilder<ViewMode>(
        valueListenable: _game.mode,
        builder: (context, mode, _) => Stack(
          children: _trailerScene([
            Positioned.fill(
              // Volando: clic captura el mouse para mirar (Esc lo suelta) y
              // la rueda acerca o aleja.
              child: Listener(
                onPointerDown: (e) {
                  if (mode == ViewMode.flight && !_showStart && !_menu.open) {
                    // Ya capturado: clic izquierdo usa lo de la mano y el
                    // derecho cancela (`recursos.md` §4.3).
                    if (_mouse.captured && _building.building) {
                      // Construyendo: colocar y desarmar (§5).
                      if (!_leftPolled &&
                          e.buttons & kPrimaryMouseButton != 0) {
                        _building.primary();
                      }
                      if (e.buttons & kSecondaryMouseButton != 0) {
                        _building.secondary();
                      }
                      if (e.buttons & kMiddleMouseButton != 0) {
                        _building.middle();
                      }
                    } else if (_mouse.captured) {
                      if (!_leftPolled &&
                          e.buttons & kPrimaryMouseButton != 0 &&
                          !_combat.use()) {
                        _camp.use();
                      }
                      if (e.buttons & kSecondaryMouseButton != 0) {
                        _rightPress();
                      }
                    } else {
                      // El clic que captura no hace nada más; si es el
                      // derecho, queda como apretado hasta soltarlo.
                      _rightHeld = e.buttons & kSecondaryMouseButton != 0;
                      _leftHeld = e.buttons & kPrimaryMouseButton != 0;
                    }
                    _setCaptured(true);
                  }
                },
                // Con el izquierdo apretado, Flutter no manda otro
                // onPointerDown al apretar el derecho: llega como un
                // cambio de botones al mover (`combate.md` §4.4).
                onPointerMove: (e) {
                  if (mode == ViewMode.flight &&
                      _mouse.captured &&
                      !_building.building &&
                      e.buttons & kSecondaryMouseButton != 0) {
                    _rightPress();
                  }
                },
                // Soltar el clic: lanzar con la caña (`pesca_y_cocina.md`).
                onPointerUp: (e) {
                  // Capturado: el izquierdo y el derecho los sueltan los
                  // sondeos de cada cuadro; aquí solo el medio (pintar
                  // huecos) y lo demás de la obra.
                  if (_leftPolled) {
                    if (!_leftHeld) _building.release();
                    return;
                  }
                  if (e.buttons & kSecondaryMouseButton == 0) _rightHeld = false;
                  _combat.release(e.buttons);
                  _building.release();
                  if (mode == ViewMode.flight) _camp.useUp();
                },
                onPointerSignal: (e) {
                  if (e is PointerScrollEvent && mode == ViewMode.flight) {
                    // La rueda nunca hace zoom ni cambia la vista (eso es
                    // F3): a pie recorre la barra, construyendo lo de la
                    // obra (`primera_persona.md` §3.2). Windows manda la
                    // rueda con Mayús como horizontal (dx).
                    final dy = e.scrollDelta.dy != 0
                        ? e.scrollDelta.dy
                        : e.scrollDelta.dx;
                    if (_building.building) {
                      _building.wheel(dy / 100);
                    } else if (_map.spying) {
                      _map.spyWheel(dy / 100); // aumento del catalejo
                    } else {
                      _camp.wheel(dy / 100);
                    }
                  }
                },
                child: MouseRegion(
                  cursor: _mouse.captured || TrailerDirector.on
                      ? SystemMouseCursors.none
                      : MouseCursor.defer,
                  child: CameraControls(
                    controller: _game.orbit,
                    enabled: mode == ViewMode.planet,
                    // Resolución interna según la calidad
                    // (`render_quality.md`).
                    child: ValueListenableBuilder<double>(
                      valueListenable: _game.renderScale,
                      builder: (context, scale, _) => TrailerCapture.frame(
                          context, SceneView(
                      _game.scene,
                      // El video por cuadros (`trailer.md` §6): 1920×1080 y
                      // paso fijo; espera a que se guarden los cuadros.
                      pixelRatio: TrailerCapture.pixelRatio(context) ??
                          View.of(context).devicePixelRatio * scale,
                      // Sin foco, 10 cuadros por segundo (§13.8).
                      // Con tope elegido en Esc, ese (`render_quality.md`
                      // §4).
                      maxFrameRate: _away
                          ? WindowFocus.awayFrameRate
                          : WorldGame.fpsLimit,
                      onTick: (_, dt) {
                        // Solo pruebas: un cuadro lento a propósito.
                        if (WorldGame.slowFrameMs > 0) {
                          sleep(Duration(milliseconds: WorldGame.slowFrameMs));
                        }
                        if (TrailerCapture.holding) return;
                        dt = TrailerCapture.step(dt);
                        final (dx, dy) = _mouse.take();
                        // En pausa (menú en solo, `ui.md` §13.1) el
                        // mundo no avanza: ni física, ni criaturas, ni
                        // hora.
                        if (PauseMenu.pausesWorld(
                            open: _menu.open, inRoom: _coop.inRoom)) {
                          // Las teclas se siguen leyendo: Esc cierra. Sin
                          // [endFrame] la lectura de Windows quedaba vieja.
                          if (!_away) {
                            _pollKeys();
                            HeldKeys.latch.endFrame();
                          }
                          return;
                        }
                        // Sin foco (Alt+Tab, `ui.md` §13.8): en solo el
                        // mundo se detiene; en una sala sigue, sin entrada.
                        // Al volver, el primer paso es de un cuadro.
                        final away = _away;
                        if (away && !_coop.inRoom) return;
                        dt = _window.step(dt);
                        if (!away) {
                          _pollRight(mode);
                          _pollLeft(mode);
                          _pollHolds();
                        }
                        final (px, py) = away
                            ? (0.0, 0.0)
                            : _pad.look(dt, FollowCamera.sensitivity);
                        if (away) {
                          // Sin mirar ni apuntar (el mando sigue leyendo).
                        } else if (_building.active.value) {
                          _building.look(dx + px, dy + py);
                        } else if (!_creatures.wheelAim(dx, dy) &&
                            !_wild.steer(dx, dy)) {
                          // Peleando con un pez, el ratón jala
                          // (`pesca_y_cocina.md` §4.2.2).
                          // El catalejo baja la sensibilidad
                          // (`mapa_y_marcas.md` §6.2).
                          final ls = _map.lookScale;
                          _game.look((dx + px) * ls, (dy + py) * ls);
                        }
                        // Con el inicio abierto se escribe el nombre: las
                        // teclas no mueven al viajero.
                        _game.tick(
                          dt,
                          _showStart || away
                              ? FlightInput.none
                              : _wild.filterInput(_building.filterInput(
                                  _camp.filterInput(
                                      _pad.merge(FlightKeyboard.read())))),
                        );
                        if (!away) _padCamp();
                        MemLog.frame(dt);
                        // Lo soltado vuelve al pool tras 4 cuadros.
                        PooledGeometry.pool.endFrame();
                        // Las subidas perdidas se sueltan; los toques del
                        // cuadro ya se leyeron.
                        _releaseLost(HeldKeys.latch.lost());
                        HeldKeys.latch.endFrame();
                        // Si se soltó solo (otra ventana al frente).
                        if (!_mouse.captured && _wasCaptured) {
                          _wasCaptured = false;
                          WidgetsBinding.instance.addPostFrameCallback(
                            (_) => mounted ? setState(() {}) : null,
                          );
                        }
                        _wasCaptured = _mouse.captured;
                      },
                    )),
                    ),
                  ),
                ),
              ),
            ),
            // Panel de desarrollo (F4, `ui.md` §13.4): viajero, ave, hora
            // y cel shading. Nunca sale solo: la pantalla de juego queda
            // limpia y los ajustes de verdad viven en Esc › Opciones. En
            // la vista del planeta, su panel de siempre.
            if (mode != ViewMode.flight ||
                (_devPanel &&
                    !_menu.open &&
                    !_showStart &&
                    !_camp.open.value &&
                    !WorldGame.birdGallery &&
                    // Las fotos de armas salen sin paneles (§18.24).
                    !BowPhoto.on))
            Positioned(
              left: 16,
              top: 16,
              // Termina sobre las barras de vida y estamina (abajo a la
              // izquierda): nunca se pisan (`ui.md` §6).
              bottom: mode == ViewMode.flight ? _barsReserve() : 16,
              // Info arriba y, debajo, los ajustes (Calidad primero); si la
              // ventana es baja, los ajustes se desplazan en vez de salirse.
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  mode == ViewMode.flight
                      ? _FlightHud(data: _game.hud)
                      : _PlanetHud(
                          seed: _game.config!.seed,
                          generating: _generating,
                          onNewPlanet: _generating ? null : _newPlanet,
                        ),
                  if (mode == ViewMode.flight) ...[
                    const SizedBox(height: 8),
                    Flexible(
                      child: SingleChildScrollView(
                        child: _CameraSettings(
                          game: _game,
                          pad: _pad.connected,
                          onChanged: () => setState(() {}),
                        ),
                      ),
                    ),
                  ],
                ],
              ),
            ),
            if (mode == ViewMode.flight)
              Positioned.fill(child: IgnorePointer(child: _Marks(game: _game))),
            // Cómo se doma, la primera vez (`criaturas.md` §17.10.1).
            if (mode == ViewMode.flight)
              Positioned.fill(
                child: TameIntroCard(
                  show: _creatures.tameIntro,
                  onClose: _creatures.closeTameIntro,
                ),
              ),
            // El punto de mira (`recursos.md` §5.1.1): lo que se elige
            // sale de él; dorado si hay acción a tu alcance.
            if (mode == ViewMode.flight && !_showStart && !BowPhoto.on)
              Positioned.fill(
                child: IgnorePointer(
                  child: AimDotView(
                    visible: () => AimDot.visible(
                      inWorld: _game.mode.value == ViewMode.flight,
                      captured: _mouse.captured,
                      menuOpen: _menu.open ||
                          _camp.open.value ||
                          _building.panel.value != null ||
                          _villages.panelOpen,
                      bowAiming: _combat.aim.value >= 0,
                      frontView: _camp.cameraFacing,
                    ),
                    action: () => _camp.aimOnAction,
                  ),
                ),
              ),
            // La vida ya no va junto a la mira (2026-12-18, el dueño): vive
            // abajo a la izquierda con la estamina y el hambre.
            // Estamina de la montura a la derecha de la mira, mientras se
            // monta (`loop_criaturas.md` §4.2).
            if (mode == ViewMode.flight)
              Positioned.fill(
                child: IgnorePointer(
                  child: _StaminaArc(hud: _game.mountStaminaHud),
                ),
              ),
            // Blanco al quedarse sin vida y reaparecer.
            Positioned.fill(
              child: IgnorePointer(
                child: ValueListenableBuilder<double>(
                  valueListenable: _game.whiteout,
                  builder: (context, w, _) => w <= 0
                      ? const SizedBox.shrink()
                      : ColoredBox(
                          color: Color.fromRGBO(255, 252, 244, w.clamp(0.0, 1.0)),
                        ),
                ),
              ),
            ),
            // El sello «DEV» a la izquierda de los FPS mientras las
            // herramientas están en uso (`herramientas_dev.md` §6).
            Positioned(
              right: 16,
              top: 16,
              child: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  if (DevTools.available(guest: _guest) &&
                      (_devTools || DevTools.anyCheat)) ...[
                    const _DevBadge(),
                    const SizedBox(width: 6),
                  ],
                  _FpsBadge(fps: _game.fps, worst: _game.worstFrameMs),
                ],
              ),
            ),
            // Carrera en el centro: neblina, cuenta y podio.
            Positioned.fill(
              child: IgnorePointer(child: RaceHudView(hud: _race.hud)),
            ),
            // Zona B (`ui.md` §6): una sola columna arriba al centro, así
            // nada se tapa: aviso del sistema, carrera, avisos cortos,
            // plumas y faroles, y avisos de las aldeas.
            Positioned(
              left: 0,
              right: 0,
              top: 16,
              child: IgnorePointer(
                child: Center(
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      if (_banner != null && !_showStart)
                        Padding(
                          padding: const EdgeInsets.only(bottom: 8),
                          child: UiToast(_banner!, accent: UiColors.sky),
                        ),
                      RaceTopView(hud: _race.hud),
                      CombatTimelineView(view: _combat.hud),
                      const SizedBox(height: 8),
                      if (mode == ViewMode.flight && !_showStart)
                        ToastView(model: _camp),
                      LoopHudView(hud: _loop.hud),
                      const SizedBox(height: 8),
                      VillageNoticeView(controller: _villages),
                    ],
                  ),
                ),
              ),
            ),
            // Recursos (`recursos.md` §8): barra, aviso junto a la mira,
            // avisos arriba, el inventario y el negro al dormir.
            if (mode == ViewMode.flight && !_showStart) ...[
              Positioned(
                left: 0,
                right: 0,
                bottom: 18,
                child: Center(
                  // Se va al construir y con el mapa o el catalejo
                  // (`ui.md` R6: no se pisan con su lectura).
                  child: ListenableBuilder(
                    listenable: Listenable.merge(
                        [_building.active, _map.isOpen, _map.spy]),
                    builder: (_, child) => UiFade(
                      visible: !_building.active.value &&
                          !_map.isOpen.value &&
                          !_map.spying,
                      child: child!,
                    ),
                    child: HotbarView(model: _camp),
                  ),
                ),
              ),
              // Equipo (`combate.md` §6): armadura, mano y complemento.
              Positioned(
                left: 16,
                bottom: 18,
                child: IgnorePointer(
                  child: Column(
                    key: _barsKey,
                    mainAxisSize: MainAxisSize.min,
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      // Vida, estamina y maná grandes (§4.1.1).
                      PlayerBarsView(bars: _combat.bars),
                      const SizedBox(height: 8),
                      GearSlotsView(gear: _combat.gear),
                    ],
                  ),
                ),
              ),
              Positioned.fill(
                // Align: sin él la tarjeta se estira a toda la pantalla.
                child: IgnorePointer(
                    // Con la caña en la mano baja (no tapa el anillo de la
                    // mira, `pesca_y_cocina.md` §4.2.9).
                    child: ValueListenableBuilder<bool>(
                        valueListenable: _wild.lowPrompt,
                        builder: (_, low, child) => AnimatedAlign(
                            duration: UiMotion.quick,
                            alignment: Alignment(0, low ? 0.3 : 0.16),
                            child: child),
                        // Con un panel en la zona E (aldeano o pelea), el
                        // aviso se aparta: a 720p se pisaban (`ui.md` §6).
                        child: ListenableBuilder(
                          listenable: Listenable.merge(
                              [_villages.panel, _combat.hud]),
                          builder: (_, child) => UiFade(
                              visible: _villages.panel.value == null &&
                                  !(_combat.hud.value?.inFight ?? false),
                              child: child!),
                          child: PromptView(model: _camp),
                        ))),
              ),
              Positioned.fill(child: WildHudView(_wild)),
              // Avisos de botín abajo a la izquierda (`recursos.md` §8.2),
              // encima de las barras y el equipo (no se enciman).
              Positioned(
                left: 16,
                bottom: 18 + _barsHeight + 12,
                child: IgnorePointer(
                  child: LootFeedView(
                    feed: _camp.lootFeed,
                    frame: _camp.lootFrame,
                    clock: () => _camp.lootClock,
                  ),
                ),
              ),
              Positioned.fill(child: BuildingOverlay(controller: _building)),
              Positioned.fill(
                child: BuildCatalog(
                  controller: _building,
                  onClose: () => _setCaptured(true),
                ),
              ),
              Positioned.fill(
                child: ValueListenableBuilder<bool>(
                  valueListenable: _camp.open,
                  // Sale con fundido (`ui.md` R7); entra con el suyo.
                  builder: (context, open, _) => AnimatedSwitcher(
                    duration: UiMotion.quick,
                    child: open
                        ? InventoryPanel(model: _camp, commands: _panel.stream)
                        : const SizedBox.shrink(),
                  ),
                ),
              ),
              Positioned.fill(
                child: IgnorePointer(
                  child: ValueListenableBuilder<double>(
                    valueListenable: _camp.sleepFade,
                    builder: (context, f, _) => f <= 0
                        ? const SizedBox.shrink()
                        : ColoredBox(
                            color: Color.fromRGBO(8, 10, 24, f.clamp(0.0, 1.0))),
                  ),
                ),
              ),
            ],
            // Rueda de compañeras (mantener V) y quién está afuera.
            if (mode == ViewMode.flight && !_showStart) ...[
              Positioned.fill(
                child: IgnorePointer(
                  child: Center(
                    child: CompanionWheelView(view: _creatures.wheelView),
                  ),
                ),
              ),
            ],
            // Zona E (`ui.md` §6): una columna abajo al centro, sobre la
            // Estamina bajo la mira y destello del parry (`combate.md`
            // §4.1, §4.4).
            if (mode == ViewMode.flight && !_showStart)
              Positioned.fill(
                child: CombatCrossView(
                  view: _combat.hud,
                  flash: _combat.flash,
                  aim: _combat.aim,
                  hitMark: _combat.hitMark,
                  hitMarkFull: () => _combat.hitMarkFull,
                  hurt: _combat.hurt,
                  hurtAngle: () => _combat.hurtAngle,
                ),
              ),
            // Los números de daño de tus golpes (§18.5).
            if (mode == ViewMode.flight && !_showStart)
              Positioned.fill(child: CombatDamageView(pops: _combat.pops)),
            // barra (la barra mide ~70 px × escala): panel del aldeano,
            // avisos de criaturas y la pista de construir.
            Positioned(
              left: 0,
              right: 0,
              bottom: 24 + 80 * UiScale.of(context),
              child: IgnorePointer(
                child: Center(
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      CombatBottomView(view: _combat.hud),
                      const SizedBox(height: 8),
                      VillagePanelView(controller: _villages),
                      AltarPanelView(panel: _tracks.altar),
                      TitanPanelView(panel: _colossus.panel),
                      const SizedBox(height: 8),
                      CreatureHudView(hud: _creatures.hud),
                      if (mode == ViewMode.flight && !_showStart) ...[
                        const SizedBox(height: 8),
                        ValueListenableBuilder<bool>(
                          valueListenable: _building.active,
                          builder: (_, building, _) => building
                              ? const SizedBox.shrink()
                              : BuildingHintView(controller: _building),
                        ),
                        const SizedBox(height: 8),
                        FarmHintView(controller: _farm),
                        DigHintView(controller: _dig),
                        // Volver a la fogata (`volver_a_la_fogata.md`).
                        ValueListenableBuilder<String?>(
                          valueListenable: _camp.recallHint,
                          builder: (context, text, _) => AnimatedSwitcher(
                            duration: UiMotion.quick,
                            child: text == null
                                ? const SizedBox.shrink()
                                : UiPrompt(text,
                                    key: ValueKey(text.startsWith('P')
                                        ? 'p'
                                        : 'canal')),
                          ),
                        ),
                      ],
                    ],
                  ),
                ),
              ),
            ),
            // Registro de la pelea: a la izquierda, al medio (la zona A
            // solo se usa con el mouse suelto).
            Positioned(
              left: 16,
              top: 0,
              bottom: 0,
              child: IgnorePointer(
                child: Center(child: CombatLogView(view: _combat.hud)),
              ),
            ),
            Positioned.fill(
              child: IgnorePointer(
                child: CodexView(
                  controller: _creatures,
                  trinket: () => _combat.equipment.trinket,
                  diary: _diary,
                ),
              ),
            ),
            // Primeros pasos (`guia.md`): arriba a la derecha, debajo de
            // los FPS; fuera de la pantalla de inicio y de construir. Con
            // el mouse suelto, la sala (`coop.md` §7) va debajo, en la
            // misma columna: antes se dibujaban una encima de la otra
            // (`ui.md` §6, zonas).
            if (mode == ViewMode.flight && !_showStart && !BowPhoto.on)
              Positioned(
                right: 16,
                top: 56,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.end,
                  children: [
                    IgnorePointer(
                      child: ValueListenableBuilder<bool>(
                        valueListenable: _building.active,
                        builder: (_, building, _) => building
                            ? const SizedBox.shrink()
                            // Con el mapa o el catalejo, fuera (`ui.md` R6).
                            : ListenableBuilder(
                                listenable:
                                    Listenable.merge([_map.isOpen, _map.spy]),
                                builder: (_, child) => UiFade(
                                  visible: !_map.isOpen.value && !_map.spying,
                                  child: child!,
                                ),
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.end,
                                  mainAxisSize: MainAxisSize.min,
                                  children: [
                                    if (CodicePhoto.dir == null)
                                      GuideCard(guide: _guide),
                                    CodexHintsCard(hints: _hints),
                                  ],
                                ),
                              ),
                      ),
                    ),
                    if (!_mouse.captured && !_map.isOpen.value) ...[
                      const SizedBox(height: 8),
                      CoopRoomPanel(
                        coop: _coop,
                        onOpenStart: () => setState(() => _showStart = true),
                      ),
                    ],
                  ],
                ),
              ),
            if (mode == ViewMode.flight && !_showStart)
              Positioned.fill(child: ControlsPanel(guide: _guide)),
            if (mode == ViewMode.flight && !_showStart)
              Positioned(
                left: 0,
                right: 0,
                bottom: 150,
                child: RackStrip(practice: _practice),
              ),
            if (_showStart && mode == ViewMode.flight)
              Positioned.fill(
                child: CoopStartPanel(coop: _coop, onClose: _closeStart),
              ),
            Positioned.fill(child: KeyNotice(controller: _notice)),
            if (_devTools && !_showStart && DevTools.available(guest: _guest))
              Positioned.fill(
                child: DevToolsPanel(
                  key: ValueKey(_devTab),
                  initialTab: _devTab,
                  host: _devHost,
                  onClose: () => setState(() => _devTools = false),
                ),
              ),
            // Zona F (`ui.md` §6): abajo a la derecha, en columna, quién
            // está afuera y el radar de los demás (`coop.md` §6.1).
            if (mode == ViewMode.flight && !_showStart)
              Positioned(
                right: 16,
                bottom: 16,
                child: IgnorePointer(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.end,
                    children: [
                      // Montado en pelea: la montura y sus teclas arriba
                      // de la píldora del ave y del radar, en la misma
                      // columna: nunca se pisan (`combate.md` §9.2).
                      CombatMountView(view: _combat.hud, gap: 8),
                      CompanionOutView(out: _creatures.outNow),
                      const SizedBox(height: 8),
                      // El minimapa (`mapa_y_marcas.md` §2).
                      MiniMap(map: _map, others: _coop.radar),
                    ],
                  ),
                ),
              ),
            // El catalejo y el mapa grande (`mapa_y_marcas.md` §4, §6).
            if (mode == ViewMode.flight && !_showStart)
              Positioned.fill(child: SpyglassView(map: _map)),
            if (mode == ViewMode.flight && !_showStart && _map.isOpen.value)
              Positioned.fill(
                child: MapScreen(map: _map, onClose: _map.close),
              ),
            // Menú de pausa (`ui.md` §13): encima de todo el HUD.
            if (mode == ViewMode.flight && !_showStart)
              Positioned.fill(
                child: PauseMenuView(
                  menu: _menu,
                  onChoose: _onMenuChoice,
                  inRoom: () => _coop.inRoom,
                  updates: _updates,
                  graphics: GraphicsHooks(
                    quality: _game.qualityMode,
                    renderScale: _game.renderScale,
                    setQuality: _game.setQualityMode,
                  ),
                  guideHidden: () => _guide.hidden,
                  onToggleGuide: () {
                    _guide.toggleHidden();
                    _hints.refresh();
                  },
                  onShowControls: () {
                    _menu.close();
                    if (!_guide.controlsOpen.value) _guide.toggleControls();
                  },
                  onChanged: () => setState(() {}),
                  // Personaje (§13.7): armadura y complemento.
                  character: CharacterHooks(
                    armor: () => _combat.equipment.armor,
                    trinket: () => _combat.equipment.trinket,
                    changed: _combat.gear,
                    count: _camp.inventory.count,
                    wear: _combat.wear,
                    takeOff: (s) =>
                        _combat.takeOffSlot(armor: s == GearSlot.armor),
                    hand: HandHooks(
                      bar: () => _camp.inventory.slots
                          .take(_digits.length) // las 8 de la barra
                          .toList(),
                      selected: () => _camp.selected.value,
                      select: _camp.select,
                      changed: Listenable.merge(
                          [_camp.revision, _camp.selected]),
                    ),
                  ),
                ),
              ),
            // Versión, actualización y notas del parche (`distribution.md`).
            if (_showStart && mode == ViewMode.flight)
              Positioned(
                right: 16,
                bottom: 16,
                child: UpdateCorner(
                    beforeExit: _coop.leave, controller: _updates),
              ),
          ]),
        ),
      ),
    );
  }
}

/// Contador de cuadros por segundo: verde si va a 55+, ámbar si baja, rojo
/// si va mal. Sirve para vigilar que todo vaya a 60.
/// «DEV»: las herramientas de desarrollo están en uso.
class _DevBadge extends StatelessWidget {
  const _DevBadge();

  @override
  Widget build(BuildContext context) => DecoratedBox(
        decoration: BoxDecoration(
          color: const Color(0xCCB0412E),
          borderRadius: BorderRadius.circular(6),
        ),
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 7, vertical: 2),
          child: Text(
            'DEV',
            style: Theme.of(context).textTheme.labelSmall?.copyWith(
                  color: Colors.white,
                  fontWeight: FontWeight.w700,
                  letterSpacing: 1.2,
                ),
          ),
        ),
      );
}

class _FpsBadge extends StatelessWidget {
  const _FpsBadge({required this.fps, required this.worst});
  final ValueListenable<double> fps;
  final ValueListenable<double> worst;

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: Listenable.merge([fps, worst]),
      builder: (context, _) {
        final v = fps.value;
        final w = worst.value;
        final color = v >= 55
            ? const Color(0xFF8BE38B)
            : v >= 40
            ? const Color(0xFFFFD27A)
            : const Color(0xFFFF7A7A);
        return DecoratedBox(
          decoration: BoxDecoration(
            color: Colors.black.withValues(alpha: 0.35),
            borderRadius: BorderRadius.circular(8),
          ),
          child: Padding(
            padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
            child: Text(
              // El peor cuadro: más de ~25 ms se siente como tirón.
              '${v.round()} FPS · peor ${w.round()} ms',
              style: Theme.of(context).textTheme.bodySmall?.copyWith(
                color: color,
                fontFeatures: const [FontFeature.tabularFigures()],
              ),
            ),
          ),
        );
      },
    );
  }
}

class _Panel extends StatelessWidget {
  const _Panel({required this.children});
  final List<Widget> children;

  // Papel del cuaderno (`ui.md` R2), con el tema de papel para los
  // deslizadores, interruptores y botones de los ajustes.
  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return UiPaperTheme(
      child: UiCard(
        padding: EdgeInsets.all(UiSpace.md * k),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisSize: MainAxisSize.min,
          children: children,
        ),
      ),
    );
  }
}

class _FlightHud extends StatelessWidget {
  const _FlightHud({required this.data});
  final ValueListenable<FlightHudData?> data;

  @override
  Widget build(BuildContext context) {
    final small = UiPaperTheme.of(context).textTheme.bodySmall;
    return ValueListenableBuilder<FlightHudData?>(
      valueListenable: data,
      builder: (_, d, _) {
        if (d == null) return const SizedBox.shrink();
        return _Panel(
          children: [
            Text(
              d.mounted ? 'En el ave' : 'Viajero',
              style: small?.copyWith(color: UiColors.ink),
            ),
            Text(
              'Ave: ${d.bird}',
              style: small?.copyWith(color: UiColors.inkMuted),
            ),
            const SizedBox(height: 6),
            Text(
              '${d.state} · altura ${d.altitude.toStringAsFixed(1)}',
              style: small?.copyWith(
                color: d.inUpdraft ? UiColors.goldInk : UiColors.inkMuted,
              ),
            ),
            if (d.birdComing)
              Text(
                'El ave viene volando…',
                style: small?.copyWith(color: UiColors.goldInk),
              ),
            const SizedBox(height: 6),
            _Speedometer(speed: d.speed, max: d.maxSpeed),
            const SizedBox(height: 8),
            Text(
              d.mounted
                  ? 'W/S subir·bajar · A/D girar · Espacio aletear\n'
                      'Shift impulso · E bajarte\n'
                      'F1: todos los controles · F2: primeros pasos'
                  : 'WASD caminar · Shift correr · Espacio saltar\n'
                      'E montar o llamar al ave · Tab inventario\n'
                      'F1: todos los controles · F2: primeros pasos',
              style: small?.copyWith(color: UiColors.inkMuted, height: 1.4),
            ),
          ],
        );
      },
    );
  }
}

class _PlanetHud extends StatelessWidget {
  const _PlanetHud({
    required this.seed,
    required this.generating,
    required this.onNewPlanet,
  });

  final int seed;
  final bool generating;
  final VoidCallback? onNewPlanet;

  @override
  Widget build(BuildContext context) {
    final text = UiPaperTheme.of(context).textTheme;
    return _Panel(
      children: [
        Text(
          'Worldloom',
          style: text.titleMedium?.copyWith(color: UiColors.ink),
        ),
        Text(
          'Semilla $seed',
          style: text.bodySmall?.copyWith(color: UiColors.inkMuted),
        ),
        const SizedBox(height: 4),
        Text(
          'Arrastra para girar · rueda para acercar · Tab volar',
          style: text.bodySmall?.copyWith(color: UiColors.inkMuted),
        ),
        const SizedBox(height: 8),
        FilledButton.tonalIcon(
          onPressed: onNewPlanet,
          icon: generating
              ? const SizedBox.square(
                  dimension: 16,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              : const Icon(Icons.public),
          label: const Text('Nuevo planeta'),
        ),
      ],
    );
  }
}

class _CenteredText extends StatelessWidget {
  const _CenteredText(this.message, {this.loading = false});
  final String message;
  final bool loading;

  @override
  Widget build(BuildContext context) {
    return ColoredBox(
      color: const Color(0xFF0E1A24),
      child: Center(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (loading) const CircularProgressIndicator(),
            const SizedBox(height: 16),
            Text(
              message,
              textAlign: TextAlign.center,
              style: const TextStyle(color: Colors.white70),
            ),
          ],
        ),
      ),
    );
  }
}

/// Velocímetro: la rapidez con número y una barra que se llena hacia el
/// tope; se pone dorada cuando vas a más de 3/4 del tope.
class _Speedometer extends StatelessWidget {
  const _Speedometer({required this.speed, required this.max});

  final double speed;
  final double max;

  @override
  Widget build(BuildContext context) {
    final small = UiPaperTheme.of(context).textTheme.bodySmall;
    final fraction = (speed / max).clamp(0.0, 1.0);
    final color = fraction > 0.75
        ? UiColors.goldInk
        : UiColors.sky;
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        SizedBox(
          width: 130 * UiScale.of(context),
          child: Text(
            'rapidez ${speed.toStringAsFixed(1)}',
            style: small?.copyWith(color: UiColors.inkMuted),
          ),
        ),
        SizedBox(
          width: 110 * UiScale.of(context),
          height: 6,
          child: ClipRRect(
            borderRadius: BorderRadius.circular(3),
            child: LinearProgressIndicator(
              value: fraction,
              backgroundColor: UiColors.paperDeep,
              valueColor: AlwaysStoppedAnimation(color),
            ),
          ),
        ),
      ],
    );
  }
}

/// Ajustes de la cámara (`camera.md` §6): aparecen con el mouse suelto.
/// Panel de desarrollo (F4, `ui.md` §13.4): el ave, la hora y el cel
/// shading en vivo. Lo del jugador (calidad, sonido, controles) vive en
/// Esc › Opciones (`pause_menu_view.dart`).
class _CameraSettings extends StatelessWidget {
  const _CameraSettings({
    required this.game,
    required this.pad,
    required this.onChanged,
  });
  final WorldGame game;

  /// El control conectado (nombre) o null.
  final ValueListenable<String?> pad;
  final VoidCallback onChanged;

  List<Widget> _celSlider(TextStyle? small, String label, double value,
      double min, double max, String what, ValueChanged<double> set) => [
        Text('$label · ${value.toStringAsFixed(2)}',
            style: small?.copyWith(color: UiColors.ink)),
        // Qué cambia y dónde mirarlo (pedido del dueño: "no noto nada").
        Text(what,
            style: small?.copyWith(color: UiColors.inkMuted)),
        SizedBox(
          height: 26,
          child: Slider(
            value: value.clamp(min, max),
            min: min,
            max: max,
            onChanged: (v) {
              set(v);
              CelStyle.changed();
              onChanged();
            },
          ),
        ),
      ];

  static String _clock(double h) {
    final minutes = (h * 60).round() % (24 * 60);
    final hh = (minutes ~/ 60).toString().padLeft(2, '0');
    final mm = (minutes % 60).toString().padLeft(2, '0');
    return '$hh:$mm';
  }

  @override
  Widget build(BuildContext context) {
    final small = UiPaperTheme.of(context).textTheme.bodySmall;
    // Los clics en el papel no pasan al mundo (no capturan el mouse), y
    // los controles no se quedan con el teclado: si no, Espacio (aletear)
    // volvía a apretar el último botón o interruptor tocado.
    return Listener(
      behavior: HitTestBehavior.opaque,
      child: ExcludeFocus(
        child: _settings(context, small),
      ),
    );
  }

  Widget _settings(BuildContext context, TextStyle? small) {
    return SizedBox(
      width: 360 * UiScale.of(context),
      child: _Panel(
        children: [
          Text('Desarrollo (F4) · Worldloom v$appVersion',
              style: small?.copyWith(color: UiColors.inkMuted)),
          // Si el juego ve el control (para saberlo sin esperar el aviso).
          ValueListenableBuilder<String?>(
            valueListenable: pad,
            builder: (context, name, _) => Text(
              name == null
                  ? 'Control: ninguno detectado'
                  : 'Control: $name',
              style: small?.copyWith(
                  color: name == null
                      ? UiColors.inkMuted
                      : UiColors.moss),
            ),
          ),
          const SizedBox(height: 4),
          // Tu ave (`mount.md` §14.7): linaje y, dentro de él, otra.
          Text('Tu ave · ${game.birdName}',
              style: small?.copyWith(color: UiColors.ink)),
          const SizedBox(height: 4),
          Wrap(
            spacing: 4,
            runSpacing: 4,
            children: [
              for (final l in BirdLineage.values)
                ChoiceChip(
                  label: Text(
                      '${l.label[0].toUpperCase()}${l.label.substring(1)}',
                      style: const TextStyle(fontSize: UiFontSize.tiny)),
                  selected: game.birdLineage == l,
                  visualDensity: VisualDensity.compact,
                  onSelected: (_) {
                    final seed = firstSeedOf(l, from: game.birdSeed + 1);
                    game.chooseBird(seed);
                    CameraSettingsStore.saveBird(seed);
                    onChanged();
                  },
                ),
              ActionChip(
                label: const Text('Otra', style: TextStyle(fontSize: UiFontSize.tiny)),
                visualDensity: VisualDensity.compact,
                onPressed: () {
                  final seed = firstSeedOf(game.birdLineage,
                      from: game.birdSeed + 1);
                  game.chooseBird(seed);
                  CameraSettingsStore.saveBird(seed);
                  onChanged();
                },
              ),
            ],
          ),
          const SizedBox(height: 8),
          // Hora del día en vivo (pedido del dueño): mientras se arrastra
          // cambian el sol, el cielo, la neblina y la luz.
          ValueListenableBuilder<double>(
            valueListenable: game.hour,
            builder: (context, hour, _) => Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'Hora del día · ${_clock(hour)}',
                  style: small?.copyWith(color: UiColors.ink),
                ),
                Slider(
                  value: hour.clamp(0.0, 24.0),
                  min: 0,
                  max: 24,
                  onChanged: game.setHour,
                ),
              ],
            ),
          ),
          // Cel shading en vivo (pedido del dueño: "no se nota", que se
          // pueda ajustar).
          Text('Cel shading', style: small?.copyWith(color: UiColors.ink)),
          ..._celSlider(small, 'Intensidad', CelStyle.strength, 0, 1,
              '0: luz realista, se ve el relieve de cada triángulo. 1: dibujo de dos tonos parejos.',
              (v) => CelStyle.strength = v),
          ..._celSlider(small, 'Borde (duro → suave)', CelStyle.softness,
              0.005, 0.2,
              'Orilla de las sombras de nubes y de árboles: nítida o difuminada.',
              (v) => CelStyle.softness = v),
          ..._celSlider(small, 'Tono medio', CelStyle.midTone, 0.3, 1,
              'Cuánta luz queda bajo una nube y en las laderas de canto al sol.',
              (v) => CelStyle.midTone = v),
          ..._celSlider(small, 'Fuerza del sol', CelStyle.sunGain, 0.4, 1.6,
              'Brillo de todo lo que da el sol (lo sombreado no cambia).',
              (v) => CelStyle.sunGain = v),
          ..._celSlider(small, 'Sombra fría', CelStyle.shadowCool, 0, 1,
              'Color de las sombras: 0 gris, 1 azul lavanda. Míralo bajo una nube o un árbol.',
              (v) => CelStyle.shadowCool = v),
          ..._celSlider(small, 'Colores planos', CelStyle.flatColors, 0, 1,
              'Moteado del pasto del suelo y vetas de rocas y troncos: 0 con textura, 1 liso.',
              (v) => CelStyle.flatColors = v),
          ..._celSlider(small, 'Brillo de contorno', CelStyle.rim, 0, 2,
              'Borde claro en las siluetas de colinas y rocas al sol (más fuerte mirando al sol).',
              (v) => CelStyle.rim = v),
          Text('Acuarela', style: small?.copyWith(color: UiColors.ink)),
          ..._celSlider(small, 'Bandas que respiran', CelStyle.breathe, 0, 1,
              'El borde entre luz y sombra se ondula como pincelada (fijo al mundo). Mira una ladera.',
              (v) => CelStyle.breathe = v),
          ..._celSlider(small, 'Borde de pigmento', CelStyle.pigment, 0, 1,
              'Franja oscura donde cambia el tono: orilla de sombras de árboles y nubes.',
              (v) => CelStyle.pigment = v),
          ..._celSlider(small, 'Papel', CelStyle.paper, 0, 1,
              'Textura de papel y granitos de pigmento en las sombras.',
              (v) => CelStyle.paper = v),
          ..._celSlider(small, 'Color que sangra', CelStyle.bleed, 0, 1,
              'La sombra conserva y aviva el color propio, como un lavado húmedo.',
              (v) => CelStyle.bleed = v),
          ..._celSlider(small, 'Nubes blandas', CelStyle.cloudSoft, 0, 1,
              '0: con todas las bolitas. 1: bultos grandes y suaves, como pintados.',
              (v) => CelStyle.cloudSoft = v),
          ..._celSlider(small, 'Nubes cálidas', CelStyle.cloudWarm, 0, 1,
              'Lado al sol dorado y lado en sombra azul (0: blanco y gris).',
              (v) => CelStyle.cloudWarm = v),
          Align(
            alignment: Alignment.centerLeft,
            child: TextButton(
              onPressed: () {
                CelStyle.reset();
                onChanged();
              },
              child: const Text('Valores por defecto'),
            ),
          ),
        ],
      ),
    );
  }
}

/// Marcas sobre la imagen: «E Montar» sobre el ave y, mientras viene
/// volando, una flecha en el borde que dice desde dónde llega.
class _Marks extends StatelessWidget {
  const _Marks({required this.game});
  final WorldGame game;

  @override
  Widget build(BuildContext context) {
    final small = Theme.of(context).textTheme.bodySmall;
    return LayoutBuilder(
      builder: (context, box) => ValueListenableBuilder<WorldMarks>(
        valueListenable: game.marks,
        builder: (context, m, _) {
          final w = box.maxWidth, h = box.maxHeight;
          final children = <Widget>[];
          // «E  Montar» ya no flota sobre el ave: va en el aviso bajo la
          // mira, con el objetivo único (`recursos.md` §5.1).
          final coming = m.birdComing;
          if (coming != null) {
            final p = game.project(coming, w, h);
            const margin = 40.0;
            final inside = !p.behind &&
                p.x > margin && p.x < w - margin &&
                p.y > margin && p.y < h - margin;
            if (!inside) {
              // En el borde, en la dirección donde está.
              final dx = p.x - w / 2, dy = p.y - h / 2;
              final len = math.sqrt(dx * dx + dy * dy);
              final ux = len > 0 ? dx / len : 0.0, uy = len > 0 ? dy / len : -1.0;
              final k = math.min(
                (w / 2 - margin) / math.max(ux.abs(), 1e-6),
                (h / 2 - margin) / math.max(uy.abs(), 1e-6),
              );
              children.add(Positioned(
                left: w / 2 + ux * k - 18,
                top: h / 2 + uy * k - 18,
                width: 36,
                height: 36,
                child: Transform.rotate(
                  angle: math.atan2(uy, ux) + math.pi / 2,
                  child: Icon(Icons.navigation,
                      color: const Color(0xFFFFD27A).withValues(alpha: 0.85),
                      size: 30),
                ),
              ));
            }
          }
          // Corazones grandes de las salvajes (`criaturas.md` §17.10.2);
          // su texto (lo que puedes hacer) va justo debajo, en [m.tags].
          for (final tag in m.hearts) {
            final p = game.project(tag.at, w, h);
            if (p.behind) continue;
            children.add(Positioned(
              left: p.x - 220,
              bottom: h - p.y + 6,
              width: 440,
              child: Center(child: HeartRow(tag: tag)),
            ));
          }
          for (final tag in m.tags) {
            final p = game.project(tag.at, w, h);
            if (p.behind) continue;
            final alpha = 1 - 0.6 * tag.far;
            children.add(Positioned(
              left: p.x - 80,
              top: p.y - 26,
              width: 160,
              child: Center(
                child: Text(
                  tag.name,
                  style: small?.copyWith(
                    color: Colors.white.withValues(alpha: alpha),
                    shadows: const [
                      Shadow(blurRadius: 3, color: Colors.black54),
                    ],
                  ),
                ),
              ),
            ));
          }
          return Stack(children: children);
        },
      ),
    );
  }
}

/// El arco de la estamina de la montura (§4.2): a la derecha de la mira,
/// visible mientras se monta; dorado y más largo con comida; vacío,
/// parpadea suave.
class _StaminaArc extends StatefulWidget {
  const _StaminaArc({required this.hud});

  final ValueListenable<MountStaminaHud?> hud;

  @override
  State<_StaminaArc> createState() => _StaminaArcState();
}

class _StaminaArcState extends State<_StaminaArc>
    with SingleTickerProviderStateMixin {
  late final AnimationController _blink = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 900),
  );

  /// El último que se vio, para seguir dibujándolo mientras se desvanece.
  MountStaminaHud _last = const MountStaminaHud(
      fraction: 1, arcScale: 1, buffed: false, exhausted: false);

  @override
  void dispose() {
    _blink.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return RepaintBoundary(
      child: ValueListenableBuilder<MountStaminaHud?>(
        valueListenable: widget.hud,
        builder: (context, h, _) {
          if (h != null) _last = h;
          final blink = h != null && h.exhausted;
          if (blink && !_blink.isAnimating) {
            _blink.repeat(reverse: true);
          } else if (!blink && _blink.isAnimating) {
            _blink.stop();
            _blink.value = 0;
          }
          return AnimatedOpacity(
            opacity: h == null ? 0 : 1,
            duration: const Duration(milliseconds: 500),
            child: Center(
              child: AnimatedBuilder(
                animation: _blink,
                builder: (context, _) => CustomPaint(
                  // Más ancho que la vida: montado, la cabeza de la montura
                  // queda detrás de la mira y el arco chico se perdía.
                  size: const Size(84, 84),
                  painter: _StaminaPainter(_last, 1 - 0.6 * _blink.value),
                ),
              ),
            ),
          );
        },
      ),
    );
  }
}

class _StaminaPainter extends CustomPainter {
  _StaminaPainter(this.hud, this.alpha);

  final MountStaminaHud hud;
  final double alpha;

  @override
  void paint(Canvas canvas, Size size) {
    final rect = Offset.zero & size;
    // Del lado derecho, centrado a la altura de la mira; se llena de abajo
    // hacia arriba, como la vida a la izquierda.
    final sweep = math.pi * 0.8 * hud.arcScale;
    final bottom = sweep / 2;
    // Borde oscuro suave: se lee sobre el pasto claro y el cielo.
    final edge = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = 7
      ..strokeCap = StrokeCap.round
      ..color = const Color(0x40202818);
    canvas.drawArc(rect, bottom, -sweep, false, edge);
    final back = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = 4
      ..strokeCap = StrokeCap.round
      ..color = const Color(0x66FFFFFF);
    canvas.drawArc(rect, bottom, -sweep, false, back);
    final base = hud.buffed ? const Color(0xFFF2C14E) : const Color(0xFF9ED68F);
    final fill = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = hud.buffed ? 5 : 4
      ..strokeCap = StrokeCap.round
      ..color = base.withValues(alpha: alpha.clamp(0.0, 1.0));
    if (hud.fraction > 0) {
      canvas.drawArc(rect, bottom, -sweep * hud.fraction, false, fill);
    }
  }

  @override
  bool shouldRepaint(_StaminaPainter old) =>
      old.hud != hud || old.alpha != alpha;
}

/// La estación de la cola como la conoce la granja (la mesa de cantero no
/// la atienden ayudantes, `granja.md` §9.7).
CraftStation? _craftKind(Station s) => switch (s) {
      Station.workbench => CraftStation.bench,
      Station.kiln => CraftStation.kiln,
      Station.loom => CraftStation.loom,
      Station.anvil => CraftStation.anvil,
      Station.woodpile => CraftStation.woodpile,
      _ => null,
    };
