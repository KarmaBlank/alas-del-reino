import 'dart:math' as math;

import 'creature_family.dart';
import 'gear.dart';
import 'creature_genome.dart';
import 'creature_upgrades.dart';
import 'eggs.dart';
import 'trust.dart';

/// Una criatura domada (`criaturas.md` §7). Se guarda en la partida del
/// jugador.
class Companion {
  Companion({
    required this.genome,
    required this.name,
    this.level = 1,
    this.xp = 0,
    this.age,
    this.hatched = false,
    this.bond = BondRules.start,
    CreatureUpgrades? upgrades,
    Gear? gear,
  }) : upgrades = upgrades ?? CreatureUpgrades(),
       gear = gear ?? Gear();

  /// Una cría recién salida de [egg] (§16.5): confianza plena, nivel 1,
  /// tamaño de cría y la variante rara 1 de cada 64.
  factory Companion.hatch(CreatureEgg egg, {String? name}) => Companion(
    genome: CreatureGenome(
      egg.def,
      egg.seed,
      growth: Growth.step(0),
      rareOdds: Growth.rareChance,
    ),
    name: name ?? egg.def.name,
    age: 0,
    hatched: true,
    bond: BondRules.hatched,
  );

  /// Cambia al crecer (tamaño y, al ser adulta, la etapa del Códice).
  CreatureGenome genome;

  /// Segundos de juego con ella desde que nació; null si ya es adulta.
  double? age;

  /// Salió de un huevo (su variante rara se sorteó 1 de 64).
  final bool hatched;

  bool get isYoung => age != null;

  /// Una cría no se monta hasta que es adulta (§16.5).
  bool get canRide => genome.rideable;

  /// 'cría', 'joven' o 'adulta'.
  String get stage => Growth.stage(age ?? Growth.adultAt);

  /// Si [grow] con [dt] cambiaría lo que se dibuja (sin crecer).
  bool wouldChange(double dt) {
    final a = age;
    if (a == null) return false;
    return a + dt >= Growth.adultAt || Growth.step(a + dt) != genome.growth;
  }

  /// Pasa [dt] s de juego. Devuelve true si cambió lo que se dibuja (un
  /// paso de 5 % de tamaño o la etapa siguiente): hay que rearmar la
  /// malla.
  bool grow(double dt) {
    final a = age;
    if (a == null) return false;
    final now = a + dt;
    if (now >= Growth.adultAt) {
      age = null;
      final next = speciesByNumber(species.adult ?? -1);
      genome = CreatureGenome(
        next ?? species,
        genome.seed,
        rareOdds: genome.rareOdds,
        coat: genome.coat,
      );
      return true;
    }
    age = now;
    final step = Growth.step(now);
    if (step == genome.growth) return false;
    genome = CreatureGenome(
      species,
      genome.seed,
      growth: step,
      rareOdds: genome.rareOdds,
      coat: genome.coat,
    );
    return true;
  }

  /// Lleva el pelaje raro (`codice_v2.md` §2): se pone y se quita.
  bool get coat => genome.coat;
  set coat(bool on) {
    if (on == genome.coat) return;
    genome = CreatureGenome(
      species,
      genome.seed,
      growth: genome.growth,
      rareOdds: genome.rareOdds,
      coat: on,
    );
  }
  String name;
  int level;

  /// Experiencia de pelea (`combate.md` §6.4): sube de nivel con 20 ×
  /// nivel.
  int xp;

  /// Nivel máximo (`criaturas.md` §17.5).
  static const maxLevel = 30;

  /// Experiencia para el nivel siguiente (0 en el máximo).
  int get xpToNext => level >= maxLevel ? 0 : 20 * level;

  /// Suma [points] de una pelea ganada (`combate.md` §8.5): también sube
  /// el vínculo (§17.4). Devuelve los niveles nuevos alcanzados.
  List<int> gainXp(int points) {
    if (points > 0) BondRules.fightWon(this);
    if (level >= maxLevel) {
      xp = 0;
      return const [];
    }
    xp += points;
    final reached = <int>[];
    while (level < maxLevel && xp >= 20 * level) {
      xp -= 20 * level;
      level++;
      reached.add(level);
    }
    if (level >= maxLevel) xp = 0;
    return reached;
  }

  // ── Vínculo, mejoras y equipo (§17.4, §17.6, §17.7) ──────────────────

  /// Vínculo 0–100 (5 corazones). Nunca baja.
  double bond;

  /// Corazones llenos del vínculo (0–5).
  int get hearts => Hearts.of(bond);

