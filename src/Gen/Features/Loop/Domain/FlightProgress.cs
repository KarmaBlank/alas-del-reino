// Traducido de features/loop/domain/flight_progress.dart.
#nullable disable
namespace Worldloom.Features.Loop.Domain;


/// <summary>
/// La brisa de las plumas (`coop_loop.md` §5; `fauna_por_planeta.md` §5):
/// cada nivel da **más impulso** (Shift) a cualquier montura voladora, no
/// solo al ave. Sin voladora, se guarda. (La estela del ave se quitó el
/// 2026-12-15: `coop_loop.md` §5.)
/// </summary>
public partial class FlightProgress
{
    /// <summary>Plumas para llegar a cada nivel (1 a 5).</summary>
    public static readonly DartList<long> Thresholds = DartList<long>.Unmodifiable(new long[] { 0L, 10L, 30L, 60L, 100L });
    public const long MaxLevel = 5;
    /// <summary>Plumas juntadas (más las de premio de los santuarios).</summary>
    public readonly long Feathers;

    public FlightProgress(long feathers)
    {
        this.Feathers = feathers;
    }

    public long Level
    {
        get
        {
            long l = 1;
            for (long i = 1; i < Thresholds.Length; i++)
            {
                if (Feathers >= Thresholds[i])
                {
                    l = i + 1;
                }
            }
            return l;
        }
    }

    /// <summary>Cuántas faltan para el siguiente nivel (0 al máximo).</summary>
    public long ToNext
    {
        get => (Level >= MaxLevel) ? 0L : Thresholds[Level] - Feathers;
    }

    /// <summary>Cuánto rinde el impulso: +20 % de aceleración por nivel.</summary>
    public double BoostScale
    {
        get => 1L + 0.2 * (Level - 1);
    }

    /// <summary>Rapidez máxima con impulso: +4 % por nivel.</summary>
    public double TopSpeedScale
    {
        get => 1L + 0.04 * (Level - 1);
    }
}
