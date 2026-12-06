import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../interaction/domain/interact_target.dart';
import '../../world/presentation/world_game.dart';
import '../domain/creature_state_codec.dart';
import '../data/creature_store.dart';
import '../data/creature_world_adapter.dart';
import '../domain/body/creature_body.dart';
import '../domain/codex.dart';
import '../domain/companion.dart';
import '../domain/companion_wheel.dart';
import '../domain/creature_brain.dart';
import '../domain/creature_family.dart';
import '../domain/creature_genome.dart';
import '../domain/creature_lod.dart';
import '../domain/spawn_table.dart';
import '../domain/mount_tuning.dart';
import '../domain/trust.dart';
import 'creature_model.dart';

part 'creature_link.dart';

/// Lo que muestra el HUD de criaturas (abajo al centro, unos segundos).
typedef CreatureHud = ({String line, String? detail});

/// Una criatura viva en la escena: genoma, cuerpo, cerebro y dibujo.
class _Live {
  _Live({
    required this.key,
    required this.genome,
    required this.body,
    required this.brain,
    required this.reduced,
    this.planId,
  });

  /// «id:índice» del grupo (o «compañera»).
  final String key;
  final int? planId;
  final CreatureGenome genome;
  final CreatureBody body;
  final CreatureBrain brain;
  final bool reduced;
  CreatureModel? model;
  final TrustState trust = TrustState();
  double fade = 0;
  bool leaving = false;
  double stepAcc = 0, brainAcc = 0, groundAcc = 0, seenFor = 0;
  late final Float64List shown = Float64List(body.frames.length);

  /// Su lugar en el presupuesto de dibujo (`CreatureLod`).
  final LodCandidate lod = LodCandidate();
  double distance = 0;

  /// En una pelea: el combate la mueve (`combate.md`); sin cerebro.
  CombatDrive? drive;

  /// En la sala, como invitado: la manda el anfitrión (o es la compañera
  /// de otro jugador). Sin cerebro: sigue esta meta.
  _NetTarget? net;

  /// Ventana de calma tras pelear (`criaturas.md` §6): hasta este reloj.
  double calmUntil = 0;
}

/// Criaturas en el mundo (`criaturas.md` §4.8, §5–§8): aparición alrededor
/// del jugador, LOD por frecuencia de simulación, cerebro a 10 Hz, cuerpo
/// procedural a paso fijo, confianza, Códice y la compañera que te sigue.
/// Se engancha al juego como las plumas y las carreras.
class CreatureController {
  CreatureController(this.game, {CreatureStore? store})
    : _store = store ?? CreatureStore() {
    game
      ..onCreatureFrame = _frame
      ..creatureTags = _tags;
  }

  final WorldGame game;
  final CreatureStore _store;

  /// Avisos del HUD (null: nada).
  final ValueNotifier<CreatureHud?> hud = ValueNotifier(null);
  double _hudUntil = 0;

  /// El Códice abierto (tecla J) y su contenido.
  final ValueNotifier<bool> codexOpen = ValueNotifier(false);

  /// Rueda de compañeras (mantener V, §7.4) y quién está afuera (HUD).
  final CompanionWheel wheel = CompanionWheel();
  final ValueNotifier<WheelView?> wheelView = ValueNotifier(null);
  final ValueNotifier<WheelSlot?> outNow = ValueNotifier(null);
  Codex codex = Codex();
  CompanionParty party = CompanionParty();
  final Set<String> _tamed = {};

  WildPopulation? _population;
  FlightCreatureWorld? _world;
  int? _seed;
  final Map<String, _Live> _live = {};
  _Live? _companion;
  final List<LodCandidate> _lodItems = [];
  double _clock = 0, _popAcc = 1e9;
  bool _bondHeld = false;

  // ── Enganches del combate y de la sala (`combate.md`, `creature_link`) ──

  /// Una territorial empezó a advertir al jugador (abre zona, §2).
  void Function(String key)? onWarn;

  /// Marcas extra sobre la imagen (la línea de tiempo desde fuera).
  List<NameTag> Function()? extraTags;

  /// Invitado en una sala: las salvajes las manda el anfitrión.
  bool mirrorWilds = false;
  final Map<int, _Live> _remoteCompanions = {};

  /// Montado en la compañera (tierra o agua, §7.3).
  bool _riding = false;
  bool get riding => _riding;
  double _bondTime = 0;

  /// Niveles de LOD (§4.8): distancias a la cámara.
  static const lodA = 45.0, lodB = 150.0, lodC = 400.0;
  static const fadeTime = 0.5;

