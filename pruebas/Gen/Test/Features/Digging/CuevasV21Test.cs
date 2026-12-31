// Traducido de test/features/digging/cuevas_v21_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;


public partial class Stats
{
    /// <summary>Fracción hueca, del hueco: cuánto es queso y cuánto fideos.</summary>
    public readonly double Hollow;
    /// <summary>Fracción hueca, del hueco: cuánto es queso y cuánto fideos.</summary>
    public readonly double Cheese;
    /// <summary>Fracción hueca, del hueco: cuánto es queso y cuánto fideos.</summary>
    public readonly double Noodles;
    /// <summary>
    /// Anchos de paso (la cuerda horizontal más corta de 4 rumbos) en
    /// puntos huecos al azar, y los de los que son espagueti.
    /// </summary>
    public readonly DartList<double> Widths;
    /// <summary>
    /// Anchos de paso (la cuerda horizontal más corta de 4 rumbos) en
    /// puntos huecos al azar, y los de los que son espagueti.
    /// </summary>
    public readonly DartList<double> Spaghetti;
    /// <summary>La corrida vertical de hueco más alta (u).</summary>
    public readonly double Tallest;

    public Stats(double hollow, double cheese, double noodles, DartList<double> widths, DartList<double> spaghetti, double tallest)
    {
        this.Hollow = hollow;
        this.Cheese = cheese;
        this.Noodles = noodles;
        this.Widths = widths;
        this.Spaghetti = spaghetti;
        this.Tallest = tallest;
    }

    public static Stats Of(CaveField f, double g)
    {
        var rnd = new DartRandom(1L);
        Vector3 at(double a, double b, double depth)
        {
            return (D.Also(Vector3.Create(1.0, a, b), o1_ => { o1_.Normalize(); })) * (g - depth);
        }
        bool hollow(Vector3 p)
        {
            return f.Air(p.X, p.Y, p.Z, g) > 0L;
        }
        long n = 0;
        long h = 0;
        var terms = DartList<long>.Of(new long[] { 0L, 0L, 0L, 0L });
        DartList<double> widths = new DartList<double>();
        DartList<double> spaghetti = new DartList<double>();
        for (long i = 0; i < 5000; i++)
        {
            double a = (rnd.NextDouble() - 0.5) * 0.16;
            double b = (rnd.NextDouble() - 0.5) * 0.16;
            var p = at(a, b, 20L + 50L * rnd.NextDouble());
            n++;
            if (!hollow(p))
            {
                continue;
            }
            h++;
            long term = f.LastTerm;
            terms[term]++;
            if (widths.Length >= 300 && ((term != 2) || spaghetti.Length >= 80))
            {
                continue;
            }
            var up = p.Normalized();
            var e = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
            e.Normalize();
            var nn = up.Cross(e);
            nn.Normalize();
            double w = DartDouble.Infinity;
            for (long k = 0; k < 4; k++)
            {
                double ang = (k * System.Math.PI) / 4L;
                var dir = (e * System.Math.Cos(ang)) + (nn * System.Math.Sin(ang));
                double chord = 0.0;
                foreach (double s in DartList<double>.Unmodifiable(new double[] { 1.0, -1.0 }))
                {
                    double t = 0.0;
                    while (t < 40L && hollow(p + (dir * (s * t))))
                    {
                        t += 0.25;
                    }
                    chord += t;
                }
                w = System.Math.Min(w, chord);
            }
            if (widths.Length < 300)
            {
                widths.Add(w);
            }
            if ((term == 2) && spaghetti.Length < 80)
            {
                spaghetti.Add(w);
            }
        }
        double tallest = 0.0;
        for (long i = 0; i < 200; i++)
        {
            double a = (rnd.NextDouble() - 0.5) * 0.16;
            double b = (rnd.NextDouble() - 0.5) * 0.16;
            double run = 0.0;
            for (double d = 14.0; d < 80L; d += 0.3)
            {
                if (hollow(at(a, b, d)))
                {
                    run += 0.3;
                    tallest = System.Math.Max(tallest, run);
                }
                else
                {
                    run = 0.0;
                }
            }
        }
        return new Stats((double)h / n, (double)terms[1] / h, (double)terms[3] / h, widths, spaghetti, tallest);
    }
}
public static partial class CuevasV21TestLib
{

