// Traducido de features/dungeons/domain/dungeon_field.dart.
#nullable disable
namespace Worldloom.Features.Dungeons.Domain;


/// <summary>Un templo puesto en el mundo.</summary>
public partial class DungeonSite
{
    public readonly long Id;
    /// <summary>Dirección unitaria del medio de la huella.</summary>
    public readonly Vector3 Center;
    /// <summary>Hacia dónde mira el frente, en el plano tangente (`tangentBasis`).</summary>
    public readonly double Yaw;
    /// <summary>Radio del piso (desde el centro del planeta).</summary>
    public readonly double Floor;
    /// <summary>Niveles de la escalinata y de muro bajo el podio.</summary>
    public readonly long Steps;
    /// <summary>Niveles de la escalinata y de muro bajo el podio.</summary>
    public readonly long Skirt;

    public DungeonSite(long id, Vector3 center, double yaw, double floor, long steps, long skirt)
    {
        this.Id = id;
        this.Center = center;
        this.Yaw = yaw;
        this.Floor = floor;
        this.Steps = steps;
        this.Skirt = skirt;
    }
}

/// <summary>
/// Las mazmorras del planeta (`mazmorras.md` §3): una por celda de [cell]
/// u donde cabe. Sale de la semilla y del terreno original, sin guardar
/// nada.
/// </summary>
public partial class DungeonField
{
    /// <summary>Cuánto puede cambiar el suelo en la huella (u).</summary>
    public const double MaxRelief = 3.0;
    public readonly long Seed;
    public readonly double SeaRadius;
    public readonly double Cell;
    public readonly System.Func<Vector3, double> Ground;
    /// <summary>Lugares ocupados (aldeas, santuarios, el inicio).</summary>
    public readonly System.Func<Vector3, bool> Avoid;
    public readonly long Tries;
    public readonly DartMap<long, DungeonSite> _cache = new DartMap<long, DungeonSite>();

    public DungeonField(long seed, double seaRadius, System.Func<Vector3, double> ground, System.Func<Vector3, bool> avoid = null, double cell = 3000.0, long tries = 40)
    {
        this.Seed = seed;
        this.SeaRadius = seaRadius;
        this.Ground = ground;
        this.Avoid = avoid;
        this.Cell = cell;
        this.Tries = tries;
    }

    public static long IdOf(long x, long y, long z)
    {
        return ((D.Shl((x + 128), 16)) | (D.Shl((y + 128), 8))) | (z + 128);
    }

    public DungeonSite At(long x, long y, long z)
    {
        long id = IdOf(x, y, z);
        if (!_cache.ContainsKey(id))
        {
            foreach (var _ in Search(x, y, z))
            {
            }
        }
        return _cache[id];
    }

    /// <summary>Las celdas a menos de [radius] de [p] que tocan la superficie.</summary>
    public IEnumerable<(long, long, long)> CellsNear(Vector3 p, double radius)
    {
        long lo(double v)
        {
            return D.Floor(((v - radius) / Cell));
        }
        long hi(double v)
        {
            return D.Floor(((v + radius) / Cell));
        }
        for (long x = lo(p.X); x <= hi(p.X); x++)
        {
            for (long y = lo(p.Y); y <= hi(p.Y); y++)
            {
                for (long z = lo(p.Z); z <= hi(p.Z); z++)
                {
                    yield return (x, y, z);
                }
            }
        }
    }

    /// <summary>Si la celda ya se calculó.</summary>
    public bool Known(long x, long y, long z)
    {
        return _cache.ContainsKey(IdOf(x, y, z));
    }

    public DartList<DungeonSite> Near(Vector3 p, double radius)
    {
        return D.Build(new DartList<DungeonSite>(), l1_ =>
        {
            foreach (var it2_ in CellsNear(p, radius))
            {
                long x = it2_.Item1;
                long y = it2_.Item2;
                long z = it2_.Item3;
                if (At(x, y, z) is var s3_ && s3_ is { } t4_ && t4_ is var s && ((s.Center * s.Floor).DistanceTo(p) <= radius))
                {
                    l1_.Add(s);
                }
            }
        });
    }

