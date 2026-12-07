import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/data/camp_store.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../cooking/domain/cooking.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../creatures/domain/creature_family.dart' show Food;
import '../../creatures/domain/creature_genome.dart' show mixSeed;
import '../../creatures/domain/sight_line.dart';
import '../../fishing/domain/breath.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../fishing/domain/fish_school.dart';
import '../../fishing/domain/fishing_minigame.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../resources/domain/world_changes.dart';
import '../../world/data/planet_flight_world.dart';
import '../../world/presentation/world_game.dart';
import '../domain/animal_agent.dart';
import '../domain/animal_rig.dart';
import '../domain/game_animals.dart';
import '../domain/pond_life.dart' show WaterGround;
import '../domain/surface_cells.dart';
import '../domain/wild_spawner.dart';
import 'wild_ambient.dart';
import 'wild_view.dart';

/// El suelo de los animales, preguntado al planeta.
class _Ground implements WaterGround {
  _Ground(this.world);
  final PlanetFlightWorld world;
  @override
  double floorRadius(vm.Vector3 d) => world.floorRadius(d);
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

  /// Si algo tapa la vista al jugador (§13.3.1) y cuándo se vuelve a ver.
  bool playerHidden = false;
  double sightIn = 0;
}

/// Lo que se muestra en el HUD de la fase 8 (barra de pesca, aliento y
/// efectos de comida). Se lee en cada cuadro con un `CustomPainter`.
class WildHud {
  /// Barra de pesca: visible, zona, pez, progreso.
  bool reel = false;
  double zonePos = 0, zoneSize = 0, fishPos = 0, progress = 0;

  /// Carga del lance (−1: no se carga).
  double charge = -1;

  /// Aliento 0–1 (−1: lleno, no se muestra).
  double breath = -1;

  /// Efectos activos (texto corto con el tiempo).
  List<String> meals = const [];
}

