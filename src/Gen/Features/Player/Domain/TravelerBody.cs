// Traducido de features/player/domain/traveler_body.dart.
#nullable disable
namespace Worldloom.Features.Player.Domain;


/// <summary>
/// El tamaño dibujado del viajero (`primera_persona.md` §2): el modelo se
/// agranda × [scale] desde los pies; la física (centro a [feetBelowCenter]
/// de los pies, radio, velocidades) no cambia. Lo que sale del tamaño del
/// viajero (ojos, pecho, alcance, golpe) se pregunta aquí. Dart puro.
/// </summary>
public static partial class TravelerBody
{
    /// <summary>Cuánto más grande se dibuja que el modelo original (~0,27 u).</summary>
    public const double Scale = 1.8;
    /// <summary>Del centro del cuerpo físico a los pies (`FlightTuning.groundOffset`).</summary>
    public const double FeetBelowCenter = 0.12;
    /// <summary>Ojos sobre el centro en el modelo original (`FlightTuning.eyeHeight`).</summary>
    public const double BaseEyeHeight = 0.125;
    /// <summary>
    /// Alcance de la E desde el pecho hasta el borde de lo que tomas
    /// (`recursos.md` §5.1; 0,35 en el modelo original).
    /// </summary>
    public const double Reach = 0.55;
    /// <summary>
    /// Altura del tajo del hacha sobre el suelo: la cintura
    /// (`primera_persona.md` §5.1).
    /// </summary>
    public const double ChopHeight = 0.2;
    /// <summary>Dónde pega el hacha, relativo al centro: adelante y arriba.</summary>
    public const double StrikeForward = 0.22;
    /// <summary>Dónde pega el hacha, relativo al centro: adelante y arriba.</summary>
    public const double StrikeUp = 0.08;
    /// <summary>Tamaño de lo que se sigue con la cámara de 3.ª persona a pie.</summary>
    public const double CameraSize = 1.8;
    /// <summary>
    /// Cuánto baja la pelvis dibujada bajo el centro al ir montado (el
    /// modelo baja 0,035 y la cadera cuelga 0,012 × [scale]).
    /// </summary>
    public const double RidePelvisDrop = 0.056600000000000004;
    /// <summary>
    /// Del lomo al centro del jinete: la pelvis queda apoyada, sin hundirse
    /// (más 1 cm de montura).
    /// </summary>
    public const double SaddleGap = 0.0666;
    /// <summary>Muslo dibujado (u) y media separación de las caderas.</summary>
    public const double Thigh = 0.0972;
    /// <summary>Muslo dibujado (u) y media separación de las caderas.</summary>
    public const double HipHalf = 0.0342;
    /// <summary>La caña dibujada hasta la planta (u) y los radios de muslo y caña.</summary>
    public const double Shin = 0.1008;
    /// <summary>La caña dibujada hasta la planta (u) y los radios de muslo y caña.</summary>
    public const double ThighRadius = 0.0252;
    /// <summary>La caña dibujada hasta la planta (u) y los radios de muslo y caña.</summary>
    public const double ShinRadius = 0.0216;
    /// <summary>
    /// La articulación de la cadera sobre lo alto del lomo (u): la pelvis
    /// se apoya [saddleGap] arriba y la cadera cuelga [ridePelvisDrop].
    /// </summary>
    public const double HipAboveBack = 0.010000000000000002;
    /// <summary>
    /// Cuánto va el muslo hacia adelante (fracción del largo): las rodillas
    /// un poco por delante de la cadera, como en una silla.
    /// </summary>
    public const double ThighForward = 0.3;
    /// <summary>
    /// Cuánto va la caña hacia atrás (fracción del largo): el pie cuelga
    /// apenas detrás de la rodilla.
    /// </summary>
    public const double ShinBack = 0.12;
    /// <summary>
    /// Lo que la pierna puede apoyarse en la piel (× su radio): pelaje y
    /// montura ceden un poco.
    /// </summary>
    public const double SkinGive = 0.4;

    /// <summary>
    /// Cuánto sube la raíz del modelo para que los pies no se hundan. Montado
    /// ([seated] 1) no sube: la pelvis queda en la montura.
    /// </summary>
    public static double RootLift(double seated)
    {
        return FeetBelowCenter * (Scale - 1L) * (1L - D.Clamp((double)seated, 0.0, 1.0));
    }

