import 'dart:math' as math;

import '../../creatures/domain/creature_family.dart';
import 'combatant.dart';
import 'elements.dart';
import 'techniques.dart';

/// Cómo terminó una pelea (`combate.md` §3.4).
enum BattleResult { victory, defeat, empty }

/// Un comando de un jugador en su turno (`combate.md` §4.3).
sealed class BattleCommand {
  const BattleCommand();

  Map<String, Object?> toJson();

  static BattleCommand fromJson(Map<String, Object?> j) {
    switch (j['k']) {
      case 'tec':
        return UseTechnique((j['i']! as num).toInt(), j['b'] as String?);
      case 'def':
        return const Defend();
      case 'cam':
        return SwitchCreature(
          Combatant.fromJson((j['c']! as Map).cast<String, Object?>()),
        );
      case 'arco':
        return ShootBow(j['b'] as String?);
      default:
        return const EndTurn();
    }
  }
}

/// Técnica [index] (0–3) contra [target] (null: la primera en pie).
class UseTechnique extends BattleCommand {
  const UseTechnique(this.index, [this.target]);
  final int index;
  final String? target;
  @override
  Map<String, Object?> toJson() => {'k': 'tec', 'i': index, 'b': target};
}

class Defend extends BattleCommand {
  const Defend();
  @override
  Map<String, Object?> toJson() => {'k': 'def'};
}

/// Cambiar de compañera: gasta el turno.
class SwitchCreature extends BattleCommand {
  const SwitchCreature(this.creature);
  final Combatant creature;
  @override
  Map<String, Object?> toJson() => {'k': 'cam', 'c': creature.toJson()};
}

/// Arco: distrae (+3 de quiebre, sin daño).
class ShootBow extends BattleCommand {
  const ShootBow([this.target]);
  final String? target;
  @override
  Map<String, Object?> toJson() => {'k': 'arco', 'b': target};
}

class EndTurn extends BattleCommand {
  const EndTurn();
  @override
  Map<String, Object?> toJson() => {'k': 'fin'};
}

/// Qué pasó (para efectos, sonidos y el registro del HUD).
enum EventKind {
  technique,
  hit,
  reaction,
  fissure,
  broken,
  tired,
  defend,
  switched,
  bow,
  endTurn,
  timeout,
  enemyPhase,
  playerPhase,
  threat,
  playerHit,
  dodged,
  joined,
  left,
  lostTurn,
  end,
}

class BattleEvent {
  const BattleEvent(
    this.kind, {
    this.actor = '',
    this.target = '',
    this.technique = '',
    this.amount = 0,
    this.text = '',
  });
  final EventKind kind;
  final String actor, target, technique, text;
  final double amount;

  Map<String, Object?> toJson() => {
    'k': kind.index,
    if (actor.isNotEmpty) 'a': actor,
    if (target.isNotEmpty) 'b': target,
    if (technique.isNotEmpty) 't': technique,
    if (amount != 0) 'n': amount,
    if (text.isNotEmpty) 'x': text,
  };

  factory BattleEvent.fromJson(Map<String, Object?> j) => BattleEvent(
    EventKind.values[(j['k']! as num).toInt()],
    actor: j['a'] as String? ?? '',
    target: j['b'] as String? ?? '',
    technique: j['t'] as String? ?? '',
    amount: (j['n'] as num?)?.toDouble() ?? 0,
    text: j['x'] as String? ?? '',
  );
}

/// Una salvaje que apunta a un jugador (marca de 1 s, §7.1).
class Threat {
  const Threat(this.wild, this.player, this.technique);
  final String wild, player, technique;
}

/// La regla «Por fases» de Ecos del Tiempo (`combate.md` §4), sin reloj
/// (el reloj y las esperas son de [BattleClock]). Dart puro, determinista
/// por [seed] y serializable entero: el anfitrión lo manda a la sala.
class PhaseBattle {
  PhaseBattle({
    required this.zoneId,
    required List<Combatant> wild,
    required this.firstStrike,
    this.waterZone = false,
    this.seed = 1,
  }) : wild = List.of(wild) {
    final base = 12 * (0.6 + 0.3 * this.wild.length);
    for (final w in this.wild) {
      w.breakBase = base;
    }
  }

