// Traducido de features/combat/domain/mount_log.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// El registro de la pelea montada en `--prueba` (`prueba_montura.log`,
/// `combate.md` §9.2): cada clic montado y cada golpe que da o recibe la
/// montura, para verlo sin abrir el juego. Dart puro.
/// </summary>
public static partial class MountLog
{
    public const string FileName = "prueba_montura.log";

    /// <summary>
    /// «clic t=… básico: a 3 u del ave, 1 al alcance (2,4 u), 1 en la mira
    /// → usado» o el motivo por el que no salió.
    /// </summary>
    public static string Click(double t, string move, double nearest, double reach, long inReach, long aimed, string result)
    {
        return ($"clic t={D.ToStringAsFixed(t, 2L)} s {move}: " + $"la más cerca a {(double.IsFinite(nearest) ? $"{D.ToStringAsFixed(nearest, 1L)} u" : "—")} " + $"de la montura, {inReach} al alcance " + $"({D.ToStringAsFixed(reach, 1L)} u), {aimed} en la mira → {result}");
    }

    /// <summary>«golpe t=… Tu ave → Lobo de ventisca: daño 7,2, aguante 52 → 45».</summary>
    public static string Hit(double t, string from, string to, double damage, double hpAfter, double maxHp)
    {
        return ($"golpe t={D.ToStringAsFixed(t, 2L)} s {from} → {to}: " + $"daño {D.ToStringAsFixed(damage, 1L)}, " + $"aguante {D.Round(D.Clamp((double)(hpAfter + damage), 0L, maxHp))} → " + $"{D.Round(hpAfter)} de {D.Round(maxHp)}");
    }
}
