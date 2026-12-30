// Traducido de test/features/colossi/colossus_plan_worker_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class ColossusPlanWorkerTestLib
{

    /// <summary>
    /// El isolate de los tramos (`colosales.md` §9.6): arma lo mismo que
    /// [ColossusPlan.next] sin copiar el mapa en cada pedido.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("el isolate arma los mismos tramos que el hilo principal", async () =>
        {
            var config = new PlanetConfig(seed: 42L);
            var atlas = AtlasBuilder.Build(config);
            config = config.WithAtlas(atlas);
            var map = TerrainCostMap.Build(config, zones: ProtectedZones.FromAtlas(atlas));
            var worker = await ColossusPlanWorker.Start(map);
            Comprobar.AddTearDown(() => worker.Dispose());
            var from = TerrainSampler.StartDirection.Normalized();
            long found = 0;
            for (long leg = 1; leg <= 3; leg++)
            {
                var here = ColossusPlan.Next(map, from, 42L, leg, gait: ColossusPlan.Gait);
                var there = await worker.Next(from, 42L, leg, ColossusPlan.Gait);
                Comprobar.Expect(there is null, here is null);
                if ((here is null) || (there is null))
                {
                    continue;
                }
                found++;
                Comprobar.Expect(there.Points.Length, here.Points.Length);
                for (long i = 0; i < here.Points.Length; i++)
                {
                    Comprobar.Expect(there.Points[i].DistanceTo(here.Points[i]), Comprobar.LessThan(1e-6));
                }
            }
            Comprobar.Expect(found, Comprobar.GreaterThan(0L));
            // Varios a la vez: cada respuesta a su pedido.
            var both = await DartFuture.Wait(DartList<Task<ColossusRoute>>.Of(new Task<ColossusRoute>[]
            {
                worker.Next(from, 42L, 1L, ColossusPlan.Gait),
                worker.Next(from, 42L, 2L, ColossusPlan.Gait),
            }));
            var a = ColossusPlan.Next(map, from, 42L, 1L, gait: ColossusPlan.Gait);
            Comprobar.Expect((both[0] is { } t1_ ? ((long?)t1_.Points.Length) : default(long?)), (a is { } t2_ ? ((long?)t2_.Points.Length) : default(long?)));
            // Cerrado, los pedidos dan null sin colgarse.
            worker.Dispose();
            Comprobar.Expect(await worker.Next(from, 42L, 1L, ColossusPlan.Gait), Comprobar.IsNull);
        });
    }
}
