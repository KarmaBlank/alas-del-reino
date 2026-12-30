// Traducido de test/features/digging/aplanar_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class AplanarTestLib
{

    /// <summary>
    /// Aplanar al nivel en una ladera (`picar.md` §1.1), en un planeta de
    /// juguete: el suelo natural sube en x con [slope] (en local, y arriba,
    /// cerca del polo de un planeta de radio 12 500).
    /// </summary>
    public static void MainOf()
    {
        const double radius = 12500.0;
        // Suelo natural: radio en función de (x, z) cerca de (0, R, 0).
        double baseAt(Vector3 d, double slope)
        {
            double x = (d.X / d.Y) * radius;
            return radius + x * System.Math.Tan(slope);
        }
        Vector3 point(double x, double z, double r)
        {
            return Vector3.Create(x, radius, z).Normalized() * r;
        }
        double density(Vector3 p, double slope, DartList<DigOp> ops)
        {
            return DigOps.DensityWith(baseAt(p.Normalized(), slope), p.X, p.Y, p.Z, ops);
        }
        double surface(double x, double z, double slope, DartList<DigOp> ops)
        {
            var d = Vector3.Create(x, radius, z).Normalized();
            double b = baseAt(d, slope);
            return DigOps.SurfaceBelow((double r) => DigOps.DensityWith(b, d.X * r, d.Y * r, d.Z * r, ops), b + 3.6, b - 3L).Value;
        }
        // Nivela 4 × 4 u al nivel del centro como un jugador: tajos en una
        // rejilla de 0,7 u sobre la superficie que se ve, primero lo alto
        // (corta) y después lo bajo (rellena), pasadas hasta que queda plano.
        (double Cut, double Dev, double Fill, DartList<DigOp> Ops, long Taps) level(double slope)
        {
            DartList<DigOp> ops = new DartList<DigOp>();
            double plane = surface(0.0, 0.0, slope, ops);
            long taps = 0;
            double cut = 0.0;
            double fill = 0.0;
            double dev = 0.0;
            for (long pass = 0; pass < 4; pass++)
            {
                var spots = D.Build(new DartList<(double, double)>(), l1_ =>
                {
                    for (long i = -3; i <= 3; i++)
                    {
                        for (long j = -3; j <= 3; j++)
                        {
                            l1_.Add((i * 0.7, j * 0.7));
                        }
                    }
                });
                spots.Sort(((double, double) a, (double, double) b) => D.Compare(b.Item1, a.Item1));
                foreach (var it2_ in spots)
                {
                    double x = it2_.Item1;
                    double z = it2_.Item2;
                    double s = surface(x, z, slope, ops);
                    if (System.Math.Abs((s - plane)) < 0.02)
                    {
                        continue;
                    }
                    var op = DigOp.Flat(point(x, z, s), plane);
                    (double Cut, DartMap<DigMaterial, double> CutBy, double Fill) e = DigOps.Exchange(op, (Vector3 p) => density(p, slope, ops), (Vector3 _1) => DigMaterial.Soil);
                    cut += e.Cut;
                    fill += e.Fill;
                    ops.Add(op);
                    taps++;
                }
                dev = 0.0;
                for (long i = -8; i <= 8; i++)
                {
                    for (long j = -8; j <= 8; j++)
                    {
                        double d = System.Math.Abs((surface(i * 0.25, j * 0.25, slope, ops) - plane));
                        dev = System.Math.Max(dev, d);
                    }
                }
                if (dev < 0.03)
                {
                    break;
                }
            }
            return (Cut: cut, Dev: dev, Fill: fill, Ops: ops, Taps: taps);
        }
        Comprobar.Test("una loma de 15° queda plana en 4 × 4 u y corta ≈ lo que rellena", () =>
        {
            (double Cut, double Dev, double Fill, DartList<DigOp> Ops, long Taps) r = level((15L * System.Math.PI) / 180L);
            D.Print(($"15°: {r.Taps} tajos, corta {D.ToStringAsFixed(r.Cut, 2L)} u³, " + $"rellena {D.ToStringAsFixed(r.Fill, 2L)} u³, desnivel " + $"{D.ToStringAsFixed(r.Dev, 3L)} u"));
            Comprobar.Expect(r.Dev, Comprobar.LessThan(0.05));
            Comprobar.Expect(r.Taps, Comprobar.LessThan(120L));
            Comprobar.Expect(System.Math.Abs((r.Cut - r.Fill)), Comprobar.LessThan(0.35 * r.Cut));
        });
        Comprobar.Test(("una loma de 18° aplanada: las 16 celdas de la huerta se aran " + "(granja.md §4.2)"), () =>
        {
            const double slope = 0.3141592653589793;
            (double Cut, double Dev, double Fill, DartList<DigOp> Ops, long Taps) r = level(slope);
            var ops = r.Ops;
            double plane = surface(0.0, 0.0, slope, ops);
            // Las celdas de la base fundada en el centro (0,7 u, como
            // `PlotRules.center`) cuyo centro cae a ≤ 2 − 0,35 u del centro.
            const double c = 0.7;
            long cells = 0;
            for (long i = -2; i <= 1; i++)
            {
                for (long j = -2; j <= 1; j++)
                {
                    var (cx, cz) = PlotRules.Center(i, j);
                    double h(double x, double z)
                    {
                        // El suelo que pregunta la granja: el de la densidad, y que la
                        // física lo encuentre (alguna operación cerca de esa dirección).
                        var d = Vector3.Create(x, radius, z).Normalized();
                        bool near = ops.Any((DigOp o) =>
                        {
                            var r3_ = DigOps.OffAxis(o.X, o.Y, o.Z, d);
                            double along = r3_.Along;
                            double lat2 = r3_.Lat2;
                            return along > 0L && lat2 < (o.Radius + 0.05) * (o.Radius + 0.05);
                        });
                        Comprobar.Expect(near, Comprobar.IsTrue, reason: $"esquina ({D.S(x)}, {D.S(z)}) sin operación");
                        return surface(x, z, slope, ops) - plane;
                    }
                    const double e = 0.35;
                    bool steep = PlotRules.TooSteep(h(cx - e, cz - e), h(cx + e, cz - e), h(cx - e, cz + e), h(cx + e, cz + e));
                    Comprobar.Expect(steep, Comprobar.IsFalse, reason: $"celda ({i}, {j})");
                    cells++;
                }
            }
            Comprobar.Expect(cells, 16L);
            // Sin aplanar, la misma loma es «Muy empinado».
            Comprobar.Expect(PlotRules.TooSteep(0.0, c * System.Math.Tan(slope), 0.0, c * System.Math.Tan(slope)), Comprobar.IsTrue);
        });
        Comprobar.Test(("cerca de una operación: la cuenta en 32 bits no se pierde a radio " + "12 500 (picar.md §6)"), () =>
        {
            var rnd = new DartRandom(7L);
            for (long k = 0; k < 500; k++)
            {
                // Un punto en el suelo y una dirección a ≤ 1 u de él.
                var p = Vector3.Create(rnd.NextDouble() * 2L - 1L, rnd.NextDouble() * 2L - 1L, rnd.NextDouble() * 2L - 1L).Normalized();
                p.Scale(radius);
                var off = Vector3.Create(rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5);
                var q = p + off;
                var d = q.Normalized();
                var pu = p.Normalized();
                double lat = (q.Normalized() - pu).Length * radius;
                var r4_ = DigOps.OffAxis(p.X, p.Y, p.Z, d);
                double along = r4_.Along;
                double lat2 = r4_.Lat2;
                Comprobar.Expect(along, Comprobar.CloseTo(radius, 0.01));
                Comprobar.Expect(System.Math.Sqrt(lat2), Comprobar.CloseTo(lat, 0.01));
            }
        });
        Comprobar.Test("solo cortar no sube el suelo", () =>
        {
            const double slope = 0.25;
            var c = point(0.0, 0.0, baseAt(Vector3.Create(0.0, 1.0, 0.0), slope));
            var op = DigOp.Flat(c, c.Length - 0.2, fill: false);
            Comprobar.Expect(op.Kind, DigOpKind.FlatCut);
            (double Cut, DartMap<DigMaterial, double> CutBy, double Fill) e = DigOps.Exchange(op, (Vector3 p) => density(p, slope, new DartList<DigOp>()), (Vector3 _1) => DigMaterial.Soil);
            Comprobar.Expect(e.Fill, 0L);
            Comprobar.Expect(e.Cut, Comprobar.GreaterThan(0L));
            // El código se guarda y vuelve.
            Comprobar.Expect(DigOp.FromList(op.ToList()), op);
        });
        Comprobar.Test("lo aplanado de una loma es tierra, y picar hondo vuelve a la piedra", () =>
        {
            var top = BiomePalette.Hills;
            var flatTop = DigRules.FlatTop(Biome.Hills, top);
            Comprobar.Expect(flatTop, DigMaterial.Soil);
            DigMaterial nat(long d)
            {
                return DigRules.Layer(Biome.Hills, top, d);
            }
            const double @base = 12500.0;
            // Aplanado 0,4 u más abajo del suelo natural.
            var op = DigOp.Flat(Vector3.Create(0.0, @base, 0.0), @base - 0.4);
            (bool Added, double Dug, DigMaterial M) just = DigOps.MaterialWith(0.0, @base - 0.45, 0.0, @base, DartList<DigOp>.Of(new DigOp[] { op }), nat, flatTop);
            Comprobar.Expect(just.M, DigMaterial.Soil);
            (bool Added, double Dug, DigMaterial M) deep = DigOps.MaterialWith(0.0, @base - 0.9, 0.0, @base, DartList<DigOp>.Of(new DigOp[] { op }), nat, flatTop);
            Comprobar.Expect(deep.M, DigMaterial.Stone);
            // Sin operaciones: pasto arriba, 2 de tierra, piedra.
            Comprobar.Expect(nat(0L), DigMaterial.Sod);
            Comprobar.Expect(nat(2L), DigMaterial.Soil);
            Comprobar.Expect(nat(3L), DigMaterial.Stone);
        });
        Comprobar.Test("la piedra del pico es la de la roca del terreno, no casi blanca", () =>
        {
            var (r, g, b) = DigRules.Color(DigMaterial.Stone, BiomePalette.Hills);
            Comprobar.Expect(System.Math.Max(r, System.Math.Max(g, b)), Comprobar.LessThan(0.25));
        });
        Comprobar.Test("un pedazo suelto chico lejos del borde no se emite", () =>
        {
            // Dos pedazos: uno grande que toca el borde (celda 0) y un triángulo
            // suelto en el medio.
            const long nc = 17;
            DartList<long> cells = new DartList<long>();
            DartList<long> idx = new DartList<long>();
            // Grande: una tira de 30 triángulos desde la celda 0.
            for (long k = 0; k < 32; k++)
            {
                cells.AddAll(DartList<long>.Of(new long[] { D.Mod(k, 16), 5L }));
            }
            for (long k = 0; k < 30; k++)
            {
                idx.AddAll(DartList<long>.Of(new long[] { k, k + 1, k + 2 }));
            }
            // Suelto: 3 vértices en la celda (8, 8).
            for (long k = 0; k < 3; k++)
            {
                cells.AddAll(DartList<long>.Of(new long[] { 8L, 8L }));
            }
            idx.AddAll(DartList<long>.Of(new long[] { 32L, 33L, 34L }));
            DigChunkMesherLib.DropLooseTriangles(idx, 35L, cells, nc);
            Comprobar.Expect(idx.Length, 90L);
            Comprobar.Expect(idx.Contains(33L), Comprobar.IsFalse);
        });
    }
}
