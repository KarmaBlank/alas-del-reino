// Traducido de test/features/digging/cuevas_boca_oscura_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CuevasBocaOscuraTestLib
{

    /// <summary>
    /// Las bocas se leen oscuras de afuera (`cuevas_v2.md` §13.10): la pared
    /// de una entrada se oscurece por hondura y en la nieve es roca, no un
    /// cuenco blanco.
    /// </summary>
    public static void MainOf()
    {
        // La boca de las fotos de cada semilla (a esa distancia del inicio).
        foreach (var it1_ in DartList<(long, double)>.Of(new (long, double)[] { (42L, 628.0), (7L, 307.0) }))
        {
            long seed = it1_.Item1;
            double at = it1_.Item2;
            Comprobar.Test($"semilla {seed}: la pared de la boca a {D.ToInt(at)} u es oscura", () =>
            {
                var config = new PlanetConfig(seed: seed);
                var s = new TerrainSampler(config);
                var start = PracticeSite.StartOf(s);
                var @base = DigBase.Of(config);
                double sea = config.Radius;
                var @field = new CaveField(seed, sea);
                double ground(Vector3 d)
                {
                    (long Face, double U, double V) f2 = VoxelGrid.FaceUv(d);
                    (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(f2.Face, f2.U, f2.V);
                    return g.Wet ? sea : g.Radius;
                }
                var regions = new DartSet<(long, long, long)>();
                for (double r = 0.0; r <= at + 150L; r += 150L)
                {
                    regions.AddAll(DigCaves.RegionsNear(start, r));
                }
                DigOp window = default;
                DartList<DigOp> ops = new DartList<DigOp>();
                foreach ((long, long, long) r in regions)
                {
                    (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) big = DigCaves.BigOf(seed, r, ground, sea, @field: @field);
                    foreach (var o in big.Ops)
                    {
                        if (o.Kind != DigOpKind.Window)
                        {
                            continue;
                        }
                        if (System.Math.Abs((o.Center.DistanceTo(start) - at)) > 15L)
                        {
                            continue;
                        }
                        window = o;
                        ops = big.Ops;
                    }
                }
                Comprobar.Expect(window, Comprobar.IsNotNull);
                var w = window;
                (long Face, double U, double V) f = VoxelGrid.FaceUv(w.Center.Normalized());
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                var mine = D.Build(new DartList<DigOp>(), l2_ =>
                {
                    foreach (var o in ops)
                    {
                        if (o.Center.DistanceTo(w.Center) < o.Radius + w.Radius + 6L)
                        {
                            l2_.Add(o);
                        }
                    }
                });
                (double Hi, double Lo) range = DigChunkMesherLib.DigRangeOf(@base, k, mine);
                long n = 0;
                double light = 0.0;
                long white = 0;
                foreach (long sct in DigChunkMesherLib.SectionsBetween(sea, range.Lo, range.Hi))
                {
                    var m = DigChunkMesherLib.BuildDigSection(@base, @field, VoxelGrid.SectionKey(k, sct), mine, 15L);
                    for (long v = 0; v < (D.DivInt(m.Positions.Length, 3)); v++)
                    {
                        var p = Vector3.Create((double)m.Positions[v * 3], (double)m.Positions[v * 3 + 1], (double)m.Positions[v * 3 + 2]) + m.Origin;
                        var d = p.Normalized();
                        (long Face, double U, double V) g = VoxelGrid.FaceUv(d);
                        if (@base.RadiusAt(g.Face, g.U, g.V) - p.Length < 1.5)
                        {
                            continue;
                        }
                        double r = (double)m.Colors[v * 4];
                        double gg = (double)m.Colors[v * 4 + 1];
                        double b = (double)m.Colors[v * 4 + 2];
                        double l = 0.3 * r + 0.55 * gg + 0.15 * b;
                        n++;
                        light += l;
                        if (l > 0.6)
                        {
                            white++;
                        }
                    }
                }
                Comprobar.Expect(n, Comprobar.GreaterThan(50L));
                D.Print(($"semilla {seed}: {n} vértices bajo 1,5 u, luz media " + $"{D.ToStringAsFixed((light / n), 3L)}, {white} claros"));
                Comprobar.Expect(light / n, Comprobar.LessThan(0.06));
                Comprobar.Expect((double)white / n, Comprobar.LessThan(0.02));
            });
        }
    }
}