    /// <summary>
    /// Lo mismo que [at], en pasos cortos (unas pocas alturas del suelo cada
    /// uno): buscar lugar de una vez costaba 20 a 39 ms en un cuadro
    /// (`rendimiento.md` §10.15). El resultado queda guardado al terminar.
    /// </summary>
    public IEnumerable<object> Search(long x, long y, long z)
    {
        long id = IdOf(x, y, z);
        var mid = Vector3.Create(x + 0.5, y + 0.5, z + 0.5) * Cell;
        if (System.Math.Abs((mid.Length - SeaRadius)) > Cell)
        {
            _cache[id] = null;
            yield break;
        }
        var rng = new DartRandom((Seed * 73856093) ^ (id * 19349663));
        for (long i = 0; i < Tries; i++)
        {
            var d = (mid + (Vector3.Create(rng.NextDouble() - 0.5, rng.NextDouble() - 0.5, rng.NextDouble() - 0.5) * Cell)).Normalized();
            var p = d * SeaRadius;
            if ((D.Floor((p.X / Cell)) != x) || (D.Floor((p.Y / Cell)) != y) || (D.Floor((p.Z / Cell)) != z))
            {
                continue;
            }
            yield return null;
            if (Ground(d) < SeaRadius + 2L)
            {
                continue;
            }
            if ((Avoid is { } t5_ ? t5_(d) : default(bool?)) ?? false)
            {
                continue;
            }
            var fit = new Fit();
            foreach (var y_ in _fit(id, d, rng.NextInt(4L), fit)) yield return y_;
            if (fit.Best is var s6_ && s6_ is { } t7_ && t7_ is var s)
            {
                _cache[id] = s;
                yield break;
            }
        }
        _cache[id] = null;
    }

    /// <summary>
    /// El templo en [d], con el frente hacia el lado donde menos escalones
    /// hacen falta, en [fit]; nada si el suelo no da.
    /// </summary>
    public IEnumerable<object> _fit(long id, Vector3 d, long turn, Fit fit)
    {
        Vector3 helper = (System.Math.Abs(d.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = d.Cross(helper);
        e1.Normalize();
        var e2 = d.Cross(e1);
        e2.Normalize();
        double at(double u, double v)
        {
            return Ground((d + (((e1 * u) + (e2 * v)) / SeaRadius)).Normalized());
        }
        DungeonSite best = default;
        for (long k = 0; k < 4; k++)
        {
            double yaw = ((turn + k) * System.Math.PI) / 2L;
            double cs = System.Math.Cos(yaw);
            double sn = System.Math.Sin(yaw);
            double lo = DartDouble.Infinity;
            double hi = -DartDouble.Infinity;
            for (long a = -6; a <= 6; a++)
            {
                yield return null;
                for (long b = -2; b <= 2; b++)
                {
                    double f = ((double)a / 6) * (TemplePlan.HalfDepth + 1L);
                    double s = ((double)b / 2) * (TemplePlan.HalfWidth + 1L);
                    double g = at(f * cs - s * sn, f * sn + s * cs);
                    lo = System.Math.Min(lo, g);
                    hi = System.Math.Max(hi, g);
                }
            }
            if (hi - lo > MaxRelief || lo < SeaRadius + 1L)
            {
                continue;
            }
            const double l = 0.735;
            double floor = hi + 0.3 + TemplePlan.Podium * l;
            double @out = TemplePlan.HalfDepth + 3L;
            double front = at(@out * cs, @out * sn);
            long steps = D.Ceil(((floor - front) / l));
            if (steps < 1 || steps > 9)
            {
                continue;
            }
            if ((best is not null) && best.Steps <= steps)
            {
                continue;
            }
            fit.Best = best = new DungeonSite(id: id, center: d, yaw: yaw, floor: floor, steps: steps, skirt: D.Ceil(((floor - System.Math.Min(lo, front)) / l)) - TemplePlan.Podium + 1);
        }
    }
}

/// <summary>Lo que encontró una búsqueda en pasos.</summary>
public partial class Fit
{
    public DungeonSite Best;
}
