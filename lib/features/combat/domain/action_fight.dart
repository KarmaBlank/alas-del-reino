import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../cooking/domain/cooking.dart';
import '../../creatures/domain/creature_family.dart';
import 'body_contact.dart';
import 'combatant.dart';
import 'elements.dart';
import 'melee.dart';
import 'mount_guard.dart';
import 'mount_moves.dart';
import 'posture.dart';
import 'spells.dart';
import 'techniques.dart';
import 'wild_moves.dart';

/// En qué anda el cerebro de una criatura en la pelea (`combate.md` §8.2,
/// §7.2).
enum BrainState {
  approach,
  windup,
  strike,
  recover,
  circle,
  staggered,
  tired,
  ability,
  evade,
}

/// Cómo terminó.
enum FightResult { victory, defeat }

/// Lo que pasó en un paso (efectos, HUD y la sala).
enum FightEventKind {
  /// Una criatura prepara un golpe ([target], [at] = la marca).
  windup,

  /// El golpe cae ([value] = peso; [text] = técnica o '').
  impact,

  /// La preparación se cortó (tambaleada).
  interrupt,

  /// Alguien recibió daño ([value]).
  hit,

  /// Una reacción de elementos ([text] = su nombre).
  reaction,

  /// Postura llena: quebrada.
  broken,

  /// Tambaleada [value] s.
  staggered,

  /// Aguante 0: cansada.
  tired,

  /// Una habilidad soltada ([text] = técnica; [value] 1 si fue combo).
  ability,

  /// Un parry del jugador [actor] contra [target].
  parry,

  /// La montura de [actor] se cansó: el jugador se baja.
  dismount,

  joined,
  left,
  end,
}

class FightEvent {
  FightEvent(this.kind, {this.actor = '', this.target = '', this.at, this.value = 0, this.text = ''});

  final FightEventKind kind;
  final String actor, target, text;
  final Vector3? at;
  final double value;

  Map<String, Object> toJson() => {
    'k': kind.index,
    if (actor.isNotEmpty) 'a': actor,
    if (target.isNotEmpty) 't': target,
    if (at != null) 'p': [at!.x, at!.y, at!.z],
    if (value != 0) 'v': value,
    if (text.isNotEmpty) 'x': text,
  };

  factory FightEvent.fromJson(Map<String, Object?> j) {
    final p = j['p'] as List?;
    return FightEvent(
      FightEventKind.values[(j['k']! as num).toInt()],
      actor: j['a'] as String? ?? '',
      target: j['t'] as String? ?? '',
      at: p == null
          ? null
          : Vector3(
              (p[0] as num).toDouble(),
              (p[1] as num).toDouble(),
              (p[2] as num).toDouble(),
            ),
      value: (j['v'] as num?)?.toDouble() ?? 0,
      text: j['x'] as String? ?? '',
    );
  }
}

/// Una criatura en la pelea: sus stats ([c]), dónde está (la escribe el
/// controlador cada cuadro) y lo que su cerebro pide ([goal], [look],
/// [speed], [crouch]).
class Fighter {
  Fighter(this.c, {this.size = 1, this.owner = ''})
    : posture = WildPosture(c.level);

  final Combatant c;
  final double size;

  /// Dueño (compañeras): id del jugador.
  final String owner;

  final WildPosture posture;

  // Lo que escribe el controlador.
  final Vector3 pos = Vector3.zero();
  double runSpeed = 4;

  /// La monta su dueño: el cerebro no corre, pelea con sus clics (§9).
  bool ridden = false;

  // Lo que pide el cerebro.
  final Vector3 goal = Vector3.zero();
  final Vector3 look = Vector3.zero();
  double speed = 3;
  bool crouch = false;

  // El cerebro.
  BrainState state = BrainState.approach;
  double timer = 0;
  String? target;

  /// Punto del golpe (zarpazo) o la marca (técnica).
  final Vector3 aim = Vector3.zero();

  /// Este ataque es una técnica de su elemento (cierra cada vuelta del
  /// patrón, §18.2).
  bool technique = false;
  int attacks = 0;

  /// Sus ataques propios, en orden (§18.2).
  late final List<WildMove> pattern = WildMoves.patternOf(c.species, size);

  /// El ataque que viene (o el que prepara).
  WildMove get move => pattern[attacks % (pattern.length + 1) % pattern.length];

  /// Le toca la técnica de su elemento: después de cada vuelta.
  bool get techniqueNext =>
      c.elements.isNotEmpty && attacks % (pattern.length + 1) == pattern.length;

  /// El último ataque que soltó (para resolverlo contra el jugador). Sale
  /// de [attacks]: igual en todas las PCs.
  WildMove get lastMove {
    final i = (attacks - 1) % (pattern.length + 1);
    return pattern[i < pattern.length ? i : 0];
  }

  /// Va en plena embestida o salto: el golpe se resuelve al llegar.
  bool lunging = false;

  /// La salvaje de ritmo de `--prueba` (F8, §18.10): no se mueve de
  /// [home] y muerde de frente con ritmo fijo, contado en [rhythmT]
  /// desde que aparece.
  bool rhythm = false;
  double rhythmT = 0;
  final Vector3 home = Vector3.zero();

  /// Hasta dónde llega el ataque que viene.
  double get moveRange => move.rangeFor(reach);

  /// Cuánto tarda en llegar al golpear (§18.8): la mordida y el zarpazo
  /// son un tirón corto; la embestida y el salto, una carrera.
  double get lungeTime =>
      lastMove.dash > 0 ? ActionFight.dashTime : ActionFight.biteTime;

  /// Lo más cerca que se pone de su blanco (§18.2: no se pega).
  double get minGap => radius + 0.6;

  /// Dónde frena al dar su golpe (§18.6): a su alcance, no encima, para
  /// que el jugador le siga viendo la cabeza.
  double get strikeGap => math.max(moveRange * 0.85, minGap);

  /// Hasta dónde se lanza al golpear (§18.8, §18.10): se frena en el
  /// contacto, a su radio + el del jugador (no lo atraviesa); su cabeza o
  /// garra llega igual y lo empuja.
  double get touchGap => radius + BodyContact.playerRadius + 0.05;

  /// Lo mismo contra el jugador, que tiene su cuerpo real: la meta va más
  /// cerca y la pantalla frena cuando lo que se ve lo toca
  /// (`golpes_reales.md` §3.6).
  double get playerTouchGap =>
      radius * 0.4 + BodyContact.playerRadius + 0.05;

  /// Lo que alcanza su parte que golpea, desde su centro (§18.8).
  double get contactReach => radius + 0.45 * reach * lastMove.reach;

  /// Atención por blanco (§8.1): `j:id` del jugador o el id de una
  /// compañera.
  final Map<String, double> attention = {};

  double stagger = 0;

  /// Se encoge tras un débil (§4.2): para como tambaleada pero no cuenta
  /// para el ×1,5 ni para los combos.
  double flinch = 0;

  /// Quebrada (§4.1): ×1,5 y el fuerte es golpe decisivo.
  double broken = 0;

  /// Expuesta tras una habilidad (§7.3): ×1,3 a los golpes del jugador.
  double exposed = 0;

  /// La tambaleó un jugador (parry, fuerte o flecha a tope): combo.
  bool openByPlayer = false;

  /// Lenta por la Lanza de hielo (s, §17.6): corre ×0,6.
  double slow = 0;

