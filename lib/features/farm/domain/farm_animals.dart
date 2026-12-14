import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../creatures/domain/creature_genome.dart' show mixSeed;
import '../../creatures/domain/planet_codex.dart';
import '../../creatures/domain/planet_names.dart' show Phonotactics;
import '../../wildlife/domain/game_animals.dart';
import '../../wildlife/domain/surface_cells.dart';
import '../../wildlife/domain/wild_spawner.dart';
import 'farm_items.dart';

/// Una especie de granja (`granja.md` §5.1): el cuerpo y la vida salen de
/// la fauna ([def]); aquí lo de la granja.
class FarmSpecies {
  const FarmSpecies(this.id, this.def, this.foods, this.product, this.every,
      {this.extra, this.extraEvery = 0});

  /// Id estable (`gallina`, `oveja`…): guardado, sala y objeto cargado.
  final String id;
  final AnimalDef def;

  /// Lo que come: atrae, enamora y hace crecer a la cría.
  final Set<String> foods;

  /// Lo que da (objeto) y cada cuántos segundos del mundo. Vacío: no da
  /// nada vivo (el ciervo, que se cría por carne y cuero).
  final String product;
  final double every;

  /// Un segundo producto vivo y su ritmo (las plumas de la gallina,
  /// `fauna_por_planeta.md` §3).
  final String? extra;
  final double extraEvery;

  /// El nombre que se muestra. En un planeta generado
  /// (`fauna_por_planeta.md` §6), el de la semilla con el rol entre
  /// paréntesis: «Tavua (vaca)». El rol sigue mandando en el ícono, la
  /// comida y lo que da; el id no cambia (guardado y sala).
  String get name {
    final codex = PlanetCodex.active;
    if (codex.isClassic) return def.name;
    return '${FarmAnimals.planetName(codex.seed, this)} ($role)';
  }

  /// El nombre del animal cargado en un planeta generado: «Tavua
  /// (gallina) dormida».
  String get sleepingName =>
      '$name ${role == 'cerdo' || role == 'venado' ? 'dormido' : 'dormida'}';

  /// El rol en una palabra (vaca, oveja, cerdo, gallina…).
  String get role => switch (id) {
    'uro' => 'vaca',
    'ciervo' => 'venado',
    _ => id,
  };

  /// El objeto del animal cargado («dormido»).
  String get item => FarmItems.animal(id);

  bool eats(String? item) =>
      item != null &&
      (foods.contains(item) || (foods.contains('*semilla') &&
          item.startsWith('semilla_')));
}

abstract final class FarmAnimals {
  // Lo que come cada rol (`fauna_por_planeta.md` §3): la «hierba» es la
  // fibra que se junta del pasto.
  static const hen = FarmSpecies('gallina', Animals.hen,
      {'trigo_dorado', '*semilla'}, 'huevo', 300,
      extra: 'pluma', extraEvery: 450);
  static const sheep = FarmSpecies('oveja', Animals.sheep,
      {'trigo_dorado', 'helecho_dulce', 'fibra'}, FarmItems.lana, 600);
  static const goat = FarmSpecies('cabra', Animals.goat,
      {'helecho_dulce', 'hoja'}, FarmItems.leche, 480);
  static const pig = FarmSpecies('cerdo', Animals.pig,
      {'papa_piedra', 'nabo_claro', 'calabaza_sendero', 'baya'},
      FarmItems.trufa, 900);

  /// La vaca (§3): el uro se captura y da leche viva.
  static const aurochs = FarmSpecies('uro', Animals.aurochs,
      {'trigo_dorado', 'fibra'}, FarmItems.leche, 420);

  /// El venado (§3): no da nada vivo; se cría por carne y cuero.
  static const deer = FarmSpecies('ciervo', Animals.deer,
      {'hoja', 'baya'}, '', 0);

  /// El orden es el del guardado de antes más los nuevos al final.
  static const all = [hen, sheep, goat, pig, aurochs, deer];

