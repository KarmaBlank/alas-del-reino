import '../../building/domain/plants.dart';
import '../../creatures/domain/creature_family.dart';
import '../../fishing/domain/fish_catalog.dart';

/// Los oficios de las criaturas en la granja (`granja.md` §9).
enum FarmJob {
  /// Riega la huerta (elemento Agua).
  water,

  /// Cosecha lo maduro y vuelve a sembrar (elemento Planta).
  cultivate,

  /// Lleva los productos de los corrales al cofre (montables de tierra,
  /// anfibias o grandes).
  carry,

  /// Piedra, pedernal y cristal (Tierra o Piedra; antes «traer piedras»).
  mine,

  /// Un pez por vuelta si hay agua cerca (acuáticas o montura de agua).
  fish,
}

/// Qué hace cada compañera, cuánto y cómo se dice. Dart puro: no lee la
/// compañera entera (nivel y corazones llegan como números), así sirve
/// igual con la doma de hoy y la que venga.
abstract final class HelperJobs {
  /// Las grandes cargan aunque no se monten (tamaño en u).
  static const carrySize = 0.7;

  /// Tope trabajando por base (`mundo_vivo.md` §5.3).
  static const maxPerBase = 10;

  /// Vínculo: +1 cada tantas vueltas trabajando.
  static const tripsPerBond = 10;

  /// Agua a ≤ esto del centro de la base para pescar (u).
  static const fishReach = 30.0;

  /// Afuera contigo: la ventana de clavar de la pesca, 25 % más ancha.
  static const fishingBonus = 0.25;

  /// Afuera contigo: uno de cada tantos bloques que rompes con el pico da
  /// uno más (la que mina).
  static const mineEvery = 3;

  /// El bloque número [broken] (desde 1) da uno más.
  static bool mineBonus(int broken) => broken > 0 && broken % mineEvery == 0;

  /// Los oficios de una especie: salen de su elemento y su forma.
  static Set<FarmJob> of({
    required Iterable<CreatureElement> elements,
    required MountKind mount,
    required bool aquatic,
    required double size,
  }) => {
    for (final e in elements)
      ...switch (e) {
        CreatureElement.water => const [FarmJob.water],
        CreatureElement.plant => const [FarmJob.cultivate],
        CreatureElement.earth || CreatureElement.stone => const [FarmJob.mine],
        _ => const <FarmJob>[],
      },
    if (mount == MountKind.land ||
        mount == MountKind.amphibious ||
        size >= carrySize)
      FarmJob.carry,
    if (aquatic || mount == MountKind.water) FarmJob.fish,
  };

  /// Cuánto rinde a [level]: ×(1 + 0,02 · (nivel − 1)).
  static double scale(int level) => 1 + 0.02 * (level - 1).clamp(0, 99);

  /// [n] por el nivel, redondeado por la tirada [roll] (la parte que
  /// sobra sale con esa probabilidad).
  static int scaled(int n, int level, int roll) {
    final x = n * scale(level);
    final whole = x.floor();
    final frac = x - whole;
    return whole + ((roll % 1000) / 1000 < frac ? 1 : 0);
  }

  /// Una vuelta de minar: piedra 2–4, pedernal (1 de 2) y cristal (1 de
  /// 3). Con 4 corazones o más, una tirada extra de lo «a veces».
  static Map<String, int> mineTrip(int level, int hearts, int roll) {
    final out = <String, int>{};
    void add(String id, int n) {
      if (n > 0) out[id] = (out[id] ?? 0) + n;
    }

    add('piedra', scaled(2 + roll % 3, level, roll ~/ 3));
    final tries = hearts >= 4 ? 2 : 1;
    for (var t = 0; t < tries; t++) {
      final r = mixRoll(roll, t, 0x31);
      if (r % 2 == 0) add('pedernal', 1);
      if ((r ~/ 2) % 3 == 0) add('cristal', 1);
    }
    return out;
  }

  /// Una vuelta de pescar en [water] (o nada si la base no tiene agua
  /// cerca).
  static Map<String, int> fishTrip(
      FishWater? water, int level, int roll, {required bool night}) {
    if (water == null) return const {};
    final c = FishCatalog.roll(water,
        night: night,
        power: 0.5,
        r1: (roll % 997) / 997,
        r2: ((roll ~/ 997) % 991) / 991,
        r3: ((roll ~/ 7) % 89) / 89);
    return {c.def.itemId: scaled(1, level, roll ~/ 11)};
  }

  /// Multiplica lo cosechado por el nivel (§9.1, «progreso»).
  static Map<String, int> harvest(Map<String, int> got, int level, int roll) =>
      {
        for (final e in got.entries)
          e.key: scaled(e.value, level, mixRoll(roll, e.key.hashCode)),
      };

  /// Vínculo ganado al pasar de [before] a [after] vueltas.
  static int bondFrom(int before, int after) =>
      after ~/ tripsPerBond - before ~/ tripsPerBond;

  /// El texto del oficio para la ficha (`menu_criaturas.md`): qué hace en
  /// la base y qué afuera contigo.
  static List<({String job, String base, String out})> describe(
          Set<FarmJob> jobs) =>
      [
        for (final j in FarmJob.values)
          if (jobs.contains(j))
            switch (j) {
              FarmJob.water => (
                  job: 'Regar',
                  base: 'Moja la huerta y las macetas cada 2 min',
                  out: '—',
                ),
              FarmJob.cultivate => (
                  job: 'Cultivar',
                  base: 'Cosecha lo maduro y vuelve a sembrar',
                  out: '—',
                ),
              FarmJob.carry => (
                  job: 'Cargar',
                  base: 'Lleva huevos, lana, leche y trufas al cofre',
                  out: '+4 casillas en las alforjas del ave',
                ),
              FarmJob.mine => (
                  job: 'Minar',
                  base: 'Trae piedra, pedernal y a veces cristal',
                  out: '1 de cada 3 bloques que picas da uno más',
                ),
              FarmJob.fish => (
                  job: 'Pescar',
                  base: 'Trae un pez si hay agua cerca de la base',
                  out: 'La picada dura 25 % más',
                ),
            },
      ];
}
