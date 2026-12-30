// Traducido de features/combat/domain/surrender.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Cómo cae una criatura cansada (`combate.md` §18.13).</summary>
public sealed partial class SurrenderStage : DartEnum
{
    /// <summary>Se tambalea hacia atrás, todavía de pie.</summary>
    public static readonly SurrenderStage Reel = new("reel", 0);
    /// <summary>Se le doblan las patas: sentada.</summary>
    public static readonly SurrenderStage Sink = new("sink", 1);
    /// <summary>En el suelo, rendida.</summary>
    public static readonly SurrenderStage Down = new("down", 2);

    public static readonly DartList<SurrenderStage> Values = DartList<SurrenderStage>.Unmodifiable(new SurrenderStage[] { Reel, Sink, Down });

    private SurrenderStage(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// La rendición y el cansancio con peso (§18.13): el último golpe se
/// siente, la caída tiene tres tiempos y, antes, la criatura gastada se
/// nota. Dart puro.
/// </summary>
public static partial class Surrender
{
    /// <summary>
    /// Hasta cuándo se tambalea y hasta cuándo se va sentando (s desde
    /// que se cansa).
    /// </summary>
    public const double ReelTime = 0.35;
    /// <summary>
    /// Hasta cuándo se tambalea y hasta cuándo se va sentando (s desde
    /// que se cansa).
    /// </summary>
    public const double SinkTime = 1.0;
    /// <summary>Lo que dura y cuánto frena el tiempo el golpe que la cansa.</summary>
    public const double FinalSlow = 0.45;
    /// <summary>Lo que dura y cuánto frena el tiempo el golpe que la cansa.</summary>
    public const double FinalSlowScale = 0.25;
    /// <summary>Por debajo de esta vida (fracción) se nota gastada.</summary>
    public const double WornBelow = 0.3;

    public static SurrenderStage StageAt(double t)
    {
        return (t < ReelTime) ? SurrenderStage.Reel : (t < SinkTime) ? SurrenderStage.Sink : SurrenderStage.Down;
    }

    /// <summary>Cuánto se nota gastada (0–1) con [hpFraction] de vida.</summary>
    public static double Worn(double hpFraction)
    {
        return D.Clamp((double)((WornBelow - hpFraction) / WornBelow), 0.0, 1.0);
    }

    /// <summary>Su paso, más lento cuanto más gastada (hasta −25 %).</summary>
    public static double SpeedScale(double worn)
    {
        return 1L - 0.25 * D.Clamp((double)worn, 0.0, 1.0);
    }

    /// <summary>Cada cuánto resopla (s): más seguido cuanto más gastada.</summary>
    public static double BreathEvery(double worn)
    {
        return 1.6 - 0.7 * D.Clamp((double)worn, 0.0, 1.0);
    }

    /// <summary>Cuánto baja la cabeza (0–1) gastada; en el suelo, del todo.</summary>
    public static double HeadDrop(double worn)
    {
        return 0.5 * D.Clamp((double)worn, 0.0, 1.0);
    }
}
