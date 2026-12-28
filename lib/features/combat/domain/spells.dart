import 'dart:math' as math;
import 'package:vector_math/vector_math.dart';

import '../../creatures/domain/creature_family.dart';

/// Para qué sirve un hechizo (`combate.md` §17.6).
enum SpellKind { movement, supportPlayers, supportCreature, damage, defense }

/// Un hechizo del catálogo (§17.6). Datos fijos.
class SpellDef {
  const SpellDef(
    this.id,
    this.name,
    this.kind,
    this.mana,
    this.minCharge, {
    this.element,
    this.damage = 0,
    this.cooldown = 0,
  });

  final String id, name;
  final SpellKind kind;

  /// Maná que cuesta (la Barrera: por segundo).
  final double mana;

  /// Cuánto hay que mantener antes de soltar (s).
  final double minCharge;

  /// El elemento de los de daño.
  final CreatureElement? element;

  /// Daño base de los de daño (×1 sin carga, ×2 con 1 s).
  final double damage;

  /// Espera tras lanzarlo (s): los de apoyo y movimiento (§17.8).
  final double cooldown;

  /// El pergamino que lo enseña (tenerlo = conocerlo, §17.5).
  String get scroll => 'pergamino_$id';
}

/// El catálogo de §17.6 y sus números.
abstract final class Spells {
  static const impulso = 'impulso',
      pasoFugaz = 'paso_fugaz',
      caidaLenta = 'caida_lenta',
      curar = 'curar',
      aura = 'aura',
      sanar = 'sanar',
      vigor = 'vigor',
      fuego = 'fuego',
      hielo = 'hielo',
      rayo = 'rayo',
      tierra = 'tierra',
      agua = 'agua',
      barrera = 'barrera',
      soplo = 'soplo';

  static const List<SpellDef> all = [
    SpellDef(impulso, 'Impulso', SpellKind.movement, 25, 0.2, cooldown: 3),
    SpellDef(pasoFugaz, 'Paso fugaz', SpellKind.movement, 20, 0.1, cooldown: 2),
    SpellDef(caidaLenta, 'Caída lenta', SpellKind.movement, 15, 0.2),
    SpellDef(curar, 'Curar', SpellKind.supportPlayers, 35, 0.8, cooldown: 12),
    SpellDef(aura, 'Aura escudo', SpellKind.supportPlayers, 40, 0.8, cooldown: 20),
    SpellDef(sanar, 'Sanar criatura', SpellKind.supportCreature, 30, 0.6,
        cooldown: 10),
    SpellDef(vigor, 'Vigor', SpellKind.supportCreature, 30, 0.6, cooldown: 15),
    SpellDef(fuego, 'Bola de fuego', SpellKind.damage, 20, 0.3,
        element: CreatureElement.fire, damage: 10),
    SpellDef(hielo, 'Lanza de hielo', SpellKind.damage, 20, 0.3,
        element: CreatureElement.water, damage: 8),
    SpellDef(rayo, 'Rayo', SpellKind.damage, 25, 0.4,
        element: CreatureElement.wind, damage: 11),
    SpellDef(tierra, 'Puño de tierra', SpellKind.damage, 25, 0.5,
        element: CreatureElement.earth, damage: 8),
    SpellDef(agua, 'Ola', SpellKind.damage, 15, 0.3,
        element: CreatureElement.water, damage: 8),
    SpellDef(barrera, 'Barrera', SpellKind.defense, 12, 0),
    // El viento de `balsa_y_viento.md` §5: sin daño.
    SpellDef(soplo, 'Soplo', SpellKind.movement, 15, 0.1, cooldown: 0.8),
  ];

  static final Map<String, SpellDef> _byId = {for (final s in all) s.id: s};

  /// Los que se pueden aprender hoy (§17.8: pocos y bien hechos, uno o
  /// dos por tipo). El resto queda en el catálogo para más adelante.
  static const activeIds = {
    impulso, curar, vigor, agua, rayo, barrera, soplo, //
  };

  static final List<SpellDef> active = [
    for (final s in all)
      if (activeIds.contains(s.id)) s,
  ];

