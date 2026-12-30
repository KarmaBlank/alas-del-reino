// Traducido de features/player/domain/swim_pose.dart.
#nullable disable
namespace Worldloom.Features.Player.Domain;


/// <summary>
/// La pose de nadar a pie (`pesca_y_cocina.md` §5.4.1): pura, sin
/// motor, para probarla con cinemática directa. La usa
/// `TravelerModel`; los ángulos de los brazos se piensan en el mundo
/// (cuánto apunta el brazo adelante desde «hacia abajo») y se pasan al
/// cuerpo restando la inclinación, así la brazada se ve igual de quieto
/// que a toda velocidad.
///
/// - En la superficie, quieto: casi derecho, pataleo de bicicleta y
///   manos que reman abiertas bajo el agua.
/// - En la superficie, avanzando: crol. El cuerpo se inclina hasta ~40°,
///   un brazo tira bajo el agua mientras el otro sale por el costado con
///   el codo alto; el tronco rueda hacia el brazo que tira; patada corta
///   de tres golpes por brazada, siempre bajo el agua.
/// - Bajo el agua: horizontal, braza con deslizamiento y patada de rana;
///   quieto, remando suave.
/// </summary>
public partial class SwimPose
{
    /// <summary>
    /// Inclinación hacia adelante en la superficie: quieto y a toda
    /// velocidad (rad; ~5° y ~40°).
    /// </summary>
    public const double LeanStill = 0.08;
    /// <summary>
    /// Inclinación hacia adelante en la superficie: quieto y a toda
    /// velocidad (rad; ~5° y ~40°).
    /// </summary>
    public const double LeanFull = 0.7;
    /// <summary>Rapidez (u/s) con la que el crol va completo.</summary>
    public const double FullSpeed = 1.2;
    /// <summary>
    /// Brazadas completas (los dos brazos) por segundo: quieto y a toda
    /// velocidad; bajo el agua, braza.
    /// </summary>
    public const double TreadRate = 0.75;
    /// <summary>
    /// Brazadas completas (los dos brazos) por segundo: quieto y a toda
    /// velocidad; bajo el agua, braza.
    /// </summary>
    public const double CrawlRate = 0.85;
    /// <summary>
    /// Brazadas completas (los dos brazos) por segundo: quieto y a toda
    /// velocidad; bajo el agua, braza.
    /// </summary>
    public const double UnderRate = 0.7;
    /// <summary>
    /// Crol: el brazo entra adelante ([reach], desde abajo hacia adelante)
    /// y termina el tirón junto a la cadera ([finish]).
    /// </summary>
    public const double Reach = 1.35;
    /// <summary>
    /// Crol: el brazo entra adelante ([reach], desde abajo hacia adelante)
    /// y termina el tirón junto a la cadera ([finish]).
    /// </summary>
    public const double Finish = -0.45;

    public struct CtorPrivate { }
    public SwimPose(CtorPrivate _)
    {
    }

    /// <summary>Cuánto pesa el crol (0 quieto, 1 avanzando) a [move] (0..1).</summary>
    public static double CrawlWeight(double move)
    {
        return _smooth(0.12, 0.55, move);
    }

    /// <summary>Inclinación del cuerpo en la superficie a [move] (0..1).</summary>
    public static double SurfaceLean(double move)
    {
        return LeanStill + (LeanFull - LeanStill) * CrawlWeight(move);
    }

    /// <summary>
    /// Bajo el agua: inclinación respecto a vertical (π/2 = horizontal),
    /// con [tilt] la de la velocidad (+ sube) y [move] 0..1. Quieto queda
    /// casi horizontal, con la cabeza apenas arriba.
    /// </summary>
    public static double UnderLean(double tilt, double move)
    {
        double t = D.Clamp((double)tilt, -0.7, 0.7) * _smooth(0.05, 0.4, move);
        return (System.Math.PI / 2L) - 0.2 * (1L - move) - t;
    }

