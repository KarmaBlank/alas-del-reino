import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/cavern_decor.dart';
import 'package:alas_del_reino/features/digging/domain/dig_caves.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/guide/data/practice_site.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Cerca del inicio hay cuevas a la vista (`cuevas_v2.md` §13.10): el
/// dueño recorrió su mundo (semilla 42) sin ver ni una boca ni un barranco.
/// En 5–10 minutos de exploración tienen que salir una o dos bocas que se
/// vean y algún barranco.
void main() {
  for (final seed in [42, 7, 1234]) {
    test('semilla $seed: bocas abiertas y un barranco a menos de 1 km', () {
      final config = PlanetConfig(seed: seed);
      final start = PracticeSite.startOf(TerrainSampler(config));
      final base = DigBase.of(config);
      final sea = config.radius;
      final field = CaveField(seed, sea);
      double ground(Vector3 d) {
        final f = VoxelGrid.faceUv(d);
        final g = base.at(f.face, f.u, f.v);
        return g.wet ? sea : g.radius;
      }

      final regions = <(int, int, int)>{};
      for (var r = 0.0; r <= 1000; r += 150) {
        regions.addAll(DigCaves.regionsNear(start, r));
      }
      var mouths = 0;
      double? ravine;
      for (final r in regions) {
        final b = DigCaves.bigOf(seed, r, ground, sea, field: field);
        for (final m in b.openings) {
          // Una boca que se ve: 40 u² o más abiertos a 1 u bajo el suelo.
          if (m.distanceTo(start) < 1000 && _area(field, ground, m) >= 40) {
            mouths++;
          }
        }
        for (final rv in b.ravines) {
          final d = rv.from.distanceTo(start);
          if (ravine == null || d < ravine) ravine = d;
        }
      }
      expect(mouths, greaterThanOrEqualTo(2));
      expect(ravine, isNotNull);
      expect(ravine, lessThan(1000));
    });
  }
}

/// El área abierta (u²) a 1 u bajo el suelo en el disco de 12 u de [m].
int _area(CaveField field, double Function(Vector3) ground, Vector3 m) {
  final (e1, e2) = CavernDecor.axes(m.normalized());
  var n = 0;
  for (var x = -12.0; x <= 12; x += 1) {
    for (var y = -12.0; y <= 12; y += 1) {
      final q = (m + e1 * x + e2 * y).normalized();
      final gq = ground(q);
      final p = q * (gq - 1);
      if (field.air(p.x, p.y, p.z, gq) > 0) n++;
    }
  }
  return n;
}