  static SpellDef? byId(String? id) => _byId[id];

  /// El hechizo que enseña el pergamino [itemId] (null si no es uno).
  static SpellDef? ofScroll(String itemId) => itemId.startsWith('pergamino_')
      ? _byId[itemId.substring('pergamino_'.length)]
      : null;

  // ── Números de §17.6 ──
  static const healPlayers = 20.0, healRadius = 6.0;
  static const auraAbsorb = 15.0, auraTime = 8.0;
  static const healCreature = 0.35, creatureRange = 20.0;
  static const vigorTime = 8.0, vigorDamage = 1.2, vigorAbility = 1.5;
  static const slowTime = 3.0, slowFactor = 0.6;

  /// El rayo hace encoger [stunTime] s y deja cargada; sobre mojada es
  /// Tormenta (×1,5 y tambalea 1,5 s, §17.8).
  static const stunTime = 0.4, pushDistance = 3.0;
  static const boltRange = 18.0, quakeRange = 5.0, quakeCosHalf = 0.866;
  static const projectileSpeed = 22.0, projectileLife = 1.4;
  static const blinkDistance = 6.0, slowFallTime = 6.0, slowFallSpeed = 2.0;
  static const launchUp = 9.0, launchAhead = 8.0;

  /// Daño de [s] con [charge] (s, hasta 1) y [power] (varita 0,8).
  static double damageOf(SpellDef s, double charge, {double power = 1}) =>
      s.damage * (1 + charge.clamp(0.0, 1.0)) * power;
}

/// El maná (§17.5): 0–100, vuelve 8/s tras 1 s sin gastar.
class Mana {
  static const max = 100.0, regen = 6.0, regenDelay = 1.5, hitRefund = 8.0;

  double value = max;
  double _quiet = regenDelay;

  double get fraction => (value / max).clamp(0.0, 1.0);

  /// Gasta [cost] si alcanza. Devuelve si alcanzó.
  bool spend(double cost) {
    if (value + 1e-9 < cost) return false;
    value = math.max(0, value - cost);
    _quiet = 0;
    return true;
  }

  /// Gasta lo que haya (la Barrera, por segundo).
  void drain(double amount) {
    value = math.max(0, value - amount);
    _quiet = 0;
  }

  void step(double dt) {
    _quiet += dt;
    if (_quiet >= regenDelay) value = math.min(max, value + regen * dt);
  }

  /// Un golpe del bastón o la varita que conecta devuelve maná (§17.8).
  void onHit() => value = math.min(max, value + hitRefund);

  Map<String, Object> toJson() => {'v': value};

  void readJson(Map<String, Object?> j) {
    value = (j['v'] as num?)?.toDouble() ?? max;
  }
}

/// Un hechizo que salió: cuál y con cuánta carga (s, hasta 1).
typedef SpellCast = ({SpellDef spell, double charge});

/// La mano de hechizos (§17.4): mantener carga el hechizo elegido,
/// soltar lo lanza si llegó a su carga mínima y alcanza el maná. El clic
/// derecho mantiene la Barrera. Dart puro, a paso fijo.
class SpellHand {
  /// Carga en curso (s, hasta 1).
  double charge = 0;
  bool charging = false;

  /// La Barrera está arriba.
  bool barrier = false;

  /// Lo que le falta a cada hechizo para volver a estar listo (s).
  final Map<String, double> cooldowns = {};

  bool _was = false;

  double cooldownOf(String id) => cooldowns[id] ?? 0;

  /// Te pegaron cargando (§17.8): se pierde la carga (no el maná).
  /// También la cancela la esquiva.
  bool interrupt() {
    final was = charging;
    charging = false;
    charge = 0;
    return was;
  }

  /// Lo que se ve de la carga en la mano (0–1).
  double get shown => charging ? charge.clamp(0.0, 1.0) : 0;

