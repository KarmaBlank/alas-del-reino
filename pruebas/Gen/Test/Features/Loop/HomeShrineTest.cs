// Traducido de test/features/loop/home_shrine_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Loop;

public static partial class HomeShrineTestLib
{

    /// <summary>El santuario del inicio (`santuarios_y_mazmorras.md` §1.1).</summary>
    public static void MainOf()
    {
        foreach (long seed in DartList<long>.Of(new long[] { 42L, 7L, 1234L, 99L, 2026L }))
        {
            Comprobar.Test($"semilla {seed}: a ~1 min del inicio, en llano y a la vista", () =>
            {
                var s = new TerrainSampler(new PlanetConfig(seed: seed));
                double ground(Vector3 d)
                {
                    return s.SurfaceRadius(d.X, d.Y, d.Z);
                }
                PracticeSite.Of(s);
                var watch = new DartStopwatch();
                watch.Start();
                var at = HomeShrine.Of(s);
                long ms = watch.ElapsedMilliseconds;
                Comprobar.Expect(at, Comprobar.IsNotNull);
                var start = PracticeSite.StartOf(s);
                double far = at.DistanceTo(start);
                Comprobar.Expect(far, Comprobar.InInclusiveRange(140L, 330L));
                var @field = new ShrineField(seed: seed, seaRadius: s.Config.Radius, surfaceRadius: ground, homeSpot: at);
                var first = @field.Near(start, 300.0).FirstWhere((Shrine x) => D.Eq(x.Position, at));
                Comprobar.Expect(first.Kind, ShrineKind.Llano);
                // Se encuentra por su id (coop y guardado).
                long c = ShrineField.HomeCell;
                Comprobar.Expect(first.Id, ShrineField.IdOf(c, c, c));
                Comprobar.Expect(@field.At(c, c, c), Comprobar.Same(first));
                Comprobar.Expect(@field.ById(first.Id), Comprobar.Same(first));
                var up = start.Normalized();
                var eye = start + (up * 0.3);
                var top = at + (at.Normalized() * ShrineRings.Height);
                long hidden = 0;
                for (long i = 1; i < 60; i++)
                {
                    var q = eye + ((top - eye) * ((double)i / 60));
                    if (ground(q.Normalized()) > q.Length)
                    {
                        hidden++;
                    }
                }
                Comprobar.Expect(hidden, 0L, reason: "un cerro tapa los anillos");
                D.Print(($"semilla {seed}: {D.ToStringAsFixed(far, 0L)} u, " + $"{D.ToStringAsFixed((far / 4.2), 0L)} s corriendo, buscarlo {ms} ms"));
            });
        }
    }
}
