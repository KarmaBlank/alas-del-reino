// Traducido de test/features/scenery/tree_cut_probe.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class TreeCutProbeLib
{

    /// <summary>
    /// Lo primero que toca un rayo en una malla: a qué distancia y si es por
    /// el frente de la cara. Por atrás quiere decir que se coló por un hueco.
    /// </summary>
    public static (bool Front, double T)? FirstHit(MeshArraysOfMeshArrays m, Vector3 o, Vector3 d, System.Func<long, bool> where = null)
    {
        (bool Front, double T)? best = default;
        uint[] ix = m.Indices;
        float[] p = m.Positions;
        for (long t = 0; t < ix.Length; t += 3L)
        {
            if ((where is not null) && (!where(D.DivInt(t, 3))))
            {
                continue;
            }
            long a = (long)ix[t] * 3;
            long b = (long)ix[t + 1] * 3;
            long c = (long)ix[t + 2] * 3;
            double e1x = (double)p[b] - (double)p[a];
            double e1y = (double)p[b + 1] - (double)p[a + 1];
            double e1z = (double)p[b + 2] - (double)p[a + 2];
            double e2x = (double)p[c] - (double)p[a];
            double e2y = (double)p[c + 1] - (double)p[a + 1];
            double e2z = (double)p[c + 2] - (double)p[a + 2];
            double hx = d.Y * e2z - d.Z * e2y;
            double hy = d.Z * e2x - d.X * e2z;
            double hz = d.X * e2y - d.Y * e2x;
            double det = e1x * hx + e1y * hy + e1z * hz;
            if (System.Math.Abs(det) < 1e-14)
            {
                continue;
            }
            double sx = o.X - (double)p[a];
            double sy = o.Y - (double)p[a + 1];
            double sz = o.Z - (double)p[a + 2];
            double u = (sx * hx + sy * hy + sz * hz) / det;
            if (u < 0L || u > 1L)
            {
                continue;
            }
            double qx = sy * e1z - sz * e1y;
            double qy = sz * e1x - sx * e1z;
            double qz = sx * e1y - sy * e1x;
            double v = (d.X * qx + d.Y * qy + d.Z * qz) / det;
            if (v < 0L || u + v > 1L)
            {
                continue;
            }
            double k = (e2x * qx + e2y * qy + e2z * qz) / det;
            if (k <= 1e-6 || ((best is not null) && k >= best.Value.T))
            {
                continue;
            }
            // det > 0: la normal (antihoraria) mira contra el rayo.
            best = (Front: det > 0L, T: k);
        }
        return best;
    }

    /// <summary>
    /// Rayos desde afuera hacia la grieta en [at] (radio [r]): cuántos entran
    /// por un hueco de la malla cortada [cut] donde la entera [whole] no tenía.
    /// </summary>
    public static (long Leaks, long Rays) Leaks(MeshArraysOfMeshArrays whole, MeshArraysOfMeshArrays cut, Vector3 at, Vector3 side, double r, long count = 400, long seed = 1)
    {
        var rng = new DartRandom(seed);
        bool bark(MeshArraysOfMeshArrays m, long t)
        {
            double a = (double)m.Colors[(long)m.Indices[t * 3] * 4 + 3];
            return a < 0.45 || a > 0.97;
        }
        long rays = 0;
        long bad = 0;
        for (long i = 0; i < count; i++)
        {
            double turn = (rng.NextDouble() - 0.5) * System.Math.PI * 0.9;
            double tilt = (rng.NextDouble() - 0.35) * 1.2;
            var dir = (Matrix3.RotationY(turn).Transformed(side) + Vector3.Create(0.0, tilt, 0.0));
            dir.Normalize();
            var to = at + (Vector3.Create(rng.NextDouble() - 0.5, rng.NextDouble() - 0.5, rng.NextDouble() - 0.5) * (2L * r));
            var o = to + (dir * (r * 12L));
            (bool Front, double T)? before = TreeCutProbeLib.FirstHit(whole, o, -dir, where: (long t) => bark(whole, t));
            if ((before is not null) && (!before.Value.Front))
            {
                continue;
            }
            (bool Front, double T)? after = TreeCutProbeLib.FirstHit(cut, o, -dir, where: (long t) => bark(cut, t));
            if (after is null)
            {
                continue;
            }
            rays++;
            if (!after.Value.Front)
            {
                bad++;
            }
        }
        return (Leaks: bad, Rays: rays);
    }

    /// <summary>
    /// Cuántos cubitos de madera de lado [step]·[r] quedan sueltos (sin tocar
    /// nada que llegue al borde) alrededor del tronco, hasta 3,4 radios y entre
    /// el suelo y 0,9 u. La malla debe ser cerrada.
    /// </summary>
    public static long Floating(MeshArraysOfMeshArrays m, double r, double step)
    {
        double s = r * step;
        long n = D.Ceil((3.4 / step)) * 2 + 1;
        long h = D.Ceil((0.9 / s)) + 1;
        long half = D.DivInt(n, 2);
        var solid = DartList<bool>.Filled(n * n * h, false);
        long at(long x, long y, long z)
        {
            return (y * n + z) * n + x;
        }
        // Por columnas: cada cara que cruza suma o resta una vuelta de ahí para
        // abajo.
        var turns = DartList<long>.Filled(solid.Length, 0L);
        for (long t = 0; t < m.TriangleCount; t++)
        {
            double a = (double)m.Colors[(long)m.Indices[t * 3] * 4 + 3];
            if (a > 0.45 && a < 0.97)
            {
                continue;
            }
            var p = D.Build(new DartList<Vector3>(), l1_ =>
            {
                for (long k = 0; k < 3; k++)
                {
                    l1_.Add(m.Position((long)m.Indices[t * 3 + k]));
                }
            });
            double area = (p[1].X - p[0].X) * (p[2].Z - p[0].Z) - (p[1].Z - p[0].Z) * (p[2].X - p[0].X);
            if (area == 0)
            {
                continue;
            }
            long cell(double v)
            {
                return D.Floor((v / s)) + half;
            }
            long x0 = System.Math.Max(0L, cell(p.Map((Vector3 q) => q.X).Reduce(System.Math.Min)));
            long x1 = System.Math.Min(n - 1, cell(p.Map((Vector3 q) => q.X).Reduce(System.Math.Max)) + 1);
            long z0 = System.Math.Max(0L, cell(p.Map((Vector3 q) => q.Z).Reduce(System.Math.Min)));
            long z1 = System.Math.Min(n - 1, cell(p.Map((Vector3 q) => q.Z).Reduce(System.Math.Max)) + 1);
            for (long z = z0; z <= z1; z++)
            {
                for (long x = x0; x <= x1; x++)
                {
                    // Corrido un pelo, para no caer justo en una arista.
                    double px = (x - half) * s + s * 0.01371;
                    double pz = (z - half) * s + s * 0.02113;
                    double e(Vector3 a2, Vector3 b)
                    {
                        return ((b.X - a2.X) * (pz - a2.Z) - (b.Z - a2.Z) * (px - a2.X)) / area;
                    }
                    double w2 = e(p[0], p[1]);
                    double w0 = e(p[1], p[2]);
                    double w1 = e(p[2], p[0]);
                    if (w0 < 0L || w1 < 0L || w2 < 0L)
                    {
                        continue;
                    }
                    double y = p[0].Y * w0 + p[1].Y * w1 + p[2].Y * w2;
                    long top = System.Math.Min(h - 1, D.Floor((y / s)));
                    for (long k = 0; k <= top; k++)
                    {
                        turns[at(x, k, z)] += (area < 0L) ? 1L : -1L;
                    }
                }
            }
        }
        long total = 0;
        for (long i = 0; i < solid.Length; i++)
        {
            solid[i] = turns[i] > 0;
            if (solid[i])
            {
                total++;
            }
        }
        DartList<long> queue = new DartList<long>();
        for (long y = 0; y < h; y++)
        {
            for (long z = 0; z < n; z++)
            {
                for (long x = 0; x < n; x++)
                {
                    bool edge = (y == 0) || (y == (h - 1)) || (x == 0) || (z == 0) || (x == (n - 1)) || (z == (n - 1));
                    if (edge && solid[at(x, y, z)])
                    {
                        solid[at(x, y, z)] = false;
                        queue.Add(at(x, y, z));
                    }
                }
            }
        }
        long reached = 0;
        while (queue.IsNotEmpty)
        {
            long i = queue.RemoveLast();
            reached++;
            long x = D.Mod(i, n);
            long z = D.Mod((D.DivInt(i, n)), n);
            long y = D.DivInt(i, (n * n));
            for (long dy = -1; dy <= 1; dy++)
            {
                for (long dz = -1; dz <= 1; dz++)
                {
                    for (long dx = -1; dx <= 1; dx++)
                    {
                        long a = x + dx;
                        long b = y + dy;
                        long c = z + dz;
                        if (a < 0 || b < 0 || c < 0 || a >= n || b >= h || c >= n)
                        {
                            continue;
                        }
                        if (!solid[at(a, b, c)])
                        {
                            continue;
                        }
                        solid[at(a, b, c)] = false;
                        queue.Add(at(a, b, c));
                    }
                }
            }
        }
        return total - reached;
    }

    /// <summary>
    /// Las dos orillas de la grieta de [cut] a la altura de [entry], mirando el
    /// tronco desde afuera contra [from] (horizontal): dónde empieza y dónde
    /// termina la madera a la vista, sobre la corteza de la malla entera
    /// [whole]. Null si no se ve.
    /// </summary>
    public static (Vector3 A, Vector3 B)? MouthAt(MeshArraysOfMeshArrays whole, MeshArraysOfMeshArrays cut, Vector3 entry, Vector3 from, double r)
    {
        bool bark(MeshArraysOfMeshArrays m, long t)
        {
            double a2 = (double)m.Colors[(long)m.Indices[t * 3] * 4 + 3];
            return a2 < 0.45 || a2 > 0.97;
        }
        var across = Vector3.Create(0.0, 1.0, 0.0).Cross(from);
        across.Normalize();
        Vector3 edge(double way)
        {
            Vector3 last = default;
            for (long i = 0; i <= 150; i++)
            {
                var o = entry + (across * (way * i * r * 0.01)) + (from * (r * 8L));
                (bool Front, double T)? a2 = TreeCutProbeLib.FirstHit(whole, o, -from, where: (long t) => bark(whole, t));
                (bool Front, double T)? b2 = TreeCutProbeLib.FirstHit(cut, o, -from, where: (long t) => bark(cut, t));
                if ((a2 is null) || ((b2 is not null) && b2.Value.T - a2.Value.T < r * 1e-3))
                {
                    break;
                }
                last = o - (from * a2.Value.T);
            }
            return last;
        }
        var a = edge(-1.0);
        var b = edge(1.0);
        return ((a is null) || (b is null)) ? ((Vector3 A, Vector3 B)?)(null) : ((Vector3 A, Vector3 B)?)((A: a, B: b));
    }
}
