import 'dart:math' as math;

import '../../creatures/domain/creature_genome.dart' show mixSeed;
import 'game_animals.dart';
import 'surface_cells.dart';

/// Un animal que nace en una celda (`pesca_y_cocina.md` §3.2). Todo sale
/// de la semilla del mundo y la celda: igual en cualquier máquina.
class AnimalSpawn {
  const AnimalSpawn({
    required this.id,
    required this.def,
    required this.cell,
    required this.fu,
    required this.fv,
    required this.size,
    required this.shade,
    required this.seed,
    this.group = -1,
  });

  /// Id estable (para la caza en coop y el guardado).
  final int id;
  final AnimalDef def;
  final SurfaceCell cell;

  /// Casa dentro de la celda (0–1 en cada lado).
  final double fu, fv;

  /// Tamaño relativo (±10 %) y tono (±8 % de brillo).
  final double size, shade;
  final int seed;

  /// Id del primero de su grupo: los de una manada comparten el número
  /// (§13.3).
  final int group;
}

abstract final class WildSpawner {
  /// Cuánto más allá del alcance se queda uno vivo (u).
  static const leaveMargin = 6.0;

  /// Si un animal a [dist] u del jugador se va: solo lejos de verdad, y
  /// si además su casa ya no está cerca ([homeNear]) o se fue muy lejos
  /// (`fauna_por_planeta.md` §8.3).
  static bool leaves(double dist, double range, {required bool homeNear}) =>
      dist > range + (homeNear ? 3 * leaveMargin : leaveMargin);

  /// Un animal cazado vuelve a nacer a los 600 s de edad del mundo.
  static const respawnSec = 600.0;

  /// Parte de las celdas sin animales (antes 0,45).
  static const emptyCell = 0.3;

  /// Cerca de una base nace con esta parte de la probabilidad.
  static const nearBaseChance = 0.4;

  static math.Random _rand(int worldSeed, SurfaceCell c, int salt) =>
      math.Random(mixSeed(worldSeed, c.face * 1000003 + c.i, c.j, salt));

  /// Número de la celda que elige bosque o pradera.
  static double cellRoll(int worldSeed, SurfaceCell c) =>
      _rand(worldSeed, c, 0x4ab17a7).nextDouble();

  /// Los animales de [c] con el suelo a [heightAboveSea] u sobre el mar en
  /// su centro. [nearBase]: hay una fogata o un lecho a < 20 u.
  static List<AnimalSpawn> spawnsIn(
    int worldSeed,
    SurfaceCell c, {
    required double heightAboveSea,
    bool nearBase = false,
  }) {
    final habitat =
        Animals.habitatAt(heightAboveSea, cellRoll(worldSeed, c));
    if (habitat == null) return const [];
    final kinds = Animals.livingIn(habitat);
    if (kinds.isEmpty) return const [];
    final r = _rand(worldSeed, c, 0xfa0a);
    final g = r.nextDouble();
    // 30 % sin animales, 50 % un grupo, 20 % dos (antes 45/40/15): ~0,9
    // grupos por celda en vez de 0,7 (`pesca_y_cocina.md` §13.6).
    var groups = g < emptyCell ? 0 : (g < 0.8 ? 1 : 2);
    if (nearBase && r.nextDouble() >= nearBaseChance) groups = 0;
    final base = (mixSeed(worldSeed, c.face, c.i, c.j) & 0x3ffffff) * 16;
    final out = <AnimalSpawn>[];
    for (var gi = 0; gi < groups; gi++) {
      final def = kinds[r.nextInt(kinds.length)];
      final n = def.groupMin + r.nextInt(def.groupMax - def.groupMin + 1);
      final cu = 0.2 + 0.6 * r.nextDouble(), cv = 0.2 + 0.6 * r.nextDouble();
      final group = base + out.length;
      // Las manadas grandes se abren más (≤ ~2,5 u del centro).
      final spread = n > 4 ? 0.15 : 0.09;
      for (var k = 0; k < n && out.length < 10; k++) {
        // Los del grupo, a ≤ ~1,5 u del centro del grupo (celda de 16 u).
        final ou = (r.nextDouble() * 2 - 1) * spread;
        final ov = (r.nextDouble() * 2 - 1) * spread;
        out.add(AnimalSpawn(
          id: base + out.length,
          def: def,
          cell: c,
          fu: (cu + ou).clamp(0.02, 0.98),
          fv: (cv + ov).clamp(0.02, 0.98),
          size: 0.9 + 0.2 * r.nextDouble(),
          shade: 0.92 + 0.16 * r.nextDouble(),
          seed: r.nextInt(1 << 30),
          group: group,
        ));
      }
    }
    return out;
  }
}

/// Reglas de las trampas (§3.5).
abstract final class TrapRule {
  static const fillSec = 240.0, fillSecNearBase = 480.0;

  static bool ready(double since, double age, {bool nearBase = false}) =>
      age - since >= (nearBase ? fillSecNearBase : fillSec);

  /// El animal chico que cae en la trampa [trapId] puesta en [since],
  /// según el hábitat del lugar.
  static AnimalDef catchOf(int trapId, double since, AnimalHabitat? habitat) {
    final small = [
      for (final a in Animals.all)
        if (a.small && (habitat == null || a.habitats.contains(habitat))) a,
    ];
    if (small.isEmpty) return Animals.rabbit;
    final h = mixSeed(trapId, since.floor(), 0x7ab);
    return small[h % small.length];
  }
}

/// Lo que cambió en la fauna de un mundo (§9): cazados y peces agarrados
/// (id → edad en que reaparecen) y trampas (id → edad en que se pusieron
/// o se vaciaron). Lo guarda quien juega solo o es anfitrión.
class WildState {
  final Map<int, double> deadUntil = {};
  final Map<int, double> trapSince = {};

  /// Sube con cada cambio (para redibujar).
  int revision = 0;

  bool alive(int id, double age) {
    final u = deadUntil[id];
    return u == null || age >= u;
  }

  void kill(int id, double until) {
    deadUntil[id] = until;
    revision++;
  }

  void setTrap(int id, double since) {
    trapSince[id] = since;
    revision++;
  }

  /// Olvida lo que ya reapareció (para que el guardado no crezca).
  void prune(double age) {
    final before = deadUntil.length;
    deadUntil.removeWhere((_, u) => u <= age);
    if (deadUntil.length != before) revision++;
  }

  Map<String, Object?> toJson() => {
        'version': 1,
        'muertos': {for (final e in deadUntil.entries) '${e.key}': e.value},
        'trampas': {for (final e in trapSince.entries) '${e.key}': e.value},
      };

  void loadJson(Map<String, Object?> j) {
    deadUntil.clear();
    trapSince.clear();
    void read(Object? m, Map<int, double> into) {
      if (m is! Map) return;
      m.forEach((k, v) {
        final id = int.tryParse('$k');
        if (id != null && v is num && v.isFinite) into[id] = v.toDouble();
      });
    }

    read(j['muertos'], deadUntil);
    read(j['trampas'], trapSince);
    revision++;
  }
}
