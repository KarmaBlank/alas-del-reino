// Traducido de features/guide/data/practice_site.dart.
#nullable disable
namespace Worldloom.Features.Guide.Data;


/// <summary>
/// El claro de práctica de un planeta (`tutorial_combate.md` §2), solo
/// del terreno natural y la semilla: el mismo en todas las PCs y en
/// cualquier isolate.
/// </summary>
public static partial class PracticeSite
{
    [System.ThreadStatic] static DartMap<string, ClearingLayout> _memoOwn; [System.ThreadStatic] static bool _memoHas;
    public static DartMap<string, ClearingLayout> _memo
    {
        get { if (!_memoHas) { _memoOwn = new DartMap<string, ClearingLayout>(); _memoHas = true; } return _memoOwn; }
        set { _memoOwn = value; _memoHas = true; }
    }
    [System.ThreadStatic] static DartMap<string, DartList<SceneryKeepout>> _keepOwn; [System.ThreadStatic] static bool _keepHas;
    public static DartMap<string, DartList<SceneryKeepout>> _keep
    {
        get { if (!_keepHas) { _keepOwn = new DartMap<string, DartList<SceneryKeepout>>(); _keepHas = true; } return _keepOwn; }
        set { _keepOwn = value; _keepHas = true; }
    }

    /// <summary>
    /// El punto de inicio del planeta (como `WorldGame.startPoint`, sin
    /// voxels ni fogatas).
    /// </summary>
    public static Vector3 StartOf(TerrainSampler s)
    {
        var dir = SpawnPointLib.FindSpawnDirection(elevationAt: (Vector3 d) => s.Elevation(d.X, d.Y, d.Z), preferred: TerrainSampler.StartDirection, seed: s.Config.Seed, accept: (Vector3 d) => s.Plates.ContinentAt(d.X, d.Y, d.Z).Id == s.Plates.StartId);
        return dir * s.SurfaceRadius(dir.X, dir.Y, dir.Z);
    }

    /// <summary>El claro de [s] (se calcula una vez por planeta).</summary>
    public static ClearingLayout Of(TerrainSampler s)
    {
        return _memo.PutIfAbsent(_key(s.Config), () => _find(s));
    }

    public static string _key(PlanetConfig c)
    {
        return $"{c.Seed}/{D.S(c.Radius)}";
    }

    public static ClearingLayout _find(TerrainSampler s)
    {
        var cfg = s.Config;
        return PracticeClearing.Find(start: StartOf(s), seed: cfg.Seed, surface: (Vector3 d) => s.SurfaceRadius(d.X, d.Y, d.Z), water: (Vector3 d) =>
        {
            double e = s.Elevation(d.X, d.Y, d.Z);
            if (e <= 0L)
            {
                return true;
            }
            double? lake = s.LakeLevel(d.X, d.Y, d.Z);
            return (lake is not null) && e * cfg.MaxElevation < lake.Value;
        });
    }

    /// <summary>
    /// Lo que la escenografía deja vacío: del muñeco de brazo a la diana,
    /// [PracticeClearing.clearRadius] a cada lado (el claro y la línea de
    /// tiro).
    /// </summary>
    public static DartList<SceneryKeepout> KeepoutsOf(TerrainSampler s)
    {
        var l = Of(s);
        return DartList<SceneryKeepout>.Of(new SceneryKeepout[]
        {
            new SceneryKeepout(l.ArmDummy, l.Target, PracticeClearing.ClearRadius),
        });
    }

    /// <summary>Lo mismo desde la configuración (para armar los trabajos).</summary>
    public static DartList<SceneryKeepout> KeepoutsFor(PlanetConfig c)
    {
        return _keep.PutIfAbsent(_key(c), () => KeepoutsOf(new TerrainSampler(c)));
    }
}