  /// Los corazones en texto: `♥♥♥♡♡`.
  String get heartsLabel => '♥' * hearts + '♡' * (Hearts.max - hearts);

  /// Rangos que se le subieron.
  final CreatureUpgrades upgrades;

  /// Lo que lleva puesto (`fauna_por_planeta.md` §5): silla, alforjas y
  /// dos amuletos.
  final Gear gear;

  /// Puntos de mejora libres.
  int get upgradePoints => upgrades.points(level);

  /// Sube [stat] un rango si hay punto y el vínculo alcanza.
  bool raise(CreatureStat stat) => upgrades.raise(stat, level, bond);

  /// Se pone [id]. Devuelve (se pudo, lo que se quitó → al inventario).
  (bool, String?) equip(String id, {int? amulet}) {
    final r = gear.equip(id, GearBody.of(species), amulet: amulet);
    return (r.ok, r.previous);
  }

  /// Quita lo de [slot] (vuelve al inventario).
  String? unequip(GearSlot slot, [int index = 0]) => gear.unequip(slot, index);

  SpeciesDef get species => genome.species;

  /// Distancia a la que sigue al jugador (§7.2).
  double get followDistance => 1.5 + 1.2 * genome.size;

  Map<String, Object> toJson() => {
    'n': species.number,
    's': genome.seed,
    'name': name,
    'lv': level,
    'xp': xp,
    'age': ?age,
    if (hatched) 'h': 1,
    if (coat) 'p': 1,
    'bond': bond,
    'up': upgrades.toJson(),
    'gear': gear.toJson(),
  };

  factory Companion.fromJson(Map<String, Object?> j) {
    final age = (j['age'] as num?)?.toDouble();
    final hatched = j['h'] != null;
    return Companion(
      genome: CreatureGenome(
        speciesByNumber((j['n'] as num).toInt())!,
        (j['s'] as num).toInt(),
        growth: age == null ? 1 : Growth.step(age),
        rareOdds: hatched ? Growth.rareChance : rareChance,
        coat: j['p'] != null,
      ),
      name: j['name'] as String? ?? '',
      level: (j['lv'] as num?)?.toInt() ?? 1,
      // 'sat' (saciedad) de partidas viejas se ignora: las monturas ya no
      // tienen hambre (`loop_criaturas.md` §4.3).
      xp: (j['xp'] as num?)?.toInt() ?? 0,
      age: age,
      hatched: hatched,
      // Partida vieja: ya era tuya, 3 corazones (§17.10).
      bond: ((j['bond'] as num?)?.toDouble() ?? BondRules.start).clamp(
        0.0,
        100.0,
      ),
      upgrades: CreatureUpgrades.fromJson(
        (j['up'] as Map?)?.cast<String, Object?>(),
      ),
      gear: Gear.fromJson(j['gear']),
    );
  }
}

/// Cómo sube el vínculo de una compañera (`criaturas.md` §17.4).
abstract final class BondRules {
  /// Domada por comida: el vínculo que tenía (al menos esto).
  static const start = TrustRules.tameAt;

  /// Absorbida tras pelear: 2 corazones (§17.3).
  static const absorbed = 40.0;

  /// Salida de un huevo: te conoce desde que nació.
  static const hatched = 80.0;

  static const favoriteFood = 4.0, otherFood = 1.0;
  static const fight = 3.0;

  /// +1 cada 2 min afuera o montada.
  static const perSecondOut = 1 / 120;

  /// Cada cuánto vale darle de comer (s).
  static const foodCooldown = 10.0;

  static void _add(Companion c, double d) =>
      c.bond = (c.bond + d).clamp(0.0, 100.0);

  /// Le das [given] (su favorita: [Companion.species]). Devuelve lo que
  /// sumó al vínculo (0 si aún no le toca: [sinceLast] < 10 s).
  static double feed(Companion c, Food given, {double sinceLast = 1e9}) {
    if (sinceLast < foodCooldown) return 0;
    final fav = given == c.species.favorite;
    final gain = fav ? favoriteFood : otherFood;
    _add(c, gain);
    return gain;
  }

  /// Ganó una pelea con ella afuera.
  static void fightWon(Companion c) => _add(c, fight);

  /// [dt] s afuera o montada.
  static void timeOut(Companion c, double dt) => _add(c, perSecondOut * dt);
}

/// Dónde está parada (o montada) una criatura, para saber si puede salir.
enum Terrain { dry, shallowWater, deepWater }