  /// Vigor (s, §17.6): +20 % de daño; [boostNext] ×1,5 a su próxima Q.
  double vigor = 0;
  bool boostNext = false;

  // Compañeras.
  double charge = 0;
  double chargeRate = 1;
  double basicCd = 0, secondCd = 0, dodgeCd = 0;

  /// Reloj de los estados por pilas (cada 2 s).
  double dotClock = 0;

  /// Tiempos de los estados que duran segundos.
  final Map<Status, double> timed = {};

  bool get tired => c.tired;
  bool get wild => c.side == Side.wild;
  String get id => c.id;

  /// Radio del cuerpo (para golpes y flechas).
  double get radius => 0.4 + 0.5 * size;

  /// Rapidez relativa (§8.4): escala los tiempos del cerebro.
  double get rel => (c.speed / 8).clamp(0.75, 1.3);

  /// Alcance del zarpazo.
  double get reach => 1.4 + 0.6 * size;

  Map<String, Object?> toJson() => {
    'c': c.toJson(),
    'sz': size,
    'o': owner,
    'po': posture.toJson(),
    'r': ridden,
    'st': state.index,
    'ti': timer,
    'tg': target,
    'am': [aim.x, aim.y, aim.z],
    // La meta del cuerpo: el dueño de una compañera la mueve en su PC
    // hacia donde el anfitrión la piensa (§11).
    'gl': [goal.x, goal.y, goal.z],
    'lk': [look.x, look.y, look.z],
    'sp': speed,
    'cu': crouch,
    'te': technique,
    'at': attacks,
    if (lunging) 'lg': 1,
    if (rhythm) 'rh': rhythmT,
    if (rhythm) 'hm': [home.x, home.y, home.z],
    'sg': stagger,
    'br': broken,
    'ex': exposed,
    'op': openByPlayer,
    if (slow > 0) 'sl': slow,
    if (vigor > 0) 'vg': vigor,
    if (boostNext) 'bn': 1,
    'ch': charge,
    'cr': chargeRate,
    'tm': {for (final e in timed.entries) '${e.key.index}': e.value},
  };

  factory Fighter.fromJson(Map<String, Object?> j) {
    final f = Fighter(
      Combatant.fromJson((j['c']! as Map).cast<String, Object?>()),
      size: (j['sz'] as num?)?.toDouble() ?? 1,
      owner: j['o'] as String? ?? '',
    );
    f.posture.readJson((j['po'] as Map?)?.cast<String, Object?>() ?? const {});
    final am = (j['am'] as List?) ?? const [0, 0, 0];
    f
      ..ridden = j['r'] == true
      ..state = BrainState.values[(j['st'] as num?)?.toInt() ?? 0]
      ..timer = (j['ti'] as num?)?.toDouble() ?? 0
      ..target = j['tg'] as String?
      ..technique = j['te'] == true
      ..attacks = (j['at'] as num?)?.toInt() ?? 0
      ..lunging = j['lg'] != null
      ..rhythm = j['rh'] != null
      ..rhythmT = (j['rh'] as num?)?.toDouble() ?? 0
      ..stagger = (j['sg'] as num?)?.toDouble() ?? 0
      ..broken = (j['br'] as num?)?.toDouble() ?? 0
      ..exposed = (j['ex'] as num?)?.toDouble() ?? 0
      ..openByPlayer = j['op'] == true
      ..slow = (j['sl'] as num?)?.toDouble() ?? 0
      ..vigor = (j['vg'] as num?)?.toDouble() ?? 0
      ..boostNext = j['bn'] != null
      ..charge = (j['ch'] as num?)?.toDouble() ?? 0
      ..chargeRate = (j['cr'] as num?)?.toDouble() ?? 1;
    f.aim.setValues(
      (am[0] as num).toDouble(),
      (am[1] as num).toDouble(),
      (am[2] as num).toDouble(),
    );
    final hm = j['hm'] as List?;
    if (hm != null) {
      f.home.setValues(
        (hm[0] as num).toDouble(),
        (hm[1] as num).toDouble(),
        (hm[2] as num).toDouble(),
      );
    }
    final gl = (j['gl'] as List?) ?? am;
    f.goal.setValues(
      (gl[0] as num).toDouble(),
      (gl[1] as num).toDouble(),
      (gl[2] as num).toDouble(),
    );
    final lk = (j['lk'] as List?) ?? am;
    f.look.setValues(
      (lk[0] as num).toDouble(),
      (lk[1] as num).toDouble(),
      (lk[2] as num).toDouble(),
    );
    f
      ..speed = (j['sp'] as num?)?.toDouble() ?? 3
      ..crouch = j['cu'] == true;
    final tm = (j['tm'] as Map?) ?? const {};
    for (final e in tm.entries) {
      f.timed[Status.values[int.parse(e.key as String)]] = (e.value as num)
          .toDouble();
    }
    return f;
  }
}

/// Un jugador dentro de la pelea.
class FightPlayer {
  FightPlayer(this.id);
  final String id;
  final Vector3 pos = Vector3.zero();

  /// Su criatura de la pelea (id del combatiente) o null.
  String? creature;
  bool mounted = false;

  /// Segundos sin poder cambiar de criatura (§7.1).
  double swapLock = 0;

  /// La última salvaje que golpeó y hace cuánto (§7.2).
  String? lastHit;
  double sinceHit = 99;

  String get key => 'j:$id';

  Map<String, Object?> toJson() => {
    'id': id,
    'p': [pos.x, pos.y, pos.z],
    'c': creature,
    'm': mounted,
    'sl': swapLock,
  };

  factory FightPlayer.fromJson(Map<String, Object?> j) {
    final p = (j['p'] as List?) ?? const [0, 0, 0];
    return FightPlayer(j['id']! as String)
      ..pos.setValues(
        (p[0] as num).toDouble(),
        (p[1] as num).toDouble(),
        (p[2] as num).toDouble(),
      )
      ..creature = j['c'] as String?
      ..mounted = j['m'] == true
      ..swapLock = (j['sl'] as num?)?.toDouble() ?? 0;
  }
}

/// Un golpe del jugador a una salvaje (arma, flecha), ya con el arco del
/// arma resuelto por quien lo dio (`combate.md` §11: cada PC decide lo
/// suyo).
class PlayerHit {
  const PlayerHit({
    required this.base,
    this.mult = 1,
    this.poise = 1,
    this.heavy = false,
    this.charge = 0,
    this.burn = false,
    this.arrow = false,
    this.twoHand = false,
    this.spell,
  });

  /// Daño base (arma × complemento).
  final double base;

  /// Multiplicador del golpe (combo, fuerte).
  final double mult;
  final double poise;
  final bool heavy;
  final double charge;
  final bool burn;
  final bool arrow;

  /// Del mandoble: su fuerte tambalea más (§17.2).
  final bool twoHand;

  /// Un hechizo de daño (§17.6): su id; trae su efecto.
  final String? spell;

  Map<String, Object> toJson() => {
    'b': base,
    'm': mult,
    'p': poise,
    if (heavy) 'h': 1,
    if (charge != 0) 'c': charge,
    if (burn) 'f': 1,
    if (arrow) 'a': 1,
    if (twoHand) 'd': 1,
    's': ?spell,
  };

  /// El mismo golpe con el daño ×[damage] y el desequilibrio ×[poise]
  /// (la parte del cuerpo que tocó, `combate.md` §18.12).
  PlayerHit scaled(double damage, double poise) => PlayerHit(
    base: base,
    mult: mult * damage,
    poise: this.poise * poise,
    heavy: heavy,
    charge: charge,
    burn: burn,
    arrow: arrow,
    twoHand: twoHand,
    spell: spell,
  );

