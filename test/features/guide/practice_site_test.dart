import 'package:alas_del_reino/features/guide/data/practice_site.dart';
import 'package:alas_del_reino/features/guide/domain/practice_clearing.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/resources/data/scenery_tree_source.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_objects.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  // La 7 empieza en un pinar cerrado: sin despejar no habría claro.
  for (final seed in [7, 42]) {
    test('semilla $seed: claro en tierra, cerca del inicio y despejado', () {
      final s = TerrainSampler(PlanetConfig(seed: seed));
      final l = PracticeSite.of(s);
      // El mismo en otra «PC» (otro sampler de la misma semilla).
      final again = PracticeSite.keepoutsOf(TerrainSampler(PlanetConfig(seed: seed)));
      expect((again.single.a - l.armDummy).length, lessThan(1e-3));
      final start = PracticeSite.startOf(s);
      final d = l.center.distanceTo(start);
      expect(d < 1e-3 || (d > 11 && d < 25), isTrue, reason: 'a $d u');
      final c = l.center.normalized();
      expect(s.elevation(c.x, c.y, c.z), greaterThan(0));
      // A la vista desde el inicio: sin una loma en medio.
      expect(
          PracticeClearing.inSight(
              start, c, (v) => s.surfaceRadius(v.x, v.y, v.z)),
          isTrue);
      final keep = PracticeSite.keepoutsOf(s);
      final src = SceneryTreeSource(s);
      var inside = 0;
      for (final k in src.keysAround(l.center, 20)) {
        for (final o in sceneryObjects(s, k, keepouts: keep)) {
          if (keep.single.covers(o.base)) inside++;
        }
      }
      expect(inside, 0);
    });
  }
}
