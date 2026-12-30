// Traducido de features/flight/domain/flight_abilities.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// Qué tan bien vuela el jugador. Sube con la progresión.
///
/// Filosofía: nunca castigar. Al principio dependes del planeo, de subir a
/// lugares altos y de las corrientes de aire; al final vuelas libremente.
/// </summary>
public partial class FlightAbilities
{
    public const long MaxLevel = 5;
    public static readonly DartList<FlightAbilities> Levels = DartList<FlightAbilities>.Unmodifiable(new FlightAbilities[]
    {
        new FlightAbilities(level: 1L, flapCharges: 2L, ceiling: 16.0, glideSink: 0.6, flapLift: 2.6, airRecharge: 0.0, canBoost: false),
        new FlightAbilities(level: 2L, flapCharges: 3L, ceiling: 24.0, glideSink: 0.5, flapLift: 2.8, airRecharge: 0.0, canBoost: false),
        new FlightAbilities(level: 3L, flapCharges: 4L, ceiling: 36.0, glideSink: 0.42, flapLift: 3.0, airRecharge: 0.05, canBoost: true),
        new FlightAbilities(level: 4L, flapCharges: 6L, ceiling: 52.0, glideSink: 0.34, flapLift: 3.2, airRecharge: 0.15, canBoost: true),
        new FlightAbilities(level: 5L, flapCharges: 10L, ceiling: DartDouble.Infinity, glideSink: 0.25, flapLift: 3.5, airRecharge: 0.6, canBoost: true),
    });
    public readonly long Level;
    /// <summary>Aleteos disponibles antes de tener que recargar.</summary>
    public readonly long FlapCharges;
    /// <summary>
    /// Altura máxima sobre el suelo. Es un techo suave: cerca de él los
    /// aleteos rinden menos, no hay un muro invisible. Infinito: sin techo.
    /// </summary>
    public readonly double Ceiling;
    /// <summary>Cuánto se cae por segundo al planear derecho (menos = planeo más largo).</summary>
    public readonly double GlideSink;
    /// <summary>Fuerza de cada aleteo.</summary>
    public readonly double FlapLift;
    /// <summary>
    /// Cargas recuperadas por segundo en pleno vuelo (0 = solo en tierra o en
    /// corrientes de aire).
    /// </summary>
    public readonly double AirRecharge;
    /// <summary>Si puede usar el impulso (Shift) en el aire.</summary>
    public readonly bool CanBoost;

    public FlightAbilities(long level, long flapCharges, double ceiling, double glideSink, double flapLift, double airRecharge, bool canBoost)
    {
        this.Level = level;
        this.FlapCharges = flapCharges;
        this.Ceiling = ceiling;
        this.GlideSink = glideSink;
        this.FlapLift = flapLift;
        this.AirRecharge = airRecharge;
        this.CanBoost = canBoost;
    }

    public static FlightAbilities ForLevel(long level)
    {
        return Levels[(D.Clamp(level, 1L, MaxLevel)) - 1];
    }
}
