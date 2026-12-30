// Traducido de features/player/domain/crouch.dart.
#nullable disable
namespace Worldloom.Features.Player.Domain;


/// <summary>
/// Agacharse con la C (`primera_persona.md` §10): más bajo, más lento y
/// escondido en el pasto alto y los arbustos. Mantener la C agacha; al
/// soltarla se levanta (si va montado, nadando o en el aire, no se
/// agacha). Todo con un resorte, sin saltos. Dart puro.
/// </summary>
public partial class Crouch
{
    /// <summary>Cuánto baja: los ojos quedan a este factor de su altura de pie.</summary>
    public const double EyeFactor = 0.58;
    /// <summary>Rapidez agachado: este factor de la de caminar (correr no suma).</summary>
    public const double SpeedFactor = 0.45;
    /// <summary>Cuánto tarda en bajar o subir (s, constante del resorte).</summary>
    public const double _rate = 12.0;
    /// <summary>Desde cuánto [amount] cuenta como agachado para las criaturas.</summary>
    public const double Threshold = 0.6;
    /// <summary>0 de pie … 1 agachado del todo (con resorte).</summary>
    public double Amount = 0.0;

    /// <summary>
    /// Avanza [dt]. [held]: la C apretada; [allowed]: a pie, en el suelo y
    /// fuera del agua.
    /// </summary>
    public void Step(double dt, bool held, bool allowed)
    {
        if (dt <= 0L)
        {
            return;
        }
        double target = (held && allowed) ? 1.0 : 0.0;
        Amount += (target - Amount) * (1L - System.Math.Exp((-_rate) * dt));
        if (System.Math.Abs((Amount - target)) < 1e-4)
        {
            Amount = target;
        }
    }

    /// <summary>Agachado para las criaturas (oído y escondite).</summary>
    public bool Crouched
    {
        get => Amount >= Threshold;
    }

    /// <summary>Multiplica la altura de los ojos sobre los pies.</summary>
    public double EyeScale
    {
        get => 1L - (1L - EyeFactor) * Amount;
    }

    /// <summary>
    /// Multiplica el largo de la entrada de caminar. Con [boost] (Mayús)
    /// agachado no corre: compensa para quedar en [speedFactor] de caminar.
    /// </summary>
    public double WalkScale(bool boost, double walkSpeed, double runSpeed)
    {
        double crouched = SpeedFactor * (boost ? (double)(walkSpeed / runSpeed) : (double)(1L));
        return 1L + (crouched - 1L) * Amount;
    }

    /// <summary>
    /// Escondido (`criaturas.md` §5.2.1): agachado dentro de algo que te
    /// tapa. [coverHeight]: alto de lo que te rodea (pasto alto, arbusto;
    /// 0 si nada); [eyeAboveFeet]: alto de tus ojos agachado. Tapa si la
    /// cubierta llega al 80 % de tus ojos.
    /// </summary>
    public static bool Hidden(bool crouched, double coverHeight, double eyeAboveFeet)
    {
        return crouched && coverHeight > 0L && coverHeight >= eyeAboveFeet * 0.8;
    }
}