  /// Cuántas criaturas hay y en qué nivel (para la medición).
  ({int a, int b, int c}) get lodCounts {
    var a = 0, b = 0, c = 0;
    final cam = game.cameraPosition;
    for (final l in _live.values) {
      final d = l.body.center.distanceTo(cam);
      if (d < lodA) {
        a++;
      } else if (d < lodB) {
        b++;
      } else {
        c++;
      }
    }
    return (a: a, b: b, c: c);
  }

  void dispose() {
    _saveNow();
    for (final l in _live.values) {
      l.model?.dispose();
    }
    _live.clear();
    _companion?.model?.dispose();
    game
      ..onCreatureFrame = null
      ..creatureTags = null;
  }

  // ── Teclas ──────────────────────────────────────────────────────────

  /// J: abre o cierra el Códice.
  void toggleCodex() => codexOpen.value = !codexOpen.value;

  /// H (mantener): extiende la mano para vincularse (§6.3).
  void setBondHeld(bool held) {
    _bondHeld = held;
    if (!held) _bondTime = 0;
  }

  // ── Rueda de compañeras (§7.4) ──────────────────────────────────────

  /// V bajó: un toque saca o guarda; mantenida abre la rueda.
  void pressCompanionKey() => wheel.press();

  /// V se soltó: sale la apuntada (o lo de siempre si fue un toque).
  void releaseCompanionKey() {
    final r = wheel.release();
    wheelView.value = null;
    switch (r) {
      case WheelTap():
        toggleCompanion();
      case WheelPick(:final slot):
        _choose(slot);
      case WheelCancel():
        break;
    }
  }

  /// Ratón con la rueda abierta: apunta (true: la cámara no gira).
  bool wheelAim(double dx, double dy) => wheel.aim(dx, dy);

  /// 1–5 con la rueda abierta.
  bool wheelNumber(int n) => wheel.pickNumber(n);

  void _wheelFrame(double dt) {
    // Sin el «soltar» (otra ventana al frente): se cierra sin elegir.
    if (wheel.held &&
        !HardwareKeyboard.instance.isLogicalKeyPressed(
          LogicalKeyboardKey.keyV,
        )) {
      wheel.cancel();
    }
    wheel.step(dt, _wheelSlots);
    wheelView.value = wheel.open ? wheel.view : null;
    final out = _outSlot();
    if (outNow.value != out) outNow.value = out;
  }

  /// El ave arriba y luego el grupo, en orden (§7.4).
  List<WheelSlot> _wheelSlots() {
    final here = _terrainAt(game.localState.rider.position);
    final out = party.outIndex;
    return [
      WheelSlot(
        kind: WheelSlotKind.bird,
        name: 'Tu ave',
        color: _birdColor(),
        out: out == null,
        rideable: true,
      ),
      for (var i = 0; i < party.party.length; i++)
        WheelSlot(
          kind: WheelSlotKind.companion,
          index: i,
          name: party.party[i].name,
          color: party.party[i].species.palette.base,
          available: CompanionParty.canBeAt(party.party[i].species, here),
          out: out == i,
          rideable:
              party.party[i].species.rideable &&
              party.party[i].species.mount != MountKind.air,
        ),
    ];
  }

  /// Quién está afuera, para la esquina del HUD (null: el inicio).
  WheelSlot? _outSlot() {
    final c = _companion;
    final i = party.outIndex;
    if (c == null || c.leaving || i == null || i >= party.party.length) {
      return WheelSlot(
        kind: WheelSlotKind.bird,
        name: 'Tu ave',
        color: _birdColor(),
        out: true,
        rideable: game.birdBusy,
      );
    }
    final p = party.party[i];
    return WheelSlot(
      kind: WheelSlotKind.companion,
      index: i,
      name: p.name,
      color: p.species.palette.base,
      out: true,
      rideable: _riding,
    );
  }

  /// El lomo del ave como 0xRRGGBB (icono de la rueda).
  int _birdColor() {
    final c = game.localState.bird.genome.palette.back;
    int ch(double v) => (v.clamp(0.0, 1.0) * 255).round();
    return ch(c.x) << 16 | ch(c.y) << 8 | ch(c.z);
  }

