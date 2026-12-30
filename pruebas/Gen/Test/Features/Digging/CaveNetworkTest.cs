// Traducido de test/features/digging/cave_network_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CaveNetworkTestLib
{

    public static void MainOf()
    {
        const double sea = 12500.0;
        var geo = new CaveGeology(42L, sea);
        var n = new FastNoiseLite(seed: 7L);
        n.NoiseType = NoiseType.OpenSimplex2;
        n.Frequency = (double)1L / 300L;
        // El suelo sintético de la foto: 60 u sobre el mar, lomas de ±25 u.
        double ground(double x, double y, double z)
        {
            return sea + 60L + 25L * n.GetNoise3(x * sea, y * sea, z * sea);
        }
        var regions = DartList<(long, long, long)>.Unmodifiable(new (long, long, long)[]
        {
            (0L, 20L, 24L),
            (0L, 21L, 24L),
            (2L, 10L, 30L),
            (1L, 5L, 40L),
            (3L, 33L, 12L),
            (4L, 24L, 24L),
        });
        Comprobar.Test("determinista", () =>
        {
            var a = new CaveNetwork(geo, regions[0], ground);
            var b = new CaveNetwork(geo, regions[0], ground);
            Comprobar.Expect(a.Pieces.Length, b.Pieces.Length);
            for (long i = 0; i < a.Pieces.Length; i++)
            {
                Comprobar.Expect(a.Pieces[i].A, b.Pieces[i].A);
                Comprobar.Expect((a.Pieces[i].Gallery is { } t1_ ? ((double?)t1_.Length) : default(double?)), (b.Pieces[i].Gallery is { } t2_ ? ((double?)t2_.Length) : default(double?)));
            }
        });
        Comprobar.Test("cada nivel queda unido, y todo a la hondura pedida", () =>
        {
            long joinedAll = 0;
            foreach ((long, long, long) r in regions)
            {
                var net = new CaveNetwork(geo, r, ground);
                (long Groups, long Joined, long Junctions, long Levels) c = net.Connectivity();
                D.Print($"{D.S(r)}: {net.Pieces.Length} piezas, {D.S(c)}");
                Comprobar.Expect(net.Pieces.Length, Comprobar.GreaterThanOrEqualTo(3L));
                // Cada nivel queda unido, y los pozos unen niveles.
                Comprobar.Expect(c.Groups, Comprobar.LessThanOrEqualTo(c.Levels));
                joinedAll += (c.Groups == 1) ? 1L : 0L;
                foreach (var p in net.Pieces)
                {
                    var g = p.Gallery;
                    if (g is null)
                    {
                        continue;
                    }
                    for (double a = (-g.Length) / 2L; a <= (g.Length / 2L); a += 6L)
                    {
                        (double, double, double) q = g.PointAt(a, g.MeanderAt(a), 0.0);
                        double rr = System.Math.Sqrt(q.Item1 * q.Item1 + q.Item2 * q.Item2 + q.Item3 * q.Item3);
                        double depth = ground(q.Item1 / rr, q.Item2 / rr, q.Item3 / rr) - rr;
                        // 3 u de margen: el eje del medio, la curva corre de costado.
                        Comprobar.Expect(depth, Comprobar.GreaterThan(CaveNetwork.MinCover - 3L));
                        Comprobar.Expect(depth, Comprobar.LessThan(CaveNetwork.MaxDepth + 3L));
                    }
                }
            }
            D.Print($"regiones todas unidas por pozos: {joinedAll} de {regions.Length}");
            Comprobar.Expect(joinedAll, Comprobar.GreaterThanOrEqualTo(D.DivInt(regions.Length, 2)));
        });
        Comprobar.Test("armar la red < 30 ms y consultarla barato", () =>
        {
            long worst = 0;
            foreach ((long, long, long) r in regions)
            {
                var sw2 = new DartStopwatch();
                sw2.Start();
                new CaveNetwork(geo, (r.Item1, r.Item2 + 1, r.Item3), ground);
                worst = System.Math.Max(worst, sw2.ElapsedMilliseconds);
            }
            // La consulta como la usa el campo (§6.1): ladrillos de 8³ celdas de
            // 0,5 u a lo largo de una galería, con las piezas filtradas por
            // ladrillo.
            var net = new CaveNetwork(geo, regions[0], ground);
            var g = ((CavePiece)(object)net.Pieces.First).Gallery;
            double sweep(long from, long to)
            {
                double s2 = 0.0;
                for (long k = from; k < to; k++)
                {
                    (double, double, double) c = g.PointAt(((-g.Length) / 2L) + 6L + k * 4.0, 0.0, -1.5);
                    var among = net.PiecesNear(c, 2.0);
                    for (long i = 0; i < 8; i++)
                    {
                        for (long j = 0; j < 8; j++)
                        {
                            for (long l = 0; l < 8; l++)
                            {
                                s2 += net.Evaluate(c.Item1 + (i - 3.5) * 0.5, c.Item2 + (j - 3.5) * 0.5, c.Item3 + (l - 3.5) * 0.5, among: among).Distance;
                            }
                        }
                    }
                }
                return s2;
            }
            double s = sweep(0L, 4L);
            long bricks = D.Floor(((g.Length - 12L) / 4L));
            var sw = new DartStopwatch();
            sw.Start();
            s += sweep(4L, bricks);
            double us = (double)sw.ElapsedMicroseconds / ((bricks - 4) * 512);
            D.Print($"red: armar ≤ {worst} ms, consulta {D.S(us)} µs por punto ({D.S(s)})");
            Comprobar.Expect(worst, Comprobar.LessThan(30L));
            // La meta que manda es la del trozo (§6.1); esto solo atrapa un
            // retroceso grande.
            Comprobar.Expect(us, Comprobar.LessThan(15L));
        });
        Comprobar.Test("un trozo de 32 u por ladrillos: tiempo, memoria y error", () =>
        {
            var net = new CaveNetwork(geo, regions[0], ground);
            // Trozos sobre un cruce: el medio de la primera cruzada.
            var cross = net.Pieces.LastWhere((CavePiece p) => p.Gallery is not null).Gallery;
            DartList<string> reports = new DartList<string>();
            long worstMs = 0;
            long worstBytes = 0;
            DartList<double> errs = new DartList<double>();
            foreach (double a in DartList<double>.Of(new double[] { -20.0, 0.0, 20.0 }))
            {
                (double, double, double) p = cross.PointAt(a, cross.MeanderAt(a), -1.5);
                long ix(double v)
                {
                    return D.Floor((v / CaveChunkField.ChunkSize));
                }
                // Uno de prueba para calentar.
                CaveChunkField.Build(ix(p.Item1), ix(p.Item2), ix(p.Item3) + 7, DartList<CaveNetwork>.Of(new CaveNetwork[] { net }));
                var sw = new DartStopwatch();
                sw.Start();
                var f = CaveChunkField.Build(ix(p.Item1), ix(p.Item2), ix(p.Item3), DartList<CaveNetwork>.Of(new CaveNetwork[] { net }));
                long ms = sw.ElapsedMilliseconds;
                worstMs = System.Math.Max(worstMs, ms);
                worstBytes = System.Math.Max(worstBytes, f.Bytes);
                reports.Add(($"{ms} ms, {f.MixedBricks} ladrillos con pared, " + $"{D.ToStringAsFixed(((double)f.Bytes / 1024), 0L)} KB, {f.Evaluated} puntos"));
                // El error contra el campo exacto cerca de la pared, adentro del
                // trozo.
                var rnd = new DartRandom(5L);
                const double size = 32.0;
                for (long k = 0; k < 4000; k++)
                {
                    double x = f.Cx * size + rnd.NextDouble() * (size - 1L);
                    double y = f.Cy * size + rnd.NextDouble() * (size - 1L);
                    double z = f.Cz * size + rnd.NextDouble() * (size - 1L);
                    double e = net.Evaluate(x, y, z).Distance;
                    if (System.Math.Abs(e) > 1L)
                    {
                        continue;
                    }
                    errs.Add(System.Math.Abs((f.Sample(x, y, z) - e)));
                }
            }
            // La física siempre tiene dato y nunca se equivoca de lado.
            {
                (double, double, double) p = cross.PointAt(0.0, cross.MeanderAt(0.0), -1.5);
                long ix(double v)
                {
                    return D.Floor((v / CaveChunkField.ChunkSize));
                }
                var f = CaveChunkField.Build(ix(p.Item1), ix(p.Item2), ix(p.Item3), DartList<CaveNetwork>.Of(new CaveNetwork[] { net }));
                var rnd = new DartRandom(9L);
                const double size = 32.0;
                long wrong = 0;
                for (long k = 0; k < 3000; k++)
                {
                    double x = f.Cx * size + rnd.NextDouble() * (size - 1L);
                    double y = f.Cy * size + rnd.NextDouble() * (size - 1L);
                    double z = f.Cz * size + rnd.NextDouble() * (size - 1L);
                    double d = f.DistanceAt(x, y, z);
                    Comprobar.Expect(double.IsFinite(d), Comprobar.IsTrue);
                    double e = net.Evaluate(x, y, z).Distance;
                    // Del mismo lado, y sin pasarse más que el error de interpolar
                    // en la banda (afuera es una cota segura).
                    if (System.Math.Abs(e) > 0.3 && ((D.Sign(d) != D.Sign(e)) || System.Math.Abs(d) > System.Math.Abs(e) + 0.45))
                    {
                        wrong++;
                    }
                }
                Comprobar.Expect(wrong, 0L);
            }
            errs.Sort();
            double p95 = errs[D.Floor((errs.Length * 0.95))];
            double p50 = errs[D.DivInt(errs.Length, 2)];
            D.Print(($"trozos: {reports.Join(" | ")}; error a < 1 u de la pared: " + $"mediana {D.ToStringAsFixed(p50, 3L)}, p95 {D.ToStringAsFixed(p95, 3L)} u " + $"({errs.Length} puntos)"));
            // Meta 150 ms (§6.1); hoy el peor da ~145 ms en un cruce. Esto atrapa
            // un retroceso grande, corrido solo (-j 1).
            Comprobar.Expect(worstMs, Comprobar.LessThan(300L));
            Comprobar.Expect(worstBytes, Comprobar.LessThan(D.Shl(2L, 20)));
            Comprobar.Expect(p95, Comprobar.LessThan(0.25));
        });
        Comprobar.Test("los nodos guardados quedan del lado bueno", () =>
        {
            // Cada nodo de varios trozos contra el campo exacto: el signo siempre
            // (lo que ve el mallado) y, cerca de la pared, sin pasarse más que el
            // error de interpolar. Atrapó las burbujas del labio de la cerradura
            // y las cotas sin el margen de las facetas (§6.1).
            long wrong = 0;
            long over = 0;
            long total = 0;
            foreach ((long, long, long) r in DartList<(long, long, long)>.Of(new (long, long, long)[] { (0L, 20L, 24L), (1L, 5L, 40L) }))
            {
                var net = new CaveNetwork(geo, r, ground);
                foreach (var p in net.Pieces.Where((CavePiece p2) => p2.Gallery is not null).Take(3L))
                {
                    foreach (double a in DartList<double>.Of(new double[] { -15.0, 15.0 }))
                    {
                        (double, double, double) q = p.Gallery.PointAt(a, p.Gallery.MeanderAt(a), -1.5);
                        const double size = 32.0;
                        const double cell = 0.5;
                        long ix(double v)
                        {
                            return D.Floor((v / size));
                        }
                        var f = CaveChunkField.Build(ix(q.Item1), ix(q.Item2), ix(q.Item3), DartList<CaveNetwork>.Of(new CaveNetwork[] { net }));
                        for (long i = 0; i < 64; i++)
                        {
                            for (long j = 0; j < 64; j++)
                            {
                                for (long l = 0; l < 64; l++)
                                {
                                    double e = net.Evaluate(f.Cx * size + i * cell, f.Cy * size + j * cell, f.Cz * size + l * cell).Distance;
                                    if (System.Math.Abs(e) > 2.5)
                                    {
                                        continue;
                                    }
                                    total++;
                                    double d = f.Node(i, j, l);
                                    if (System.Math.Abs(e) > 0.05 && (D.Sign(d) != D.Sign(e)))
                                    {
                                        wrong++;
                                    }
                                    if (System.Math.Abs(e) < 1L && System.Math.Abs(d) > System.Math.Abs(e) + 0.6)
                                    {
                                        over++;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            D.Print($"nodos: {total}, del lado malo {wrong}, pasados {over}");
            Comprobar.Expect(wrong, 0L);
            Comprobar.Expect(over, 0L);
        });
        Comprobar.Test("pozos: sin roca suelta y SDF", () =>
        {
            long shafts = 0;
            foreach ((long, long, long) r in regions.Take(3L))
            {
                var net = new CaveNetwork(geo, r, ground);
                foreach (var sp in net.Pieces.Where((CavePiece p) => p.Kind == CavePieceKind.Shaft))
                {
                    shafts++;
                    (double, double, double) up = sp.Up;
                    (double, double, double) @ref = (System.Math.Abs(up.Item2) < 0.9) ? (0.0, 1.0, 0.0) : (1.0, 0.0, 0.0);
                    (double, double, double) e1 = (up.Item2 * @ref.Item3 - up.Item3 * @ref.Item2, up.Item3 * @ref.Item1 - up.Item1 * @ref.Item3, up.Item1 * @ref.Item2 - up.Item2 * @ref.Item1);
                    double l = System.Math.Sqrt(e1.Item1 * e1.Item1 + e1.Item2 * e1.Item2 + e1.Item3 * e1.Item3);
                    e1 = (e1.Item1 / l, e1.Item2 / l, e1.Item3 / l);
                    (double, double, double) e2 = (up.Item2 * e1.Item3 - up.Item3 * e1.Item2, up.Item3 * e1.Item1 - up.Item1 * e1.Item3, up.Item1 * e1.Item2 - up.Item2 * e1.Item1);
                    (double, double, double) o = sp.A;
                    double rise = System.Math.Sqrt(D.Pow(sp.B.Item1 - o.Item1, 2L) + D.Pow(sp.B.Item2 - o.Item2, 2L) + D.Pow(sp.B.Item3 - o.Item3, 2L));
                    (double, double, double) at(double u, double v, double h2)
                    {
                        return (o.Item1 + e1.Item1 * u + e2.Item1 * v + up.Item1 * h2, o.Item2 + e1.Item2 * u + e2.Item2 * v + up.Item2 * h2, o.Item3 + e1.Item3 * u + e2.Item3 * v + up.Item3 * h2);
                    }
                    // Sin roca suelta: caja de ±6 u y de 7 u bajo el fondo (bajo el
                    // piso de la galería de abajo: si no, sus bloques caídos parecen
                    // sueltos) a 2 u sobre el tope, 26 vecinos.
                    const double h = 0.25;
                    const double half = 6.0;
                    long nu = D.Round(((2L * half) / h));
                    long nh = D.Round(((rise + 9L) / h));
                    var rock = DartList<bool>.Filled(nu * nu * nh, false);
                    long idx(long i, long j, long k)
                    {
                        return (k * nu + j) * nu + i;
                    }
                    for (long k = 0; k < nh; k++)
                    {
                        for (long j = 0; j < nu; j++)
                        {
                            for (long i = 0; i < nu; i++)
                            {
                                (double, double, double) p = at((-half) + i * h, (-half) + j * h, (-7L) + k * h);
                                rock[idx(i, j, k)] = net.Evaluate(p.Item1, p.Item2, p.Item3).Distance > 0L;
                            }
                        }
                    }
                    var seen = DartList<bool>.Filled(rock.Length, false);
                    DartList<long> stack = new DartList<long>();
                    for (long q = 0; q < rock.Length; q++)
                    {
                        long i = D.Mod(q, nu);
                        long j = D.Mod((D.DivInt(q, nu)), nu);
                        long k = D.DivInt(q, (nu * nu));
                        bool edge = (i == 0) || (j == 0) || (k == 0) || (i == (nu - 1)) || (j == (nu - 1)) || (k == (nh - 1));
                        if (edge && rock[q])
                        {
                            seen[q] = true;
                            stack.Add(q);
                        }
                    }
                    while (stack.IsNotEmpty)
                    {
                        long q = stack.RemoveLast();
                        long i = D.Mod(q, nu);
                        long j = D.Mod((D.DivInt(q, nu)), nu);
                        long k = D.DivInt(q, (nu * nu));
                        for (long c = 0; c < 27; c++)
                        {
                            long ii = i + (D.Mod(c, 3)) - 1;
                            long jj = j + (D.Mod((D.DivInt(c, 3)), 3)) - 1;
                            long kk = k + (D.DivInt(c, 9)) - 1;
                            if (ii < 0 || jj < 0 || kk < 0 || ii >= nu || jj >= nu || kk >= nh)
                            {
                                continue;
                            }
                            long w = idx(ii, jj, kk);
                            if (rock[w] && (!seen[w]))
                            {
                                seen[w] = true;
                                stack.Add(w);
                            }
                        }
                    }
                    long loose = 0;
                    for (long q = 0; q < rock.Length; q++)
                    {
                        if (rock[q] && (!seen[q]))
                        {
                            loose++;
                        }
                    }
                    // |∇| cerca de la pared del pozo.
                    var rnd = new DartRandom(shafts);
                    long near = 0;
                    long ok = 0;
                    const double fe = 0.002;
                    while (near < 3000)
                    {
                        (double, double, double) p = at((rnd.NextDouble() - 0.5) * 8L, (rnd.NextDouble() - 0.5) * 8L, rnd.NextDouble() * rise);
                        double f(double x, double y, double z)
                        {
                            return net.Evaluate(x, y, z).Distance;
                        }
                        if (System.Math.Abs(f(p.Item1, p.Item2, p.Item3)) > 3L)
                        {
                            continue;
                        }
                        near++;
                        double gx = f(p.Item1 + fe, p.Item2, p.Item3) - f(p.Item1 - fe, p.Item2, p.Item3);
                        double gy = f(p.Item1, p.Item2 + fe, p.Item3) - f(p.Item1, p.Item2 - fe, p.Item3);
                        double gz = f(p.Item1, p.Item2, p.Item3 + fe) - f(p.Item1, p.Item2, p.Item3 - fe);
                        double g = System.Math.Sqrt(gx * gx + gy * gy + gz * gz) / (2L * fe);
                        if (g >= 0.9 && g <= 1.1)
                        {
                            ok++;
                        }
                    }
                    D.Print(($"pozo {D.S(r)}: {D.ToStringAsFixed(rise, 1L)} u de alto, roca suelta " + $"{loose}, |∇| en rango {D.ToStringAsFixed(((double)(100 * ok) / near), 2L)} %"));
                    Comprobar.Expect(loose, 0L);
                    Comprobar.Expect((double)ok / near, Comprobar.GreaterThan(0.99));
                }
            }
            Comprobar.Expect(shafts, Comprobar.GreaterThan(0L));
        }, timeout: new Timeout(new DartDuration(minutes: 5L)));
    }
}