  factory PlayerHit.fromJson(Map<String, Object?> j) => PlayerHit(
    base: (j['b'] as num?)?.toDouble() ?? 0,
    mult: (j['m'] as num?)?.toDouble() ?? 1,
    poise: (j['p'] as num?)?.toDouble() ?? 1,
    heavy: j['h'] != null,
    charge: (j['c'] as num?)?.toDouble() ?? 0,
    burn: j['f'] != null,
    arrow: j['a'] != null,
    twoHand: j['d'] != null,
    spell: j['s'] as String?,
  );
}

/// La pelea en tiempo real de una zona (`combate.md` §7–§9). Dart puro,
/// a paso fijo y serializable. El controlador escribe posiciones, lee
/// [Fighter.goal] para mover los cuerpos, resuelve lo del jugador (su
/// arma, su guardia) y avisa con [playerHit] y [guardOutcome].
class ActionFight {
  ActionFight({
    required this.zoneId,
    required List<Fighter> wild,
    this.ambush = false,
    this.waterZone = false,
    this.seed = 1,
  }) : _rng = seed == 0 ? 1 : seed.abs() {
    for (final f in wild) {
      fighters[f.id] = f;
    }
  }

  final int zoneId;
  final bool ambush, waterZone;
  final int seed;
  int _rng;

  final Map<String, Fighter> fighters = {};
  final Map<String, FightPlayer> players = {};

  /// Lo que comieron las criaturas de cada jugador (`pesca_y_cocina.md`
  /// §6.5): ataque y aguante, por dueño. Vale en cualquier pelea que
  /// surja mientras dure; lo pone el controlador (y el coop, `f6comida`).
  Map<String, FightMeal> meals = {};

  FightMeal _mealOf(Fighter f) =>
      f.wild ? FightMeal.none : (meals[f.owner] ?? FightMeal.none);
  final List<FightEvent> events = [];
  FightResult? result;
  double time = 0;

  /// El primer golpe del jugador aún no cayó (primer golpe, §2).
  bool firstStrikePending = true;

  // ── Números (§7, §8) ──
  static const abilityFillTime = 14.0;
  static const chargeOwnHit = 0.08, chargePlayerHit = 0.05;
  static const chargeParry = 0.15, chargeReaction = 0.10;
  static const comboMult = 1.5, exposedMult = 1.3, exposedTime = 3.0;
  static const comboStagger = 2.5, abilityStagger = 1.0, abilityDelay = 0.5;
  static const parryStagger = 1.2, firstStrikeStagger = 0.6;

  /// Un débil cuerpo a cuerpo que conecta la hace encogerse (§4.2):
  /// interrumpe su preparación.
  static const lightFlinch = 0.15;
  static const maxWindingOnTarget = 2;
  static const switchMargin = 1.3, attentionDecay = 0.9;
  static const evadeChance = 0.25;
  static const techniqueRange = 10.0, markRadius = 2.0;
  static const swapLockTime = 8.0;
  static const strikeTime = 0.2;

  /// Lo que dura el lanzarse de la embestida o el salto (§18.2).
  static const dashTime = 0.35, biteTime = 0.18;

  /// La salvaje de ritmo (F8, §18.10): un golpe cada [rhythmPeriod] s
  /// exactos desde que aparece, con [rhythmWindup] s de preparación.
  static const rhythmPeriod = 2.5, rhythmWindup = 0.8;

  /// Alcance de la mordida de la de ritmo desde su centro (u): llega a
  /// quien está a 3 u delante sin moverse de su sitio (§18.10).
  /// Cuánto se corre de lado al rondarte (u): poco, para no rodearte.
  static const circleSide = 0.3;

  /// La de ritmo se queda a esto de ti (u) y se reacomoda si la
  /// distancia cambia más de [rhythmSlack] (§18.15).
  static const rhythmGap = 3.0, rhythmSlack = 0.75;

  static const rhythmReach = 3.6;

  /// Rapidez con la que vuelve a su sitio si la sacaron (u/s).
  static const rhythmReturn = 6.0;

  Iterable<Fighter> get wild => fighters.values.where((f) => f.wild);
  Iterable<Fighter> get party => fighters.values.where((f) => !f.wild);

  int get wildLevels => wild.fold(0, (s, f) => s + f.c.level);

  double _rand() {
    _rng = (_rng * 1103515245 + 12345) & 0x7fffffff;
    return _rng / 0x7fffffff;
  }

  /// Daño de una salvaje al jugador (§8.3), sin armadura ni bloqueo.
  static double playerDamage(int level, double weight) =>
      (5 + 1.8 * level) * weight;

  // ── Entrar, salir y cambiar ──────────────────────────────────────────

  /// [player] entra (con su criatura si la trae). Devuelve false si ya
  /// estaba o la pelea terminó.
  bool join(String player, {Fighter? creature, bool mounted = false}) {
    if (result != null || players.containsKey(player)) return false;
    final p = players[player] = FightPlayer(player);
    if (creature != null) {
      fighters[creature.id] = creature;
      creature.ridden = mounted;
      p
        ..creature = creature.id
        ..mounted = mounted;
    }
    events.add(FightEvent(FightEventKind.joined, actor: player));
    return true;
  }

  /// [player] sale (con su criatura).
  void leave(String player) {
    final p = players.remove(player);
    if (p == null) return;
    if (p.creature != null) fighters.remove(p.creature);
    for (final w in wild) {
      w.attention.remove(p.key);
      if (p.creature != null) w.attention.remove(p.creature);
      if (w.target == p.key || w.target == p.creature) _retarget(w);
    }
    events.add(FightEvent(FightEventKind.left, actor: player));
    if (players.isEmpty) _end(FightResult.defeat);
  }

  /// V en la pelea (§7.1): cambia la criatura de [player] por [next]
  /// (null: la guarda). Devuelve false si está bloqueado.
  bool swapCreature(String player, Fighter? next, {bool mounted = false}) {
    final p = players[player];
    if (p == null || p.swapLock > 0) return false;
    if (p.creature != null) fighters.remove(p.creature);
    p
      ..creature = null
      ..mounted = false;
    if (next != null) {
      next.charge = 0;
      next.ridden = mounted;
      fighters[next.id] = next;
      p
        ..creature = next.id
        ..mounted = mounted
        ..swapLock = swapLockTime;
    }
    return true;
  }

  /// Fighter de la criatura de [player] (null si no trae).
  Fighter? creatureOf(String player) {
    final id = players[player]?.creature;
    return id == null ? null : fighters[id];
  }

  // ── El paso ──────────────────────────────────────────────────────────

