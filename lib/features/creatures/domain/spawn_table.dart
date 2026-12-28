import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../villages/domain/culture.dart';
import 'mount_class.dart';
import 'tame_diet.dart';
import 'creature_family.dart';
import 'creature_flight.dart';
import 'creature_genome.dart';
import 'creature_regions.dart';
import 'planet_codex.dart';

/// Hora del día para la tabla de aparición.
enum DayPhase { day, dusk, night }

/// Una ranura que tiene criatura (`criaturas.md` §5.1).
class SpawnPlan {
  SpawnPlan({
    required this.id,
    required this.species,
    required this.seed,
    required this.position,
    required this.groupSize,
  });

  /// Id de 32 bits (celda + ranura + ciclo): cualquier PC lo reconstruye.
  final int id;
  final SpeciesDef species;
  final int seed;

  /// Punto de aparición (en la celda; el que llama lo baja al suelo).
  final Vector3 position;

  /// Cuántas en el grupo (1 si va sola; el cardumen cuenta como una).
  final int groupSize;

  CreatureGenome get genome => CreatureGenome(species, seed);
}

/// Aparición determinista por celdas (`criaturas.md` §5.1).
class SpawnTable {
  SpawnTable(this.planetSeed, {this.start});

  final int planetSeed;

  /// El inicio del mundo: cerca, las grandes son raras
  /// (`progreso_doma.md` §5). Null: el mismo reparto en todas partes.
  Vector3? start;

  static const cellSize = 256.0;
  /// 7 ranuras (antes 6) y 25 % vacías (antes 35 %): ~5,3 criaturas por
  /// celda en vez de ~3,9 (`criaturas.md` §5.1, 2026-12-07). El tope de
  /// [maxActive] no cambia: el presupuesto de la GTX 1060 sigue igual.
  static const slotsPerCell = 7;

  /// Cada cuánto cambian las criaturas de una ranura (s de juego).
  static const cycleSeconds = 20 * 60.0;

  /// Probabilidad de que una ranura esté vacía.
  static const emptyChance = 0.25;

  /// La ranura de la orilla (`criaturas.md` §5.1.1): la 0 de cada celda.
  /// Si cae en humedal (playa, orilla de lago, pantano) o en bahía, sale
  /// siempre una montura de agua o anfibia que se doma con peces (la
  /// comida que el jugador puede darle: la pesca con caña). Así hay un
  /// camino claro a la montura acuática en cualquier costa.
  static const shoreSlot = 0;

  /// Puede salir en la ranura de la orilla de [habitat]: montura de agua
  /// o anfibia, favorita los peces y que pueda estar ahí (en el humedal,
  /// que es tierra, solo las anfibias; en la bahía, las que nadan y las
  /// anfibias).
  static bool isShoreMount(SpeciesDef s, Habitat habitat) {
    if (s.favorite != Food.fish) return false;
    final amphibious = s.mount == MountKind.amphibious;
    return switch (habitat) {
      Habitat.wetland => amphibious,
      Habitat.bay => amphibious || (s.mount == MountKind.water && s.aquatic),
      _ => false,
    };
  }

  static (int, int, int) cellOf(Vector3 p) => (
    (p.x / cellSize).floor(),
    (p.y / cellSize).floor(),
    (p.z / cellSize).floor(),
  );

  static int cellKey(int cx, int cy, int cz) => mixSeed(cx, cy, cz);

  static int cycleAt(double worldSeconds) => (worldSeconds / cycleSeconds).floor();

  /// Las especies que pueden salir en [habitat] a esa hora, con su peso.
  /// [culture]: la del continente (§16.1); cada familia pesa más en el
  /// suyo.
  static List<(SpeciesDef, double)> candidates(
    Habitat habitat,
    DayPhase phase, [
    CultureId? culture,
  ]) =>
      // Recorría el códice entero en cada ranura (cientos por repoblado).
      // El caché vale para el Códice activo (§6: cambia por planeta).
      _fresh()[(habitat, phase, culture)] ??=
          List.unmodifiable(_candidatesNow(habitat, phase, culture));

  static final Map<(Habitat, DayPhase, CultureId?), List<(SpeciesDef, double)>>
      _candidates = {};
  static int _codexGen = -1;