    /// <summary>Avance de la fase (rad/s) a [move], en la superficie o bajo el agua.</summary>
    public static double PhaseRate(double move, bool under = false)
    {
        if (under)
        {
            return 2L * System.Math.PI * (0.35 + UnderRate * move);
        }
        double c = CrawlWeight(move);
        return 2L * System.Math.PI * (TreadRate * (1L - c) + CrawlRate * (0.6 + 0.4 * move) * c);
    }

    /// <summary>Fase del brazo [i] (0..2π): el izquierdo media vuelta detrás.</summary>
    public static double _armPhase(double phase, long i)
    {
        return D.Mod((phase + ((i == 0) ? (double)(0L) : (double)(System.Math.PI))), (2L * System.Math.PI));
    }

    /// <summary>
    /// Brazo [i] en la superficie con la fase [phase], [move] 0..1 y el
    /// cuerpo inclinado [lean].
    /// </summary>
    public static (double Abduct, double ElbowFwd, double ElbowUp, double Swing) SurfaceArm(long i, double phase, double move, double lean)
    {
        double c = CrawlWeight(move);
        // Remar quieto: brazos adelante y abiertos, que van y vienen.
        double scull = System.Math.Sin(phase + ((i == 0) ? (double)(0L) : (double)(System.Math.PI)));
        (double Abduct, double Alpha, double ElbowFwd) tread = (Abduct: 0.45 + 0.25 * scull, Alpha: 0.6, ElbowFwd: 0.45 + 0.2 * scull);
        // Crol.
        double p = _armPhase(phase, i);
        double alpha = default;
        double abduct = default;
        double elbowFwd = default;
        double elbowUp = 0.0;
        if (p < System.Math.PI)
        {
            // Tirón bajo el agua: de adelante a la cadera, codo doblado al medio.
            double u = p / System.Math.PI;
            alpha = Reach + (Finish - Reach) * _ease(u);
            abduct = 0.12;
            elbowFwd = 0.35 * System.Math.Sin(System.Math.PI * u);
        }
        else
        {
            // Recobro fuera del agua: el brazo sale por el costado, alto, y solo
            // al final va adelante (si avanzara antes, el cuerpo inclinado lo
            // metería al agua). El codo se abre hacia arriba.
            double u = (p - System.Math.PI) / System.Math.PI;
            double arc = System.Math.Sin(System.Math.PI * u);
            alpha = Finish + (Reach - Finish) * D.Pow(u, 2.5);
            abduct = 0.12 + 2.2 * arc;
            elbowFwd = 0.2 * arc;
            elbowUp = 0.6 * arc;
        }
        double a = tread.Alpha + (alpha - tread.Alpha) * c;
        return (Abduct: tread.Abduct + (abduct - tread.Abduct) * c, ElbowFwd: tread.ElbowFwd + (elbowFwd - tread.ElbowFwd) * c, ElbowUp: elbowUp * c, Swing: -(a + lean));
    }

    /// <summary>Pierna [i] en la superficie.</summary>
    public static (double Knee, double Spread, double Swing) SurfaceLeg(long i, double phase, double move)
    {
        double c = CrawlWeight(move);
        double off = (i == 0) ? 0.0 : System.Math.PI;
        // Bicicleta lenta quieto.
        double pedal = phase + off;
        double treadSwing = (-0.35) + 0.32 * System.Math.Sin(pedal);
        double treadKnee = 0.85 + 0.45 * System.Math.Sin(pedal + (System.Math.PI / 2L));
        // Patada de crol: tres golpes por brazada, corta.
        double kick = 3L * phase + off;
        double crawlSwing = 0.02 + 0.22 * System.Math.Sin(kick);
        double crawlKnee = 0.18 + 0.3 * System.Math.Max(0.0, System.Math.Sin(kick + 0.9));
        return (Knee: treadKnee + (crawlKnee - treadKnee) * c, Spread: 0.05 + 0.05 * (1L - c), Swing: treadSwing + (crawlSwing - treadSwing) * c);
    }

