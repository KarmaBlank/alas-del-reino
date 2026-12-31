// Traducido de test/features/digging/cuevas_v2_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CuevasV2TestLib
{

    /// <summary>Las cuevas v2 (`cuevas_v2.md` §11).</summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var @base = DigBase.Of(config);
        double sea = config.Radius;
        var @field = new CaveField(42L, sea);
        double wetGround(Vector3 d)
        {
            (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
            (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(f.Face, f.U, f.V);
            return g.Wet ? sea : g.Radius;
        }
        double ground(Vector3 d)
        {
            (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
            return @base.RadiusAt(f.Face, f.U, f.V);
        }
        // Un lugar de tierra alta (el de la foto de la red, región (0, 25, 25)).
        Vector3 up = default;
        {
            Vector3 found = default;
            for (long a = 20; a < 40 && (found is null); a++)
            {
                double u = (-1L) + (((a + 0.5) * 2L) / 48L);
                double v = (-1L) + ((25.5 * 2L) / 48L);
                if (@base.RadiusAt(0L, u, v) > sea + 20L)
                {
                    found = VoxelGrid.Direction(0L, u, v);
                }
            }
            up = found;
        }
        var e1 = up.Cross(Vector3.Create(0.0, 0.0, 1.0)).Normalized();
        var e2 = up.Cross(e1).Normalized();
        // Un bloque de 100 × 100 u en el plano, de 12 a 80 u bajo el suelo, de a
        // 1,25 u: hueco o roca.
        const double step = 1.25;
        const long half = 40;
        const long depthN = 55;
        const long n = 81;
        var air = DartList<bool>.Filled(n * n * depthN, false);
        long hollow = 0;
        for (long a = 0; a < n; a++)
        {
            for (long b = 0; b < n; b++)
            {
                var dir = ((up * sea) + (e1 * ((a - half) * step)) + (e2 * ((b - half) * step))).Normalized();
                double g = ground(dir);
                for (long d = 0; d < depthN; d++)
                {
                    var p = dir * (g - 12L - d * step);
                    bool h = @field.Density(p.X, p.Y, p.Z, g) <= 0L;
                    air[(d * n + b) * n + a] = h;
                    if (h)
                    {
                        hollow++;
                    }
                }
            }
        }
        Comprobar.Test("es determinista: la misma semilla da el mismo campo", () =>
        {
            var other = new CaveField(42L, sea);
            var r = new DartRandom(3L);
            for (long k = 0; k < 400; k++)
            {
                var dir = ((up * sea) + (e1 * (r.NextDouble() * 200L - 100L)) + (e2 * (r.NextDouble() * 200L - 100L))).Normalized();
                double g = ground(dir);
                var p = dir * (g - 14L - r.NextDouble() * 66L);
                Comprobar.Expect(other.Air(p.X, p.Y, p.Z, g), @field.Air(p.X, p.Y, p.Z, g));
            }
            // Otra semilla, otras cuevas.
            var third = new CaveField(43L, sea);
            long differ = 0;
            for (long k = 0; k < 200; k++)
            {
                var dir = ((up * sea) + (e1 * (r.NextDouble() * 200L - 100L)) + (e2 * (r.NextDouble() * 200L - 100L))).Normalized();
                double g = ground(dir);
                var p = dir * (g - 30L);
                if ((third.Air(p.X, p.Y, p.Z, g) > 0L) != (@field.Air(p.X, p.Y, p.Z, g) > 0L))
                {
                    differ++;
                }
            }
            Comprobar.Expect(differ, Comprobar.GreaterThan(5L));
        });
        Comprobar.Test("la rejilla del isolate da lo mismo que el punto suelto", () =>
        {
            var p0 = up * (ground(up) - 35L);
            var lattice = new CaveLattice(@field, p0.X - 3L, p0.Y - 3L, p0.Z - 3L, p0.X + 3L, p0.Y + 3L, p0.Z + 3L);
            var r = new DartRandom(4L);
            for (long k = 0; k < 200; k++)
            {
                var p = p0 + Vector3.Create(r.NextDouble() * 5.6 - 2.8, r.NextDouble() * 5.6 - 2.8, r.NextDouble() * 5.6 - 2.8);
                double g = ground(p.Normalized());
                Comprobar.Expect(lattice.Air(p.X, p.Y, p.Z, g), Comprobar.CloseTo(@field.Air(p.X, p.Y, p.Z, g), 1e-9));
            }
        });
        Comprobar.Test("hay cavernas grandes y el hueco es una parte razonable", () =>
        {
            double frac = (double)hollow / air.Length;
            Comprobar.Expect(frac, Comprobar.InInclusiveRange(0.05, 0.3));
            // La corrida horizontal más larga de hueco: una caverna de 15 u o más.
            long run = 0;
            for (long d = 0; d < depthN; d++)
            {
                for (long b = 0; b < n; b++)
                {
                    long cur = 0;
                    for (long a = 0; a < n; a++)
                    {
                        if (air[(d * n + b) * n + a])
                        {
                            cur++;
                            run = System.Math.Max(run, cur);
                        }
                        else
                        {
                            cur = 0L;
                        }
                    }
                }
            }
            Comprobar.Expect(run * step, Comprobar.GreaterThanOrEqualTo(15L));
        });
        Comprobar.Test("los túneles conectan: el hueco grande es casi todo una pieza", () =>
        {
            var comp = DartList<long>.Filled(air.Length, -1L);
            long biggest = 0;
            long id = 0;
            for (long i = 0; i < air.Length; i++)
            {
                if ((!air[i]) || comp[i] >= 0)
                {
                    continue;
                }
                long size = 0;
                var st = DartList<long>.Of(new long[] { i });
                comp[i] = id;
                while (st.IsNotEmpty)
                {
                    long c = st.RemoveLast();
                    size++;
                    long a = D.Mod(c, n);
                    long b = D.Mod((D.DivInt(c, n)), n);
                    long d = D.DivInt(c, (n * n));
                    foreach (var it1_ in DartList<(long, long, long)>.Unmodifiable(new (long, long, long)[]
                    {
                        (1L, 0L, 0L),
                        (-1L, 0L, 0L),
                        (0L, 1L, 0L),
                        (0L, -1L, 0L),
                        (0L, 0L, 1L),
                        (0L, 0L, -1L),
                    }))
                    {
                        long da = it1_.Item1;
                        long db = it1_.Item2;
                        long dd = it1_.Item3;
                        long aa = a + da;
                        long bb = b + db;
                        long d2 = d + dd;
                        if (aa < 0 || bb < 0 || d2 < 0 || aa >= n || bb >= n || d2 >= depthN)
                        {
                            continue;
                        }
                        long k = (d2 * n + bb) * n + aa;
                        if (air[k] && comp[k] < 0)
                        {
                            comp[k] = id;
                            st.Add(k);
                        }
                    }
                }
                biggest = System.Math.Max(biggest, size);
                id++;
            }
            Comprobar.Expect((double)biggest / hollow, Comprobar.GreaterThan(0.4));
        });
        Comprobar.Test(("la superficie no se agujerea: arriba de 14 u, macizo (fuera de " + "las entradas, §13.7)"), () =>
        {
            var r = new DartRandom(5L);
            long @checked = 0;
            for (long k = 0; k < 3000; k++)
            {
                var dir = ((up * sea) + (e1 * (r.NextDouble() * 400L - 200L)) + (e2 * (r.NextDouble() * 400L - 200L))).Normalized();
                double g = ground(dir);
                double depth = r.NextDouble() * CaveField.Top;
                var p = dir * (g - depth);
                if (@field.EntrancesNear(p.X, p.Y, p.Z).IsNotEmpty)
                {
                    continue;
                }
                @checked++;
                Comprobar.Expect(@field.Density(p.X, p.Y, p.Z, g), Comprobar.CloseTo(depth, 1e-3));
            }
            Comprobar.Expect(@checked, Comprobar.GreaterThan(2500L));
            // Y bajo la roca dura tampoco hay nada.
            for (long k = 0; k < 500; k++)
            {
                var dir = ((up * sea) + (e1 * (r.NextDouble() * 400L - 200L)) + (e2 * (r.NextDouble() * 400L - 200L))).Normalized();
                double g = ground(dir);
                var p = dir * (g - CaveField.Bottom - r.NextDouble() * 10L);
                Comprobar.Expect(@field.Density(p.X, p.Y, p.Z, g), Comprobar.GreaterThan(0L));
            }
        });
        Comprobar.Test("nunca hay cuevas bajo el mar abierto", () =>
        {
            long @checked = 0;
            var r = new DartRandom(6L);
            for (long k = 0; k < 20000 && @checked < 300; k++)
            {
                var d = Vector3.Create(r.NextDouble() * 2L - 1L, r.NextDouble() * 2L - 1L, r.NextDouble() * 2L - 1L).Normalized();
                (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
                (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(f.Face, f.U, f.V);
                if ((!g.Wet) || g.Radius > sea)
                {
                    continue;
                }
                @checked++;
                for (double depth = 14.0; depth < 80L; depth += 5L)
                {
                    var p = d * (g.Radius - depth);
                    Comprobar.Expect(@field.Air(p.X, p.Y, p.Z, g.Radius), Comprobar.LessThan(0L));
                }
            }
            Comprobar.Expect(@checked, Comprobar.GreaterThan(50L));
        });
        Comprobar.Test("picar sigue funcionando sobre la densidad nueva", () =>
        {
            // Un punto de roca junto a una caverna: picarlo lo vuelve hueco.
            Vector3 rock = default;
            var r = new DartRandom(7L);
            for (long k = 0; k < 20000 && (rock is null); k++)
            {
                var dir = ((up * sea) + (e1 * (r.NextDouble() * 100L - 50L)) + (e2 * (r.NextDouble() * 100L - 50L))).Normalized();
                double g2 = ground(dir);
                var p = dir * (g2 - 20L - r.NextDouble() * 40L);
                double a = @field.Air(p.X, p.Y, p.Z, g2);
                if (a < (-0.5) && a > (-1.0))
                {
                    rock = p;
                }
            }
            Comprobar.Expect(rock, Comprobar.IsNotNull);
            double g = ground(rock.Normalized());
            Comprobar.Expect(DigOps.DensityWith(g, rock.X, rock.Y, rock.Z, new DartList<DigOp>(), caves: @field), Comprobar.GreaterThan(0L));
            var op = DigOp.Carve(rock);
            Comprobar.Expect(DigOps.DensityWith(g, rock.X, rock.Y, rock.Z, DartList<DigOp>.Of(new DigOp[] { op }), caves: @field), Comprobar.LessThan(0L));
            // Y la sección que lo contiene se re-malla distinta.
            (long Face, double U, double V) f = VoxelGrid.FaceUv(rock.Normalized());
            long chunk = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
            long s = VoxelGrid.SectionOfLayer(D.Floor(((rock.Length - sea) / VoxelGrid.Layer)));
            long key = VoxelGrid.SectionKey(chunk, s);
            var before = DigChunkMesherLib.BuildDigSection(@base, @field, key, new DartList<DigOp>(), 15L);
            var after = DigChunkMesherLib.BuildDigSection(@base, @field, key, DartList<DigOp>.Of(new DigOp[] { op }), 15L);
            Comprobar.Expect(after.TriangleCount, Comprobar.IsNot(before.TriangleCount));
        });
        foreach (long st in DartList<long>.Of(new long[] { 1L, 2L }))
        {
            Comprobar.Test(("las secciones vecinas comparten la costura (sin rendija), " + $"resolución {st}"), () =>
            {
                // Una columna con cueva: soldar los vértices por posición y contar las
                // aristas sueltas lejos del borde del trozo (no debería haber).
                long? chunk = default;
                DartList<long> secs = new DartList<long>();
                for (long a = -20; a <= 20 && (chunk is null); a += 2L)
                {
                    var dir = ((up * sea) + (e1 * (a * 3.0))).Normalized();
                    (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
                    long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                    double g = ground(dir);
                    var list = D.Build(new DartList<long>(), l2_ =>
                    {
                        foreach (long s in DigChunkMesherLib.SectionsBetween(sea, g - 70L, g - 16L))
                        {
                            l2_.Add(VoxelGrid.SectionKey(k, s));
                        }
                    });
                    var meshes = D.Build(new DartList<DigChunkMesh>(), l3_ =>
                    {
                        foreach (long s in list)
                        {
                            l3_.Add(DigChunkMesherLib.BuildDigSection(@base, @field, s, new DartList<DigOp>(), 15L, stride: st));
                        }
                    });
                    long full = meshes.Where((DigChunkMesh m) => !m.IsEmpty).Length;
                    if (full >= 2)
                    {
                        chunk = k;
                        secs = list;
                    }
                }
                Comprobar.Expect(chunk, Comprobar.IsNotNull);
                var merged = DigChunkMesherLib.MergeDigMeshes(chunk.Value, D.Build(new DartList<DigChunkMesh>(), l4_ =>
                {
                    foreach (long s in secs)
                    {
                        l4_.Add(DigChunkMesherLib.BuildDigSection(@base, @field, s, new DartList<DigOp>(), 15L, stride: st));
                    }
                }));
                float[] pos = merged.Positions;
                var weld = new DartMap<string, long>();
                long id(long v)
                {
                    string q(double x)
                    {
                        return D.S(D.Round((x * 1000L)));
                    }
                    var key = $"{q((double)pos[v * 3])},{q((double)pos[v * 3 + 1])},{q((double)pos[v * 3 + 2])}";
                    return weld.PutIfAbsent(key, () => weld.Length);
                }
                var edges = new DartMap<(long, long), long>();
                uint[] idx = merged.Indices;
                for (long t = 0; t < idx.Length; t += 3L)
                {
                    for (long e = 0; e < 3; e++)
                    {
                        long a = id((long)idx[t + e]);
                        long b = id((long)idx[t + (D.Mod((e + 1), 3))]);
                        (long, long) k = (a < b) ? (a, b) : (b, a);
                        edges[k] = (edges.Get(k) ?? 0) + 1;
                    }
                }
                // Las aristas sueltas solo pueden estar en el borde del trozo (donde
                // sigue el vecino del costado), nunca entre dos secciones.
                long face = VoxelGrid.FaceOfChunk(chunk.Value);
                var center = VoxelGrid.Direction(face, VoxelGrid.Edge(VoxelGrid.CiOf(chunk.Value) * 16 + 8), VoxelGrid.Edge(VoxelGrid.CjOf(chunk.Value) * 16 + 8));
                var (c1, c2) = (center.Cross(Vector3.Create(0.0, 0.0, 1.0)).Normalized(), (object)null);
                long inner = 0;
                var pts = new DartMap<long, Vector3>();
                for (long v = 0; v < (D.DivInt(pos.Length, 3)); v++)
                {
                    pts[id(v)] = Vector3.Create((double)pos[v * 3], (double)pos[v * 3 + 1], (double)pos[v * 3 + 2]) + merged.Origin;
                }
                foreach (var e in edges.Entries)
                {
                    if (D.L(e.Value) != 1)
                    {
                        continue;
                    }
                    var p = pts[(((long, long))(object)e.Key).Item1];
                    (long Face, double U, double V) f = VoxelGrid.FaceUv(p.Normalized());
                    long i = D.Floor(((f.U + 1L) / VoxelGrid.CellSize)) - VoxelGrid.CiOf(chunk.Value) * 16;
                    long j = D.Floor(((f.V + 1L) / VoxelGrid.CellSize)) - VoxelGrid.CjOf(chunk.Value) * 16;
                    // La celda sale de la posición del vértice (aproximada): el borde
                    // del trozo, con una celda de margen.
                    if (i <= 1 || j <= 1 || i >= 14 || j >= 14)
                    {
                        continue;
                    }
                    inner++;
                }
                Comprobar.Expect(c1, Comprobar.IsNotNull);
                Comprobar.Expect(c2, Comprobar.IsNull);
                Comprobar.Expect(inner, 0L);
            });
        }
        Comprobar.Test("lo que la ocupación descarta no tiene cueva", () =>
        {
            DartList<long> keys = new DartList<long>();
            for (long a = -6; a <= 6; a += 2L)
            {
                for (long b = -6; b <= 6; b += 3L)
                {
                    var dir = ((up * sea) + (e1 * (a * 4.0)) + (e2 * (b * 4.0))).Normalized();
                    (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
                    long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                    double g = ground(dir);
                    foreach (long s in DigChunkMesherLib.SectionsBetween(sea, g - 75L, g - 18L))
                    {
                        keys.Add(VoxelGrid.SectionKey(k, s));
                    }
                }
            }
            var occ = DigCaveJobLib.CaveOccupancy((Config: config, Keys: keys));
            long empty = 0;
            long full = 0;
            for (long i = 0; i < keys.Length; i++)
            {
                var m = DigChunkMesherLib.BuildDigSection(@base, @field, keys[i], new DartList<DigOp>(), 15L);
                if (!occ[i])
                {
                    empty++;
                    Comprobar.Expect(m.IsEmpty, Comprobar.IsTrue, reason: $"sección {keys[i]}");
                }
                else if (!m.IsEmpty)
                {
                    full++;
                }
            }
            Comprobar.Expect(empty, Comprobar.GreaterThan(0L));
            Comprobar.Expect(full, Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("las bocas bajan hasta las cuevas de ruido", () =>
        {
            long nets = 0;
            long down = 0;
            for (long a = 10; a < 40; a += 4L)
            {
                for (long b = 10; b < 40; b += 4L)
                {
                    var c = DigCaves.NetworkOf(42L, (0L, a, b), wetGround, sea, @field: @field, chance: 0.5);
                    if (c is null)
                    {
                        continue;
                    }
                    nets++;
                    if (c.Descents.IsEmpty)
                    {
                        continue;
                    }
                    down++;
                    var goal = ((Vector3)(object)c.Descents.First);
                    double g = ground(goal.Normalized());
                    // Termina en un hueco del ruido, bajo los 14 u.
                    Comprobar.Expect(@field.Air(goal.X, goal.Y, goal.Z, g), Comprobar.GreaterThan(0L));
                    Comprobar.Expect(g - goal.Length, Comprobar.GreaterThan(CaveField.Top));
                    // Y sigue siendo una sola red.
                    Comprobar.Expect(CuevasTestLib.Components(D.Build(new DartList<DigOp>(), l5_ =>
                    {
                        foreach (var o in c.Ops)
                        {
                            if (o.Kind == DigOpKind.Carve)
                            {
                                l5_.Add(o);
                            }
                        }
                    })), 1L);
                }
            }
            Comprobar.Expect(nets, Comprobar.GreaterThan(10L));
            Comprobar.Expect((double)down / nets, Comprobar.GreaterThan(0.4));
        });
        Comprobar.Test("los puntos de piso y techo: deterministas, sobre roca y bajo hueco", () =>
        {
            long floors = 0;
            long ceilings = 0;
            for (long a = -8; a <= 8; a += 2L)
            {
                var dir = ((up * sea) + (e1 * (a * 3.0))).Normalized();
                (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                double g = ground(dir);
                foreach (long s in DigChunkMesherLib.SectionsBetween(sea, g - 70L, g - 16L))
                {
                    long key = VoxelGrid.SectionKey(k, s);
                    var m = DigChunkMesherLib.BuildDigSection(@base, @field, key, new DartList<DigOp>(), 15L);
                    var again = DigChunkMesherLib.BuildDigSection(@base, @field, key, new DartList<DigOp>(), 15L);
                    Comprobar.Expect(again.Spots, m.Spots);
                    // A media resolución, los mismos (no saltan al cambiar).
                    Comprobar.Expect(DigChunkMesherLib.BuildDigSection(@base, @field, key, new DartList<DigOp>(), 15L, stride: 2L).Spots, m.Spots);
                    for (long i = 0; i + 3 < m.Spots.Length; i += 4L)
                    {
                        var p = Vector3.Create((double)m.Spots[i], (double)m.Spots[i + 1], (double)m.Spots[i + 2]);
                        var pu = p.Normalized();
                        double gp = ground(pu);
                        bool floor = (double)m.Spots[i + 3] == DigChunkMesherLib.SpotFloor;
                        if (floor)
                        {
                            floors++;
                        }
                        else
                        {
                            ceilings++;
                        }
                        double side = floor ? 1.0 : -1.0;
                        // Del lado de la cueva, hueco; del otro, roca.
                        var inCave = p + (pu * (0.3 * side));
                        var inRock = p - (pu * (0.3 * side));
                        Comprobar.Expect(@field.Density(inCave.X, inCave.Y, inCave.Z, gp), Comprobar.LessThan(0L));
                        Comprobar.Expect(@field.Density(inRock.X, inRock.Y, inRock.Z, gp), Comprobar.GreaterThan(0L));
                        // Picar no los mueve: salen sin lo picado.
                        var dug = DigChunkMesherLib.BuildDigSection(@base, @field, key, DartList<DigOp>.Of(new DigOp[] { DigOp.Carve(p + (pu * 0.5)) }), 15L);
                        Comprobar.Expect(dug.Spots, m.Spots);
                    }
                }
            }
            Comprobar.Expect(floors, Comprobar.GreaterThan(3L));
            Comprobar.Expect(ceilings, Comprobar.GreaterThan(3L));
        });
        Comprobar.Test("media resolución: ~4 veces menos triángulos y la misma forma", () =>
        {
            long fine = 0;
            long coarse = 0;
            for (long a = -8; a <= 8; a += 2L)
            {
                var dir = ((up * sea) + (e1 * (a * 3.0))).Normalized();
                (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                double g = ground(dir);
                foreach (long s in DigChunkMesherLib.SectionsBetween(sea, g - 70L, g - 16L))
                {
                    long key = VoxelGrid.SectionKey(k, s);
                    var m1 = DigChunkMesherLib.BuildDigSection(@base, @field, key, new DartList<DigOp>(), 15L);
                    var m2 = DigChunkMesherLib.BuildDigSection(@base, @field, key, new DartList<DigOp>(), 15L, stride: 2L);
                    fine += m1.TriangleCount;
                    coarse += m2.TriangleCount;
                    // Cada vértice de la media cae cerca de la superficie del campo.
                    for (long v = 0; v < (D.DivInt(m2.Positions.Length, 3)); v += 7L)
                    {
                        var p = Vector3.Create((double)m2.Positions[v * 3], (double)m2.Positions[v * 3 + 1], (double)m2.Positions[v * 3 + 2]) + m2.Origin;
                        double gp = ground(p.Normalized());
                        // Con el corrimiento de la pared (§7), hasta ~0,1 u más; y con
                        // los cantos de la roca (§14), otro tanto.
                        Comprobar.Expect(System.Math.Abs(@field.Density(p.X, p.Y, p.Z, gp)), Comprobar.LessThan(0.85));
                    }
                }
            }
            Comprobar.Expect(fine, Comprobar.GreaterThan(1000L));
            Comprobar.Expect((double)coarse / fine, Comprobar.InInclusiveRange(0.15, 0.35));
        });
        Comprobar.Test("entre resoluciones, el faldón de la media tapa la rendija", () =>
        {
            // Dos secciones apiladas: abajo entera, arriba media con faldón abajo.
            // Cada arista suelta de la entera (en la costura) queda a menos de
            // 0,3 u de algún triángulo de la media.
            long @checked = 0;
            long extra = 0;
            for (long a = -20; a <= 20 && @checked < 20; a += 2L)
            {
                var dir = ((up * sea) + (e1 * (a * 3.0))).Normalized();
                (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                double g = ground(dir);
                var list = DigChunkMesherLib.SectionsBetween(sea, g - 70L, g - 16L).ToList();
                for (long i = 0; i + 1 < list.Length && @checked < 20; i++)
                {
                    long lowKey = VoxelGrid.SectionKey(k, list[i]);
                    long highKey = VoxelGrid.SectionKey(k, list[i + 1]);
                    var fine = DigChunkMesherLib.BuildDigSection(@base, @field, lowKey, new DartList<DigOp>(), 15L);
                    var coarse = DigChunkMesherLib.BuildDigSection(@base, @field, highKey, new DartList<DigOp>(), 15L, stride: 2L, skirt: DigSides.Low);
                    var bare = DigChunkMesherLib.BuildDigSection(@base, @field, highKey, new DartList<DigOp>(), 15L, stride: 2L);
                    if (fine.IsEmpty || coarse.IsEmpty)
                    {
                        continue;
                    }
                    if ((fine.Touches & DigSides.High) == 0)
                    {
                        continue;
                    }
                    // El faldón nunca quita triángulos (y en total suma).
                    Comprobar.Expect(coarse.TriangleCount, Comprobar.GreaterThanOrEqualTo(bare.TriangleCount));
                    extra += coarse.TriangleCount - bare.TriangleCount;
                    // Los vértices de la entera en su última capa: cerca de la media.
                    double top = sea + (list[i + 1] * VoxelGrid.SectionLayers) * VoxelGrid.Layer;
                    var cp = D.Build(new DartList<Vector3>(), l6_ =>
                    {
                        for (long v = 0; v < (D.DivInt(coarse.Positions.Length, 3)); v++)
                        {
                            l6_.Add(Vector3.Create((double)coarse.Positions[v * 3], (double)coarse.Positions[v * 3 + 1], (double)coarse.Positions[v * 3 + 2]) + coarse.Origin);
                        }
                    });
                    for (long v = 0; v < (D.DivInt(fine.Positions.Length, 3)); v++)
                    {
                        var p = Vector3.Create((double)fine.Positions[v * 3], (double)fine.Positions[v * 3 + 1], (double)fine.Positions[v * 3 + 2]) + fine.Origin;
                        if (System.Math.Abs((p.Length - top)) > 0.2)
                        {
                            continue;
                        }
                        double best = DartDouble.Infinity;
                        foreach (var c in cp)
                        {
                            best = System.Math.Min(best, c.DistanceTo(p));
                        }
                        Comprobar.Expect(best, Comprobar.LessThan(0.45));
                        @checked++;
                    }
                }
            }
            Comprobar.Expect(@checked, Comprobar.GreaterThan(5L));
            Comprobar.Expect(extra, Comprobar.GreaterThan(0L));
        });
    }
}
