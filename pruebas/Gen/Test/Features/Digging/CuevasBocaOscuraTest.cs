// Traducido de test/features/digging/cuevas_boca_oscura_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

using System.Linq;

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
                var @field = CaveV3SwitchLib.CaveFieldOf(config, @base);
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
                        // La más cercana a esa distancia: cuáles caben cambia con la forma.
                        // La de la boca, no las que siguen por la garganta.
                        if (ground(o.Center.Normalized()) - o.Center.Length > 2.5) continue;
                        // Un barranco también abre ventanas: acá, solo las cuevas con garganta.
                        var on = o.Center * (sea / o.Center.Length);
                        if (!@field.EntrancesNear(on.X, on.Y, on.Z, 30.0).Any(x => @field.GrottoOf(x) is not null)) continue;
                        double off = System.Math.Abs(o.Center.DistanceTo(start) - at);
                        if (off > 400 || (window is not null && off >= System.Math.Abs(window.Center.DistanceTo(start) - at)))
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
                // Los trozos del primer tercio de la garganta de esa boca.
                var chunks = new System.Collections.Generic.HashSet<long>();
                var mouth = w.Center * (sea / w.Center.Length);
                var g0 = @field.EntrancesNear(mouth.X, mouth.Y, mouth.Z, 30.0).Select(@field.GrottoOf).Where(x => x is not null).OrderBy(x => x.Path[0].DistanceTo(w.Center)).First();
                foreach (var p in g0.Path.Take(g0.Path.Length / 3))
                {
                    var up = p.Normalized();
                    var (e1, e2) = CavernDecor.Axes(up);
                    for (int i = -1; i <= 1; i++)
                    {
                        for (int j = -1; j <= 1; j++)
                        {
                            var q = VoxelGrid.FaceUv((p + (e1 * (i * 2.0)) + (e2 * (j * 2.0))).Normalized());
                            chunks.Add(VoxelGrid.ChunkAtUv(q.Face, q.U, q.V));
                        }
                    }
                }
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
                long n = 0;
                double light = 0.0;
                long white = 0;
                foreach (var (k, sct) in chunks.SelectMany(k => { var range = DigChunkMesherLib.DigRangeOf(@base, k, mine); return DigChunkMesherLib.SectionsBetween(sea, range.Lo, range.Hi).ToList().Select(x => (k, x)); }))
                {
                    var m = DigChunkMesherLib.BuildDigSection(@base, @field, VoxelGrid.SectionKey(k, sct), mine, 15L);
                    for (long v = 0; v < (D.DivInt(m.Positions.Length, 3)); v++)
                    {
                        var p = Vector3.Create((double)m.Positions[v * 3], (double)m.Positions[v * 3 + 1], (double)m.Positions[v * 3 + 2]) + m.Origin;
                        var d = p.Normalized();
                        (long Face, double U, double V) g = VoxelGrid.FaceUv(d);
                        // Más hondo no se ve desde afuera (`DigChunkMesher`, «back»).
                        if (@base.RadiusAt(g.Face, g.U, g.V) - p.Length is < 1.5 or > 9)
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
                Comprobar.Expect(light / n, Comprobar.LessThan(0.15), reason: "una garganta en rampa, no un pozo: la entrada recibe algo de luz");
                Comprobar.Expect((double)white / n, Comprobar.LessThan(0.02));
            });
        }
    }
}