  final int zoneId;
  final List<Combatant> wild;
  final bool firstStrike, waterZone;
  final int seed;

  /// Jugador → su criatura en la pelea (en orden de llegada).
  final Map<String, Combatant> party = {};

  int round = 0;
  bool playerPhase = false;

  /// Ids que ya actuaron en la fase en curso (salvajes o jugadores).
  final Set<String> acted = {};
  BattleResult? result;

  /// Lo que pasó desde la última vez que se vació.
  final List<BattleEvent> events = [];

  /// Las salvajes que ganaron por quiebre o daño (para la experiencia).
  int get wildLevels => wild.fold(0, (s, w) => s + w.level);

  Iterable<String> get players => party.keys;

  /// Jugadores que todavía pueden actuar en esta fase.
  List<String> get pending => [
    if (playerPhase)
      for (final p in party.keys)
        if (!acted.contains(p)) p,
  ];

  Combatant? byId(String id) {
    for (final w in wild) {
      if (w.id == id) return w;
    }
    for (final c in party.values) {
      if (c.id == id) return c;
    }
    return null;
  }

  // ── Empezar, unirse y salir ─────────────────────────────────────────

  /// Abre la pelea con iniciativa (Ecos `_applyInitiative`): primer golpe
  /// salta la fase enemiga de la ronda 1; emboscada pone a la más fuerte
  /// primero.
  void start() {
    round = 1;
    if (firstStrike) {
      for (final w in wild) {
        acted.add(w.id);
      }
      _beginPlayerPhase();
    } else {
      // La más fuerte (rapidez, luego nivel) va primero.
      var best = 0;
      for (var i = 1; i < wild.length; i++) {
        final a = wild[i], b = wild[best];
        if (a.speed > b.speed || (a.speed == b.speed && a.level > b.level)) {
          best = i;
        }
      }
      if (best != 0) wild.insert(0, wild.removeAt(best));
      playerPhase = false;
      events.add(const BattleEvent(EventKind.enemyPhase));
    }
  }

  /// Un jugador entra (Ecos `join`): actúa desde la próxima fase de
  /// jugadores.
  bool join(String player, Combatant creature) {
    if (result != null || party.containsKey(player)) return false;
    party[player] = creature;
    if (playerPhase) acted.add(player);
    events.add(BattleEvent(EventKind.joined, actor: creature.id, text: player));
    return true;
  }

  /// Un jugador sale (Ecos `leave`): siempre se puede.
  void leave(String player) {
    final c = party.remove(player);
    if (c == null) return;
    acted.remove(player);
    events.add(BattleEvent(EventKind.left, actor: c.id, text: player));
    _checkEnd();
    if (result == null && playerPhase && pending.isEmpty) _endPlayerPhase();
  }

  // ── Fase enemiga ────────────────────────────────────────────────────

  /// El turno de la próxima salvaje. Devuelve la amenaza al jugador si la
  /// técnica apunta a uno (la resuelve [resolveThreat]); null si actuó
  /// sola o si la fase terminó (entonces empieza la de jugadores).
  Threat? nextEnemy() {
    _checkEnd();
    if (result != null || playerPhase) return null;
    for (final w in wild) {
      if (acted.contains(w.id)) continue;
      acted.add(w.id);
      if (w.tired) continue;
      if (!_beginTurn(w)) return null;
      return _enemyAct(w);
    }
    _beginPlayerPhase();
    return null;
  }

  /// Si en esta fase enemiga queda alguna salvaje por actuar.
  bool get enemyPending =>
      !playerPhase && wild.any((w) => !acted.contains(w.id) && !w.tired);

