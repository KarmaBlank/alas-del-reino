import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart' show Node;
import 'package:vector_math/vector_math.dart' as vm;

import '../../audio/domain/sfx_rules.dart' show SfxKind;
import '../../audio/presentation/game_sounds.dart';
import '../../audio/domain/world_sounds.dart' as sounds;
import '../../camp/data/camp_store.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../combat/domain/bow.dart' show ArrowTarget;
import '../../cooking/domain/cooking.dart';
import '../../cooking/presentation/cooking_controller.dart';
import '../../coop/domain/world_owner.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../creatures/domain/creature_family.dart' show Food;
import '../../creatures/domain/creature_genome.dart' show mixSeed;
import '../../creatures/domain/food_click.dart';
import '../../creatures/domain/sight_line.dart';
import '../../fishing/domain/bait_watch.dart';
import '../../fishing/domain/dive_hint.dart';
import '../../fishing/domain/fishing_line.dart';
import '../../fishing/domain/breath.dart';
import '../../fishing/domain/cast_guide.dart';
import '../../flight/domain/flight_input.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../fishing/domain/fish_landing.dart';
import '../../fishing/domain/fish_school.dart';
import '../../fishing/domain/fish_stock.dart';
import '../../fishing/presentation/underwater_fx.dart';
import '../../fishing/domain/fishing_minigame.dart';
import '../../fishing/domain/rod_aim.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../resources/domain/world_changes.dart';
import '../../world/data/planet_flight_world.dart';
import '../../world/presentation/world_game.dart';
import '../domain/animal_agent.dart';
import '../domain/animal_hitbox.dart';
import '../domain/fauna_hitbox.dart';
import '../domain/animal_rig.dart';
import '../domain/fauna_bridge.dart';
import '../domain/game_animals.dart';
import '../domain/pond_life.dart'
    show FishShadows, ShadowFish, ShadowSpec, WaterGround;
import '../domain/surface_cells.dart';
import '../domain/wild_spawner.dart';
import '../../mount/domain/mount_stamina.dart';
import 'fauna_bodies.dart';
import 'wild_ambient.dart';
import 'wild_view.dart';

/// El suelo de los animales, preguntado al planeta.
class _Ground implements WaterGround, AnimalGroundAt {
  _Ground(this.world);
  final PlanetFlightWorld world;
  @override
  double floorRadius(vm.Vector3 d) => world.floorRadius(d);
  @override
  double floorRadiusAt(vm.Vector3 d, double feet) =>
      world.floorRadiusFor(d, feet);
  @override
  bool isWater(vm.Vector3 d) => world.isWater(d);
  @override
  double surfaceRadius(vm.Vector3 d) => world.surfaceRadius(d);
}

/// Un animal vivo con su celda (para olvidarlo al alejarse).
class _Live {
  _Live(this.agent, this.spawn);
  final AnimalAgent agent;
  final AnimalSpawn spawn;

  /// Se va (lejos): se encoge y se quita.
  bool leaving = false;
  final List<PartPose> poses = [];

  /// Lejos va a medio ritmo (§13.6): el tiempo que le falta pasar y si
  /// dio un paso este cuadro (solo entonces se rehace la pose).
  double pending = 0;
  bool stepped = true;

  /// Lo que su cuerpo de esqueleto lee cada cuadro (F3a).
  late final FaunaInput input = FaunaInput(agent.id, agent.def.kind);

  /// Si está en la tanda de los lejanos ([WildView.landFar]).
  bool inFar = false;

  /// Si algo tapa la vista al jugador (§13.3.1) y cuándo se vuelve a ver.
  bool playerHidden = false;
  double sightIn = 0;

  /// Quieto en su lugar (para las fotos, `--foto-fauna`): no da pasos.
  bool frozen = false;
}

/// Lo que se muestra en el HUD de la fase 8 (barra de pesca, aliento y
/// efectos de comida). Se lee en cada cuadro con un `CustomPainter`.
class WildHud {
  /// Pelea de pesca (`pesca_y_cocina.md` §4.2.3): visible, tensión 0–1,
  /// lado al que jalar (−1 / +1), si ya contrarresta, aviso de cambio,
  /// pez cansado, dónde va el pez entre el jugador y el tope del sedal
  /// (0–1), lado al que nada y el reloj (para latir).
  bool fight = false;
  double tension = 0, line = 0, time = 0;
  int pullHint = 0, fishSide = 0;
  bool countering = false, warning = false, tired = false, reeling = false;

  /// Picada (§4.2.5, §4.2.6): «¡Pica! ¡Clic!» sobre la mira.
  bool bite = false;

  /// El pez sacado que se ve delante de la cámara (texto y opacidad).
  String? caught;
  double caughtAlpha = 0;

  /// Cartel de un final del lance sobre la mira (§4.2.6): texto, si va
  /// en rojo y su opacidad.
  String? notice;
  bool noticeRed = false;
  double noticeAlpha = 0;

  /// Anillo de dónde caerá el corcho (§4.2.7): puntos en ejes de la
  /// cámara (x, y, z por punto), su centro, si es agua y el campo
  /// vertical de la cámara (rad) para proyectarlo.
  bool aimOn = false, aimWater = false;

  /// Aviso junto al anillo («Carga más para llegar al agua», §4.2.9).
  String? aimHint;

  /// El aviso de abajo está bajado (caña en la mano, §4.2.9).
  bool lowPrompt = false;
  final List<double> aimRing =
      List<double>.filled(3 * (CastGuide.ringPoints + 1), 0);
  final List<double> aimCenter = List<double>.filled(3, 0);
  double fovY = 1;

  /// Carga del lance (−1: no se carga).
  double charge = -1;

  /// Oxígeno 0–1 y qué tanto se ve la barra (0: oculta, §5.3).
  double breath = 1, breathAlpha = 0;

  /// Efectos activos (texto corto con el tiempo).
  List<String> meals = const [];
}