  static Map<(Habitat, DayPhase, CultureId?), List<(SpeciesDef, double)>>
  _fresh() {
    if (_codexGen != PlanetCodex.generation) {
      _candidates.clear();
      _codexGen = PlanetCodex.generation;
    }
    return _candidates;
  }

  static List<(SpeciesDef, double)> _candidatesNow(
    Habitat habitat,
    DayPhase phase,
    CultureId? culture,
  ) {
    final out = <(SpeciesDef, double)>[];
    for (final s in codexSpecies) {
      if (!s.implemented || s.plan == BodyPlan.bird) continue;
      if (!s.habitats.contains(habitat)) continue;
      final w = switch ((s.active, phase)) {
        (ActiveTime.always, _) => 1.0,
        (ActiveTime.day, DayPhase.day) => 1.0,
        (ActiveTime.night, DayPhase.night) => 1.0,
        (ActiveTime.dusk, DayPhase.dusk) => 1.0,
        (ActiveTime.dusk, _) => 0.25,
        _ => 0.0,
      };
      // Las grandes y montables son más raras.
      final rarity = s.rideable ? 0.35 : 1.0;
      // En un planeta generado el bioma ya decide dónde vive; la cultura
      // solo pone los nombres (§6).
      final home = PlanetCodex.active.isClassic
          ? CreatureRegions.weight(s.family, culture)
          : 1.0;
      if (w > 0) out.add((s, w * rarity * home));
    }
    return out;
  }

  /// Lo que hay en la ranura [slot] de la celda (o null si está vacía).
  /// [habitatAt] dice el hábitat en un punto (null: nada vive ahí).
  /// [near]: si se da y dice que no a la posición, null sin mirar el
  /// hábitat (lo caro); el resto de la ranura no cambia.
  SpawnPlan? slot(
    int cx,
    int cy,
    int cz,
    int slot,
    int cycle,
    DayPhase phase,
    Habitat? Function(Vector3 p) habitatAt, {
    CultureId? Function(Vector3 p)? cultureAt,
    bool Function(Vector3 p)? near,
  }) {
    final key = cellKey(cx, cy, cz);
    final seed = mixSeed(planetSeed, key, slot, cycle);
    final r = math.Random(seed);
    if (r.nextDouble() < emptyChance) return null;
    final pos = Vector3(
      (cx + r.nextDouble()) * cellSize,
      (cy + r.nextDouble()) * cellSize,
      (cz + r.nextDouble()) * cellSize,
    );
    if (near != null && !near(pos)) return null;
    final habitat = habitatAt(pos);
    if (habitat == null) return null;
    final far = start?.distanceTo(pos) ?? double.infinity;
    var options = candidates(habitat, phase, cultureAt?.call(pos));
    // La ranura de la orilla (§5.1.1): en humedal o bahía es una montura
    // de agua que se doma con peces. Mismo azar: solo filtra la lista.
    if (slot == shoreSlot) {
      final shore = [
        for (final o in options)
          if (isShoreMount(o.$1, habitat) &&
              MountClass.weightAt(o.$1, far) == 1)
            o,
      ];
      if (shore.isNotEmpty) options = shore;
    }
    if (options.isEmpty) return null;
    var total = 0.0;
    for (final o in options) {
      total += o.$2 * MountClass.weightAt(o.$1, far);
    }
    var pick = r.nextDouble() * total;
    var species = options.last.$1;
    for (final o in options) {
      pick -= o.$2 * MountClass.weightAt(o.$1, far);
      if (pick <= 0) {
        species = o.$1;
        break;
      }
    }
    final group = species.groupMin +
        r.nextInt(species.groupMax - species.groupMin + 1);
    return SpawnPlan(
      id: idFor(key, slot, cycle),
      species: species,
      seed: r.nextInt(1 << 31),
      position: pos,
      groupSize: group,
    );
  }

  /// La ranura 7 nunca sale en una celda: es la de la montura del inicio.
  static final int starterId = idFor(0xffffff, 7, 31);

  /// Distancia de la montura del inicio (`combate.md` §14.3: < 150 u).
  static const starterMin = 40.0, starterMax = 110.0;

