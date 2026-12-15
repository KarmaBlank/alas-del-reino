import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/dig_caves.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/guide/data/practice_site.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las bocas se leen oscuras de afuera (`cuevas_v2.md` §13.10): la pared
/// de una entrada se oscurece por hondura y en la nieve es roca, no un
/// cuenco blanco.
void main() {
  // La boca de las fotos de cada semilla (a esa distancia del inicio).
  for (final (seed, at) in [(42, 628.0), (7, 307.0)]) {
    test('semilla $seed: la pared de la boca a ${at.toInt()} u es oscura', () {
      final config = PlanetConfig(seed: seed);
      final s = TerrainSampler(config);
      final start = PracticeSite.startOf(s);
      final base = DigBase.of(config);
      final sea = config.radius;
      final field = CaveField(seed, sea);
      double ground(Vector3 d) {
        final f = VoxelGrid.faceUv(d);
        final g = base.at(f.face, f.u, f.v);
        return g.wet ? sea : g.radius;
      }

      final regions = <(int, int, int)>{};
      for (var r = 0.0; r <= at + 150; r += 150) {
        regions.addAll(DigCaves.regionsNear(start, r));
      }
      DigOp? window;
      List<DigOp> ops = const [];
      for (final r in regions) {
        final big = DigCaves.bigOf(seed, r, ground, sea, field: field);
        for (final o in big.ops) {
          if (o.kind != DigOpKind.window) continue;
          if ((o.center.distanceTo(start) - at).abs() > 15) continue;
          window = o;
          ops = big.ops;
        }
      }
      expect(window, isNotNull);
      final w = window!;
      final f = VoxelGrid.faceUv(w.center.normalized());
      final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
      final mine = [
        for (final o in ops)
          if (o.center.distanceTo(w.center) < o.radius + w.radius + 6) o,
      ];
      final range = digRangeOf(base, k, mine);
      var n = 0, light = 0.0, white = 0;
      for (final sct in sectionsBetween(sea, range.lo, range.hi)) {
        final m = buildDigSection(
            base, field, VoxelGrid.sectionKey(k, sct), mine, 15);
        for (var v = 0; v < m.positions.length ~/ 3; v++) {
          final p = Vector3(m.positions[v * 3], m.positions[v * 3 + 1],
                  m.positions[v * 3 + 2]) +
              m.origin;
          final d = p.normalized();
          final g = VoxelGrid.faceUv(d);
          if (base.radiusAt(g.face, g.u, g.v) - p.length < 1.5) continue;
          final r = m.colors[v * 4],
              gg = m.colors[v * 4 + 1],
              b = m.colors[v * 4 + 2];
          final l = 0.3 * r + 0.55 * gg + 0.15 * b;
          n++;
          light += l;
          if (l > 0.6) white++;
        }
      }
      expect(n, greaterThan(50));
      // ignore: avoid_print
      print('semilla $seed: $n vértices bajo 1,5 u, luz media '
          '${(light / n).toStringAsFixed(3)}, $white claros');
      expect(light / n, lessThan(0.06));
      expect(white / n, lessThan(0.02));
    });
  }
}
