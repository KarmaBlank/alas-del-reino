// Traducido de test/features/guide/practice_site_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Guide;

public static partial class PracticeSiteTestLib
{

    public static void MainOf()
    {
        // La 7 empieza en un pinar cerrado: sin despejar no habría claro.
        foreach (long seed in DartList<long>.Of(new long[] { 7L, 42L }))
        {
            Comprobar.Test($"semilla {seed}: claro en tierra, cerca del inicio y despejado", () =>
            {
                var s = new TerrainSampler(new PlanetConfig(seed: seed));
                var l = PracticeSite.Of(s);
                // El mismo en otra «PC» (otro sampler de la misma semilla).
                var again = PracticeSite.KeepoutsOf(new TerrainSampler(new PlanetConfig(seed: seed)));
                Comprobar.Expect((((SceneryKeepout)(object)again.Single).A - l.ArmDummy).Length, Comprobar.LessThan(1e-3));
                var start = PracticeSite.StartOf(s);
                double d = l.Center.DistanceTo(start);
                Comprobar.Expect(d < 1e-3 || (d > 11L && d < 25L), Comprobar.IsTrue, reason: $"a {D.S(d)} u");
                var c = l.Center.Normalized();
                Comprobar.Expect(s.Elevation(c.X, c.Y, c.Z), Comprobar.GreaterThan(0L));
                // A la vista desde el inicio: sin una loma en medio.
                Comprobar.Expect(PracticeClearing.InSight(start, c, (Vector3 v) => s.SurfaceRadius(v.X, v.Y, v.Z)), Comprobar.IsTrue);
                var keep = PracticeSite.KeepoutsOf(s);
                var src = new SceneryTreeSource(s);
                long inside = 0;
                foreach (var k in src.KeysAround(l.Center, 20.0))
                {
                    foreach (var o in SceneryObjectsLib.SceneryObjects(s, k, keepouts: keep))
                    {
                        if (((SceneryKeepout)(object)keep.Single).Covers(o.Base))
                        {
                            inside++;
                        }
                    }
                }
                Comprobar.Expect(inside, 0L);
            });
        }
    }
}
