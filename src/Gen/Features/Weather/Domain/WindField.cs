// Traducido de features/weather/domain/wind_field.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// El viento en un lugar y momento (`clima.md` §11): hacia dónde sopla,
/// la fuerza de fondo del clima de ahí y la ráfaga que está pasando.
/// </summary>
public partial class WindSample
{
    public static readonly WindSample Calm = new WindSample(direction: CloudField.Wind.Normalized(), @base: 0.0, gust: 0.0);
    /// <summary>Hacia dónde sopla (unitario, en el mundo; el de las nubes).</summary>
    public readonly Vector3 Direction;
    /// <summary>Fuerza de fondo (0 calma, ~0,3 brisa, ~0,6 ventoso, 1 tormenta).</summary>
    public readonly double Base;
    /// <summary>La ráfaga que pasa (0 nada, 1 la más fuerte).</summary>
    public readonly double Gust;

    public WindSample(Vector3 direction, double @base, double gust)
    {
        this.Direction = direction;
        this.Base = @base;
        this.Gust = gust;
    }

    /// <summary>Todo junto, 0..1: lo que mueve el pasto, inclina la lluvia y suena.</summary>
    public double Strength
    {
        get => D.Clamp((double)(0.6 * Base + Gust * (0.55 + 0.45 * Base)), 0.0, 1.0);
    }

    /// <summary>Cómo se llama (para el registro y las pruebas).</summary>
    public string Label
    {
        get => (Base < 0.15) ? "calma" : (Base < 0.45) ? "brisa" : (Base < 0.8) ? "ventoso" : "tormenta";
    }
}

/// <summary>
/// Una ráfaga: un frente que barre el mundo en la dirección del viento a
/// [WindField.frontSpeed] u/s. En cada punto sube y baja en [length] s
/// (seno al cuadrado, hasta [peak]); de costado cubre franjas de
/// [halfWidth] u que se repiten cada [WindField.sidePeriod] u.
/// </summary>
public partial class GustFront
{
    /// <summary>El tramo (índice) del que sale: lo identifica.</summary>
    public readonly long Slot;
    /// <summary>Tiempo de frente (s) en que empieza y cuánto dura en un punto.</summary>
    public readonly double Start;
    /// <summary>Tiempo de frente (s) en que empieza y cuánto dura en un punto.</summary>
    public readonly double Length;
    /// <summary>Fuerza en la cumbre (0..1).</summary>
    public readonly double Peak;
    /// <summary>
    /// Dónde caen sus franjas de costado (0..1 del período) y su medio
    /// ancho (u).
    /// </summary>
    public readonly double SideOffset;
    /// <summary>
    /// Dónde caen sus franjas de costado (0..1 del período) y su medio
    /// ancho (u).
    /// </summary>
    public readonly double HalfWidth;

    public GustFront(long slot, double start, double length, double peak, double sideOffset, double halfWidth)
    {
        this.Slot = slot;
        this.Start = start;
        this.Length = length;
        this.Peak = peak;
        this.SideOffset = sideOffset;
        this.HalfWidth = halfWidth;
    }

    /// <summary>
    /// Cuánto se siente en un punto con tiempo de frente [tau] y coordenada
    /// de costado [side] (u).
    /// </summary>
    public double At(double tau, double side)
    {
        double phase = (tau - Start) / Length;
        if (phase <= 0L || phase >= 1L)
        {
            return 0.0;
        }
        double s = System.Math.Sin(System.Math.PI * phase);
        return Peak * s * s * Lateral(side);
    }

    /// <summary>1 en el centro de una franja, 0 fuera (orilla suave).</summary>
    public double Lateral(double side)
    {
        double x = (side / WindField.SidePeriod) + SideOffset;
        double d = System.Math.Abs((x - D.RoundToDouble(x))) * WindField.SidePeriod;
        return 1L - WindFieldLib._smooth(HalfWidth * 0.55, HalfWidth, d);
    }
}

