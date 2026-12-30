// Traducido de features/weather/domain/weather_field.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>La etapa del clima de una celda (`clima.md` §2).</summary>
public sealed partial class WeatherStage : DartEnum
{
    public static readonly WeatherStage Clear = new("clear", 0);
    public static readonly WeatherStage Cloudy = new("cloudy", 1);
    public static readonly WeatherStage Rain = new("rain", 2);
    public static readonly WeatherStage Storm = new("storm", 3);

    public static readonly DartList<WeatherStage> Values = DartList<WeatherStage>.Unmodifiable(new WeatherStage[] { Clear, Cloudy, Rain, Storm });

    private WeatherStage(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Humedad y temperatura de una región (lo que el planeta le dice al
/// clima). Dart puro: el planeta lo implementa con un adaptador
/// (`weather/data/planet_weather_region.dart`), igual que `FlightWorld`.
/// </summary>
public interface WeatherRegion
{

    /// <summary>
    /// Humedad del lugar de 0 (desierto) a 1 (mar, selva) y temperatura de
    /// −1 (helado) a 1 (tórrido), en [p] (coordenadas del mundo).
    /// </summary>
    (double Humidity, double Temperature) ClimateAt(Vector3 p);
}

/// <summary>Región pareja (para pruebas y para el mar sin planeta).</summary>
public partial class UniformWeatherRegion : WeatherRegion
{
    public readonly double Humidity;
    public readonly double Temperature;

    public UniformWeatherRegion(double humidity = 0.6, double temperature = 0.4)
    {
        this.Humidity = humidity;
        this.Temperature = temperature;
    }

    public (double Humidity, double Temperature) ClimateAt(Vector3 p)
    {
        return (Humidity: Humidity, Temperature: Temperature);
    }
}

/// <summary>
/// El clima en un lugar y un momento: todos los parámetros que mueve
/// (`clima.md` §2), de 0 a 1.
/// </summary>
public partial class WeatherSample
{
    /// <summary>Despejado (el cielo de siempre, sin nada).</summary>
    public static readonly WeatherSample Clear = new WeatherSample(intensity: 0.0, cloudCover: WeatherField.ClearCover, cloudLower: 0.0, rain: 0.0, snow: 0.0, storm: 0.0, wind: 0.0, waves: 0.0, gloom: 0.0, wetness: 0.0);
    /// <summary>Qué tan cargada está la celda: 0 despejado … 1 tormenta plena.</summary>
    public readonly double Intensity;
    /// <summary>Cobertura de nubes (lo que va en `CloudField.coverage`).</summary>
    public readonly double CloudCover;
    /// <summary>Cuánto baja la base de las nubes (0 la de siempre, 1 la más baja).</summary>
    public readonly double CloudLower;
    /// <summary>
    /// Lluvia y nieve que caen (0..1). Nunca las dos a la vez enteras: lo
    /// decide el frío.
    /// </summary>
    public readonly double Rain;
    /// <summary>
    /// Lluvia y nieve que caen (0..1). Nunca las dos a la vez enteras: lo
    /// decide el frío.
    /// </summary>
    public readonly double Snow;
    /// <summary>Tormenta: rayos, ráfagas, nubes oscuras.</summary>
    public readonly double Storm;
    /// <summary>Viento extra (0 el de siempre, 1 ráfagas de tormenta).</summary>
    public readonly double Wind;
    /// <summary>Oleaje extra del mar (0 calma de hoy, 1 olas de tormenta).</summary>
    public readonly double Waves;
    /// <summary>Luz más gris (0 sol limpio, 1 cielo de tormenta).</summary>
    public readonly double Gloom;
    /// <summary>Suelo mojado y charcos: sube al llover y baja despacio al parar.</summary>
    public readonly double Wetness;
    /// <summary>
    /// Nieve fresca en el suelo (`clima.md` §10.8), 0..1: sube mientras
    /// cae algo del cielo y se derrite despacio al parar. Solo se ve donde
    /// hace frío, por encima de [snowLine].
    /// </summary>
    public readonly double SnowCover;
    /// <summary>
    /// Desde qué altura sobre el mar (u) lo que cae es nieve, con la
    /// temperatura de esta región (enfría 0,013/3 por unidad de altura).
    /// </summary>
    public readonly double SnowLine;

    public WeatherSample(double intensity, double cloudCover, double cloudLower, double rain, double snow, double storm, double wind, double waves, double gloom, double wetness, double snowCover = 0.0, double snowLine = 100000.0)
    {
        this.Intensity = intensity;
        this.CloudCover = cloudCover;
        this.CloudLower = cloudLower;
        this.Rain = rain;
        this.Snow = snow;
        this.Storm = storm;
        this.Wind = wind;
        this.Waves = waves;
        this.Gloom = gloom;
        this.Wetness = wetness;
        this.SnowCover = snowCover;
        this.SnowLine = snowLine;
    }

    /// <summary>Lo que cae del cielo, sea agua o nieve.</summary>
    public double Precipitation
    {
        get => System.Math.Max(Rain, Snow);
    }

    public WeatherStage Stage
    {
        get => WeatherField.StageOf(Intensity);
    }

    /// <summary>Mezcla con [o] (0 = este, 1 = [o]).</summary>
    public WeatherSample Lerp(WeatherSample o, double t)
    {
        double m(double a, double b)
        {
            return a + (b - a) * t;
        }
        return new WeatherSample(intensity: m(Intensity, o.Intensity), cloudCover: m(CloudCover, o.CloudCover), cloudLower: m(CloudLower, o.CloudLower), rain: m(Rain, o.Rain), snow: m(Snow, o.Snow), storm: m(Storm, o.Storm), wind: m(Wind, o.Wind), waves: m(Waves, o.Waves), gloom: m(Gloom, o.Gloom), wetness: m(Wetness, o.Wetness), snowCover: m(SnowCover, o.SnowCover), snowLine: m(SnowLine, o.SnowLine));
    }

    public override string ToString()
    {
        return ($"WeatherSample({Stage.EnumName} i={D.ToStringAsFixed(Intensity, 2L)} " + $"nubes={D.ToStringAsFixed(CloudCover, 2L)} lluvia={D.ToStringAsFixed(Rain, 2L)} " + $"tormenta={D.ToStringAsFixed(Storm, 2L)} mojado={D.ToStringAsFixed(Wetness, 2L)})");
    }
}

/// <summary>
/// El clima del planeta (`clima.md` §2): una función pura de
/// **(semilla, tiempo, lugar)**. En coop todos ven el mismo cielo sin mandar
/// nada por la red (solo la semilla y el reloj, que ya se comparten).
///
/// El mundo se parte en **celdas** de [cellSize] (~2 km) que el viento
/// arrastra. Cada celda vive ciclos de [minPeriod]–[maxPeriod] segundos:
/// despejado → nublado → lluvia → tormenta → despejado. Cuánto llega a
/// cargarse en cada ciclo lo deciden el azar de la semilla y la humedad de
/// la región (el mar y la selva llegan a tormenta, el desierto apenas se
/// nubla). Entre celdas se interpola: no hay bordes.
/// </summary>
public partial class WeatherField
{
    /// <summary>
    /// La cobertura de nubes con cielo despejado: la de siempre
    /// (`clouds.md`), así un día limpio se ve como hasta ahora.
    /// </summary>
    public const double ClearCover = 0.45;
    /// <summary>Cobertura en plena tormenta.</summary>
    public const double StormCover = 0.86;
    /// <summary>Umbrales de [intensity] entre etapas.</summary>
    public const double CloudyFrom = 0.2;
    /// <summary>Umbrales de [intensity] entre etapas.</summary>
    public const double RainFrom = 0.45;
    /// <summary>Umbrales de [intensity] entre etapas.</summary>
    public const double StormFrom = 0.72;
    /// <summary>
    /// Cuánto tarda el suelo en secarse (s): a esta edad la lluvia ya solo
    /// deja un tercio del mojado.
    /// </summary>
    public const double DryTime = 480.0;
    /// <summary>
    /// Muestras hacia atrás para el mojado y su separación (s). Cubren
    /// ~3 [dryTime]: lo que llovió antes ya no se nota.
    /// </summary>
    public const long _wetSamples = 16;
    public const double _wetStep = 90.0;
    /// <summary>
    /// Nieve (§10.8): minutos de nevada plena para cubrir del todo
    /// ([snowBuild], s) y cuánto tarda en derretirse ([meltTime], s: a esa
    /// edad queda un tercio). Se mira [_snowSamples] muestras hacia atrás
    /// (45 min, ~3 [meltTime]).
    /// </summary>
    public const double SnowBuild = 240.0;
    public const double MeltTime = 900.0;
    public const long _snowSamples = 30;
    /// <summary>Cuánto enfría cada unidad de altura sobre el mar.</summary>
    public const double Lapse = 0.004333333333333333;
    /// <summary>
    /// Temperatura bajo la cual lo que cae es nieve (la mitad de la
    /// transición de [fromIntensity]).
    /// </summary>
    public const double SnowTemperature = -0.05;
    /// <summary>[WeatherSample.snowLine] donde nunca nieva.</summary>
    public const double NoSnowLine = 100000.0;
    public readonly long Seed;
    public readonly WeatherRegion Region;
    /// <summary>Lado de una celda de clima, en unidades del mundo.</summary>
    public readonly double CellSize;
    /// <summary>Cuánto dura el ciclo completo de una celda (cada celda el suyo).</summary>
    public readonly double MinPeriod;
    /// <summary>Cuánto dura el ciclo completo de una celda (cada celda el suyo).</summary>
    public readonly double MaxPeriod;
    /// <summary>
    /// Cuánto arrastra el viento las celdas (u/s): el mismo rumbo que las
    /// nubes, algo más lento (la humedad es una masa de aire grande).
    /// </summary>
    public readonly Vector3 Drift;

    public WeatherField(long seed, WeatherRegion region = null, double cellSize = 2000.0, double minPeriod = 1320.0, double maxPeriod = 2400.0, Vector3 drift = null)
    {
        region ??= new UniformWeatherRegion();
        this.Seed = seed;
        this.Region = region;
        this.CellSize = cellSize;
        this.MinPeriod = minPeriod;
        this.MaxPeriod = maxPeriod;
        this.Drift = drift ?? (CloudField.Wind * 0.6);
    }

    /// <summary>
    /// Altura sobre el mar (u) desde la que nieva con temperatura [t] a
    /// nivel del mar.
    /// </summary>
    public static double SnowLineFor(double t)
    {
        return System.Math.Max(0.0, (t - SnowTemperature) / Lapse);
    }

    /// <summary>
    /// Nieve fresca (0..1) con lo que cayó: cada muestra suma lo que cayó en
    /// su tramo y se derrite con la edad.
    /// </summary>
    public static double SnowFrom(System.Func<double, double> fallAt)
    {
        double cover = 0.0;
        for (long k = 0; k < _snowSamples; k++)
        {
            double age = k * _wetStep;
            double f = fallAt(age);
            if (f <= 0L)
            {
                continue;
            }
            cover += f * (_wetStep / SnowBuild) * System.Math.Exp((-age) / MeltTime);
        }
        return D.Clamp((double)cover, 0.0, 1.0);
    }

    public static WeatherStage StageOf(double intensity)
    {
        return (intensity >= StormFrom) ? WeatherStage.Storm : (intensity >= RainFrom) ? WeatherStage.Rain : (intensity >= CloudyFrom) ? WeatherStage.Cloudy : WeatherStage.Clear;
    }

    /// <summary>
    /// El clima en [p] (coordenadas del mundo) al tiempo [t] del mundo.
    /// [altitude] (u sobre el mar) enfría: en la montaña alta, nieve.
    /// </summary>
    public WeatherSample Sample(Vector3 p, double t, double altitude = 0.0)
    {
        (double Humidity, double Temperature) c = Region.ClimateAt(p);
        double i = IntensityAt(p, t, humidity: c.Humidity);
        // Lo que cayó en cada tramo hacia atrás (lo usan el mojado y la nieve).
        var falls = DartList<double>.Filled(_snowSamples, 0.0);
        for (long k = 0; k < _snowSamples; k++)
        {
            double past = (k == 0) ? i : IntensityAt(p, t - k * _wetStep, humidity: c.Humidity);
            falls[k] = RainOf(past);
        }
        double wet = 0.0;
        for (long k = 0; k <= _wetSamples; k++)
        {
            double r = falls[k];
            if (r <= 0L)
            {
                continue;
            }
            wet = System.Math.Max(wet, r * System.Math.Exp(((-k) * _wetStep) / DryTime));
        }
        return FromIntensity(i, temperature: c.Temperature - altitude * Lapse, wetness: wet, snowCover: SnowFrom((double age) => falls[D.Round((age / _wetStep))]), snowLine: SnowLineFor(c.Temperature));
    }

    /// <summary>
    /// Los parámetros (§2) para una [intensity] dada. [temperature] &lt; 0
    /// convierte la lluvia en nieve.
    /// </summary>
    public static WeatherSample FromIntensity(double intensity, double temperature = 0.4, double wetness = 0.0, double snowCover = 0.0, double snowLine = 100000.0)
    {
        double i = D.Clamp((double)intensity, 0.0, 1.0);
        double fall = RainOf(i);
        double cold = _smooth(0.05, -0.15, temperature);
        double storm = _smooth(StormFrom - 0.02, 0.9, i);
        return new WeatherSample(intensity: i, cloudCover: ClearCover + (StormCover - ClearCover) * _smooth(CloudyFrom * 0.5, 0.9, i), cloudLower: _smooth(RainFrom - 0.1, 1.0, i), rain: fall * (1L - cold), snow: fall * cold, storm: storm, wind: _smooth(CloudyFrom, 1.0, i), waves: _smooth(CloudyFrom + 0.1, 1.0, i), gloom: _smooth(CloudyFrom * 0.8, 0.88, i), wetness: D.Clamp((double)wetness, 0.0, 1.0), snowCover: D.Clamp((double)snowCover, 0.0, 1.0), snowLine: snowLine);
    }

    /// <summary>
    /// Cuánta lluvia hay con esa intensidad: empieza al pasar a lluvia y es
    /// plena en tormenta.
    /// </summary>
    public static double RainOf(double intensity)
    {
        return _smooth(RainFrom - 0.03, StormFrom + 0.05, intensity);
    }

    /// <summary>
    /// Qué tan cargado está el aire en [p] al tiempo [t] (0..1), con la
    /// humedad de la región [humidity]. Interpola las 8 esquinas de la celda
    /// (arrastrada por el viento): sin bordes entre celdas.
    /// </summary>
    public double IntensityAt(Vector3 p, double t, double humidity = 0.6)
    {
        var q = (p - (Drift * t)) / CellSize;
        double ix = System.Math.Floor((double)q.X);
        double iy = System.Math.Floor((double)q.Y);
        double iz = System.Math.Floor((double)q.Z);
        double fx = q.X - ix;
        double fy = q.Y - iy;
        double fz = q.Z - iz;
        fx = fx * fx * (3L - 2L * fx);
        fy = fy * fy * (3L - 2L * fy);
        fz = fz * fz * (3L - 2L * fz);
        double c(long a, long b, long d)
        {
            return CellCharge(D.ToInt(ix) + a, D.ToInt(iy) + b, D.ToInt(iz) + d, t);
        }
        double x00 = _mix(c(0L, 0L, 0L), c(1L, 0L, 0L), fx);
        double x10 = _mix(c(0L, 1L, 0L), c(1L, 1L, 0L), fx);
        double x01 = _mix(c(0L, 0L, 1L), c(1L, 0L, 1L), fx);
        double x11 = _mix(c(0L, 1L, 1L), c(1L, 1L, 1L), fx);
        double charge = _mix(_mix(x00, x10, fy), _mix(x01, x11, fy), fz);
        // La humedad de la región sube o baja el techo: el desierto (0) no
        // pasa de nublado; el mar y la selva (≥ 0,8) llegan a tormenta.
        double ceiling = 0.22 + 0.78 * D.Clamp((double)humidity, 0.0, 1.0);
        // La interpolación entre esquinas aplana las jorobas: se devuelve el
        // contraste para que haya tormentas de verdad.
        return D.Clamp((double)(charge * ceiling * 1.45), 0.0, 1.0);
    }

    /// <summary>
    /// La carga de la celda (x, y, z) al tiempo [t], antes de la humedad de
    /// la región: una joroba por ciclo (sube, llega a su máximo, baja) con
    /// la mitad del ciclo despejado.
    /// </summary>
    public double CellCharge(long x, long y, long z, double t)
    {
        double h0 = _hash(x, y, z, Seed);
        double period = MinPeriod + (MaxPeriod - MinPeriod) * h0;
        double u = (t / period) + _hash(x, y, z, Seed + 7919);
        double n = System.Math.Floor((double)u);
        double phase = u - n;
        // Cuánto se carga en este ciclo: unos solo nublan, otros llueven y
        // algunos llegan a tormenta.
        double peak = 0.35 + 0.75 * _hash(x, y, z, Seed * 31 + D.ToInt(n));
        return D.Clamp((double)peak, 0.0, 1.0) * Hump(phase);
    }

    /// <summary>
    /// La forma de un ciclo (fase 0..1): despejado hasta 0,4, sube hasta
    /// el máximo a 0,7 y baja hasta despejar a 0,95. Cada etapa dura
    /// minutos y los cambios son suaves.
    /// </summary>
    public static double Hump(double phase)
    {
        if (phase < 0.4 || phase > 0.95)
        {
            return 0.0;
        }
        if (phase < 0.7)
        {
            return _smooth(0.4, 0.7, phase);
        }
        return 1L - _smooth(0.7, 0.95, phase);
    }

    /// <summary>Hash entero → [0, 1), igual en cualquier máquina.</summary>
    public static double _hash(long x, long y, long z, long s)
    {
        long h = (x * 374761393 + y * 668265263 + z * 2147483647 + s * 1274126177) & 0xffffffffL;
        h = ((h ^ (D.Shr(h, 13))) * 1274126177) & 0xffffffffL;
        h = (h ^ (D.Shr(h, 16))) & 0xffffffffL;
        return h / 4294967296.0;
    }

    public static double _mix(double a, double b, double t)
    {
        return a + (b - a) * t;
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