  /// Avanza un paso fijo [dt]. [simulateWild]: el anfitrión (o solo)
  /// piensa a las salvajes. [localOwner]: el jugador cuyas criaturas
  /// piensa esta PC (cada PC piensa la suya, §11).
  void step(double dt, {bool simulateWild = true, String? localOwner}) {
    if (result != null) return;
    time += dt;
    for (final p in players.values) {
      p.swapLock = math.max(0, p.swapLock - dt);
      p.sinceHit += dt;
    }
    for (final f in fighters.values.toList()) {
      if (f.tired) {
        if (f.state != BrainState.tired) _tire(f);
        _restGoal(f);
        continue;
      }
      f.stagger = math.max(0, f.stagger - dt);
      f.flinch = math.max(0, f.flinch - dt);
      f.broken = math.max(0, f.broken - dt);
      f.exposed = math.max(0, f.exposed - dt);
      f.slow = math.max(0, f.slow - dt);
      f.vigor = math.max(0, f.vigor - dt);
      if (f.stagger <= 0) f.openByPlayer = false;
      _statuses(f, dt);
      if (f.wild) {
        f.posture.step(dt);
        final decay = math.pow(attentionDecay, dt).toDouble();
        f.attention.updateAll((_, v) => v * decay);
        if (simulateWild) _wildBrain(f, dt);
        if (f.slow > 0) f.speed *= Spells.slowFactor;
      } else {
        f.basicCd = math.max(0, f.basicCd - dt);
        f.secondCd = math.max(0, f.secondCd - dt);
        f.dodgeCd = math.max(0, f.dodgeCd - dt);
        if (f.charge < 1) {
          f.charge = math.min(
            1,
            f.charge + dt / abilityFillTime * f.chargeRate,
          );
        }
        if (!f.ridden && (localOwner == null || f.owner == localOwner)) {
          _partyBrain(f, dt);
        }
      }
    }
    if (simulateWild && wild.isNotEmpty && wild.every((w) => w.tired)) {
      _end(FightResult.victory);
    }
  }

  void _end(FightResult r) {
    if (result != null) return;
    result = r;
    events.add(FightEvent(FightEventKind.end, value: r.index.toDouble()));
  }

  void _tire(Fighter f) {
    f
      ..state = BrainState.tired
      ..stagger = 0
      ..target = null;
    events.add(FightEvent(FightEventKind.tired, target: f.id, at: f.pos.clone()));
    if (!f.wild && f.ridden) {
      events.add(FightEvent(FightEventKind.dismount, actor: f.owner));
      f.ridden = false;
      final p = players[f.owner];
      if (p != null) p.mounted = false;
    }
  }

  void _restGoal(Fighter f) {
    f.goal.setFrom(f.pos);
    f
      ..speed = 1
      ..crouch = false;
  }

  // ── Estados por segundos (§7.4) ──

  void _statuses(Fighter f, double dt) {
    if (f.timed.isNotEmpty) {
      f.timed.updateAll((_, v) => v - dt);
      f.timed.removeWhere((s, v) {
        if (v > 0) return false;
        f.c.statuses.remove(s);
        return true;
      });
    }
    f.dotClock += dt;
    if (f.dotClock < 2) return;
    f.dotClock -= 2;
    final st = f.c.statuses;
    for (final s in [Status.burn, Status.spores]) {
      final n = st[s] ?? 0;
      if (n <= 0) continue;
      _damage(f, n.toDouble(), source: '');
      if (n <= 1) {
        st.remove(s);
      } else {
        st[s] = n - 1;
      }
    }
    final light = st[Status.light] ?? 0;
    if (light > 0 && !f.wild) {
      f.c.hp = math.min(f.c.maxHp.toDouble(), f.c.hp + light);
    }
  }

  void _addStatus(Fighter f, Status s, {int n = 1}) {
    final st = f.c.statuses;
    switch (s) {
      case Status.wet:
        st[s] = 1;
        f.timed[s] = 6;
      case Status.charged:
        st[s] = 1;
        f.timed[s] = 3;
      case Status.stun:
        _stagger(f, 1.5);
      case Status.mud:
        final v = (st[s] ?? 0) + n;
        if (v >= 5) {
          st.remove(s);
          _stagger(f, 2);
        } else {
          st[s] = v;
        }
      case Status.burn || Status.spores || Status.light:
        st[s] = math.min(Elements.cap(s), (st[s] ?? 0) + n);
    }
  }

  // ── Daño ─────────────────────────────────────────────────────────────

  /// Quita [amount] de aguante a [f]; suma atención a [source].
  void _damage(Fighter f, double amount, {required String source}) {
    if (f.tired || amount <= 0) return;
    // La comida le da aguante (`pesca_y_cocina.md` §6.5).
    amount *= _mealOf(f).takenScale(ridden: f.ridden);
    // Montada, el jinete la cubre (§9.2): una parte, con tope por golpe.
    if (!f.wild && f.ridden) {
      amount = MountGuard.taken(amount, f.c.maxHp.toDouble());
    }
    f.c.hp = math.max(0, f.c.hp - amount);
    // La de ritmo es para medir: nunca se cansa, se repone (§18.15).
    if (f.rhythm && f.c.hp < f.c.maxHp * 0.2) f.c.hp = f.c.maxHp.toDouble();
    if (f.wild && source.isNotEmpty) {
      final first = !f.attention.containsKey(source);
      f.attention[source] = (f.attention[source] ?? 0) + amount + (first ? 5 : 0);
    }
    events.add(
      FightEvent(
        FightEventKind.hit,
        actor: source,
        target: f.id,
        at: f.pos.clone(),
        value: amount,
      ),
    );
    if (f.tired) _tire(f);
  }

  void _stagger(Fighter f, double seconds, {bool byPlayer = false}) {
    if (f.tired || seconds <= 0) return;
    final interrupted =
        f.state == BrainState.windup || f.state == BrainState.strike;
    f.stagger = math.max(f.stagger, seconds);
    if (byPlayer) f.openByPlayer = true;
    if (f.wild || !f.ridden) {
      f
        ..state = BrainState.staggered
        ..timer = 0;
    }
    if (interrupted) {
      events.add(FightEvent(FightEventKind.interrupt, actor: f.id));
    }
    events.add(
      FightEvent(FightEventKind.staggered, target: f.id, value: seconds),
    );
  }

  /// Se encoge (§4.2): interrumpe su preparación sin abrirla.
  void _flinch(Fighter f) {
    if (f.tired || !f.wild || f.stagger > 0) return;
    final interrupted =
        f.state == BrainState.windup || f.state == BrainState.strike;
    f
      ..flinch = lightFlinch
      ..state = BrainState.staggered
      ..timer = 0;
    if (interrupted) {
      events.add(FightEvent(FightEventKind.interrupt, actor: f.id));
    }
  }

  void _poise(Fighter f, double poise, {bool byPlayer = false}) {
    if (!f.wild || f.tired) return;
    if (f.posture.add(poise)) {
      f.broken = WildPosture.brokenTime;
      _stagger(f, WildPosture.brokenTime, byPlayer: byPlayer);
      events.add(FightEvent(FightEventKind.broken, target: f.id, at: f.pos.clone()));
    }
  }