  Threat? _enemyAct(Combatant w) {
    final r = math.Random(seed * 7919 + round * 131 + wild.indexOf(w));
    final targets = [
      for (final c in party.values)
        if (!c.tired) c,
    ];
    final players = party.keys.toList();
    // Al jugador: 30 % si tiene Pulso y hay jugadores dentro.
    final el = w.elements.first;
    if (players.isNotEmpty && w.pulse >= 1 && r.nextDouble() < 0.3) {
      final t = Techniques.atPlayer(el);
      w.pulse -= t.pulse;
      final p = players[r.nextInt(players.length)];
      events.add(
        BattleEvent(EventKind.threat, actor: w.id, technique: t.id, text: p),
      );
      return Threat(w.id, p, t.id);
    }
    if (targets.isEmpty) return null;
    final load = w.loadout;
    final affordable = [
      for (final t in load)
        if (t.pulse <= w.pulse && !(t.kind == TechniqueKind.charge && w.sunk))
          t,
    ];
    Technique tech;
    if (affordable.length > 1 && r.nextDouble() < 0.5) {
      affordable.sort((a, b) => b.pulse.compareTo(a.pulse));
      tech = affordable.first;
    } else {
      tech = affordable.isEmpty ? load.first : affordable.first;
    }
    targets.sort((a, b) => (a.hp / a.maxHp).compareTo(b.hp / b.maxHp));
    final target = r.nextDouble() < 0.5
        ? targets.first
        : targets[r.nextInt(targets.length)];
    _useTechnique(w, tech, target);
    return null;
  }

  /// El golpe de una amenaza llegó (o no) al jugador ([hit]).
  void resolveThreat(Threat t, {required bool hit}) {
    final c = party[t.player];
    if (hit) {
      // Pierde algo de vida (lo aplica su PC) y su compañera 1 de Pulso.
      if (c != null) c.pulse = math.max(0, c.pulse - 1);
      events.add(
        BattleEvent(
          EventKind.playerHit,
          actor: t.wild,
          technique: t.technique,
          text: t.player,
        ),
      );
    } else {
      events.add(BattleEvent(EventKind.dodged, actor: t.wild, text: t.player));
    }
  }

  // ── Fase de jugadores ───────────────────────────────────────────────

  void _beginPlayerPhase() {
    playerPhase = true;
    for (final p in party.keys) {
      acted.remove(p);
    }
    events.add(const BattleEvent(EventKind.playerPhase));
    for (final e in party.entries) {
      if (e.value.tired) continue;
      if (!_beginTurn(e.value)) acted.add(e.key);
    }
    _checkEnd();
    if (result == null && pending.isEmpty && party.isNotEmpty) {
      _endPlayerPhase();
    }
  }

  void _endPlayerPhase() {
    // Ecos: la vulnerabilidad de las salvajes baja al final de cada
    // turno de jugadores.
    for (final w in wild) {
      if (w.vulnerable > 0) {
        w.vulnerable--;
        if (w.vulnerable == 0) {
          w.breakGauge = 0;
          w.breaks++;
        }
      }
    }
    playerPhase = false;
    round++;
    acted.clear();
    events.add(const BattleEvent(EventKind.enemyPhase));
  }

  /// Un comando de [player]. El primero que elige actúa primero; lo que
  /// no toca se descarta (devuelve false).
  bool command(String player, BattleCommand cmd) {
    if (result != null || !playerPhase) return false;
    if (acted.contains(player)) return false;
    final c = party[player];
    if (c == null) return false;
    switch (cmd) {
      case UseTechnique(:final index, :final target):
        if (c.tired) return false;
        final load = c.loadout;
        if (index < 0 || index >= load.length) return false;
        final t = load[index];
        if (t.pulse > c.pulse) return false;
        if (t.kind == TechniqueKind.charge && c.sunk) return false;
        final b = _wildTarget(target);
        if (b == null) return false;
        c.guardStreak = false;
        _useTechnique(c, t, b);
      case Defend():
        if (c.tired) return false;
        c.gainPulse(c.guardStreak ? 1 : 2);
        c.defending = true;
        c.guardStreak = true;
        events.add(BattleEvent(EventKind.defend, actor: c.id));
      case SwitchCreature(:final creature):
        creature.pulse = math.max(Combatant.pulseStart, c.pulse);
        party[player] = creature;
        events.add(
          BattleEvent(
            EventKind.switched,
            actor: creature.id,
            target: c.id,
            text: player,
          ),
        );
      case ShootBow(:final target):
        final b = _wildTarget(target);
        if (b == null) return false;
        _addBreak(b, 3, canBreak: false);
        events.add(
          BattleEvent(EventKind.bow, actor: c.id, target: b.id, text: player),
        );
      case EndTurn():
        events.add(BattleEvent(EventKind.endTurn, actor: c.id, text: player));
    }
    acted.add(player);
    _checkEnd();
    if (result == null && pending.isEmpty) _endPlayerPhase();
    return true;
  }

