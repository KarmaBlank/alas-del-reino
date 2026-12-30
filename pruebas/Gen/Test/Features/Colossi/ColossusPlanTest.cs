// Traducido de test/features/colossi/colossus_plan_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class ColossusPlanTestLib
{

    /// <summary>`colosales.md` §7.5: la tortuga de 200 u pasa a la vista del inicio.</summary>
    public static void MainOf()
    {
        Comprobar.Test("la tortuga pasa a 1–3 km del inicio en 10–20 min y sigue caminando", () =>
        {
            var start = TerrainSampler.StartDirection.Normalized();
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 42L, 1234L }))
            {
                var config = new PlanetConfig(seed: seed);
                config = config.WithAtlas(AtlasBuilder.Build(config));
                var zones = D.Build(new DartList<ProtectedZone>(), l1_ =>
                {
                    l1_.AddAll(ProtectedZones.FromAtlas(config.Atlas));
                    l1_.AddAll(ProtectedZones.FromVillages(VillagePlanner.Build(config)));
                });
                var (map, route) = ColossusPlan.First(config, zones, start);
                Comprobar.Expect(route, Comprobar.IsNotNull, reason: $"semilla {seed}");
                double dist(Vector3 v)
                {
                    return System.Math.Acos(D.Clamp((double)v.Dot(start), -1.0, 1.0)) * map.PlanetRadius;
                }
                var w = route.At(route.SightingDistance);
                double minutes = (route.SightingDistance / ColossusPlan.Speed) / 60L;
                D.Print(($"semilla {seed}: aparece a {D.Round(dist(((Vector3)(object)route.Points.First)))} u, " + $"pasa a {D.Round(dist(w))} u a los {D.ToStringAsFixed(minutes, 1L)} min"));
                Comprobar.Expect(dist(((Vector3)(object)route.Points.First)), Comprobar.GreaterThanOrEqualTo(3900L));
                Comprobar.Expect(dist(w), Comprobar.InInclusiveRange(1000L, 3000L));
                Comprobar.Expect(minutes, Comprobar.InInclusiveRange(10L, 20L));
                var next = ColossusPlan.Next(map, ((Vector3)(object)route.Points.Last), seed, 1L);
                Comprobar.Expect(next, Comprobar.IsNotNull, reason: $"semilla {seed}: la ruta siguiente");
                Comprobar.Expect(((Vector3)(object)next.Points.First).DistanceTo(((Vector3)(object)route.Points.Last)) * map.PlanetRadius, Comprobar.LessThan(300L));
            }
        });
    }
}