  /// Un golpe del jugador [player] a la salvaje [wildId] (§4, §5). Devuelve
  /// el daño hecho (0 si no aplica).
  double playerHit(String player, String wildId, PlayerHit h) {
    final f = fighters[wildId];
    final p = players[player];
    if (f == null || !f.wild || f.tired || result != null) return 0;
    var mult = h.mult;
    if (f.broken > 0) {
      mult *= h.heavy ? 2.0 : 1.5;
    } else if (f.stagger > 0) {
      mult *= 1.5;
    }
    if (f.exposed > 0) mult *= exposedMult;
    final spell = Spells.byId(h.spell);
    final element = spell?.element;
    Reaction? reaction;
    if (element != null) {
      mult *= Elements.affinity(element, f.c.elements);
      if (waterZone && element == CreatureElement.fire) mult *= 0.75;
      // Combinar elementos (§17.8): mojar y luego el rayo es Tormenta.
      reaction = Elements.reaction(element, f.c.statuses);
      if (reaction == Reaction.storm || reaction == Reaction.bake) mult *= 1.5;
    }
    final dmg = math
        .max(1, (h.base * mult * (1 - f.c.defensePercent)).round())
        .toDouble();
    final source = 'j:$player';
    _damage(f, dmg, source: source);
    if (h.burn) _addStatus(f, Status.burn);
    if (reaction != null) {
      _react(creatureOf(player), f, reaction, dmg, source: source);
    } else if (spell != null) {
      _spellEffect(f, spell, h.charge);
    }
    _poise(f, h.poise * (f.exposed > 0 ? 2 : 1), byPlayer: true);
    if (firstStrikePending) {
      firstStrikePending = false;
      if (!ambush) _stagger(f, firstStrikeStagger, byPlayer: true);
    }
    if (h.heavy) {
      final full = h.charge >= 0.99;
      _stagger(
        f,
        h.twoHand ? (full ? 1.4 : 0.8) : (full ? 1.0 : 0.5),
        byPlayer: true,
      );
    } else if (h.arrow && h.charge >= 0.95) {
      _stagger(f, 0.3, byPlayer: true);
    } else if (reaction != null) {
      // La reacción ya hizo lo suyo (la Tormenta tambalea).
    } else {
      _flinch(f); // también las flechas (§17.3)
      // El rayo encoge más (§17.8).
      if (h.spell == Spells.rayo && f.flinch > 0) f.flinch = Spells.stunTime;
    }
    if (p != null) {
      p
        ..lastHit = wildId
        ..sinceHit = 0;
      final mine = creatureOf(player);
      if (mine != null) _gainCharge(mine, chargePlayerHit);
    }
    return dmg;
  }

  /// El efecto de un hechizo de daño (§17.6). El empuje de la tierra lo
  /// hace el controlador (mueve el cuerpo); aquí su quiebre ya viene ×3.
  void _spellEffect(Fighter f, SpellDef s, double charge) {
    switch (s.id) {
      case Spells.fuego:
        _addStatus(f, Status.burn, n: charge >= 0.99 ? 2 : 1);
      case Spells.hielo:
        f.slow = Spells.slowTime;
      case Spells.agua:
        f.c.statuses.remove(Status.burn);
        _addStatus(f, Status.wet);
      case Spells.rayo:
        _addStatus(f, Status.charged);
    }
  }

  /// El jugador [player] sanó a su compañera ([fraction] de su aguante,
  /// §17.6). Devuelve lo curado.
  double healCreature(String player, double fraction) {
    final m = creatureOf(player);
    if (m == null || m.tired) return 0;
    final before = m.c.hp;
    m.c.hp = math.min(m.c.maxHp.toDouble(), m.c.hp + m.c.maxHp * fraction);
    return m.c.hp - before;
  }

  /// Vigor a la compañera de [player] (§17.6).
  bool invigorate(String player) {
    final m = creatureOf(player);
    if (m == null || m.tired) return false;
    m
      ..vigor = Spells.vigorTime
      ..boostNext = true;
    return true;
  }

  /// El PC del jugador decidió cómo le fue contra el golpe de [wildId]
  /// (§4.4): con parry la salvaje queda tambaleada y abierta.
  void guardOutcome(String player, String wildId, GuardResult r) {
    final f = fighters[wildId];
    if (f == null || f.tired) return;
    if (r == GuardResult.parried) {
      _stagger(f, parryStagger, byPlayer: true);
      _poise(f, WildPosture.parryPoise, byPlayer: true);
      events.add(FightEvent(FightEventKind.parry, actor: player, target: wildId, at: f.pos.clone()));
      final mine = creatureOf(player);
      if (mine != null) _gainCharge(mine, chargeParry);
    }
  }

  /// El golpe de [wildId] alcanzó a la montura de [player] (que no
  /// esquivó): el daño va al aguante de la montura (§9).
  void mountHit(String player, String wildId, double weight) {
    final w = fighters[wildId];
    final m = creatureOf(player);
    if (w == null || m == null || m.tired) return;
    final t = w.technique
        ? Techniques.atPlayer(w.c.elements.first)
        : null;
    _creatureStrike(w, m, t, power: weight);
  }

  void _gainCharge(Fighter f, double amount) {
    if (f.tired) return;
    f.charge = math.min(1, f.charge + amount * f.chargeRate);
  }

  /// Golpe entre criaturas (§8.4) con elementos (§7.4). [t] null: zarpazo
  /// físico de poder [power].
  void _creatureStrike(
    Fighter from,
    Fighter to,
    Technique? t, {
    double power = 1,
    double extra = 1,
  }) {
    if (to.tired) return;
    final element = t?.element;
    var mult = extra;
    Reaction? reaction;
    if (element != null) {
      mult *= Elements.affinity(element, to.c.elements);
      reaction = Elements.reaction(element, to.c.statuses);
      if (waterZone) {
        if (element == CreatureElement.water) mult *= 1.25;
        if (element == CreatureElement.fire) mult *= 0.75;
      }
    }
    if (to.broken > 0 || to.stagger > 0) mult *= 1.5;
    if (from.vigor > 0) mult *= Spells.vigorDamage;
    mult *= _mealOf(from).damageScale(ridden: from.ridden);
    if (reaction == Reaction.storm || reaction == Reaction.bake) mult *= 1.5;
    final p = (t?.power ?? 1) * power;
    final dmg = math
        .max(1, (from.c.atk * p * mult * (1 - to.c.defensePercent)).round())
        .toDouble();
    _damage(to, dmg, source: from.id);
    if (reaction != null) _react(from, to, reaction, dmg);
    if (element != null && reaction == null) {
      final s = Elements.statusOf(element);
      if (s != null) _addStatus(to, s);
    }
    if (to.wild) {
      _poise(to, (t?.breakPoints ?? 6) * power);
    }
    if (!from.wild) _gainCharge(from, chargeOwnHit);
  }

  void _react(Fighter? from, Fighter to, Reaction r, double dmg,
      {String? source}) {
    final src = source ?? from!.id;
    events.add(
      FightEvent(FightEventKind.reaction, target: to.id, at: to.pos.clone(), text: r.label),
    );
    if (from != null && !from.wild) _gainCharge(from, chargeReaction);
    final st = to.c.statuses;
    switch (r) {
      case Reaction.storm:
        st.remove(Status.wet);
        to.timed.remove(Status.wet);
        _stagger(to, 1.5);
      case Reaction.mudlock:
        st.remove(Status.wet);
        to.timed.remove(Status.wet);
        _stagger(to, 2);
      case Reaction.bake:
        st.remove(Status.mud);
      case Reaction.blast || Reaction.combustion:
        final s = r == Reaction.blast ? Status.spores : Status.burn;
        final n = st.remove(s) ?? 0;
        final conv = math.min(
          to.c.maxHp * 0.7,
          to.c.maxHp * 0.025 * n,
        );
        _damage(to, conv.roundToDouble(), source: src);
        for (final o in fighters.values) {
          if (o == to || o.wild != to.wild || o.tired) continue;
          _damage(o, (conv * 0.3).roundToDouble(), source: src);
        }
      case Reaction.shortCircuit:
        Fighter? near;
        var bd = double.infinity;
        for (final o in fighters.values) {
          if (o == to || o.wild != to.wild || o.tired) continue;
          final d = o.pos.distanceTo(to.pos);
          if (d < bd) {
            bd = d;
            near = o;
          }
        }
        if (near != null) _damage(near, (dmg * 0.5).roundToDouble(), source: src);
    }
  }

