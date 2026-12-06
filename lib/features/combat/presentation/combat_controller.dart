import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../creatures/domain/body/creature_body.dart';
import '../../creatures/domain/companion.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/creature_genome.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../villages/domain/duel.dart';
import '../../world/presentation/world_game.dart';
import '../domain/battle_clock.dart';
import '../domain/combat_items.dart';
import '../domain/combat_net.dart';
import '../domain/combatant.dart';
import '../domain/elements.dart';
import '../domain/fight_zone.dart';
import '../domain/night_stalker.dart';
import '../domain/phase_battle.dart';
import '../domain/techniques.dart';
import '../domain/wild_strike.dart';
import 'combat_hud.dart';
import 'fight_zone_view.dart';

/// Una pelea abierta en esta PC (en el anfitrión con su reloj).
class _Fight {
  _Fight(this.zone, this.battle, this.wildKeys, {this.clock, this.onEnd});
  final FightZone zone;
  PhaseBattle battle;
  final BattleClock? clock;

  /// Combatiente salvaje → criatura (la clave es la misma, salvo duelos).
  final Map<String, String> wildKeys;

  /// Eventos que el anfitrión todavía no mandó.
  final List<BattleEvent> unsent = [];
  double sentAt = -1;

  /// Segundos de turno (los manda el anfitrión).
  double turnLeft = BattleClock.turnLimit;

  /// Embestidas en curso: criatura → (blanco, hasta).
  final Map<String, (String, double)> lunges = {};

  /// Duelo (`aldeas_y_liga.md` §8): avisa al terminar.
  final void Function(bool won, Set<String> inside)? onEnd;
  bool finished = false;
  final Set<String> everInside = {};
}

/// Una marca al jugador local (técnica de una salvaje, §7.1).
class _MyThreat {
  _MyThreat(this.zoneId, this.at, this.left, this.element);
  final int zoneId;
  final vm.Vector3 at;
  double left;
  final CreatureElement element;
}