  /// Saca lo elegido en la rueda.
  void _choose(WheelSlot slot) {
    if (slot.kind == WheelSlotKind.bird) {
      if (_riding) _dismount();
      final cur = _companion;
      if (cur != null && !cur.leaving) {
        cur.leaving = true;
        party.outIndex = null;
      }
      // Lejos, la llama (la E sin objetivo); cerca ya está ahí y la E la
      // montaría, así que no.
      final bird = game.localState.bird.body.position;
      if (bird.distanceTo(game.localState.rider.position) > 8) {
        game.interact();
      }
      _say('Va tu ave', detail: 'E la monta');
      return;
    }
    final i = slot.index;
    if (i < 0 || i >= party.party.length) return;
    if (party.outIndex == i && _companion != null && !_companion!.leaving) {
      return; // ya está afuera
    }
    final c = party.party[i];
    final here = _terrainAt(game.localState.rider.position);
    if (_riding) {
      final kind = c.species.mount;
      if (kind != MountKind.none &&
          kind != MountKind.air &&
          CompanionParty.canBeAt(c.species, here)) {
        _mountInstead(i);
        return;
      }
      _dismount();
    }
    _retireCompanion();
    if (!party.choose(i, here)) {
      party.outIndex = null;
      _say(
        '${c.species.name} no puede estar aquí',
        detail: c.species.aquatic ? 'Sácala en el agua' : 'Sácala en tierra',
      );
      return;
    }
    _spawnCompanion(c);
  }

  /// V: saca o guarda la compañera (§7.1).
  void toggleCompanion() {
    if (_riding) {
      _swapMount();
      return;
    }
    if (_companion != null) {
      _companion!.leaving = true;
      party.outIndex = null;
      _say('${_companion!.genome.species.name} descansa');
      return;
    }
    final c = party.toggle();
    if (c == null) {
      _say(
        'Todavía no tienes compañeras',
        detail: 'Acércate con calma a una criatura',
      );
      return;
    }
    _spawnCompanion(c);
  }

  /// E cerca de la compañera montable: sube; montado, baja. Devuelve false
  /// si no hizo nada (entonces E es del ave).
  bool tryMount() {
    if (_riding) {
      _dismount();
      return true;
    }
    final c = _companion;
    if (c == null || c.leaving || !c.genome.species.rideable) return false;
    if (c.genome.species.mount == MountKind.air || game.birdBusy) return false;
    final me = game.localState.rider.position;
    if (c.body.center.distanceTo(me) > _mountReach(c)) return false;
    _mount(c);
    return true;
  }

  static double _mountReach(_Live c) => 1.2 + 1.6 * c.genome.size;

  /// La compañera montable como objetivo único de la E (`recursos.md`
  /// §5.1): se monta solo si es el objetivo.
  Iterable<InteractOffer> interactOffers() sync* {
    final c = _companion;
    if (_riding || c == null || c.leaving || !c.genome.species.rideable) {
      return;
    }
    if (c.genome.species.mount == MountKind.air || game.birdBusy) return;
    final r = 0.5 * c.genome.size;
    yield InteractOffer(
      key: 'compañera',
      point: c.body.center.clone(),
      radius: r,
      reach: _mountReach(c) - r,
      label: 'E  Montar',
      name: c.genome.species.name,
      act: tryMount,
    );
  }

  void _mount(_Live c) {
    final tuning = MountTuning.forGenome(c.genome);
    if (tuning == null) return;
    game.setCreatureMount(tuning);
    _riding = true;
    c.body.accelScale = 6;
    c.brain.state = BrainState.follow;
    _say(
      'Vas en ${c.genome.species.name}',
      detail: 'E baja · V cambia de montura',
    );
  }

  void _dismount() {
    game.setCreatureMount(null);
    game.creatureBob = 0;
    _riding = false;
    _companion?.body.accelScale = 1;
    _say('Bajaste');
  }

  /// Cambia de montura sin bajarse (§7.4): guarda la actual y saca la
  /// siguiente montable del grupo que pueda estar aquí, debajo del jugador.
  void _swapMount() {
    final cur = _companion;
    final here = _terrainAt(game.localState.rider.position);
    final n = party.party.length;
    final start = party.outIndex ?? 0;
    for (var k = 1; k <= n; k++) {
      final i = (start + k) % n;
      final c = party.party[i];
      final kind = c.species.mount;
      if (kind == MountKind.none || kind == MountKind.air) continue;
      if (identical(c.genome, cur?.genome)) continue;
      if (!CompanionParty.canBeAt(c.species, here)) continue;
      _mountInstead(i);
      return;
    }
    _say('No hay otra montura que pueda ir aquí');
  }

  /// Montado: guarda la actual y monta la [i] del grupo, debajo del
  /// jugador (§7.4).
  void _mountInstead(int i) {
    final c = party.party[i];
    _retireCompanion();
    party.outIndex = i;
    final me = game.localState.rider.position;
    final spot = _world!.groundPoint(me);
    final g = _world!.localGround(spot);
    final pos = c.species.aquatic
        ? spot + g.normal * (g.waterHeight * 0.5)
        : spot;
    _companion = _makeLive('compañera', c.genome, pos, reduced: false)
      ..fade = 0.6;
    _mount(_companion!);
  }

