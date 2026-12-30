// Traducido de test/features/digging/caras_picado_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CarasPicadoTestLib
{

    /// <summary>
    /// Los hoyos del pico se ven enteros (`picar.md` §5.2): el motor no dibuja
    /// los triángulos que ve de espaldas, así que desde los ojos del viajero
    /// todo rayo que entra al hoyo tiene que dar en una cara **de frente**.
    /// </summary>
    public static void MainOf()
    {
        foreach (long seed in DartList<long>.Of(new long[] { 42L, 43L, 44L }))
        {
            Comprobar.Test($"hoyos picados en ángulo, semilla {seed}: nada se ve a través", () =>
            {
                var @base = DigBase.Of(new PlanetConfig(seed: seed));
                var rnd = new DartRandom(seed);
                long holes = 0;
                long rays = 0;
                long misses = 0;
                long reversed = 0;
                while (holes < 40)
                {
                    var dir = VoxelGrid.ColumnDirection(VoxelGrid.ColumnKey(rnd.NextInt(6L), 20000 + rnd.NextInt(90000L), 20000 + rnd.NextInt(90000L)));
                    (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
                    double ground = @base.RadiusAt(f.Face, f.U, f.V);
                    if (ground < @base.PlanetRadius + 1L)
                    {
                        continue;
                    }
                    var e1 = dir.Cross(Vector3.Create(0.3, 0.9, 0.1));
                    e1.Normalize();
                    var e2 = dir.Cross(e1);
                    e2.Normalize();
                    double az = rnd.NextDouble() * 2L * System.Math.PI;
                    var eye = (dir * (ground + 1.2)) + (((e1 * System.Math.Cos(az)) + (e2 * System.Math.Sin(az))) * (0.4 + rnd.NextDouble()));
                    // En una ladera el ojo puede quedar dentro de la loma.
                    (long Face, double U, double V) g = VoxelGrid.FaceUv(eye.Normalized());
                    if (eye.Length < @base.RadiusAt(g.Face, g.U, g.V) + 0.3)
                    {
                        continue;
                    }
                    double spread = 0.1 + rnd.NextDouble() * 0.7;
                    Vector3 aim(double wide)
                    {
                        return (dir * (ground - 0.3)) + (((e1 * (rnd.NextDouble() - 0.5)) + (e2 * (rnd.NextDouble() - 0.5))) * (2L * wide));
                    }
                    // Los golpes, cada uno donde da la mirada (0,08 u adentro).
                    var ops = new DigOps(@base.PlanetRadius);
                    double density(Vector3 p)
                    {
                        (long Face, double U, double V) g2 = VoxelGrid.FaceUv(p.Normalized());
                        double r = p.Length;
                        return DigOps.ApplyAll(@base.RadiusAt(g2.Face, g2.U, g2.V) - r, p.X, p.Y, p.Z, r, ops.Placed.ToList());
                    }
                    long blows = 1 + rnd.NextInt(14L);
                    for (long b = 0; b < blows; b++)
                    {
                        var look = (aim(spread) - eye);
                        look.Normalize();
                        for (double s = 0.0; s < 4L; s += 0.03)
                        {
                            var p = eye + (look * s);
                            if (density(p) <= 0L)
                            {
                                continue;
                            }
                            ops.Push(DigOp.Carve(p + (look * 0.08)));
                            break;
                        }
                    }
                    if (ops.Length == 0)
                    {
                        continue;
                    }
                    holes++;
                    var set = D.Build(new DartSet<long>(), l1_ =>
                    {
                        foreach (var o in ops.Placed)
                        {
                            l1_.AddAll(ops.ShownFor(o));
                        }
                    });
                    DigController.FillCorners(set);
                    DartList<(Vector3, Vector3, Vector3)> tris = new DartList<(Vector3, Vector3, Vector3)>();
                    var edges = new DartMap<(string, string), long>();
                    var mid = new DartMap<(string, string), Vector3>();
                    foreach (long ch in set)
                    {
                        var m = DigChunkMesherLib.BuildDigChunk(@base, ch, ops.OpsFor(ch), CarasPicadoTestLib._sides(set, ch));
                        Vector3 at(long v)
                        {
                            return Vector3.Create((double)m.Positions[v * 3], (double)m.Positions[v * 3 + 1], (double)m.Positions[v * 3 + 2]);
                        }
                        // Relativo al ojo: en 32 bits, a radio 12 500 se pierde medio
                        // milímetro.
                        var o = m.Origin - eye;
                        for (long t = 0; t < m.Indices.Length; t += 3L)
                        {
                            var v = D.Build(new DartList<Vector3>(), l2_ =>
                            {
                                for (long q = 0; q < 3; q++)
                                {
                                    l2_.Add(o + at((long)m.Indices[t + q]));
                                }
                            });
                            tris.Add((v[0], v[1], v[2]));
                            var id = D.Build(new DartList<string>(), l3_ =>
                            {
                                foreach (var p in v)
                                {
                                    l3_.Add($"{D.Round((p.X * 2e3))},{D.Round((p.Y * 2e3))},{D.Round((p.Z * 2e3))}");
                                }
                            });
                            if (id.ToSet().Length < 3)
                            {
                                continue;
                            }
                            for (long q = 0; q < 3; q++)
                            {
                                var a = id[q];
                                var b = id[D.Mod((q + 1), 3)];
                                bool up = string.CompareOrdinal(a, b) < 0;
                                (string, string) e = up ? (a, b) : (b, a);
                                edges[e] = (edges.Get(e) ?? 0) + (up ? 1L : -1L);
                                mid[e] = eye + ((v[q] + v[D.Mod((q + 1), 3)]) * 0.5);
                            }
                        }
                    }
                    // Lejos de la fila del borde (esa se voltea a propósito para mirar
                    // al aire), cada arista va una vez en cada sentido.
                    foreach (var e in edges.Entries)
                    {
                        if ((D.L(e.Value) != 0) && (!CarasPicadoTestLib._nearBorder(set, mid[(((string, string))(object)e.Key)])))
                        {
                            reversed++;
                        }
                    }
                    for (long k = 0; k < 300; k++)
                    {
                        var look = (aim(spread + 0.3) - eye);
                        look.Normalize();
                        // Solo los que dan en la roca de lo re-mallado: afuera está el
                        // terreno de alturas.
                        Vector3 rock = default;
                        for (double s = 0.0; s < 4L && (rock is null); s += 0.05)
                        {
                            if (density(eye + (look * s)) > 0L)
                            {
                                rock = eye + (look * s);
                            }
                        }
                        if ((rock is null) || CarasPicadoTestLib._nearBorder(set, rock))
                        {
                            continue;
                        }
                        rays++;
                        if (!tris.Any(((Vector3, Vector3, Vector3) t) => CarasPicadoTestLib._frontHit(look, t)))
                        {
                            misses++;
                        }
                    }
                }
                D.Print(($"semilla {seed}: {holes} hoyos, {reversed} aristas al revés, " + $"{misses} de {rays} rayos sin cara de frente"));
                Comprobar.Expect(misses, 0L);
                Comprobar.Expect(reversed, 0L);
            });
        }
    }

    public static long _sides(DartSet<long> set, long k)
    {
        long f = VoxelGrid.FaceOfChunk(k);
        long a = VoxelGrid.CiOf(k);
        long b = VoxelGrid.CjOf(k);
        bool has(long x, long y)
        {
            return set.Contains(VoxelGrid.ChunkKey(f, x, y));
        }
        return (((has(a - 1, b) ? DigSides.LowI : 0L) | (has(a + 1, b) ? DigSides.HighI : 0L)) | (has(a, b - 1) ? DigSides.LowJ : 0L)) | (has(a, b + 1) ? DigSides.HighJ : 0L);
    }

    /// <summary>Si [p] está a menos de una columna y media del borde de [set].</summary>
    public static bool _nearBorder(DartSet<long> set, Vector3 p)
    {
        (long Face, double U, double V) f = VoxelGrid.FaceUv(p.Normalized());
        double i = (f.U + 1L) / VoxelGrid.CellSize;
        double j = (f.V + 1L) / VoxelGrid.CellSize;
        foreach (double di in DartList<double>.Unmodifiable(new double[] { -1.5, 0.0, 1.5 }))
        {
            foreach (double dj in DartList<double>.Unmodifiable(new double[] { -1.5, 0.0, 1.5 }))
            {
                if (!set.Contains(VoxelGrid.ChunkKey(f.Face, D.DivInt(D.Floor((i + di)), VoxelGrid.Chunk), D.DivInt(D.Floor((j + dj)), VoxelGrid.Chunk))))
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>Si el rayo [d] desde el origen da en [tri] por su cara de frente.</summary>
    public static bool _frontHit(Vector3 d, (Vector3, Vector3, Vector3) tri)
    {
        var (a, b, c) = tri;
        var e1 = b - a;
        var e2 = c - a;
        if (e1.Cross(e2).Dot(d) >= 0L)
        {
            return false;
        }
        var h = d.Cross(e2);
        double det = e1.Dot(h);
        if (System.Math.Abs(det) < 1e-12)
        {
            return false;
        }
        var s = -a;
        double u = s.Dot(h) / det;
        if (u < (-1e-4) || u > 1L + 1e-4)
        {
            return false;
        }
        var q = s.Cross(e1);
        double v = d.Dot(q) / det;
        if (v < (-1e-4) || u + v > 1L + 1e-4)
        {
            return false;
        }
        return (e2.Dot(q) / det) > 0L;
    }
}