  /// Tiempo agotado: los que faltan se defienden solos (Pulso +1, sin
  /// racha).
  void timeout() {
    if (!playerPhase || result != null) return;
    for (final p in pending) {
      final c = party[p]!;
      if (!c.tired) {
        c.defending = true;
        c.guardStreak = false;
        c.gainPulse();
      }
      acted.add(p);
      events.add(BattleEvent(EventKind.timeout, actor: c.id, text: p));
    }
    _checkEnd();
    if (result == null) _endPlayerPhase();
  }

  Combatant? _wildTarget(String? id) {
    if (id != null) {
      for (final w in wild) {
        if (w.id == id && !w.tired) return w;
      }
    }
    for (final w in wild) {
      if (!w.tired) return w;
    }
    return null;
  }

  // ── Turno, golpes, estados y quiebre ────────────────────────────────

  /// Empieza el turno de [c] (Ecos `_beginTurn`). Devuelve si puede actuar.
  bool _beginTurn(Combatant c) {
    c.defending = false;
    c.gainPulse();
    // Estados.
    final burn = c.statuses[Status.burn] ?? 0;
    final spores = c.statuses[Status.spores] ?? 0;
    final dot = (burn > 0 ? burn : 0) + (spores > 0 ? spores : 0);
    if (dot > 0) _damage(c, dot.toDouble(), '');
    _decay(c, Status.burn);
    _decay(c, Status.spores);
    _decay(c, Status.wet);
    _decay(c, Status.charged);
    final light = c.statuses[Status.light] ?? 0;
    if (light > 0) {
      c.hp = math.min(c.maxHp.toDouble(), c.hp + 2);
      _decay(c, Status.light);
    }
    if (c.mudImmune > 0) c.mudImmune--;
    // Quiebre: decae 10 %; la fisurada que llega a su turno vuelve al 50 %.
    if (c.side == Side.wild) {
      if (c.fissured) {
        c.fissured = false;
        c.breakGauge = 0.5 * c.breakMax;
      } else if (c.vulnerable == 0) {
        c.breakGauge = math.max(0, c.breakGauge - 0.1 * c.breakMax);
      }
    } else {
      c.breakGauge = math.max(0, c.breakGauge - 0.1 * c.breakMax);
      if (c.vulnerable > 0) c.vulnerable--;
    }
    if (c.tired) return false;
    // Pierde el turno: quebrada, aturdida o con 5 de Enlodado.
    var lose = false;
    if (c.breakSkip) {
      c.breakSkip = false;
      lose = true;
    }
    if ((c.statuses[Status.stun] ?? 0) > 0) {
      c.statuses.remove(Status.stun);
      lose = true;
    }
    if ((c.statuses[Status.mud] ?? 0) >= 5) {
      c.statuses.remove(Status.mud);
      c.brittle = true;
      c.mudImmune = 2;
      lose = true;
    }
    if (lose) events.add(BattleEvent(EventKind.lostTurn, actor: c.id));
    return !lose;
  }

  void _decay(Combatant c, Status s) {
    final v = c.statuses[s];
    if (v == null) return;
    if (v <= 1) {
      c.statuses.remove(s);
    } else {
      c.statuses[s] = v - 1;
    }
  }

  void _addStatus(Combatant c, Status s, [int n = 1]) {
    if (s == Status.mud && c.mudImmune > 0) return;
    final cap = Elements.cap(s);
    if (Elements.timed(s)) {
      c.statuses[s] = cap;
    } else {
      c.statuses[s] = math.min(cap, (c.statuses[s] ?? 0) + n);
    }
  }