/// El grupo del jugador (§7.1): 4 además del ave, el resto al establo.
class CompanionParty {
  CompanionParty();

  static const size = 4;

  final List<Companion> party = [];
  final List<Companion> stable = [];

  /// Índice en [party] de la que está fuera (null: ninguna).
  int? outIndex;

  /// La última que salió (V la saca o la guarda).
  int _last = 0;

  /// La última afuera fue el ave (V la invoca a ella, §7.1.1).
  bool birdLast = false;

  /// La que V invoca: el índice de la última compañera.
  int get last => party.isEmpty ? 0 : _last.clamp(0, party.length - 1);

  Companion? get out => outIndex == null ? null : party[outIndex!];

  /// Suma una recién domada: al grupo si hay lugar, si no al establo.
  void add(Companion c) {
    if (party.length < size) {
      party.add(c);
    } else {
      stable.add(c);
    }
  }

  /// V: saca la última o guarda la que está fuera.
  Companion? toggle() {
    if (outIndex != null) {
      outIndex = null;
      return null;
    }
    if (party.isEmpty) return null;
    outIndex = last;
    birdLast = false;
    return out;
  }

  /// Elige una de la rueda (mantener V). Devuelve false si no puede
  /// estar ahí (en gris en la rueda, §7.4).
  bool choose(int index, Terrain here) {
    if (index < 0 || index >= party.length) return false;
    if (!canBeAt(party[index].species, here)) return false;
    outIndex = index;
    _last = index;
    birdLast = false;
    return true;
  }

  /// Una acuática no sale en tierra seca; una terrestre sí sale en el agua
  /// (va lenta), salvo que sea honda y la saques montado.
  static bool canBeAt(SpeciesDef s, Terrain here) {
    final swims = s.mount == MountKind.water || s.aquatic;
    return switch (here) {
      Terrain.dry => !swims,
      Terrain.shallowWater => true,
      Terrain.deepWater =>
        swims || s.mount == MountKind.amphibious || s.mount == MountKind.air,
    };
  }

  Map<String, Object> toJson() => {
    'v': 1,
    'party': [for (final c in party) c.toJson()],
    'stable': [for (final c in stable) c.toJson()],
    // Quién está afuera y quién salió último (§7.1.1): se guarda en la
    // partida y viaja al coop.
    'out': ?outIndex,
    'last': _last,
    if (birdLast) 'bird': 1,
  };

  factory CompanionParty.fromJson(Map<String, Object?> j) {
    final p = CompanionParty();
    for (final c in (j['party'] as List? ?? const [])) {
      p.party.add(Companion.fromJson((c as Map).cast<String, Object?>()));
    }
    for (final c in (j['stable'] as List? ?? const [])) {
      p.stable.add(Companion.fromJson((c as Map).cast<String, Object?>()));
    }
    final out = (j['out'] as num?)?.toInt();
    if (out != null && out >= 0 && out < p.party.length) p.outIndex = out;
    p._last = ((j['last'] as num?)?.toInt() ?? 0).clamp(0, 1 << 20);
    p.birdLast = j['bird'] != null;
    return p;
  }
}

/// Velocidad de una montura en el agua (§7.3, §4.4 del paraguas).
abstract final class MountWater {
  /// Factor de velocidad de una terrestre según la hondura relativa a su
  /// altura de lomo (0 = seco, 1 = el agua le llega al lomo).
  static double landMountInWater(double depthOverBack) {
    if (depthOverBack <= 0) return 1;
    // Patas (~0,35 del lomo) 70 %, pecho (~0,7) 35 %, lomo (1) 10 %.
    const pts = [(0.0, 1.0), (0.35, 0.7), (0.7, 0.35), (1.0, 0.1)];
    for (var i = 1; i < pts.length; i++) {
      final (x1, y1) = pts[i];
      if (depthOverBack <= x1) {
        final (x0, y0) = pts[i - 1];
        final t = (depthOverBack - x0) / (x1 - x0);
        return y0 + (y1 - y0) * t;
      }
    }
    return 0.1;
  }

  /// Una acuática en tierra se arrastra al 15 %.
  static const waterMountOnLand = 0.15;

  /// Factor de velocidad de [s] según dónde está.
  static double factor(SpeciesDef s, Terrain here, double depthOverBack) {
    final swims = s.mount == MountKind.water || s.aquatic;
    if (s.mount == MountKind.amphibious) return 0.6;
    if (swims) return here == Terrain.dry ? waterMountOnLand : 1;
    return landMountInWater(math.max(0, depthOverBack));
  }
}
