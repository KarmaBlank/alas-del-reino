// Traducido de test/features/scenery/tree_spacing_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class TreeSpacingTestLib
{

    /// <summary>
    /// Nunca dos árboles en el mismo lugar ni encimados (`scenery_v2.md`
    /// §2.3; dueño, 2026-12-18): se recorren bloques de parches con varias
    /// semillas, también en las aristas y esquinas de las caras del cubo,
    /// donde los parches vecinos son de otra cara y la celda es más chica.
    /// </summary>
    public static void MainOf()
    {
        // Lo mínimo entre dos troncos: 1,5 u, o el doble de la suma de sus
        // radios si son más gruesos.
        double minGap(SceneryObject a, SceneryObject b)
        {
            return System.Math.Max(1.5, 2L * (a.TrunkRadius + b.TrunkRadius));
        }
        foreach (long seed in DartList<long>.Of(new long[] { 42L, 7L, 99L }))
        {
            Comprobar.Test($"semilla {seed}: troncos separados, ids únicos, cada árbol es talable", () =>
            {
                var config = new PlanetConfig(seed: seed);
                var sampler = new TerrainSampler(config);
                var source = new SceneryTreeSource(sampler);
                double r = config.Radius;
                var rng = new DartRandom(seed);
                // Esquinas y aristas del cubo, y puntos al azar.
                var points = D.Build(new DartList<Vector3>(), l1_ =>
                {
                    l1_.Add(Vector3.Create(1.0, 1.0, 1.0));
                    l1_.Add(Vector3.Create(-1.0, 1.0, -1.0));
                    l1_.Add(Vector3.Create(1.0, 0.0, 1.0));
                    l1_.Add(Vector3.Create(0.0, -1.0, 1.0));
                    for (long i = 0; i < 10; i++)
                    {
                        l1_.Add(Vector3.Create(rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L));
                    }
                });
                long trees = 0;
                long pairs = 0;
                double closest = DartDouble.Infinity;
                foreach (var dir in points)
                {
                    var p = dir.Normalized() * r;
                    var keys = source.KeysAround(p, 40.0).ToList();
                    DartList<SceneryObject> all = new DartList<SceneryObject>();
                    var ids = new DartSet<long>();
                    foreach (var k in keys)
                    {
                        foreach (var o in SceneryObjectsLib.SceneryObjects(sampler, k))
                        {
                            if (o.Kind != SceneryObjectKind.Tree)
                            {
                                continue;
                            }
                            Comprobar.Expect(ids.Add(o.Id), Comprobar.IsTrue, reason: $"id {o.Id} repetido");
                            // Lo que se dibuja se puede talar (el mismo id es su nodo).
                            Comprobar.Expect((SceneryTreeSourceLib.NodeFromScenery(o) is { } t2_ ? ((long?)t2_.Id) : default(long?)), o.Id);
                            all.Add(o);
                        }
                    }
                    trees += all.Length;
                    for (long i = 0; i < all.Length; i++)
                    {
                        for (long j = i + 1; j < all.Length; j++)
                        {
                            var a = all[i];
                            var b = all[j];
                            double d = a.Base.DistanceTo(b.Base);
                            if (d > 8L)
                            {
                                continue;
                            }
                            pairs++;
                            closest = System.Math.Min(closest, d);
                            Comprobar.Expect(d, Comprobar.GreaterThanOrEqualTo(minGap(a, b)), reason: ($"{a.Species.EnumName} {a.Id} y {b.Species.EnumName} " + $"{b.Id} a {D.ToStringAsFixed(d, 3L)} u"));
                        }
                    }
                }
                Comprobar.Expect(trees, Comprobar.GreaterThan(300L));
                Comprobar.Expect(pairs, Comprobar.GreaterThan(100L));
                D.Print(($"semilla {seed}: {trees} árboles, {pairs} pares a < 8 u, " + $"el más cerca a {D.ToStringAsFixed(closest, 2L)} u"));
            }, timeout: new Timeout(new DartDuration(minutes: 5L)));
        }
        Comprobar.Test("de lejos y de cerca, los mismos árboles en el mismo lugar", () =>
        {
            var config = new PlanetConfig(seed: 42L);
            var sampler = new TerrainSampler(config);
            long level = SceneryObjectsLib.SceneryPatchLevel(config);
            var measures = SceneryPlacementLib.MeasureAllPlants(config.Seed);
            long @checked = 0;
            foreach (var k in DartList<PatchKey>.Of(new PatchKey[]
            {
                new PatchKey(0L, level, 10L, 12L),
                new PatchKey(2L, level, 100L, 100L),
                new PatchKey(4L, level, 40L, 70L),
            }))
            {
                var near = SceneryPlacementLib.PlaceScenery(sampler, k, near: true, measures: measures);
                var far = SceneryPlacementLib.PlaceScenery(sampler, k, near: false, measures: measures);
                // Las capas de detalle, medio, lejos y los impostores salen del
                // mismo reparto: ni un árbol de más ni corrido.
                Comprobar.Expect(far.PlantIds, near.PlantIds);
                Comprobar.Expect(far.Plants, near.Plants);
                @checked += near.PlantIds.Length;
            }
            Comprobar.Expect(@checked, Comprobar.GreaterThan(0L));
        });
    }
}
