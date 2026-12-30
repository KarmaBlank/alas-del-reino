// Traducido de features/loop/data/home_shrine.dart.
#nullable disable
namespace Worldloom.Features.Loop.Data;


/// <summary>
/// El santuario del inicio (`santuarios_y_mazmorras.md` §1.1): a ~1 min
/// corriendo de donde apareces, en un llano, con sus anillos a la vista
/// desde ahí. Solo del terreno natural y la semilla: el mismo en todas
/// las PCs y en cualquier isolate.
/// </summary>
public static partial class HomeShrine
{
    /// <summary>
    /// A qué distancia del inicio (u): a 4,2 u/s son 35–75 s. Gana el más
    /// cercano de los que se ven.
    /// </summary>
    public const double Nearest = 150.0;
    /// <summary>
    /// A qué distancia del inicio (u): a 4,2 u/s son 35–75 s. Gana el más
    /// cercano de los que se ven.
    /// </summary>
    public const double Farthest = 315.0;
    /// <summary>
    /// Lo que la escenografía deja libre: el santuario y los primeros pasos
    /// hacia él, para que un árbol pegado a la cara no lo tape.
    /// </summary>
    public const double ClearRadius = 17.0;
    /// <summary>
    /// Lo que la escenografía deja libre: el santuario y los primeros pasos
    /// hacia él, para que un árbol pegado a la cara no lo tape.
    /// </summary>
    public const double Lane = 40.0;
    /// <summary>
    /// Lo que la escenografía deja libre: el santuario y los primeros pasos
    /// hacia él, para que un árbol pegado a la cara no lo tape.
    /// </summary>
    public const double LaneRadius = 2.5;
    [System.ThreadStatic] static DartMap<string, Vector3> _memoOwn; [System.ThreadStatic] static bool _memoHas;
    public static DartMap<string, Vector3> _memo
    {
        get { if (!_memoHas) { _memoOwn = new DartMap<string, Vector3>(); _memoHas = true; } return _memoOwn; }
        set { _memoOwn = value; _memoHas = true; }
    }
    [System.ThreadStatic] static DartMap<string, DartList<SceneryKeepout>> _keepOwn; [System.ThreadStatic] static bool _keepHas;
    public static DartMap<string, DartList<SceneryKeepout>> _keep
    {
        get { if (!_keepHas) { _keepOwn = new DartMap<string, DartList<SceneryKeepout>>(); _keepHas = true; } return _keepOwn; }
        set { _keepOwn = value; _keepHas = true; }
    }

    public static string _key(PlanetConfig c)
    {
        return $"{c.Seed}/{D.S(c.Radius)}";
    }

    /// <summary>El pie del pedestal, o null si no hay dónde.</summary>
    public static Vector3 Of(TerrainSampler s)
    {
        return _memo.PutIfAbsent(_key(s.Config), () => _find(s));
    }

    public static DartList<SceneryKeepout> KeepoutsOf(TerrainSampler s)
    {
        var at = Of(s);
        if (at is null)
        {
            return new DartList<SceneryKeepout>();
        }
        var from = PracticeSite.StartOf(s);
        var to = at - from;
        var end = from + (to * (Lane / to.Length));
        return DartList<SceneryKeepout>.Of(new SceneryKeepout[]
        {
            new SceneryKeepout(at, at, ClearRadius),
            new SceneryKeepout(from, end, LaneRadius),
        });
    }

    public static DartList<SceneryKeepout> KeepoutsFor(PlanetConfig c)
    {
        return _keep.PutIfAbsent(_key(c), () => KeepoutsOf(new TerrainSampler(c)));
    }

    public static Vector3 _find(TerrainSampler s)
    {
        var cfg = s.Config;
        var start = PracticeSite.StartOf(s);
        var up = start.Normalized();
        var a = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        a.Normalize();
        var b = up.Cross(a);
        double ground(Vector3 d)
        {
            return s.SurfaceRadius(d.X, d.Y, d.Z);
        }
        bool wet(Vector3 d)
        {
            double e = s.Elevation(d.X, d.Y, d.Z);
            if (e * cfg.MaxElevation < 2L)
            {
                return true;
            }
            double? lake = s.LakeLevel(d.X, d.Y, d.Z);
            return (lake is not null) && e * cfg.MaxElevation < lake.Value + 0.5;
        }
        var clearing = PracticeSite.Of(s).Center;
        var eye = start + (up * 0.3);
        Vector3 best = default;
        double bestCost = DartDouble.Infinity;
        for (double r = Nearest; r <= Farthest; r += 15L)
        {
            for (long k = 0; k < 36; k++)
            {
                double t = (2L * System.Math.PI * k) / 36L;
                var d = (start + (a * (r * System.Math.Cos(t))) + (b * (r * System.Math.Sin(t)))).Normalized();
                if (wet(d))
                {
                    continue;
                }
                var p = d * ground(d);
                if (p.DistanceTo(clearing) < 60L)
                {
                    continue;
                }
                if ((cfg.Atlas is { } t1_ ? ((bool?)t1_.SitesNear(d, 90.0).IsNotEmpty) : default(bool?)) ?? false)
                {
                    continue;
                }
                double? slope = ShrineField.RingSlope(p, ground, wet);
                if ((slope is null) || slope.Value > 0.4)
                {
                    continue;
                }
                // Que se vean los anillos desde el inicio.
                var top = p + (d * ShrineRings.Height);
                long hidden = 0;
                for (long i = 1; i < 60 && hidden < 4; i++)
                {
                    var q = eye + ((top - eye) * ((double)i / 60));
                    if (ground(q.Normalized()) > q.Length)
                    {
                        hidden++;
                    }
                }
                double cost = slope.Value + hidden * 0.5 + (r - Nearest) * 0.001;
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = p;
                }
            }
        }
        return best;
    }
}
public static partial class HomeShrineLib
{

    /// <summary>
    /// Los santuarios del planeta (`santuarios_y_mazmorras.md` §2.1). Salen del
    /// terreno de la semilla y no del que se pisa: así cavar, regar o construir
    /// al lado no mueve un santuario, y todos los ven en el mismo lugar.
    /// </summary>
    public static ShrineField ShrineFieldOf(TerrainSampler s)
    {
        return new ShrineField(seed: s.Config.Seed, seaRadius: s.Config.Radius, surfaceRadius: (Vector3 d) => s.SurfaceRadius(d.X, d.Y, d.Z), seabed: (Vector3 d) => s.Config.Radius + s.Elevation(d.X, d.Y, d.Z) * s.Config.MaxElevation, drowned: (Vector3 d) =>
        {
            double? lake = s.LakeLevel(d.X, d.Y, d.Z);
            return (lake is not null) && s.SurfaceRadius(d.X, d.Y, d.Z) < s.Config.Radius + lake.Value + 0.3;
        }, homeSpot: HomeShrine.Of(s));
    }
}
