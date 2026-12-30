// Traducido de test/features/digging/costura_terreno_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CosturaTerrenoTestLib
{

    /// <summary>
    /// El borde entre los trozos de voxels y el terreno de alturas, mirado de
    /// costado (`cuevas_v2.md` §13.12): por la rendija no se ve por debajo del
    /// suelo.
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var sampler = new TerrainSampler(config);
        var @base = DigBase.Of(config);
        const double cell = 0.0000152587890625;
        (double, double) colOf(Vector3 p)
        {
            (long Face, double U, double V) f = VoxelGrid.FaceUv(p.Normalized());
            return (((f.U + 1L) / cell) / 2L, ((f.V + 1L) / cell) / 2L);
        }
        double under(Vector3 p)
        {
            (long Face, double U, double V) f = VoxelGrid.FaceUv(p.Normalized());
            return @base.RadiusAt(f.Face, f.U, f.V) - p.Length;
        }
        // Un bloque de 3 × 3 trozos sin picar, con un desnivel entre [lo] y [hi].
        long site(double lo, double hi)
        {
            var rnd = new DartRandom(42L);
            for (long n = 0; n < 20000; n++)
            {
                long k = VoxelGrid.ChunkKey(rnd.NextInt(6L), 8 + rnd.NextInt(VoxelGrid.Chunks - 16), 8 + rnd.NextInt(VoxelGrid.Chunks - 16));
                (double Hi, double Lo) r = DigChunkMesherLib.DigRangeOf(@base, k, new DartList<DigOp>());
                double drop = r.Hi - r.Lo - 0.9;
                if (r.Lo > config.Radius + 1L && drop > lo && drop < hi)
                {
                    return k;
                }
            }
            throw new DartStateError("sin sitio");
        }
        // Rayos inclinados que cruzan el borde y no tocan nada.
        (long Holes, long Rays) measure(long mid, long stride, long level)
        {
            long face = VoxelGrid.FaceOfChunk(mid);
            long a0 = VoxelGrid.CiOf(mid);
            long b0 = VoxelGrid.CjOf(mid);
            var set = D.Build(new DartSet<long>(), l1_ =>
            {
                for (long a = -1; a <= 1; a++)
                {
                    for (long b = -1; b <= 1; b++)
                    {
                        l1_.Add(VoxelGrid.ChunkKey(face, a0 + a, b0 + b));
                    }
                }
            });
            DartList<(Vector3, Vector3, Vector3)> tris = new DartList<(Vector3, Vector3, Vector3)>();
            var grid = new DartMap<long, DartList<long>>();
            long ci = a0 * 8 + 4;
            long cj = b0 * 8 + 4;
            void add(Vector3 a, Vector3 b, Vector3 c)
            {
                var p = DartList<(double, double)>.Of(new (double, double)[] { colOf(a), colOf(b), colOf(c) });
                long i0 = D.Floor(p.Map(((double, double) q) => q.Item1).Reduce(System.Math.Min));
                long i1 = D.Floor(p.Map(((double, double) q) => q.Item1).Reduce(System.Math.Max));
                long j0 = D.Floor(p.Map(((double, double) q) => q.Item2).Reduce(System.Math.Min));
                long j1 = D.Floor(p.Map(((double, double) q) => q.Item2).Reduce(System.Math.Max));
                if (i1 < ci - 30 || i0 > ci + 30 || j1 < cj - 30 || j0 > cj + 30)
                {
                    return;
                }
                tris.Add((a, b, c));
                for (long i = System.Math.Max(i0, ci - 30); i <= System.Math.Min((double)i1, (double)(ci + 30)); i++)
                {
                    for (long j = System.Math.Max(j0, cj - 30); j <= System.Math.Min((double)j1, (double)(cj + 30)); j++)
                    {
                        (grid[i * 200000 + j] ??= new DartList<long>()).Add(tris.Length - 1);
                    }
                }
            }
            foreach (long k in set)
            {
                long a = VoxelGrid.CiOf(k);
                long b = VoxelGrid.CjOf(k);
                bool has(long x, long y)
                {
                    return set.Contains(VoxelGrid.ChunkKey(face, x, y));
                }
                long sides = (((has(a - 1, b) ? DigSides.LowI : 0L) | (has(a + 1, b) ? DigSides.HighI : 0L)) | (has(a, b - 1) ? DigSides.LowJ : 0L)) | (has(a, b + 1) ? DigSides.HighJ : 0L);
                (double Hi, double Lo) r = DigChunkMesherLib.DigRangeOf(@base, k, new DartList<DigOp>());
                foreach (long s in DigChunkMesherLib.SectionsBetween(config.Radius, r.Lo, r.Hi))
                {
                    var m2 = DigChunkMesherLib.BuildDigSection(@base, null, VoxelGrid.SectionKey(k, s), new DartList<DigOp>(), sides, stride: stride);
                    Vector3 at2(long v)
                    {
                        return m2.Origin + Vector3.Create((double)m2.Positions[v * 3], (double)m2.Positions[v * 3 + 1], (double)m2.Positions[v * 3 + 2]);
                    }
                    for (long t = 0; t < m2.Indices.Length; t += 3L)
                    {
                        add(at2((long)m2.Indices[t]), at2((long)m2.Indices[t + 1]), at2((long)m2.Indices[t + 2]));
                    }
                }
            }
            long n = D.Shl(1L, level);
            double uc = (-1L) + (a0 * 16 + 8) * cell;
            double vc = (-1L) + (b0 * 16 + 8) * cell;
            var key = new PatchKey(face, level, D.Floor((((uc + 1L) / 2L) * n)), D.Floor((((vc + 1L) / 2L) * n)));
            var m = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, 256L, sinkChunks: set);
            Vector3 at(long v)
            {
                return Vector3.Create((double)m.Positions[v * 3], (double)m.Positions[v * 3 + 1], (double)m.Positions[v * 3 + 2]);
            }
            for (long t = 0; t < m.Indices.Length; t += 3L)
            {
                add(at((long)m.Indices[t]), at((long)m.Indices[t + 1]), at((long)m.Indices[t + 2]));
            }
            // La distancia a la cara de frente más cercana (las de espaldas no se
            // dibujan).
            double? cast(Vector3 o, Vector3 dir, double len)
            {
                var seen = new DartSet<long>();
                double? best = default;
                for (double s = 0.0; s <= len; s += 0.03)
                {
                    (double, double) c = colOf(o + (dir * s));
                    foreach (long t in grid[D.Floor(c.Item1) * 200000 + D.Floor(c.Item2)] ?? new DartList<long>())
                    {
                        if (!seen.Add(t))
                        {
                            continue;
                        }
                        var (p, q, r) = tris[t];
                        var e1 = q - p;
                        var e2 = r - p;
                        var h = dir.Cross(e2);
                        double det = e1.Dot(h);
                        if (det < 1e-12)
                        {
                            continue;
                        }
                        var w = o - p;
                        double u = w.Dot(h) / det;
                        if (u < (-1e-3) || u > 1.001)
                        {
                            continue;
                        }
                        var x = w.Cross(e1);
                        double v = dir.Dot(x) / det;
                        if (v < (-1e-3) || u + v > 1.001)
                        {
                            continue;
                        }
                        double d = e2.Dot(x) / det;
                        if (d > 0.001 && d < (best ?? len))
                        {
                            best = d;
                        }
                    }
                }
                return best;
            }
            long rays = 0;
            long holes = 0;
            for (double i = -25.03; i < 25.1; i += 1.07)
            {
                for (double j = -25.03; j < 25.1; j += 1.07)
                {
                    if (System.Math.Max(System.Math.Abs(i), System.Math.Abs(j)) < 22.5)
                    {
                        continue;
                    }
                    double u = uc + i * cell;
                    double v = vc + j * cell;
                    if (u <= key.U0 || v <= key.V0 || u >= key.U0 + key.Size || v >= key.V0 + key.Size)
                    {
                        continue;
                    }
                    var d = VoxelGrid.Direction(face, u, v);
                    var p = d * @base.RadiusAt(face, u, v);
                    var e1 = d.Cross(Vector3.Create(0.3, 0.5, 0.81)).Normalized();
                    var e2 = d.Cross(e1);
                    for (long az = 0; az < 8; az++)
                    {
                        foreach (double el in DartList<double>.Of(new double[] { 0.15, 0.45 }))
                        {
                            var h = (e1 * System.Math.Cos((az * System.Math.PI) / 4L)) + (e2 * System.Math.Sin((az * System.Math.PI) / 4L));
                            var dir = ((h * System.Math.Cos(el)) - (d * System.Math.Sin(el))).Normalized();
                            var eye = p - (dir * 1.5);
                            // El ojo, por encima de lo dibujado; el final, bajo el suelo.
                            double? down = cast(eye + (d * 3.0), -d, 7.0);
                            if ((down is null) || down.Value < 3.05)
                            {
                                continue;
                            }
                            if (under(p + (dir * 2.5)) < 0.35)
                            {
                                continue;
                            }
                            rays++;
                            if (cast(eye, dir, 4.0) is not null)
                            {
                                continue;
                            }
                            // De 0,05 u o más: los rayos de al lado tampoco tocan nada (una
                            // grieta más fina, en la cuarta resolución, es menos de un
                            // píxel).
                            long wide = DartList<Vector3>.Of(new Vector3[] { e1, -e1, e2, -e2, d, -d }).Where((Vector3 q) => cast(eye + (q * 0.025), dir, 4.0) is null).Length;
                            if (wide >= 2)
                            {
                                holes++;
                            }
                        }
                    }
                }
            }
            return (Holes: holes, Rays: rays);
        }
        Comprobar.Test("la malla de un trozo soltado espera a que su suelo se cierre", () =>
        {
            var patch = new PatchKey(2L, 7L, 40L, 40L);
            var other = new PatchKey(2L, 7L, 90L, 90L);
            var d = patch.CenterDirection;
            (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
            long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
            bool done(DartList<PatchKey> dirty, DartList<PatchKey> job)
            {
                return TerrainRenderer.SinkDone(k, dirty: dirty, job: job);
            }
            Comprobar.Expect(done(DartList<PatchKey>.Of(new PatchKey[] { patch }), new DartList<PatchKey>()), Comprobar.IsFalse, reason: "espera a rehacerse");
            Comprobar.Expect(done(new DartList<PatchKey>(), DartList<PatchKey>.Of(new PatchKey[] { patch })), Comprobar.IsFalse, reason: "se está armando");
            Comprobar.Expect(done(DartList<PatchKey>.Of(new PatchKey[] { other }), DartList<PatchKey>.Of(new PatchKey[] { other })), Comprobar.IsTrue, reason: "son de otro lugar");
            Comprobar.Expect(done(new DartList<PatchKey>(), new DartList<PatchKey>()), Comprobar.IsTrue);
        });
        foreach (var it2_ in DartList<(string, double, double)>.Of(new (string, double, double)[]
        {
            ("llano", 0.2, 0.8),
            ("ladera", 1.8, 4.0),
        }))
        {
            var name = it2_.Item1;
            double lo = it2_.Item2;
            double hi = it2_.Item3;
            Comprobar.Test($"por el borde no se ve por debajo del suelo: {name}", () =>
            {
                long k = site(lo, hi);
                foreach (var it3_ in DartList<(long, long)>.Of(new (long, long)[] { (1L, 7L), (2L, 7L), (4L, 6L) }))
                {
                    long stride = it3_.Item1;
                    long level = it3_.Item2;
                    (long Holes, long Rays) r = measure(k, stride, level);
                    D.Print(($"{name}, resolución {stride}, parche {level}: " + $"{r.Holes} de {r.Rays} rayos por la rendija"));
                    Comprobar.Expect(r.Rays, Comprobar.GreaterThan(500L));
                    Comprobar.Expect(r.Holes, 0L);
                }
            });
        }
    }
}
