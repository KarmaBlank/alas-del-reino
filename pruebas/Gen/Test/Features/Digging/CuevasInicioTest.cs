// Traducido de test/features/digging/cuevas_inicio_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CuevasInicioTestLib
{

    /// <summary>
    /// Cerca del inicio hay cuevas a la vista (`cuevas_v2.md` §13.10): el
    /// dueño recorrió su mundo (semilla 42) sin ver ni una boca ni un barranco.
    /// En 5–10 minutos de exploración tienen que salir una o dos bocas que se
    /// vean y algún barranco.
    /// </summary>
    public static void MainOf()
    {
        foreach (long seed in DartList<long>.Of(new long[] { 42L, 7L, 1234L }))
        {
            Comprobar.Test($"semilla {seed}: bocas abiertas y un barranco a menos de 1 km", () =>
            {
                var config = new PlanetConfig(seed: seed);
                var start = PracticeSite.StartOf(new TerrainSampler(config));
                var @base = DigBase.Of(config);
                double sea = config.Radius;
                var @field = CaveV3SwitchLib.CaveFieldOf(config, @base);
                double ground(Vector3 d)
                {
                    (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
                    (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(f.Face, f.U, f.V);
                    return g.Wet ? sea : g.Radius;
                }
                var regions = new DartSet<(long, long, long)>();
                for (double r = 0.0; r <= 1000L; r += 150L)
                {
                    regions.AddAll(DigCaves.RegionsNear(start, r));
                }
                long mouths = 0;
                double? ravine = default;
                foreach ((long, long, long) r in regions)
                {
                    (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b = DigCaves.BigOf(seed, r, ground, sea, @field: @field);
                    foreach (var m in b.Openings)
                    {
                        // Una boca chica (`cuevas_v2.md` §15): 5 u² o más abiertos a 1 u bajo el suelo.
                        if (m.DistanceTo(start) < 1000L && CuevasInicioTestLib._area(@field, ground, m) >= 5)
                        {
                            mouths++;
                        }
                    }
                    foreach ((double Depth, Vector3 From, Vector3 To, double Width) rv in b.Ravines)
                    {
                        double d = rv.From.DistanceTo(start);
                        if ((ravine is null) || d < ravine.Value)
                        {
                            ravine = d;
                        }
                    }
                }
                Comprobar.Expect(mouths, Comprobar.GreaterThanOrEqualTo(2L));
                Comprobar.Expect(ravine, Comprobar.IsNotNull);
                Comprobar.Expect(ravine, Comprobar.LessThan(1000L));
            });
        }
    }

    /// <summary>El área abierta (u²) a 1 u bajo el suelo en el disco de 12 u de [m].</summary>
    public static long _area(CaveField @field, System.Func<Vector3, double> ground, Vector3 m)
    {
        var (e1, e2) = CavernDecor.Axes(m.Normalized());
        long n = 0;
        for (double x = -12.0; x <= 12L; x += 1L)
        {
            for (double y = -12.0; y <= 12L; y += 1L)
            {
                var q = (m + (e1 * x) + (e2 * y)).Normalized();
                double gq = ground(q);
                var p = q * (gq - 1L);
                if (@field.Air(p.X, p.Y, p.Z, gq) > 0L)
                {
                    n++;
                }
            }
        }
        return n;
    }
}
