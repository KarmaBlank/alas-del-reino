import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/villages/domain/village.dart';
import 'package:alas_del_reino/features/villages/domain/village_planner.dart';
import 'package:alas_del_reino/features/works/domain/works_state.dart';
import 'package:flutter_test/flutter_test.dart';

/// `obras_grandes.md` §2: hay un sitio para la torre en cada ruina.
void main() {
  for (final seed in const [42, 7, 1234, 99]) {
    test('semilla $seed: cada ruina tiene su claro', () {
      final bare = PlanetConfig(seed: seed);
      final config = bare.withAtlas(AtlasBuilder.build(bare));
      final world = VillagePlanner.build(config);
      final ground = TerrainSampler(config);
      final ruins =
          world.villages.where((v) => v.kind == VillageKind.ruin).toList();
      expect(ruins, isNotEmpty);
      for (final v in ruins) {
        final s = SpotSearch(v, (u, w) {
          final d = v.at(u, w, config.radius);
          if (ground.lakeLevel(d.x, d.y, d.z) != null) return null;
          final r = ground.surfaceRadius(d.x, d.y, d.z);
          return r <= config.radius ? null : r;
        });
        while (!s.done) {
          s.step();
        }
        expect(s.best, isNotNull, reason: 'ruina ${v.id}');
      }
      // ignore: avoid_print
      print('semilla $seed: ${ruins.length} ruinas');
    });
  }
}
