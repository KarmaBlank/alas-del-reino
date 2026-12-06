import 'dart:math' as math;

import 'creature_family.dart';
import 'creature_genome.dart';
import 'eggs.dart';

/// Una criatura domada (`criaturas.md` §7). Se guarda en la partida del
/// jugador.
class Companion {
  Companion({
    required this.genome,
    required this.name,
    this.level = 1,
    this.satiety = 100,
    this.xp = 0,
    this.age,
    this.hatched = false,
  });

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
    );
    return true;
  }
  String name;
  int level;

  /// Saciedad de montura (0–100, §4.3 del paraguas).
  double satiety;

  /// Experiencia de pelea (`combate.md` §6.4): sube de nivel con 20 ×
  /// nivel.
  int xp;

  /// Suma [points]. Devuelve los niveles nuevos alcanzados.
  List<int> gainXp(int points) {
    xp += points;
    final reached = <int>[];
    while (xp >= 20 * level) {
      xp -= 20 * level;
      level++;
      reached.add(level);
    }
    return reached;
  }

  SpeciesDef get species => genome.species;

  /// Distancia a la que sigue al jugador (§7.2).
  double get followDistance => 1.5 + 1.2 * genome.size;

  Map<String, Object> toJson() => {
    'n': species.number,
    's': genome.seed,
    'name': name,
    'lv': level,
    'sat': satiety,
    'xp': xp,
    'age': ?age,
    if (hatched) 'h': 1,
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
      ),
      name: j['name'] as String? ?? '',
      level: (j['lv'] as num?)?.toInt() ?? 1,
      satiety: (j['sat'] as num?)?.toDouble() ?? 100,
      xp: (j['xp'] as num?)?.toInt() ?? 0,
      age: age,
      hatched: hatched,
    );
  }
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
    outIndex = _last.clamp(0, party.length - 1);
    return out;
  }

  /// Elige una de la rueda (mantener V). Devuelve false si no puede
  /// estar ahí (en gris en la rueda, §7.4).
  bool choose(int index, Terrain here) {
    if (index < 0 || index >= party.length) return false;
    if (!canBeAt(party[index].species, here)) return false;
    outIndex = index;
    _last = index;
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
  };

  factory CompanionParty.fromJson(Map<String, Object?> j) {
    final p = CompanionParty();
    for (final c in (j['party'] as List? ?? const [])) {
      p.party.add(Companion.fromJson((c as Map).cast<String, Object?>()));
    }
    for (final c in (j['stable'] as List? ?? const [])) {
      p.stable.add(Companion.fromJson((c as Map).cast<String, Object?>()));
    }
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