    /// <summary>
    /// Ojos sobre el centro del cuerpo físico (a pie: ~0,32 u; ~0,44 u del
    /// suelo).
    /// </summary>
    public static double EyeAboveCenter(double eyeHeight = 0.125, double seated = 0.0)
    {
        return RootLift(seated) + eyeHeight * Scale;
    }

    /// <summary>El pecho sobre el centro (desde donde se mide el alcance de la E).</summary>
    public static double ChestAboveCenter
    {
        get => RootLift(0.0) + 0.08 * Scale;
    }

    /// <summary>
    /// Piernas a horcajadas sobre un lomo de radio [girth] (u): abrir,
    /// adelante (−) y rodilla, en radianes. Lomo angosto (el ave): agachado
    /// con los muslos adelante. Lomo ancho: los muslos se abren por encima
    /// del costado y las piernas cuelgan, sin atravesarlo.
    /// </summary>
    public static (double Knee, double Spread, double Swing) RideLegs(double girth)
    {
        // Se abren del todo cuando el lomo pasa del 70 % del muslo.
        double w = D.Clamp((double)((girth - HipHalf) / (Thigh * 0.7)), 0.0, 1.0);
        double mix(double a, double b)
        {
            return a + (b - a) * w;
        }
        return D.Let<(double, double, double), (double Knee, double Spread, double Swing)>((mix(0.45, 1.35), mix(-1.5, -0.35), mix(2.2, 1.3)), static r_ => (Knee: r_.Item3, Spread: r_.Item1, Swing: r_.Item2));
    }

    /// <summary>
    /// La pierna derecha a horcajadas sobre el corte del cuerpo bajo la
    /// silla: [section] son círculos (afuera, altura, radio) en u, medidos
    /// desde lo alto del lomo en el medio (el lomo y, si quedan cerca, los
    /// hombros de la montura). El muslo baja por el flanco lo más que puede
    /// sin entrar; la caña cuelga lo más vertical que puede sin entrar.
    /// Devuelve las direcciones del muslo y de la caña en el modelo (x a la
    /// derecha, y arriba, z adelante), la rotación de la cadera y el doblez
    /// de la rodilla (que gira en x local) para ponerlas así. La izquierda
    /// es el espejo ([mirror]).
    /// </summary>
    public static global::Worldloom.Features.Player.Domain.RideLeg RideLeg(DartList<(double, double, double)> section)
    {
        double hipX = HipHalf;
        double hipY = HipAboveBack;
        double fz = Thigh * ThighForward;
        double d = System.Math.Sqrt(Thigh * Thigh - fz * fz);
        // Cuánto le falta a un punto para quedar fuera de todo (− = adentro).
        double clear(double x, double y, double r)
        {
            double worst = DartDouble.Infinity;
            foreach (var it1_ in section)
            {
                double cx = it1_.Item1;
                double cy = it1_.Item2;
                double cr = it1_.Item3;
                double dx = x - cx;
                double dy = y - cy;
                worst = System.Math.Min(worst, System.Math.Sqrt(dx * dx + dy * dy) - cr - r);
            }
            return worst;
        }
        // Muslo: el ángulo bajo la horizontal (de −8° a 100°), el más
        // colgado que queda afuera; si ninguno, el que menos entra. Se mira
        // de la mitad a la rodilla: junto a la cadera va sobre el lomo.
        double thighClear(double a)
        {
            double worst = DartDouble.Infinity;
            foreach (double t2 in DartList<double>.Unmodifiable(new double[] { 0.6, 0.8, 1.0 }))
            {
                worst = System.Math.Min(worst, clear(hipX + d * System.Math.Cos(a) * t2, hipY - d * System.Math.Sin(a) * t2, ThighRadius * (1L - SkinGive)));
            }
            return worst;
        }
        const double lowest = -0.13962634015954636;
        double alpha = lowest;
        double best = -DartDouble.Infinity;
        double bestA = alpha;
        for (double a = lowest; a <= ((100L * System.Math.PI) / 180L); a += System.Math.PI / 90L)
        {
            double c = thighClear(a);
            if (c >= 0L)
            {
                alpha = a;
            }
            if (c > best)
            {
                best = c;
                bestA = a;
            }
        }
        if (thighClear(alpha) < 0L)
        {
            alpha = bestA;
        }
        double kx = hipX + d * System.Math.Cos(alpha);
        double ky = hipY - d * System.Math.Sin(alpha);
        // Caña: abierta afuera desde la vertical (0° a 80°), la más vertical
        // que queda afuera.
        double sb = Shin * ShinBack;
        double sd = System.Math.Sqrt(Shin * Shin - sb * sb);
        double shinClear(double b)
        {
            double worst = DartDouble.Infinity;
            foreach (double t2 in DartList<double>.Unmodifiable(new double[] { 0.35, 0.7, 1.0 }))
            {
                worst = System.Math.Min(worst, clear(kx + sd * System.Math.Sin(b) * t2, ky - sd * System.Math.Cos(b) * t2, ShinRadius * (1L - SkinGive)));
            }
            return worst;
        }
        double beta = -1.0;
        double bestC = -DartDouble.Infinity;
        double bestB = 0.0;
        for (double b = 0.0; b <= ((80L * System.Math.PI) / 180L); b += System.Math.PI / 90L)
        {
            double c = shinClear(b);
            if (c >= 0L)
            {
                beta = b;
                break;
            }
            if (c > bestC)
            {
                bestC = c;
                bestB = b;
            }
        }
        if (beta < 0L)
        {
            beta = bestB;
        }
        var t = Vector3.Create(kx - hipX, ky - hipY, fz);
        t.Normalize();
        var sh = Vector3.Create(sd * System.Math.Sin(beta), (-sd) * System.Math.Cos(beta), -sb);
        sh.Normalize();
        return global::Worldloom.Features.Player.Domain.RideLeg.FromDirections(t, sh);
    }