    /// <summary>
    /// Cuevas v2.1 (`cuevas_v2.md` §4 y §11): más queso y en pisos, espagueti
    /// ancho y barrancos; las entradas de v3 (§13.7) en lugar de las bocas
    /// grandes.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Group("El campo (suelo parejo a 40 u sobre el mar)", () =>
        {
            const double sea = 12500.0;
            const double g = 12540.0;
            // Por semilla: la fracción hueca entre 20 y 70 u de hondura, qué
            // término manda en el hueco, los anchos de paso y las alturas.
            var stats = D.Build(new DartMap<long, Stats>(), l2_ =>
            {
                foreach (long seed in DartList<long>.Of(new long[] { 42L, 7L }))
                {
                    l2_[seed] = Stats.Of(new CaveField(seed, sea), g);
                }
            });
            Comprobar.Test("el hueco entre 20 y 70 u es ~20–30 %", () =>
            {
                foreach (var e in stats.Entries)
                {
                    // La roca quebrada (§14) se lleva cerca de un punto.
                    Comprobar.Expect(((Stats)(object)e.Value).Hollow, Comprobar.InInclusiveRange(0.19, 0.30), reason: $"semilla {D.L(e.Key)}");
                }
            });
            Comprobar.Test("los fideos son menos del 10 % del hueco", () =>
            {
                foreach (var s in stats.Values)
                {
                    Comprobar.Expect(s.Noodles, Comprobar.LessThan(0.10));
                    // El queso manda: es lo que hace las cavernas.
                    Comprobar.Expect(s.Cheese, Comprobar.GreaterThan(0.5));
                }
            });
            Comprobar.Test("la mediana del ancho de paso es de 3 u o más", () =>
            {
                foreach (var s in stats.Values)
                {
                    Comprobar.Expect(CuevasV21TestLib._median(s.Widths), Comprobar.GreaterThanOrEqualTo(3L));
                }
            });
            Comprobar.Test("el espagueti mide de 3 a 6 u de ancho", () =>
            {
                foreach (var s in stats.Values)
                {
                    double m = CuevasV21TestLib._median(s.Spaghetti);
                    Comprobar.Expect(m, Comprobar.InInclusiveRange(3L, 6.5));
                }
            });
            Comprobar.Test("hay cavernas de 25 u de alto o más (entra el ave)", () =>
            {
                foreach (var s in stats.Values)
                {
                    Comprobar.Expect(s.Tallest, Comprobar.GreaterThanOrEqualTo(25L));
                }
            });
        });
        Comprobar.Group("Entradas y barrancos (semilla 42)", () =>
        {
            var config = new PlanetConfig(seed: 42L);
            var @base = DigBase.Of(config);
            double sea = config.Radius;
            var @field = CaveV3SwitchLib.CaveFieldOf(config, @base);
            double ground(Vector3 d)
            {
                (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
                (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(f.Face, f.U, f.V);
                return g.Wet ? sea : g.Radius;
            }
            // Un bloque de 6 × 6 regiones en tierra.
            var bigs = D.Build(new DartList<(DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors)>(), l3_ =>
            {
                for (long a = 20; a < 26; a++)
                {
                    for (long b = 20; b < 26; b++)
                    {
                        l3_.Add(DigCaves.BigOf(42L, (0L, a, b), ground, sea, @field: @field));
                    }
                }
            });
            var openings = D.Build(new DartList<Vector3>(), l4_ =>
            {
                foreach ((DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b in bigs)
                {
                    l4_.AddAll(b.Openings);
                }
            });
            var ravines = D.Build(new DartList<(double Depth, Vector3 From, Vector3 To, double Width)>(), l5_ =>
            {
                foreach ((DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b in bigs)
                {
                    l5_.AddAll(b.Ravines);
                }
            });
            Comprobar.Test("la entrada pasa por la lista que va al isolate", () =>
            {
                var w = D.Build(new DartList<DigOp>(), l6_ =>
                {
                    foreach ((DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b in bigs)
                    {
                        l6_.AddAll(b.Ops);
                    }
                }).FirstWhere((DigOp o) => o.Kind == DigOpKind.Window);
                Comprobar.Expect(DigOp.FromList(w.ToList()), w);
            });
            Comprobar.Test("es determinista", () =>
            {
                (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) again = DigCaves.BigOf(42L, (0L, 22L, 23L), ground, sea, @field: @field);
                (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) first = bigs[2L * 6L + 3L];
                Comprobar.Expect(again.Ops, first.Ops);
                Comprobar.Expect(again.Openings, first.Openings);
            });
            // El hueco a [depth] u bajo el suelo en una rejilla de 1,5 u del disco
            // de la entrada [m]: cuántos puntos.
            long openIn(Vector3 m, double depth)
            {
                var u = m.Normalized();
                var (e1, e2) = CavernDecor.Axes(u);
                long n = 0;
                for (double x = -9.0; x <= 9L; x += 1.5)
                {
                    for (double y = -9.0; y <= 9L; y += 1.5)
                    {
                        var q = (m + (e1 * x) + (e2 * y)).Normalized();
                        double gq = ground(q);
                        var p = q * (gq - depth);
                        if (@field.Air(p.X, p.Y, p.Z, gq) > 0L)
                        {
                            n++;
                        }
                    }
                }
                return n;
            }
            Comprobar.Test("la mayoría de las entradas abre el suelo y baja a las cuevas", () =>
            {
                Comprobar.Expect(openings.Length, Comprobar.GreaterThan(10L));
                long open = 0;
                long down = 0;
                foreach (var m in openings)
                {
                    if (openIn(m, 1.0) > 0)
                    {
                        open++;
                        if (openIn(m, CaveField.TopFull + 2L) > 0)
                        {
                            down++;
                        }
                    }
                }
                Comprobar.Expect((double)open / openings.Length, Comprobar.GreaterThan(0.6));
                Comprobar.Expect((double)down / open, Comprobar.GreaterThan(0.6));
            });
            Comprobar.Test("la entrada no es un caño: el borde es irregular", () =>
            {
                long irregular = 0;
                long n = 0;
                foreach (var m0 in openings)
                {
                    // Donde la garganta ya va a 1 u o más (`cuevas_v2.md` §15).
                    Vector3 m = null;
                    foreach (var site in @field.EntrancesNear(m0.X, m0.Y, m0.Z, 1.0 + System.Math.Abs(m0.Length - sea)))
                        if (@field.GrottoOf(site) is { } cave)
                            foreach (var q in @field.PathOf(cave))
                                if (m is null && ground(q.Normalized()) - q.Length > 0.5) m = q;
                    if (m is null) continue;
                    var u = m.Normalized();
                    var (e1, e2) = CavernDecor.Axes(u);
                    // Hasta dónde llega el hueco a 1 u bajo el suelo en 16 rumbos,
                    // desde el punto más abierto cerca del medio.
                    DartList<double> reach = new DartList<double>();
                    for (long k = 0; k < 16; k++)
                    {
                        double a = (k * System.Math.PI) / 8L;
                        var dir = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
                        double t = 0.0;
                        while (t < CaveField.EntranceRadius)
                        {
                            var q = (m + (dir * t)).Normalized();
                            double gq = ground(q);
                            var p = q * (gq - 1L);
                            if (@field.Air(p.X, p.Y, p.Z, gq) <= 0L)
                            {
                                break;
                            }
                            t += 0.25;
                        }
                        reach.Add(t);
                    }
                    double hi = reach.Reduce(System.Math.Max);
                    if (hi < 1L)
                    {
                        continue;
                    }
                    n++;
                    if (hi - reach.Reduce(System.Math.Min) > 0.4 * hi)
                    {
                        irregular++;
                    }
                }
                Comprobar.Expect(n, Comprobar.GreaterThan(3L));
                Comprobar.Expect((double)irregular / n, Comprobar.GreaterThan(0.7));
            });
            Comprobar.Test("lejos de una entrada, nada de cueva sobre el techo de siempre", () =>
            {
                var rnd = new DartRandom(5L);
                long @checked = 0;
                for (long i = 0; i < 400; i++)
                {
                    double u = (-1L) + (((20L + 6L * rnd.NextDouble()) * 2L) / 48L);
                    double v = (-1L) + (((20L + 6L * rnd.NextDouble()) * 2L) / 48L);
                    var d = VoxelGrid.Direction(0L, u, v);
                    double g = ground(d);
                    if (openings.Any((Vector3 o) => o.DistanceTo(d * g) < 14L))
                    {
                        continue;
                    }
                    @checked++;
                    foreach (double depth in DartList<double>.Of(new double[] { 1.0, 6.0, CaveField.Top - 0.5 }))
                    {
                        var p = d * (g - depth);
                        Comprobar.Expect(@field.Air(p.X, p.Y, p.Z, g), Comprobar.LessThanOrEqualTo(0L));
                    }
                }
                Comprobar.Expect(@checked, Comprobar.GreaterThan(300L));
            });
            Comprobar.Test(("la física ve el hueco de la entrada (con la operación que la " + "marca)"), () =>
            {
                long seen = 0;
                foreach ((DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b in bigs)
                {
                    // Solo las entradas (el barranco cava aparte).
                    var windows = D.Build(new DartList<DigOp>(), l7_ =>
                    {
                        foreach (var o in b.Ops)
                        {
                            if (o.Kind == DigOpKind.Window)
                            {
                                l7_.Add(o);
                            }
                        }
                    });
                    foreach (var m in b.Openings)
                    {
                        var u = m.Normalized();
                        var (e1, e2) = CavernDecor.Axes(u);
                        for (double x = -6.0; x <= 6L; x += 1.5)
                        {
                            for (double y = -6.0; y <= 6L; y += 1.5)
                            {
                                var q = (m + (e1 * x) + (e2 * y)).Normalized();
                                double gq = ground(q);
                                var p = q * (gq - 1L);
                                double want = @field.Density(p.X, p.Y, p.Z, gq);
                                double got = DigOps.DensityWith(gq, p.X, p.Y, p.Z, windows, caves: @field);
                                Comprobar.Expect(got, Comprobar.CloseTo(want, 1e-9));
                                if (got < 0L)
                                {
                                    seen++;
                                }
                            }
                        }
                    }
                }
                Comprobar.Expect(seen, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("una entrada abierta se malla desde el suelo con pared de roca", () =>
            {
                var m = openings.FirstWhere((Vector3 m2) => openIn(m2, 1.0) > 6);
                (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b = bigs.FirstWhere(((DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b2) => b2.Openings.Contains(m));
                var u = m.Normalized();
                (long Face, double U, double V) f = VoxelGrid.FaceUv(u);
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                double g = ground(u);
                long rock = 0;
                foreach (double depth in DartList<double>.Of(new double[] { 0.5, 4.0, 9.0 }))
                {
                    long s = VoxelGrid.SectionOfLayer(VoxelGrid.LayerAt(sea, g - depth));
                    var ops = D.Build(new DartList<DigOp>(), l8_ =>
                    {
                        foreach (var o in b.Ops)
                        {
                            if ((o.Kind == DigOpKind.Window) && o.Center.DistanceTo(m) < 30L)
                            {
                                l8_.Add(o);
                            }
                        }
                    });
                    var mesh = DigChunkMesherLib.BuildDigSection(@base, @field, VoxelGrid.SectionKey(k, s), ops, 15L, cave: true);
                    for (long i = 3; i < mesh.Colors.Length; i += 4L)
                    {
                        if ((double)mesh.Colors[i] > 0.45 && (double)mesh.Colors[i] < 0.8)
                        {
                            rock++;
                        }
                    }
                }
                Comprobar.Expect(rock, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("las esferas de paso no son salas (sin poza ni cascada)", () =>
            {
                foreach ((DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b in bigs)
                {
                    foreach (var o in b.Ops)
                    {
                        if (o.Amount == DigCaves.Passage)
                        {
                            Comprobar.Expect(CavernDecor.IsHall(o), Comprobar.IsFalse);
                        }
                    }
                    foreach (var h in b.Halls)
                    {
                        Comprobar.Expect(CavernDecor.IsHall(h), Comprobar.IsTrue);
                    }
                }
            });
            Comprobar.Test(("ningún lugar de tierra queda a más de ~300 u de una entrada o un " + "barranco"), () =>
            {
                var spots = D.Build(new DartList<Vector3>(), l9_ =>
                {
                    l9_.AddAll(openings);
                    foreach ((double Depth, Vector3 From, Vector3 To, double Width) r in ravines)
                    {
                        l9_.AddAll(DartList<Vector3>.Of(new Vector3[] { r.From, r.To, (r.From + r.To) * 0.5 }));
                    }
                });
                var rnd = new DartRandom(3L);
                long land = 0;
                long near = 0;
                for (long i = 0; i < 400; i++)
                {
                    double u = (-1L) + (((21L + 4L * rnd.NextDouble()) * 2L) / 48L);
                    double v = (-1L) + (((21L + 4L * rnd.NextDouble()) * 2L) / 48L);
                    var d = VoxelGrid.Direction(0L, u, v);
                    double g = ground(d);
                    if (g < sea + CaveField.EntranceGround)
                    {
                        continue;
                    }
                    land++;
                    var p = d * g;
                    if (spots.Any((Vector3 s) => s.DistanceTo(p) < 300L))
                    {
                        near++;
                    }
                }
                Comprobar.Expect(land, Comprobar.GreaterThan(100L));
                // Sin entradas bajo el mar + 14 u (`water.md` §16): 0,97 → 0,95.
                Comprobar.Expect((double)near / land, Comprobar.GreaterThan(0.95));
            });
            Comprobar.Test(("las paredes del barranco son roca a cielo abierto: gris tibia " + "con estratos, no la roca azul de cueva"), () =>
            {
                (double Depth, Vector3 From, Vector3 To, double Width) r = (((double Depth, Vector3 From, Vector3 To, double Width))(object)ravines.First);
                (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b = bigs.FirstWhere(((DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b2) => b2.Ravines.Contains(r));
                var mid = (r.From + r.To).Normalized();
                (long Face, double U, double V) f = VoxelGrid.FaceUv(mid);
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                double g = ground(mid);
                long open = 0;
                long warm = 0;
                long cave = 0;
                for (double depth = 4.0; depth < r.Depth; depth += 9L)
                {
                    long s = VoxelGrid.SectionOfLayer(VoxelGrid.LayerAt(sea, g - depth));
                    var m = DigChunkMesherLib.BuildDigSection(@base, @field, VoxelGrid.SectionKey(k, s), b.Ops, 15L, cave: true);
                    for (long i = 0; i < m.Colors.Length; i += 4L)
                    {
                        // Solo lo del barranco (no las cuevas de ruido de al lado).
                        long v = D.DivInt(i, 4);
                        var p = Vector3.Create((double)m.Positions[v * 3], (double)m.Positions[v * 3 + 1], (double)m.Positions[v * 3 + 2]) + m.Origin;
                        if (CuevasV21TestLib._toSegment(p.Normalized() * sea, r.From.Normalized() * sea, r.To.Normalized() * sea) > (r.Width / 2L) + 2L)
                        {
                            continue;
                        }
                        // Y sobre su fondo (debajo hay cuevas de ruido).
                        if (p.Length < g - r.Depth - 1L)
                        {
                            continue;
                        }
                        double a = (double)m.Colors[i + 3];
                        if (System.Math.Abs((a - DigChunkMesherLib.OpenRockAlpha)) < 1e-4)
                        {
                            open++;
                            if ((double)m.Colors[i] > (double)m.Colors[i + 2])
                            {
                                warm++;
                            }
                        }
                        else if (System.Math.Abs((a - 0.55)) < 1e-4)
                        {
                            cave++;
                        }
                    }
                }
                Comprobar.Expect(open, Comprobar.GreaterThan(100L));
                Comprobar.Expect((double)warm / open, Comprobar.GreaterThan(0.9));
                // A cielo abierto casi todo (lo de cueva, solo bajo una saliente).
                Comprobar.Expect(cave, Comprobar.LessThan(open * 0.2));
            });
            Comprobar.Test(("de lejos el barranco va a media resolución: ~4 veces menos " + "triángulos y la misma forma (rendimiento, 2026-12-14)"), () =>
            {
                (double Depth, Vector3 From, Vector3 To, double Width) r = (((double Depth, Vector3 From, Vector3 To, double Width))(object)ravines.First);
                (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b = bigs.FirstWhere(((DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b2) => b2.Ravines.Contains(r));
                var mid = (r.From + r.To).Normalized();
                (long Face, double U, double V) f = VoxelGrid.FaceUv(mid);
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                double g = ground(mid);
                long full = 0;
                long half = 0;
                for (double depth = 4.0; depth < r.Depth; depth += 9.6)
                {
                    long key = VoxelGrid.SectionKey(k, VoxelGrid.SectionOfLayer(VoxelGrid.LayerAt(sea, g - depth)));
                    var m1 = DigChunkMesherLib.BuildDigSection(@base, @field, key, b.Ops, 15L, cave: true);
                    var m2 = DigChunkMesherLib.BuildDigSection(@base, @field, key, b.Ops, 15L, cave: true, stride: 2L);
                    full += m1.TriangleCount;
                    half += m2.TriangleCount;
                    // Cada vértice de la media, sobre la superficie (a menos de 0,3 u).
                    for (long i = 0; i < m2.Positions.Length; i += 3L * 7L)
                    {
                        var p = Vector3.Create((double)m2.Positions[i], (double)m2.Positions[i + 1], (double)m2.Positions[i + 2]) + m2.Origin;
                        double d = DigOps.DensityWith(@base.RadiusAt(VoxelGrid.FaceUv(p.Normalized()).Face, VoxelGrid.FaceUv(p.Normalized()).U, VoxelGrid.FaceUv(p.Normalized()).V), p.X, p.Y, p.Z, b.Ops, caves: @field);
                        Comprobar.Expect(System.Math.Abs(d), Comprobar.LessThan(0.45));
                    }
                }
                Comprobar.Expect(full, Comprobar.GreaterThan(1000L));
                Comprobar.Expect((double)half / full, Comprobar.LessThan(0.4));
            });
            Comprobar.Test("barrancos de 8–16 u de ancho y 22–40 u de hondo (el fondo se ve desde el aire), a cielo abierto", () =>
            {
                Comprobar.Expect(ravines.Length, Comprobar.GreaterThan(3L));
                long deep = 0;
                foreach ((double Depth, Vector3 From, Vector3 To, double Width) r in ravines)
                {
                    Comprobar.Expect(r.Width, Comprobar.InInclusiveRange(DigCaves.RavineMinWidth, DigCaves.RavineMaxWidth));
                    Comprobar.Expect(r.Depth, Comprobar.LessThanOrEqualTo(DigCaves.RavineMaxDepth));
                    if (r.Depth >= DigCaves.RavineMinDepth)
                    {
                        deep++;
                    }
                    // Ninguno es una zanja: al menos 10 u de hondo.
                    Comprobar.Expect(r.Depth, Comprobar.GreaterThanOrEqualTo(10L));
                }
                // La mayoría llega a su hondura; desde §13.10 también salen en lo
                // bajo (16 u sobre el mar), menos hondos.
                Comprobar.Expect((double)deep / ravines.Length, Comprobar.GreaterThan(0.5));
                foreach ((DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b in bigs)
                {
                    if (b.Ravines.IsEmpty)
                    {
                        continue;
                    }
                    // Arriba, abiertos: esferas de paso que cortan el suelo.
                    var open = b.Ops.Where((DigOp o) => (o.Amount == DigCaves.Passage) && ground(o.Center.Normalized()) - o.Center.Length < 0L);
                    Comprobar.Expect(open, Comprobar.IsNotEmpty);
                }
            });
        });
    }

    public static double _toSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        double t = D.Clamp((double)((p - a).Dot(ab) / ab.Length2), 0.0, 1.0);
        return (a + (ab * t)).DistanceTo(p);
    }

    public static double _median(DartList<double> l)
    {
        var s = D.Build(new DartList<double>(), l10_ =>
        {
            l10_.AddAll(l);
        });
        s.Sort();
        return s[D.DivInt(s.Length, 2)];
    }
}
