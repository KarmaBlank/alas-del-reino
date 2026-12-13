import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import '../domain/dig_caves.dart';
import '../domain/dig_ops.dart';
import '../domain/voxel_grid.dart';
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
  final base = DigBase.of(job.config);
  final sea = job.config.radius;
  double ground(Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    final g = base.at(f.face, f.u, f.v);
    return g.wet ? sea : g.radius;
  }

  // El índice por trozo, aquí y no en el hilo del juego: una red son
  // ~700 esferas (`picar.md` §16) y armarlo allá costaba ~15 ms.
  final ops = DigOps(sea);
  return [
    for (final r in job.regions)
      if (DigCaves.caveOf(job.seed, r, ground, sea) case final c?)
        c.withIndex(ops.indexByChunk(c.ops))
      else
        null,
  ];
}
