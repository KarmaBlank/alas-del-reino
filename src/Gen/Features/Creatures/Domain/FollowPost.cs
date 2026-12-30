// Traducido de features/creatures/domain/follow_post.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// El puesto de la compañera a pie: detrás de hacia donde caminas, del
/// costado en que ya está; quieto, no te rodea ni se te pone delante.
/// </summary>
public static partial class FollowPost
{
    /// <summary>Más rápido que esto (u/s, en planta) cuentas como caminando.</summary>
    public const double Moving = 0.6;
    /// <summary>
    /// Nunca va a quedar más cerca que esto de ti, al borde de su cuerpo
    /// (~2,7 m: «que se acerque, pero no tan cerca»).
    /// </summary>
    public const double MinGap = 0.8;
    /// <summary>
    /// Quieto: si ya está a menos de esto × [distance] de ti (centro), se
    /// queda donde está.
    /// </summary>
    public const double Settle = 1.6;

    /// <summary>
    /// Distancia del centro de su cuerpo a ti en su puesto (u). [halfLength]:
    /// media columna; así su borde queda a ≥ [minGap] aunque te dé la
    /// cabeza o la cola.
    /// </summary>
    public static double Distance(double size, double halfLength)
    {
        double d = 1.5 + 1.2 * size;
        double need = MinGap + halfLength;
        return (d > need) ? d : need;
    }

    /// <summary>
    /// Adónde ir, o null si se queda donde está.
    ///
    /// [me] y [up]: el jugador y su vertical; [velocity]: la del jugador;
    /// [center]: el centro del cuerpo; [gap]: de ti al borde de su cuerpo
    /// ahora; [dist]: [distance].
    /// </summary>
    public static Vector3 Goal(Vector3 me, Vector3 up, Vector3 velocity, Vector3 center, double gap, double dist)
    {
        var rel = center - me;
        rel.AddScaled(up, -rel.Dot(up));
        double flat = rel.Length;
        var v = velocity - (up * velocity.Dot(up));
        if (v.Length > Moving)
        {
            // Caminando: detrás de hacia donde vas (no de hacia donde miras) y
            // del costado en que ya está, para no cruzarte por delante.
            var back = -v.Normalized();
            var side = up.Cross(back);
            side.Normalize();
            if (rel.Dot(side) < 0L)
            {
                side = -side;
            }
            return me + (back * dist) + (side * (dist * 0.5));
        }
        // Quieto: ni te rodea ni se te pone al lado.
        if (gap < MinGap)
        {
            return null;
        }
        // te acercaste tú (a montarla).
        if (flat <= dist * Settle)
        {
            return null;
        }
        // Viene derecho desde donde está y para en su lado.
        if (flat < 1e-6)
        {
            return null;
        }
        return me + (rel * (dist / flat));
    }
}
