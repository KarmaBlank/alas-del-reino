// Traducido de features/flight/domain/wade_stance.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// Cómo va el viajero a pie según lo hondo del agua bajo los pies
/// (`pesca_y_cocina.md` §5.4.2, vadeo).
/// </summary>
public sealed partial class WaterStance : DartEnum
{
    /// <summary>Seco o con agua bajo la rodilla: camina como siempre.</summary>
    public static readonly WaterStance Walk = new("walk", 0);
    /// <summary>
    /// Agua de la rodilla al pecho: camina más lento por el fondo, con el
    /// arma en la mano (puede pelear).
    /// </summary>
    public static readonly WaterStance Wade = new("wade", 1);
    /// <summary>Agua sobre el pecho: flota y nada; recién ahí guarda el arma.</summary>
    public static readonly WaterStance Swim = new("swim", 2);

    public static readonly DartList<WaterStance> Values = DartList<WaterStance>.Unmodifiable(new WaterStance[] { Walk, Wade, Swim });

    private WaterStance(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Las reglas del vadeo: umbrales con histéresis, tiempo mínimo en cada
/// estado y la hondura medida con varias muestras bajo los pies.
/// </summary>
public partial class WadeRule
{
    /// <summary>Rodilla y pecho del viajero sobre el suelo (u; modelo × 1,8).</summary>
    public const double Knee = 0.1;
    /// <summary>Rodilla y pecho del viajero sobre el suelo (u; modelo × 1,8).</summary>
    public const double Chest = 0.3;
    /// <summary>
    /// Histéresis: se entra a vadear con más de [wadeIn] y se sale con
    /// menos de [wadeOut]; a nadar con más de [swimIn] y se sale con menos
    /// de [swimOut].
    /// </summary>
    public const double WadeIn = 0.11;
    /// <summary>
    /// Histéresis: se entra a vadear con más de [wadeIn] y se sale con
    /// menos de [wadeOut]; a nadar con más de [swimIn] y se sale con menos
    /// de [swimOut].
    /// </summary>
    public const double WadeOut = 0.08;
    /// <summary>
    /// Histéresis: se entra a vadear con más de [wadeIn] y se sale con
    /// menos de [wadeOut]; a nadar con más de [swimIn] y se sale con menos
    /// de [swimOut].
    /// </summary>
    public const double SwimIn = 0.32;
    /// <summary>
    /// Histéresis: se entra a vadear con más de [wadeIn] y se sale con
    /// menos de [wadeOut]; a nadar con más de [swimIn] y se sale con menos
    /// de [swimOut].
    /// </summary>
    public const double SwimOut = 0.26;
    /// <summary>Lo menos que se queda en un estado antes de cambiar (s).</summary>
    public const double MinHold = 0.5;
    /// <summary>Con qué rapidez la hondura medida sigue a la del suelo (1/s).</summary>
    public const double Follow = 3.0;
    /// <summary>Radio de las muestras alrededor de los pies (u).</summary>
    public const double Probe = 0.08;
    /// <summary>Rapidez a pie con agua bajo la rodilla y vadeando (× la de caminar).</summary>
    public const double ShallowSpeed = 0.9;
    /// <summary>Rapidez a pie con agua bajo la rodilla y vadeando (× la de caminar).</summary>
    public const double WadeSpeed = 0.7;
    /// <summary>
    /// Agua tan honda que nada en el acto (u): al caer o meterse de golpe
    /// no espera al suavizado (si no, bajaba al fondo y volvía a subir).
    /// </summary>
    public const double DeepNow = 0.6;

    public struct CtorPrivate { }
    public WadeRule(CtorPrivate _)
    {
    }

    /// <summary>
    /// El estado que sigue a [cur] con la hondura [depth] (ya suavizada),
    /// llevando [held] segundos en [cur].
    /// </summary>
    public static WaterStance Next(WaterStance cur, double depth, double held)
    {
        if (held < MinHold)
        {
            return cur;
        }
        switch (cur)
        {
            case var c1_ when c1_ == WaterStance.Walk:
                if (depth > SwimIn)
                {
                    return WaterStance.Swim;
                }
                if (depth > WadeIn)
                {
                    return WaterStance.Wade;
                }
                break;
            case var c2_ when c2_ == WaterStance.Wade:
                if (depth > SwimIn)
                {
                    return WaterStance.Swim;
                }
                if (depth < WadeOut)
                {
                    return WaterStance.Walk;
                }
                break;
            case var c3_ when c3_ == WaterStance.Swim:
                if (depth < WadeOut)
                {
                    return WaterStance.Walk;
                }
                if (depth < SwimOut)
                {
                    return WaterStance.Wade;
                }
                break;
            default: throw new DartStateError("switch");
        }
        return cur;
    }

    /// <summary>
    /// La hondura bajo los pies (u): el promedio de cinco muestras (el
    /// centro y cuatro alrededor a [probe]). [depthAt] da la hondura del
    /// agua en una dirección unitaria (0 en tierra).
    /// </summary>
    public static double Sample(Vector3 position, Vector3 forward, System.Func<Vector3, double> depthAt)
    {
        var up = position.Normalized();
        var f = (forward - (up * forward.Dot(up)));
        if (f.Length2 < 1e-12)
        {
            f.SetValues(1.0, 0.0, 0.0);
        }
        f.Normalize();
        var r = up.Cross(f);
        r.Normalize();
        double len = position.Length;
        double sum = depthAt(up);
        foreach (var o in DartList<Vector3>.Of(new Vector3[] { f, -f, r, -r }))
        {
            sum += depthAt((position + (o * Probe)).Normalized());
        }
        return System.Math.Max(0.0, sum / 5L) * ((len > 0L) ? 1L : 0L);
    }

    /// <summary>
    /// Un paso del estado: sigue la hondura [raw] con [follow] y decide.
    /// Devuelve la hondura suavizada, el estado y su tiempo.
    /// </summary>
    public static (double, WaterStance, double) Step(double smoothed, double raw, WaterStance cur, double held, double dt)
    {
        double k = 1L - System.Math.Exp((-Follow) * dt);
        double d = smoothed + (raw - smoothed) * k;
        if (raw > DeepNow)
        {
            return (System.Math.Max(d, raw), WaterStance.Swim, (cur == WaterStance.Swim) ? held + dt : 0.0);
        }
        var n = Next(cur, d, held + dt);
        return (d, n, (n == cur) ? held + dt : 0.0);
    }
}