/// Conecta el combate al juego (`combate.md`): abrir zonas, la regla por
/// fases con su reloj, mover los cuerpos, efectos, HUD, teclas, nocturnas
/// y la sala (fases 6 y 7). Se engancha al cuadro de las criaturas.
class CombatController implements DuelHost {
  CombatController(this.game, this.coop, this.creatures, this.camp) {
    final previous = game.onCreatureFrame;
    game.onCreatureFrame = (dt) {
      previous?.call(dt);
      _frame(dt);
    };
    final prevGame = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) prevGame?.call(from, data);
    };
    creatures
      ..onWarn = _onWarn
      ..extraTags = _tags
      ..noFights = _peaceful;
    game.scene.add(view.root);
  }

  final WorldGame game;
  final CoopController coop;
  final CreatureController creatures;
  final CampController camp;

  final FightZoneView view = FightZoneView();
  final FightZones zones = FightZones();
  final Map<int, _Fight> _fights = {};

  /// El HUD de la pelea (null fuera de una).
  final ValueNotifier<CombatView?> hud = ValueNotifier(null);

  double _clock = 0, _hudAcc = 0, _netAcc = 0, _farAcc = 0;
  final List<String> _log = [];

  /// Aturdido tras un golpe (§7.1): no manda ni esquiva.
  double _stun = 0;

  /// Esquiva montado (la ventana de la esquiva a pie, §7.1).
  double _mountDodge = 0;

  final List<_MyThreat> _threats = [];
  final Map<String, NightStalker> _stalkers = {};

  /// Tajos en curso (territoriales y nocturnas con compañera, §2.1), con
  /// la meta que se reusa cada cuadro.
  final Map<String, (WildStrike, CombatDrive)> _strikes = {};

  /// `--medir`: sin peleas (§2), para medir siempre lo mismo.
  static bool get _peaceful => WorldGame.autopilot;

  /// Aguante de las compañeras fuera de pelea (por semilla), §6.4.
  final Map<int, double> _hp = {};

  /// Invitado: ya pidió entrar a esta zona (espera al anfitrión).
  int? _askedJoin;

  bool get stunned => _stun > 0;

  String get _me => '${coop.session?.localId ?? 0}';
  bool get _host => coop.session == null || coop.session!.isHost;
  vm.Vector3 get _myPos => game.localState.rider.position;

  /// La pelea donde estoy dentro (null si ninguna).
  _Fight? get _mine {
    for (final f in _fights.values) {
      if (f.battle.party.containsKey(_me) && !f.finished) return f;
    }
    return null;
  }

  /// En una pelea y con el turno (1–6 e Intro son de la pelea).
  bool get myTurn {
    final f = _mine;
    return f != null && f.battle.pending.contains(_me) && _stun <= 0;
  }

  void dispose() {
    for (final f in _fights.values) {
      _release(f);
    }
    game.scene.remove(view.root);
  }

  // ── Teclas (las llama la página) ──────────────────────────────────────

  /// 1–6 en tu turno: técnicas, defender y cambiar. Devuelve si la usó.
  bool key(int index) {
    final f = _mine;
    if (f == null || !myTurn) return false;
    final c = f.battle.party[_me]!;
    if (index < 4) {
      if (index >= c.loadout.length) return true;
      _send(f, UseTechnique(index, _aimedFighter(f)));
    } else if (index == 4) {
      _send(f, const Defend());
    } else if (index == 5) {
      final next = creatures.switchCompanion();
      if (next == null) {
        creatures.say('No hay otra compañera que pueda estar aquí');
        return true;
      }
      _send(f, SwitchCreature(_combatantOf(next)));
    } else {
      return false;
    }
    return true;
  }

  /// Intro: terminar turno.
  bool endTurn() {
    final f = _mine;
    if (f == null || !myTurn) return false;
    _send(f, const EndTurn());
    return true;
  }

  /// Ctrl: montado, la esquiva es de la montura.
  void dodge() {
    if (_stun > 0) return;
    if (game.localState.mounted || creatures.riding) _mountDodge = 0.35;
  }

  bool get _dodging => game.dodging || _mountDodge > 0.15;

  String? get _held {
    final s = camp.inventory.slots[camp.selected.value];
    return s?.id;
  }

  /// Clic izquierdo: arco o espada en la mano. Devuelve si lo usó.
  bool use() {
    final held = _held;
    if (held == CombatItems.arco) return _shoot();
    if (held == CombatItems.espada) {
      _slash();
      return true;
    }
    return false;
  }

  /// Clic derecho mirando a una salvaje: desafío (primer golpe, §2).
  bool challenge() {
    if (_mine != null) return false;
    final eye = game.cameraPosition;
    final dir = _lookDir();
    final key =
        creatures.aimedWild(eye, dir, 25) ?? _aimedStrike(eye, dir, 25);
    if (key == null) return false;
    if (!creatures.hasFighter && !game.localState.mounted) {
      creatures.say('Saca a tu compañera para desafiarla', detail: 'V la saca');
      return true;
    }
    if (zones.at(creatures.centerOf(key)!) != null) return true;
    _dropStrike(key);
    if (_host) {
      _open(key, ambush: false, opener: _me, openerCreature: _myCombatant());
    } else {
      coop.session?.sendGame(
        CombatNet.challenge(
          key,
          _myCombatant().toJson(),
          ambush: false,
          air: _airborne(),
        ),
      );
    }
    return true;
  }

  vm.Vector3 _lookDir() {
    final h = game.cameraHeading.clone();
    return h.length2 < 1e-8 ? vm.Vector3(0, 0, 1) : (h..normalize());
  }

  bool _airborne() {
    final a = game.localState.active;
    final alt = a.position.length - game.flightWorld.surfaceRadius(a.up);
    return !a.isGrounded && alt > 6;
  }

  // ── Abrir, entrar, salir y terminar ──────────────────────────────────

  /// Una territorial empezó a advertir: si tengo con qué pelear, advierte,
  /// carga y lanza un tajo; la zona se abre solo si conecta (§2.1). Sin
  /// compañera ni montura, su cerebro amaga y se aparta como siempre.
  void _onWarn(String key) {
    if (_peaceful || _mine != null || !_host) return;
    if (!creatures.hasFighter && !game.localState.mounted) return;
    _startStrike(key, hunting: false);
  }

  void _startStrike(String key, {required bool hunting}) {
    if (_strikes.containsKey(key) ||
        _strikes.length >= WildStrike.maxAtOnce) {
      return;
    }
    final g = creatures.genomeOf(key);
    final p = creatures.centerOf(key);
    if (g == null || p == null) return;
    final s = WildStrike(key, size: g.size, hunting: hunting);
    _strikes[key] = (s, CombatDrive(goal: p.clone(), look: _myPos.clone()));
  }

  /// Altura del jugador (o su montura) sobre el suelo.
  double _myAltitude() {
    final a = game.localState.active;
    return math.max(
      0,
      a.position.length - game.flightWorld.surfaceRadius(a.up),
    );
  }

  /// Radio de lo que el tajo puede tocar: a pie, en una criatura o en el
  /// ave (§2.1).
  double _myRadius() {
    if (creatures.riding) {
      final g = creatures.genomeOf(CreatureLink.companionKey);
      return 0.5 * (g?.size ?? 1);
    }
    return game.localState.mounted ? 0.6 : 0.3;
  }

  void _tickStrikes(double dt) {
    if (_strikes.isEmpty) return;
    final me = _myPos;
    final up = me.normalized();
    final alt = _myAltitude();
    final fighter = creatures.hasFighter || game.localState.mounted;
    final night = _nightness(game.hour.value);
    for (final (s, drive) in _strikes.values.toList()) {
      final p = creatures.centerOf(s.key);
      if (p == null || _mine != null || !fighter || _peaceful) {
        s.cancel();
      } else if (s.hunting && night < 0.5) {
        s.cancel();
      } else {
        final struck = s.step(
          dt,
          p,
          me,
          alt,
          up,
          creatures.runSpeedOf(s.key),
        );
        drive.goal.setFrom(s.goal);
        drive
          ..look = me
          ..speed = math.max(0.5, s.speed)
          // Anticipa agachada (el anca baja) y se lanza.
          ..gesture = s.crouched ? BodyGesture.sit : BodyGesture.stand;
        creatures.drive(s.key, drive);
        if (s.phase == StrikePhase.windup) {
          view.mark(s.mark, WildStrike.markRadius, s.windupProgress);
        }
        if (struck) {
          final hit = s.hits(
            me,
            alt,
            up,
            dodging: _dodging,
            targetRadius: _myRadius(),
          );
          s.resolve(hit: hit);
          view.burst(s.mark, vm.Vector3(1.2, 0.5, 1.6), big: hit);
          if (hit) {
            // Primero la zona: así su cuerpo pasa directo a la pelea.
            _ambush(s.key);
            _dropStrike(s.key);
            continue;
          }
        }
      }
      if (s.finished) _dropStrike(s.key);
    }
  }

  /// Quita el tajo de [key] y suelta su cuerpo (salvo que ya pelee en una
  /// zona: ahí lo mueve la pelea).
  void _dropStrike(String key) {
    if (_strikes.remove(key) == null) return;
    final fighting = _fights.values.any(
      (f) => !f.finished && f.wildKeys.containsValue(key),
    );
    if (!fighting) creatures.drive(key, null);
  }

  /// La que me carga y miro (clic derecho a media advertencia: si yo
  /// pego primero, empiezo yo, §2).
  String? _aimedStrike(vm.Vector3 eye, vm.Vector3 dir, double range) {
    for (final (s, _) in _strikes.values) {
      final c = creatures.centerOf(s.key);
      if (c == null) continue;
      final to = c - eye;
      final along = to.dot(dir);
      if (along <= 0 || along > range) continue;
      if ((to - dir * along).length <= s.size * 0.8 + 1.0) return s.key;
    }
    return null;
  }

  /// Su tajo conectó: la zona se abre en emboscada (§2).
  void _ambush(String key) {
    if (_host) {
      _open(key, ambush: true, opener: _me, openerCreature: _myCombatant());
    } else {
      coop.session?.sendGame(
        CombatNet.challenge(key, _myCombatant().toJson(), ambush: true),
      );
    }
  }

  /// Anfitrión: abre una zona alrededor de [key] (y su manada).
  bool _open(
    String key, {
    required bool ambush,
    required String opener,
    required Combatant openerCreature,
    bool? air,
    List<(String, CreatureGenome, int)>? team,
    void Function(bool, Set<String>)? onEnd,
    vm.Vector3? at,
  }) {
    final center0 = at ?? creatures.centerOf(key);
    if (center0 == null) return false;
    final wildKeys = team != null
        ? [for (final t in team) t.$1]
        : [key, ...creatures.packOf(key, 15).take(3)];
    final r = FightZone.radiusFor(wildKeys.length + 1);
    final depth = creatures.waterDepthAt(center0);
    final flying = air ?? (opener == _me && _airborne());
    final shape = flying
        ? ZoneShape.air
        : (depth > 1 ? ZoneShape.water : ZoneShape.ground);
    final center = switch (shape) {
      ZoneShape.air => opener == _me ? _myPos.clone() : center0.clone(),
      ZoneShape.water =>
        center0.normalized() *
            (game.flightWorld.surfaceRadius(center0.normalized()) + depth),
      ZoneShape.ground =>
        center0.normalized() *
            game.flightWorld.surfaceRadius(center0.normalized()),
    };
    if (!zones.canOpen(center, r)) return false;
    final z = zones.open(center, shape, r, waterDepth: depth)!;
    final wild = <Combatant>[];
    for (var i = 0; i < wildKeys.length; i++) {
      final k = wildKeys[i];
      final g = team?[i].$2 ?? creatures.genomeOf(k);
      if (g == null) continue;
      final lv = team?[i].$3 ?? Combatant.wildLevel(g.seed);
      wild.add(Combatant.fromGenome(k, Side.wild, g, level: lv));
    }
    final b = PhaseBattle(
      zoneId: z.id,
      wild: wild,
      firstStrike: !ambush,
      waterZone: shape == ZoneShape.water,
      seed: z.id * 977 + wildKeys.length,
    );
    _prepare(openerCreature, z);
    b.join(opener, openerCreature);
    b.start();
    final f = _fights[z.id] = _Fight(
      z,
      b,
      {for (final k in wildKeys) k: k},
      clock: BattleClock(b),
      onEnd: onEnd,
    );
    f.everInside.add(opener);
    _addWall(z);
    _log.clear();
    _say(ambush ? '¡Emboscada!' : '¡Pelea!', detail: _phaseLine(b));
    coop.session?.sendGame(CombatNet.zone(z, b, f.wildKeys));
    return true;
  }

  /// Ajusta a una criatura a la zona (agua: lenta y hundida, §5.4).
  void _prepare(Combatant c, FightZone z) {
    if (z.shape != ZoneShape.water || c.aquatic) return;
    c.slowInWater = true;
    final g = speciesByNumber(c.species);
    final size = g == null ? 1.0 : (g.minSize + g.maxSize) / 2;
    c.sunk = z.waterDepth > size * 0.6;
  }

  void _addWall(FightZone z) {
    List<double>? ground;
    if (z.shape == ZoneShape.ground) {
      final (t, b) = _basis(z.up);
      final base = z.center.length;
      ground = [
        for (var i = 0; i < 32; i++)
          () {
            final a = i * 2 * math.pi / 32;
            final p =
                z.center +
                t * (math.cos(a) * z.radius) +
                b * (math.sin(a) * z.radius);
            return game.flightWorld.surfaceRadius(p.normalized()) - base;
          }(),
      ];
    }
    view.addZone(z, ground: ground);
  }

  /// Mi criatura para la pelea: compañera (o montada) o el ave.
  Combatant _myCombatant() {
    final c = creatures.companionOut;
    if (c != null) return _combatantOf(c);
    // El ave del jugador pelea con técnicas de viento (§1.5).
    const lv = 5;
    return Combatant(
      id: 'p:$_me:ave',
      side: Side.party,
      species: 0,
      seed: game.birdSeed,
      level: lv,
      elements: const [CreatureElement.wind],
      maxHp: 30 + 6 * lv,
      atk: 8.0 + 2 * lv,
      def: 2 + 0.8 * lv,
      spd: 6 + 0.5 * lv,
      techniques: [
        for (final t in Techniques.loadout(const [CreatureElement.wind], lv))
          t.id,
      ],
      owner: _me,
      name: 'Tu ave',
    );
  }

  Combatant _combatantOf(Companion c) {
    final k = Combatant.fromGenome(
      'p:$_me:${c.genome.seed}',
      Side.party,
      c.genome,
      level: c.level,
      owner: _me,
      name: c.name,
    );
    final hp = _hp[c.genome.seed];
    if (hp != null) k.hp = math.min(hp, k.maxHp.toDouble());
    return k;
  }

  /// La criatura que se dibuja para un combatiente.
  String? _keyOf(_Fight f, String combatantId) {
    final wk = f.wildKeys[combatantId];
    if (wk != null) return wk;
    for (final e in f.battle.party.entries) {
      if (e.value.id != combatantId) continue;
      if (e.value.species == 0) return null; // el ave
      return e.key == _me ? CreatureLink.companionKey : 'r:${e.key}';
    }
    return null;
  }

  vm.Vector3? _posOf(_Fight f, String combatantId) {
    final k = _keyOf(f, combatantId);
    if (k != null) return creatures.centerOf(k);
    for (final e in f.battle.party.entries) {
      if (e.value.id == combatantId) {
        if (e.key == _me) return _myPos;
        return coop.session?.players[int.tryParse(e.key)]?.view.rider.position;
      }
    }
    return null;
  }

  /// La salvaje de la pelea que miro (o null: la primera en pie).
  String? _aimedFighter(_Fight f) {
    final cam = game.cameraPosition;
    final dir = _lookDir();
    String? best;
    var bestDot = -2.0;
    for (final w in f.battle.wild) {
      if (w.tired) continue;
      final p = _posOf(f, w.id);
      if (p == null) continue;
      final to = (p - cam)..normalize();
      final d = to.dot(dir);
      if (d > bestDot) {
        bestDot = d;
        best = w.id;
      }
    }
    return best;
  }

  void _send(_Fight f, BattleCommand cmd) {
    if (_host) {
      f.clock?.submit(_me, cmd);
    } else {
      coop.session?.sendGame(CombatNet.command(f.zone.id, cmd));
    }
  }

  /// Entrar y salir de las zonas (§3.3): cruzar la pared.
  void _membership() {
    final me = _myPos;
    for (final f in _fights.values) {
      if (f.finished) continue;
      final inside = f.zone.contains(me);
      final joined = f.battle.party.containsKey(_me);
      if (inside && !joined) {
        if (_askedJoin == f.zone.id || _mine != null) continue;
        if (!creatures.hasFighter &&
            !game.localState.mounted &&
            !creatures.ensureCompanion()) {
          continue; // sin ninguna: solo mira
        }
        final c = _myCombatant();
        _prepare(c, f.zone);
        if (_host) {
          f.battle.join(_me, c);
          f.everInside.add(_me);
          f.clock?.dirty = true;
        } else {
          _askedJoin = f.zone.id;
          coop.session?.sendGame(CombatNet.enter(f.zone.id, c.toJson()));
        }
        _say(
          'Entraste a la pelea',
          detail: 'Actúas desde la próxima fase de jugadores',
        );
      } else if (!inside && joined) {
        _leave(f);
      }
    }
  }

  void _leave(_Fight f) {
    final c = f.battle.party[_me];
    if (c != null && c.species != 0) _hp[c.seed] = c.hp;
    creatures.drive(CreatureLink.companionKey, null);
    if (_host) {
      f.battle.leave(_me);
      f.clock?.dirty = true;
    } else {
      f.battle.party.remove(_me);
      coop.session?.sendGame(CombatNet.leave(f.zone.id));
    }
    _threats.removeWhere((t) => t.zoneId == f.zone.id);
    _say('Te retiraste');
  }

  /// Termina una pelea en esta PC (§3.4, §6.4).
  void _finish(_Fight f, BattleResult r) {
    if (f.finished) return;
    f.finished = true;
    f.zone.opening = false;
    final b = f.battle;
    final mine = b.party[_me];
    if (mine != null) {
      final comp = creatures.companionOut;
      if (r == BattleResult.victory) {
        _say('¡Ganaste!', detail: 'Las salvajes cansadas quedan en calma');
        if (comp != null && mine.species != 0) {
          final ups = comp.gainXp(10 * b.wildLevels);
          for (final lv in ups) {
            final learns = lv == 5 || lv == 10;
            _say(
              '${comp.name} sube a nivel $lv',
              detail: learns ? 'Aprende una técnica nueva' : null,
            );
          }
          creatures.saveParty();
        }
        // A veces un material (1 de cada 3).
        if ((b.seed + b.round) % 3 == 0) {
          final bird = b.wild.any(
            (w) => speciesByNumber(w.species)?.plan == BodyPlan.bird,
          );
          camp.inventory.add(bird ? CombatItems.pluma : CombatItems.escama, 1);
        }
      } else if (r == BattleResult.defeat) {
        _say('Tus compañeras están cansadas', detail: 'Vuelven contigo');
      }
      if (mine.species != 0) {
        _hp[mine.seed] = mine.tired ? mine.maxHp * 0.5 : mine.hp;
      }
    }
    _release(f);
    if (_host) {
      for (final w in b.wild) {
        final k = f.wildKeys[w.id];
        if (k == null) continue;
        if (w.tired && r == BattleResult.victory) creatures.calm(k, 30);
        if (k.startsWith('duelo:')) creatures.dismiss(k);
      }
      coop.session?.sendGame(CombatNet.end(f.zone.id, r));
    }
    f.onEnd?.call(r == BattleResult.victory, f.everInside);
    _threats.removeWhere((t) => t.zoneId == f.zone.id);
    if (_askedJoin == f.zone.id) _askedJoin = null;
  }

  /// Las criaturas vuelven a su vida.
  void _release(_Fight f) {
    for (final k in f.wildKeys.values) {
      creatures.drive(k, null);
    }
    if (f.battle.party.containsKey(_me)) {
      creatures.drive(CreatureLink.companionKey, null);
    }
  }

  // ── Duelos (`aldeas_y_liga.md` §8) ───────────────────────────────────

  /// Hay una pelea en curso para mí.
  @override
  bool get busy => _mine != null;

  /// El enganche de la fase 11 (`aldeas_y_liga.md` §8).
  @override
  void requestDuel(DuelRequest request, void Function(DuelOutcome) onEnd) {
    final ok = openDuel(
      id: request.id,
      center: request.center,
      team: [
        for (final c in request.team)
          (species: c.species, level: c.level, seed: c.seed),
      ],
      onEnd: (won, inside) =>
          onEnd(DuelOutcome(won: won, playersInside: inside)),
    );
    if (!ok) {
      creatures.say(
        request.title,
        detail: 'Saca a tu compañera (V) y vuelve a intentarlo',
      );
    }
  }

  /// Abre un duelo con un equipo (entrenadores, maestros, consejo,
  /// guardianes). [team]: especie, nivel y semilla de cada criatura.
  /// [onEnd] recibe si se ganó y quiénes estuvieron dentro.
  bool openDuel({
    required String id,
    required vm.Vector3 center,
    required List<({int species, int level, int seed})> team,
    required void Function(bool won, Set<String> inside) onEnd,
  }) {
    if (!_host || busy) return false;
    if (!creatures.hasFighter && !creatures.ensureCompanion()) return false;
    final (t, b) = _basis(center.normalized());
    final list = <(String, CreatureGenome, int)>[];
    for (var i = 0; i < team.length && i < 4; i++) {
      final s = speciesByNumber(team[i].species);
      if (s == null) continue;
      final g = CreatureGenome(s, team[i].seed);
      final at = center + t * (4.0 + i * 1.5) + b * (i * 1.5);
      final key = creatures.spawnTemporary('duelo:$id:$i', g, at);
      list.add((key, g, team[i].level));
    }
    if (list.isEmpty) return false;
    return _open(
      list.first.$1,
      ambush: false,
      opener: _me,
      openerCreature: _myCombatant(),
      team: list,
      onEnd: onEnd,
      at: center,
      air: false,
    );
  }

  // ── Cuadro ───────────────────────────────────────────────────────────

  void _frame(double dt) {
    if (game.planetSeed == null) return;
    _clock += dt;
    _stun = math.max(0, _stun - dt);
    _mountDodge = math.max(0, _mountDodge - dt);
    final s = coop.session;
    if (s != null && !s.isHost && !creatures.mirrorWilds) {
      creatures.mirrorWilds = true;
    } else if ((s == null || s.isHost) && creatures.mirrorWilds) {
      creatures.endMirror();
    }

    zones.step(dt);
    _membership();
    for (final f in _fights.values.toList()) {
      if (!f.finished) _tickFight(f, dt);
    }
    _fights.removeWhere((id, f) {
      if (f.finished && zones.byId(id) == null) {
        view.removeZone(id);
        return true;
      }
      return false;
    });
    _tickThreats(dt);
    _tickNight(dt);
    _tickStrikes(dt);
    _recover(dt);
    _net(dt);
    view.update(dt, game.cameraPosition);
    _hudAcc += dt;
    if (_hudAcc >= 0.1) {
      _hudAcc = 0;
      _updateHud();
    }
  }

  void _tickFight(_Fight f, double dt) {
    final b = f.battle;
    final clock = f.clock;
    if (clock != null) {
      // Jugadores que se fueron de la sala: salen de la pelea.
      final s = coop.session;
      if (s != null) {
        for (final p in b.party.keys.toList()) {
          if (p != _me && !s.players.containsKey(int.tryParse(p))) b.leave(p);
        }
      }
      clock.step(dt);
      f.turnLeft = clock.turnLeft;
      // Marca al jugador local.
      final t = clock.threat;
      if (t != null &&
          t.player == _me &&
          !_threats.any((m) => m.zoneId == f.zone.id)) {
        _startThreat(f, t, clock.threatLeft);
      }
    }
    // Eventos nuevos: efectos, embestidas y registro.
    if (b.events.isNotEmpty) {
      for (final e in b.events) {
        _play(f, e);
      }
      if (clock != null) f.unsent.addAll(b.events);
      b.events.clear();
    }
    // Anfitrión: manda el estado si cambió (≤ 10 por segundo).
    if (clock != null && clock.dirty && _clock - f.sentAt >= 0.1) {
      clock.dirty = false;
      f.sentAt = _clock;
      final t = clock.threat;
      coop.session?.sendGame(
        CombatNet.battle(
          b,
          List.of(f.unsent),
          turnLeft: clock.turnLeft,
          threatPlayer: t?.player,
          threatLeft: clock.threatLeft,
        ),
      );
      f.unsent.clear();
    }
    _driveBodies(f);
    if (b.result != null && clock != null) _finish(f, b.result!);
  }

  /// Posición de reposo de cada combatiente (igual en todas las PCs).
  vm.Vector3 _home(_Fight f, Combatant c) {
    final z = f.zone;
    final (t, bi) = _basis(z.up);
    final wild = c.side == Side.wild;
    final list = wild ? f.battle.wild : f.battle.party.values.toList();
    final i = math.max(0, list.indexOf(c));
    final spread = (i - (list.length - 1) / 2) * 3.0;
    final p = z.center + t * (z.radius * (wild ? 0.3 : -0.3)) + bi * spread;
    if (z.shape == ZoneShape.ground) {
      final d = p.normalized();
      return d * game.flightWorld.surfaceRadius(d);
    }
    return p;
  }

  void _driveBodies(_Fight f) {
    final b = f.battle;
    void drive(Combatant c, String key) {
      final home = _home(f, c);
      final lunge = f.lunges[key];
      var goal = home;
      vm.Vector3? look;
      var speed = 3.0;
      if (lunge != null && lunge.$2 > _clock) {
        final tp = _posOf(f, lunge.$1);
        if (tp != null) {
          final from = creatures.centerOf(key) ?? home;
          final dir = (from - tp);
          final len = dir.length;
          goal = len > 1e-6 ? tp + dir / len * 1.6 : tp;
          look = tp;
          speed = 8;
        }
      } else {
        // Mira a la más cercana del otro bando.
        final others = c.side == Side.wild ? b.party.values : b.wild;
        var bd = double.infinity;
        for (final o in others) {
          if (o.tired) continue;
          final p = _posOf(f, o.id);
          if (p == null) continue;
          final d = p.distanceTo(home);
          if (d < bd) {
            bd = d;
            look = p;
          }
        }
      }
      creatures.drive(
        key,
        CombatDrive(
          goal: goal,
          look: look,
          gesture: c.tired ? BodyGesture.sleep : BodyGesture.stand,
          speed: c.tired ? 1 : speed,
        ),
      );
    }

    // Las salvajes las mueve el anfitrión; mi compañera, yo.
    if (_host) {
      for (final w in b.wild) {
        final k = f.wildKeys[w.id];
        if (k != null && creatures.present(k)) drive(w, k);
      }
    }
    final mine = b.party[_me];
    if (mine != null && mine.species != 0 && !creatures.riding) {
      drive(mine, CreatureLink.companionKey);
    }
  }

  /// Efectos y registro de un evento (§11: partículas con fundido).
  void _play(_Fight f, BattleEvent e) {
    final b = f.battle;
    switch (e.kind) {
      case EventKind.technique:
        final t = Techniques.byId(e.technique);
        final from = _posOf(f, e.actor), to = _posOf(f, e.target);
        if (t != null && from != null && to != null) {
          final color = FightZoneView.elementColor(t.element);
          final up = from.normalized();
          view.bolt(from + up * 0.5, to + to.normalized() * 0.4, color);
          final k = _keyOf(f, e.actor);
          if (k != null && (t.physical || t.kind == TechniqueKind.basic)) {
            f.lunges[k] = (e.target, _clock + 0.55);
          }
          _logLine('${b.byId(e.actor)?.name ?? '?'}: ${t.name}');
        }
      case EventKind.hit:
        final at = _posOf(f, e.target);
        final t = Techniques.byId(e.technique);
        if (at != null) {
          view.burst(
            at + at.normalized() * 0.4,
            t == null
                ? vm.Vector3(1.4, 1.2, 1.0)
                : FightZoneView.elementColor(t.element),
          );
        }
      case EventKind.reaction:
        final at = _posOf(f, e.target);
        if (at != null) view.burst(at, vm.Vector3(2.2, 1.8, 1.4), big: true);
        _logLine('¡${e.text}!');
      case EventKind.fissure:
        _logLine('${b.byId(e.target)?.name ?? '?'} está fisurada');
      case EventKind.broken:
        final at = _posOf(f, e.target);
        if (at != null) view.burst(at, vm.Vector3(2.4, 1.1, 0.4), big: true);
        _logLine('¡${b.byId(e.target)?.name ?? '?'} quebrada!');
      case EventKind.tired:
        _logLine('${b.byId(e.target)?.name ?? '?'} está cansada');
      case EventKind.bow:
        final to = _posOf(f, e.target);
        final p = e.text == _me
            ? _myPos
            : coop.session?.players[int.tryParse(e.text)]?.view.rider.position;
        if (to != null && p != null) view.arrow(p + p.normalized() * 1.2, to);
        _logLine('Una flecha distrae a ${b.byId(e.target)?.name ?? '?'}');
      case EventKind.defend:
        _logLine('${b.byId(e.actor)?.name ?? '?'} se defiende');
      case EventKind.switched:
        _logLine('Sale ${b.byId(e.actor)?.name ?? '?'}');
      case EventKind.timeout:
        if (e.text == _me) _logLine('Se acabó tu tiempo: se defiende');
      case EventKind.lostTurn:
        _logLine('${b.byId(e.actor)?.name ?? '?'} pierde su turno');
      case EventKind.playerPhase:
        if (b.party.containsKey(_me)) {
          _say(
            'Fase de jugadores',
            detail:
                'Elige: 1–4 técnicas, 5 defender, 6 cambiar, Intro terminar',
          );
        }
      case EventKind.playerHit:
      case EventKind.dodged:
      case EventKind.threat:
      case EventKind.enemyPhase:
      case EventKind.endTurn:
      case EventKind.joined:
      case EventKind.left:
      case EventKind.end:
        break;
    }
  }

  // ── Marcas al jugador (§7.1) ─────────────────────────────────────────

  void _startThreat(_Fight f, Threat t, double left) {
    final w = f.battle.byId(t.wild);
    _threats.add(
      _MyThreat(
        f.zone.id,
        _myPos.clone(),
        left,
        w?.elements.first ?? CreatureElement.stone,
      ),
    );
  }

  void _tickThreats(double dt) {
    for (final m in _threats.toList()) {
      m.left -= dt;
      view.mark(
        m.at,
        2,
        1 - m.left / BattleClock.markTime,
        color: FightZoneView.elementColor(m.element) * 0.6,
      );
      if (m.left > 0) continue;
      _threats.remove(m);
      final a = game.localState.active;
      final hit =
          !_dodging &&
          (a.isGrounded || game.localState.mounted) &&
          a.position.distanceTo(m.at) <= 2;
      if (hit) {
        game.hurtPlayer(15);
        _stun = 1.5;
        _say('¡Te alcanzó!', detail: 'Aturdido un momento');
      } else {
        _say('¡Esquivado!');
      }
      view.burst(m.at, FightZoneView.elementColor(m.element), big: hit);
      final f = _fights[m.zoneId];
      if (f == null) continue;
      if (_host) {
        f.clock?.report(_me, hit: hit);
      } else {
        coop.session?.sendGame(CombatNet.hitReport(m.zoneId, hit: hit));
      }
    }
  }

  // ── Arco y espada (§7.2, §7.3) ───────────────────────────────────────

  bool _shoot() {
    if (camp.inventory.count(CombatItems.flecha) <= 0) {
      creatures.say(
        'No tienes flechas',
        detail: 'Se hacen en la mesa de trabajo',
      );
      return true;
    }
    final f = _mine;
    if (f != null) {
      if (!myTurn) return true;
      final target = _aimedFighter(f);
      if (target == null) return true;
      camp.inventory.remove(CombatItems.flecha, 1);
      _send(f, ShootBow(target));
      return true;
    }
    // Fuera de una pelea: solo dispara (la caza llega con la fase 8).
    camp.inventory.remove(CombatItems.flecha, 1);
    final from = _myPos + _myPos.normalized() * 1.2;
    view.arrow(from, from + _lookDir() * 18);
    return true;
  }

  void _slash() {
    final me = _myPos;
    final facing = _lookDir();
    var any = false;
    for (final s in _stalkers.values) {
      final p = creatures.centerOf(s.key);
      if (p != null && s.slash(p, me, facing)) {
        any = true;
        view.burst(p, vm.Vector3(1.6, 1.5, 1.2));
      }
    }
    if (any) {
      creatures.say('¡Se espantó!');
    } else if (zones.at(me) != null) {
      // En una zona no hace nada: chispas.
      view.fizzle(me + facing * 1.5 + me.normalized() * 0.8);
    }
  }

  // ── Nocturnas (§9) ───────────────────────────────────────────────────

  double _nightAcc = 0;

  void _tickNight(double dt) {
    if (_peaceful) return;
    final me = _myPos;
    final night = _nightness(game.hour.value);
    _nightAcc += dt;
    if (_nightAcc >= 0.5) {
      _nightAcc = 0;
      if (night > 0.75 && _mine == null) {
        final hunters = creatures.nightHunters(me, 30);
        final fighter = creatures.hasFighter || game.localState.mounted;
        for (final h in hunters) {
          if (fighter) {
            // Con compañera: te carga y la zona se abre si su tajo
            // conecta (§2.1 y §9).
            _startStrike(h.key, hunting: true);
            continue;
          }
          if (_stalkers.length >= NightStalker.maxAtOnce) break;
          _stalkers.putIfAbsent(h.key, () => NightStalker(h.key));
        }
      }
    }
    if (_stalkers.isEmpty) return;
    final lights = camp.creatureLights;
    final airborne = !game.localState.active.isGrounded;
    for (final s in _stalkers.values.toList()) {
      final p = creatures.centerOf(s.key);
      if (p == null || night < 0.5 || _mine != null || creatures.hasFighter) {
        s.phase = StalkPhase.lost;
      } else {
        final struck = s.step(dt, p, me, creatures.runSpeedOf(s.key), lights);
        creatures.drive(
          s.key,
          CombatDrive(
            goal: p + s.desired * 0.5,
            look: me,
            speed: math.max(1, s.desired.length),
          ),
        );
        if (s.phase == StalkPhase.windup) {
          view.mark(
            s.mark,
            NightStalker.markRadius,
            1 - s.timer / NightStalker.windup,
          );
        }
        if (struck) {
          final hit = s.hits(me, dodging: _dodging, airborne: airborne);
          if (hit) {
            game.hurtPlayer(NightStalker.damage);
            _say(
              '¡Un zarpazo!',
              detail: 'Esquiva (Ctrl), aléjate o usa la luz o la espada',
            );
          }
          view.burst(s.mark, vm.Vector3(1.2, 0.5, 1.6), big: hit);
        }
      }
      if (s.phase == StalkPhase.lost) {
        creatures.drive(s.key, null);
        _stalkers.remove(s.key);
      }
    }
  }

  static double _nightness(double hour) {
    if (hour >= 7 && hour <= 18) return 0;
    if (hour >= 20 || hour <= 5) return 1;
    if (hour < 7) return (7 - hour) / 2;
    return (hour - 18) / 2;
  }

  /// Fuera de pelea, las compañeras recuperan 1 de aguante por segundo.
  void _recover(double dt) {
    if (_hp.isEmpty || _mine != null) return;
    _hp.updateAll((_, v) => v + dt);
    _hp.removeWhere((_, v) => v > 200);
  }

  // ── Sala (§10) ───────────────────────────────────────────────────────

  void _net(double dt) {
    final s = coop.session;
    if (s == null || s.players.isEmpty) return;
    _netAcc += dt;
    if (_netAcc < 0.2) return;
    _netAcc = 0;
    // Mi compañera, a 5 Hz.
    s.sendGame(CombatNet.companion(creatures.companionSnapshot()));
    if (!s.isHost) return;
    // Las salvajes, a 5 Hz (y las lejanas a 1 Hz).
    _farAcc += 0.2;
    final far = _farAcc >= 1;
    if (far) _farAcc = 0;
    final me = _myPos;
    final players = [
      me,
      for (final p in s.players.values) p.view.rider.position,
    ];
    final list = creatures.exportWilds(me, players, far: far);
    if (list.isNotEmpty) {
      s.sendGame(CombatNet.wilds([me.x, me.y, me.z], list));
    }
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !(k.startsWith('f6') || k.startsWith('f7'))) {
      return false;
    }
    final s = coop.session;
    if (s == null) return true;
    final who = '$from';
    switch (k) {
      case 'f7salv':
        if (s.isHost) return true;
        final (origin, list) = CombatNet.readWilds(d);
        creatures.applyWilds(origin, list);
      case 'f7comp':
        final p = s.players[from];
        if (p == null) return true;
        creatures.applyRemoteCompanion(
          from,
          CombatNet.readCompanion(d),
          p.view.rider.position,
        );
      case 'f6zona':
        if (s.isHost) return true;
        final z = FightZone.fromJson((d['z']! as Map).cast<String, Object?>());
        final b = PhaseBattle.fromJson(
          (d['b']! as Map).cast<String, Object?>(),
        );
        zones.adopt(z);
        _fights[z.id] = _Fight(
          z,
          b,
          ((d['wk'] as Map?) ?? const {}).cast<String, String>(),
        );
        _addWall(z);
      case 'f6bat':
        if (s.isHost) return true;
        final b = PhaseBattle.fromJson(
          (d['b']! as Map).cast<String, Object?>(),
        );
        final f = _fights[b.zoneId];
        if (f == null || f.finished) return true;
        f.battle = b;
        f.turnLeft = (d['tl'] as num?)?.toDouble() ?? f.turnLeft;
        for (final e in (d['ev'] as List? ?? const [])) {
          _play(f, BattleEvent.fromJson((e as Map).cast<String, Object?>()));
        }
        if (b.party.containsKey(_me) && _askedJoin == b.zoneId) {
          _askedJoin = null;
        }
        final tp = d['tp'] as String?;
        if (tp == _me && !_threats.any((m) => m.zoneId == b.zoneId)) {
          final w = b.wild.firstWhere(
            (w) => !w.tired,
            orElse: () => b.wild.first,
          );
          _threats.add(
            _MyThreat(
              b.zoneId,
              _myPos.clone(),
              (d['tt'] as num?)?.toDouble() ?? BattleClock.markTime,
              w.elements.first,
            ),
          );
        }
        if (b.result != null) _finish(f, b.result!);
      case 'f6fin':
        if (s.isHost) return true;
        final f = _fights[(d['z']! as num).toInt()];
        if (f != null) {
          _finish(f, BattleResult.values[(d['r']! as num).toInt()]);
        }
      case 'f6cmd':
        if (!s.isHost) return true;
        final f = _fights[(d['z']! as num).toInt()];
        f?.clock?.submit(
          who,
          BattleCommand.fromJson((d['c']! as Map).cast<String, Object?>()),
        );
      case 'f6entra':
        if (!s.isHost) return true;
        final f = _fights[(d['z']! as num).toInt()];
        if (f == null || f.finished) return true;
        final c = Combatant.fromJson((d['c']! as Map).cast<String, Object?>());
        _prepare(c, f.zone);
        if (f.battle.join(who, c)) {
          f.everInside.add(who);
          f.clock?.dirty = true;
        }
      case 'f6sale':
        if (!s.isHost) return true;
        final f = _fights[(d['z']! as num).toInt()];
        f?.battle.leave(who);
        f?.clock?.dirty = true;
      case 'f6golpe':
        if (!s.isHost) return true;
        _fights[(d['z']! as num).toInt()]?.clock?.report(
          who,
          hit: d['h'] == true,
        );
      case 'f6reto':
        if (!s.isHost) return true;
        final key = d['w'] as String?;
        if (key == null || !creatures.present(key)) return true;
        _open(
          key,
          ambush: d['em'] == true,
          opener: who,
          openerCreature: Combatant.fromJson(
            (d['c']! as Map).cast<String, Object?>(),
          ),
          air: d['ai'] == true,
        );
    }
    return true;
  }

  // ── HUD ──────────────────────────────────────────────────────────────

  void _say(String line, {String? detail}) =>
      creatures.say(line, detail: detail);

  void _logLine(String l) {
    _log.add(l);
    if (_log.length > 4) _log.removeAt(0);
  }

  static String _phaseLine(PhaseBattle b) =>
      b.playerPhase ? 'Fase de jugadores' : 'Fase enemiga';

  static String _statusText(Combatant c) => [
    for (final e in c.statuses.entries)
      '${switch (e.key) {
        Status.burn => 'Quemadura',
        Status.wet => 'Mojado',
        Status.charged => 'Cargado',
        Status.spores => 'Esporas',
        Status.mud => 'Enlodado',
        Status.light => 'Luz',
        Status.stun => 'Aturdida',
      }}${Elements.timed(e.key) ? '' : ' ${e.value}'}',
  ].join(', ');

  CombatUnit _unit(Combatant c, {bool acting = false}) => CombatUnit(
    name: c.name,
    hp: (c.hp / c.maxHp * 100).roundToDouble() / 100,
    breakFill: c.breakMax <= 0
        ? 0
        : ((c.breakGauge / c.breakMax) * 50).roundToDouble() / 50,
    level: c.level,
    fissured: c.fissured,
    broken: c.vulnerable > 0 && c.side == Side.wild,
    tired: c.tired,
    acting: acting,
    statuses: _statusText(c),
  );

  void _updateHud() {
    final f = _mine;
    if (f == null) {
      if (hud.value != null) hud.value = null;
      return;
    }
    final b = f.battle;
    final mine = b.party[_me]!;
    final turn = myTurn;
    final phase = b.playerPhase
        ? (turn ? 'Tu turno' : 'Esperando a los demás')
        : 'Fase enemiga';
    final buttons = <CombatButton>[
      for (var i = 0; i < mine.loadout.length; i++)
        () {
          final t = mine.loadout[i];
          final ok =
              t.pulse <= mine.pulse &&
              !mine.tired &&
              !(t.kind == TechniqueKind.charge && mine.sunk);
          return CombatButton(
            '${i + 1}',
            t.name,
            '${Elements.label(t.element)} · ${t.pulse == 0 ? '+1 Pulso' : '${t.pulse} Pulso'}',
            enabled: ok,
          );
        }(),
      CombatButton(
        '5',
        'Defender',
        '+${mine.guardStreak ? 1 : 2} Pulso',
        enabled: !mine.tired,
      ),
      const CombatButton('6', 'Cambiar', 'gasta el turno'),
      if (_held == CombatItems.arco)
        CombatButton(
          'Clic',
          'Arco',
          'distrae · ${camp.inventory.count(CombatItems.flecha)} flechas',
        ),
      const CombatButton('Intro', 'Terminar', ''),
    ];
    final next = CombatView(
      phase: phase,
      round: b.round,
      seconds: b.playerPhase ? f.turnLeft.ceil() : -1,
      wild: [
        for (final w in b.wild)
          _unit(
            w,
            acting: !b.playerPhase && !b.acted.contains(w.id) && !w.tired,
          ),
      ],
      mine: _unit(mine),
      pulse: mine.pulse,
      buttons: buttons,
      log: List.of(_log),
      myTurn: turn,
      hint: _stun > 0
          ? 'Aturdido…'
          : (mine.tired
                ? 'Tu compañera está cansada: 6 cambia, Intro termina'
                : ''),
    );
    if (hud.value != next) hud.value = next;
  }

  /// La línea de tiempo desde fuera: un cartel sobre la zona (< 40 u).
  List<NameTag> _tags() {
    final me = _myPos;
    final out = <NameTag>[];
    for (final f in _fights.values) {
      if (f.finished || f.battle.party.containsKey(_me)) continue;
      final d = f.zone.center.distanceTo(me);
      if (d > f.zone.radius + 40) continue;
      out.add((
        at: f.zone.center + f.zone.up * (FightZone.wallHeight + 2),
        name: 'Pelea · ronda ${f.battle.round} · ${_phaseLine(f.battle)}',
        far: d,
      ));
    }
    return out;
  }

  static (vm.Vector3, vm.Vector3) _basis(vm.Vector3 up) {
    var t = up.cross(vm.Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(vm.Vector3(1, 0, 0));
    t.normalize();
    return (t, up.cross(t)..normalize());
  }
}
