// Traducido de features/creatures/domain/sight_line.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// ¿Te ve? Línea de vista entre los ojos de un animal y el jugador
/// (`criaturas.md` §5.2.1): la tapan el terreno (una loma) y los
/// obstáculos (árboles, rocas). Dart puro: el mundo llega como dos
/// funciones, así sirve para el Códice y para la fauna.
/// </summary>
public static partial class SightLine
{
    /// <summary>Separación entre muestras (u). Con menos, un tronco delgado se cuela.</summary>
    public const double Spacing = 0.6;
    /// <summary>Tope de muestras por consulta (lejos se espacian más).</summary>
    public const long MaxSamples = 24;
    /// <summary>Radio de la sonda contra obstáculos (u).</summary>
    public const double Probe = 0.12;

    /// <summary>
    /// true si algo tapa la vista de [eye] a [target]. [surfaceRadius]:
    /// radio del suelo en la dirección unitaria dada (planeta con centro en
    /// el origen); [blocked]: si un punto cae dentro de un obstáculo.
    /// Los extremos no cuentan (el animal y el jugador están ahí).
    /// </summary>
    public static bool Hidden(Vector3 eye, Vector3 target, System.Func<Vector3, double> surfaceRadius, System.Func<Vector3, bool> blocked)
    {
        double d = eye.DistanceTo(target);
        if (d < 1e-6)
        {
            return false;
        }
        long n = System.Math.Min(MaxSamples, System.Math.Max(2L, D.Ceil((d / Spacing))));
        var p = new Vector3(default(Vector3.CtorZero));
        var dir = new Vector3(default(Vector3.CtorZero));
        for (long i = 1; i < n; i++)
        {
            double t = (double)i / n;
            p.SetFrom(eye);
            p.Scale(1L - t);
            p.AddScaled(target, t);
            double len = p.Length;
            if (len < 1e-9)
            {
                continue;
            }
            dir.SetFrom(p);
            dir.Scale(1L / len);
            // Bajo tierra (con un pelito de margen: el pasto no tapa).
            if (len < surfaceRadius(dir) - 0.05)
            {
                return true;
            }
            if (blocked(p))
            {
                return true;
            }
        }
        return false;
    }
}
