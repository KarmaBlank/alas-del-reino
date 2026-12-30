// Traducido de features/combat/domain/rhythm_log.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// Lo que pasó con cada mordida de la salvaje de ritmo (F8, `combate.md`
/// §18.10).
/// </summary>
public sealed partial class RhythmResult : DartEnum
{
    public static readonly RhythmResult Blocked = new("blocked", 0, "bloqueado");
    public static readonly RhythmResult Parried = new("parried", 1, "parry");
    public static readonly RhythmResult Dodged = new("dodged", 2, "esquivado");
    public static readonly RhythmResult Hit = new("hit", 3, "recibido");
    public static readonly RhythmResult Missed = new("missed", 4, "fuera de alcance");

    public static readonly DartList<RhythmResult> Values = DartList<RhythmResult>.Unmodifiable(new RhythmResult[] { Blocked, Parried, Dodged, Hit, Missed });
    public readonly string Label;

    public RhythmResult(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }
}

/// <summary>El registro de la salvaje de ritmo (`prueba_ritmo.log`). Dart puro.</summary>
public static partial class RhythmLog
{
    public const string FileName = "prueba_ritmo.log";

    /// <summary>
    /// «golpe t=… → resultado, daño, estamina antes → después» y, si se
    /// pasa [guard], cuánto hacía que alzaste el escudo al contacto (s de
    /// juego; null: abajo) y si el parry estaba armado (§18.15).
    /// </summary>
    public static string Line(double t, RhythmResult result, double damage, double staminaBefore, double staminaAfter, double? guard = default, bool armed = false, bool withGuard = false)
    {
        return ($"golpe t={D.ToStringAsFixed(t, 2L)} s → {result.Label}, " + $"daño {D.ToStringAsFixed(damage, 1L)}, " + $"estamina {D.Round(staminaBefore)} → {D.Round(staminaAfter)}" + $"{((!withGuard) ? "" : (guard is null) ? ", escudo abajo" : $", escudo arriba hace {D.ToStringAsFixed(guard.Value, 2L)} s (parry {(armed ? "armado" : "sin armar")})")}");
    }
}