    /// <summary>
    /// Rodar del tronco en el crol (rad, alrededor de su eje adelante): baja
    /// el hombro del brazo que tira.
    /// </summary>
    public static double SurfaceRoll(double phase, double move)
    {
        return 0.32 * System.Math.Sin(phase) * CrawlWeight(move);
    }

    /// <summary>La cabeza se echa atrás lo que el cuerpo se inclina (mira adelante).</summary>
    public static double SurfaceHead(double lean)
    {
        return (-0.65) * lean;
    }

    /// <summary>Brazo [i] bajo el agua: braza a [move] (0..1); quieto, remando.</summary>
    public static (double Abduct, double ElbowFwd, double ElbowUp, double Swing) UnderArm(long i, double phase, double move)
    {
        double p = (D.Mod(phase, (2L * System.Math.PI))) / (2L * System.Math.PI);
        // Braza: abre (0–0,35), lleva a la cadera (0,35–0,55), vuelve
        // adelante pegado al cuerpo (0,55–0,8) y desliza.
        double swing = default;
        double abduct = default;
        double elbow = default;
        if (p < 0.35)
        {
            double u = _ease(p / 0.35);
            swing = (-2.9) + 1.2 * u;
            abduct = 0.2 + 1.1 * u;
            elbow = 0.5 * u;
        }
        else if (p < 0.55)
        {
            double u = _ease((p - 0.35) / 0.2);
            swing = (-1.7) + 1.8 * u;
            abduct = 1.3 - 1.1 * u;
            elbow = 0.5 - 0.4 * u;
        }
        else if (p < 0.8)
        {
            double u = _ease((p - 0.55) / 0.25);
            swing = 0.1 - 3.0 * u;
            abduct = 0.2;
            elbow = 0.1 + 1.3 * System.Math.Sin(System.Math.PI * u);
        }
        else
        {
            swing = -2.9;
            abduct = 0.2;
            elbow = 0.0;
        }
        double m = _smooth(0.05, 0.4, move);
        double scull = System.Math.Sin(phase * 1.5 + ((i == 0) ? (double)(0L) : (double)(System.Math.PI)));
        return (Abduct: (0.7 + 0.3 * scull) + (abduct - (0.7 + 0.3 * scull)) * m, ElbowFwd: 0.5 + (elbow - 0.5) * m, ElbowUp: 0.0, Swing: (-1.5) + (swing + 1.5) * m);
    }

    /// <summary>
    /// Pierna [i] bajo el agua: patada de rana con la braza; quieto, un
    /// aleteo lento.
    /// </summary>
    public static (double Knee, double Spread, double Swing) UnderLeg(long i, double phase, double move)
    {
        double p = (D.Mod(phase, (2L * System.Math.PI))) / (2L * System.Math.PI);
        // Recoge las piernas mientras los brazos vuelven y patea al
        // deslizar.
        double knee = default;
        double swing = default;
        double spread = default;
        if (p < 0.55)
        {
            knee = 0.1;
            swing = 0.05;
            spread = 0.06;
        }
        else if (p < 0.8)
        {
            double u = _ease((p - 0.55) / 0.25);
            knee = 0.1 + 1.6 * u;
            swing = 0.05 - 0.5 * u;
            spread = 0.06 + 0.3 * u;
        }
        else
        {
            double u = _ease((p - 0.8) / 0.2);
            knee = 1.7 - 1.6 * u;
            swing = (-0.45) + 0.5 * u;
            spread = 0.36 - 0.3 * u;
        }
        double m = _smooth(0.05, 0.4, move);
        double flutter = 0.18 * System.Math.Sin(phase * 2L + ((i == 0) ? (double)(0L) : (double)(System.Math.PI)));
        return (Knee: 0.2 + (knee - 0.2) * m, Spread: 0.05 + (spread - 0.05) * m, Swing: flutter + (swing - flutter) * m);
    }

    public static double _ease(double u)
    {
        double t = D.Clamp((double)u, 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    public static double _smooth(double a, double b, double x)
    {
        return _ease((x - a) / (b - a));
    }
}
