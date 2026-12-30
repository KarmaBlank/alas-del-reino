// Traducido de features/combat/domain/mount_guard.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// El aguante de la montura en pelea (`combate.md` §9.2). Dart puro.
/// Montada, una salvaje de su nivel la cansaba en uno o dos golpes: la
/// pelea montada duraba un segundo. Ahora el jinete la cubre: recibe una
/// parte del golpe y nunca más de un tope por golpe, así una pelea
/// normal montado dura 20–30 s o más.
/// </summary>
public static partial class MountGuard
{
    /// <summary>La parte del golpe que recibe la montura montada.</summary>
    public const double Share = 0.35;
    /// <summary>
    /// El tope por golpe, en fracción de su aguante: hacen falta al menos
    /// 1 / [cap] = 20 golpes para cansarla (con una salvaje que muerde cada
    /// ~2,4 s, ~48 s quieto; antes 0,06 y en el juego avisaba a los 20 s).
    /// </summary>
    public const double Cap = 0.05;
    /// <summary>Con menos de esto (fracción del aguante) avisa que se cansa.</summary>
    public const double WarnAt = 0.3;
    /// <summary>Vuelve a avisar solo si se repuso por encima de esto.</summary>
    public const double RearmAt = 0.5;

    /// <summary>
    /// Lo que le quita a la montura montada un golpe de [amount] si su
    /// aguante máximo es [maxHp].
    /// </summary>
    public static double Taken(double amount, double maxHp)
    {
        return System.Math.Min(amount * Share, maxHp * Cap);
    }

    /// <summary>Si el aviso tiene que salir: bajó de [warnAt] y no había avisado.</summary>
    public static bool Warn(double fraction, bool warned)
    {
        return (!warned) && fraction <= WarnAt;
    }

    /// <summary>
    /// A cuánto del borde de la montura aparece la salvaje de práctica
    /// montado (u, `F6`): del borde, no del jinete.
    /// </summary>
    public static double PracticeGap(double size)
    {
        return 0.6 * size + 6L;
    }

    /// <summary>
    /// Lo mismo en el ave: fuera de la punta del ala ([wingspan] u de
    /// envergadura), 6 u más allá.
    /// </summary>
    public static double BirdGap(double wingspan)
    {
        return (wingspan / 2L) + 6L;
    }
}
