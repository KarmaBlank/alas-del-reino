// Traducido de features/player/domain/roll_pose.dart.
#nullable disable
namespace Worldloom.Features.Player.Domain;


/// <summary>
/// La voltereta en 3.ª persona hecha bolita (`flight.md` «Momentum a
/// pie», dueño 2026-12-09: «el rodar se ve horrible, muy barato»). Antes
/// el cuerpo daba una vuelta sobre la pelvis, a 0,22 u del suelo: la
/// cabeza se hundía en el suelo y la bolita flotaba. Ahora gira sobre el
/// centro de la bolita, que rueda apoyada en el suelo. Dart puro.
/// </summary>
public static partial class RollPose
{
    /// <summary>
    /// El centro de la bolita en el modelo sin escalar (desde la pelvis:
    /// a media espalda y algo adelante, hacia las rodillas dobladas).
    /// </summary>
    public const double CenterUp = 0.045;
    /// <summary>
    /// El centro de la bolita en el modelo sin escalar (desde la pelvis:
    /// a media espalda y algo adelante, hacia las rodillas dobladas).
    /// </summary>
    public const double CenterFwd = 0.02;
    /// <summary>
    /// Radio de la bolita en el mundo (u, ya × 1,8): su centro va a esta
    /// altura del suelo. La espalda no se curva (el modelo no tiene
    /// columna), así que es lo que hay del centro a la coronilla con el
    /// mentón al pecho (~0,1 del modelo): la cabeza no se hunde.
    /// </summary>
    public const double Radius = 0.19;
    /// <summary>
    /// Vueltas de la esquiva: recorre ~2 u en 0,35 s, como una bola de
    /// radio 0,19 que rueda casi sin patinar (2π·0,19 ≈ 1,2 u por vuelta).
    /// </summary>
    public const long DodgeTurns = 2;
    /// <summary>Vueltas de la voltereta al caer fuerte (lenta, casi en el lugar).</summary>
    public const long TumbleTurns = 1;
    /// <summary>Cabeza al pecho (rad, + adelante) hecha bolita.</summary>
    public const double Chin = 0.7;

    /// <summary>
    /// Ángulo girado (rad) a la fracción [u] (0..1) de la rodada: arranca
    /// despacio, va más rápido en medio y se frena al pararse. Empieza en 0
    /// y termina en vueltas enteras (queda de pie).
    /// </summary>
    public static double Spin(double u, long turns)
    {
        double x = D.Clamp((double)u, 0.0, 1.0);
        return 2L * System.Math.PI * turns * (x - 0.12 * System.Math.Sin(2L * System.Math.PI * x));
    }
}