/// <summary>
/// La única fuente del viento (`clima.md` §11). Sin estado: función de la
/// semilla, la posición, el reloj del mundo y el clima del lugar. En coop
/// todos ven y oyen las mismas ráfagas al mismo tiempo.
///
/// - **Fondo** ([baseAt]): el viento del clima (`WeatherSample.wind`,
///   sube con nubes y tormenta) o, con cielo limpio, el de una mancha de
///   viento lenta (algunos días de sol son ventosos).
/// - **Ráfagas** ([gustAt]): frentes planos perpendiculares al viento que
///   barren el planeta a [frontSpeed]. En cada tramo de [slot] s de
///   «tiempo de frente» puede haber uno; la probabilidad y la fuerza suben
///   con el fondo: casi ninguno en calma, seguidos en tormenta.
/// </summary>
public static partial class WindField
{
    /// <summary>Velocidad del frente (u/s) en el mundo.</summary>
    public const double FrontSpeed = 8.0;
    /// <summary>Un frente posible por tramo (s de tiempo de frente).</summary>
    public const double Slot = 12.0;
    /// <summary>Cada cuánto (u) se repiten de costado las franjas de un frente.</summary>
    public const double SidePeriod = 260.0;
    /// <summary>
    /// Lo que dura una ráfaga en un punto (s): de [minLength] a
    /// [maxLength] con calma, hasta [stormExtra] s más en tormenta (cabe
    /// siempre en su tramo).
    /// </summary>
    public const double MinLength = 3.0;
    /// <summary>
    /// Lo que dura una ráfaga en un punto (s): de [minLength] a
    /// [maxLength] con calma, hasta [stormExtra] s más en tormenta (cabe
    /// siempre en su tramo).
    /// </summary>
    public const double MaxLength = 7.0;
    /// <summary>
    /// Lo que dura una ráfaga en un punto (s): de [minLength] a
    /// [maxLength] con calma, hasta [stormExtra] s más en tormenta (cabe
    /// siempre en su tramo).
    /// </summary>
    public const double StormExtra = 4.0;
    /// <summary>Rumbo del viento (el de las nubes, fijo en el mundo).</summary>
    public static readonly Vector3 Direction = CloudField.Wind.Normalized();
    /// <summary>El eje de costado de los frentes (perpendicular al viento).</summary>
    public static readonly Vector3 SideAxis = ((System.Func<Vector3>)(() =>
    {
        var s = Direction.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (s.Length2 < 1e-6)
        {
            s = Direction.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        s.Normalize();
        return s;
    }))();

    /// <summary>
    /// Probabilidad de que un tramo traiga ráfaga con fondo [base].
    /// En calma, una de cada ~5 (antes 0,07: una cada ~3 min, y el dueño
    /// no veía ráfagas; `clima.md` §11.7).
    /// </summary>
    public static double Chance(double @base)
    {
        return 0.18 + 0.74 * WindFieldLib._smooth(0.1, 0.9, @base);
    }

    /// <summary>Fuerza de fondo en [p] con el clima [w] de ahí, al tiempo [time].</summary>
    public static double BaseAt(WeatherSample w, Vector3 p, double time, long seed = 0)
    {
        // La mancha de viento: celdas de ~3000 u que cambian en ~25 min.
        var q = (p / 3000.0) + Vector3.Create(time / 1500L, (D.Mod(seed, 97)) * 1.37, (D.Mod(seed, 89)) * 2.11);
        double n = CloudField.Noise(q);
        // Casi la mitad del tiempo calma; brisa lo común; a veces ventoso.
        double patch = 0.65 * WindFieldLib._smooth(0.42, 0.85, n);
        return D.Clamp((double)System.Math.Max(w.Wind, patch), 0.0, 1.0);
    }

    /// <summary>
    /// Tiempo de frente en [p] al tiempo [time]: lo que tardó el frente en
    /// llegar ahí (los de más adelante en el viento lo ven después).
    /// </summary>
    public static double FrontTime(Vector3 p, double time)
    {
        return time - (p.Dot(Direction) / FrontSpeed);
    }

    /// <summary>El frente del tramo [k] con fondo [base] (null si ese tramo no trae).</summary>
    public static GustFront Front(long k, double @base, long seed = 0)
    {
        if (_rand(k, 0L, seed) >= Chance(@base))
        {
            return null;
        }
        double length = MinLength + (MaxLength - MinLength) * _rand(k, 1L, seed) + StormExtra * @base;
        double start = k * Slot + (Slot - length) * _rand(k, 2L, seed);
        double peak = (0.35 + 0.65 * @base) * (0.65 + 0.35 * _rand(k, 3L, seed));
        return new GustFront(slot: k, start: start, length: length, peak: D.Clamp((double)peak, 0.0, 1.0), sideOffset: _rand(k, 4L, seed), halfWidth: 40L + 75L * _rand(k, 5L, seed));
    }

    /// <summary>La ráfaga en [p] al tiempo [time] con fondo [base] (0..1).</summary>
    public static double GustAt(Vector3 p, double time, double @base, long seed = 0)
    {
        double tau = FrontTime(p, time);
        long k = D.Floor((tau / Slot));
        var f = Front(k, @base, seed: seed);
        if (f is null)
        {
            return 0.0;
        }
        return f.At(tau, p.Dot(SideAxis));
    }

    /// <summary>Todo el viento en [p] con el clima [w] de ahí.</summary>
    public static WindSample Sample(WeatherSample w, Vector3 p, double time, long seed = 0)
    {
        double @base = BaseAt(w, p, time, seed: seed);
        return new WindSample(direction: Direction, @base: @base, gust: GustAt(p, time, @base, seed: seed));
    }

    /// <summary>
    /// Los frentes que pueden tocar algo a menos de [radius] u de [p] (para
    /// los shaders), con el fondo [base] de ahí.
    /// </summary>
    public static DartList<GustFront> FrontsNear(Vector3 p, double time, double @base, double radius = 80.0, long seed = 0)
    {
        double tau = FrontTime(p, time);
        double spread = radius / FrontSpeed;
        long from = D.Floor(((tau - spread) / Slot));
        long to = D.Floor(((tau + spread) / Slot));
        return D.Build(new DartList<GustFront>(), l1_ =>
        {
            for (long k = from; k <= to; k++)
            {
                if (Front(k, @base, seed: seed) is { } t2_) l1_.Add(t2_);
            }
        });
    }

    /// <summary>Un número en 0..1 fijo para el tramo [k] y la tirada [i].</summary>
    public static double _rand(long k, long i, long seed)
    {
        long x = (k * 0x9E3779B1L + i * 0x85EBCA77L + seed * 0xC2B2AE3DL + 0x5bd1e995) & 0xffffffffL;
        x ^= D.Shr(x, 16);
        x = (x * 0x7FEB352D) & 0xffffffffL;
        x ^= D.Shr(x, 15);
        x = (x * 0x846CA68BL) & 0xffffffffL;
        x ^= D.Shr(x, 16);
        return (double)x / 0x100000000L;
    }
}
public static partial class WindFieldLib
{

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
