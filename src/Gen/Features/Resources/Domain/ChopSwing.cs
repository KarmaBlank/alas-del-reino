// Traducido de features/resources/domain/chop_swing.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>Una pose del tajo (`primera_persona.md` §5.1). Ángulos en radianes.</summary>
public partial class ChopPose
{
    /// <summary>
    /// Barrido del hacha alrededor de la vertical del cuerpo: + atrás a la
    /// derecha, 0 al frente, − a la izquierda.
    /// </summary>
    public double Sweep = 0.0;
    /// <summary>Cuánto sube el brazo hasta quedar horizontal (0 abajo, 1 horizontal).</summary>
    public double Raise = 0.0;
    /// <summary>Giro del torso (+ a la derecha), acompaña al barrido.</summary>
    public double Twist = 0.0;
}

/// <summary>
/// El tajo horizontal del hacha, de derecha a izquierda a la cintura:
/// carga, tajo con impacto a [impactAt] y rebote si pegó. Las mismas
/// curvas mueven el brazo del viajero (3.ª persona) y las manos de la
/// vista (1.ª). Dart puro, todo fórmula.
/// </summary>
public static partial class ChopSwing
{
    public const double Duration = 0.65;
    public const double ImpactAt = 0.33;
    public const double _loadEnd = 0.25;
    public const double _slashEnd = 0.35;
    /// <summary>
    /// Mientras la hoja corta (`recursos.md` §5.14): del fin de la carga al
    /// fin del tajo que sigue de largo. Solo ahí puede tocar algo.
    /// </summary>
    public const double CutFrom = 0.25;
    /// <summary>
    /// Mientras la hoja corta (`recursos.md` §5.14): del fin de la carga al
    /// fin del tajo que sigue de largo. Solo ahí puede tocar algo.
    /// </summary>
    public const double CutTo = 0.35;
    /// <summary>Cuánto queda el filo clavado en lo que tocó (s, `recursos.md` §5.18).</summary>
    public const double Stuck = 0.05;
    /// <summary>Hacia atrás a la derecha en la carga (70°).</summary>
    public const double Back = 1.2217304763960306;
    /// <summary>La guardia: el hacha un poco a la derecha, al frente.</summary>
    public const double Guard = 0.25;
    /// <summary>
    /// El tajo que sigue de largo (fallar) termina aquí, a la izquierda.
    /// Elegido para que el barrido pase por 0 justo en el impacto.
    /// </summary>
    public static readonly double _end = Back - (Back / _ease3((ImpactAt - _loadEnd) / (_slashEnd - _loadEnd)));

    public static double _ease3(double u)
    {
        return u * u * u;
    }

    public static double _smooth(double u)
    {
        double x = D.Clamp((double)u, 0.0, 1.0);
        return x * x * (3L - 2L * x);
    }

    /// <summary>El barrido a los [t] s si no pega nada (la hoja que corta).</summary>
    public static double SweepAt(double t)
    {
        var p = new ChopPose();
        Pose(t, false, p);
        return p.Sweep;
    }

    /// <summary>
    /// La pose a los [t] s del golpe; [hit]: pegó (rebota) o falló (sigue
    /// el barrido). [hitAt]: cuándo tocó la hoja (`recursos.md` §5.14; se
    /// queda donde tocó y rebota desde ahí). Fuera de 0..[duration], la
    /// guardia.
    /// </summary>
    public static void Pose(double t, bool hit, ChopPose @out, double hitAt = 0.33)
    {
        double sweep = default;
        if (t <= 0L || t >= Duration)
        {
            sweep = Guard;
        }
        else if (t < _loadEnd)
        {
            sweep = Guard + (Back - Guard) * _smooth(t / _loadEnd);
        }
        else if (hit && t >= hitAt)
        {
            // Se clava donde tocó y rebota un 15 % hacia atrás antes de volver
            // a la guardia.
            double at = SweepAt(D.Clamp((double)hitAt, _loadEnd, _slashEnd));
            // El filo queda clavado [stuck] s antes de rebotar (§5.18.3).
            double from = System.Math.Min(hitAt + Stuck, Duration - 0.05);
            double k = System.Math.Max(0.0, (t - from) / (Duration - from));
            double s = _smooth(k);
            sweep = at * (1L - s) + Guard * s + 0.15 * Back * System.Math.Sin(System.Math.PI * k) * (1L - k);
        }
        else if (t < _slashEnd)
        {
            double u = (t - _loadEnd) / (_slashEnd - _loadEnd);
            sweep = Back + (_end - Back) * _ease3(u);
        }
        else
        {
            // Falló: del final del barrido vuelve a la guardia.
            double k = (t - _slashEnd) / (Duration - _slashEnd);
            sweep = _end + (Guard - _end) * _smooth(k);
        }
        // El brazo sube a horizontal en la carga y baja al terminar.
        double raise = (t <= 0L || t >= Duration) ? 0.0 : _smooth(t / 0.2) * (1L - _smooth((t - 0.45) / 0.2));
        var o1_ = @out;
        o1_.Sweep = sweep;
        o1_.Raise = raise;
        o1_.Twist = (sweep - Guard) * 0.43 * raise;
    }
}