  // ── Blancos ──────────────────────────────────────────────────────────

  Vector3? _posOfTarget(String key) {
    if (key.startsWith('j:')) {
      final p = players[key.substring(2)];
      if (p == null) return null;
      // Montado, el blanco es la montura.
      if (p.mounted) {
        final m = creatureOf(p.id);
        if (m != null) return m.pos;
      }
      return p.pos;
    }
    final f = fighters[key];
    if (f == null || f.tired) return null;
    return f.pos;
  }

  bool _validTarget(String? key) => key != null && _posOfTarget(key) != null;

  /// Elige el blanco de una salvaje (§8.1): la mayor atención; cambia
  /// solo si otra la supera en 30 %. Sin atención, el más cercano.
  void _retarget(Fighter w) {
    String? best;
    var bestA = -1.0;
    for (final e in w.attention.entries) {
      if (!_validTarget(e.key)) continue;
      if (e.value > bestA) {
        bestA = e.value;
        best = e.key;
      }
    }
    final cur = w.target;
    if (best != null && cur != null && cur != best && _validTarget(cur)) {
      final curA = w.attention[cur] ?? 0;
      if (bestA < curA * switchMargin) best = cur;
    }
    if (best == null) {
      var bd = double.infinity;
      for (final p in players.values) {
        final d = (_posOfTarget(p.key) ?? p.pos).distanceTo(w.pos);
        if (d < bd) {
          bd = d;
          best = p.key;
        }
      }
      for (final f in party) {
        if (f.tired || f.ridden) continue;
        final d = f.pos.distanceTo(w.pos);
        if (d < bd) {
          bd = d;
          best = f.id;
        }
      }
    }
    w.target = best;
  }

  int _windingOn(String target) => wild
      .where(
        (w) =>
            w.target == target &&
            (w.state == BrainState.windup || w.state == BrainState.strike),
      )
      .length;

  // ── Cerebro de las salvajes (§8.2) ──────────────────────────────────

  double _windupTime(Fighter w) {
    final k = ((w.rel - 0.75) / 0.55).clamp(0.0, 1.0);
    if (w.rhythm) return rhythmWindup;
    if (w.technique) return 1.0;
    // La preparación de su ataque (§18.2), más corta si es rápida.
    return w.move.windup * (1.1 - 0.25 * k);
  }

  /// Lo que dura la preparación de [w] (para la pose, §18.2).
  double windupOf(Fighter w) => _windupTime(w);

  void _wildBrain(Fighter w, double dt) {
    if (w.rhythm) {
      _rhythmBrain(w, dt);
      return;
    }
    w.timer += dt;
    if (w.state == BrainState.staggered) {
      _restGoal(w);
      w.crouch = true;
      if (w.stagger <= 0 && w.flinch <= 0) {
        w
          ..state = BrainState.circle
          ..timer = 0
          ..crouch = false;
      }
      return;
    }
    if (w.target == null || !_validTarget(w.target) || w.timer > 0.5 &&
        w.state == BrainState.approach) {
      if (w.state == BrainState.approach) w.timer = 0;
      _retarget(w);
    }
    final key = w.target;
    final tp = key == null ? null : _posOfTarget(key);
    if (tp == null) {
      _restGoal(w);
      return;
    }
    w.look.setFrom(tp);
    final dist = tp.distanceTo(w.pos);
    switch (w.state) {
      case BrainState.approach:
        w.technique = w.techniqueNext;
        final range = w.technique ? techniqueRange : w.moveRange;
        if (dist <= range * 0.95) {
          if (_windingOn(key!) >= maxWindingOnTarget) {
            w
              ..state = BrainState.circle
              ..timer = 0;
          } else {
            _beginWindup(w, key, tp);
          }
        } else {
          // Hasta su alcance, de frente; nunca más cerca que [minGap].
          final dir = (w.pos - tp);
          final len = dir.length;
          final keep = math.max(range * 0.8, w.minGap);
          w.goal.setFrom(len > 1e-6 ? tp + dir / len * keep : tp);
          w
            ..speed = w.runSpeed
            ..crouch = false;
        }
      case BrainState.windup:
        final dur = _windupTime(w);
        // Sigue al blanco parte de la preparación (60 %; la embestida y
        // el salto, 70 %); la técnica marca donde estaba al empezar.
        final follow = w.move.dash > 0 ? 0.7 : 0.6;
        if (!w.technique && w.timer < dur * follow) w.aim.setFrom(tp);
        // Quieta y de cara (§18.2); si el blanco se le metió encima, se
        // aparta.
        _holdGap(w, tp);
        w
          ..speed = 0.5
          ..crouch = true;
        if (w.timer >= dur) {
          if (!w.technique) {
            // Se lanza y el golpe se resuelve al llegar (§18.8).
            w
              ..state = BrainState.strike
              ..timer = 0
              ..lunging = true;
          } else {
            _impact(w, key!);
          }
        }
      case BrainState.strike:
        if (!w.technique) {
          // Va hacia la marca y frena a su alcance (§18.2, §18.6).
          final dir = w.aim - w.pos;
          final len = dir.length;
          final gap = !w.lunging
              ? w.strikeGap
              : (key!.startsWith('j:') ? w.playerTouchGap : w.touchGap);
          w.goal.setFrom(len > gap ? w.aim - dir / len * gap : w.pos);
          w.speed = w.lunging
              ? math.max(8, (len - gap) / w.lungeTime * 1.3)
              : 8;
        }
        w.crouch = false;
        if (w.lunging) {
          if (w.timer >= w.lungeTime) {
            w.lunging = false;
            _impact(w, key!);
          }
        } else if (w.timer >= strikeTime) {
          w
            ..state = BrainState.recover
            ..timer = 0;
        }
      case BrainState.recover:
        // La ventana para castigar (§18.2).
        _restGoal(w);
        if (w.timer >= w.lastMove.recover / w.rel) {
          w
            ..state = BrainState.circle
            ..timer = 0;
        }
      case BrainState.circle:
        // Un paso de lado corto y lento, de cara y a la distancia de su
        // próximo ataque (§18.2): no te rodea (si te rodea, el bloqueo
        // no sirve).
        final away = w.pos - tp;
        final up = w.pos.normalized();
        final side = up.cross(away)..normalize();
        final want = 0.4 + 0.6 * ((w.attacks * 7 + w.c.seed) % 10) / 10;
        final sign = (w.attacks + w.c.seed).isEven ? 1.0 : -1.0;
        final keep = math.max(w.moveRange * 0.85, w.minGap);
        final flat = away - up * away.dot(up);
        final out = flat.length2 > 1e-9 ? flat.normalized() : side;
        w.goal.setFrom(tp + out * keep + side * (circleSide * sign));
        w
          ..speed = w.runSpeed * 0.15
          ..crouch = false;
        if (w.timer >= want) {
          w
            ..state = BrainState.approach
            ..timer = 0;
        }
      case BrainState.tired:
      case BrainState.staggered:
      case BrainState.ability:
      case BrainState.evade:
        w.state = BrainState.approach;
    }
  }

