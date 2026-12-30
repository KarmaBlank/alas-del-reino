// Traducido de test/features/digging/cuevas_paredes_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CuevasParedesTestLib
{

    /// <summary>Las cuevas en las paredes empinadas (`cuevas_v2.md` §13.11).</summary>
    public static void MainOf()
    {
        Comprobar.Test("una pared pelada en la zona nevada es piedra; la nevada, nieve", () =>
        {
            var rock = new LinearColor(0.20, 0.17, 0.14);
            var white = new LinearColor(0.9, 0.92, 0.95);
            Comprobar.Expect(DigRules.Layer(Biome.Snow, rock, 0L), DigMaterial.Stone);
            Comprobar.Expect(DigRules.Layer(Biome.Snow, white, 0L), DigMaterial.Snow);
            Comprobar.Expect(DigRules.Layer(Biome.Snow, white, 2L), DigMaterial.Stone);
        });
        foreach (long seed in DartList<long>.Of(new long[] { 42L, 7L }))
        {
            var config = new PlanetConfig(seed: seed);
            var @base = DigBase.Of(config);
            double sea = config.Radius;
            double ground(Vector3 d)
            {
                (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
                (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(f.Face, f.U, f.V);
                return g.Wet ? sea : g.Radius;
            }
            var start = PracticeSite.StartOf(new TerrainSampler(config));
            var regions = D.Build(new DartSet<(long, long, long)>(), l1_ =>
            {
                for (double r = 0.0; r <= 3000L; r += 150L)
                {
                    l1_.AddAll(DigCaves.RegionsNear(start, r));
                }
            });
            Comprobar.Test($"semilla {seed}: ningún barranco cava en una pared", () =>
            {
                long ravines = 0;
                long carved = 0;
                foreach ((long, long, long) r in regions)
                {
                    // Sin el campo, solo quedan las esferas de los barrancos.
                    (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b = DigCaves.BigOf(seed, r, ground, sea);
                    ravines += b.Ravines.Length;
                    foreach (var o in b.Ops)
                    {
                        if (o.Kind != DigOpKind.Carve)
                        {
                            continue;
                        }
                        var up = o.Center.Normalized();
                        double g = ground(up);
                        // Las de arriba, que son las que abren el suelo.
                        if (g - o.Center.Length > 1L)
                        {
                            continue;
                        }
                        carved++;
                        var (e1, e2) = CavernDecor.Axes(up);
                        double steep = 0.0;
                        foreach (var d in DartList<Vector3>.Of(new Vector3[] { e1, -e1, e2, -e2 }))
                        {
                            var q = ((up * g) + (d * 3.0)).Normalized();
                            steep = System.Math.Max(steep, System.Math.Abs((ground(q) - g)) / 3L);
                        }
                        // La generación mira a lo largo y de costado; aquí, en otros
                        // ejes: √2 de margen.
                        Comprobar.Expect(steep, Comprobar.LessThan(DigCaves.RavineSlopeTo * D.Sqrt2 + 0.1));
                    }
                }
                Comprobar.Expect(ravines, Comprobar.GreaterThan(3L));
                Comprobar.Expect(carved, Comprobar.GreaterThan(100L));
            });
            Comprobar.Test($"semilla {seed}: todas las regiones se arman, con o sin barranco", () =>
            {
                var @field = CaveV3SwitchLib.CaveFieldOf(config, @base);
                for (long t = 0; t < 250; t++)
                {
                    (long, long, long) r = (D.Mod(t, 6), 2 + (D.Mod((t * 11), 44)), 2 + (D.Mod((t * 5), 44)));
                    (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) big = DigCaves.BigOf(seed, r, ground, sea, @field: @field);
                    // Sin barranco ni boca no quedan huecos sueltos.
                    if (big.Ravines.IsEmpty && big.Openings.IsEmpty)
                    {
                        Comprobar.Expect(big.Ops, Comprobar.IsEmpty, reason: $"{D.S(r)}");
                    }
                    DigCaves.CaveOf(seed, r, ground, sea, @field: @field);
                }
            });
            Comprobar.Test($"semilla {seed}: los túneles van por dentro de las paredes", () =>
            {
                var @field = CaveV3SwitchLib.CaveFieldOf(config, @base);
                long tunnels = 0;
                long @out = 0;
                // La montaña donde se vio la raja (2026-12-25), con 2,5 km alrededor.
                var c = Vector3.Create(12314.959, -1372.336, -1750.234).Normalized() * sea;
                var near = D.Build(new DartSet<(long, long, long)>(), l2_ =>
                {
                    for (double r = 0.0; r <= 2500L; r += 150L)
                    {
                        l2_.AddAll(DigCaves.RegionsNear(c, r));
                    }
                });
                foreach ((long, long, long) r in near)
                {
                    var net = DigCaves.NetworkOf(seed, r, ground, sea, @field: @field);
                    if (net is null)
                    {
                        continue;
                    }
                    // Las bocas, los pozos y los enlaces sí salen o van justos.
                    var skip = D.Build(new DartList<Vector3>(), l3_ =>
                    {
                        l3_.AddAll(net.Entrances);
                        l3_.AddAll(net.Links);
                        foreach ((Vector3 Foot, double Radius, Vector3 Top) s in net.Shafts)
                        {
                            l3_.AddAll(DartList<Vector3>.Of(new Vector3[] { s.Top, s.Foot }));
                        }
                    });
                    foreach (var o in net.Ops)
                    {
                        if ((o.Kind != DigOpKind.Carve) || o.Radius > 2.2)
                        {
                            continue;
                        }
                        var p = o.Center;
                        var up = p.Normalized();
                        if (skip.Any((Vector3 s) => (s - (up * s.Dot(up))).Length < 8L))
                        {
                            continue;
                        }
                        tunnels++;
                        var (a, b) = CavernDecor.Axes(up);
                        for (long k = 0; k < 8; k++)
                        {
                            double t = (k * System.Math.PI) / 4L;
                            var side = (a * System.Math.Cos(t)) + (b * System.Math.Sin(t));
                            if (ground((p + (side * o.Radius)).Normalized()) < p.Length)
                            {
                                @out++;
                                break;
                            }
                        }
                    }
                }
                Comprobar.Expect(tunnels, Comprobar.GreaterThan(1000L));
                Comprobar.Expect((double)@out / tunnels, Comprobar.LessThan(0.01));
            });
            Comprobar.Test($"semilla {seed}: una boca no raja la pared de arriba abajo", () =>
            {
                var @field = CaveV3SwitchLib.CaveFieldOf(config, @base);
                var raw = new CaveField(seed, sea);
                long walls = 0;
                foreach ((long, long, long) r in regions)
                {
                    foreach (var m in DigCaves.BigOf(seed, r, ground, sea, @field: @field).Openings)
                    {
                        var up = m.Normalized();
                        double g0 = @base.At(VoxelGrid.FaceUv(up).Face, VoxelGrid.FaceUv(up).U, VoxelGrid.FaceUv(up).V).Radius;
                        var (e1, e2) = CavernDecor.Axes(up);
                        for (double x = -4.0; x <= 4L; x += 2L)
                        {
                            for (double y = -4.0; y <= 4L; y += 2L)
                            {
                                var q = (m + (e1 * x) + (e2 * y)).Normalized();
                                double g = ground(q);
                                var p = q * g;
                                double t = @field.TopAt(p.X, p.Y, p.Z, g);
                                if (System.Math.Abs((g - g0)) >= CaveField.EntranceBandOut)
                                {
                                    if (raw.TopAt(p.X, p.Y, p.Z, g) < CaveField.Top - 1L)
                                    {
                                        walls++;
                                    }
                                    Comprobar.Expect(t, Comprobar.CloseTo(CaveField.Top, 1e-6));
                                }
                                else if (System.Math.Abs((g - g0)) <= CaveField.EntranceBand)
                                {
                                    Comprobar.Expect(t, Comprobar.CloseTo(raw.TopAt(p.X, p.Y, p.Z, g), 1e-6));
                                }
                            }
                        }
                    }
                }
                Comprobar.Expect(walls, Comprobar.GreaterThan(0L), reason: "no pasó por ninguna pared");
            });
        }
    }
}