  /// La primera montura asegurada (`combate.md` §14.3): cerca de [start],
  /// la **chica de tierra** que más aparece en ese lugar (bioma y
  /// cultura); si ahí no vive ninguna, la más chica del mundo
  /// (`progreso_doma.md` §5). Siempre la misma con la misma semilla. Null
  /// si cerca no hay tierra donde ponerla.
  SpawnPlan? starterMount(
    Vector3 start,
    Habitat? Function(Vector3 p) habitatAt, {
    CultureId? Function(Vector3 p)? cultureAt,
  }) {
    final r = math.Random(mixSeed(planetSeed, 0x57a27));
    final up = start.normalized();
    var e1 = up.cross(Vector3(0, 1, 0));
    if (e1.length2 < 1e-6) e1 = up.cross(Vector3(1, 0, 0));
    e1.normalize();
    final e2 = up.cross(e1);
    final radius = start.length;
    SpawnPlan? spare;
    for (var i = 0; i < 48; i++) {
      if (i >= 16 && spare != null) break;
      final a = r.nextDouble() * 2 * math.pi;
      final d = starterMin + r.nextDouble() * (starterMax - starterMin);
      final pos = (up + (e1 * math.cos(a) + e2 * math.sin(a)) * (d / radius))
        ..normalize()
        ..scale(radius);
      final habitat = habitatAt(pos);
      if (habitat == null ||
          habitat == Habitat.bay ||
          habitat == Habitat.shallowSea) {
        continue;
      }
      SpeciesDef? best;
      var bestW = 0.0;
      for (final (sp, w) in candidates(
        habitat,
        DayPhase.day,
        cultureAt?.call(pos),
      )) {
        if (!isStarter(sp)) continue;
        if (w > bestW) {
          best = sp;
          bestW = w;
        }
      }
      SpawnPlan plan(SpeciesDef s) => SpawnPlan(
        id: starterId,
        species: s,
        seed: mixSeed(planetSeed, 0x5eed) & 0x7fffffff,
        position: pos,
        groupSize: 1,
      );
      if (best != null) return plan(best);
      if (spare == null) {
        final all = [
          for (final s in codexSpecies)
            if (isStarter(s)) s,
        ]..sort((a, b) => (a.minSize + a.maxSize).compareTo(b.minSize + b.maxSize));
        if (all.isNotEmpty) spare = plan(all.first);
      }
    }
    return spare;
  }

  /// Puede ser la montura del inicio: chica, de tierra y que no pida
  /// riendas ni una comida rara.
  static bool isStarter(SpeciesDef s) =>
      s.implemented &&
      s.mount == MountKind.land &&
      MountClass.of(s) == MountClass.small &&
      Reins.needed(s) == 0 &&
      !TameDiet.isRare(s);

  /// La salvaje de práctica de `--prueba` (`combate.md` §4.8): la de
  /// tierra que más sale en [habitat]; si no hay, la primera de tierra.
  static SpeciesDef? practiceSpecies(Habitat? habitat, [CultureId? culture]) {
    SpeciesDef? best;
    var bestW = 0.0;
    if (habitat != null) {
      for (final (sp, w) in candidates(habitat, DayPhase.day, culture)) {
        if (sp.aquatic || sp.plan == BodyPlan.fish) continue;
        // Mediana (`combate.md` §18.2): ni chica ni gigante.
        if (sp.maxSize < 0.8 || sp.minSize > 1.3) continue;
        if (w > bestW) {
          best = sp;
          bestW = w;
        }
      }
    }
    if (best != null) return best;
    for (final s in codexSpecies) {
      if (s.implemented && s.plan != BodyPlan.bird && !s.aquatic) return s;
    }
    return null;
  }

  /// La voladora de práctica de `--prueba` (`combate.md` §18.19): la
  /// territorial de cuatro patas con alas de tamaño más cerca de 1,5 (el
  /// grifo o el león alado), la misma en todos lados.
  static SpeciesDef? practiceFlier() {
    SpeciesDef? best;
    var bestD = double.infinity;
    for (final s in codexSpecies) {
      if (!s.implemented || !CreatureFlight.canFly(s)) continue;
      if (s.plan != BodyPlan.quadruped) continue;
      if (s.temperament != Temperament.territorial) continue;
      final d = ((s.minSize + s.maxSize) / 2 - 1.5).abs();
      if (d < bestD) {
        best = s;
        bestD = d;
      }
    }
    return best;
  }

