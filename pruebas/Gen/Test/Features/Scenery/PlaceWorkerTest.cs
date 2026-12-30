// Traducido de test/features/scenery/place_worker_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class PlaceWorkerTestLib
{

    // scenery_v2.md §2.2: el reparto en un hilo fijo da lo mismo que en el
    // hilo de quien pregunta, y el mismo hilo atiende tanda tras tanda.
    public static void MainOf()
    {
        Comprobar.Test("el hilo fijo del reparto da los mismos parches, tanda tras tanda", async () =>
        {
            var config = new PlanetConfig(seed: 42L);
            var measures = SceneryPlacementLib.MeasureAllPlants(config.Seed);
            var w = await SceneryPlaceWorker.Of(config);
            Comprobar.Expect(await SceneryPlaceWorker.Of(config), Comprobar.Same(w));
            var keys = D.Build(new DartList<PatchKey>(), l1_ =>
            {
                for (long i = 0; i < 4; i++)
                {
                    l1_.Add(new PatchKey(D.Mod(i, 6), 6L, 10 + i, 20 + i));
                }
            });
            var sampler = new TerrainSampler(config);
            foreach (bool near in DartList<bool>.Of(new bool[] { true, false }))
            {
                var got = await w.Place((Keepouts: new DartList<SceneryKeepout>(), Measures: measures, Pieces: D.Build(new DartList<(PatchKey Key, bool Near)>(), l2_ =>
                {
                    foreach (var k in keys)
                    {
                        l2_.Add((Key: k, Near: near));
                    }
                })));
                Comprobar.Expect(got.Length, keys.Length);
                for (long i = 0; i < keys.Length; i++)
                {
                    var want = SceneryPlacementLib.PlaceScenery(sampler, keys[i], near: near, measures: measures);
                    Comprobar.Expect(got[i].Plants, want.Plants);
                    Comprobar.Expect(got[i].Rocks, want.Rocks);
                    Comprobar.Expect(got[i].Understory, want.Understory);
                    Comprobar.Expect(got[i].PlantIds, want.PlantIds);
                }
            }
            w.Dispose();
        }, timeout: new Timeout(new DartDuration(minutes: 3L)));
    }
}
