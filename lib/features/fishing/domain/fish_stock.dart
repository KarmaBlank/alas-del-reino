import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../creatures/domain/creature_genome.dart' show mixSeed;
import '../../wildlife/domain/pond_life.dart' show WaterGround;
import '../../wildlife/domain/surface_cells.dart';
import 'fish_catalog.dart';

/// Un pez de la población de una celda (`pesca_y_cocina.md` §4.2.15): fijo
/// por la semilla, la celda y su ranura. Es el que se ve bajo el agua y el
/// que pica.
class StockFish {
  const StockFish({
    required this.id,
    required this.cell,
    required this.slot,
    required this.water,
    required this.fish,
    required this.home,
  });

  /// Id estable (para `fauna.json` y `f8caza`): nunca choca con los
  /// animales (bit 40 arriba).
  final int id;
  final SurfaceCell cell;
  final int slot;
  final FishWater water;

  /// Especie y tamaño.
  final FishCatch fish;

  /// Su casa: un punto de la superficie del agua (radio de la superficie).
  final Vector3 home;
}

/// Los números de la población (§4.2.15).
abstract final class FishStockRule {
  /// Muestras por lado de la celda (4 × 4, cada ~4 u): un laguito de unas
  /// pocas u cae en alguna.
  static const samples = 4;

  /// Hondura mínima de una muestra de agua (u).
  static const minDepth = 0.5;

  /// Peces por celda toda de agua.
  static int capOf(FishWater w) => switch (w) {
    FishWater.fresh => 4,
    FishWater.bay => 5,
    FishWater.sea => 6,
    FishWater.deep => 3,
  };

  /// Un pez sacado vuelve a los [respawnSec] s de edad del mundo, ± 25 %
  /// (sale del id: cada uno a su tiempo, de a uno).
  static const respawnSec = 480.0;

  static double respawnFor(int id) =>
      respawnSec * (0.75 + 0.5 * ((mixSeed(id, 0x5e7) & 0xffff) / 0xffff));

  /// Bit de arriba de los ids de peces.
  static const idBase = 1 << 40;

  static int idOf(int worldSeed, SurfaceCell c, int slot) =>
      idBase +
      ((mixSeed(worldSeed, c.face * 1000003 + c.i, c.j, 0xf157) & 0x3ffffff) <<
          4) +
      slot;

  /// El tope para [water] con [wet] de [total] muestras de agua: × la
  /// parte de agua, redondeado arriba, al menos 1 si hay agua.
  static int capFor(FishWater water, int wet, int total) {
    if (wet <= 0) return 0;
    return math.max(1, (capOf(water) * wet / total).ceil());
  }
}

/// La población de peces por celda (§4.2.15). Pura: todo sale de la
/// semilla, la celda y el agua (igual en cualquier máquina); lo sacado lo
/// lleva `WildState` (`muertos`, como la caza).
abstract final class FishStock {
  /// Los peces de [c] (vivos o no: quien llama mira `WildState.alive`).
  static List<StockFish> cellFish(
    int worldSeed,
    SurfaceGrid grid,
    SurfaceCell c,
    WaterGround g,
    double seaRadius,
  ) {
    const n = FishStockRule.samples;
    final wet = <(Vector3, FishWater, double)>[];
    var deepest = -1.0;
    FishWater? cellWater;
    for (var a = 0; a < n; a++) {
      for (var b = 0; b < n; b++) {
        final d = grid.direction(c, (a + 0.5) / n, (b + 0.5) / n);
        if (!g.isWater(d)) continue;
        final surf = g.surfaceRadius(d), floor = g.floorRadius(d);
        final depth = surf - floor;
        if (!(depth >= FishStockRule.minDepth) || !surf.isFinite) continue;
        final w = FishCatalog.waterOf(
          surfaceAboveSea: surf - seaRadius,
          depth: depth,
        );
        wet.add((d * surf, w, depth));
        if (depth > deepest) {
          deepest = depth;
          cellWater = w;
        }
      }
    }
    if (cellWater == null) return const [];
    final cap = FishStockRule.capFor(cellWater, wet.length, n * n);
    final r = math.Random(
      mixSeed(worldSeed, c.face * 1000003 + c.i, c.j, 0xf158),
    );
    final out = <StockFish>[];
    for (var slot = 0; slot < cap; slot++) {
      final (home, water, _) = wet[r.nextInt(wet.length)];
      final fish = FishCatalog.roll(
        water,
        night: true,
        power: 0,
        r1: r.nextDouble(),
        r2: r.nextDouble(),
        r3: r.nextDouble(),
      );
      out.add(
        StockFish(
          id: FishStockRule.idOf(worldSeed, c, slot),
          cell: c,
          slot: slot,
          water: water,
          fish: fish,
          home: home.clone(),
        ),
      );
    }
    return out;
  }
}
