// Traducido de test/features/digging/phreatic_gallery_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class PhreaticGalleryTestLib
{

    /// <summary>`cuevas_v3.md` §4 y §7, etapa 2: la galería freática.</summary>
    public static void MainOf()
    {
        double sea = new PlanetConfig(seed: 42L).Radius;
        var geo = new CaveGeology(42L, sea);
        var o = VoxelGrid.Direction(0L, 0.12, -0.3) * (sea - 25L);
        var gal = new PhreaticGallery(geo, o.X, o.Y, o.Z);
        Vector3 world(double x, double y, double up)
        {
            var e1 = Vector3.Create(gal.E1.Item1, gal.E1.Item2, gal.E1.Item3);
            var e2 = Vector3.Create(gal.E2.Item1, gal.E2.Item2, gal.E2.Item3);
            var u = Vector3.Create(gal.Up.Item1, gal.Up.Item2, gal.Up.Item3);
            return o + (e1 * x) + (e2 * y) + (u * up);
        }
        // Cuánto subir desde el eje (a la altura del origen) hasta el techo.
        double toCeiling(double ax, double ay)
        {
            var p = world(ax, ay, 0.0);
            return gal.Ceiling - geo.StrataHeight(p.X, p.Y, p.Z);
        }
        // Puntos al azar dentro de 6 u del eje.
        DartList<Vector3> near(long n)
        {
            var r = new DartRandom(3L);
            DartList<Vector3> @out = new DartList<Vector3>();
            while (@out.Length < n)
            {
                long i = r.NextInt(gal.Axis.Length);
                var (ax, ay) = gal.Axis[i];
                var p = world(ax + r.NextDouble() * 12L - 6L, ay + r.NextDouble() * 12L - 6L, toCeiling(ax, ay) + r.NextDouble() * 10L - 7L);
                @out.Add(p);
            }
            return @out;
        }
        Comprobar.Test("el techo es el plano del estrato duro, sobre uno blando", () =>
        {
            Comprobar.Expect(geo.IsHard(gal.CeilingLayer), Comprobar.IsTrue);
            Comprobar.Expect(geo.IsHard(gal.CeilingLayer - 1), Comprobar.IsFalse);
            // Sobre el eje, subiendo desde el aire: la pared está donde la altura
            // estratigráfica llega al techo. Sin facetas, ± 0,05 u; con las
            // facetas suaves del techo (≤ 8°), casi todo a ≤ 0,3 u y los bloques
            // desprendidos junto a las diaclasas, más arriba.
            double roofAt(double ax, double ay, System.Func<double, double, double, double> d)
            {
                double top = toCeiling(ax, ay);
                double up = top - 0.3;
                var p = world(ax, ay, up);
                // Bajar hasta el aire.
                while (d(p.X, p.Y, p.Z) > 0L && up > top - 6L)
                {
                    up -= 0.1;
                    p = world(ax, ay, up);
                }
                if (up <= top - 6L)
                {
                    return DartDouble.Nan;
                }
                while (d(p.X, p.Y, p.Z) < 0L)
                {
                    up += 0.02;
                    p = world(ax, ay, up);
                }
                return geo.StrataHeight(p.X, p.Y, p.Z) - gal.Ceiling;
            }
            double worst = 0.0;
            long near2 = 0;
            long n = 0;
            foreach (var it1_ in gal.Axis.Skip(2L).Take(gal.Axis.Length - 4))
            {
                double ax = it1_.Item1;
                double ay = it1_.Item2;
                double @base = roofAt(ax, ay, (double x, double y, double z) => gal.EvaluateBase(x, y, z).Distance);
                if (double.IsNaN(@base))
                {
                    continue;
                }
                worst = System.Math.Max(worst, System.Math.Abs(@base));
                double f = roofAt(ax, ay, gal.Distance);
                n++;
                if (System.Math.Abs(f) <= 0.3)
                {
                    near2++;
                }
            }
            Comprobar.Expect(worst, Comprobar.LessThan(0.05));
            D.Print($"techo facetado: {D.ToStringAsFixed(((double)(100 * near2) / n), 1L)} % a ≤ 0,3 u");
            Comprobar.Expect((double)near2 / n, Comprobar.GreaterThan(0.75));
        });
        Comprobar.Test("la sección es ancha y baja: 3–6 u de ancho medio, 0,4–0,7 de alto", () =>
        {
            Comprobar.Expect(gal.Ratio, Comprobar.InInclusiveRange(0.4, 0.7));
            Comprobar.Expect(gal.BaseWidth, Comprobar.InInclusiveRange(3.0, 6.0));
            for (double v = 0.0; v < gal.Length; v += 2L)
            {
                Comprobar.Expect(gal.WidthAt(v) / gal.BaseWidth, Comprobar.InInclusiveRange(0.79, 1.21));
            }
            // Hay aire de verdad a lo largo de todo el eje (salvo en las tapas).
            long air = 0;
            var inner = gal.Axis.Sublist(1L, gal.Axis.Length - 1);
            foreach (var it2_ in inner)
            {
                double ax = it2_.Item1;
                double ay = it2_.Item2;
                double top = toCeiling(ax, ay);
                for (double up = top - 6L; up < top + 1L; up += 0.1)
                {
                    var p = world(ax, ay, up);
                    if (gal.Distance(p.X, p.Y, p.Z) < (-0.3))
                    {
                        air++;
                        break;
                    }
                }
            }
            Comprobar.Expect(air, inner.Length);
        });
        Comprobar.Test("el piso es sedimento plano y hay bloques caídos", () =>
        {
            // Bajando por el eje desde el medio del aire, el piso aparece a la
            // misma altura estratigráfica bajo el techo (−0,75 H, ± 0,05 u) y es
            // sedimento (salvo donde hay un bloque).
            long flat = 0;
            long n = 0;
            foreach (var it3_ in gal.Axis.Skip(2L).Take(gal.Axis.Length - 4))
            {
                double ax = it3_.Item1;
                double ay = it3_.Item2;
                double top = toCeiling(ax, ay);
                double up = top - 0.5;
                var p = world(ax, ay, up);
                while (gal.Distance(p.X, p.Y, p.Z) < 0L && up > top - 12L)
                {
                    up -= 0.01;
                    p = world(ax, ay, up);
                }
                if (gal.SurfaceAt(p.X, p.Y, p.Z) != GallerySurface.Sediment)
                {
                    continue;
                }
                n++;
                (double A, double B, double T) l = gal.Local(p.X, p.Y, p.Z);
                double want = gal.FloorAt(gal.AlongOf(l.A, l.B));
                double got = geo.StrataHeight(p.X, p.Y, p.Z) - gal.Ceiling;
                if (System.Math.Abs((got - want)) < 0.05)
                {
                    flat++;
                }
            }
            Comprobar.Expect(n, Comprobar.GreaterThan(D.DivInt(gal.Axis.Length, 2)));
            Comprobar.Expect((double)flat / n, Comprobar.GreaterThan(0.97));
            Comprobar.Expect(gal.Blocks, Comprobar.IsNotEmpty);
            foreach ((double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half) b in gal.Blocks)
            {
                Comprobar.Expect(b.Half.Item1, Comprobar.InInclusiveRange(PhreaticGallery.BlockMin, PhreaticGallery.BlockMax));
            }
        });
        Comprobar.Test("las paredes van en escalón: las láminas blandas se retraen", () =>
        {
            // El retroceso a lo largo de la altura: hay repisas (cambios de
            // ≥ 0,15 u entre láminas) y la pendiente nunca pasa de 0,33.
            long steps = 0;
            double worst = 0.0;
            double? prev = default;
            for (double h = gal.Ceiling - 6L; h < gal.Ceiling; h += 0.01)
            {
                double r = gal.RecessAt(h);
                if (prev is not null)
                {
                    worst = System.Math.Max(worst, System.Math.Abs((r - prev.Value)) / 0.01);
                }
                prev = r;
            }
            for (double h = gal.Ceiling - 12L; h < gal.Ceiling; h += 0.6)
            {
                if (System.Math.Abs((gal.RecessAt(h + 0.6) - gal.RecessAt(h))) >= 0.15)
                {
                    steps++;
                }
            }
            Comprobar.Expect(worst, Comprobar.LessThanOrEqualTo(PhreaticGallery.RecessSlope + 1e-6));
            Comprobar.Expect(steps, Comprobar.GreaterThanOrEqualTo(3L));
        });
        Comprobar.Test("irregular: el ancho varía ±35 % y no se ve el fondo a más de 25 u", () =>
        {
            // El ancho del aire a media altura, a lo largo de la curva.
            DartList<double> widths = new DartList<double>();
            for (double x = -40.0; x <= 40L; x += 0.5)
            {
                double mid = gal.FloorAt(x) / 2L;
                double lo = DartDouble.Nan;
                double hi = DartDouble.Nan;
                for (double lat = -6.0; lat < 6L; lat += 0.05)
                {
                    (double, double, double) p = gal.OnCurve(x, lat, mid).P;
                    if (gal.Distance(p.Item1, p.Item2, p.Item3) < 0L)
                    {
                        if (double.IsNaN(lo))
                        {
                            lo = lat;
                        }
                        hi = lat;
                    }
                }
                if (!double.IsNaN(lo))
                {
                    widths.Add(hi - lo);
                }
            }
            widths.Sort();
            double p05 = widths[D.Floor((widths.Length * 0.05))];
            double p95 = widths[D.Floor((widths.Length * 0.95))];
            double med = widths[D.DivInt(widths.Length, 2)];
            D.Print(($"ancho: p5 {D.ToStringAsFixed(p05, 2L)}, mediana " + $"{D.ToStringAsFixed(med, 2L)}, p95 {D.ToStringAsFixed(p95, 2L)}"));
            Comprobar.Expect(p95 / p05, Comprobar.GreaterThan(1.5));
            // ±35 % o más entre extremos
            // La vista: desde el eje, a lo largo de la tangente, a media altura.
            long blind = 0;
            long n = 0;
            for (double x = -35.0; x <= 10L; x += 2.5)
            {
                ((double, double, double) P, (double, double, double) Side, (double, double, double) Tangent) at = gal.OnCurve(x, 0.0, gal.FloorAt(x) / 2L);
                bool hit = false;
                for (double r = 0.0; r < 25L; r += 0.1)
                {
                    (double, double, double) q = (at.P.Item1 + at.Tangent.Item1 * r, at.P.Item2 + at.Tangent.Item2 * r, at.P.Item3 + at.Tangent.Item3 * r);
                    if (gal.Distance(q.Item1, q.Item2, q.Item3) > 0L)
                    {
                        hit = true;
                        break;
                    }
                }
                n++;
                if (hit)
                {
                    blind++;
                }
            }
            Comprobar.Expect((double)blind / n, Comprobar.GreaterThanOrEqualTo(0.8));
            // Las curvas: el giro del rumbo entre un extremo y el siguiente.
            DartList<double> turns = new DartList<double>();
            DartList<double> gaps = new DartList<double>();
            double heading(double x)
            {
                return System.Math.Atan(gal.Meander.Eval(x).Item2);
            }
            double last = (-gal.Length) / 2L;
            double lastH = heading(last);
            double prevD = 0.0;
            for (double x = ((-gal.Length) / 2L) + 0.25; x < (gal.Length / 2L); x += 0.25)
            {
                double dh = heading(x) - heading(x - 0.25);
                if ((prevD != 0) && (D.Sign(dh) != D.Sign(prevD)))
                {
                    turns.Add((System.Math.Abs((heading(x) - lastH)) * 180L) / System.Math.PI);
                    gaps.Add(x - last);
                    last = x;
                    lastH = heading(x);
                }
                prevD = dh;
            }
            D.Print(($"curvas: {D.S(turns.Map((double t) => D.Round(t)).ToList())}° cada " + $"{D.S(gaps.Map((double g) => D.Round(g)).ToList())} u"));
            // El primero va desde la punta, no desde otra curva.
            turns.RemoveAt(0L);
            gaps.RemoveAt(0L);
            long big = turns.Where((double t) => t >= 15L).Length;
            Comprobar.Expect((double)big / turns.Length, Comprobar.GreaterThanOrEqualTo(0.6));
            Comprobar.Expect(turns.Reduce(System.Math.Max), Comprobar.LessThanOrEqualTo(45L));
        });
        Comprobar.Test("es un SDF: |∇| entre 0,9 y 1,1 en el 99 % cerca de la pared", () =>
        {
            long ok = 0;
            long n = 0;
            // Paso chico: con 0,01 la diferencia cruza las aristas de las uniones.
            const double e = 0.002;
            foreach (var p in near(20000L))
            {
                double d = gal.Distance(p.X, p.Y, p.Z);
                if (System.Math.Abs(d) > 3L)
                {
                    continue;
                }
                double gx = gal.Distance(p.X + e, p.Y, p.Z) - gal.Distance(p.X - e, p.Y, p.Z);
                double gy = gal.Distance(p.X, p.Y + e, p.Z) - gal.Distance(p.X, p.Y - e, p.Z);
                double gz = gal.Distance(p.X, p.Y, p.Z + e) - gal.Distance(p.X, p.Y, p.Z - e);
                double g = System.Math.Sqrt(gx * gx + gy * gy + gz * gz) / (2L * e);
                if (g >= 0.9 && g <= 1.1)
                {
                    ok++;
                }
                n++;
            }
            D.Print($"|∇| en rango: {D.ToStringAsFixed(((double)(100 * ok) / n), 2L)} % de {n}");
            Comprobar.Expect((double)ok / n, Comprobar.GreaterThanOrEqualTo(0.99));
        });
        Comprobar.Test("costo por punto", () =>
        {
            var ps = near(20000L);
            foreach (var p in ps.Take(2000L))
            {
                gal.Distance(p.X, p.Y, p.Z);
            }
            var sw = new DartStopwatch();
            sw.Start();
            double acc = 0.0;
            foreach (var p in ps)
            {
                acc += gal.Distance(p.X, p.Y, p.Z);
            }
            double us = (double)sw.ElapsedMicroseconds / ps.Length;
            D.Print($"galería: {D.ToStringAsFixed(us, 2L)} µs por punto ({D.S(acc)})");
            Comprobar.Expect(us, Comprobar.LessThan(5L));
        });
    }
}
