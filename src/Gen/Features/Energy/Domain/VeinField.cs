// Traducido de features/energy/domain/vein_field.dart.
#nullable disable
namespace Worldloom.Features.Energy.Domain;


/// <summary>De qué es una veta viva y qué da (`energia_y_maquinas.md` §6).</summary>
public sealed partial class VeinKind : DartEnum
{
    public static readonly VeinKind Cobre = new("cobre", 0, "cobre", "mena_cobre", 0.30);
    public static readonly VeinKind Hierro = new("hierro", 1, "hierro", "mena_hierro", 0.30);
    public static readonly VeinKind Carbon = new("carbon", 2, "carbón", "carbon_mineral", 0.25);
    public static readonly VeinKind Piedra = new("piedra", 3, "piedra", "piedra", 0.15);

    public static readonly DartList<VeinKind> Values = DartList<VeinKind>.Unmodifiable(new VeinKind[] { Cobre, Hierro, Carbon, Piedra });
    public readonly string Label;
    public readonly string Item;
    public readonly double Share;

    public VeinKind(string enumName, long enumIndex, string label, string item, double share) : base(enumName, enumIndex)
    {
        this.Label = label;
        this.Item = item;
        this.Share = share;
    }

    /// <summary>La de la tirada [roll] (0–1).</summary>
    public static VeinKind Of(double roll)
    {
        double r = roll;
        foreach (var k in Values)
        {
            r -= k.Share;
            if (r < 0L)
            {
                return k;
            }
        }
        return Piedra;
    }
}

/// <summary>Un peñasco con la mena a la vista. No se agota.</summary>
public partial class LivingVein
{
    public readonly long Id;
    public readonly VeinKind Kind;
    /// <summary>El pie, en el suelo.</summary>
    public readonly Vector3 Position;
    /// <summary>Alto (u) y giro; [shape] elige la forma.</summary>
    public readonly double Size;
    /// <summary>Alto (u) y giro; [shape] elige la forma.</summary>
    public readonly double Yaw;
    public readonly long Shape;

    public LivingVein(long id, VeinKind kind, Vector3 position, double size, double yaw, long shape)
    {
        this.Id = id;
        this.Kind = kind;
        this.Position = position;
        this.Size = size;
        this.Yaw = yaw;
        this.Shape = shape;
    }

    /// <summary>Lo que ocupa a lo ancho (u).</summary>
    public double Radius
    {
        get => Size * 0.62;
    }
}

/// <summary>
/// Las vetas vivas del planeta (`energia_y_maquinas.md` §6): a lo sumo una
/// por celda. Salen de la semilla y del terreno original.
/// </summary>
public partial class VeinField
{
    public const double Cell = 800.0;
    public const long Tries = 14;
    public const double NearStart = 1000.0;
    /// <summary>Cuánto puede cambiar el suelo a 4 u (u).</summary>
    public const double MaxRelief = 2.2;
    public readonly long Seed;
    public readonly double SeaRadius;
    /// <summary>El radio del suelo seco; 0 donde hay lago.</summary>
    public readonly System.Func<Vector3, double> Ground;
    public readonly System.Func<Vector3, bool> Avoid;
    /// <summary>Donde se aparece: cerca, solo cobre o piedra.</summary>
    public readonly Vector3 Start;
    public readonly DartMap<long, LivingVein> _cache = new DartMap<long, LivingVein>();

    public VeinField(long seed, double seaRadius, System.Func<Vector3, double> ground, System.Func<Vector3, bool> avoid = null, Vector3 start = null)
    {
        this.Seed = seed;
        this.SeaRadius = seaRadius;
        this.Ground = ground;
        this.Avoid = avoid;
        this.Start = start;
    }

    public static long IdOf(long x, long y, long z)
    {
        return ((D.Shl((x + 512), 20)) | (D.Shl((y + 512), 10))) | (z + 512);
    }

    public bool Known(long x, long y, long z)
    {
        return _cache.ContainsKey(IdOf(x, y, z));
    }

    public LivingVein At(long x, long y, long z)
    {
        return _cache.PutIfAbsent(IdOf(x, y, z), () => _build(x, y, z));
    }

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

    /// <summary>La veta con el borde a menos de [reach] u de [p], o null.</summary>
    public LivingVein Touching(Vector3 p, double reach)
    {
        foreach (var it1_ in CellsNear(p, reach + 4L))
        {
            long x = it1_.Item1;
            long y = it1_.Item2;
            long z = it1_.Item3;
            var v = At(x, y, z);
            if ((v is not null) && v.Position.DistanceTo(p) <= v.Radius + reach)
            {
                return v;
            }
        }
        return null;
    }

    public LivingVein _build(long x, long y, long z)
    {
        long id = IdOf(x, y, z);
        var mid = Vector3.Create(x + 0.5, y + 0.5, z + 0.5) * Cell;
        if (System.Math.Abs((mid.Length - SeaRadius)) > Cell)
        {
            return null;
        }
        var rng = new DartRandom((Seed * 83492791) ^ (id * 19349663));
        for (long i = 0; i < Tries; i++)
        {
            var d = (mid + (Vector3.Create(rng.NextDouble() - 0.5, rng.NextDouble() - 0.5, rng.NextDouble() - 0.5) * Cell)).Normalized();
            var p = d * SeaRadius;
            if ((D.Floor((p.X / Cell)) != x) || (D.Floor((p.Y / Cell)) != y) || (D.Floor((p.Z / Cell)) != z))
            {
                continue;
            }
            double g = Ground(d);
            if (g < SeaRadius + 2L || ((Avoid is { } t2_ ? t2_(d) : default(bool?)) ?? false))
            {
                continue;
            }
            double? low = _lowest(d, g);
            if (low is null)
            {
                continue;
            }
            var s = Start;
            bool near = (s is not null) && s.DistanceTo(d * g) < NearStart;
            double roll = rng.NextDouble();
            return new LivingVein(id: id, kind: near ? ((roll < 0.7) ? VeinKind.Cobre : VeinKind.Piedra) : VeinKind.Of(roll), position: d * low.Value, size: 6L + 3L * rng.NextDouble(), yaw: rng.NextDouble() * 2L * System.Math.PI, shape: rng.NextInt(3L));
        }
        return null;
    }

    /// <summary>
    /// El suelo más bajo alrededor (para que no quede en el aire), o null si
    /// la pendiente es mucha.
    /// </summary>
    public double? _lowest(Vector3 d, double g)
    {
        Vector3 helper = (System.Math.Abs(d.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = d.Cross(helper);
        e1.Normalize();
        var e2 = d.Cross(e1);
        e2.Normalize();
        double lo = g;
        double hi = g;
        for (long k = 0; k < 8; k++)
        {
            double a = (k * System.Math.PI) / 4L;
            var q = (d + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * (5.5 / SeaRadius))).Normalized();
            double h = Ground(q);
            if (h <= SeaRadius + 1L)
            {
                return null;
            }
            lo = System.Math.Min(lo, h);
            hi = System.Math.Max(hi, h);
        }
        return (hi - lo > MaxRelief) ? (double?)(null) : (double?)(lo);
    }
}