  /// La compañera de ahora se va desvaneciendo (nada se quita de golpe)
  /// mientras otra ocupa su lugar: pasa a la lista de las que se van.
  void _retireCompanion() {
    final cur = _companion;
    _companion = null;
    if (cur == null) return;
    cur.leaving = true;
    _live['compañera-se-va-${_clock.toStringAsFixed(3)}'] = cur;
  }

  Terrain _terrainAt(vm.Vector3 p) {
    final g = _world!.localGround(p);
    return g.waterHeight <= 0
        ? Terrain.dry
        : (g.waterHeight < 1 ? Terrain.shallowWater : Terrain.deepWater);
  }

  /// Da comida a la salvaje más cercana (§6.1): en la mano a < 2 u o
  /// lanzada a < 8 u. Para que el inventario de la fase 3 la llame al usar
  /// una baya, una fruta o un pez. Devuelve si alguna la comió.
  bool offerFood(Food food) {
    final me = game.localState.rider.position;
    _Live? best;
    var bd = 8.0;
    for (final l in _live.values) {
      if (l.leaving) continue;
      final d = l.body.center.distanceTo(me);
      if (d < bd) {
        bd = d;
        best = l;
      }
    }
    if (best == null) return false;
    final s = best.genome.species;
    final gain = TrustRules.feed(
      best.trust,
      food,
      s.favorite,
      calmWindow: best.brain.state == BrainState.calm,
    );
    if (gain <= 0) return false;
    best.brain.state = BrainState.graze;
    best.body
      ..gesture = BodyGesture.eat
      ..lookTarget = me;
    final fav = food == s.favorite;
    if (codex.markKnown(s.number, sawEating: fav) || fav) _saveNow();
    _say(
      fav ? '¡A ${s.name} le encanta!' : '${s.name} lo come',
      detail: 'Confianza ${best.trust.value.round()}',
    );
    return true;
  }

  /// X: silbido, la compañera viene corriendo (§7.2).
  void whistle() {
    final c = _companion;
    if (c == null) return;
    final me = game.localState.rider.position;
    if (c.body.center.distanceTo(me) > 150) {
      c.body.teleport(_groundNear(me, 2));
      c.fade = 0;
    }
    c.brain.state = BrainState.follow;
    _say('¡Fiu!');
  }

  // ── Cuadro ──────────────────────────────────────────────────────────

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (_seed != seed) _load(seed);
    _clock += dt;
    if (hud.value != null && _clock > _hudUntil) hud.value = null;
    _wheelFrame(dt);

    final me = game.localState.rider.position;
    final cam = game.cameraPosition;
    final night = _nightness(game.hour.value);
    final phase = night > 0.75
        ? DayPhase.night
        : (night > 0.25 ? DayPhase.dusk : DayPhase.day);

    // Población: se recalcula cada 2 s (no cada cuadro).
    _popAcc += dt;
    if (_popAcc > 2) {
      _popAcc = 0;
      if (mirrorWilds) {
        _dropStaleNet();
      } else {
        _updatePopulation(me, phase);
      }
    }