/// Fase 8 (`pesca_y_cocina.md`): fauna que huye, caza, trampas, pesca,
/// buceo con cardúmenes, aliento y comidas. Se engancha al campamento
/// (sus puertas) y a la sala del coop.
class WildController {
  WildController(this.game, this.camp, this.coop, {CampStore? store})
      : _store = store ?? CampStore() {
    live = this;
    // Se encadena (como el pico, el balde y la granja): si se creara
    // después de ellos, reemplazarlo les quitaba el clic.
    final prevUse = camp.onUse;
    camp
      ..frameHooks.add(_frame)
      ..frameHookNames[_frame] = 'caza'
      ..onUse = ((hand) => _onUse(hand) || (prevUse?.call(hand) ?? false))
      ..onUseUp = _onUseUp
      ..onCancel = _onCancel
      ..onSwingImpact = _onSwing
      ..onPlacedTap = _onTrap
      ..onInteractFirst = _onInteractFirst
      // La rueda gira la brocheta o revuelve la olla (§6.3, §6.4).
      ..onWheelFirst = cooking.wheel
      ..promptFirst = cooking.prompt;
    _owner = WorldOwner(coop.gate, () {
      if (_dirty) _save();
    });
    final previous = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) previous?.call(from, data);
    };
    final meals = _store.readJson(['comidas.json']);
    buffs.loadJson(meals?['activas']);
    game.creatureMeals.loadJson(meals?['criaturas']);
  }

  final WorldGame game;
  final CampController camp;
  final CoopController coop;
  final CampStore _store;

  /// Dar comida a una criatura salvaje cerca (fase 5,
  /// `CreatureController.offerFood`): devuelve true si alguna la comió.
  /// Lo conecta la página.
  bool Function(Food? food, String item)? offerToCreature;

  final WildState state = WildState();
  final MealBuffs buffs = MealBuffs();

  /// Cocinar con las manos en la fogata (§6.3, §6.4).
  late final CookingController cooking = CookingController(game, camp);
  final Breath breath = Breath();
  /// La picada la deciden los peces a la vista (§4.2.15).
  late final FishingMinigame fishing = FishingMinigame(_rand.nextDouble)
    ..driven = true;
  final WildHud hud = WildHud();

  /// Sube cada cuadro que el HUD cambia (repinta).
  final ValueNotifier<int> hudTick = ValueNotifier(0);

  final math.Random _rand = math.Random();
  WildView? _view;

  /// Cuerpos con esqueleto de la fauna cercana (`fauna_por_planeta.md`
  /// §6, F3a); el resto, con el dibujo simple.
  FaunaBodies? _bodies;

  /// Solo pruebas y fotos: los cuerpos de la fauna.
  FaunaBodies? get faunaBodies => _bodies;
  SurfaceGrid? _grid;
  _Ground? _ground;
  int? _seed;

  /// Gorriones, patos, peces que saltan e insectos (§13.2).
  WildAmbient? _ambient;
  final AmbientFrame _ambientFrame = AmbientFrame();
  double _clock = 0;

  /// Tope de animales de caza vivos (34, antes 28; §13.6).
  static const _animalRange = 36.0, _maxAnimals = 34;

  final Map<int, _Live> _live = {};
  final Map<SurfaceCell, List<AnimalSpawn>> _cellSpawns = {};
  vm.Vector3? _cellsAt;
  double _cellsT = 0;

  // Jugador.
  final vm.Vector3 _pos = vm.Vector3.zero(), _prevPos = vm.Vector3.zero();
  final vm.Vector3 _up = vm.Vector3(0, 1, 0), _fwd = vm.Vector3(0, 0, 1);
  double _speed = 0;

  // Temporales.
  final vm.Vector3 _r = vm.Vector3.zero(),
      _u = vm.Vector3.zero(),
      _f = vm.Vector3.zero(),
      _tmp = vm.Vector3.zero(),
      _tmp2 = vm.Vector3.zero();

  bool _dirty = false;
  double _saveAt = 0;
  Object? _sessionSeen;

  bool get _authorityHere => coop.session == null || coop.session!.isHost;

  /// La de la partida que se ve (para `--foto-nado`).
  static WildController? live;

  /// Solo `--foto-nado`: los peces de los cardúmenes cerca.
  Iterable<SchoolFish> get debugFish sync* {
    for (final list in _schools.values) {
      for (final s in list) {
        yield* s.fish;
      }
    }
  }

  void dispose() {
    if (identical(live, this)) live = null;
    if (identical(WildAmbient.live, _ambient)) WildAmbient.live = null;
    _underFx?.root.parent?.remove(_underFx!.root);
    _save();
    _owner.dispose();
    camp.frameHooks.remove(_frame);
    camp
      ..onUse = null
      ..onUseUp = null
      ..onCancel = null
      ..onSwingImpact = null
      ..onPlacedTap = null
      ..onInteractFirst = null
      ..onWheelFirst = null
      ..promptFirst = null
      ..nightSight = false;
    cooking.dispose();
    _detachRod();
    _view?.dispose();
    _bodies?.dispose();
    hudTick.dispose();
    lowPrompt.dispose();
  }

  /// Algo enorme pisó en [at] (la tortuga colosal, `colosales.md` §7.3):
  /// la fauna a menos de [radius] u huye hacia el otro lado.
  void scareFrom(vm.Vector3 at, double radius) {
    for (final l in _live.values) {
      final a = l.agent;
      if (a.position.distanceTo(at) > radius) continue;
      a.panic(at, 0.1 + 0.5 * _rand.nextDouble());
    }
  }

  // ── Cuadro ─────────────────────────────────────────────────────────

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _load(seed);
    _clock += dt;
    _frameDt = dt;
    _watchSession();
    final rider = game.localState.rider;
    _prevPos.setFrom(_pos);
    _pos.setFrom(rider.position);
    _up.setFrom(rider.up);
    _fwd.setFrom(rider.forward);
    if (dt > 0) {
      final v = _prevPos.distanceTo(_pos) / dt;
      _speed += (math.min(v, 50) - _speed) * (1 - math.exp(-8 * dt));
    }

    _updateMeals(dt);
    _updateBreath(dt);
    _updateAnimals(dt);
    _updateAmbient(dt);
    _updateFishing(dt);
    _updateSchools(dt);
    _updateUnderwater(dt);
    _findHandFish();
    _bodies?.update(
      dt,
      [
        for (final l in _live.values)
          if (!l.leaving) FaunaBridge.fromAgent(l.agent, l.input),
      ],
      game.cameraPosition,
      game.viewCone,
    );
    _draw();
    _updateHud(dt);
    cooking.frame(dt);

    if (_dirty && _authorityHere && _clock - _saveAt > 20) {
      _saveAt = _clock;
      _save();
    }
  }

  void _load(int seed) {
    if (_seed != null) _save();
    _seed = seed;
    _owner.loaded(seed);
    _view?.dispose();
    _bodies?.dispose();
    _detachRod();
    _view = WildView(game.scene);
    _bodies = FaunaBodies(game.scene, game.flightWorld);
    _attachRod();
    final w = game.flightWorld;
    _grid = SurfaceGrid(w.seaRadius);
    _ground = _Ground(w);
    _ambient = WildAmbient(
      seed: seed,
      grid: _grid!,
      ground: _ground!,
      seaRadius: w.seaRadius,
      habitatAt: (d) => Animals.habitatAt(w.floorRadius(d) - w.seaRadius,
          WildSpawner.cellRoll(seed, _grid!.cellOf(d))),
    );
    // Un pez que sube a picar deja un anillo en el agua (§13.2.1).
    _ambient!.onRise = (at) {
      game.waterRipples.touch(at, 0.18);
      _plop(at, 0.3);
    };
    _ambient!.jumps.onSplash = _plop;
    _live.clear();
    _cellSpawns.clear();
    _schools.clear();
    _cellsAt = null;
    final d = _store.readJson(['mundos', '$seed', 'fauna.json']);
    if (d != null && _owner.mine && coop.session == null) {
      state.loadJson(d);
    } else {
      state.loadJson(const {});
    }
  }

  /// Si este mundo es del jugador (`coop.md` §9).
  late final WorldOwner _owner;

  void _save() {
    final seed = _seed;
    if (seed != null && _authorityHere && _owner.mine) {
      state.prune(camp.worldAge);
      _store.writeJson(['mundos', '$seed', 'fauna.json'], state.toJson());
    }
    _store.writeJson(['comidas.json'], {'version': 1, 'activas': buffs.toJson()});
    _dirty = false;
  }

  // ── Comidas (§6) ───────────────────────────────────────────────────

  double _mealsSaveAt = 0;

  /// Línea de vista al jugador (§13.3.1), cada 0,25 s y solo si está a
  /// una distancia en la que importa.
  void _updateSight(_Live l, double dt) {
    final a = l.agent;
    l.sightIn -= dt;
    if (l.sightIn > 0) return;
    l.sightIn = 0.25;
    final d = a.position.distanceTo(_pos);
    if (a.dead || d > a.def.alert * 2 || d < 0.8) {
      l.playerHidden = false;
      return;
    }
    final w = game.flightWorld;
    final up = a.position.normalized();
    final eye = a.position + up * (a.def.length * a.size * 0.8);
    final chest = _pos + _pos.normalized() * 0.12;
    l.playerHidden = SightLine.hidden(
      eye,
      chest,
      surfaceRadius: w.surfaceRadius,
      blocked: (p) => w.obstaclePush(p, SightLine.probe) != null,
    );
  }

  void _updateMeals(double dt) {
    final creatures = game.creatureMeals;
    final before = buffs.revision + creatures.revision;
    buffs.step(dt);
    creatures.step(dt);
    camp.nightSight = buffs.nightSight;
    // Vida 2× más rápido: se suma lo que falta a la recuperación normal.
    final h = game.health;
    if (buffs.regenMultiplier > 1 &&
        !h.noRegen &&
        !h.isDead &&
        !h.isFull &&
        h.sinceHurt >= h.tuning.regenDelay) {
      h.value = math.min(h.tuning.max,
          h.value + h.tuning.regenRate * (buffs.regenMultiplier - 1) * dt);
    }
    final now = buffs.revision + creatures.revision;
    final any = buffs.active.isNotEmpty ||
        creatures.mount.active.isNotEmpty ||
        creatures.companion.active.isNotEmpty;
    if (now != before || (any && _clock - _mealsSaveAt > 30)) {
      _mealsSaveAt = _clock;
      _store.writeJson(['comidas.json'], {
        'version': 2,
        'activas': buffs.toJson(),
        'criaturas': creatures.toJson(),
      });
    }
  }

  /// Clic con un plato (§6.5): montado se lo das a la montura; a pie,
  /// frente a tu compañera, a ella; si no, te lo comes.
  bool _eat(ItemStack hand) {
    final dish = Dishes.ofItem(hand.id);
    if (dish != null) {
      if (camp.inventory.count(hand.id) <= 0) return true;
      // A la salvaje que miras (`progreso_doma.md` §4).
      if (offerToCreature?.call(null, hand.id) ?? false) {
        camp.spend({hand.id: 1});
        return true;
      }
      final (def, grade) = dish;
      final riding = game.localState.mounted || game.onCreature;
      final pal = game.companionAt;
      final toPal = !riding &&
          pal != null &&
          pal.distanceTo(_pos) < feedReach &&
          _facing(pal) > 0.5;
      if (riding || toPal) {
        final who = riding ? game.creatureMeals.mount : game.creatureMeals.companion;
        camp.spend({hand.id: 1});
        final got = who.eat(def, grade: grade, creature: true);
        final name = riding
            ? (game.onCreature ? (game.companionName ?? 'Tu criatura') : 'Tu ave')
            : (game.companionName ?? 'Tu criatura');
        camp.say('$name come ${Items.of(hand.id).name.toLowerCase()}');
        for (final e in got) {
          camp.say(_effectLine(e.kind, e.amount * Dishes.factor(grade)));
        }
        if (!riding) game.companionAte?.call();
        // Un bocado recarga la estamina de la montura (§4.2).
        if (riding) game.mountStamina.eat();
        return true;
      }
      if (def.player.isEmpty) {
        camp.say('Es para tus criaturas: dáselo a tu criatura o montado');
        return true;
      }
      camp.spend({hand.id: 1});
      buffs.eat(def, grade: grade);
      // Lo cocinado llena más (`progresion_y_automatizacion.md` §3.1).
      // Con cultivos llena más (`fauna_por_planeta.md` §4).
      game.hunger.eatDish(Dishes.fill(def, grade));
      camp.say('Ñam: ${Items.of(hand.id).name}');
      for (final e in def.player) {
        camp.say(_effectName(e.kind));
      }
      return true;
    }
    // Pez, bayas o cosecha: si hay una criatura salvaje cerca, se le da.
    final food = FoodClick.of(hand.id);
    if (food != null && (offerToCreature?.call(food, hand.id) ?? false)) {
      camp.spend({hand.id: 1});
      return true;
    }
    // Montado y sin salvaje a tiro: un bocado para tu montura (§4.2).
    if (food != null &&
        (game.localState.mounted || game.onCreature) &&
        !_mountAteRecently()) {
      camp.spend({hand.id: 1});
      game.mountStamina.eat();
      final name = game.onCreature
          ? (game.companionName ?? 'Tu criatura')
          : 'Tu ave';
      camp.say('$name come ${Items.of(hand.id).name.toLowerCase()}  ·  '
          'estamina +${MountStamina.bite.round()}');
      return true;
    }
    return false;
  }

  double _mountAteAt = -1e9;

  /// Un bocado por segundo a la montura (no se vacía el bolsillo con un
  /// clic sostenido).
  bool _mountAteRecently() {
    if (_clock - _mountAteAt < 1) return true;
    _mountAteAt = _clock;
    return false;
  }

  /// Hasta dónde se le da un plato a la compañera (u).
  static const feedReach = 0.9;

  /// Cuánto mira la cámara hacia [at] (1 de frente).
  double _facing(vm.Vector3 at) {
    final d = at - game.cameraPosition;
    if (d.length2 < 1e-10) return 1;
    return d.normalized().dot(game.cameraLook);
  }

  static String _effectName(MealEffectKind k) => switch (k) {
        MealEffectKind.regen => 'Vida más rápido',
        MealEffectKind.breath => 'Oxígeno ×2',
        MealEffectKind.nightSight => 'Ves mejor de noche',
        MealEffectKind.stamina => 'Más estamina',
        MealEffectKind.speed => 'Más rápida',
        MealEffectKind.strength => 'Más ataque',
        MealEffectKind.endurance => 'Más aguante',
      };

  static String _effectLine(MealEffectKind k, double amount) {
    final pct = '+${(amount * 100).round()} %';
    return switch (k) {
      MealEffectKind.stamina => 'Estamina $pct',
      MealEffectKind.speed => 'Velocidad $pct',
      MealEffectKind.strength => 'Ataque $pct',
      MealEffectKind.endurance => 'Aguante $pct',
      _ => _effectName(k),
    };
  }

  // ── Oxígeno (§5.3) ─────────────────────────────────────────────────

  void _updateBreath(double dt) {
    final ride = game.localState;
    final under = ride.rider.isDiving;
    // Montado (ave o criatura) no baja: la buceadora lleva su burbuja.
    final free = ride.mounted || game.onCreature;
    breath.step(dt,
        underwater: under, free: free, multiplier: buffs.breathMultiplier);
    // Vacío: duele poco a poco, sin sacudida (ya no sube solo).
    final hurt = Breath.drownDamage(dt,
        underwater: under, empty: breath.empty, free: free);
    if (hurt > 0) game.hurtPlayer(hurt);
  }

  // ── Fauna (§3) ─────────────────────────────────────────────────────

  bool _nearBase(vm.Vector3 at, {double range = 20}) {
    for (final p in camp.placed) {
      if ((p.type == Items.fogata || p.type == Items.lecho) &&
          p.position.distanceTo(at) < range) {
        return true;
      }
    }
    return false;
  }

  void _refreshCells() {
    final grid = _grid!;
    final w = game.flightWorld;
    final seed = _seed!;
    final want = grid.cellsNear(_pos, _animalRange).toSet();
    _cellSpawns.removeWhere((c, _) => !want.contains(c));
    for (final c in want) {
      if (_cellSpawns.containsKey(c)) continue;
      final d = grid.direction(c, 0.5, 0.5);
      final h = w.floorRadius(d) - w.seaRadius;
      final water = w.isWater(d);
      _cellSpawns[c] = water
          ? const []
          : WildSpawner.spawnsIn(seed, c,
              heightAboveSea: h, nearBase: _nearBase(d * w.seaRadius));
    }
    // Los que quedaron lejos del jugador, se encogen y se quitan. Cuenta
    // dónde está el animal, no dónde nació: perseguido lejos de su casa,
    // desaparecía al lado del jugador (`fauna_por_planeta.md` §8.3).
    for (final l in _live.values) {
      if (WildSpawner.leaves(
          l.agent.position.distanceTo(_pos), _animalRange,
          homeNear: _cellSpawns.containsKey(l.spawn.cell))) {
        l.leaving = true;
      }
    }
    // Nuevos, de los más cercanos, hasta el tope.
    final cands = <(double, AnimalSpawn)>[];
    final age = camp.worldAge;
    for (final list in _cellSpawns.values) {
      for (final s in list) {
        if (_live.containsKey(s.id) || !state.alive(s.id, age)) continue;
        final dir = grid.direction(s.cell, s.fu, s.fv, _tmp);
        _tmp2
          ..setFrom(dir)
          ..scale(w.seaRadius);
        cands.add((_tmp2.distanceTo(_pos), s));
      }
    }
    cands.sort((a, b) => a.$1.compareTo(b.$1));
    var active = _live.values.where((l) => !l.leaving).length;
    final night = camp.nightFactor;
    for (final (dist, s) in cands) {
      if (active >= _maxAnimals || dist > _animalRange) break;
      // Los nocturnos de día no salen de su madriguera (§13.4).
      if (!Animals.awake(s.def, night, 0.5) &&
          s.def.activity == AnimalActivity.night) {
        continue;
      }
      final dir = grid.direction(s.cell, s.fu, s.fv);
      if (w.isWater(dir)) continue;
      final home = dir * w.floorRadius(dir);
      final a = AnimalAgent(
        id: s.id,
        def: s.def,
        home: home,
        size: s.size,
        seed: s.seed,
        groundPhase: (active % 5) * 0.04,
        group: Animals.herds(s.def) ? s.group : -1,
      );
      final l = _Live(a, s);
      for (var i = 0; i < AnimalRig.count(s.def.kind); i++) {
        l.poses.add(PartPose());
      }
      _live[s.id] = l;
      active++;
    }
  }

  /// Más allá de 18 u los animales van a medio ritmo (§13.6).
  static const _halfRateRange2 = 18.0 * 18.0;
  static const _farEvery = 3;

  bool _far(_Live l) {
    final a = l.agent;
    return !l.leaving &&
        !a.hidden &&
        a.state != AnimalState.flee &&
        !a.dead &&
        a.position.distanceToSquared(_pos) > _halfRateRange2;
  }
  int _frameNo = 0;

  void _updateAnimals(double dt) {
    _cellsT -= dt;
    if (_cellsAt == null || _cellsAt!.distanceTo(_pos) > 4 || _cellsT <= 0) {
      _cellsAt = _pos.clone();
      _cellsT = 2;
      _refreshCells();
    }
    final g = _ground!;
    final age = camp.worldAge;
    final ride = game.localState;
    final bird = ride.bird.body;
    final night = camp.nightFactor;
    List<int>? gone;
    _frameNo++;
    for (final l in _live.values) {
      final a = l.agent;
      l.stepped = true;
      if (l.leaving || a.hidden) {
        a.fade -= dt / 0.8;
        if (a.fade <= 0) (gone ??= []).add(a.id);
        continue;
      }
      if (!a.dead && !state.alive(a.id, age)) {
        // Lo cazó otro jugador.
        a.hit(99);
      }
      // Lejos y sin huir: un paso cada [_farEvery] cuadros con el tiempo
      // junto, todos en el mismo cuadro: así su tanda ([WildView.landFar])
      // se toca solo ese cuadro (rendimiento, 2026-12-14: re-empacar las
      // tandas de los animales cada cuadro era ~9 % del hilo).
      l.pending += dt;
      if (_far(l) && _frameNo % _farEvery != 0) {
        l.stepped = false;
        continue;
      }
      final stepDt = l.pending;
      l.pending = 0;
      if (l.frozen) continue;
      _updateSight(l, stepDt);
      a.step(stepDt, _pos, _speed, g,
          bird: bird.position,
          birdSpeed: bird.speed.abs(),
          mounted: ride.mounted,
          night: night,
          playerHidden: l.playerHidden);
      if (a.dead && a.dyingT > 1.2) (gone ??= []).add(a.id);
    }
    // Manada: al huir uno, huyen los de su grupo cerca (§13.3).
    for (final l in _live.values) {
      final a = l.agent;
      if (!a.startedFleeing || a.group < 0) continue;
      for (final o in _live.values) {
        final b = o.agent;
        if (b.group != a.group || identical(b, a)) continue;
        if (b.position.distanceTo(a.position) > 10) continue;
        b.panic(a.threat, 0.1 + 0.3 * _rand.nextDouble());
      }
    }
    for (final id in gone ?? const <int>[]) {
      _live.remove(id);
    }
  }

  void _updateAmbient(double dt) {
    final ride = game.localState;
    final fr = _ambientFrame
      ..playerSpeed = _speed
      ..bird = ride.bird.body.position
      ..birdSpeed = ride.bird.body.speed.abs()
      ..mounted = ride.mounted
      ..night = camp.nightFactor;
    fr.player.setFrom(_pos);
    // Los peces de la población y el corcho (§4.2.15).
    _refreshStock();
    _ambient?.fishSpecs = _specs;
    _ambient?.fishFocus = _bait.active ? _castTo : null;
    _ambient?.update(dt, fr);
  }

  /// Pega al animal más cercano a [at] a ≤ [radius] u (más su tamaño).
  /// Para el hacha (aquí) y para el arco y la espada de la fase 6
  /// (`pesca_y_cocina.md` §3.4). Devuelve true si pegó.
  bool hit(vm.Vector3 at, double radius, int damage) {
    _Live? best;
    var bd = double.infinity;
    for (final l in _live.values) {
      final a = l.agent;
      if (a.dead || l.leaving) continue;
      final reach = radius + a.def.length * a.size * 0.6;
      _tmp
        ..setFrom(a.position)
        ..addScaled(a.position.normalized(), a.def.length * a.size * 0.3);
      // Con cuerpo de esqueleto, la distancia a su torso y sus patas.
      final spheres = _bodies?.hitSpheres(a.id);
      final d = spheres == null
          ? _tmp.distanceTo(at)
          : FaunaHitbox.distance(spheres, at) + a.def.length * a.size * 0.6;
      if (d <= reach && d < bd) {
        bd = d;
        best = l;
      }
    }
    if (best == null) return false;
    _strike(best, damage);
    return true;
  }

  /// Blancos para las flechas del arco (`combate.md` §5.0): los animales
  /// de caza a ≤ 70 u de [near], con su volumen real (`AnimalHitbox`).
  /// Antes no eran blanco y las flechas los atravesaban.
  List<ArrowTarget> arrowTargets(vm.Vector3 near) => [
        for (final l in _live.values)
          if (!l.agent.dead &&
              !l.leaving &&
              !l.agent.hidden &&
              l.agent.position.distanceTo(near) < 70)
            // Con cuerpo de esqueleto, el torso y las patas reales
            // (`fauna_por_planeta.md` §6); si no, el dibujo simple.
            for (final (c, r) in _bodies?.hitSpheres(l.agent.id) ??
                AnimalHitbox.spheres(l.agent.def,
                    l.agent.def.length * l.agent.size, l.agent.position,
                    l.agent.heading))
              (key: 'caza:${l.agent.id}', center: c, radius: r),
      ];

  /// Una flecha tocó el blanco [key] (de [arrowTargets]): cuenta como un
  /// golpe del hacha (`AnimalDef.hits`). true si era de la caza.
  bool arrowHit(String key, vm.Vector3 at) {
    if (!key.startsWith('caza:')) return false;
    final id = int.tryParse(key.substring(5));
    for (final l in _live.values) {
      if (l.agent.id == id && !l.agent.dead) {
        _strike(l, 1);
        break;
      }
    }
    return true;
  }

  void _strike(_Live best, int damage) {
    final a = best.agent;
    final died = a.hit(damage);
    camp.campView?.particles.chips(a.position, a.heading, a.position.normalized(),
        color: vm.Vector3(0.85, 0.82, 0.78));
    if (died) {
      final until = camp.worldAge + WildSpawner.respawnSec;
      state.kill(a.id, until);
      _dirty = true;
      final loot = Animals.lootOf(a.def, _rand.nextDouble());
      camp.say('${a.def.name}: ${_lootText(loot)}');
      // Cae donde murió, no a la mochila ni a los pies del jugador.
      camp.dropLoot(loot, a.position, seed: a.id);
      coop.session?.sendGame({'k': 'f8caza', 'i': a.id, 'h': until});
    }
  }


  static String _lootText(Map<String, int> loot) => [
        for (final e in loot.entries) '${Items.of(e.key).name} ×${e.value}',
      ].join(', ');

  bool _onSwing(vm.Vector3 at) => hit(at, 0.5, 1);

  // ── Trampas (§3.5) ─────────────────────────────────────────────────

  void _onTrap(PlacedRecord p) {
    if (p.type != Items.trampa) return;
    final age = camp.worldAge;
    final since = state.trapSince[p.id];
    if (since == null) {
      state.setTrap(p.id, age);
      camp.say('Trampa lista');
      return;
    }
    final nearBase = _nearBase(p.position);
    if (!TrapRule.ready(since, age, nearBase: nearBase)) {
      camp.say('Todavía vacía');
      return;
    }
    final def = TrapRule.catchOf(p.id, since, _habitatAt(p.position));
    final loot = Animals.lootOf(def, _rand.nextDouble());
    camp.say('${def.name} en la trampa: ${_lootText(loot)}');
    camp.receive(loot);
    state.setTrap(p.id, age);
    _dirty = true;
    coop.session?.sendGame({'k': 'f8trampa', 'i': p.id, 'd': age});
  }

  AnimalHabitat? _habitatAt(vm.Vector3 at) {
    final w = game.flightWorld;
    final d = at.normalized();
    final c = _grid!.cellOf(d);
    return Animals.habitatAt(
        w.floorRadius(d) - w.seaRadius, WildSpawner.cellRoll(_seed!, c));
  }

  // ── Pesca (§4) ─────────────────────────────────────────────────────

  final vm.Vector3 _castFrom = vm.Vector3.zero(),
      _castTo = vm.Vector3.zero(),
      _bobber = vm.Vector3.zero(),
      _tip = vm.Vector3.zero();
  bool _castInWater = false;

  // Apuntar y leer el lance (§4.2.6): dónde caería con la carga de
  // ahora, los anillos de agua y el cartel de los finales.
  final vm.Vector3 _aimTo = vm.Vector3.zero();
  bool _aimInWater = false;
  String? _castHint;
  double _ringT = -1, _noticeT = 0;
  String? _notice;
  bool _noticeRed = false;
  FishPhase _lastPhase = FishPhase.idle;

  // El pez a la vista (§4.2.1, §4.2.3): dónde está, hacia dónde mira y
  // el marco de la pelea (desde el jugador hacia la boya y su derecha).
  final vm.Vector3 _fishAt = vm.Vector3.zero(),
      _fishHead = vm.Vector3(1, 0, 0),
      _fightFrom = vm.Vector3.zero(),
      _fightFwd = vm.Vector3(1, 0, 0),
      _fightRight = vm.Vector3(0, 0, 1),
      _headWant = vm.Vector3.zero();
  double _fishShow = 0, _fishRad = 1.2, _fishAng = 0, _fishRoll = 0;
  double _fishPitch = 0, _swim = 0.3, _trailT = 0, _lastJumpT = -1;
  bool _lastWarn = false, _fishDrawn = false;

  bool get _rodInHand => camp.inHand?.id == Items.cana;

  /// El aviso de abajo baja con la caña en la mano (§4.2.9): no tapa el
  /// anillo de la mira. Lo escucha la página.
  final ValueNotifier<bool> lowPrompt = ValueNotifier(false);

  /// A pie y tocando suelo; en el agua, solo si es bajita (§4.2.7).
  bool get _canFish {
    final ride = game.localState;
    final rider = ride.rider;
    // Montado en una de agua: quieta o lenta en la superficie (§4.2.11).
    if (game.onSwimMount) {
      return CastGuide.canFishMounted(
          inWater: rider.inWater,
          diving: rider.isDiving,
          speed: rider.speed,
          lineOut: fishing.active);
    }
    var depth = 0.0;
    if (rider.inWater) {
      final d = rider.position.normalized();
      final w = game.flightWorld;
      depth = w.surfaceRadius(d) - w.floorRadius(d);
    }
    return CastGuide.canFish(
        onFoot: !ride.mounted && !ride.mounting,
        grounded: rider.isGrounded,
        inWater: rider.inWater,
        depth: depth);
  }

  /// La pelea toma A/D y el stick (§4.2.2): el viajero no camina. Lo
  /// llama la página con la entrada del cuadro.
  FlightInput filterInput(FlightInput i) {
    if (!fishing.fighting) {
      fishing.steerKeys(0);
      return i;
    }
    fishing.steerKeys(i.turn);
    return const FlightInput();
  }

  /// El ratón jala mientras se pelea (y no gira la cámara): true si lo
  /// tomó.
  bool steer(double dx, double dy) {
    if (!fishing.fighting) return false;
    fishing.steerMouse(dx);
    return true;
  }

  bool _onUse(ItemStack? hand) {
    if (cooking.use(hand)) return true;
    if (hand == null) return false;
    if (hand.id == Items.cana) {
      if (!_canFish) {
        camp.say(game.onSwimMount
            ? CastGuide.mountText
            : 'Pesca con los pies en el suelo');
        return true;
      }
      // En la picada, clic clava; si no, carga, recoge o (antes de la
      // picada) se pierde.
      fishing.phase == FishPhase.bite ? _hookFish() : fishing.press();
      return true;
    }
    if (hand.def.kind == ItemKind.food) return _eat(hand);
    return false;
  }

  void _onUseUp() {
    if (fishing.phase == FishPhase.charging) {
      fishing.release();
      _startCast();
    } else {
      fishing.release();
    }
  }

  bool _onCancel() {
    if (!fishing.active) return cooking.cancel();
    // En la picada los dos clics clavan (§4.2.6).
    if (fishing.phase == FishPhase.bite) {
      _hookFish();
      return true;
    }
    fishing.reelIn();
    return true;
  }

  /// Dónde caería el corcho con la carga [power] (en [out], sobre la
  /// superficie): hacia la mira de la cámara (§4.2.6). true si es agua.
  bool _castTarget(double power, vm.Vector3 out) {
    final w = game.flightWorld;
    final cam = game.cameraNode.globalTransform;
    _tmp.setValues(cam[8], cam[9], cam[10]);
    if (_tmp.length2 > 1e-12) _tmp.normalize();
    // Donde pega la mira, dentro del alcance de la carga (§4.2.7); y qué
    // mira aunque quede lejos, para el aviso (§4.2.9).
    final aimDist = CastGuide.target(game.cameraPosition, _tmp, _pos, _fwd,
        _up, power, w.surfaceRadius, out,
        aimHit: _aimHit);
    out.normalize();
    final water = w.isWater(out);
    out.scale(w.surfaceRadius(out));
    _aimHint = CastGuide.aimHint(
        landingWater: water,
        aimWater: aimDist >= 0 && w.isWater(_aimHit.normalized()),
        aimDist: aimDist);
    return water;
  }

  final vm.Vector3 _aimHit = vm.Vector3.zero();

  /// Lo que dice el anillo mientras cargas (§4.2.9); null si cae en agua.
  String? _aimHint;

  void _startCast() {
    _castFrom.setFrom(_tip);
    _castInWater = _castTarget(fishing.power, _castTo);
    _castHint = _aimHint;
  }

  /// Cayó el corcho en el agua: los peces a la vista lo miran (§4.2.15).
  /// No se inventa ningún pez: pica uno de los que se ven, o nada.
  void _rollFish() {
    fishing.fish = null;
    _hookedId = null;
    _quietShown = false;
    _bait.start(_castTo);
    _fishShow = 0;
  }

  // ── Población y picada (§4.2.15) ──────────────────────────────────

  final BaitWatch _bait = BaitWatch(math.Random(0xba17).nextDouble);
  final Map<SurfaceCell, List<(StockFish, ShadowSpec)>> _stock = {};
  final Map<int, StockFish> _stockById = {};
  final List<ShadowSpec> _specs = [];
  final List<BaitCandidate> _baitFish = [];
  vm.Vector3? _stockAt;
  int? _hookedId;
  bool _quietShown = false;

  /// Solo para pruebas y fotos: el pez de la población que pica o pelea.
  int? get debugHookedId => _hookedId;

  /// Solo para pruebas y fotos: la picada.
  BaitWatch get debugBait => _bait;

  /// Los peces de la población cerca (por celda, se guarda la celda).
  void _refreshStock() {
    final grid = _grid, seed = _seed, g = _ground;
    if (grid == null || seed == null || g == null) return;
    if (_stockAt == null || _stockAt!.distanceTo(_pos) > 4) {
      _stockAt = _pos.clone();
      final want = grid.cellsNear(_pos, 30).toSet();
      _stock.removeWhere((c, l) {
        if (want.contains(c)) return false;
        for (final (s, _) in l) {
          _stockById.remove(s.id);
        }
        return true;
      });
      final w = game.flightWorld;
      for (final c in want) {
        if (_stock.containsKey(c)) continue;
        final list = [
          for (final s in FishStock.cellFish(seed, grid, c, g, w.seaRadius))
            (
              s,
              ShadowSpec(
                  s.id,
                  s.home,
                  (FishSchool.lengthOf(s.fish.sizeCm) * 2.5).clamp(0.12, 0.5),
                  FishShadows.tint(s.fish.def.color)),
            ),
        ];
        _stock[c] = list;
        for (final (s, _) in list) {
          _stockById[s.id] = s;
        }
      }
    }
    // Los que se ven: vivos, y los de noche solo de noche.
    final age = camp.worldAge;
    final night = camp.nightFactor > 0.5;
    _specs.clear();
    for (final l in _stock.values) {
      for (final (s, spec) in l) {
        if (!state.alive(s.id, age)) continue;
        if (s.fish.def.nightOnly && !night && s.id != _hookedId) continue;
        _specs.add(spec);
      }
    }
  }

  /// Los peces a la vista y el corcho: se acercan, tocan y pican; los
  /// perdidos huyen (§4.2.15).
  void _watchBait(double dt, FishPhase from, FishPhase to) {
    final amb = _ambient;
    if (amb == null) return;
    final sh = amb.shadows;
    if (from != to) {
      final id = _hookedId;
      if (to == FishPhase.won && id != null) {
        // Sacado: sale de la población hasta que vuelva.
        final until = camp.worldAge + FishStockRule.respawnFor(id);
        state.kill(id, until);
        _dirty = true;
        coop.session?.sendGame({'k': 'f8caza', 'i': id, 'h': until});
        _hookedId = null;
        _bait.stop();
      } else if (to == FishPhase.lost || to == FishPhase.idle) {
        // Se perdió o se soltó: el pez vuelve al agua y huye; el que iba
        // al corcho, también.
        final f = id == null ? null : sh.byId(id);
        if (f != null) {
          f
            ..held = false
            ..fade = 1;
          if (_fishDrawn) {
            final surf = f.position.length + f.depth;
            f.position
              ..setFrom(_fishAt)
              ..normalize()
              ..scale(surf - f.depth);
          }
          _bait.spook(id!, f.position);
        } else if (_bait.biter case final b?) {
          final g = sh.byId(b);
          if (g != null) _bait.spook(b, g.position);
        }
        _hookedId = null;
        _bait.stop();
      }
    }
    // Los candidatos: los que se ven bien, sin el del sedal.
    _baitFish.clear();
    for (final f in sh.fish) {
      if (!f.active || f.eaten || f.held || f.fade < 0.5) continue;
      _baitFish.add((id: f.id, position: f.position));
    }
    final waiting = fishing.phase == FishPhase.waiting;
    if (_bait.active && !waiting && fishing.phase != FishPhase.bite) {
      _bait.stop();
    }
    final ev = _bait.step(dt, _baitFish);
    for (final f in sh.fish) {
      final g = _bait.goalOf(f.id);
      if (g == null) {
        f.goal = null;
      } else {
        f
          ..goal = g.at
          ..goalSpeed = g.speed
          ..goalRise = g.rise;
      }
    }
    if (!waiting) return;
    switch (ev) {
      case BaitEvent.nibble:
        fishing.nibbleNow();
      case BaitEvent.bite:
        final id = _bait.biter;
        final s = id == null ? null : _stockById[id];
        final f = id == null ? null : sh.byId(id);
        if (s == null || f == null || debugNoBite) {
          // Se fue, o en las fotos no tiene que picar: se vuelve a mirar.
          _bait.stop();
          _bait.start(_castTo);
          return;
        }
        _biteWith(s, f);
      case BaitEvent.none:
        break;
    }
    if (_bait.quiet && !_quietShown) {
      _quietShown = true;
      _showNotice(noFishNotice);
    }
  }

  /// Pica [s] (su sombra [f]): pasa a ser el pez de la vista.
  void _biteWith(StockFish s, ShadowFish f) {
    fishing.fish = s.fish;
    fishing.biteNow();
    _hookedId = s.id;
    f.held = true;
    // El pez de la vista sale de donde estaba la sombra.
    _upAt(_castTo, _u);
    _u.crossInto(_xAxis, _r);
    if (_r.length2 < 1e-6) _u.crossInto(_zAxis, _r);
    _r.normalize();
    _r.crossInto(_u, _f);
    _tmp
      ..setFrom(f.position)
      ..sub(_castTo);
    _tmp.addScaled(_u, -_tmp.dot(_u));
    _fishRad = math.max(0.06, _tmp.length);
    _fishAng = math.atan2(_tmp.dot(_r), _tmp.dot(_f));
    _fishShow = 1;
  }

  /// Para `--foto-tension`: los peces se acercan pero no pican.
  bool debugNoBite = false;

  /// Para `--foto-tension`: la sombra más cerca del corcho (la acerca a
  /// [dist] u si está más lejos). Su id, o null si no hay ninguna.
  int? debugBringFish(double dist) {
    final sh = _ambient?.shadows;
    if (sh == null || !fishing.active) return null;
    ShadowFish? best;
    var bd = double.infinity;
    for (final f in sh.fish) {
      if (!f.active || f.eaten || f.held) continue;
      final d = f.position.distanceTo(_castTo);
      if (d < bd) {
        bd = d;
        best = f;
      }
    }
    if (best == null) return null;
    if (bd > dist) {
      _upAt(_castTo, _u);
      _tmp
        ..setFrom(best.position)
        ..sub(_castTo);
      _tmp.addScaled(_u, -_tmp.dot(_u));
      if (_tmp.length2 < 1e-8) _tmp.setFrom(_fightRight);
      _tmp.normalize();
      final r = _castTo.length - best.depth;
      best.position
        ..setFrom(_castTo)
        ..addScaled(_tmp, dist)
        ..normalize()
        ..scale(r);
      best.fade = 1;
      // Y su casa: si no, vuelve nadando y se aleja del corcho.
      best.home
        ..setFrom(best.position)
        ..normalize()
        ..scale(_castTo.length);
    }
    return best.id;
  }

  /// Para `--foto-tension`: pica ya el pez de la población más cerca del
  /// corcho (lo acerca si hace falta). true si picó.
  bool debugForceBite() {
    if (fishing.phase != FishPhase.waiting) return false;
    final id = debugBringFish(0.3);
    final s = id == null ? null : _stockById[id];
    final f = id == null ? null : _ambient?.shadows.byId(id);
    if (s == null || f == null) return false;
    _bait.stop();
    _biteWith(s, f);
    return true;
  }

  /// Para `--foto-tension`: el pez que va al corcho y a cuántas u está.
  (int, double)? get debugApproaching {
    final sh = _ambient?.shadows;
    if (sh == null) return null;
    for (final f in sh.fish) {
      final g = _bait.goalOf(f.id);
      if (g == null || !g.rise) continue;
      return (f.id, f.position.distanceTo(_castTo));
    }
    return null;
  }

  /// Para `--foto-tension`: el medio del sedal menos el medio de la recta
  /// de la punta al corcho.
  vm.Vector3? get debugLineOffset {
    final p = _rope.points;
    if (p.length < 3) return null;
    return p[p.length ~/ 2] - (p.first + p.last) * 0.5;
  }

  /// Para `--foto-tension`: el medio del sedal de lado (u), lo que hay
  /// de la punta al corcho, el hilo que sobra y si el pez pisa tierra.
  double? get debugLineSide {
    final m = debugLineOffset;
    return m?.dot(_side);
  }

  double get debugLineLength => _rope.points.length < 2
      ? 0
      : _rope.points.first.distanceTo(_rope.points.last);
  double get debugLineSlack => _rope.slack;
  bool get debugFishOnLand =>
      fishing.fighting && !_fishCanSwim(fishing.distance, fishing.lateral);

  /// Para `--foto-tension`: cómo va la picada (para el registro).
  String get debugBaitState {
    final sh = _ambient?.shadows;
    var near = double.infinity;
    var seen = 0;
    for (final f in sh?.fish ?? const <ShadowFish>[]) {
      if (!f.active || f.held) continue;
      seen++;
      near = math.min(near, f.position.distanceTo(_castTo));
    }
    final ap = debugApproaching;
    return 'fase ${fishing.phase.name}, mirando ${_bait.active}, peces a la '
        'vista $seen (población cerca ${_specs.length}), el más cerca del '
        'corcho a ${near.toStringAsFixed(1)} u, interesados ${_bait.watching}, '
        'va uno: ${ap == null ? 'no' : '${ap.$1} a ${ap.$2.toStringAsFixed(2)} u'}';
  }

  /// Para `--foto-tension`: el punto del medio del sedal.
  vm.Vector3? get debugLineMid =>
      _rope.points.isEmpty ? null : _rope.points[_rope.points.length ~/ 2];

  /// Para `--foto-tension`: peces a la vista a ≤ [r] u del corcho.
  int debugFishNear(double r) =>
      _ambient?.shadows.fish
          .where((f) => f.active && !f.held && f.position.distanceTo(_castTo) <= r)
          .length ??
      0;

  /// El aviso sin peces cerca del corcho (§4.2.15).
  static const noFishNotice = 'No hay peces cerca del corcho';

  /// Para `--foto-tension`: lanza con [power] como si soltaras el clic.
  /// Pone un [def] quieto, de pie, en [at] mirando a [heading] (para las
  /// fotos de tamaño, `fauna_por_planeta.md` §8.2). Devuelve su id.
  int debugPlace(AnimalDef def, vm.Vector3 at, vm.Vector3 heading,
      {int id = 990001, bool frozen = true}) {
    debugRemove(id);
    final grid = _grid!;
    final w = game.flightWorld;
    final d = at.normalized();
    final a = AnimalAgent(id: id, def: def, home: d * w.floorRadius(d),
        size: 1, seed: id);
    a.position.setFrom(d * w.floorRadius(d));
    a.heading.setFrom(heading - d * heading.dot(d));
    a.heading.normalize();
    a.fade = 1;
    final l = _Live(a, AnimalSpawn(id: id, def: def, cell: grid.cellOf(d),
        fu: 0.5, fv: 0.5, size: 1, shade: 1, seed: id))
      ..frozen = frozen;
    for (var i = 0; i < AnimalRig.count(def.kind); i++) {
      l.poses.add(PartPose());
    }
    _live[id] = l;
    return id;
  }

  /// Solo fotos: el cerebro de uno puesto con [debugPlace] (para moverlo
  /// a mano).
  AnimalAgent? debugAgent(int id) => _live[id]?.agent;

  /// Solo fotos: el centro del cuerpo de [id], o su cerebro si no tiene.
  vm.Vector3? debugBodyCenter(int id) =>
      _bodies?.centerOf(id) ?? _live[id]?.agent.position.clone();

  /// Quita uno puesto con [debugPlace].
  void debugRemove(int id) {
    _live.remove(id);
  }

  void debugCast(double power) {
    fishing.press();
    fishing.power = power;
    fishing.release();
    _startCast();
  }

  /// Para `--foto-tension`: clava si está picando (true si clavó).
  bool debugHook() {
    if (fishing.phase != FishPhase.bite) return false;
    _hookFish();
    return fishing.fighting;
  }

  /// Para `--foto-tension`: peleando, fija lo que jalas (−1..1) y la
  /// tensión (sin romper el sedal) cada cuadro. null: lo normal.
  double? debugPull, debugTension;

  /// Cuánto cuelga el sedal bajo la recta (u), para las fotos.
  double get debugLineSag => _rope.sagBelow(_up);

  /// Para `--foto-tension`: el ánimo del pez fijo (null: corre).
  FishMood? debugMood;

  /// Lo que se ve de la tensión ahora (para medir en las fotos).
  RodAim get debugRodAim => _rodAim;

  /// Para `--foto-tension`: la caña en la mano (no guardada).
  bool get debugRodVisible => _holding;

  /// Para `--foto-tension`: si la caña de 3.ª se dibuja, su punta respecto
  /// del jinete (u) y el ángulo del hombro derecho (rad).
  String get debugRodPose {
    final v = _view;
    if (v == null) return 'sin vista';
    final tip = v.rodTip.globalTransform.getTranslation() -
        game.localState.rider.position;
    final q = game.traveler.shoulders[0].rotation;
    return 'caña 3.ª ${v.rodInHand.visible}, cuerpo ${game.traveler.root.visible}, '
        'punta a ${tip.length.toStringAsFixed(2)} u del jinete, hombro '
        '${(2 * math.acos(q.w.clamp(-1.0, 1.0))).toStringAsFixed(2)} rad, '
        'peso ${_rodAimWeight3.toStringAsFixed(2)}';
  }
  /// ¿Cabe el pez a [distance] u adelante y [lateral] de lado, en el
  /// marco de la pelea? Agua, y honda al menos su alto.
  bool _fishCanSwim(double distance, double lateral) {
    final g = _ground;
    if (g == null) return true;
    _swimP
      ..setFrom(_fightFrom)
      ..addScaled(_fightFwd, distance)
      ..addScaled(_fightRight, lateral)
      ..normalize();
    if (!g.isWater(_swimP)) return false;
    final body = math.max(0.12, 0.3 * _fishLen);
    return g.surfaceRadius(_swimP) - g.floorRadius(_swimP) >= body;
  }

  final vm.Vector3 _swimP = vm.Vector3.zero();
  bool _holding = false;

  void _hookFish() {
    // Marco de la pelea: del jugador hacia la boya, con su derecha.
    _fightFrom.setFrom(_pos);
    _upAt(_pos, _u);
    _fightFwd
      ..setFrom(_castTo)
      ..sub(_pos)
      ..addScaled(_u, -(_castTo - _pos).dot(_u));
    if (_fightFwd.length2 < 1e-9) _fightFwd.setFrom(_fwd);
    _fightFwd.normalize();
    // Derecha = arriba × adelante (como el caminar de `world_game`).
    _u.crossInto(_fightFwd, _fightRight);
    _fightRight.normalize();
    _tmp
      ..setFrom(_castTo)
      ..sub(_pos);
    final dist = (_tmp - _u * _tmp.dot(_u)).length;
    // El pez solo va por agua de verdad, más honda que su cuerpo
    // (§4.2.15): si no, cerca de la orilla nadaba a través del suelo.
    fishing.canSwim = _fishCanSwim;
    fishing.hook(null, dist);
    _splash(_castTo, 1.0);
  }

  void _updateFishing(double dt) {
    final view = _view!;
    final first = game.firstPersonAmount > 0.5;
    final hold = _rodInHand && _canFish && !camp.busy;
    _holding = hold;
    view.rodInHand.visible = hold && !first;
    final dp = debugPull, dtn = debugTension;
    if (fishing.fighting && dp != null && dtn != null) {
      fishing
        ..steerKeys(dp)
        ..tension = dtn
        ..breakHold = 0
        ..mood = debugMood ?? FishMood.run;
    }
    _rodAim.step(fishing, dt, _clock);
    // Con la línea afuera en 3.ª persona, sobre el hombro (§4.2.12):
    // detrás, el cartel y la barra de la pelea tapaban el cuerpo.
    game.fishingShoulder = hold && fishing.active && !first
        ? (game.onSwimMount ? CastGuide.mountedShoulder : 0.6)
        : 0;
    // La cámara se va un poco hacia el lado al que jalas (§4.2.10).
    game.cameraPull(hold ? _rodAim.camYaw : 0, hold ? _rodAim.camRoll : 0);
    final viewTip = _placeRodView(first && hold);
    if (!first && hold) _poseArmForRod();
    if (first) {
      _tip.setFrom(viewTip);
    } else {
      _tip.setFrom(view.rodTip.globalTransform.getTranslation());
      // Del codo a la punta: la dirección del palo en el cuerpo.
      _rodDir
        ..setFrom(_tip)
        ..sub(view.rodInHand.globalTransform.getTranslation());
      if (_rodDir.length2 > 1e-12) _rodDir.normalize();
    }

    if (!hold && fishing.active) fishing.reelIn();
    fishing.tick(dt);
    final ph = fishing.phase;
    // Sonidos del lance y la picada (§4.2.5).
    if (ph == FishPhase.flying && _lastPhase != FishPhase.flying) {
      GameSounds.combat(SfxKind.whoosh, gain: 0.5, pitch: 1.2);
    }
    if (ph == FishPhase.waiting && _lastPhase == FishPhase.flying) {
      if (!_castInWater) {
        // Pasa a perdido en este mismo cuadro: el cartel va aquí, la
        // rama de abajo ya no lo vería cambiar.
        fishing.fail('Cayó en tierra');
        _showNotice(_castHint ?? CastGuide.landText, red: true);
        GameSounds.combat(SfxKind.hitWet, gain: 0.25, pitch: 0.7);
      } else {
        _ringT = 0;
        _splash(_castTo, 0.5);
        GameSounds.combat(SfxKind.hitWet, gain: 0.35, pitch: 1.5);
        _rollFish();
      }
    }
    if (fishing.nibbling && !_lastNibble) {
      GameSounds.combat(SfxKind.hitWet, gain: 0.3, pitch: 1.7);
      _splash(_castTo, 0.3);
    }
    _lastNibble = fishing.nibbling;
    if (ph == FishPhase.bite && _lastPhase != FishPhase.bite) {
      _splash(_castTo, 1.0);
      GameSounds.combat(SfxKind.hitWet, gain: 0.9, pitch: 1.4);
    }
    if (ph == FishPhase.won && _lastPhase != FishPhase.won) {
      final c = fishing.fish!;
      camp.receive({c.def.itemId: 1});
      _caughtText = '¡${c.def.name}! · ${c.sizeCm} cm'
          '${c.def.rarity == FishRarity.common ? '' : ' · ${c.def.rarity.label}'}';
      _splash(_fishAt, 1.0);
      // Sale volando a la cámara (§4.2.5).
      _landed = c;
      _landT = 0;
      _landFrom.setFrom(_fishAt);
      _landSoundDone = false;
    }
    if (ph == FishPhase.lost && _lastPhase != FishPhase.lost) {
      final why = fishing.lostReason;
      if (why != null) _showNotice(CastGuide.lostNotice(why));
      if (_fishDrawn) _splash(_fishAt, 0.7);
    }
    _watchBait(dt, _lastPhase, fishing.phase);
    _lastPhase = fishing.phase;
    _updateLanding(dt);
    // Dónde caería mientras cargas; anillos de agua; el cartel se acaba.
    if (fishing.phase == FishPhase.charging) {
      _aimInWater = _castTarget(fishing.power, _aimTo);
    }
    final ringOn = fishing.phase == FishPhase.waiting ||
        fishing.phase == FishPhase.bite;
    _ringT = ringOn ? math.max(_ringT, 0) + dt : -1;
    _noticeT = math.max(0, _noticeT - dt);
    // Lejos de la boya: se recoge sola.
    if (fishing.active &&
        ph != FishPhase.charging &&
        _castTo.distanceTo(_pos) > 16) {
      fishing.reelIn();
    }

    _updateFish(dt);

    // La boya.
    switch (fishing.phase) {
      case FishPhase.flying:
        final t = (fishing.phaseTime / FishingTuning.flySec).clamp(0.0, 1.0);
        _bobber
          ..setFrom(_castFrom)
          ..scale(1 - t)
          ..addScaled(_castTo, t)
          ..addScaled(_up,
              math.sin(t * math.pi) *
                  (0.5 + 0.15 * _castFrom.distanceTo(_castTo)));
      case FishPhase.waiting || FishPhase.bite:
        final d = _castTo.normalized();
        var y = math.sin(_clock * 2 * math.pi * 1.3) * 0.02;
        if (fishing.nibbling) y -= 0.02;
        if (fishing.phase == FishPhase.bite) {
          y -= 0.07 + 0.015 * math.sin(_clock * 40);
        }
        _bobber
          ..setFrom(d)
          ..scale(_castTo.length + y);
      case FishPhase.fight:
        // Pegada a la boca del pez, medio hundida (más con la tensión).
        _tmp
          ..setFrom(_fishAt)
          ..normalize();
        final r = _castTo.length -
            0.01 -
            0.02 * fishing.tension +
            math.sin(_clock * 2 * math.pi * 1.3) * 0.01;
        _bobber
          ..setFrom(_tmp)
          ..scale(fishing.jumpT >= 0 ? math.max(r, _fishAt.length) : r);
      default:
        break;
    }
  }

  /// Mueve el pez a la vista (§4.2.1 y §4.2.3), todo por fórmulas y
  /// suavizado.
  void _updateFish(double dt) {
    final ph = fishing.phase;
    final surf = _castTo.length;
    final see = ph == FishPhase.waiting ||
        ph == FishPhase.bite ||
        ph == FishPhase.fight;
    _fishDrawn = see && fishing.fish != null;
    if (!_fishDrawn) {
      _fishShow = 0;
      return;
    }
    final ease = 1 - math.exp(-6 * dt);
    if (ph == FishPhase.fight) {
      _fishShow = 1;
      // En el marco de la pelea: adelante la distancia, de lado el
      // corrimiento.
      _tmp
        ..setFrom(_fightFrom)
        ..addScaled(_fightFwd, fishing.distance)
        ..addScaled(_fightRight, fishing.lateral)
        ..normalize();
      var r = surf - 0.025;
      final j = fishing.jumpT;
      if (j >= 0) r = surf + 4 * fishing.jumpHeight * j * (1 - j) - 0.02;
      _fishAt
        ..setFrom(_tmp)
        ..scale(r);
      final run = fishing.mood == FishMood.run;
      if (run) {
        // Nada de lado y alejándose; sacude la cabeza en el aviso.
        _headWant
          ..setFrom(_fightRight)
          ..scale(fishing.fishSide * 0.8)
          ..addScaled(_fightFwd, 0.6);
        if (fishing.warning) {
          _headWant.addScaled(_fightRight, math.sin(_clock * 30) * 0.5);
        }
      } else {
        // Cansado: de lado, arrastrado por la boca hacia el jugador.
        _headWant
          ..setFrom(_fightFwd)
          ..scale(-1);
      }
      _swim += ((run ? 1.0 : 0.1) - _swim) * ease;
      _fishRoll += ((run ? 0.0 : 1.2) - _fishRoll) * ease;
      _fishPitch = j >= 0 ? (j - 0.5) * 2.0 : 0;
      // Saltos y estela.
      if (j >= 0 && _lastJumpT < 0) _splash(_surfaceAt(_fishAt, surf), 0.9);
      if (j < 0 && _lastJumpT >= 0 && run) {
        _splash(_surfaceAt(_fishAt, surf), 1.0);
      }
      _lastJumpT = j;
      if (fishing.warning && !_lastWarn) {
        _splash(_surfaceAt(_fishAt, surf), 0.6);
      }
      _lastWarn = fishing.warning;
      _trailT -= dt;
      if (run && j < 0 && _trailT <= 0) {
        _trailT = 0.2;
        _splash(_surfaceAt(_fishAt, surf), 0.35);
      }
    } else {
      // Espera: nada en círculos que se cierran hacia la boya; en un
      // señuelo o en la picada se lanza a ella.
      final t = (fishing.phaseTime - FishingTuning.fishShowSec) /
          FishingTuning.fishFadeSec;
      _fishShow = ph == FishPhase.bite ? 1 : t.clamp(0.0, 1.0);
      final want = (fishing.nibbling || ph == FishPhase.bite)
          ? 0.05
          : 1.2 * (1 - fishing.approach) + 0.12;
      _fishRad += (want - _fishRad) * (1 - math.exp(-8 * dt));
      _fishAng += dt * math.min(3.0, 0.25 / _fishRad);
      _upAt(_castTo, _u);
      // Un marco fijo en el plano de la boya (no gira con el jugador).
      _u.crossInto(_xAxis, _r);
      if (_r.length2 < 1e-6) _u.crossInto(_zAxis, _r);
      _r.normalize();
      _r.crossInto(_u, _f);
      final c = math.cos(_fishAng), s = math.sin(_fishAng);
      _fishAt
        ..setFrom(_castTo)
        ..addScaled(_f, c * _fishRad)
        ..addScaled(_r, s * _fishRad)
        ..normalize()
        ..scale(surf - 0.08);
      _headWant
        ..setFrom(_f)
        ..scale(-s)
        ..addScaled(_r, c);
      if (ph == FishPhase.bite) {
        _headWant.addScaled(_r, math.sin(_clock * 35) * 0.6);
      }
      _swim += ((ph == FishPhase.bite ? 1.0 : 0.35) - _swim) * ease;
      _fishRoll += (0 - _fishRoll) * ease;
      _fishPitch = 0;
      _lastJumpT = -1;
      _lastWarn = false;
    }
    // La cabeza gira suave (no salta de un cuadro a otro).
    if (_headWant.length2 > 1e-9) {
      _headWant.normalize();
      _fishHead
        ..scale(1 - ease)
        ..addScaled(_headWant, ease);
      if (_fishHead.length2 < 1e-9) _fishHead.setFrom(_headWant);
      _fishHead.normalize();
    }
  }

  /// [at] llevado a la superficie (radio [surf]).
  vm.Vector3 _surfaceAt(vm.Vector3 at, double surf) => _tmp2
    ..setFrom(at)
    ..normalize()
    ..scale(surf);

  /// Arriba en [at] (hacia afuera del planeta) en [out].
  static void _upAt(vm.Vector3 at, vm.Vector3 out) => out
    ..setFrom(at)
    ..normalize();

  void _splash(vm.Vector3 at, double size) {
    _tmp
      ..setFrom(at)
      ..normalize();
    _ambient?.splash(at, _tmp, size);
  }

  /// Un anillo plano de [rad] u en la superficie en [at] (24 tramos de
  /// grosor [width]).
  void _ring(PartBatch b, vm.Vector3 at, double rad, double width, int rgb) {
    _tangentAt(at);
    _ringC
      ..setFrom(_u)
      ..scale(at.length + 0.006);
    const n = 24;
    for (var i = 0; i <= n; i++) {
      final t = i / n * 2 * math.pi;
      _ringP
        ..setFrom(_ringC)
        ..addScaled(_ringA, math.cos(t) * rad)
        ..addScaled(_ringB, math.sin(t) * rad);
      if (i > 0) b.stretch(_ringQ, _ringP, width, rgb);
      _ringQ.setFrom(_ringP);
    }
  }
  final vm.Vector3 _ringA = vm.Vector3.zero(),
      _ringB = vm.Vector3.zero(),
      _ringC = vm.Vector3.zero(),
      _ringP = vm.Vector3.zero(),
      _ringQ = vm.Vector3.zero();

  /// Dos ejes del plano tangente en [at] en [_ringA] y [_ringB] (y el
  /// arriba en [_u]).
  void _tangentAt(vm.Vector3 at) {
    _upAt(at, _u);
    _ringA.setValues(_u.x.abs() < 0.9 ? 1 : 0, _u.x.abs() < 0.9 ? 0 : 1, 0);
    _u.crossInto(_ringA, _ringA);
    _ringA.normalize();
    _u.crossInto(_ringA, _ringB);
  }

  /// El anillo de dónde caerá, en ejes de la cámara (x derecha, y
  /// arriba, z adelante) para el HUD (§4.2.7): 25 puntos en [hud].
  void _aimRingToHud() {
    final on = fishing.phase == FishPhase.charging && _rodInHand && _canFish;
    hud.aimOn = on;
    if (!on) return;
    final cam = game.cameraNode.globalTransform;
    final f = vm.Vector3(cam[8], cam[9], cam[10])..normalize();
    final u = vm.Vector3(cam[4], cam[5], cam[6])..normalize();
    final r = u.cross(f)..normalize();
    final eye = game.cameraPosition;
    _tangentAt(_aimTo);
    final rad = CastGuide.ringRadius(fishing.power);
    final pts = hud.aimRing;
    for (var i = 0; i <= CastGuide.ringPoints; i++) {
      final t = i / CastGuide.ringPoints * 2 * math.pi;
      _ringP
        ..setFrom(_aimTo)
        ..addScaled(_ringA, math.cos(t) * rad)
        ..addScaled(_ringB, math.sin(t) * rad)
        ..sub(eye);
      pts[3 * i] = _ringP.dot(r);
      pts[3 * i + 1] = _ringP.dot(u);
      pts[3 * i + 2] = _ringP.dot(f);
    }
    _ringP
      ..setFrom(_aimTo)
      ..sub(eye);
    hud
      ..aimCenter[0] = _ringP.dot(r)
      ..aimCenter[1] = _ringP.dot(u)
      ..aimCenter[2] = _ringP.dot(f)
      ..aimWater = _aimInWater
      ..aimHint = _aimHint
      ..fovY = game.fovY;
  }

  /// Muestra [text] en el cartel sobre la mira (§4.2.6).
  void _showNotice(String text, {bool red = false}) {
    _notice = text;
    _noticeRed = red;
    _noticeT = CastGuide.noticeSec;
  }

  /// La caña en 1.ª persona (§4.2.3). Si la vista de manos la lleva
  /// (`HandView`, la malla `held` de la caña), se apunta esa: la mano la
  /// sigue sosteniendo y solo se gira el palo en el puño. Si no (manos
  /// escondidas), la caña suelta de antes frente a la cámara. Devuelve la
  /// punta, de donde sale el sedal.
  vm.Vector3 _placeRodView(bool on) {
    final view = _view!;
    final v = view.rodView;
    final cam = game.cameraNode.globalTransform;
    final f = vm.Vector3(cam[8], cam[9], cam[10])..normalize();
    final u = vm.Vector3(cam[4], cam[5], cam[6])..normalize();
    // La derecha de la pantalla (arriba × adelante, como `HandView`).
    final r = u.cross(f)..normalize();
    // Con la línea afuera la caña apunta al agua; si no, la guardia de la
    // mano (peso 0).
    _rodAimWeight += ((fishing.active ? 1.0 : 0.0) - _rodAimWeight) *
        (1 - math.exp(-8 * _frameDt));
    final e = _rodAim.elevation, sd = _rodAim.side;
    // Dirección de la punta: adelante y arriba, girada hacia el lado.
    final d = (f * (math.cos(e) * math.cos(sd)) +
        u * math.sin(e) +
        r * (math.cos(e) * math.sin(sd)))
      ..normalize();
    _rodDir.setFrom(d);

    final hand = on ? _handRod() : null;
    if (hand != null) {
      v.visible = false;
      _attachReel(hand);
      final parent = hand.parent!;
      // Giro buscado en el mundo: −Y de la malla hacia [d], X hacia la
      // derecha de la pantalla; pasado al espacio del puño.
      final y = -d;
      final x = (r - y * r.dot(y))..normalize();
      final z = x.cross(y)..normalize();
      final want =
          vm.Quaternion.fromRotation(vm.Matrix3.columns(x, y, z));
      final pm = parent.globalTransform.getRotation();
      for (var c = 0; c < 3; c++) {
        final col = vm.Vector3(pm.entry(0, c), pm.entry(1, c), pm.entry(2, c))
          ..normalize();
        pm.setColumn(c, col);
      }
      final local = vm.Quaternion.fromRotation(pm).conjugated() * want;
      hand.rotation = _nlerp(vm.Quaternion.identity(), local, _rodAimWeight);
      // El carrete gira al recoger (2 vueltas por u recogida).
      if (fishing.reeling) {
        _reelSpin += _frameDt *
            2 *
            math.pi *
            2 *
            (fishing.fighting && fishing.mood == FishMood.tired
                ? FishingTuning.reelSpeed
                : 0.5);
      }
      view.reel.rotation =
          vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), _reelSpin);
      return hand.globalTransform.transformed3(vm.Vector3(0, -_handRodTip, 0));
    }
    _releaseHandRod();
    v.visible = on;
    if (!on) return v.globalTransform.transformed3(vm.Vector3(0, -1, 0));
    // La caña suelta: el mismo ángulo, frente a la cámara.
    final y = -d;
    final x = (r - y * r.dot(y))..normalize();
    final z = x.cross(y)..normalize();
    v
      ..position = game.cameraPosition + r * 0.05 - u * 0.03 + f * 0.12
      ..rotation = vm.Quaternion.fromRotation(vm.Matrix3.columns(x, y, z));
    return v.globalTransform.transformed3(vm.Vector3(0, -1, 0));
  }

  /// Largo de la caña de la mano (`ResourceMeshes.held`, en sus unidades).
  static const _handRodTip = 0.16;

  final RodAim _rodAim = RodAim();

  /// Hacia dónde apunta el palo (mundo, unitario): de ahí sale la punta
  /// doblada (§4.2.5).
  final vm.Vector3 _rodDir = vm.Vector3(0, 1, 0);
  bool _lastNibble = false;

  /// 3.ª persona (§4.2.5): con la línea afuera el brazo derecho levanta
  /// la caña adelante y la abre al lado con [RodAim]. Pisa la pose del
  /// campamento (los ganchos van después).
  void _poseArmForRod() {
    final w = _rodAimWeight3;
    _rodAimWeight3 += ((fishing.active ? 1.0 : 0.0) - w) *
        (1 - math.exp(-8 * _frameDt));
    if (_rodAimWeight3 < 0.01) return;
    final t = game.traveler;
    final k = _rodAimWeight3;
    final lift = _rodAim.elevation - RodAim.restElevation;
    // Montado (§4.2.13): la caña alta, sobre la cabeza; a la altura de
    // siempre quedaba detrás del jinete visto desde atrás.
    final mounted = game.onSwimMount ? CastGuide.mountedLift : 0.0;
    final shoulder = vm.Quaternion.axisAngle(
            vm.Vector3(0, 1, 0), (_rodAim.side - RodAim.centerBias) * k) *
        vm.Quaternion.axisAngle(
            vm.Vector3(1, 0, 0), (-1.0 - 0.4 * lift - mounted) * k);
    t.shoulders[0].rotation = shoulder;
    t.elbows[0].rotation =
        vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), -0.9 * k);
    // El tronco gira e inclina hacia el lado al que jalas, sin moverse
    // del sitio (§4.2.10).
    t.torso.rotation =
        vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), _rodAim.torsoYaw * k) *
            vm.Quaternion.axisAngle(
                vm.Vector3(0, 0, 1), _rodAim.torsoRoll * k) *
            t.torso.rotation;
  }

  double _rodAimWeight3 = 0;

  // ── El pez sacado vuela a la cámara (§4.2.5) ──
  FishCatch? _landed;
  double _landT = -1;
  bool _landSoundDone = false;
  String? _caughtText;
  final vm.Vector3 _landFrom = vm.Vector3.zero(), _landAt = vm.Vector3.zero();

  void _updateLanding(double dt) {
    if (_landed == null) return;
    _landT += dt;
    if (FishLanding.done(_landT)) {
      _landed = null;
      _landT = -1;
      _caughtText = null;
      return;
    }
    final cam = game.cameraNode.globalTransform;
    final f = vm.Vector3(cam[8], cam[9], cam[10])..normalize();
    final u = vm.Vector3(cam[4], cam[5], cam[6])..normalize();
    final to = game.cameraPosition +
        f * FishLanding.ahead -
        u * FishLanding.below;
    final x = FishLanding.travel(_landT);
    _landAt
      ..setFrom(_landFrom)
      ..scale(1 - x)
      ..addScaled(to, x)
      ..addScaled(_up, FishLanding.lift(_landT));
    if (!_landSoundDone && _landT >= FishLanding.flySec) {
      _landSoundDone = true;
      GameSounds.pickup();
    }
  }

  /// Dibuja el pez que vuela a la cámara: de perfil, girando en el aire
  /// y coleteando quieto.
  void _drawLanding(PartBatch water) {
    final c = _landed;
    if (c == null || _landT < 0) return;
    final len = FishSchool.lengthOf(c.sizeCm) * _fightScale;
    AnimalRig.trophyFishPose(len, _clock, _trophyPose);
    final cam = game.cameraNode.globalTransform;
    final camF = vm.Vector3(cam[8], cam[9], cam[10])..normalize();
    _u.setValues(cam[4], cam[5], cam[6]);
    _u.normalize();
    // De perfil: la cabeza a la derecha de la pantalla.
    _u.crossInto(camF, _f);
    _f.normalize();
    _f.crossInto(_u, _r);
    _r.negate();
    _tilt(FishLanding.spin(_landT) + math.sin(_clock * 9) * 0.15, 0);
    final a = FishLanding.alpha(_landT);
    // Colores (§4.2.8): el de la especie más claro, panza crema, aletas
    // más oscuras, ojo blanco con pupila.
    final body = c.def.color;
    final rgbs = [
      body,
      _mix(body, 0xf4eedc, 0.6),
      _mix(body, 0x1a1c20, 0.3),
      0xf8f8f4,
      0x15171a,
    ];
    const shades = [FishLanding.shade, FishLanding.shade, 1.1, 1.2, 1.0];
    for (final p in _trophyPose) {
      water.part(p, _landAt, _r, _u, _f, a, rgbs[p.slot], shades[p.slot]);
    }
  }

  final List<PartPose> _trophyPose = [
    for (var i = 0; i < AnimalRig.trophyParts; i++) PartPose(),
  ];

  /// Mezcla dos colores hex: [t] = 0 da [a], 1 da [b].
  static int _mix(int a, int b, double t) {
    int ch(int s) {
      final x = (a >> s) & 0xff, y = (b >> s) & 0xff;
      return (x + (y - x) * t).round().clamp(0, 255) << s;
    }

    return ch(16) | ch(8) | ch(0);
  }
  double _rodAimWeight = 0, _reelSpin = 0;
  Node? _handRodSeen;

  /// La caña en la mano de la vista, si está a la vista.
  Node? _handRod() {
    final n = camp.campView?.heldView(Items.cana);
    if (n == null) return null;
    final slot = n.parent;
    final arm = slot?.parent;
    if (slot == null || arm == null || !arm.visible) return null;
    _handRodSeen = n;
    return n;
  }

  /// Sin pescar en 1.ª persona: la caña de la mano vuelve a su guardia.
  void _releaseHandRod() {
    final n = _handRodSeen;
    if (n == null) return;
    n.rotation = vm.Quaternion.identity();
    _rodAimWeight = 0;
    _handRodSeen = null;
  }

  void _attachReel(Node rod) {
    final reel = _view!.reel;
    if (identical(reel.parent, rod)) return;
    reel.parent?.remove(reel);
    rod.add(reel);
  }

  static vm.Quaternion _nlerp(vm.Quaternion a, vm.Quaternion b, double t) {
    final sgn = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0 ? -1.0 : 1.0;
    return vm.Quaternion(
        a.x + (b.x * sgn - a.x) * t,
        a.y + (b.y * sgn - a.y) * t,
        a.z + (b.z * sgn - a.z) * t,
        a.w + (b.w * sgn - a.w) * t)
      ..normalize();
  }

  double _frameDt = 1 / 60;

  void _attachRod() {
    final v = _view;
    if (v == null) return;
    game.traveler.elbows[0].add(v.rodInHand);
  }

  void _detachRod() {
    final v = _view;
    if (v == null) return;
    game.traveler.elbows[0].remove(v.rodInHand);
  }

  // ── Buceo con peces (§5) ───────────────────────────────────────────

  final Map<SurfaceCell, List<FishSchool>> _schools = {};
  vm.Vector3? _schoolsAt;
  double _schoolsFade = 0;

  void _updateSchools(double dt) {
    final diving = game.localState.rider.isDiving;
    _schoolsFade = (_schoolsFade + (diving ? dt : -dt) / 0.8).clamp(0.0, 1.0);
    if (_schoolsFade <= 0) {
      if (_schools.isNotEmpty) _schools.clear();
      _schoolsAt = null;
      return;
    }
    if (diving && (_schoolsAt == null || _schoolsAt!.distanceTo(_pos) > 4)) {
      _schoolsAt = _pos.clone();
      _refreshSchools();
    }
    final age = camp.worldAge;
    for (final list in _schools.values) {
      for (final s in list) {
        s.fish.removeWhere((f) => !state.alive(f.id, age) && f.fade >= 1);
        s.step(dt, _pos, _speed);
      }
    }
  }

  void _refreshSchools() {
    final grid = _grid!;
    final w = game.flightWorld;
    final seed = _seed!;
    final want = grid.cellsNear(_pos, 30).toSet();
    _schools.removeWhere((c, _) => !want.contains(c));
    final age = camp.worldAge;
    var total = 0;
    for (final l in _schools.values) {
      for (final s in l) {
        total += s.fish.length;
      }
    }
    for (final c in want) {
      if (_schools.containsKey(c)) continue;
      final list = <FishSchool>[];
      _schools[c] = list;
      final d = grid.direction(c, 0.5, 0.5);
      if (!w.isWater(d)) continue;
      final surf = w.surfaceRadius(d), floor = w.floorRadius(d);
      if (surf - floor < 2) continue;
      final water = FishCatalog.waterOf(
          surfaceAboveSea: surf - w.seaRadius, depth: surf - floor);
      final kinds = [
        for (final f in FishCatalog.all)
          if (f.water == water &&
              (f.rarity == FishRarity.common || f.rarity == FishRarity.rare))
            f,
      ];
      if (kinds.isEmpty) continue;
      final r = math.Random(mixSeed(seed, c.face * 1000003 + c.i, c.j, 0xf15));
      final n = r.nextInt(3);
      final base = (mixSeed(seed, c.face, c.i, c.j ^ 0x5c400) & 0x1ffffff) * 32;
      for (var k = 0; k < n && total < 40; k++) {
        final def = r.nextDouble() < 0.8
            ? kinds.firstWhere((f) => f.rarity == FishRarity.common,
                orElse: () => kinds.first)
            : kinds[r.nextInt(kinds.length)];
        final hd = grid.direction(
            c, 0.2 + 0.6 * r.nextDouble(), 0.2 + 0.6 * r.nextDouble());
        final hs = w.surfaceRadius(hd), hf = w.floorRadius(hd);
        if (hs - hf < 1.5) continue;
        final home = hd * (hf + (hs - hf) * 0.5);
        final count = 6 + r.nextInt(5);
        final len = FishSchool.lengthOf((def.minCm + def.maxCm) ~/ 2);
        final fish = <SchoolFish>[];
        for (var i = 0; i < count; i++) {
          final id = base + k * 12 + i;
          if (!state.alive(id, age)) continue;
          final off = vm.Vector3(r.nextDouble() - 0.5, r.nextDouble() - 0.5,
                  r.nextDouble() - 0.5) *
              1.5;
          final vel = vm.Vector3(r.nextDouble() - 0.5, 0, r.nextDouble() - 0.5)
            ..scale(0.8);
          fish.add(SchoolFish(id, home + off, vel)..phase = r.nextDouble() * 6);
        }
        total += fish.length;
        list.add(FishSchool(def: def, home: home, fish: fish, length: len)
          ..floor = hf
          ..surface = hs);
      }
    }
  }

  /// Columnas de luz, motas y burbujas bajo el agua (`water.md` §6.2).
  UnderwaterFx? _underFx;

  /// Solo `--foto-nado`: las burbujas vivas.
  int get debugBubbles => _underFx?.bubblesAlive ?? 0;

  void _updateUnderwater(double dt) {
    final fx = _underFx ??= UnderwaterFx(game.scene);
    final ride = game.localState;
    final r = ride.rider;
    // Burbujas del viajero solo buceando a pie (montado, la burbuja de
    // aire de la criatura, `criaturas.md` §18.6).
    final diving = r.isDiving && !ride.mounted && !game.onCreature;
    fx.update(
      dt,
      camera: game.cameraPosition,
      under: game.underwaterAmount,
      surface: game.underwaterSurface,
      sun: game.sunDirection,
      daylight: game.daylight,
      diver: diving ? r.position + r.forward * 0.18 + r.up * 0.12 : null,
      diverSpeed: _speed,
      surfaceAt: game.flightWorld.surfaceRadius,
    );
  }

  /// El pez a mano buceando (§5.2), o null; lo busca [_findHandFish].
  SchoolFish? _handFish;
  FishSchool? _handSchool;
  final vm.Vector3 _look = vm.Vector3.zero();

  /// Busca el pez a mano: delante de los ojos y dentro de la mirada.
  void _findHandFish() {
    _handFish = null;
    _handSchool = null;
    final ride = game.localState;
    if (!ride.rider.isDiving || ride.mounted || _schoolsFade < 0.5) return;
    final cam = game.cameraNode.globalTransform;
    _look.setValues(cam.storage[8], cam.storage[9], cam.storage[10]);
    if (_look.length2 < 1e-8) return;
    _look.normalize();
    final eye = game.cameraPosition;
    var best = double.infinity;
    for (final list in _schools.values) {
      for (final s in list) {
        final f = s.inReach(eye, _look);
        if (f == null) continue;
        final d = f.position.distanceToSquared(eye);
        if (d < best) {
          best = d;
          _handFish = f;
          _handSchool = s;
        }
      }
    }
  }

  bool _onInteractFirst() {
    if (cooking.interact()) return true;
    final rider = game.localState.rider;
    if (!rider.isDiving || game.localState.mounted) return false;
    _findHandFish();
    final f = _handFish, s = _handSchool;
    // Sin pez a mano, la E no es de la pesca (§5.2).
    if (f == null || s == null) return false;
    if (_speed > FishSchool.scareSpeed) {
      camp.say('Nada despacio para agarrarlo');
      return true;
    }
    s.fish.remove(f);
    final until = camp.worldAge + 300;
    state.kill(f.id, until);
    _dirty = true;
    camp.receive({s.def.itemId: 1});
    camp.say('¡Agarraste ${s.def.name.toLowerCase()}!');
    coop.session?.sendGame({'k': 'f8caza', 'i': f.id, 'h': until});
    _handFish = null;
    return true;
  }

  // ── Dibujo ─────────────────────────────────────────────────────────

  final List<PartPose> _fishPose = [PartPose(), PartPose(), PartPose()];
  final Map<AnimalKind, List<PartPose>> _trapPoses = {};
  static final vm.Vector3 _xAxis = vm.Vector3(1, 0, 0),
      _zAxis = vm.Vector3(0, 0, 1);

  void _draw() {
    final view = _view!;
    final land = view.land..begin();
    // Los lejanos y del todo visibles van a su tanda, que se rehace solo
    // en el cuadro en que dan su paso; los demás, a la de cada cuadro.
    final farFrame = _frameNo % _farEvery == 0;
    final farBatch = view.landFar;
    if (farFrame) farBatch.begin();
    for (final l in _live.values) {
      final a = l.agent;
      // Con cuerpo de esqueleto, el dibujo simple se funde hacia afuera.
      final k = _fadeK(a) * (1 - (_bodies?.shownOf(a.id) ?? 0));
      if (k <= 0.001) {
        if (farFrame) l.inFar = false;
        continue;
      }
      final far = k >= 0.999 && _far(l);
      if (far && !farFrame && l.inFar) continue;
      final into = far && farFrame ? farBatch : land;
      if (farFrame) l.inFar = far;
      final len = a.def.length * a.size;
      if (l.stepped) {
        AnimalRig.pose(a.def,
            len: len,
            speed: a.speed,
            gait: a.gait,
            headDown: a.headDown,
            alertness: a.alertness,
            t: _clock + a.id % 97,
            out: l.poses,
            lookYaw: a.lookYaw,
            sleep: a.sleepK,
            crouch: a.crouch);
      }
      _u
        ..setFrom(a.position)
        ..normalize();
      _f.setFrom(a.heading);
      if (a.def.kind == AnimalKind.crab) {
        // El cangrejo camina de lado.
        _u.crossInto(_f, _r);
        _f.setFrom(_r);
      }
      _f.crossInto(_u, _r); // derecha = adelante × arriba (mano derecha)
      _r.negate();
      final tilt = AnimalRig.bodyTilt(a.def,
          speed: a.speed, gait: a.gait, turnRate: a.turnRate);
      _tilt(tilt.roll, tilt.pitch);
      _lieDown(a.dyingT);
      _drawBody(into, l.poses, a.position, a.def, k, l.spawn.shade);
    }
    if (farFrame) farBatch.end();
    _drawTraps(land);
    final water = view.water..begin();
    final glow = view.glow..begin();
    _ambient?.draw(land, water, glow, _pos);
    glow.end();
    land.end();

    if (_schoolsFade > 0) {
      for (final list in _schools.values) {
        for (final s in list) {
          for (final f in s.fish) {
            final k = math.min(f.fade, _schoolsFade);
            AnimalRig.fishPose(
                s.length, f.phase, (f.velocity.length / 2).clamp(0.0, 1.0),
                _fishPose);
            _u
              ..setFrom(f.position)
              ..normalize();
            _f.setFrom(f.velocity);
            _f.addScaled(_u, -_f.dot(_u));
            if (_f.length2 < 1e-12) _f.setValues(1, 0, 0);
            _f.normalize();
            _f.crossInto(_u, _r);
            _r.negate();
            for (final p in _fishPose) {
              water.part(p, f.position, _r, _u, _f, k,
                  p.slot == 0 ? s.def.color : 0xd8dde0, 1);
            }
          }
        }
      }
    }
    if (_fishDrawn && _fishShow > 0.001) _drawFish(water);
    _drawLanding(water);
    final eye = game.cameraPosition;
    // Anillos de agua del corcho: al caer y, esperando, uno chico.
    if (_ringT >= 0) {
      final w = math.max(0.003, 0.001 * _castTo.distanceTo(eye));
      for (final (r, a) in [
        CastGuide.splashRing(_ringT),
        CastGuide.idleRing(_ringT),
      ]) {
        if (a > 0.02) _ring(water, _castTo, r, w * a, 0xf4f8fa);
      }
    }
    if (fishing.active && fishing.phase != FishPhase.charging) {
      // El corcho (§4.2.5): abajo rojo, arriba blanco y un palito; más
      // grande de lejos para verlo desde la orilla (§4.2.6).
      final k = CastGuide.bobberScale(_bobber.distanceTo(eye));
      water.ball(_bobber, 0.022 * k, 0xd8403a);
      _tmp
        ..setFrom(_bobber)
        ..addScaled(_bobber.normalized(), 0.02 * k);
      water.ball(_tmp, 0.013 * k, 0xf4f0e6);
      _tmp2
        ..setFrom(_tmp)
        ..addScaled(_bobber.normalized(), 0.03 * k);
      water.stretch(_tmp, _tmp2, 0.003 * k, 0xf4f0e6);
      // Montado, la cámara va más lejos: sedal y punta más gruesos.
      final thick = game.onSwimMount ? CastGuide.mountedLine : 1.0;
      double width(vm.Vector3 at) =>
          math.max(0.0012, 0.0009 * at.distanceTo(eye)) * thick;
      // Punta doblada: 3 tramos que se curvan del palo hacia el sedal,
      // 0,9·tensión rad en total.
      _lineDir
        ..setFrom(_bobber)
        ..sub(_tip);
      if (_lineDir.length2 > 1e-12) _lineDir.normalize();
      _tmp2.setFrom(_tip);
      _seg.setFrom(_rodDir);
      // En arco con la tensión, temblando cerca del tope (§4.2.10).
      final bend =
          fishing.phase == FishPhase.flying ? 0.0 : _rodAim.bend(_clock);
      for (var i = 0; i < 3; i++) {
        // Gira el tramo hacia el sedal (mezcla, no pasa de largo).
        _seg
          ..scale(1 - bend / 3)
          ..addScaled(_lineDir, bend / 3)
          ..normalize();
        _tmp
          ..setFrom(_tmp2)
          ..addScaled(_seg, 0.03);
        water.stretch(_tmp2, _tmp, (0.0025 - 0.0005 * i) * thick, 0x6b4a2a);
        _tmp2.setFrom(_tmp);
      }
      _lineFrom.setFrom(_tmp2);
      // Sedal: una cuerda (§4.2.14): cuelga floja y flota donde toca el
      // agua, se pone recta cuando el pez tira o recoges, y vibra cerca
      // del tope. Recta mientras vuela el corcho.
      final rgb = fishing.fighting && fishing.tension > 0.85
          ? 0xf0b0a0
          : 0xe8e4da;
      final dt = (_clock - _lineClock).clamp(0.0, 0.1);
      _lineClock = _clock;
      if (fishing.phase == FishPhase.flying) {
        _rope.reset(_lineFrom, _bobber);
      } else {
        // El viento mece lo que sobra; la vibración sigue a la tensión
        // (§4.2.15).
        final wind = game.weather?.wind;
        _rope.update(dt, _lineFrom, _bobber, _up,
            game.flightWorld.surfaceRadius, _rodAim.taut, _clock,
            wind: wind == null || wind.strength <= 0
                ? null
                : (_windVec..setFrom(wind.direction)..scale(wind.strength)),
            strain: _rodAim.strain);
      }
      _side
        ..setFrom(_lineDir)
        ..crossInto(_up, _side);
      if (_side.length2 > 1e-12) _side.normalize();
      final pts = _rope.points;
      _tmp2.setFrom(pts.first);
      for (var i = 1; i < pts.length; i++) {
        _tmp
          ..setFrom(pts[i])
          ..addScaled(_side, _rope.humAt(i));
        water.stretch(_tmp2, _tmp, width(_tmp), rgb);
        _tmp2.setFrom(_tmp);
      }
      // Bajo el agua, de la boya a la boca del pez.
      if (fishing.fighting) {
        _tmp
          ..setFrom(_fishAt)
          ..addScaled(_fishHead, _fishLen * 0.4);
        water.stretch(_bobber, _tmp, width(_bobber), rgb);
      }
    }
    water.end();
  }

  /// Largo del pez a la vista (§4.2.5): el del cardumen × 2 esperando y
  /// × 2,75 peleando (se lee desde la orilla).
  double get _fishLen {
    final c = fishing.fish;
    if (c == null) return 0.08;
    return FishSchool.lengthOf(c.sizeCm) *
        (fishing.fighting ? _fightScale : 2.0);
  }

  static const _fightScale = 2.75;
  final math.Random _plopPitch = math.Random(0x91);

  /// El «plop» de un pez (`audio.md` §10.9.5), con su lado y distancia.
  void _plop(vm.Vector3 at, double size) {
    final cam = game.cameraPosition;
    final to = at - cam;
    final look = game.cameraLook;
    final up = cam.normalized();
    final ev = sounds.fishPlop(
      size: size,
      distance: to.length,
      pan: sounds.panFor((x: to.x, y: to.y, z: to.z),
          (x: look.x, y: look.y, z: look.z), (x: up.x, y: up.y, z: up.z)),
      pitch: 0.85 + 0.35 * _plopPitch.nextDouble(),
    );
    if (ev == null) return;
    GameSounds.play(ev);
    final log = _ambient?.plops;
    if (log != null) {
      if (log.length >= 64) log.removeAt(0);
      log.add((DateTime.now(), size, ev.gain));
    }
  }

  final FishingLine _rope = FishingLine();
  final vm.Vector3 _windVec = vm.Vector3.zero();
  final DiveHint _diveHint = DiveHint();
  double _lineClock = 0;
  final vm.Vector3 _side = vm.Vector3.zero();
  final vm.Vector3 _lineDir = vm.Vector3.zero(),
      _lineFrom = vm.Vector3.zero(),
      _seg = vm.Vector3.zero(),
      _tmp3 = vm.Vector3.zero();

  /// El pez del anzuelo: tres piezas como las del cardumen.
  void _drawFish(PartBatch water) {
    final c = fishing.fish!;
    final len = _fishLen;
    AnimalRig.fishPose(len, _clock, _swim, _fishPose);
    _u
      ..setFrom(_fishAt)
      ..normalize();
    _f
      ..setFrom(_fishHead)
      ..addScaled(_u, -_fishHead.dot(_u));
    if (_f.length2 < 1e-12) _u.crossInto(_xAxis, _f);
    _f.normalize();
    _f.crossInto(_u, _r);
    _r.negate();
    _tilt(_fishRoll, _fishPitch);
    final k = _fishShow * _fishShow * (3 - 2 * _fishShow);
    for (final p in _fishPose) {
      water.part(p, _fishAt, _r, _u, _f, k,
          p.slot == 0 ? c.def.color : 0xd8dde0, 1);
    }
    if (!fishing.fighting || fishing.jumpT >= 0) return;
    // Sombra oscura en el agua sobre el pez (§4.2.5): se lee aunque el
    // agua refleje.
    final surf = _castTo.length;
    // Casi toda bajo la superficie: asoma una tapa oscura y plana.
    final shade = len * 0.3;
    _surfaceAt(_fishAt, surf - shade * 0.8);
    _tmp
      ..setFrom(_tmp2)
      ..addScaled(_f, len * 0.55);
    _tmp3
      ..setFrom(_tmp2)
      ..addScaled(_f, -len * 0.55);
    water.stretch(_tmp3, _tmp, shade, 0x1d3440);
    // Estela en V mientras tira: dos líneas de espuma desde la cabeza
    // hacia atrás, abiertas ±25°.
    if (fishing.mood != FishMood.run) return;
    _surfaceAt(_fishAt, surf);
    final d = FishingTuning.difficulty(fishing.fish!.def.rarity);
    final wake = 0.35 + 0.1 * d;
    const open = 0.4363; // 25°
    for (final side in const [-1.0, 1.0]) {
      _tmp
        ..setFrom(_tmp2)
        ..addScaled(_f, len * 0.5);
      _tmp3
        ..setFrom(_tmp)
        ..addScaled(_f, -math.cos(open) * wake)
        ..addScaled(_r, side * math.sin(open) * wake)
        ..addScaled(_u, 0.004);
      water.stretch(_tmp, _tmp3, 0.006, 0xf4f8fa);
    }
  }

  /// Inclina la base: [roll] gira alrededor de adelante (+ baja el lado
  /// derecho, hacia adentro de una curva a la derecha) y [pitch]
  /// alrededor de la derecha (+ baja la nariz) (§13.5).
  void _tilt(double roll, double pitch) {
    if (roll != 0) {
      final c = math.cos(roll), s = math.sin(roll);
      _tmp
        ..setFrom(_u)
        ..scale(c)
        ..addScaled(_r, s);
      _r
        ..scale(c)
        ..addScaled(_u, -s);
      _u.setFrom(_tmp);
    }
    if (pitch != 0) {
      final c = math.cos(pitch), s = math.sin(pitch);
      _tmp
        ..setFrom(_u)
        ..scale(c)
        ..addScaled(_f, s);
      _f
        ..scale(c)
        ..addScaled(_u, -s);
      _u.setFrom(_tmp);
    }
  }

  /// Al morir se tumba de lado (gira la base alrededor de adelante).
  void _lieDown(double dyingT) {
    if (dyingT < 0) return;
    final ang = (dyingT / 0.5).clamp(0.0, 1.0) * math.pi / 2;
    final c = math.cos(ang), s = math.sin(ang);
    // u' = u·c + r·s ; r' = r·c − u·s
    _tmp
      ..setFrom(_u)
      ..scale(c)
      ..addScaled(_r, s);
    _r
      ..scale(c)
      ..addScaled(_u, -s);
    _u.setFrom(_tmp);
  }

  double _fadeK(AnimalAgent a) {
    var k = a.fade;
    if (a.dead && a.dyingT > 0.6) k *= (1 - (a.dyingT - 0.6) / 0.6).clamp(0.0, 1.0);
    return k * k * (3 - 2 * k);
  }

  void _drawBody(PartBatch b, List<PartPose> poses, vm.Vector3 at,
      AnimalDef def, double k, double shade) {
    for (final p in poses) {
      b.part(p, at, _r, _u, _f, k, def.colors[p.slot], shade);
    }
  }

  void _drawTraps(PartBatch land) {
    final age = camp.worldAge;
    for (final p in camp.placed) {
      if (p.type != Items.trampa) continue;
      if (p.position.distanceTo(_pos) > 40) continue;
      final since = state.trapSince[p.id];
      if (since == null) {
        // Recién puesta: cuenta desde ahora (el anfitrión la guarda).
        state.trapSince[p.id] = age;
        _dirty = true;
        continue;
      }
      if (!TrapRule.ready(since, age, nearBase: _nearBase(p.position))) {
        continue;
      }
      final def = TrapRule.catchOf(p.id, since, _habitatAt(p.position));
      final poses = _trapPoses.putIfAbsent(def.kind,
          () => [for (var i = 0; i < AnimalRig.count(def.kind); i++) PartPose()]);
      AnimalRig.pose(def,
          len: def.length,
          speed: 0,
          gait: 0,
          headDown: 0,
          alertness: 0,
          t: _clock,
          out: poses);
      _u.setFrom(p.up);
      _f
        ..setValues(math.cos(p.yaw), 0, math.sin(p.yaw))
        ..addScaled(_u, -_f.dot(_u));
      if (_f.length2 < 1e-9) _u.crossInto(_xAxis, _f);
      if (_f.length2 < 1e-9) _u.crossInto(_zAxis, _f);
      _f.normalize();
      _f.crossInto(_u, _r);
      _r.negate();
      _lieDown(1);
      _tmp
        ..setFrom(p.position)
        ..addScaled(p.up, 0.012);
      _drawBody(land, poses, _tmp, def, 1, 1);
    }
  }

  // ── HUD ────────────────────────────────────────────────────────────

  String _mealsKey = '';

  /// La guía en palabras (§4.2.5): hacia dónde tira y qué tecla.
  String _pullSentence() {
    // Con el aviso, ya el lado nuevo (como las flechas).
    final right = fishing.pullHint < 0;
    return 'El pez tira a la ${right ? 'derecha' : 'izquierda'} → '
        'jala a la ${right ? 'izquierda (A)' : 'derecha (D)'}';
  }

  void _updateHud(double dt) {
    final fight = fishing.fighting;
    lowPrompt.value = _rodInHand && _canFish && !camp.busy;
    hud.lowPrompt = lowPrompt.value;
    _aimRingToHud();
    hud
      ..fight = fight
      ..tension = fishing.tension
      ..line = fight
          ? ((fishing.distance - FishingTuning.landDist) /
                  (fishing.lineMax - FishingTuning.landDist))
              .clamp(0.0, 1.0)
          : 0
      ..time = _clock
      ..pullHint = fishing.pullHint
      ..fishSide = fishing.fishSide
      ..countering = fishing.pullKind == PullKind.counter
      ..warning = fishing.warning
      ..tired = fishing.mood == FishMood.tired
      ..reeling = fishing.reeling
      ..bite = fishing.phase == FishPhase.bite
      ..notice = _noticeT > 0 && !fishing.active ? _notice : null
      ..noticeRed = _noticeRed
      ..noticeAlpha = (_noticeT / 0.4).clamp(0.0, 1.0)
      ..caught = _landT >= FishLanding.flySec * 0.6 ? _caughtText : null
      ..caughtAlpha = _landT < 0 ? 0 : FishLanding.alpha(_landT)
      ..charge = fishing.phase == FishPhase.charging ? fishing.power : -1
      ..breath = breath.fraction
      ..breathAlpha = breath.shown;
    // Efectos (texto solo cuando cambia el minuto): los tuyos y los de
    // tus criaturas (§6.5).
    final cm = game.creatureMeals;
    String line(ActiveMeal a, String who) {
      final time = '${(a.left / 60).ceil()} min';
      return a.amount > 0
          ? '$who${_effectLine(a.kind, a.amount)} · $time'
          : '$who${_effectName(a.kind)} · $time';
    }

    final key = [
      for (final a in buffs.active) 'j${a.kind.index}:${(a.left / 60).ceil()}',
      for (final a in cm.mount.active) 'm${a.kind.index}:${(a.left / 60).ceil()}',
      for (final a in cm.companion.active)
        'c${a.kind.index}:${(a.left / 60).ceil()}',
    ].join(',');
    if (key != _mealsKey) {
      _mealsKey = key;
      hud.meals = [
        for (final a in buffs.active) line(a, ''),
        for (final a in cm.mount.active) line(a, 'Montura: '),
        for (final a in cm.companion.active) line(a, 'Compañera: '),
      ];
    }
    final rider = game.localState.rider;
    final dive = _diveHint.update(dt,
        // La salvaje que aguantas no la llevas tú (`doma_ganada.md`).
        swimMount: game.onSwimMount && game.wildHelm == null,
        inWater: rider.inWater,
        diving: rider.isDiving);
    // El aviso de lo que se puede hacer (encima del de la fase 3).
    if (_rodInHand && _canFish && !camp.busy) {
      camp.prompt.value = switch (fishing.phase) {
        FishPhase.idle || FishPhase.won || FishPhase.lost =>
          'Mantén clic  Cargar el lance',
        FishPhase.charging => 'Suelta para lanzar',
        FishPhase.flying || FishPhase.waiting =>
          'Espera la picada  ·  Clic derecho  Recoger',
        FishPhase.bite => '¡Pica!  Clic para clavar',
        FishPhase.fight => fishing.mood == FishMood.tired
            ? 'Se cansó: mantén clic para recoger'
            : _pullSentence(),
      };
    } else if (_handFish != null && _handSchool != null) {
      // Solo con un pez a mano (§5.2); sin pez, ningún aviso.
      camp.prompt.value = _speed > FishSchool.scareSpeed
          ? 'Nada despacio para agarrarlo'
          : 'E  Agarrar ${_handSchool!.def.name.toLowerCase()}';
    } else if (dive.prompt case final text? when !camp.busy) {
      // Bucear montado (§5.6): que se sepa que se puede.
      camp.prompt.value = text;
    }
    if (dive.toast case final text?) camp.say(text);
    hudTick.value++;
  }

  // ── Coop (§9) ──────────────────────────────────────────────────────

  void _watchSession() {
    final s = coop.session;
    if (identical(s, _sessionSeen)) return;
    _sessionSeen = s;
    if (s != null && !s.isHost) s.sendGame({'k': 'f8hola'});
  }

  bool _onGame(int from, Map<String, Object?> d) {
    switch (d['k']) {
      case 'f8caza':
        final id = (d['i'] as num?)?.toInt();
        final h = (d['h'] as num?)?.toDouble();
        if (id == null || h == null) return true;
        state.kill(id, h);
        _dirty = true;
        for (final list in _schools.values) {
          for (final s in list) {
            s.fish.removeWhere((f) => f.id == id);
          }
        }
        return true;
      case 'f8trampa':
        final id = (d['i'] as num?)?.toInt();
        final t = (d['d'] as num?)?.toDouble();
        if (id != null && t != null) {
          state.setTrap(id, t);
          _dirty = true;
        }
        return true;
      case 'f8hola':
        final s = coop.session;
        if (s != null && s.isHost) {
          s.sendGame({'k': 'f8mundo', 'w': state.toJson()});
        }
        return true;
      case 'f8mundo':
        final w = d['w'];
        if (w is Map<String, Object?>) state.loadJson(w);
        return true;
    }
    return false;
  }
}
