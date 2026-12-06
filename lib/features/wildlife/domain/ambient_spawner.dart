import 'dart:math' as math;

import '../../creatures/domain/creature_genome.dart' show mixSeed;
import 'game_animals.dart';
import 'surface_cells.dart';

/// Una bandada o un grupo de patos que nace en una celda
/// (`pesca_y_cocina.md` §13.2). Sale de la semilla del mundo y la celda:
/// igual en cualquier máquina, aunque no se sincroniza.
class AmbientGroupSpawn {
  const AmbientGroupSpawn({
    required this.id,
    required this.fu,
    required this.fv,
    required this.count,
    required this.seed,
  });

  final int id;

  /// Lugar dentro de la celda (0–1 en cada lado).
  final double fu, fv;
  final int count, seed;
}

abstract final class AmbientSpawner {
  /// Parte de las celdas de pradera o borde con bandada de gorriones.
  static const flockChance = 0.35;

  /// Parte de las celdas de agua dulce o bahía con patos.
  static const duckChance = 0.4;

  static math.Random _rand(int seed, SurfaceCell c, int salt) =>
      math.Random(mixSeed(seed, c.face * 1000003 + c.i, c.j, salt));

  /// La bandada de [c] (o null) según su hábitat.
  static AmbientGroupSpawn? flockIn(
      int worldSeed, SurfaceCell c, AnimalHabitat? habitat) {
    if (habitat != AnimalHabitat.meadow && habitat != AnimalHabitat.edge) {
      return null;
    }
    final r = _rand(worldSeed, c, 0x5a77);
    if (r.nextDouble() >= flockChance) return null;
    return AmbientGroupSpawn(
      id: mixSeed(worldSeed, c.face, c.i, c.j ^ 0x5a77) & 0x3fffffff,
      fu: 0.2 + 0.6 * r.nextDouble(),
      fv: 0.2 + 0.6 * r.nextDouble(),
      count: 6 + r.nextInt(7),
      seed: r.nextInt(1 << 30),
    );
  }

  /// Los patos de [c] (o null): solo en agua dulce o bahía ([calm]).
  static AmbientGroupSpawn? ducksIn(int worldSeed, SurfaceCell c,
      {required bool calm}) {
    if (!calm) return null;
    final r = _rand(worldSeed, c, 0xd0c);
    if (r.nextDouble() >= duckChance) return null;
    return AmbientGroupSpawn(
      id: mixSeed(worldSeed, c.face, c.i, c.j ^ 0xd0c) & 0x3fffffff,
      fu: 0.2 + 0.6 * r.nextDouble(),
      fv: 0.2 + 0.6 * r.nextDouble(),
      count: 2 + r.nextInt(4),
      seed: r.nextInt(1 << 30),
    );
  }
}
