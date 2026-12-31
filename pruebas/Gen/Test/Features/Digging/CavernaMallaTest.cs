// Traducido de test/features/digging/caverna_malla_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CavernaMallaTestLib
{

    /// <summary>
    /// La malla de una caverna de verdad (`picar.md` §5, §15.3): vista desde
    /// adentro, cerrada y sin caras colgando en el aire. Antes `touched()`
    /// contaba columnas de 0,30 u (miden 0,11–0,19) y dejaba trozos de la sala
    /// sin vecino: sus bordes se pegaban al suelo y bajaban como cortinas
    /// oscuras por el medio de la sala.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("el ancho de columna local nunca pasa el de verdad", () =>
        {
            const double r = 12500.0;
            for (long i = 0; i <= 20; i++)
            {
                for (long j = 0; j <= 20; j++)
                {
                    double u = (-1L) + i * 0.0999;
                    double v = (-1L) + j * 0.0999;
                    long c = VoxelGrid.ColumnAt(VoxelGrid.Direction(0L, u, v));
                    double w = VoxelGrid.LocalColumnWidth(c, r);
                    Comprobar.Expect(w, Comprobar.InInclusiveRange(0.1, 0.2));
                }
            }
        });
        Comprobar.Test("una caverna real se malla cerrada, sin caras en el aire", () =>
        {
            var config = new PlanetConfig(seed: 42L);
            var @base = DigBase.Of(config);
            double sea = config.Radius;
            double ground(Vector3 d)
            {
                (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
                (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(f.Face, f.U, f.V);
                return g.Wet ? sea : g.Radius;
            }
            DigCave cave = default;
            DigOp hall = default;
            for (long a = 10; a < 40; a++)
            {
                for (long b = 30; b < 40; b++)
                {
                    var c = DigCaves.NetworkOf(42L, (0L, a, b), ground, sea, chance: 0.5);
                    foreach (var op in (c is { } t1_ ? t1_.Ops : default(DartList<DigOp>)) ?? new DartList<DigOp>())
                    {
                        if (op.Radius > 3.3 && (CavernDecor.Of(op).Pool is not null))
                        {
                            cave = c;
                            hall = op;
                            goto searchBreak;
                        }
                    }
                }
                searchContinue: ;
            }
            searchBreak: ;
            Comprobar.Expect(hall, Comprobar.IsNotNull);
            var o = new DigOps(sea);
            o.SetNatural(cave.Ops, open: cave.Open);
            // Los trozos que se mallan cerca de la sala (como `DigController`).
            var want = D.Build(new DartSet<long>(), l2_ =>
            {
                foreach (var op in cave.Ops)
                {
                    if (op.Center.DistanceTo(hall.Center) < 25L)
                    {
                        l2_.AddAll(o.Touched(op));
                    }
                }
            });
            long sides(long k)
            {
                long face = VoxelGrid.FaceOfChunk(k);
                long a = VoxelGrid.CiOf(k);
                long b = VoxelGrid.CjOf(k);
                bool has(long aa, long bb)
                {
                    return want.Contains(VoxelGrid.ChunkKey(face, aa, bb));
                }
                return (((has(a - 1, b) ? DigSides.LowI : 0L) | (has(a + 1, b) ? DigSides.HighI : 0L)) | (has(a, b - 1) ? DigSides.LowJ : 0L)) | (has(a, b + 1) ? DigSides.HighJ : 0L);
            }
            // Los triángulos cerca de la sala, relativos a su centro.
            var c0 = hall.Center;
            DartList<(Vector3, Vector3, Vector3)> tris = new DartList<(Vector3, Vector3, Vector3)>();
            foreach (long k in want)
            {
                var m = DigChunkMesherLib.BuildDigChunk(@base, k, o.OpsFor(k), sides(k), cave: true);
                Vector3 p(long i)
                {
                    return m.Origin + Vector3.Create((double)m.Positions[i * 3], (double)m.Positions[i * 3 + 1], (double)m.Positions[i * 3 + 2]) - c0;
                }
                for (long t = 0; t < m.Indices.Length; t += 3L)
                {
                    var a = p((long)m.Indices[t]);
                    if (a.Length > hall.Radius + 6L)
                    {
                        continue;
                    }
                    tris.Add((a, p((long)m.Indices[t + 1]), p((long)m.Indices[t + 2])));
                }
            }
            double dens(Vector3 q)
            {
                var w = c0 + q;
                (long Face, double U, double V) f = VoxelGrid.FaceUv(w.Normalized());
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                return DigOps.DensityWith(@base.RadiusAt(f.Face, f.U, f.V), w.X, w.Y, w.Z, o.OpsFor(k));
            }
            double? hit(Vector3 from, Vector3 d)
            {
                double? best = default;
                foreach (var it3_ in tris)
                {
                    var a = it3_.Item1;
                    var b = it3_.Item2;
                    var c = it3_.Item3;
                    var e12 = b - a;
                    var e22 = c - a;
                    var pv = d.Cross(e22);
                    double det = e12.Dot(pv);
                    if (System.Math.Abs(det) < 1e-12)
                    {
                        continue;
                    }
                    double inv = 1L / det;
                    var tv = from - a;
                    double u = tv.Dot(pv) * inv;
                    if (u < 0L || u > 1L)
                    {
                        continue;
                    }
                    var qv = tv.Cross(e12);
                    double v = d.Dot(qv) * inv;
                    if (v < 0L || u + v > 1L)
                    {
                        continue;
                    }
                    double s = e22.Dot(qv) * inv;
                    if (s > 1e-4 && ((best is null) || s < best.Value))
                    {
                        best = s;
                    }
                }
                return best;
            }
            var up = c0.Normalized();
            var (e1, e2) = CavernDecor.Axes(up);
            foreach (var from in DartList<Vector3>.Of(new Vector3[]
            {
                new Vector3(default(Vector3.CtorZero)),
                (-e1) * (hall.Radius * 0.55),
                (e2 * (hall.Radius * 0.55)) - (up * (hall.Radius * 0.3)),
            }))
            {
                long bad = 0;
                for (long i = 0; i < 16; i++)
                {
                    for (long j = -3; j <= 3; j++)
                    {
                        double az = (i * System.Math.PI) / 8L;
                        double el = (j * System.Math.PI) / 8L;
                        var d = ((e1 * (System.Math.Cos(el) * System.Math.Cos(az))) + (e2 * (System.Math.Cos(el) * System.Math.Sin(az))) + (up * System.Math.Sin(el)));
                        d.Normalize();
                        double? solid = default;
                        for (double t = 0.0; t < 2.2 * hall.Radius; t += 0.03)
                        {
                            if (dens(from + (d * t)) > 0L)
                            {
                                solid = t;
                                break;
                            }
                        }
                        if (solid is null)
                        {
                            continue;
                        }
                        // sale por el túnel
                        double? h = hit(from, d);
                        // Ni hueco (no choca) ni cara en el aire (choca antes).
                        if ((h is null) || h.Value < solid.Value - 0.3)
                        {
                            bad++;
                        }
                    }
                }
                Comprobar.Expect(bad, 0L, reason: $"desde {D.S(from)}");
            }
        });
    }
}
