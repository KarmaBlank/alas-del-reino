// Traducido de features/player/domain/view_tuck.dart.
#nullable disable
namespace Worldloom.Features.Player.Domain;


/// <summary>
/// Cuánto se encoge hacia los ojos la vista de 1.ª persona (manos y lo que
/// llevan) para no entrar en el mundo (`combate.md` §18.27). Dart puro.
///
/// Encoger todo alrededor del ojo por un mismo factor no cambia nada en
/// pantalla (cada punto se mueve por su propio rayo): solo lo acerca. Así
/// la mano queda siempre delante del suelo, las paredes y las piedras sin
/// una pasada aparte, y se ve igual que sin encoger.
/// </summary>
public static partial class ViewTuck
{
    /// <summary>
    /// Lo más que se encoge: el puño (a ~0,3 u) queda lejos del plano
    /// cercano ajustado (0,035 u).
    /// </summary>
    public const double Minimum = 0.2;
    /// <summary>Pasos de la búsqueda (precisión ~0,3 %).</summary>
    public const long Steps = 8;

    /// <summary>
    /// El factor (de [minimum] a 1) para que ningún punto de [points] (en el
    /// mundo, sin encoger) quede dentro de algo sólido ([solid]) al
    /// encogerlo hacia [eye]. 1 si nada toca.
    ///
    /// [ground], si viene, da el alto del suelo bajo un punto como un número
    /// (cuánto está el punto por encima; negativo: enterrado) y se pide una
    /// sola vez por punto y una para el ojo: entre los dos el suelo va
    /// derecho. La búsqueda lee esos números en vez de volver a calcular la
    /// montaña en cada paso (`rendimiento.md` §10.8).
    /// </summary>
    public static double Solve(Vector3 eye, DartList<Vector3> points, System.Func<Vector3, bool> solid, System.Func<Vector3, double> ground = null)
    {
        var p = new Vector3(default(Vector3.CtorZero));
        double atEye = (ground is { } t1_ ? t1_(eye) : default(double?)) ?? 0.0;
        var above = D.Build(new DartList<double>(), l2_ =>
        {
            if (ground is not null)
            {
                foreach (var q in points)
                {
                    l2_.Add(ground(q));
                }
            }
        });
        bool clear(double s)
        {
            for (long i = 0; i < above.Length; i++)
            {
                if (atEye + (above[i] - atEye) * s < 0L)
                {
                    return false;
                }
            }
            foreach (var q in points)
            {
                p.SetFrom(q);
                p.Sub(eye);
                p.Scale(s);
                p.Add(eye);
                if (solid(p))
                {
                    return false;
                }
            }
            return true;
        }
        if (clear(1.0))
        {
            return 1.0;
        }
        if (!clear(Minimum))
        {
            return Minimum;
        }
        double lo = Minimum;
        double hi = 1.0;
        for (long i = 0; i < Steps; i++)
        {
            double mid = (lo + hi) / 2L;
            if (clear(mid))
            {
                lo = mid;
            }
            else
            {
                hi = mid;
            }
        }
        return lo;
    }
}
