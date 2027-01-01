#nullable disable
namespace Worldloom.Features.Digging.Data;

/// <summary>
/// Las cuevas de alrededor se calculan mientras se carga lo demás, una región por
/// hilo: antes empezaban con el juego ya en pantalla (`rendimiento.md` §12.2).
/// </summary>
public static class EarlyCaves
{
    static readonly Dictionary<(long, long, long), Task<DartList<DigCave>>> _ahead = [];
    static PlanetConfig _config;

    /// <summary>Empieza con las que rodean a [at]. Otro mundo tira las que quedaban.</summary>
    public static void Begin(PlanetConfig config, Vector3 at, double range)
    {
        _ahead.Clear();
        _config = config;
        DigWorkers.Rush = true;
        foreach (var r in DigCaves.RegionsNear(at, range)) _ahead[r] = Build(config, r);
    }

    /// <summary>La cueva de una región: la adelantada, si es de este mundo.</summary>
    public static Task<DartList<DigCave>> Of(PlanetConfig config, (long, long, long) region) =>
        ReferenceEquals(config, _config) && _ahead.Remove(region, out var early) ? early : Build(config, region);

    static Task<DartList<DigCave>> Build(PlanetConfig config, (long, long, long) region) =>
        DigWorkers.Instance.Run<(PlanetConfig Config, DartList<(long, long, long)> Regions, long Seed), DartList<DigCave>>(
            DigCaveJobLib.BuildDigCaves, (config, DartList<(long, long, long)>.Of([region]), config.Seed));
}