  void _beginWindup(Fighter w, String key, Vector3 tp) {
    w
      ..state = BrainState.windup
      ..timer = 0;
    w.aim.setFrom(tp);
    events.add(
      FightEvent(
        FightEventKind.windup,
        actor: w.id,
        target: key,
        at: w.aim.clone(),
        value: _windupTime(w),
        text: w.technique ? Techniques.atPlayer(w.c.elements.first).id : '',
      ),
    );
    // Una compañera blanco a veces se aparta (§7.2).
    final t = fighters[key];
    if (t != null && !t.wild && !t.ridden && t.dodgeCd <= 0) {
      final low = 1 - t.c.hp / t.c.maxHp;
      if (_rand() < evadeChance + 0.3 * low) {
        t
          ..state = BrainState.evade
          ..timer = 0
          ..dodgeCd = 3;
        final up = t.pos.normalized();
        final away = t.pos - w.pos;
        final side = up.cross(away)..normalize();
        t.goal.setFrom(t.pos + side * 2.2 + away.normalized() * 0.8);
        t.speed = t.runSpeed;
      }
    }
  }

  /// La salvaje de ritmo (F8, §18.10): no persigue ni se cansa de
  /// ritmo. Cada [rhythmPeriod] s exactos desde que aparece suelta una
  /// mordida de frente: [rhythmWindup] s de preparación, el tirón corto
  /// de [biteTime] s y el impacto justo en el múltiplo; después vuelve a
  /// su sitio. Ni el parry ni el aturdido le cambian el compás.
  void _rhythmBrain(Fighter w, double dt) {
    if (w.rhythmT == 0 && w.home.length2 == 0) w.home.setFrom(w.pos);
    final before = w.rhythmT;
    w.rhythmT += dt;
    if (w.target == null || !_validTarget(w.target)) _retarget(w);
    final key = w.target;
    final tp = key == null ? null : _posOfTarget(key);
    w
      ..technique = false
      ..crouch = false
      ..stagger = 0;
    if (tp == null) {
      w
        ..state = BrainState.recover
        ..lunging = false
        ..speed = 2;
      w.goal.setFrom(w.home);
      return;
    }
    w.look.setFrom(tp);
    // Si te alejaste (o te le metiste encima), su sitio pasa a
    // [rhythmGap] de ti, del lado en que está, y camina hasta ahí
    // (§18.15): siempre queda a su distancia de golpe.
    final gap = _flatDist(w.home, tp);
    if ((gap - rhythmGap).abs() > rhythmSlack) {
      final up = tp.normalized();
      var side = w.pos - tp;
      side -= up * side.dot(up);
      if (side.length2 < 1e-6) {
        side = w.home - tp;
        side -= up * side.dot(up);
      }
      if (side.length2 > 1e-6) {
        side.normalize();
        final h = w.home.length - tp.length;
        w.home
          ..setFrom(tp + side * rhythmGap)
          ..normalize()
          ..scale(tp.length + h);
      }
    }
    final crossed =
        (w.rhythmT / rhythmPeriod).floor() > (before / rhythmPeriod).floor();
    if (crossed) {
      // El impacto: siempre la mordida (el patrón vuelve al principio).
      w
        ..attacks = 0
        ..lunging = false;
      _impact(w, key!);
      w.goal.setFrom(w.pos);
      return;
    }
    final toHit = rhythmPeriod - w.rhythmT % rhythmPeriod;
    // Clavada en su sitio: gira hacia ti, no se desplaza (§18.10); si la
    // sacaron de ahí, vuelve.
    w.goal.setFrom(w.home);
    final away = w.pos.distanceTo(w.home) > 0.05;
    if (toHit <= biteTime) {
      // La mordida de frente, en el lugar (su alcance es [rhythmReach]).
      w
        ..state = BrainState.strike
        ..lunging = true
        ..timer = biteTime - toHit
        ..speed = away ? rhythmReturn : 0;
    } else if (toHit <= biteTime + rhythmWindup) {
      // La preparación: quieta en su sitio, sigue al blanco el 60 %.
      final t = biteTime + rhythmWindup - toHit;
      if (t < rhythmWindup * 0.6) w.aim.setFrom(tp);
      w
        ..state = BrainState.windup
        ..lunging = false
        ..timer = t
        ..crouch = true
        ..speed = away ? rhythmReturn : 0;
    } else {
      w
        ..state = BrainState.recover
        ..lunging = false
        ..timer = rhythmPeriod - toHit
        ..speed = away ? rhythmReturn : 0;
    }
  }

  static double _flatDist(Vector3 a, Vector3 b) {
    final up = b.normalized();
    final d = a - b;
    return (d - up * d.dot(up)).length;
  }

  /// Si el blanco quedó más cerca que [Fighter.minGap], retrocede.
  void _holdGap(Fighter w, Vector3 tp) {
    final away = w.pos - tp;
    final d = away.length;
    if (d < w.minGap && d > 1e-6) {
      w.goal.setFrom(tp + away / d * w.minGap);
    } else {
      w.goal.setFrom(w.pos);
    }
  }

  void _impact(Fighter w, String key) {
    w
      ..state = BrainState.strike
      ..timer = 0
      ..attacks = w.attacks + 1;
    final weight = w.technique ? 1.5 : w.lastMove.weight;
    events.add(
      FightEvent(
        FightEventKind.impact,
        actor: w.id,
        target: key,
        at: w.aim.clone(),
        value: weight,
        text: w.technique ? Techniques.atPlayer(w.c.elements.first).id : '',
      ),
    );
    // A una compañera lo resuelve la pelea; al jugador, su PC.
    final t = fighters[key];
    if (t == null || t.wild || t.tired) return;
    final hit = w.technique
        ? t.pos.distanceTo(w.aim) <= markRadius + t.radius * 0.5
        : t.pos.distanceTo(w.pos) <= w.contactReach + t.radius;
    if (hit) {
      _creatureStrike(
        w,
        t,
        w.technique ? Techniques.atPlayer(w.c.elements.first) : null,
      );
    }
  }

  // ── Cerebro de la compañera (§7.2) ───────────────────────────────────

  String? _partyTarget(Fighter f) {
    final p = players[f.owner];
    if (p != null && p.lastHit != null && p.sinceHit < 3) {
      final w = fighters[p.lastHit];
      if (w != null && !w.tired) return w.id;
    }
    if (p != null) {
      for (final w in wild) {
        if (!w.tired && w.target == p.key) return w.id;
      }
    }
    Fighter? best;
    var bd = double.infinity;
    for (final w in wild) {
      if (w.tired) continue;
      final d = w.pos.distanceTo(f.pos);
      if (d < bd) {
        bd = d;
        best = w;
      }
    }
    return best?.id;
  }

