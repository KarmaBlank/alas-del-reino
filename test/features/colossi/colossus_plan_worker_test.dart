import 'package:alas_del_reino/features/colossi/data/colossus_plan_worker.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_plan.dart';
import 'package:alas_del_reino/features/colossi/domain/protected_zones.dart';
import 'package:alas_del_reino/features/colossi/domain/terrain_cost_map.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:flutter_test/flutter_test.dart';

/// El isolate de los tramos (`colosales.md` §9.6): arma lo mismo que
/// [ColossusPlan.next] sin copiar el mapa en cada pedido.
void main() {
  test('el isolate arma los mismos tramos que el hilo principal', () async {
    var config = const PlanetConfig(seed: 42);
    final atlas = AtlasBuilder.build(config);
    config = config.withAtlas(atlas);
    final map = TerrainCostMap.build(
      config,
      zones: ProtectedZones.fromAtlas(atlas),
    );
    final worker = await ColossusPlanWorker.start(map);
    addTearDown(worker.dispose);
    final from = TerrainSampler.startDirection.normalized();
    var found = 0;
    for (var leg = 1; leg <= 3; leg++) {
      final here = ColossusPlan.next(
        map,
        from,
        42,
        leg,
        gait: ColossusPlan.gait,
      );
      final there = await worker.next(from, 42, leg, ColossusPlan.gait);
      expect(there == null, here == null);
      if (here == null || there == null) continue;
      found++;
      expect(there.points.length, here.points.length);
      for (var i = 0; i < here.points.length; i++) {
        expect(there.points[i].distanceTo(here.points[i]), lessThan(1e-6));
      }
    }
    expect(found, greaterThan(0));
    // Varios a la vez: cada respuesta a su pedido.
    final both = await Future.wait([
      worker.next(from, 42, 1, ColossusPlan.gait),
      worker.next(from, 42, 2, ColossusPlan.gait),
    ]);
    final a = ColossusPlan.next(map, from, 42, 1, gait: ColossusPlan.gait);
    expect(both[0]?.points.length, a?.points.length);
    // Cerrado, los pedidos dan null sin colgarse.
    worker.dispose();
    expect(await worker.next(from, 42, 1, ColossusPlan.gait), isNull);
  });
}
