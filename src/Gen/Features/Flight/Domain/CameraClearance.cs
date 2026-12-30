// Traducido de features/flight/domain/camera_clearance.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// La cámara de 3.ª persona no entra en rocas, troncos ni lomas
/// (`primera_persona.md` §3.1): se acerca al viajero hasta lo primero
/// que tapa. Dart puro.
/// </summary>
public static partial class CameraClearance
{
    /// <summary>Muestras a lo largo del brazo de la cámara.</summary>
    public const long Samples = 8;

    /// <summary>
    /// Cuánto del brazo de [pivot] a [eye] queda libre (0–1): la última
    /// muestra antes de la primera que [blocked] dice tapada, con un
    /// margen de media muestra. 1 si nada tapa.
    /// </summary>
    public static double Reach(Vector3 pivot, Vector3 eye, System.Func<Vector3, bool> blocked)
    {
        var arm = eye - pivot;
        for (long i = 1; i <= Samples; i++)
        {
            double k = (double)i / Samples;
            if (blocked(pivot + (arm * k)))
            {
                return D.Clamp((double)((i - 1.5) / Samples), 0.0, 1.0);
            }
        }
        return 1.0;
    }

    /// <summary>
    /// Como [reach], pero continuo (`primera_persona.md` §3.1, 2026-12-09):
    /// entre la última muestra libre y la primera tapada busca el borde por
    /// bisección, y deja [margin] del brazo antes. Con [reach] el resultado
    /// saltaba de a 1/8 del brazo y, en un hoyo (el suelo detrás del
    /// viajero), la cámara temblaba de un salto al otro cada cuadro.
    ///
    /// [maxStep] (u): si se da, más muestras para que ninguna quede a más
    /// de eso de la otra (bajo tierra una pared fina de cueva cabía entre
    /// dos de las 8, `cuevas_v2.md` §7).
    /// </summary>
    public static double ReachFine(Vector3 pivot, Vector3 eye, System.Func<Vector3, bool> blocked, double margin = 0.0625, double? maxStep = default)
    {
        var arm = eye - pivot;
        long n = (maxStep is null) ? Samples : System.Math.Max(Samples, D.Ceil((arm.Length / maxStep.Value)));
        for (long i = 1; i <= n; i++)
        {
            double k = (double)i / n;
            if (!blocked(pivot + (arm * k)))
            {
                continue;
            }
            double free = (double)(i - 1) / n;
            double hit = k;
            for (long n2 = 0; n2 < 8; n2++)
            {
                double m = (free + hit) / 2L;
                if (blocked(pivot + (arm * m)))
                {
                    hit = m;
                }
                else
                {
                    free = m;
                }
            }
            return D.Clamp((double)(free - margin), 0.0, 1.0);
        }
        return 1.0;
    }

    /// <summary>
    /// Cuánto del brazo se usa ahora, desde [prev], si lo libre es [free]:
    /// se acerca al instante y se vuelve a alejar suave ([outRate] por s).
    /// Así no se arma un vaivén entre lo que tapa y lo que no.
    /// </summary>
    public static double Follow(double prev, double free, double dt, double outRate = 4.0)
    {
        if (free <= prev)
        {
            return free;
        }
        return prev + (free - prev) * (1L - System.Math.Exp((-outRate) * dt));
    }

    /// <summary>
    /// Bajo el suelo (`pesca_y_cocina.md` §4.2.12): el ojo de 3.ª se acerca
    /// a [pivot] por la línea de vista (85 %, 70 %… hasta 25 % del brazo)
    /// hasta el primer punto sobre el suelo ([above]); null si ninguno lo
    /// está (entonces se sube en vertical, como antes). Al pie de un
    /// barranco subirla la dejaba en la cima, lejos y alta.
    /// </summary>
    public static Vector3 PullIn(Vector3 pivot, Vector3 eye, System.Func<Vector3, bool> above)
    {
        for (double k = 0.85; k > 0.2; k -= 0.15)
        {
            var c = pivot + ((eye - pivot) * k);
            if (above(c))
            {
                return c;
            }
        }
        return null;
    }
}
