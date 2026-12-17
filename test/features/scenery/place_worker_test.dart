import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_place_worker.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_placement.dart';
import 'package:flutter_test/flutter_test.dart';

// scenery_v2.md §2.2: el reparto en un hilo fijo da lo mismo que en el
// hilo de quien pregunta, y el mismo hilo atiende tanda tras tanda.
void main() {
  test('el hilo fijo del reparto da los mismos parches, tanda tras tanda', () async {
    const config = PlanetConfig(seed: 42);
    final measures = measureAllPlants(config.seed);
    final w = await SceneryPlaceWorker.of(config);
    expect(await SceneryPlaceWorker.of(config), same(w));
    final keys = [
      for (var i = 0; i < 4; i++) PatchKey(i % 6, 6, 10 + i, 20 + i),
    ];
    final sampler = TerrainSampler(config);
    for (final near in [true, false]) {
      final got = await w.place((
        measures: measures,
        keepouts: const [],
        pieces: [for (final k in keys) (key: k, near: near)],
      ));
      expect(got.length, keys.length);
      for (var i = 0; i < keys.length; i++) {
        final want = placeScenery(sampler, keys[i], near: near, measures: measures);
        expect(got[i].plants, want.plants);
        expect(got[i].rocks, want.rocks);
        expect(got[i].understory, want.understory);
        expect(got[i].plantIds, want.plantIds);
      }
    }
    w.dispose();
  }, timeout: const Timeout(Duration(minutes: 3)));
}
