import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import '../domain/cave_field.dart';
import '../domain/dig_caves.dart';
import '../domain/dig_ops.dart';
import '../domain/voxel_grid.dart';
import 'cave_v3_switch.dart';
import 'dig_base.dart';

/// Un trabajo de cuevas (`picar.md` §13): las regiones a armar.
typedef DigCaveJob = ({
  PlanetConfig config,
  int seed,
  List<(int, int, int)> regions,
});

/// Corre en un isolate: arma las cuevas de las regiones del trabajo
/// (null donde no hay), en el mismo orden. El suelo es el natural del
/// picado ([DigBase]); el agua (mar o lago) cuenta como el nivel del mar,
/// así ningún túnel pasa bajo un lago.
List<DigCave?> buildDigCaves(DigCaveJob job) {
  final base = DigBase.shared(job.config);
  final sea = job.config.radius;
  double ground(Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    final g = base.at(f.face, f.u, f.v);
    return g.wet ? sea : g.radius;
  }

  // El índice por trozo, aquí y no en el hilo del juego: una red son
  // ~700 esferas (`picar.md` §16) y armarlo allá costaba ~15 ms.
  final ops = DigOps(sea);
  final field = caveFieldOf(job.config, base);
  return [
    for (final r in job.regions)
      if (DigCaves.caveOf(job.seed, r, ground, sea, field: field)
          case final c?)
        c.withIndex(ops.indexByChunk(c.ops))
      else
        null,
  ];
}

/// Lo que se manda al isolate para saber qué secciones pueden tener cueva
/// de ruido (`cuevas_v2.md` §5).
typedef CaveOccupancyJob = ({PlanetConfig config, List<int> keys});

/// Margen de [caveOccupancy] (u): con muestras cada 1,2 u, un hueco a
/// menos de esto de una muestra puede asomar entre ellas (el hueco cambia
/// a lo sumo ~1,6 u por u, por el aplastado del queso).
const caveOccupancyMargin = 1.8;

/// Corre en un isolate: por cada sección, si puede tener cueva (mira la
/// rejilla gruesa: 3 × 3 columnas cada 1,2 u y una capa cada 1,2 u).
List<bool> caveOccupancy(CaveOccupancyJob job) {
  final base = DigBase.shared(job.config);
  final field = caveFieldOf(job.config, base);
  final radius = job.config.radius;
  const n = VoxelGrid.chunk;
  return [
    for (final key in job.keys) _occupied(base, field, radius, n, key),
  ];
}

bool _occupied(DigBase base, CaveField field, double radius, int n, int key) {
  final chunk = VoxelGrid.chunkOfSection(key);
  final s = VoxelGrid.sectionIndex(key);
  final face = VoxelGrid.faceOfChunk(chunk);
  final i0 = VoxelGrid.ciOf(chunk) * n, j0 = VoxelGrid.cjOf(chunk) * n;
  final lo = radius + s * VoxelGrid.sectionLayers * VoxelGrid.layer;
  const h = VoxelGrid.sectionLayers * VoxelGrid.layer;
  // v3 (`cuevas_v3.md` §6.1): por las cotas de las piezas alrededor de la
  // caja de la sección, sin armar el campo.
  final v3 = field.v3;
  if (v3 != null) {
    final mid = VoxelGrid.direction(face, VoxelGrid.edge(i0 + n ~/ 2),
            VoxelGrid.edge(j0 + n ~/ 2)) *
        (lo + h / 2);
    var r = 0.0;
    for (final (p, q) in [(0, 0), (n, 0), (0, n), (n, n)]) {
      final d = VoxelGrid.direction(
          face, VoxelGrid.edge(i0 + p), VoxelGrid.edge(j0 + q));
      for (final rr in [lo, lo + h]) {
        r = math.max(r, (d * rr - mid).length);
      }
    }
    return v3.reaches(mid.x, mid.y, mid.z, r + caveOccupancyMargin);
  }
  for (var q = 0; q <= n; q += n ~/ 2) {
    for (var p = 0; p <= n; p += n ~/ 2) {
      final u = VoxelGrid.edge(i0 + p), v = VoxelGrid.edge(j0 + q);
      final d = VoxelGrid.direction(face, u, v);
      final g = base.radiusAt(face, u, v);
      for (var r = lo; r <= lo + h + 0.01; r += 1.2) {
        final depth = g - r;
        if (depth < field.ceiling - caveOccupancyMargin ||
            depth > field.floorDepth + caveOccupancyMargin) {
          continue;
        }
        final rr =
            r.clamp(g - field.floorDepth + 0.3, g - field.ceiling - 0.3);
        if (field.air(d.x * rr, d.y * rr, d.z * rr, g) > -caveOccupancyMargin) {
          return true;
        }
      }
    }
  }
  return false;
}
