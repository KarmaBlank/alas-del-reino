import '../../building/domain/plants.dart';
import '../../creatures/domain/creature_family.dart';
import '../../fishing/domain/fish_catalog.dart';

/// Las tareas de las ayudantes en la granja (`granja.md` §9.1). El orden
/// es el de la lista de tareas al asignar (§9.2).
enum FarmJob {
  /// Ara las celdas con estaca (Tierra o Piedra; la gente).
  till,

  /// Siembra lo arado vacío con su plan, del saco de semillas (Planta).
  sow,

  /// Riega la huerta (elemento Agua).
  water,

  /// Cosecha lo maduro y vuelve a sembrar (elemento Planta).
  cultivate,

  /// Cuida los animales: lleva los productos de los corrales al cofre
  /// (montables de tierra, anfibias o grandes; antes «Cargar»).
  carry,

  /// Piedra, pedernal y cristal (Tierra o Piedra; antes «traer piedras»).
  mine,

  /// Un pez por vuelta si hay agua cerca (acuáticas o montura de agua).
  fish,

  // Las estaciones (§9.7): toman pedidos de la cola, buscan los
  // materiales en los cofres y entregan el producto.

  /// Mesa de trabajo (Planta o Tierra; carpinteras).
  bench,

  /// Horno o fundición (Fuego; herreras).
  smelt,

  /// Yunque (Piedra, o Fuego y grande; herreras).
  forge,

  /// Telar (Planta o Viento: fibras y plumas; tejedoras).
  weave,

  /// Leñera: madera para el horno (Tierra, Piedra o grande; la gente de
  /// campo y las carpinteras, con hacha; `progresion_y_automatizacion.md`
  /// §4.1).
  chop,

  /// Cofre de acarreo: lleva lo de un cofre a otro (Viento, las que cargan
  /// y la gente de campo; `progresion_y_automatizacion.md` §4.2).
  haul,
}

/// Las estaciones donde fabrican las ayudantes (§9.7). El nombre es el
/// que usa la cola de pedidos de Recursos.
enum CraftStation { bench, kiln, loom, anvil, woodpile, haul }

/// El oficio de la gente contratada (§9.7). Se guarda con su nombre.
enum HandTrade {
  /// La huerta y los animales (lo de antes de §9.7).
  campo,

  /// Horno y yunque.
  herreria,

  /// Telar.
  tejido,

  /// Mesa de trabajo.
  carpinteria,
}

/// La tarea asignada a una ayudante (§9.2): todo lo que sabe, una de sus
/// aptitudes o descansa. Se guarda como texto: `todo`, el nombre de la
/// tarea (`water`…) o `descansa`.
abstract final class HelperTask {
  static const all = 'todo', rest = 'descansa';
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

  /// Las aptitudes de una especie: salen de su elemento y su forma.
  static Set<FarmJob> of({
    required Iterable<CreatureElement> elements,
    required MountKind mount,
    required bool aquatic,
    required double size,
  }) => {
    for (final e in elements)
      ...switch (e) {
        CreatureElement.water => const [FarmJob.water],
        CreatureElement.plant =>
          const [FarmJob.sow, FarmJob.cultivate, FarmJob.bench, FarmJob.weave],
        CreatureElement.earth =>
          const [FarmJob.till, FarmJob.mine, FarmJob.bench, FarmJob.chop],
        CreatureElement.stone =>
          const [FarmJob.till, FarmJob.mine, FarmJob.forge, FarmJob.chop],
        CreatureElement.fire => [
            FarmJob.smelt,
            if (size >= carrySize) FarmJob.forge,
          ],
        CreatureElement.wind => const [FarmJob.weave, FarmJob.haul],
        _ => const <FarmJob>[],
      },
    if (mount == MountKind.land ||
        mount == MountKind.amphibious ||
        size >= carrySize)
      FarmJob.carry,
    if (size >= carrySize) FarmJob.chop,
    if (mount == MountKind.land ||
        mount == MountKind.amphibious ||
        size >= carrySize)
      FarmJob.haul,
    if (aquatic || mount == MountKind.water) FarmJob.fish,
  };

  /// Lo que sabe hacer toda la gente contratada (§9.4): la huerta y los
  /// animales, no minar ni pescar.
  static const people = {
    FarmJob.till,
    FarmJob.sow,
    FarmJob.water,
    FarmJob.cultivate,
    FarmJob.carry,
  };

  /// Lo que sabe la gente con el oficio [t] (§9.7).
  static Set<FarmJob> trade(HandTrade t) => switch (t) {
        HandTrade.campo => const {...people, FarmJob.chop, FarmJob.haul},
        HandTrade.herreria => const {FarmJob.smelt, FarmJob.forge},
        HandTrade.tejido => const {FarmJob.weave},
        HandTrade.carpinteria => const {FarmJob.bench, FarmJob.chop},
      };

  /// La estación de una tarea de fabricar (null: no es de estación).
  static CraftStation? stationOf(FarmJob j) => switch (j) {
        FarmJob.bench => CraftStation.bench,
        FarmJob.smelt => CraftStation.kiln,
        FarmJob.forge => CraftStation.anvil,
        FarmJob.weave => CraftStation.loom,
        FarmJob.chop => CraftStation.woodpile,
        FarmJob.haul => CraftStation.haul,
        _ => null,
      };