    final sighting = _sighting();
    _selectDrawn(cam);
    for (final l in _live.values) {
      _tickLive(l, dt, cam, me, sighting, night);
    }
    final comp = _companion;
    if (comp != null) _tickLive(comp, dt, cam, me, sighting, night);
    for (final r in _remoteCompanions.values) {
      _tickLive(r, dt, cam, me, sighting, night);
    }
    _remoteCompanions.removeWhere((_, l) {
      if (l.leaving && l.fade <= 0) {
        l.model?.dispose();
        return true;
      }
      return false;
    });
    _live.removeWhere((_, l) {
      if (l.leaving && l.fade <= 0) {
        l.model?.dispose();
        return true;
      }
      return false;
    });
    if (_riding && (_companion == null || _companion!.leaving)) _dismount();
    if (_companion != null && _companion!.leaving && _companion!.fade <= 0) {
      _companion!.model?.dispose();
      _companion = null;
    }
    _tickBond(dt, me);
  }

  /// Presupuesto de dibujo (§10): ≤ 30 draws, sombra solo cerca.
  void _selectDrawn(vm.Vector3 cam) {
    _lodItems.clear();
    void add(_Live l, bool priority) {
      l.distance = l.body.center.distanceTo(cam);
      final c = l.lod
        ..distance = l.distance
        ..priority = priority
        ..cost = l.model?.drawCost ?? (l.genome.palette.glow != null ? 2 : 1)
        ..shownNow = l.model != null && l.fade > 0;
      if (l.leaving) {
        // Se está yendo: cuenta si todavía se ve, pero no vuelve.
        c.priority = false;
        c.distance = double.infinity;
      }
      _lodItems.add(c);
    }

    for (final l in _live.values) {
      add(l, l.drive != null);
    }
    for (final l in _remoteCompanions.values) {
      add(l, false);
    }
    final comp = _companion;
    if (comp != null) add(comp, true);
    CreatureLod.select(_lodItems);
  }

  void _load(int seed) {
    for (final l in _live.values) {
      l.model?.dispose();
    }
    _live.clear();
    _seed = seed;
    _world = FlightCreatureWorld(game.flightWorld);
    _population = WildPopulation(SpawnTable(seed));
    final (c, p, t) = _store.load(seed);
    codex = c;
    party = p..outIndex = null;
    _tamed
      ..clear()
      ..addAll(t);
  }

  void _saveNow() {
    final s = _seed;
    if (s != null) _store.save(s, codex, party, _tamed);
  }

  void _updatePopulation(vm.Vector3 me, DayPhase phase) {
    final pop = _population!, world = _world!;
    final (added, leaving) = pop.update(
      [me],
      game.worldTime,
      phase,
      world.habitatAt,
      cultureAt: world.cultureAt,
    );
    for (final id in leaving) {
      for (final l in _live.values) {
        if (l.planId == id && l.drive == null) l.leaving = true;
      }
    }
    final cam = game.cameraPosition;
    for (final plan in added) {
      final n = plan.species.plan == BodyPlan.fish
          ? math.min(plan.groupSize, 8)
          : math.min(plan.groupSize, 3);
      for (var i = 0; i < n; i++) {
        final key = '${plan.id}:$i';
        if (_tamed.contains(key) || _live.containsKey(key)) continue;
        final genome = CreatureGenome(plan.species, plan.seed + i * 7919);
        final spot = _spawnSpot(plan, i, genome);
        if (spot == null) continue;
        final far = spot.distanceTo(cam) > lodB;
        _live[key] = _makeLive(
          key,
          genome,
          spot,
          reduced: far,
          planId: plan.id,
        );
      }
    }
  }

  vm.Vector3? _spawnSpot(SpawnPlan plan, int i, CreatureGenome g) {
    final world = _world!;
    final r = math.Random(plan.seed + i);
    final base = world.groundPoint(plan.position);
    final up = base.normalized();
    var t = up.cross(vm.Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(vm.Vector3(1, 0, 0));
    t.normalize();
    final b = up.cross(t)..normalize();
    final spread = 1.5 + g.size * 2;
    final p =
        base +
        t * ((r.nextDouble() * 2 - 1) * spread) +
        b * ((r.nextDouble() * 2 - 1) * spread);
    final ground = world.groundPoint(p);
    final lg = world.localGround(ground);
    final aquatic = g.species.aquatic;
    if (aquatic != (lg.waterHeight > 0) &&
        g.species.mount != MountKind.amphibious) {
      return null;
    }
    if (aquatic) {
      return ground + lg.normal * (lg.waterHeight * 0.5);
    }
    // Nunca frente a la cara del jugador (§5.1).
    if (ground.distanceTo(game.localState.rider.position) < 30) return null;
    return ground;
  }

  _Live _makeLive(
    String key,
    CreatureGenome genome,
    vm.Vector3 spot, {
    required bool reduced,
    int? planId,
  }) {
    final world = _world!;
    final ground = world.localGround(spot);
    final up = ground.normal;
    var heading = up.cross(vm.Vector3(0, 1, 0));
    if (heading.length2 < 1e-6) heading = up.cross(vm.Vector3(1, 0, 0));
    final body = CreatureBody(
      genome,
      position: spot,
      heading: heading,
      ground: ground,
      reduced: reduced,
    )..footQuery = world.groundPoint;
    final brain = CreatureBrain(
      temperament: genome.temperament,
      active: genome.species.active,
      home: spot.clone(),
      size: genome.size,
      seed: genome.seed,
      up: spot.normalized(),
    );
    final live = _Live(
      key: key,
      genome: genome,
      body: body,
      brain: brain,
      reduced: reduced,
      planId: planId,
    );
    // Cada una piensa y mira el suelo en un cuadro distinto (sin picos).
    final phase = (genome.seed & 1023) / 1024;
    live
      ..brainAcc = phase * 0.1
      ..groundAcc = phase * 0.1;
    final glow = genome.palette.glow ?? genome.palette.marks;
    CreatureMeshData.buildAsync(
      genome.species.number,
      genome.seed,
      reduced,
    ).then((data) {
      if (live.leaving && live.fade <= 0) return;
      final model = CreatureModel(
        data,
        glowColor: vm.Vector3(
          ((glow >> 16) & 255) / 255,
          ((glow >> 8) & 255) / 255,
          (glow & 255) / 255,
        ),
      );
      live.model = model;
      game.scene.add(model.root);
    });
    return live;
  }

  PlayerSighting _sighting() {
    final s = game.localState;
    final a = s.active;
    final speed = a.speed.abs();
    final PlayerMotion motion;
    if (s.mounted && !a.isGrounded) {
      final alt = a.position.length - game.flightWorld.surfaceRadius(a.up);
      motion = alt < 20 ? PlayerMotion.flyingLow : PlayerMotion.still;
    } else if (!a.isGrounded) {
      motion = PlayerMotion.running; // saltando o cayendo: brusco
    } else if (speed < 0.3) {
      motion = PlayerMotion.still;
    } else if (speed < 1.6) {
      // Aún no hay agacharse: caminar despacio cuenta como «con calma».
      motion = PlayerMotion.crouched;
    } else if (speed < 3.5) {
      motion = PlayerMotion.walking;
    } else {
      motion = PlayerMotion.running;
    }
    return PlayerSighting(position: s.rider.position.clone(), motion: motion);
  }

  void _tickLive(
    _Live l,
    double dt,
    vm.Vector3 cam,
    vm.Vector3 me,
    PlayerSighting sighting,
    double night,
  ) {
    final world = _world!;
    final center = l.body.center;
    final dist = l.distance;
    final isCompanion = identical(l, _companion);
    final hz = l.lod.hz;

    // Fundido de aparición, salida y presupuesto (§4.8): nada aparece ni
    // se va de golpe.
    final target = l.leaving || l.model == null || !l.lod.draw ? 0.0 : 1.0;
    l.fade = (l.fade + (target > l.fade ? dt : -dt) / fadeTime).clamp(0.0, 1.0);

    // Suelo local a 10 Hz (§4.7); congelada, cada 2 s.
    l.groundAcc += dt;
    if (l.groundAcc >= (hz > 0 ? 0.1 : 2.0)) {
      l.groundAcc = 0;
      final g = world.localGround(center);
      l.body.ground.point.setFrom(g.point);
      l.body.ground.normal.setFrom(g.normal);
      l.body.ground.waterHeight = g.waterHeight;
      // Quieta, sus patas no dan pasos: que sigan pegadas al suelo real.
      if (l.distance < lodA && l.body.speed < 0.2) l.body.settleFeet();
    }

    // Cerebro a 10 Hz (lejos, a 1 Hz).
    final brainHz = isCompanion ? 10.0 : CreatureLod.brainHz(dist);
    l.brainAcc += dt;
    if (l.drive != null) {
      _applyDrive(l);
    } else if (l.net != null) {
      _applyNet(l);
    } else if (l.brainAcc >= 1 / brainHz) {
      final bdt = l.brainAcc;
      l.brainAcc = 0;
      if (isCompanion) {
        _companionBrain(l, me);
      } else {
        final ctx = _trustContext(l, sighting, me);
        final reaction = TrustRules.tick(
          l.trust,
          l.genome.temperament,
          ctx,
          bdt,
        );
        if (reaction == TrustReaction.flee) l.brain.state = BrainState.flee;
        final wasWarn = l.brain.state == BrainState.warn;
        l.brain.decide(
          bdt,
          center,
          l.body.forward,
          [sighting],
          nightness: night,
          calmWindow: _clock < l.calmUntil,
        );
        if (!wasWarn && l.brain.state == BrainState.warn) onWarn?.call(l.key);
        l.body.desiredVelocity.setFrom(l.brain.desiredVelocity);
        l.body.lookTarget = l.brain.lookAt;
        l.body.gesture = switch (l.brain.state) {
          BrainState.sleep => BodyGesture.sleep,
          BrainState.warn => BodyGesture.stand,
          _ => l.brain.eating ? BodyGesture.eat : BodyGesture.stand,
        };
        _codexTick(l, cam, me, bdt);
      }
    }

    // Montada: sigue al jinete en cada cuadro (no a 10 Hz).
    if (isCompanion && _riding && l.drive == null) _carry(l);

    // Cuerpo a paso fijo: 60 Hz cerca, 30 y 15 Hz más lejos; fuera de lo
    // que se dibuja, quieto (§4.8 y §10).
    final model = l.model;
    var alpha = 1.0;
    if (hz <= 0) {
      l.stepAcc = 0; // quieta; si aún se desvanece, se posa igual
    } else {
      final step = 1 / hz;
      l.stepAcc += dt;
      var steps = 0;
      while (l.stepAcc >= step && steps < 4) {
        l.body.step(step);
        l.stepAcc -= step;
        steps++;
      }
      if (l.stepAcc > step) l.stepAcc = 0; // nunca la espiral de la muerte
      alpha = l.stepAcc / step;
    }

    if (model != null) {
      final visible = l.fade > 0;
      model.root.visible = visible;
      if (visible) {
        model.castShadow = l.lod.shadow;
        l.body.interpolatedFrames(alpha, l.shown);
        final ease = l.fade * l.fade * (3 - 2 * l.fade);
        model.pose(l.shown, ease, center);
      }
    }
  }

  TrustContext _trustContext(_Live l, PlayerSighting s, vm.Vector3 me) {
    final to = me - l.body.center;
    final d = to.length;
    final behind =
        d > 0.01 &&
        (to / d).dot(l.body.forward) < math.cos(CreatureBrain.viewAngle / 2);
    return TrustContext(
      distance: d,
      crouched:
          s.motion == PlayerMotion.crouched || s.motion == PlayerMotion.still,
      behind: behind,
      abrupt:
          s.motion == PlayerMotion.running ||
          s.motion == PlayerMotion.flyingLow,
      asleep: l.brain.state == BrainState.sleep,
    );
  }

  void _codexTick(_Live l, vm.Vector3 cam, vm.Vector3 me, double dt) {
    final n = l.genome.species.number;
    final d = l.body.center.distanceTo(cam);
    final toC = (l.body.center - cam)..normalize();
    final inFront = toC.dot(game.cameraHeading) > 0.3;
    if (d < Codex.seenRadius && inFront) {
      l.seenFor += dt;
      if (l.seenFor >= 1 &&
          codex.markSeen(
            n,
            at: [l.body.center.x, l.body.center.y, l.body.center.z],
            rare: l.genome.rare,
          )) {
        _say('Códice: viste ${l.genome.species.name}', detail: '#${_num(n)}');
        _saveNow();
      }
    }
    if (l.body.center.distanceTo(me) < Codex.knownRadius &&
        codex.markKnown(n, sawEating: l.brain.eating)) {
      _say(
        'Códice: conoces ${l.genome.species.name}',
        detail: 'Acércate con calma para ganar su confianza',
      );
      _saveNow();
    }
  }

  /// La más cercana con confianza completa, a < 3 u, recibe la mano (§6.3).
  void _tickBond(double dt, vm.Vector3 me) {
    if (!_bondHeld) return;
    _Live? best;
    var bd = 3.0;
    for (final l in _live.values) {
      if (l.leaving || !l.trust.ready) continue;
      final d = l.body.center.distanceTo(me);
      if (d < bd) {
        bd = d;
        best = l;
      }
    }
    if (best == null) {
      _bondTime = 0;
      return;
    }
    // La criatura se acerca y baja la cabeza hacia la mano.
    best.body
      ..lookTarget = me
      ..gesture = BodyGesture.eat;
    best.brain.state = BrainState.calm;
    _bondTime += dt;
    if (_bondTime < 1.5) return;
    _bondTime = 0;
    _bondHeld = false;
    final s = best.genome.species;
    final milestone = codex.markBonded(s.number);
    party.add(Companion(genome: best.genome, name: s.name));
    _tamed.add(best.key);
    best.leaving = true;
    _saveNow();
    _say(
      '${s.name} es tu compañera',
      detail: milestone != null
          ? '¡$milestone especies vinculadas en el Códice!'
          : 'V la saca o la guarda · X la llama',
    );
  }

  void _spawnCompanion(Companion c) {
    final me = game.localState.rider.position;
    final spot = _groundNear(me, 2);
    final g = _world!.localGround(spot);
    final here = g.waterHeight <= 0
        ? Terrain.dry
        : (g.waterHeight < 1 ? Terrain.shallowWater : Terrain.deepWater);
    if (!CompanionParty.canBeAt(c.species, here)) {
      party.outIndex = null;
      _say(
        '${c.species.name} no puede estar aquí',
        detail: c.species.aquatic ? 'Sácala en el agua' : 'Sácala en tierra',
      );
      return;
    }
    final pos = c.species.aquatic
        ? spot + g.normal * (g.waterHeight * 0.5)
        : spot;
    _companion = _makeLive('compañera', c.genome, pos, reduced: false);
    _companion!.brain.state = BrainState.follow;
    _say('${c.name} sale', detail: 'Te sigue · X la llama');
  }

  /// La compañera va a un punto detrás y al costado del jugador (§7.2).
  void _companionBrain(_Live l, vm.Vector3 me) {
    final b = l.body;
    if (_riding) {
      _carry(l);
      return;
    }
    final up = me.normalized();
    final a = game.localState.active;
    final back = -a.forward + up * -a.forward.dot(up);
    if (back.length2 < 1e-6) back.setValues(0, 0, -1);
    back.normalize();
    final side = up.cross(back)..normalize();
    final dist = l.genome.size * 1.2 + 1.5;
    final goal = me + back * dist + side * (dist * 0.5);
    final to = goal - b.center;
    to.sub(up * to.dot(up));
    final d = to.length;
    if (b.center.distanceTo(me) > 150) {
      b.teleport(_groundNear(me, 2));
      l.fade = 0;
      return;
    }
    final run = l.brain.state == BrainState.follow && d > 6;
    final speed = d < 0.4
        ? 0.0
        : (run ? l.brain.runSpeed : l.brain.walkSpeed * math.min(2, d / 2));
    b.desiredVelocity.setFrom(d > 1e-6 ? to / d * speed : vm.Vector3.zero());
    b.lookTarget = d < 3 ? me : null;
    b.gesture = BodyGesture.stand;
  }

  /// Montada: el cuerpo va debajo del jinete (§7.3). La física manda al
  /// jinete; el cuerpo procedural lo sigue con su propio andar.
  void _carry(_Live l) {
    final b = l.body;
    final a = game.localState.rider;
    final up = a.position.normalized();
    final seat = MountTuning.saddleHeight(l.genome);
    final target = a.position - up * seat;
    // La columna se mide desde la cabeza: el lomo va un poco atrás.
    final fwd = a.forward - up * a.forward.dot(up);
    if (fwd.length2 > 1e-8) fwd.normalize();
    final want = b.center.clone();
    final err = target - want;
    if (!l.genome.species.aquatic) err.sub(up * err.dot(up));
    if (err.length > 3) {
      b.teleport(target);
      return;
    }
    final v = a.velocity.clone();
    if (!l.genome.species.aquatic) v.sub(up * v.dot(up));
    b.desiredVelocity.setFrom(v + err * 6);
    b.lookTarget = b.headPosition + fwd * 5;
    b.gesture = BodyGesture.stand;
    // El jinete siente la montura: sube y baja con sus pasos.
    game.creatureBob = b.riderBob;
  }

  vm.Vector3 _groundNear(vm.Vector3 me, double off) {
    final up = me.normalized();
    var t = up.cross(vm.Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(vm.Vector3(1, 0, 0));
    t.normalize();
    return _world!.groundPoint(me + t * off);
  }

  // ── HUD ─────────────────────────────────────────────────────────────

  /// Círculo de confianza (§6.1): sobre las cercanas mientras vas con
  /// calma, con «Mantén H» al llegar a 100.
  List<NameTag> _tags() {
    final me = game.localState.rider.position;
    final out = <NameTag>[...?extraTags?.call()];
    // «E Montar» ya no flota sobre la compañera: va en el aviso del
    // objetivo único, bajo la mira (`recursos.md` §5.1).
    for (final l in _live.values) {
      if (l.leaving || l.fade < 0.5) continue;
      final d = l.body.center.distanceTo(me);
      if (d > TrustRules.showRadius || l.trust.value <= 0) continue;
      final up = l.body.center.normalized();
      final label = l.trust.ready ? '♥ Mantén H' : '♡ ${l.trust.value.round()}';
      out.add((
        at: l.body.headPosition + up * (l.genome.size * 0.6 + 0.2),
        name: label,
        far: d,
      ));
    }
    return out;
  }

  void _say(String line, {String? detail}) {
    hud.value = (line: line, detail: detail);
    _hudUntil = _clock + 3.5;
  }

  static String _num(int n) => n.toString().padLeft(3, '0');

  /// 0 de día, 1 de noche (con el crepúsculo en el medio).
  static double _nightness(double hour) {
    // Sale el sol ~6, se pone ~19.
    if (hour >= 7 && hour <= 18) return 0;
    if (hour >= 20 || hour <= 5) return 1;
    if (hour < 7) return (7 - hour) / 2;
    return (hour - 18) / 2;
  }
}