  static final Map<String, FarmSpecies> _byId = {for (final s in all) s.id: s};

  static FarmSpecies? of(String id) => _byId[id];

  static final Map<(int, String), String> _names = {};

  /// El nombre propio del ganado de [s] en el planeta [seed] (§6): con
  /// las sílabas de la pradera, nunca el de un animal real.
  static String planetName(int seed, FarmSpecies s) =>
      _names[(seed, s.id)] ??= Phonotactics.of(seed, 3).name(
        math.Random(mixSeed(seed, 0xfa53 + all.indexOf(s) * 7919)),
      );

  /// La especie de un objeto cargado (`animal_oveja`), o null.
  static FarmSpecies? ofItem(String item) {
    final id = FarmItems.speciesOf(item);
    return id == null ? null : _byId[id];
  }

  /// Las que viven en [h].
  static List<FarmSpecies> livingIn(AnimalHabitat h) =>
      [for (final s in all) if (s.def.habitats.contains(h)) s];

  /// Botín al cazarlo (§5.3) o al faenarlo en el corral
  /// (`fauna_por_planeta.md` §3).
  static Map<String, int> loot(FarmSpecies s) => {...s.def.loot};
}

/// Un animal de granja salvaje que nace en una celda (§5.2).
class FarmSpawn {
  const FarmSpawn({
    required this.id,
    required this.species,
    required this.cell,
    required this.fu,
    required this.fv,
    required this.size,
    required this.shade,
    required this.seed,
    required this.group,
  });

  final int id;
  final FarmSpecies species;
  final SurfaceCell cell;
  final double fu, fv, size, shade;
  final int seed, group;
}

/// Dónde salen (§5.2): por la semilla del mundo y la celda, igual en
/// todas las PCs.
abstract final class FarmSpawner {
  /// 1 de cada 4 celdas con un grupo.
  static const groupChance = 0.25;

  /// Cerca de una base salen a la mitad.
  static const nearBaseChance = 0.5;

  /// Tope de activos y alcance (u).
  static const maxActive = 12;
  static const range = 32.0;

  /// Vuelve a nacer a los 900 s de cazado o capturado.
  static const respawnSec = 900.0;

  static const _salt = 0x6a7a1a;

  static List<FarmSpawn> spawnsIn(int worldSeed, SurfaceCell c,
      {required double heightAboveSea, bool nearBase = false}) {
    final habitat = Animals.habitatAt(
        heightAboveSea, WildSpawner.cellRoll(worldSeed, c));
    if (habitat == null) return const [];
    final kinds = FarmAnimals.livingIn(habitat);
    if (kinds.isEmpty) return const [];
    final r = math.Random(mixSeed(worldSeed, c.face * 1000003 + c.i, c.j, _salt));
    if (r.nextDouble() >= groupChance) return const [];
    if (nearBase && r.nextDouble() >= nearBaseChance) return const [];
    final s = kinds[r.nextInt(kinds.length)];
    final n = s.def.groupMin + r.nextInt(s.def.groupMax - s.def.groupMin + 1);
    // Ids aparte de la fauna de caza (otra sal), estables por celda.
    final base =
        (mixSeed(worldSeed ^ _salt, c.face, c.i, c.j) & 0x3ffffff) * 8;
    final cu = 0.2 + 0.6 * r.nextDouble(), cv = 0.2 + 0.6 * r.nextDouble();
    return [
      for (var k = 0; k < n; k++)
        FarmSpawn(
          id: base + k,
          species: s,
          cell: c,
          fu: (cu + (r.nextDouble() - 0.5) * 0.25).clamp(0.02, 0.98),
          fv: (cv + (r.nextDouble() - 0.5) * 0.25).clamp(0.02, 0.98),
          size: 0.9 + 0.2 * r.nextDouble(),
          shade: 0.92 + 0.16 * r.nextDouble(),
          seed: r.nextInt(1 << 30),
          group: base,
        ),
    ];
  }
}