  /// Las estaciones que sabe usar con [jobs].
  static Set<CraftStation> stations(Set<FarmJob> jobs) =>
      {for (final j in jobs) ?stationOf(j)};

  /// La gente trabaja como una compañera de este nivel.
  static const peopleLevel = 10;

  /// Gente por base (§9.1).
  static const peoplePerBase = 3;

  /// Tope de trabajadores animados a la vez
  /// (`progresion_y_automatizacion.md` §4.4): criaturas que pasean más
  /// gente.
  static const maxAnimated = 8;

  /// Los de [all] que se dibujan caminando: los más cercanos a la cámara
  /// ([distance]) hasta completar [maxAnimated] con las [walking] que ya
  /// pasean. Los demás trabajan «a saltos», sin dibujarse.
  static List<T> animated<T>(
    List<T> all,
    double Function(T x) distance,
    int walking,
  ) {
    final room = (maxAnimated - walking).clamp(0, maxAnimated);
    if (all.length <= room) return all;
    final sorted = [...all]
      ..sort((a, b) => distance(a).compareTo(distance(b)));
    return sorted.take(room).toList();
  }

  /// Estacas que ara cada ayudante por vuelta de 120 s (§9.3).
  static const tillPerTrip = 4;

  /// Tope de cada semilla en el saco de la base.
  static const sackMax = 30;

  /// Semillas que se guardan en el saco con un clic (§9.2).
  static const sackPut = 5;

  /// La lista de tareas para asignar (§9.2): todo, cada aptitud en orden,
  /// descansa y, si [canFire] (gente), «¿despedir?».
  static List<String> cycle(Set<FarmJob> skills, {bool canFire = false}) => [
        HelperTask.all,
        for (final j in FarmJob.values)
          if (skills.contains(j)) j.name,
        HelperTask.rest,
        if (canFire) fire,
      ];

  /// La tarea de «¿despedir?» (solo la gente; no se guarda).
  static const fire = 'despedir';

  /// La tarea que sigue a [task] en la lista.
  static String next(Set<FarmJob> skills, String task, {bool canFire = false}) {
    final l = cycle(skills, canFire: canFire);
    final i = l.indexOf(task);
    return l[(i + 1) % l.length];
  }

  /// Qué hace con la tarea [task]: todo lo que sabe, una sola o nada.
  /// Una tarea que ya no sabe (o rara) cuenta como todo.
  static Set<FarmJob> active(Set<FarmJob> skills, String task) {
    if (task == HelperTask.rest || task == fire) return const {};
    for (final j in FarmJob.values) {
      if (j.name == task) return skills.contains(j) ? {j} : skills;
    }
    return skills;
  }

  /// El nombre de la tarea para los avisos.
  static String label(String task) => switch (task) {
        HelperTask.all => 'Todo lo que sabe',
        HelperTask.rest => 'Descansa',
        fire => '¿Despedir? (E otra vez)',
        _ => FarmJob.values
                .where((j) => j.name == task)
                .map(jobName)
                .firstOrNull ??
            'Todo lo que sabe',
      };

  static String jobName(FarmJob j) => switch (j) {
        FarmJob.till => 'Arar',
        FarmJob.sow => 'Sembrar',
        FarmJob.water => 'Regar',
        FarmJob.cultivate => 'Cosechar',
        FarmJob.carry => 'Cuidar animales',
        FarmJob.mine => 'Minar',
        FarmJob.fish => 'Pescar',
        FarmJob.bench => 'Carpintería',
        FarmJob.smelt => 'Fundir',
        FarmJob.forge => 'Forjar',
        FarmJob.weave => 'Tejer',
        FarmJob.chop => 'Leñar',
        FarmJob.haul => 'Acarrear',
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
              FarmJob.till => (
                  job: 'Arar',
                  base: 'Ara las celdas con estaca',
                  out: '—',
                ),
              FarmJob.sow => (
                  job: 'Sembrar',
                  base: 'Siembra lo arado vacío con semillas del saco',
                  out: '—',
                ),
              FarmJob.water => (
                  job: 'Regar',
                  base: 'Moja la huerta y las macetas cada 2 min',
                  out: '—',
                ),
              FarmJob.cultivate => (
                  job: 'Cosechar',
                  base: 'Cosecha lo maduro y vuelve a sembrar',
                  out: '—',
                ),
              FarmJob.carry => (
                  job: 'Cuidar animales',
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
              FarmJob.bench => (
                  job: 'Carpintería',
                  base: 'Hace los pedidos de la mesa de trabajo',
                  out: '—',
                ),
              FarmJob.smelt => (
                  job: 'Fundir',
                  base: 'Hace los pedidos del horno',
                  out: '—',
                ),
              FarmJob.forge => (
                  job: 'Forjar',
                  base: 'Hace los pedidos del yunque',
                  out: '—',
                ),
              FarmJob.weave => (
                  job: 'Tejer',
                  base: 'Hace los pedidos del telar',
                  out: '—',
                ),
              FarmJob.chop => (
                  job: 'Leñar',
                  base: 'Hace leña en la leñera (la gente, con hacha)',
                  out: '—',
                ),
              FarmJob.haul => (
                  job: 'Acarrear',
                  base: 'Lleva lo de un cofre de acarreo a su destino',
                  out: '—',
                ),
            },
      ];
}
