// Traducido de features/vegetation/data/lily_pad_field.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Data;


/// <summary>
/// Dónde flotan los nenúfares (`water.md` §13.1): en la misma rejilla de
/// lo chico del suelo (`SmallNodeField`, celdas de ~3,2 u), en las celdas
/// de agua quieta y baja; por semilla, iguales en todas las PCs. Se
/// arman por trozos en un isolate; [near] solo da lo ya armado.
/// </summary>
public partial class LilyPadField
{
    /// <summary>Capa propia de los ids (la de lo chico es 31; esta, 30).</summary>
    public const long Level = 30;
    /// <summary>La rejilla (y su muestreador) de lo chico del suelo.</summary>
    public readonly SmallNodeField Grid;
    public readonly DartMap<long, DartList<LilyPad>> _chunks = new DartMap<long, DartList<LilyPad>>();
    public readonly DartSet<long> _pending = new DartSet<long>();
    /// <summary>Sube cuando llega un trozo nuevo.</summary>
    public long Revision = 0;

    public LilyPadField(SmallNodeField grid)
    {
        this.Grid = grid;
    }

    public IEnumerable<LilyPad> Near(Vector3 p, double radius)
    {
        double r = Grid.Sampler.Config.Radius;
        double r2 = radius * radius;
        foreach (long key in Grid.ChunkKeysAround(p, radius))
        {
            var list = _chunks[key];
            if (list is null)
            {
                _request(key);
                continue;
            }
            foreach (var pad in list)
            {
                if ((pad.Dir * r).DistanceToSquared(p) <= r2)
                {
                    yield return pad;
                }
            }
        }
    }

    public void ForgetFar(Vector3 p, double keep)
    {
        var keepKeys = Grid.ChunkKeysAround(p, keep).ToSet();
        _chunks.RemoveWhere((long k, DartList<LilyPad> _1) => !keepKeys.Contains(k));
    }

    public void _request(long key)
    {
        if (_pending.Contains(key))
        {
            return;
        }
        _pending.Add(key);
        (long Cells, long Key, TerrainSampler Sampler) job = (Cells: Grid.Cells, Key: key, Sampler: Grid.Sampler);
        D.Unawaited(WorkerPool.Shared.Run<(long Cells, long Key, TerrainSampler Sampler), DartList<LilyPad>>((a0) => LilyPadFieldLib._buildLilies(a0), job).Then((DartList<LilyPad> list) =>
        {
            _pending.Remove(key);
            _chunks[key] = list;
            Revision++;
        }, onError: (object _1) => _pending.Remove(key)));
    }

    /// <summary>Arma un trozo ya (pruebas).</summary>
    public DartList<LilyPad> BuildNow(long key)
    {
        return LilyPadFieldLib._buildLilies((Cells: Grid.Cells, Key: key, Sampler: Grid.Sampler));
    }
}
public static partial class LilyPadFieldLib
{

    /// <summary>Hondura y nivel del agua quieta en [d], o null si ahí no hay agua.</summary>
    public static (double, double, double)? _water(TerrainSampler s, Vector3 d)
    {
        double r = s.Config.Radius;
        double top = s.Config.MaxElevation;
        double e = s.Elevation(d.X, d.Y, d.Z);
        if (e <= 0L)
        {
            return ((-e) * top, r, s.Swell(d.X, d.Y, d.Z));
        }
        // Lago de montaña (`worldgen.md` §13.3): agua a su nivel, sin oleaje.
        double? lake = s.LakeLevel(d.X, d.Y, d.Z);
        double h = e * top;
        if ((lake is not null) && h < lake.Value)
        {
            return (lake.Value - h, r + lake.Value, 0.0);
        }
        return null;
    }

    public static DartList<LilyPad> _buildLilies((long Cells, long Key, TerrainSampler Sampler) job)
    {
        job.Sampler = new TerrainSampler(job.Sampler.Config);
        var s = job.Sampler;
        long face = D.Shr(job.Key, 24);
        long ci = (D.Shr(job.Key, 12)) & 0xFFF;
        long cj = job.Key & 0xFFF;
        long n = job.Cells;
        double r = s.Config.Radius;
        DartList<LilyPad> @out = new DartList<LilyPad>();
        const long chunk = 16;
        for (long dj = 0; dj < chunk; dj++)
        {
            for (long di = 0; di < chunk; di++)
            {
                long i = ci * chunk + di;
                long j = cj * chunk + dj;
                if (i >= n || j >= n)
                {
                    continue;
                }
                long id0 = NodeIds.Pack(face, LilyPadField.Level, i, j, 0L, 0L);
                var rng = new DartRandom(id0 ^ (s.Config.Seed * 0x5DEECE66));
                if (rng.NextDouble() >= LilyRules.CellOdds)
                {
                    continue;
                }
                double u = ((i + rng.NextDouble()) / n) * 2L - 1L;
                double v = ((j + rng.NextDouble()) / n) * 2L - 1L;
                var center = SmallNodeField.FacePoint(face, u, v);
                (double, double, double)? w = LilyPadFieldLib._water(s, center);
                if ((w is null) || (!LilyRules.Fits(w.Value.Item1, w.Value.Item3)))
                {
                    continue;
                }
                // Ejes del plano del agua en el centro del grupo.
                Vector3 helper = (System.Math.Abs(center.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
                var e1 = center.Cross(helper);
                e1.Normalize();
                var e2 = center.Cross(e1);
                e2.Normalize();
                long count = LilyRules.MinPads + rng.NextInt(LilyRules.MaxPads - LilyRules.MinPads + 1);
                for (long k = 0; k < count; k++)
                {
                    double a = rng.NextDouble() * 2L * System.Math.PI;
                    double d = LilyRules.Spread * System.Math.Sqrt(rng.NextDouble());
                    double size = LilyRules.MinRadius + (LilyRules.MaxRadius - LilyRules.MinRadius) * rng.NextDouble();
                    double yaw = rng.NextDouble() * 2L * System.Math.PI;
                    bool flower = rng.NextDouble() < LilyRules.FlowerOdds;
                    var p = ((center * r) + (e1 * (System.Math.Cos(a) * d)) + (e2 * (System.Math.Sin(a) * d))).Normalized();
                    // Cada hoja, en agua de verdad (al borde del grupo puede ser
                    // orilla).
                    (double, double, double)? pw = LilyPadFieldLib._water(s, p);
                    if ((pw is null) || pw.Value.Item1 < 0.05 || pw.Value.Item1 > LilyRules.MaxDepth)
                    {
                        continue;
                    }
                    @out.Add(new LilyPad(NodeIds.Pack(face, LilyPadField.Level, i, j, k, 1L), p, pw.Value.Item2, size, yaw, flower));
                }
            }
        }
        return @out;
    }
}