  List<Combatant> _sideOf(Combatant c) =>
      c.side == Side.wild ? wild : party.values.toList();

  void _useTechnique(Combatant user, Technique t, Combatant target) {
    user.pulse -= t.pulse;
    if (t.kind == TechniqueKind.basic) user.gainPulse();
    events.add(
      BattleEvent(
        EventKind.technique,
        actor: user.id,
        target: target.id,
        technique: t.id,
      ),
    );
    var pulsed = false;
    final targets = t.kind == TechniqueKind.area
        ? [
            for (final o in _sideOf(target))
              if (!o.tired) o,
          ]
        : [target];
    for (final b in targets) {
      final bonus = _hit(user, t, b);
      if (bonus && !pulsed) {
        pulsed = true;
        user.gainPulse();
      }
    }
  }

  /// Un golpe. Devuelve si fue a una debilidad o hizo reacción.
  bool _hit(Combatant user, Technique t, Combatant b) {
    final reaction = Elements.reaction(t.element, b.statuses);
    final aff = Elements.affinity(t.element, b.elements);
    var mult = aff;
    if (waterZone) {
      if (t.element == CreatureElement.water) mult *= 1.25;
      if (t.element == CreatureElement.fire) mult *= 0.75;
    }
    if (b.vulnerable > 0) mult *= b.side == Side.wild ? 1.5 : 1.25;
    if (b.defending) mult *= 0.5;
    if (b.brittle && t.physical) {
      mult *= 1.5;
      b.brittle = false;
    }
    if (reaction == Reaction.storm || reaction == Reaction.bake) mult *= 1.5;
    final dmg = math.max(
      1.0,
      (user.atk * t.power * mult * (1 - b.defensePercent)).roundToDouble(),
    );
    _damage(b, dmg, user.id, technique: t.id);
    // Reacción.
    if (reaction != null) {
      events.add(
        BattleEvent(
          EventKind.reaction,
          actor: user.id,
          target: b.id,
          text: reaction.label,
        ),
      );
      switch (reaction) {
        case Reaction.storm:
          b.statuses.remove(Status.wet);
          b.statuses[Status.stun] = 1;
        case Reaction.mudlock:
          b.statuses.remove(Status.wet);
          if (b.mudImmune == 0) b.statuses[Status.mud] = 5;
        case Reaction.bake:
          b.statuses.remove(Status.mud);
        case Reaction.shortCircuit:
          b.statuses.remove(Status.charged);
          final side = _sideOf(b);
          final i = side.indexOf(b);
          for (var k = 1; k < side.length; k++) {
            final o = side[(i + k) % side.length];
            if (o.tired) continue;
            _damage(o, (dmg * 0.5).roundToDouble(), user.id);
            _addStatus(o, Status.wet);
            break;
          }
        case Reaction.blast:
        case Reaction.combustion:
          final s = reaction == Reaction.blast ? Status.spores : Status.burn;
          final stacks = b.statuses.remove(s) ?? 0;
          final k = aff > 1 ? 1.25 : (aff < 1 ? 0.5 : 1.0);
          final boom = math.min(
            0.7 * b.maxHp,
            (b.maxHp * 0.025 * stacks * k).roundToDouble(),
          );
          if (boom > 0) {
            _damage(b, boom, user.id);
            for (final o in _sideOf(b)) {
              if (!identical(o, b) && !o.tired) {
                _damage(o, (boom * 0.3).roundToDouble(), user.id);
              }
            }
          }
      }
    }
    // Estado del elemento (tras la reacción).
    final s = Elements.statusOf(t.element);
    if (s != null && !(reaction == Reaction.storm && s == Status.charged)) {
      if (s == Status.light) {
        // La luz marca al aliado del que la usa (cura en su turno).
        _addStatus(user, Status.light);
      } else {
        _addStatus(b, s);
      }
    }
    // Quiebre.
    if (b.side == Side.wild) {
      var pts = t.breakPoints * (aff > 1 ? 1.5 : 1);
      pts *= 1 + 0.1 * (b.statuses[Status.mud] ?? 0);
      if (reaction != null) pts += 8;
      _addBreak(b, pts, canBreak: t.breaks);
    } else {
      var fill = 10 + 0.6 * (dmg / b.maxHp * 100);
      if (b.defending) fill *= 0.5;
      b.breakGauge += fill;
      if (b.breakGauge >= b.breakMax) {
        b.breakGauge = 0;
        b.breakSkip = true;
        b.vulnerable = 2;
        b.breaks++;
        events.add(BattleEvent(EventKind.broken, target: b.id));
      }
    }
    return aff > 1 || reaction != null;
  }

