// Traducido de test/features/digging/costura_picado_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CosturaPicadoTestLib
{

    /// <summary>
    /// Lo picado sin agujeros (`picar.md` §5.1): los trozos re-mallados de un
    /// hoyo, juntos, no dejan rendijas por donde se vea el parche hundido.
    /// </summary>
    public static void MainOf()
    {
        var @base = DigBase.Of(new PlanetConfig(seed: 42L));
        var ops = new DigOps(@base.PlanetRadius);
        const long face = 2;
        const long c0 = 48000;
        // Un hoyo de [n] golpes en la columna (i, j).
        DartList<DigOp> hole(long i, long j, long n)
        {
            var dir = VoxelGrid.ColumnDirection(VoxelGrid.ColumnKey(face, i, j));
            (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
            var c = dir * @base.RadiusAt(f.Face, f.U, f.V);
            return D.Build(new DartList<DigOp>(), l1_ =>
            {
                for (long k = 0; k < n; k++)
                {
                    l1_.Add(DigOp.Dig(c - (c.Normalized() * (0.3 * k))));
                }
            });
        }
        // Los trozos que el controlador re-malla para [list].
        DartSet<long> chunksFor(DartList<DigOp> list)
        {
            var set = D.Build(new DartSet<long>(), l2_ =>
            {
                foreach (var o in list)
                {
                    l2_.AddAll(ops.ShownFor(o));
                }
            });
            DigController.FillCorners(set);
            return set;
        }
        long sidesIn(DartSet<long> set, long k)
        {
            long a = VoxelGrid.CiOf(k);
            long b = VoxelGrid.CjOf(k);
            bool has(long x, long y)
            {
                return set.Contains(VoxelGrid.ChunkKey(face, x, y));
            }
            return (((has(a - 1, b) ? DigSides.LowI : 0L) | (has(a + 1, b) ? DigSides.HighI : 0L)) | (has(a, b - 1) ? DigSides.LowJ : 0L)) | (has(a, b + 1) ? DigSides.HighJ : 0L);
        }
        (double, double) colOf(Vector3 p)
        {
            (long Face, double U, double V) f = VoxelGrid.FaceUv(p.Normalized());
            return ((f.U + 1L) / VoxelGrid.CellSize, (f.V + 1L) / VoxelGrid.CellSize);
        }
        // Aristas sueltas fuera del borde con el parche y rayos desde arriba
        // que bajan 6 u sin tocar la malla.
        (long Holes, long Misses, long Rays) measure(DartSet<long> set, DartList<DigOp> list)
        {
            var ids = new DartMap<string, long>();
            DartList<Vector3> pts = new DartList<Vector3>();
            long weld(Vector3 p)
            {
                return ids.PutIfAbsent($"{D.Round((p.X * 2e4))},{D.Round((p.Y * 2e4))},{D.Round((p.Z * 2e4))}", () =>
                {
                    pts.Add(p);
                    return pts.Length - 1;
                });
            }
            var edges = new DartMap<(long, long), long>();
            DartList<(Vector3, Vector3, Vector3)> tris = new DartList<(Vector3, Vector3, Vector3)>();
            foreach (long ch in set)
            {
                var m = DigChunkMesherLib.BuildDigChunk(@base, ch, list, sidesIn(set, ch));
                Vector3 at(long v)
                {
                    return m.Origin + Vector3.Create((double)m.Positions[v * 3], (double)m.Positions[v * 3 + 1], (double)m.Positions[v * 3 + 2]);
                }
                for (long t = 0; t < m.Indices.Length; t += 3L)
                {
                    var v = D.Build(new DartList<long>(), l3_ =>
                    {
                        for (long q = 0; q < 3; q++)
                        {
                            l3_.Add(weld(at((long)m.Indices[t + q])));
                        }
                    });
                    if ((v[0] == v[1]) || (v[1] == v[2]) || (v[0] == v[2]))
                    {
                        continue;
                    }
                    tris.Add((pts[v[0]], pts[v[1]], pts[v[2]]));
                    for (long q = 0; q < 3; q++)
                    {
                        long a = v[q];
                        long b = v[D.Mod((q + 1), 3)];
                        (long, long) e = (a < b) ? (a, b) : (b, a);
                        edges[e] = (edges.Get(e) ?? 0) + 1;
                    }
                }
            }
            bool inSet(double i, double j)
            {
                return set.Contains(VoxelGrid.ChunkKey(face, D.DivInt(D.Floor(i), VoxelGrid.Chunk), D.DivInt(D.Floor(j), VoxelGrid.Chunk)));
            }
            // En la línea del borde del conjunto y en el suelo natural: ahí la
            // malla toca el parche.
            bool onBorder(Vector3 p)
            {
                (long Face, double U, double V) f = VoxelGrid.FaceUv(p.Normalized());
                double h = p.Length - @base.RadiusAt(f.Face, f.U, f.V);
                // Lo de abajo de la falda (`cuevas_v2.md` §13.12) cuelga justo en la
                // línea del borde.
                bool hem = System.Math.Abs((h + DigChunkMesherLib.DigHemDepth(1L))) < 3e-3;
                if (System.Math.Abs(h) > 3e-3 && (!hem))
                {
                    return false;
                }
                double w = hem ? 0.02 : 0.5;
                var (i, j) = colOf(p);
                foreach (double di in DartList<double>.Of(new double[] { -w, 0.0, w }))
                {
                    foreach (double dj in DartList<double>.Of(new double[] { -w, 0.0, w }))
                    {
                        if (!inSet(i + di, j + dj))
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
            long holes = 0;
            foreach (var e in edges.Entries)
            {
                if (D.L(e.Value) != 1)
                {
                    continue;
                }
                if (onBorder(pts[(((long, long))(object)e.Key).Item1]) && onBorder(pts[(((long, long))(object)e.Key).Item2]))
                {
                    continue;
                }
                holes++;
            }
            // Rayos radiales desde 3 u sobre el suelo.
            var grid = new DartMap<long, DartList<long>>();
            for (long t = 0; t < tris.Length; t++)
            {
                var (a, b, c) = tris[t];
                (double, double) ca = colOf(a);
                (double, double) cb = colOf(b);
                (double, double) cc = colOf(c);
                long i0 = D.Floor(System.Math.Min(ca.Item1, System.Math.Min(cb.Item1, cc.Item1)));
                long i1 = D.Floor(System.Math.Max(ca.Item1, System.Math.Max(cb.Item1, cc.Item1)));
                long j0 = D.Floor(System.Math.Min(ca.Item2, System.Math.Min(cb.Item2, cc.Item2)));
                long j1 = D.Floor(System.Math.Max(ca.Item2, System.Math.Max(cb.Item2, cc.Item2)));
                for (long i = i0; i <= i1; i++)
                {
                    for (long j = j0; j <= j1; j++)
                    {
                        (grid[i * 200000 + j] ??= new DartList<long>()).Add(t);
                    }
                }
            }
            bool hits(Vector3 o, Vector3 d, (Vector3, Vector3, Vector3) tri)
            {
                var (a, b, c) = tri;
                var e1 = b - a;
                var e2 = c - a;
                var h = d.Cross(e2);
                double det = e1.Dot(h);
                if (System.Math.Abs(det) < 1e-12)
                {
                    return false;
                }
                var s0 = o - a;
                double u = s0.Dot(h) / det;
                if (u < (-1e-6) || u > 1L + 1e-6)
                {
                    return false;
                }
                var q = s0.Cross(e1);
                double v = d.Dot(q) / det;
                if (v < (-1e-6) || u + v > 1L + 1e-6)
                {
                    return false;
                }
                double t = e2.Dot(q) / det;
                return t > 0L && t < 6L;
            }
            long rays = 0;
            long misses = 0;
            foreach (long ch in set)
            {
                long ci = VoxelGrid.CiOf(ch) * VoxelGrid.Chunk;
                long cj = VoxelGrid.CjOf(ch) * VoxelGrid.Chunk;
                for (double a = 0.02; a < VoxelGrid.Chunk; a += 0.083)
                {
                    for (double b = 0.02; b < VoxelGrid.Chunk; b += 0.083)
                    {
                        double u = VoxelGrid.Edge(0L) + (ci + a) * VoxelGrid.CellSize;
                        double v = VoxelGrid.Edge(0L) + (cj + b) * VoxelGrid.CellSize;
                        var dir = VoxelGrid.Direction(face, u, v);
                        var o = dir * (@base.RadiusAt(face, u, v) + 3L);
                        rays++;
                        var near = D.Build(new DartSet<long>(), l4_ =>
                        {
                            foreach (double ei in DartList<double>.Of(new double[] { -0.01, 0.01 }))
                            {
                                foreach (double ej in DartList<double>.Of(new double[] { -0.01, 0.01 }))
                                {
                                    if (grid[D.Floor((ci + a + ei)) * 200000 + D.Floor((cj + b + ej))] is { } s5_) l4_.AddAll(s5_);
                                }
                            }
                        });
                        if (!near.Any((long t) => hits(o, -dir, tris[t])))
                        {
                            misses++;
                        }
                    }
                }
            }
            return (Holes: holes, Misses: misses, Rays: rays);
        }
        Comprobar.Test("las esquinas en L se completan con su diagonal", () =>
        {
            long k(long a, long b)
            {
                return VoxelGrid.ChunkKey(face, a, b);
            }
            // # #
            // # .   ← la diagonal falta
            var l = DartSet<long>.Of(new long[] { k(10L, 10L), k(11L, 10L), k(10L, 11L) });
            Comprobar.Expect(DigController.FillCorners(l), Comprobar.IsTrue);
            Comprobar.Expect(l, Comprobar.Contains(k(11L, 11L)));
            Comprobar.Expect(DigController.FillCorners(l), Comprobar.IsFalse, reason: "ya está lleno");
            // Dos trozos que se tocan solo por la esquina no piden relleno.
            var diag = DartSet<long>.Of(new long[] { k(20L, 20L), k(21L, 21L) });
            Comprobar.Expect(DigController.FillCorners(diag), Comprobar.IsFalse);
        });
        Comprobar.Test("las esquinas de otro hilo son las mismas", async () =>
        {
            var rnd = new DartRandom(5L);
            var some = D.Build(new DartSet<long>(), l6_ =>
            {
                for (long i = 0; i < 500; i++)
                {
                    l6_.Add(VoxelGrid.ChunkKey(face, 40 + rnd.NextInt(30L), 40 + rnd.NextInt(30L)));
                }
            });
            var want = D.Build(new DartSet<long>(), l7_ =>
            {
                l7_.AddAll(some);
            });
            DigController.FillCorners(want);
            long[] extra = await WorkerPool.Shared.Run<long[], long[]>((a0) => DigController.CornersFor(a0), DartTyped.Int64ListFromList(some.ToList()));
            Comprobar.Expect(extra, Comprobar.IsNotEmpty);
            Comprobar.Expect(some.Intersection(extra.ToSet()), Comprobar.IsEmpty);
            Comprobar.Expect(D.Build(new DartSet<long>(), l8_ =>
            {
                l8_.AddAll(some);
                l8_.AddAll(extra);
            }), want);
        });
        Comprobar.Test("un bloque de trozos que nadie quiere se suelta entero", () =>
        {
            long k(long a, long b)
            {
                return VoxelGrid.ChunkKey(face, a, b);
            }
            // Un bloque de 2 × 2: cada uno es la diagonal de los otros tres. Antes
            // se sostenía solo y se juntaban al volar (6,5 GB a los 30 min).
            var block = DartList<long>.Of(new long[] { k(30L, 30L), k(31L, 30L), k(30L, 31L), k(31L, 31L) });
            Comprobar.Expect(DigController.KeepChunks(new DartSet<long>(), block, (long _1) => false), Comprobar.IsEmpty);
            // Si la distancia retiene tres en L, la diagonal se queda con ellos.
            var held = DartSet<long>.Of(new long[] { k(30L, 30L), k(31L, 30L), k(30L, 31L) });
            Comprobar.Expect(DigController.KeepChunks(new DartSet<long>(), block, ((a0) => held.Contains(a0))), D.Build(new DartSet<long>(), l9_ =>
            {
                l9_.AddAll(held);
                l9_.Add(k(31L, 31L));
            }));
            // Lo deseado más un trozo lejos que todavía se retiene.
            Comprobar.Expect(DigController.KeepChunks(DartSet<long>.Of(new long[] { k(1L, 1L) }), DartList<long>.Of(new long[] { k(1L, 1L), k(9L, 9L) }), (long _1) => true), DartSet<long>.Of(new long[] { k(1L, 1L), k(9L, 9L) }));
        });
        foreach (var it10_ in DartList<(string, long, long)>.Of(new (string, long, long)[]
        {
            ("en el medio de un trozo", c0 + 8, c0 + 8),
            ("junto al borde de un trozo", c0 + 16, c0 + 8),
            ("en la esquina de cuatro trozos", c0 + 16, c0 + 16),
        }))
        {
            var name = it10_.Item1;
            long i = it10_.Item2;
            long j = it10_.Item3;
            Comprobar.Test($"un hoyo {name} no deja agujeros", () =>
            {
                var list = hole(i, j, 6L);
                var set = chunksFor(list);
                (long Holes, long Misses, long Rays) r = measure(set, list);
                D.Print(($"{name}: {set.Length} trozos, {r.Holes} aristas sueltas " + $"adentro, {r.Misses} de {r.Rays} rayos sin malla"));
                Comprobar.Expect(r.Holes, 0L);
                Comprobar.Expect(r.Misses, 0L);
            });
        }
        Comprobar.Test("las esquinas en L: lo mismo que mirar todos hasta que no cambie", () =>
        {
            var rnd = new DartRandom(5L);
            const long last = 8191;
            long filled = 0;
            for (long round = 0; round < 200; round++)
            {
                long count = 20 + rnd.NextInt(80L);
                long base2 = D.IsEven(round) ? 0L : last - 14;
                var set = D.Build(new DartSet<long>(), l11_ =>
                {
                    for (long i = 0; i < count; i++)
                    {
                        l11_.Add(VoxelGrid.ChunkKey(rnd.NextInt(2L), base2 + rnd.NextInt(15L), base2 + rnd.NextInt(15L)));
                    }
                });
                var want = D.Build(new DartSet<long>(), l12_ =>
                {
                    l12_.AddAll(set);
                });
                bool has(long f, long x, long y)
                {
                    return x >= 0 && y >= 0 && x <= last && y <= last && want.Contains(VoxelGrid.ChunkKey(f, x, y));
                }
                for (bool grew = true; grew; )
                {
                    grew = false;
                    for (long f = 0; f < 2; f++)
                    {
                        for (long x = base2; x < base2 + 15; x++)
                        {
                            for (long y = base2; y < base2 + 15; y++)
                            {
                                if (has(f, x, y))
                                {
                                    continue;
                                }
                                foreach (var it13_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 1L), (1L, -1L), (-1L, 1L), (-1L, -1L) }))
                                {
                                    long a = it13_.Item1;
                                    long b = it13_.Item2;
                                    if (has(f, x + a, y + b) && has(f, x, y + b) && has(f, x + a, y))
                                    {
                                        grew = want.Add(VoxelGrid.ChunkKey(f, x, y)) || grew;
                                    }
                                }
                            }
                        }
                    }
                }
                var grown = D.Build(new DartSet<long>(), l14_ =>
                {
                    l14_.AddAll(set);
                });
                Comprobar.Expect(DigController.FillCorners(grown), want.Length > set.Length);
                Comprobar.Expect(grown, want);
                filled += want.Length - set.Length;
            }
            Comprobar.Expect(filled, Comprobar.GreaterThan(500L));
        });
    }
}