  /// Avanza [dt]. [spell]: el elegido; [knowsBarrier]: tiene el
  /// pergamino de la Barrera; [speed]: la varita carga ×1,3. Devuelve el
  /// hechizo si se lanzó en este paso.
  SpellCast? step(
    double dt, {
    required bool attack,
    required bool block,
    required SpellDef? spell,
    required Mana mana,
    bool knowsBarrier = false,
    double speed = 1,
  }) {
    final pressed = attack && !_was;
    final released = !attack && _was;
    _was = attack;
    if (cooldowns.isNotEmpty) {
      cooldowns.updateAll((_, v) => v - dt);
      cooldowns.removeWhere((_, v) => v <= 0);
    }
    // La Barrera: mientras se mantiene y haya maná (no hay parry).
    final b = Spells.byId(Spells.barrera)!;
    barrier = block && knowsBarrier && mana.value > 0;
    if (barrier) {
      mana.drain(b.mana * dt);
      charging = false;
    } else {
      mana.step(dt);
    }
    if (spell == null || spell.kind == SpellKind.defense) {
      charging = false;
      return null;
    }
    if (pressed && !barrier) {
      charging = mana.value + 1e-9 >= spell.mana && cooldownOf(spell.id) <= 0;
      charge = 0;
    }
    if (charging && attack) charge = math.min(1, charge + dt * speed);
    if (released && charging) {
      charging = false;
      final c = charge;
      charge = 0;
      if (c + 1e-9 >= spell.minCharge && mana.spend(spell.mana)) {
        if (spell.cooldown > 0) cooldowns[spell.id] = spell.cooldown;
        return (spell: spell, charge: c);
      }
    }
    return null;
  }
}

/// Un proyectil de hechizo en vuelo (fuego, hielo, agua; §17.6): recto,
/// sin gravedad, hasta que toca algo o se le acaba el alcance.
class SpellBolt {
  SpellBolt(this.spell, this.charge, this.position, this.velocity, this.life);

  final SpellDef spell;
  final double charge;
  final Vector3 position;
  final Vector3 velocity;
  double life;
}

/// Lo que tocó un proyectil: [key] null es el suelo o el fin del alcance.
typedef BoltHit = ({SpellBolt bolt, String? key, Vector3 at});

/// Los proyectiles de hechizo de un jugador. Dart puro, a paso fijo.
class SpellBolts {
  final List<SpellBolt> bolts = [];

  static const maxBolts = 12;

  /// Lanza [s] desde [from] hacia [dir] (normalizado). [extraReach]: el
  /// bastón suma 10 u (§17.4).
  SpellBolt shoot(SpellDef s, double charge, Vector3 from, Vector3 dir,
      {double extraReach = 0}) {
    if (bolts.length >= maxBolts) bolts.removeAt(0);
    final life = Spells.projectileLife + extraReach / Spells.projectileSpeed;
    final b = SpellBolt(s, charge, from.clone(),
        dir.normalized() * Spells.projectileSpeed, life);
    bolts.add(b);
    return b;
  }

  /// Avanza [dt]. [ground]: radio del suelo bajo una dirección.
  /// [targets]: lo que puede tocar (como las flechas).
  List<BoltHit> step(
    double dt, {
    required double Function(Vector3 dir) ground,
    List<({String key, Vector3 center, double radius})> targets = const [],
  }) {
    final hits = <BoltHit>[];
    bolts.removeWhere((b) {
      final from = b.position.clone();
      b.position.add(b.velocity * dt);
      b.life -= dt;
      // ¿Cruzó a alguien en este paso? (segmento contra esfera)
      final seg = b.position - from;
      final len = seg.length;
      for (final t in targets) {
        final to = t.center - from;
        final along = len < 1e-9 ? 0.0 : (to.dot(seg) / len).clamp(0.0, len);
        final closest = from + (len < 1e-9 ? seg : seg / len) * along;
        if (closest.distanceTo(t.center) <= t.radius + 0.2) {
          hits.add((bolt: b, key: t.key, at: closest));
          return true;
        }
      }
      final g = ground(b.position.normalized());
      if (b.position.length <= g || b.life <= 0) {
        hits.add((bolt: b, key: null, at: b.position.clone()));
        return true;
      }
      return false;
    });
    return hits;
  }
}