  void _partyBrain(Fighter f, double dt) {
    f.timer += dt;
    if (f.state == BrainState.staggered) {
      _restGoal(f);
      if (f.stagger <= 0) {
        f
          ..state = BrainState.approach
          ..timer = 0;
      }
      return;
    }
    if (f.state == BrainState.evade) {
      if (f.timer >= 0.9) {
        f
          ..state = BrainState.approach
          ..timer = 0;
      }
      return;
    }
    if (f.state == BrainState.ability) {
      final t = fighters[f.target];
      if (t == null || t.tired) {
        f.state = BrainState.approach;
        return;
      }
      f.goal.setFrom(t.pos);
      f.look.setFrom(t.pos);
      f.speed = f.runSpeed * 1.4;
      if (f.timer >= abilityDelay) _landAbility(f, t);
      return;
    }
    if (f.state != BrainState.windup &&
        f.state != BrainState.recover) {
      f.target = _partyTarget(f);
    }
    final t = f.target == null ? null : fighters[f.target];
    if (t == null || t.tired) {
      _restGoal(f);
      f.state = BrainState.approach;
      return;
    }
    f.look.setFrom(t.pos);
    final dist = t.pos.distanceTo(f.pos);
    final loadout = f.c.loadout;
    final second = MountMoves.techniqueFor(MountMove.second, loadout);
    final useSecond = second != null && f.secondCd <= 0;
    final ranged = useSecond && second.kind == TechniqueKind.strike;
    final range = ranged ? 8.0 : f.reach + t.radius * 0.5;
    switch (f.state) {
      case BrainState.windup:
        f.goal.setFrom(f.pos);
        f.speed = 0.5;
        if (f.timer >= 0.35 / f.rel) {
          final tech = f.technique
              ? second!
              : (MountMoves.techniqueFor(MountMove.basic, loadout));
          final inRange = f.technique && second!.kind == TechniqueKind.strike
              ? dist <= 9
              : dist <= f.reach + t.radius + 0.3;
          if (inRange) {
            if (tech != null && MountMoves.isArea(tech)) {
              for (final w in wild) {
                if (w.tired || w.pos.distanceTo(f.pos) > MountMoves.areaRadius + w.radius) continue;
                _creatureStrike(f, w, tech);
              }
            } else {
              _creatureStrike(f, t, tech);
            }
          }
          if (f.technique) {
            f.secondCd = 5 / f.rel;
          } else {
            f.basicCd = 1.6 / f.rel;
          }
          f
            ..state = BrainState.recover
            ..timer = 0;
        }
      case BrainState.recover:
        _restGoal(f);
        if (f.timer >= 0.4) {
          f
            ..state = BrainState.approach
            ..timer = 0;
        }
      default:
        if (dist <= range && (useSecond || f.basicCd <= 0)) {
          f
            ..state = BrainState.windup
            ..timer = 0
            ..technique = useSecond;
          events.add(FightEvent(FightEventKind.windup, actor: f.id, target: t.id));
        } else if (dist > range * 0.9) {
          final dir = f.pos - t.pos;
          final len = dir.length;
          f.goal.setFrom(len > 1e-6 ? t.pos + dir / len * (range * 0.8) : t.pos);
          f.speed = f.runSpeed;
        } else {
          _restGoal(f);
        }
    }
  }

  // ── La habilidad que tú sueltas (§7.3) ──────────────────────────────

  /// Q: [player] suelta la habilidad de su criatura contra [wildId] (o la
  /// más cercana). Devuelve false si no hay carga llena o no hay blanco.
  bool releaseAbility(String player, String? wildId) {
    final f = creatureOf(player);
    if (f == null || f.tired || f.charge < 1 || f.ridden) return false;
    var t = wildId == null ? null : fighters[wildId];
    if (t == null || t.tired || !t.wild) {
      t = null;
      var bd = double.infinity;
      for (final w in wild) {
        if (w.tired) continue;
        final d = w.pos.distanceTo(f.pos);
        if (d < bd) {
          bd = d;
          t = w;
        }
      }
    }
    if (t == null) return false;
    f
      ..state = BrainState.ability
      ..timer = 0
      ..target = t.id
      ..charge = 0;
    return true;
  }

  void _landAbility(Fighter f, Fighter t) {
    final tech = MountMoves.strongest(f.c.loadout);
    final combo = t.stagger > 0 && t.openByPlayer;
    final boost = f.boostNext ? Spells.vigorAbility : 1.0;
    f.boostNext = false;
    _creatureStrike(f, t, tech, extra: (combo ? comboMult : 1) * boost);
    if (combo) {
      t.broken = comboStagger;
      _stagger(t, comboStagger);
    } else {
      _stagger(t, abilityStagger);
    }
    t.exposed = exposedTime;
    f
      ..state = BrainState.recover
      ..timer = 0;
    events.add(
      FightEvent(
        FightEventKind.ability,
        actor: f.id,
        target: t.id,
        at: t.pos.clone(),
        value: combo ? 1 : 0,
        text: tech?.id ?? '',
      ),
    );
  }

  // ── Montado (§9) ─────────────────────────────────────────────────────

  /// La montura de [player] hace [move] contra [targets] (los que el
  /// controlador vio dentro de su alcance). Devuelve false si está en
  /// recarga o sin carga.
  bool mountMove(String player, MountMove move, List<String> targets) {
    final m = creatureOf(player);
    if (m == null || m.tired || !m.ridden) return false;
    final tech = MountMoves.techniqueFor(move, m.c.loadout);
    if (tech == null) return false;
    switch (move) {
      case MountMove.basic:
        if (m.basicCd > 0) return false;
        m.basicCd = MountMoves.basicCooldown / m.rel;
      case MountMove.second:
        if (m.secondCd > 0) return false;
        m.secondCd = MountMoves.secondCooldown;
      case MountMove.charged:
        if (m.charge < 1) return false;
        m.charge = 0;
    }
    for (final id in targets) {
      final t = fighters[id];
      if (t == null || !t.wild || t.tired) continue;
      final combo = move == MountMove.charged && t.stagger > 0 && t.openByPlayer;
      final boost = move == MountMove.charged && m.boostNext
          ? Spells.vigorAbility
          : 1.0;
      _creatureStrike(m, t, tech, extra: (combo ? comboMult : 1) * boost);
      if (move == MountMove.charged) {
        _stagger(t, combo ? comboStagger : MountMoves.chargedStagger);
        t.exposed = exposedTime;
      }
      final p = players[player];
      if (p != null) {
        p
          ..lastHit = id
          ..sinceHit = 0;
      }
      if (firstStrikePending) {
        firstStrikePending = false;
        if (!ambush) _stagger(t, firstStrikeStagger, byPlayer: true);
      }
    }
    if (move == MountMove.charged) {
      m.boostNext = false;
      events.add(
        FightEvent(FightEventKind.ability, actor: m.id, target: targets.isEmpty ? '' : targets.first, text: tech.id),
      );
    }
    return true;
  }

  // ── La sala (§11) ────────────────────────────────────────────────────

  Map<String, Object?> toJson() => {
    'z': zoneId,
    'em': ambush,
    'ag': waterZone,
    's': seed,
    'rng': _rng,
    't': time,
    'fs': firstStrikePending,
    'r': result?.index,
    'f': [for (final f in fighters.values) f.toJson()],
    'j': [for (final p in players.values) p.toJson()],
  };

  factory ActionFight.fromJson(Map<String, Object?> j) {
    final fs = [
      for (final f in (j['f'] as List? ?? const []))
        Fighter.fromJson((f as Map).cast<String, Object?>()),
    ];
    final fight = ActionFight(
      zoneId: (j['z']! as num).toInt(),
      wild: [for (final f in fs) if (f.wild) f],
      ambush: j['em'] == true,
      waterZone: j['ag'] == true,
      seed: (j['s'] as num?)?.toInt() ?? 1,
    );
    for (final f in fs) {
      if (!f.wild) fight.fighters[f.id] = f;
    }
    for (final p in (j['j'] as List? ?? const [])) {
      final fp = FightPlayer.fromJson((p as Map).cast<String, Object?>());
      fight.players[fp.id] = fp;
    }
    fight
      .._rng = (j['rng'] as num?)?.toInt() ?? fight._rng
      ..time = (j['t'] as num?)?.toDouble() ?? 0
      ..firstStrikePending = j['fs'] != false
      ..result = j['r'] == null
          ? null
          : FightResult.values[(j['r']! as num).toInt()];
    return fight;
  }
}