  void _addBreak(Combatant b, double pts, {required bool canBreak}) {
    if (b.tired || b.vulnerable > 0) return;
    if (b.fissured) {
      if (canBreak) {
        b.fissured = false;
        b.breakSkip = true;
        b.vulnerable = 2;
        events.add(BattleEvent(EventKind.broken, target: b.id));
      }
      return;
    }
    b.breakGauge = ((b.breakGauge + pts) * 10).roundToDouble() / 10;
    if (b.breakGauge >= b.breakMax) {
      b.breakGauge = b.breakMax;
      b.fissured = true;
      events.add(BattleEvent(EventKind.fissure, target: b.id));
    }
  }

  void _damage(Combatant b, double dmg, String from, {String technique = ''}) {
    if (b.tired) return;
    b.hp = math.max(0, b.hp - dmg);
    events.add(
      BattleEvent(
        EventKind.hit,
        actor: from,
        target: b.id,
        technique: technique,
        amount: dmg,
      ),
    );
    if (b.tired) {
      b.statuses.clear();
      events.add(BattleEvent(EventKind.tired, target: b.id));
    }
  }

  void _checkEnd() {
    if (result != null) return;
    if (wild.every((w) => w.tired)) {
      result = BattleResult.victory;
    } else if (party.isEmpty) {
      result = BattleResult.empty;
    } else if (party.values.every((c) => c.tired)) {
      result = BattleResult.defeat;
    }
    if (result != null) {
      events.add(BattleEvent(EventKind.end, text: result!.name));
    }
  }

  /// Revisa el fin (tras daños de estados o salidas).
  void checkEnd() => _checkEnd();

  // ── Sala ───────────────────────────────────────────────────────────

  Map<String, Object?> toJson() => {
    'z': zoneId,
    'w': [for (final w in wild) w.toJson()],
    'p': {for (final e in party.entries) e.key: e.value.toJson()},
    'fs': firstStrike,
    'wz': waterZone,
    'sd': seed,
    'r': round,
    'pp': playerPhase,
    'ac': acted.toList(),
    if (result != null) 're': result!.index,
  };

  factory PhaseBattle.fromJson(Map<String, Object?> j) {
    final b = PhaseBattle(
      zoneId: (j['z']! as num).toInt(),
      wild: [
        for (final w in (j['w']! as List))
          Combatant.fromJson((w as Map).cast<String, Object?>()),
      ],
      firstStrike: j['fs'] == true,
      waterZone: j['wz'] == true,
      seed: (j['sd'] as num?)?.toInt() ?? 1,
    );
    // El constructor recalcula la base: se restaura la que viajó.
    final ws = j['w']! as List;
    for (var i = 0; i < b.wild.length; i++) {
      b.wild[i].breakBase = ((ws[i] as Map)['bb']! as num).toDouble();
    }
    for (final e in ((j['p'] as Map?) ?? const {}).entries) {
      b.party[e.key as String] = Combatant.fromJson(
        (e.value as Map).cast<String, Object?>(),
      );
    }
    b
      ..round = (j['r']! as num).toInt()
      ..playerPhase = j['pp'] == true
      ..acted.addAll((j['ac']! as List).cast<String>());
    final re = j['re'] as num?;
    if (re != null) b.result = BattleResult.values[re.toInt()];
    return b;
  }
}
