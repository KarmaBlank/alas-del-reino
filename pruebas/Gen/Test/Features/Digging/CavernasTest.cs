// Traducido de test/features/digging/cavernas_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CavernasTestLib
{

    /// <summary>Cavernas con agua, cascada y flores (`picar.md` §15.3).</summary>
    public static void MainOf()
    {
        // Salas como las del juego: elipsoides aplanados de 2–6 u de ancho.
        DartList<DigOp> halls(long n)
        {
            var r = new DartRandom(3L);
            var wide = D.Build(new DartList<double>(), l1_ =>
            {
                for (long k = 0; k < n; k++)
                {
                    l1_.Add(2.04 + r.NextDouble() * 3.96);
                }
            });
            return D.Build(new DartList<DigOp>(), l2_ =>
            {
                for (long k = 0; k < n; k++)
                {
                    l2_.Add(DigOp.Carve(Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5).Normalized() * (12500L - 6.0), radius: wide[k], rise: DigCaves.RiseFor(wide[k])));
                }
            });
        }
        Comprobar.Test(("la caverna no es una esfera: lóbulos, techo desigual y columnas " + "que no tapan la cascada ni pisan flores"), () =>
        {
            long columns = 0;
            foreach (var h in halls(120L))
            {
                var up = h.Center.Normalized();
                var (e1, _) = CavernDecor.Axes(up);
                var entrance = e1;
                var shape = DigCaves.HallShape(h, entrance);
                Comprobar.Expect(DigCaves.HallShape(h, entrance).Length, shape.Length);
                var carves = shape.Where((DigOp o) => o.Kind == DigOpKind.Carve).ToList();
                var adds = shape.Where((DigOp o) => o.Kind == DigOpKind.Add).ToList();
                // Al menos 3 lóbulos o cúpulas, ninguno confundible con una sala.
                Comprobar.Expect(carves.Length, Comprobar.GreaterThanOrEqualTo(3L));
                foreach (var o in carves)
                {
                    Comprobar.Expect(CavernDecor.IsHall(o), Comprobar.IsFalse);
                    Comprobar.Expect(o.Center.DistanceTo(h.Center), Comprobar.LessThan(h.Radius * 1.4));
                }
                // Alguna cúpula sube el techo (desigual).
                Comprobar.Expect(carves.Any((DigOp o) => (o.Center - h.Center).Dot(up) + o.Radius > h.Rise * 1.02), Comprobar.IsTrue);
                if (adds.IsNotEmpty)
                {
                    columns++;
                }
                var d = CavernDecor.Of(h, entrance: entrance, shape: shape);
                // La cascada cae por aire de la sala: ni en un lóbulo que la corte
                // (salvo arriba, en la grieta) ni en una columna.
                foreach (var p in d.Fall.Skip(2L))
                {
                    foreach (var o in adds)
                    {
                        Comprobar.Expect(p.DistanceTo(o.Center), Comprobar.GreaterThan(o.Radius * 0.8));
                    }
                }
                if (d.Fall.IsNotEmpty)
                {
                    // La grieta de arriba, en la roca: fuera de la sala y de su forma.
                    Comprobar.Expect(h.CarveDistance(((Vector3)(object)d.Fall.First).X, ((Vector3)(object)d.Fall.First).Y, ((Vector3)(object)d.Fall.First).Z), Comprobar.GreaterThan(0L));
                    foreach (var o in carves)
                    {
                        Comprobar.Expect(((Vector3)(object)d.Fall.First).DistanceTo(o.Center), Comprobar.GreaterThan(o.Radius));
                    }
                }
                foreach ((Vector3 At, Vector3 Up) f in d.Flowers)
                {
                    foreach (var o in adds)
                    {
                        Comprobar.Expect(f.At.DistanceTo(o.Center), Comprobar.GreaterThan(o.Radius));
                    }
                }
            }
            Comprobar.Expect(columns, Comprobar.GreaterThan(100L));
        });
        Comprobar.Test("igual por semilla (el centro de la sala)", () =>
        {
            var h = ((DigOp)(object)halls(1L).First);
            var a = CavernDecor.Of(h);
            var b = CavernDecor.Of(h);
            Comprobar.Expect((a.Pool is { } t3_ ? t3_.Radius : default(double?)), (b.Pool is { } t4_ ? t4_.Radius : default(double?)));
            Comprobar.Expect(a.Flowers.Map(((Vector3 At, Vector3 Up) f) => f.At.X), b.Flowers.Map(((Vector3 At, Vector3 Up) f) => f.At.X));
        });
        Comprobar.Test("~70 % de las salas tiene poza; 6–10 flores; todo adentro", () =>
        {
            var hs = halls(200L);
            long pools = 0;
            foreach (var h in hs)
            {
                Comprobar.Expect(CavernDecor.IsHall(h), Comprobar.IsTrue);
                var d = CavernDecor.Of(h);
                Comprobar.Expect(d.Flowers.Length, Comprobar.InInclusiveRange(6L, 10L));
                foreach ((Vector3 At, Vector3 Up) f in d.Flowers)
                {
                    // En el piso: adentro de la sala, pegada a su pared de abajo.
                    double dist = h.CarveDistance(f.At.X, f.At.Y, f.At.Z);
                    Comprobar.Expect(dist, Comprobar.LessThan(0L));
                    Comprobar.Expect(dist, Comprobar.GreaterThan((-0.1) * h.Rise));
                    Comprobar.Expect((f.At - h.Center).Dot(h.Center.Normalized()), Comprobar.LessThan(0L));
                    Comprobar.Expect(f.Up.Dot(h.Center.Normalized()), Comprobar.GreaterThan(0.5));
                }
                (Vector3 Center, double Radius)? p = d.Pool;
                if (p is null)
                {
                    Comprobar.Expect(d.Fall, Comprobar.IsEmpty);
                    continue;
                }
                pools++;
                var bottom = h.Center - (h.Center.Normalized() * h.Rise);
                Comprobar.Expect(p.Value.Center.DistanceTo(bottom), Comprobar.CloseTo(CavernDecor.PoolLevel * h.Rise, 1e-3));
                // La cascada cae a plomo (cada punto más abajo que el anterior)
                // desde una grieta del techo (el primero, en la roca), por el aire
                // de la sala, y termina adentro de la poza.
                var f0 = ((Vector3)(object)d.Fall.First);
                Comprobar.Expect(h.CarveDistance(f0.X, f0.Y, f0.Z), Comprobar.GreaterThan(0L));
                long inRock = 0;
                for (long i = 1; i < d.Fall.Length; i++)
                {
                    var q = d.Fall[i];
                    if (h.CarveDistance(q.X, q.Y, q.Z) >= 0L)
                    {
                        inRock++;
                    }
                    Comprobar.Expect(d.Fall[i].Length, Comprobar.LessThan(d.Fall[i - 1].Length));
                }
                Comprobar.Expect(inRock, Comprobar.LessThanOrEqualTo(1L));
                Comprobar.Expect(((Vector3)(object)d.Fall.Last).Length, Comprobar.CloseTo(p.Value.Center.Length, 1e-3));
                Comprobar.Expect(((Vector3)(object)d.Fall.Last).DistanceTo(p.Value.Center), Comprobar.LessThan(p.Value.Radius * 0.95));
                Comprobar.Expect(((Vector3)(object)d.Fall.First).DistanceTo(((Vector3)(object)d.Fall.Last)), Comprobar.GreaterThan(System.Math.Max(2.0, 1.4 * h.Rise)));
                Comprobar.Expect(d.FallWidth, Comprobar.InInclusiveRange(0.9, 1.4));
                // Las mallas salen y no tienen índices fuera de rango.
                foreach (var m in DartList<CavernMesh>.Of(new CavernMesh[] { CavernMeshes.Pool(d), CavernMeshes.Fall(d) }))
                {
                    long n = D.DivInt(m.Positions.Length, 3);
                    Comprobar.Expect(D.Wide(m.Indices).Every((long i) => i < n), Comprobar.IsTrue);
                    Comprobar.Expect(m.Colors.Length, n * 4);
                }
            }
            Comprobar.Expect((double)pools / hs.Length, Comprobar.InInclusiveRange(0.6, 0.8));
        });
        Comprobar.Test("los túneles no son sala; ~1 de cada 5 esferas lleva flor", () =>
        {
            var r = new DartRandom(8L);
            var tunnel = D.Build(new DartList<DigOp>(), l5_ =>
            {
                for (long k = 0; k < 400; k++)
                {
                    l5_.Add(DigOp.Carve(Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5).Normalized() * (12500L - 5.0), radius: 1.2 + r.NextDouble() * 0.6));
                }
            });
            Comprobar.Expect(tunnel.Any(CavernDecor.IsHall), Comprobar.IsFalse);
            var plants = CaveGlow.Plants(tunnel, open: new DartSet<DigOp>(), carved: new DartList<DigOp>());
            long flowers = plants.Where((ResourceNode p) => p.Species == GlowSpecies.CaveFlower.Index).Length;
            Comprobar.Expect((double)flowers / tunnel.Length, Comprobar.InInclusiveRange(0.13, 0.27));
            // Ids únicos (los hongos y las flores no chocan).
            Comprobar.Expect(plants.Map((ResourceNode p) => p.Id).ToSet().Length, plants.Length);
        });
        Comprobar.Test("la cascada se abre al caer, con borde irregular y salpicaduras", () =>
        {
            long @checked = 0;
            foreach (var h in halls(40L))
            {
                var d = CavernDecor.Of(h);
                if (d.Pool is null)
                {
                    continue;
                }
                @checked++;
                var m = CavernMeshes.Fall(d);
                long cols = CavernMeshes.FallColumns;
                long rows = d.Fall.Length;
                Vector3 at(long i)
                {
                    return Vector3.Create((double)m.Positions[i * 3], (double)m.Positions[i * 3 + 1], (double)m.Positions[i * 3 + 2]);
                }
                double width(long row)
                {
                    return at(row * cols).DistanceTo(at(row * cols + cols - 1));
                }
                // Abajo más del doble de ancha que arriba.
                Comprobar.Expect(width(rows - 1), Comprobar.GreaterThan(width(0L) * 2L));
                // El borde no es una recta: el ancho no crece parejo fila a fila.
                DartList<double> steps = new DartList<double>();
                for (long i = 1; i < rows; i++)
                {
                    steps.Add(width(i) - width(i - 1));
                }
                double mean = steps.Reduce((double a, double b) => a + b) / steps.Length;
                double spread = steps.Map((double s) => System.Math.Abs((s - mean))).Reduce(System.Math.Max);
                Comprobar.Expect(spread, Comprobar.GreaterThan(0.02));
                // Niebla y salpicaduras (color.g = 1) al pie.
                long puffs = 0;
                for (long i = 0; i < (D.DivInt(m.Colors.Length, 4)); i++)
                {
                    if ((double)m.Colors[i * 4 + 1] == 1)
                    {
                        puffs++;
                    }
                }
                Comprobar.Expect(puffs, (CavernMeshes.MistCards + CavernMeshes.Splashes) * 4);
            }
            Comprobar.Expect(@checked, Comprobar.GreaterThan(15L));
        });
        Comprobar.Test("en la pared de la cueva la mena asoma en puntos aislados", () =>
        {
            var r = new DartRandom(5L);
            long shown = 0;
            const long n = 40000;
            for (long k = 0; k < n; k++)
            {
                double x = r.NextDouble() * 50L;
                double y = 12500L + r.NextDouble() * 10L;
                double z = r.NextDouble() * 50L;
                bool a = DigOres.WallSpeck(x, y, z);
                Comprobar.Expect(DigOres.WallSpeck(x, y, z), a);
                if (a)
                {
                    shown++;
                }
            }
            // Escasos: ~4 % del volumen (una esfera de 0,24 u en 7 de cada 10
            // celdas de 1 u, `cuevas_v2.md` §9).
            Comprobar.Expect((double)shown / n, Comprobar.InInclusiveRange(0.025, 0.06));
            // En una pared plana con vértices cada 0,15 u: manchas de 1–12
            // vértices, nunca franjas, y separadas.
            const double step = 0.15;
            const long side = 200;
            var on = DartList<DartList<bool>>.Generate(side, (long i) => DartList<bool>.Generate(side, (long j) => DigOres.WallSpeck(i * step, 12503.3, j * step)));
            var seen = DartList<DartList<bool>>.Generate(side, (long _1) => DartList<bool>.Filled(side, false));
            long spots = 0;
            long biggest = 0;
            for (long i = 0; i < side; i++)
            {
                for (long j = 0; j < side; j++)
                {
                    if ((!on[i][j]) || seen[i][j])
                    {
                        continue;
                    }
                    spots++;
                    long size = 0;
                    var stack = DartList<(long, long)>.Of(new (long, long)[] { (i, j) });
                    seen[i][j] = true;
                    while (stack.IsNotEmpty)
                    {
                        var (a, b) = stack.RemoveLast();
                        size++;
                        foreach (var it6_ in DartList<(long, long)>.Of(new (long, long)[]
                        {
                            (1L, 0L),
                            (-1L, 0L),
                            (0L, 1L),
                            (0L, -1L),
                            (1L, 1L),
                            (1L, -1L),
                            (-1L, 1L),
                            (-1L, -1L),
                        }))
                        {
                            long da = it6_.Item1;
                            long db = it6_.Item2;
                            long p = a + da;
                            long q = b + db;
                            if (p < 0 || q < 0 || p >= side || q >= side)
                            {
                                continue;
                            }
                            if ((!on[p][q]) || seen[p][q])
                            {
                                continue;
                            }
                            seen[p][q] = true;
                            stack.Add((p, q));
                        }
                    }
                    biggest = System.Math.Max(biggest, size);
                }
            }
            double area = (side * step) * (side * step);
            Comprobar.Expect(biggest, Comprobar.LessThanOrEqualTo(12L));
            Comprobar.Expect(spots / area, Comprobar.InInclusiveRange(0.08, 0.5));
        });
        Comprobar.Test("la piedra de la pared varía de tono, igual en todas las PCs", () =>
        {
            var r = new DartRandom(9L);
            double lo = 9.0;
            double hi = 0.0;
            for (long k = 0; k < 2000; k++)
            {
                double x = r.NextDouble() * 30L;
                double z = r.NextDouble() * 30L;
                var (a, b, c) = DigOres.WallShade(x, 12495.0, z);
                Comprobar.Expect(DigOres.WallShade(x, 12495.0, z), (a, b, c));
                lo = System.Math.Min(lo, b);
                hi = System.Math.Max(hi, b);
                Comprobar.Expect(a, Comprobar.CloseTo(b, 0.11));
                Comprobar.Expect(c, Comprobar.CloseTo(b, 0.11));
            }
            Comprobar.Expect(lo, Comprobar.LessThan(0.8));
            Comprobar.Expect(hi, Comprobar.GreaterThan(1.2));
        });
        Comprobar.Test("la cascada cae enfrente de la entrada del túnel", () =>
        {
            foreach (var h in halls(60L))
            {
                var up = h.Center.Normalized();
                var (e1, e2) = CavernDecor.Axes(up);
                var entrance = ((e1 * 0.6) + (e2 * 0.8));
                entrance.Normalize();
                // El túnel: una esfera fuera de la sala hacia la entrada, y otra
                // adentro (se salta).
                var natural = DartList<DigOp>.Of(new DigOp[]
                {
                    DigOp.Carve(h.Center + (entrance * (h.Radius + 1.5)), radius: 1.4),
                    DigOp.Carve(h.Center + (entrance * (h.Radius * 0.5)), radius: 1.4),
                    h,
                });
                var got = CavernDecor.EntranceOf(natural, h);
                Comprobar.Expect(got.Dot(entrance), Comprobar.CloseTo(1L, 1e-3));
                var d = CavernDecor.Of(h, entrance: got);
                var plain = CavernDecor.Of(h);
                // Las flores no cambian.
                Comprobar.Expect(d.Flowers.Map(((Vector3 At, Vector3 Up) f2) => f2.At.X), plain.Flowers.Map(((Vector3 At, Vector3 Up) f2) => f2.At.X));
                if (d.Pool is null)
                {
                    continue;
                }
                var f = ((Vector3)(object)d.Fall.Last) - h.Center;
                f.Sub(up * f.Dot(up));
                f.Normalize();
                Comprobar.Expect(f.Dot(-entrance), Comprobar.GreaterThan(System.Math.Cos(CavernDecor.FallSpread) - 1e-3));
            }
        });
        Comprobar.Test("picar la sala seca su agua", () =>
        {
            var h = ((DigOp)(object)halls(1L).First);
            var d = CavernDecor.Of(h);
            Comprobar.Expect(d.TouchedBy(DartList<DigOp>.Of(new DigOp[] { DigOp.Carve((h.Center * 1.0) + Vector3.Create(0.0, 0.0, 0.0)) })), Comprobar.IsTrue);
            Comprobar.Expect(d.TouchedBy(DartList<DigOp>.Of(new DigOp[] { DigOp.Carve(h.Center + Vector3.Create(0.0, 0.0, 20.0)) })), Comprobar.IsFalse);
        });
        Comprobar.Test("la flor de cueva brilla siempre, violeta, con halo chico", () =>
        {
            Comprobar.Expect(GlowSpecies.CaveFlower.AlwaysOn, Comprobar.IsTrue);
            Comprobar.Expect(GlowSpecies.CaveFlower.Halo, Comprobar.LessThan(0.5));
            Comprobar.Expect(GlowSpecies.CaveFlower.Bright, Comprobar.GreaterThan(1L));
            // El hongo de cueva, halo a la mitad (`cuevas_v2.md` §7); la flor, menos.
            Comprobar.Expect(GlowSpecies.CaveMushroom.Halo, 0.5);
            Comprobar.Expect(GlowSpecies.CaveFlower.Halo, Comprobar.LessThan(GlowSpecies.CaveMushroom.Halo));
            Comprobar.Expect(GlowSpecies.CaveFlower.Label, "Flor de cueva");
            var g = GlowSpecies.CaveFlower.Glow;
            Comprobar.Expect(g.Z, Comprobar.GreaterThan(g.Y));
        });
        Comprobar.Test("cada caverna tiene racimos de hongos que alumbran (picar.md §16)", () =>
        {
            var hs = halls(30L);
            var plants = CaveGlow.Plants(hs);
            long lit = 0;
            foreach (var h in hs)
            {
                var mine = D.Build(new DartList<ResourceNode>(), l7_ =>
                {
                    foreach (var p in plants)
                    {
                        if ((p.Species == GlowSpecies.CaveMushroom.Index) && p.Base.DistanceTo(h.Center) < h.Radius + 0.5)
                        {
                            l7_.Add(p);
                        }
                    }
                });
                // Sobre el piso de la sala.
                foreach (var p in mine)
                {
                    Comprobar.Expect(System.Math.Abs(h.CarveDistance(p.Base.X, p.Base.Y, p.Base.Z)), Comprobar.LessThan(0.15));
                }
                var clusters = GlowLights.Cluster(D.Build(new DartList<(Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)>(), l8_ =>
                {
                    foreach (var p in mine)
                    {
                        l8_.Add((Base: p.Base, Id: p.Id, Scale: p.Scale, Species: GlowSpecies.Of(p.Species), Up: p.Up));
                    }
                }));
                // Cada racimo, una luz de cueva (siempre encendida).
                Comprobar.Expect(clusters.Every((GlowCluster c) => c.AlwaysOn), Comprobar.IsTrue);
                if (clusters.Length >= 2)
                {
                    lit++;
                }
            }
            Comprobar.Expect(lit, Comprobar.GreaterThanOrEqualTo(hs.Length * 0.8));
        });
    }
}