/// Fase 8 (`pesca_y_cocina.md`): fauna que huye, caza, trampas, pesca,
/// buceo con cardúmenes, aliento y comidas. Se engancha al campamento
/// (sus puertas) y a la sala del coop.
class WildController {
  WildController(this.game, this.camp, this.coop, {CampStore? store})
      : _store = store ?? CampStore() {
    camp
      ..frameHooks.add(_frame)
      ..onUse = _onUse
      ..onUseUp = _onUseUp
      ..onCancel = _onCancel
      ..onSwingImpact = _onSwing
      ..onPlacedTap = _onTrap
      ..onInteractFirst = _onInteractFirst;
    final previous = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) previous?.call(from, data);
    };
    buffs.loadJson(_store.readJson(['comidas.json'])?['activas']);
  }

  final WorldGame game;
  final CampController camp;
  final CoopController coop;
  final CampStore _store;

  /// Dar comida a una criatura salvaje cerca (fase 5,
  /// `CreatureController.offerFood`): devuelve true si alguna la comió.
  /// Lo conecta la página.
  bool Function(Food food)? offerToCreature;

  final WildState state = WildState();
  final MealBuffs buffs = MealBuffs();
  final Breath breath = Breath();
  late final FishingMinigame fishing = FishingMinigame(_rand.nextDouble);
  final WildHud hud = WildHud();

  /// Sube cada cuadro que el HUD cambia (repinta).
  final ValueNotifier<int> hudTick = ValueNotifier(0);

  final math.Random _rand = math.Random();
  WildView? _view;
  SurfaceGrid? _grid;
  _Ground? _ground;
  int? _seed;

  /// Gorriones, patos, peces que saltan e insectos (§13.2).
  WildAmbient? _ambient;
  final AmbientFrame _ambientFrame = AmbientFrame();
  double _clock = 0;

  static const _animalRange = 36.0, _maxAnimals = 28;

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

  void dispose() {
    _save();
    camp.frameHooks.remove(_frame);
    camp
      ..onUse = null
      ..onUseUp = null
      ..onCancel = null
      ..onSwingImpact = null
      ..onPlacedTap = null
      ..onInteractFirst = null
      ..nightSight = false;
    _detachRod();
    _view?.dispose();
    hudTick.dispose();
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
    _draw();
    _updateHud();

    if (_dirty && _authorityHere && _clock - _saveAt > 20) {
      _saveAt = _clock;
      _save();
    }
  }

  void _load(int seed) {
    if (_seed != null) _save();
    _seed = seed;
    _view?.dispose();
    _detachRod();
    _view = WildView(game.scene);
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
    _live.clear();
    _cellSpawns.clear();
    _schools.clear();
    _cellsAt = null;
    final d = _store.readJson(['mundos', '$seed', 'fauna.json']);
    if (d != null && coop.session == null) {
      state.loadJson(d);
    } else {
      state.loadJson(const {});
    }
  }

  void _save() {
    final seed = _seed;
    if (seed != null && _authorityHere) {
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
    final before = buffs.revision;
    buffs.step(dt);
    camp.nightSight = buffs.nightSight;
    // Vida 2× más rápido: se suma lo que falta a la recuperación normal.
    final h = game.health;
    if (buffs.regenMultiplier > 1 &&
        !h.isDead &&
        !h.isFull &&
        h.sinceHurt >= h.tuning.regenDelay) {
      h.value = math.min(h.tuning.max,
          h.value + h.tuning.regenRate * (buffs.regenMultiplier - 1) * dt);
    }
    if (buffs.revision != before || _clock - _mealsSaveAt > 30) {
      if (buffs.active.isNotEmpty || buffs.revision != before) {
        _mealsSaveAt = _clock;
        _store.writeJson(
            ['comidas.json'], {'version': 1, 'activas': buffs.toJson()});
      }
    }
  }

  bool _eat(ItemStack hand) {
    final dish = Dishes.ofItem(hand.id);
    if (dish != null) {
      if (camp.inventory.count(hand.id) <= 0) return true;
      camp.spend({hand.id: 1});
      final mounted = game.localState.mounted;
      buffs.eat(dish.$1, fine: dish.$2, mounted: mounted);
      camp.say('Ñam: ${Items.of(hand.id).name}');
      for (final e in dish.$1.effects) {
        if (_isPlayerEffect(e.kind)) camp.say(_effectName(e.kind));
      }
      return true;
    }
    // Pez crudo o bayas: si hay una criatura salvaje cerca, se le da.
    if ((FishCatalog.isFish(hand.id) || hand.id == Items.baya) &&
        (offerToCreature?.call(
                hand.id == Items.baya ? Food.berries : Food.fish) ??
            false)) {
      camp.spend({hand.id: 1});
      return true;
    }
    return false;
  }

  static bool _isPlayerEffect(MealEffectKind k) =>
      k == MealEffectKind.regen ||
      k == MealEffectKind.breath ||
      k == MealEffectKind.nightSight;

  static String _effectName(MealEffectKind k) => switch (k) {
        MealEffectKind.regen => 'Vida más rápido',
        MealEffectKind.breath => 'Aliento ×2',
        MealEffectKind.nightSight => 'Ves mejor de noche',
        MealEffectKind.mountStamina => 'Montura: más estamina',
        MealEffectKind.companionEndurance => 'Compañera: más aguante',
        MealEffectKind.companionStrength => 'Compañera: más fuerza',
      };

  // ── Aliento (§5.3) ─────────────────────────────────────────────────

  void _updateBreath(double dt) {
    final ride = game.localState;
    final rider = ride.rider;
    final under = rider.isDiving;
    breath.step(dt,
        underwater: under,
        free: ride.mounted,
        multiplier: buffs.breathMultiplier);
    if (under && breath.empty && !ride.mounted) {
      // Sin aliento: sube solo, sin daño.
      rider.position = rider.position + rider.up * (1.8 * dt);
      rider.climb = math.max(rider.climb, 1.8);
    }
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
    // Los que se fueron de rango, se encogen y se quitan.
    for (final l in _live.values) {
      if (!_cellSpawns.containsKey(l.spawn.cell)) l.leaving = true;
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
      // Lejos y sin huir: un paso cada 2 cuadros con el tiempo junto,
      // escalonados por id para repartir el costo.
      l.pending += dt;
      if (a.state != AnimalState.flee &&
          !a.dead &&
          a.position.distanceToSquared(_pos) > _halfRateRange2 &&
          ((_frameNo + a.id) & 1) == 1) {
        l.stepped = false;
        continue;
      }
      final stepDt = l.pending;
      l.pending = 0;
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
      final d = _tmp.distanceTo(at);
      if (d <= reach && d < bd) {
        bd = d;
        best = l;
      }
    }
    if (best == null) return false;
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
      camp.receive(loot);
      coop.session?.sendGame({'k': 'f8caza', 'i': a.id, 'h': until});
    }
    return true;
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
  FishWater _castWater = FishWater.sea;
  FishPhase _lastPhase = FishPhase.idle;

  bool get _rodInHand => camp.inHand?.id == Items.cana;

  bool _onUse(ItemStack? hand) {
    if (hand == null) return false;
    if (hand.id == Items.cana) {
      if (!camp.groundedOnFoot) {
        camp.say('Pesca con los pies en el suelo');
        return true;
      }
      // En la picada, clic clava; si no, carga, sube la zona o (antes
      // de la picada) se pierde, como en Ecos.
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
    if (!fishing.active) return false;
    fishing.reelIn();
    return true;
  }

  void _startCast() {
    final w = game.flightWorld;
    _castFrom.setFrom(_tip);
    final dist = 1.5 + 4.5 * fishing.power;
    _tmp
      ..setFrom(_fwd)
      ..addScaled(_up, -_fwd.dot(_up));
    if (_tmp.length2 < 1e-9) _tmp.setFrom(_fwd);
    _tmp.normalize();
    _tmp2
      ..setFrom(_pos)
      ..addScaled(_tmp, dist)
      ..normalize();
    _castInWater = w.isWater(_tmp2);
    final surf = w.surfaceRadius(_tmp2);
    _castTo
      ..setFrom(_tmp2)
      ..scale(surf);
    if (_castInWater) {
      final depth = surf - w.floorRadius(_tmp2);
      _castWater = FishCatalog.waterOf(
          surfaceAboveSea: surf - w.seaRadius, depth: depth);
    }
  }

  void _hookFish() {
    final night = camp.nightFactor > 0.5;
    final c = FishCatalog.roll(_castWater,
        night: night,
        power: fishing.power,
        r1: _rand.nextDouble(),
        r2: _rand.nextDouble(),
        r3: _rand.nextDouble());
    fishing
      ..hook(c)
      // El clic que clavó sigue apretado: ya sube la zona.
      ..press();
    camp.campView?.particles.steam(_bobber, _bobber.normalized());
  }

  void _updateFishing(double dt) {
    final view = _view!;
    final first = game.firstPersonAmount > 0.5;
    final hold = _rodInHand && camp.groundedOnFoot && !camp.busy;
    view.rodInHand.visible = hold && !first;
    _placeRodView(first && hold);
    _tip.setFrom(first
        ? view.rodView.globalTransform.transformed3(vm.Vector3(0, -1, 0))
        : view.rodTip.globalTransform.getTranslation());

    if (!hold && fishing.active) fishing.reelIn();
    fishing.tick(dt);
    final ph = fishing.phase;
    if (ph == FishPhase.waiting && _lastPhase == FishPhase.flying) {
      if (!_castInWater) {
        fishing.fail('Cayó en tierra');
      } else {
        camp.campView?.particles.dust(_castTo, _castTo.normalized());
      }
    }
    if (ph == FishPhase.bite && _lastPhase != FishPhase.bite) {
      camp.campView?.particles.steam(_castTo, _castTo.normalized());
    }
    if (ph == FishPhase.won && _lastPhase != FishPhase.won) {
      final c = fishing.fish!;
      camp.receive({c.def.itemId: 1});
      camp.say('¡${c.def.name}! ${c.sizeCm} cm'
          '${c.def.rarity == FishRarity.common ? '' : ' (${c.def.rarity.label})'}');
    }
    if (ph == FishPhase.lost && _lastPhase != FishPhase.lost) {
      final why = fishing.lostReason;
      if (why != null) camp.say(why);
    }
    _lastPhase = fishing.phase;
    // Lejos de la boya: se recoge sola.
    if (fishing.active &&
        ph != FishPhase.charging &&
        _castTo.distanceTo(_pos) > 9) {
      fishing.reelIn();
    }

    // La boya.
    final w = game.flightWorld;
    switch (fishing.phase) {
      case FishPhase.flying:
        final t = (fishing.phaseTime / FishingTuning.flySec).clamp(0.0, 1.0);
        _bobber
          ..setFrom(_castFrom)
          ..scale(1 - t)
          ..addScaled(_castTo, t)
          ..addScaled(_up, math.sin(t * math.pi) * 0.8);
      case FishPhase.waiting || FishPhase.bite || FishPhase.reel:
        final d = _castTo.normalized();
        var y = math.sin(_clock * 2 * math.pi * 1.3) * 0.02;
        if (fishing.nibbling) y -= 0.02;
        if (fishing.phase == FishPhase.bite) y -= 0.05;
        if (fishing.phase == FishPhase.reel) {
          // Tira hacia el jugador mientras se llena la barra.
          y -= 0.03;
          final k = fishing.progress * 0.6;
          _tmp
            ..setFrom(_pos)
            ..normalize()
            ..scale(w.surfaceRadius(d))
            ..scale(k);
          _bobber
            ..setFrom(d)
            ..scale(w.surfaceRadius(d) * (1 - k))
            ..add(_tmp);
          _bobber.addScaled(d, y);
        } else {
          _bobber
            ..setFrom(d)
            ..scale(w.surfaceRadius(d) + y);
        }
      default:
        break;
    }
  }

  void _placeRodView(bool on) {
    final v = _view!.rodView;
    v.visible = on;
    if (!on) return;
    final cam = game.cameraNode.globalTransform;
    final f = vm.Vector3(cam[8], cam[9], cam[10])..normalize();
    final u = vm.Vector3(cam[4], cam[5], cam[6])..normalize();
    final r = f.cross(u)..normalize();
    final lift = fishing.phase == FishPhase.charging
        ? -0.6 * fishing.power
        : (fishing.phase == FishPhase.reel ? 0.25 : 0.0);
    v
      ..position = game.cameraPosition + r * 0.05 - u * 0.03 + f * 0.12
      ..rotation = vm.Quaternion.fromRotation(vm.Matrix3.columns(-r, u, f)) *
          vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), math.pi * 0.72 + lift);
  }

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

  bool _onInteractFirst() {
    final rider = game.localState.rider;
    if (!rider.isDiving || game.localState.mounted) return false;
    _tmp
      ..setFrom(_pos)
      ..addScaled(_up, 0.08)
      ..addScaled(_fwd, 0.1);
    for (final list in _schools.values) {
      for (final s in list) {
        final f = s.grabbable(_tmp, _speed);
        if (f == null) continue;
        s.fish.remove(f);
        final until = camp.worldAge + 300;
        state.kill(f.id, until);
        _dirty = true;
        camp.receive({s.def.itemId: 1});
        camp.say('¡Agarraste ${s.def.name.toLowerCase()}!');
        coop.session?.sendGame({'k': 'f8caza', 'i': f.id, 'h': until});
        return true;
      }
    }
    // Ninguno a mano: si van rápido, avisarlo.
    if (_speed > FishSchool.scareSpeed) camp.say('Despacio, se asustan');
    return false;
  }

  // ── Dibujo ─────────────────────────────────────────────────────────

  final List<PartPose> _fishPose = [PartPose(), PartPose(), PartPose()];
  final Map<AnimalKind, List<PartPose>> _trapPoses = {};
  static final vm.Vector3 _xAxis = vm.Vector3(1, 0, 0),
      _zAxis = vm.Vector3(0, 0, 1);

  void _draw() {
    final view = _view!;
    final land = view.land..begin();
    for (final l in _live.values) {
      final a = l.agent;
      final k = _fadeK(a);
      if (k <= 0.001) continue;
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
      _drawBody(land, l.poses, a.position, a.def, k, l.spawn.shade);
    }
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
    if (fishing.active && fishing.phase != FishPhase.charging) {
      water.ball(_bobber, 0.012, 0xd8403a);
      _tmp
        ..setFrom(_bobber)
        ..addScaled(_bobber.normalized(), 0.012);
      water.ball(_tmp, 0.007, 0xf4f0e6);
      // Línea con curva: cuelga entre la punta y la boya.
      const segs = 10;
      final sag = fishing.phase == FishPhase.reel ? 0.02 : 0.12;
      _tmp2.setFrom(_tip);
      for (var i = 1; i <= segs; i++) {
        final t = i / segs;
        _tmp
          ..setFrom(_tip)
          ..scale(1 - t)
          ..addScaled(_bobber, t)
          ..addScaled(_up, -math.sin(t * math.pi) * sag * _tip.distanceTo(_bobber) * 0.2);
        water.stretch(_tmp2, _tmp, 0.0012, 0xe8e4da);
        _tmp2.setFrom(_tmp);
      }
    }
    water.end();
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

  void _updateHud() {
    final reel = fishing.phase == FishPhase.reel;
    hud
      ..reel = reel
      ..zonePos = fishing.zonePos
      ..zoneSize = fishing.zoneSize
      ..fishPos = fishing.fishPos
      ..progress = fishing.progress
      ..charge = fishing.phase == FishPhase.charging ? fishing.power : -1
      ..breath = breath.full ? -1 : breath.fraction;
    // Efectos (texto solo cuando cambia el minuto).
    final key = [
      for (final a in buffs.active) '${a.kind.index}:${(a.left / 60).ceil()}',
    ].join(',');
    if (key != _mealsKey) {
      _mealsKey = key;
      hud.meals = [
        for (final a in buffs.active)
          '${_effectName(a.kind)} · ${(a.left / 60).ceil()} min',
      ];
    }
    // El aviso de lo que se puede hacer (encima del de la fase 3).
    if (_rodInHand && camp.groundedOnFoot && !camp.busy) {
      camp.prompt.value = switch (fishing.phase) {
        FishPhase.idle || FishPhase.won || FishPhase.lost =>
          'Mantén clic  Cargar el lance',
        FishPhase.charging => 'Suelta para lanzar',
        FishPhase.flying || FishPhase.waiting =>
          'Espera la picada  ·  Clic derecho  Recoger',
        FishPhase.bite => '¡Clic!',
        FishPhase.reel => 'Mantén clic para subir la zona',
      };
    } else if (game.localState.rider.isDiving && _schoolsFade > 0.5) {
      camp.prompt.value =
          _speed > FishSchool.scareSpeed ? 'Nada despacio' : 'E  Agarrar un pez';
    }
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
