import 'dart:math' as math;

import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/creature_genome.dart';
import 'elements.dart';
import 'techniques.dart';

/// Bando de una criatura en la pelea.
enum Side { wild, party }

/// Una criatura dentro de una pelea (`combate.md` §6): stats, Pulso,
/// quiebre y estados. Dart puro y serializable (viaja en la sala).
class Combatant {
  Combatant({
    required this.id,
    required this.side,
    required this.species,
    required this.seed,
    required this.level,
    required this.elements,
    required this.maxHp,
    required this.atk,
    required this.def,
    required this.spd,
    required this.techniques,
    this.owner = '',
    this.name = '',
    this.aquatic = false,
    double? hp,
  }) : hp = hp ?? maxHp.toDouble();

  /// Desde el genoma (§6.1). [owner]: jugador dueño (compañeras).
  factory Combatant.fromGenome(
    String id,
    Side side,
    CreatureGenome g, {
    required int level,
    String owner = '',
    String? name,
  }) {
    final p = g.statPotentials;
    // Sin potenciales (no es montura): de la semilla, igual de 0,9 a 1,1.
    double f(int i) => i < p.length
        ? 0.9 + 0.05 * (p[i] - 1)
        : 0.9 + 0.05 * ((g.seed >> (i * 3)).abs() % 5);
    final sizeK = 0.8 + 0.2 * math.min(3.0, g.size);
    final el = g.species.elements;
    return Combatant(
      id: id,
      side: side,
      species: g.species.number,
      seed: g.seed,
      level: level,
      elements: el,
      maxHp: ((30 + 6 * level) * f(0) * sizeK).round(),
      atk: (8 + 2 * level) * f(1),
      def: (2 + 0.8 * level) * f(2),
      spd: (6 + 0.5 * level) * f(3),
      techniques: [for (final t in Techniques.loadout(el, level)) t.id],
      owner: owner,
      name: name ?? g.species.name,
      aquatic: g.species.aquatic,
    );
  }

  /// Nivel de una salvaje (§6.1): 2–6 según la semilla.
  static int wildLevel(int seed) => 2 + (seed.abs() % 5);

  final String id;
  final Side side;
  final int species, seed, level;
  final List<CreatureElement> elements;
  final int maxHp;
  final double atk, def, spd;
  final List<String> techniques;
  final String owner, name;
  final bool aquatic;

  double hp;

  // ── Pulso (Ecos: máx 5, empieza en 1) ──
  static const pulseMax = 5, pulseStart = 1;
  int pulse = pulseStart;

  // ── Defender ──
  bool defending = false, guardStreak = false;

  // ── Quiebre ──
  double breakGauge = 0;
  int breaks = 0;
  bool fissured = false, breakSkip = false;

  /// Turnos que le quedan de vulnerable (salvaje quebrada) o de ×1,25
  /// (compañera quebrada).
  int vulnerable = 0;

  /// Base del umbral de las salvajes (lo fija la batalla al empezar).
  double breakBase = 12;

  /// Estados: pilas o turnos.
  final Map<Status, int> statuses = {};

  /// Turnos sin poder enlodarse (tras Quebradiza) y Quebradiza.
  int mudImmune = 0;
  bool brittle = false;

  /// Sumergida más allá del pecho (zona de agua, terrestre).
  bool sunk = false;

  /// En una zona de agua y terrestre: lenta.
  bool slowInWater = false;

  bool get tired => hp <= 0;

  /// Umbral de quiebre (Ecos: crece 25 % por quiebre, tope ×2).
  double get breakMax => side == Side.wild
      ? breakBase * (1 + 0.25 * breaks).clamp(1.0, 2.0)
      : 100 * (1 + 0.25 * breaks).clamp(1.0, 2.0);

  /// Rapidez efectiva: −6 % por pila de Enlodado, −30 % lenta en agua.
  double get speed {
    var s = spd * (1 - 0.06 * (statuses[Status.mud] ?? 0));
    if (slowInWater) s *= 0.7;
    return s;
  }

  /// % de defensa (Ecos: tope 60 %).
  double get defensePercent => math.min(0.6, def * 0.03);

  void gainPulse([int n = 1]) => pulse = math.min(pulseMax, pulse + n);

  List<Technique> get loadout => [
    for (final id in techniques) ?Techniques.byId(id),
  ];

  Map<String, Object?> toJson() => {
    'id': id,
    'sd': side.index,
    'n': species,
    's': seed,
    'lv': level,
    'el': [for (final e in elements) e.index],
    'mh': maxHp,
    'a': atk,
    'd': def,
    'v': spd,
    't': techniques,
    'o': owner,
    'nm': name,
    'aq': aquatic,
    'hp': hp,
    'p': pulse,
    'df': defending,
    'gs': guardStreak,
    'bg': breakGauge,
    'bk': breaks,
    'fi': fissured,
    'bs': breakSkip,
    'vu': vulnerable,
    'bb': breakBase,
    'st': {for (final e in statuses.entries) '${e.key.index}': e.value},
    'mi': mudImmune,
    'br': brittle,
    'su': sunk,
    'sw': slowInWater,
  };

  factory Combatant.fromJson(Map<String, Object?> j) {
    double d(String k) => (j[k]! as num).toDouble();
    int i(String k) => (j[k]! as num).toInt();
    final c = Combatant(
      id: j['id']! as String,
      side: Side.values[i('sd')],
      species: i('n'),
      seed: i('s'),
      level: i('lv'),
      elements: [
        for (final e in (j['el']! as List))
          CreatureElement.values[(e as num).toInt()],
      ],
      maxHp: i('mh'),
      atk: d('a'),
      def: d('d'),
      spd: d('v'),
      techniques: (j['t']! as List).cast<String>(),
      owner: j['o'] as String? ?? '',
      name: j['nm'] as String? ?? '',
      aquatic: j['aq'] == true,
      hp: d('hp'),
    );
    c
      ..pulse = i('p')
      ..defending = j['df'] == true
      ..guardStreak = j['gs'] == true
      ..breakGauge = d('bg')
      ..breaks = i('bk')
      ..fissured = j['fi'] == true
      ..breakSkip = j['bs'] == true
      ..vulnerable = i('vu')
      ..breakBase = d('bb')
      ..mudImmune = i('mi')
      ..brittle = j['br'] == true
      ..sunk = j['su'] == true
      ..slowInWater = j['sw'] == true;
    final st = (j['st'] as Map?) ?? const {};
    for (final e in st.entries) {
      c.statuses[Status.values[int.parse(e.key as String)]] = (e.value as num)
          .toInt();
    }
    return c;
  }
}