  /// Id compacto: 24 bits de celda, 3 de ranura y 5 de ciclo.
  static int idFor(int cellKey, int slot, int cycle) =>
      ((cellKey & 0xffffff) << 8) | ((slot & 7) << 5) | (cycle & 31);
}

/// Qué ranuras están activas cerca de los jugadores (§5.1): a < 400 u se
/// activan, a > 450 u se apagan (con fundido, lo hace la presentación);
/// tope de 48, primero las más cercanas. Las domadas no vuelven.
class WildPopulation {
  WildPopulation(this.table);

  final SpawnTable table;

  static const activateRadius = 400.0;
  static const deactivateRadius = 450.0;
  static const maxActive = 48;

  /// Ids que ya no aparecen (domadas), de la lista de cambios del mundo.
  final Set<int> spent = {};

  final Map<int, SpawnPlan> active = {};

  /// Recalcula las activas. Devuelve (nuevas, que se van).
  (List<SpawnPlan>, List<int>) update(
    List<Vector3> players,
    double worldSeconds,
    DayPhase phase,
    Habitat? Function(Vector3 p) habitatAt, {
    CultureId? Function(Vector3 p)? cultureAt,
    SpawnPlan? starter,
  }) {
    final cycle = SpawnTable.cycleAt(worldSeconds);
    final wanted = <int, (SpawnPlan, double)>{};
    // La montura del inicio (`combate.md` §14.3): a cualquier hora.
    if (starter != null && !spent.contains(starter.id)) {
      final d = _nearest(starter.position, players);
      final keep = active.containsKey(starter.id)
          ? d < deactivateRadius
          : d < activateRadius;
      if (keep) wanted[starter.id] = (starter, d);
    }
    final reach = (activateRadius / SpawnTable.cellSize).ceil();
    // De las 875 ranuras del cubo de celdas, ~4 de cada 5 caen a más de
    // [deactivateRadius] y se descartaban después de mirar su hábitat
    // (12–20 ms al llegar a un lugar nuevo, `criaturas.md` §10).
    bool near(Vector3 pos) => _nearest(pos, players) < deactivateRadius;
    for (final p in players) {
      final (cx, cy, cz) = SpawnTable.cellOf(p);
      for (var dx = -reach; dx <= reach; dx++) {
        for (var dy = -reach; dy <= reach; dy++) {
          for (var dz = -reach; dz <= reach; dz++) {
            for (var s = 0; s < SpawnTable.slotsPerCell; s++) {
              final plan = table.slot(
                cx + dx, cy + dy, cz + dz, s, cycle, phase, habitatAt,
                cultureAt: cultureAt,
                near: near,
              );
              if (plan == null || spent.contains(plan.id)) continue;
              final d = _nearest(plan.position, players);
              final keep = active.containsKey(plan.id)
                  ? d < deactivateRadius
                  : d < activateRadius;
              if (!keep) continue;
              final prev = wanted[plan.id];
              if (prev == null || d < prev.$2) wanted[plan.id] = (plan, d);
            }
          }
        }
      }
    }
    final sorted = wanted.values.toList()..sort((a, b) => a.$2.compareTo(b.$2));
    final keepIds = <int>{
      for (final w in sorted.take(maxActive)) w.$1.id,
    };
    final leaving = [
      for (final id in active.keys)
        if (!keepIds.contains(id)) id,
    ];
    for (final id in leaving) {
      active.remove(id);
    }
    final added = <SpawnPlan>[];
    for (final w in sorted.take(maxActive)) {
      if (active.containsKey(w.$1.id)) continue;
      active[w.$1.id] = w.$1;
      added.add(w.$1);
    }
    return (added, leaving);
  }

  static double _nearest(Vector3 p, List<Vector3> players) {
    var best = double.infinity;
    for (final q in players) {
      best = math.min(best, p.distanceTo(q));
    }
    return best;
  }
}