    /// <summary>Hasta dónde llega la rodilla hacia el costado (u) con [rideLegs].</summary>
    public static double KneeOut(double girth)
    {
        (double Knee, double Spread, double Swing) l = RideLegs(girth);
        // Muslo: baja (−y), gira adelante [swing] (x) y se abre [spread] (z).
        double down = System.Math.Cos(l.Swing);
        return HipHalf + Thigh * down * System.Math.Sin(l.Spread);
    }
}

/// <summary>
/// Una pierna a horcajadas (`criaturas.md` §7.3.7): hacia dónde van el
/// muslo y la caña en el modelo, la rotación de la cadera y el doblez de
/// la rodilla (en x local) que las ponen así.
/// </summary>
public partial class RideLeg
{
    public readonly Vector3 Thigh;
    public readonly Vector3 Shin;
    public readonly Quaternion Hip;
    public readonly double Knee;

    public struct CtorPrivate { }
    public RideLeg(CtorPrivate _, Vector3 thigh, Vector3 shin, Quaternion hip, double knee)
    {
        this.Thigh = thigh;
        this.Shin = shin;
        this.Hip = hip;
        this.Knee = knee;
    }

    /// <summary>
    /// Desde las direcciones del muslo [t] y de la caña [s] (unitarias).
    /// En reposo la pierna cuelga en −y y la rodilla, girando +k en x,
    /// lleva la caña hacia −z: la cadera manda −y a [t] y −z a la parte
    /// de [s] perpendicular a [t].
    /// </summary>
    public static RideLeg FromDirections(Vector3 t, Vector3 s)
    {
        double c = D.Clamp((double)s.Dot(t), -1.0, 1.0);
        var p = s - (t * c);
        if (p.Length2 < 1e-10)
        {
            // Pierna recta: la rodilla mira adelante (la caña iría atrás).
            p = Vector3.Create(0.0, 0.0, -1.0) - (t * (-t.Z));
        }
        p.Normalize();
        var x = t.Cross(p);
        x.Normalize();
        var m = Matrix3.Columns(x, -t, -p);
        return new RideLeg(default(RideLeg.CtorPrivate), t.Clone(), s.Clone(), Quaternion.FromRotation(m), System.Math.Acos(c));
    }

    /// <summary>La pierna del otro lado (espejo en x).</summary>
    public RideLeg Mirror
    {
        get => RideLeg.FromDirections(Vector3.Create(-Thigh.X, Thigh.Y, Thigh.Z), Vector3.Create(-Shin.X, Shin.Y, Shin.Z));
    }
}