/// El lazo (`fauna_por_planeta.md` §3): se ata a ≤ [reach] u y se suelta
/// solo si el animal queda a más de [snapReach] u (se enganchó o la
/// montura fue de más). Al corral entra como con comida, sin gastar nada.
abstract final class Lasso {
  static const reach = 1.4, snapReach = 14.0;
}

/// Atraer con comida (§5.4 a). Por animal; Dart puro.
class Lure {
  static const startReach = 4.0, keepReach = 6.0, loseReach = 10.0;
  static const slowSpeed = 1.5, followSec = 30.0;

  /// Segundos que le quedan de seguirte (0: no sigue).
  double left = 0;

  bool get following => left > 0;

  /// Un paso: [dist] al jugador, [speed] del jugador y si lleva en la mano
  /// algo que [eats]. Devuelve si sigue.
  bool step(double dt, double dist, double speed, bool holdsFood) {
    if (!holdsFood || dist > loseReach) {
      left = 0;
      return false;
    }
    if (left > 0) {
      left = math.max(0, left - dt);
      if (dist <= keepReach) left = followSec;
      return left > 0;
    }
    if (dist <= startReach && speed < slowSpeed) left = followSec;
    return left > 0;
  }
}

/// El dardo de sueño (§5.4 b): vuela recto a paso fijo y duerme al
/// primer animal de granja que toca.
class SleepDart {
  SleepDart(Vector3 from, Vector3 dir)
      : position = from.clone(),
        _dir = dir.normalized();

  static const speed = 18.0, range = 10.0, step = 1 / 60;

  /// Cuánto duerme.
  static const sleepSec = 45.0;

  final Vector3 position;
  final Vector3 _dir;
  double _traveled = 0, _acc = 0;
  bool done = false;

  Vector3 get direction => _dir;

  /// Avanza [dt] en pasos de [step]. [hit] dice si a ese punto toca algo
  /// (devuelve su id, o null). Devuelve el id tocado.
  int? advance(double dt, int? Function(Vector3 at) hit,
      {bool Function(Vector3 at)? ground}) {
    if (done) return null;
    _acc += dt;
    while (_acc >= step && !done) {
      _acc -= step;
      position.addScaled(_dir, speed * step);
      _traveled += speed * step;
      final id = hit(position);
      if (id != null) {
        done = true;
        return id;
      }
      if (_traveled >= range || (ground?.call(position) ?? false)) {
        done = true;
      }
    }
    return null;
  }
}

/// Una jaula armada (§5.4 c).
class CageState {
  CageState(this.id, this.at, this.since);

  final int id;
  final Vector3 at;

  /// Hora del mundo en que se armó (o se vació por última vez).
  double since;

  Map<String, Object?> toJson() => {
        'i': id,
        'p': [at.x, at.y, at.z],
        't': since,
      };

  static CageState? fromJson(Object? m) {
    if (m is! Map) return null;
    final p = m['p'];
    if (p is! List || p.length != 3) return null;
    return CageState(
      (m['i'] as num?)?.toInt() ?? 0,
      Vector3((p[0] as num).toDouble(), (p[1] as num).toDouble(),
          (p[2] as num).toDouble()),
      (m['t'] as num?)?.toDouble() ?? 0,
    );
  }
}

abstract final class CageRules {
  static const readySec = 360.0, nearBaseSec = 720.0;
  static const maxPerWorld = 12;
  static const placeReach = 3.0;

  static bool ready(double since, double now, {bool nearBase = false}) =>
      now - since >= (nearBase ? nearBaseSec : readySec);

  /// Qué atrapa la jaula [id] armada a [since] en [habitat] (null: nada,
  /// aquí no pasan animales de granja).
  static FarmSpecies? catchOf(int id, double since, AnimalHabitat? habitat) {
    if (habitat == null) return null;
    final kinds = FarmAnimals.livingIn(habitat);
    if (kinds.isEmpty) return null;
    final h = mixSeed(id, since.floor(), 0x1a6a);
    return kinds[(h & 0x7fffffff) % kinds.length];
  }
}
