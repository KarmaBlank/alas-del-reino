// Traducido de features/weather/domain/weather_state.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// Un clima forzado (para probar o para un evento): desde [from] hasta
/// [until] (tiempo del mundo) la intensidad es [intensity] en todo el
/// planeta. Entra y sale con un fundido de [WeatherState.fade] segundos.
/// </summary>
public partial class WeatherOverride
{
    public readonly double Intensity;
    public readonly double From;
    public readonly double Until;
    /// <summary>
    /// Temperatura forzada a nivel del mar (−1..1), o null: la de la región.
    /// Con frío, lo que cae es nieve (`clima.md` §10.8).
    /// </summary>
    public readonly double? Temperature;

    public WeatherOverride(double intensity, double from, double until, double? temperature = default)
    {
        this.Intensity = intensity;
        this.From = from;
        this.Until = until;
        this.Temperature = temperature;
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_["intensity"] = Intensity;
            l1_["from"] = From;
            l1_["until"] = Until;
            if (Temperature is not null)
            {
                l1_["temperature"] = Temperature;
            }
        });
    }

    public static WeatherOverride FromJson(object json)
    {
        if (!(D.IsMap(json)))
        {
            return null;
        }
        var i = D.AsMap<object, object>(json)["intensity"];
        var f = D.AsMap<object, object>(json)["from"];
        var u = D.AsMap<object, object>(json)["until"];
        if ((!(D.IsNum(i))) || (!(D.IsNum(f))) || (!(D.IsNum(u))))
        {
            return null;
        }
        var c = D.AsMap<object, object>(json)["temperature"];
        return new WeatherOverride(intensity: D.Num(i), from: D.Num(f), until: D.Num(u), temperature: (D.IsNum(c)) ? (double?)(D.Num(c)) : (double?)(null));
    }
}

/// <summary>
/// Todo el estado del clima que hay que compartir en coop (`coop.md`):
/// la semilla (la misma del planeta) y, si hay, el clima forzado. El resto
/// sale de la semilla y del reloj del mundo, que ya viajan.
/// </summary>
public partial class WeatherState
{
    /// <summary>Segundos del fundido al entrar o salir de un clima forzado.</summary>
    public const double Fade = 20.0;
    /// <summary>Intensidades con nombre (para `WL_CLIMA` y las pruebas).</summary>
    public static readonly DartMap<string, double> Named = new DartMap<string, double>
    {
        { "despejado", 0.0 },
        { "nublado", 0.35 },
        { "lluvia", 0.6 },
        { "tormenta", 0.95 },
    };
    /// <summary>
    /// Climas con frío (`WL_CLIMA`, `clima.md` §10.8): intensidad con
    /// [coldTemperature], así nieva hasta en la playa.
    /// </summary>
    public static readonly DartMap<string, double> Snowy = new DartMap<string, double> { { "nevada", 0.62 }, { "ventisca", 0.95 } };
    public const double ColdTemperature = -0.5;
    public readonly long Seed;
    public WeatherOverride Override;

    public WeatherState(long seed, WeatherOverride @override = null)
    {
        this.Seed = seed;
        this.Override = @override;
    }

    /// <summary>
    /// Fuerza [intensity] desde [now] durante [seconds] (con [temperature],
    /// también el frío).
    /// </summary>
    public void Force(double intensity, double now, double seconds = 1000000000.0, double? temperature = default)
    {
        Override = new WeatherOverride(intensity: intensity, from: now, until: now + seconds, temperature: temperature);
    }

    /// <summary>El clima en [p] al tiempo [t], con el forzado mezclado encima.</summary>
    public WeatherSample Sample(WeatherField @field, Vector3 p, double t, double altitude = 0.0)
    {
        var @base = @field.Sample(p, t, altitude: altitude);
        var o = Override;
        if (o is null)
        {
            return @base;
        }
        double w = _weight(o, t);
        if (w <= 0L)
        {
            return @base;
        }
        (double Humidity, double Temperature) c = @field.Region.ClimateAt(p);
        double temp = o.Temperature ?? c.Temperature;
        // El mojado del forzado también se acumula: lo que llovió forzado
        // moja el suelo igual.
        double wet = @base.Wetness;
        double r = WeatherField.RainOf(o.Intensity);
        if (r > 0L)
        {
            double since = D.Clamp((double)(t - o.From), 0.0, DartDouble.Infinity);
            double after = D.Clamp((double)(t - o.Until), 0.0, DartDouble.Infinity);
            // Se moja en ~1 min de lluvia y se seca con el tiempo de siempre.
            double soaked = r * D.Clamp((double)(since / 60L), 0.0, 1.0);
            wet = System.Math.Max(wet, soaked * _decay(after));
        }
        // La nieve forzada se junta igual: cubre en [WeatherField.snowBuild]
        // de nevada plena y se derrite con el tiempo de siempre.
        double snow = @base.SnowCover;
        if (r > 0L)
        {
            double since = D.Clamp((double)(t - o.From), 0.0, DartDouble.Infinity);
            double after = D.Clamp((double)(t - o.Until), 0.0, DartDouble.Infinity);
            double fell = (r * (since - after)) / WeatherField.SnowBuild;
            double melt = (after <= 0L) ? 1.0 : System.Math.Exp((-after) / WeatherField.MeltTime);
            snow = System.Math.Max(snow, D.Clamp((double)fell, 0.0, 1.0) * melt);
        }
        var forced = WeatherField.FromIntensity(o.Intensity, temperature: temp - altitude * WeatherField.Lapse, wetness: wet, snowCover: snow, snowLine: WeatherField.SnowLineFor(temp));
        return @base.Lerp(forced, w);
    }

    /// <summary>
    /// Solo la intensidad (0..1) en [p] al tiempo [t], con el forzado
    /// encima: lo barato, para los rayos.
    /// </summary>
    public double IntensityAt(WeatherField @field, Vector3 p, double t)
    {
        double @base = @field.IntensityAt(p, t, humidity: @field.Region.ClimateAt(p).Humidity);
        var o = Override;
        if (o is null)
        {
            return @base;
        }
        double w = _weight(o, t);
        return @base + (o.Intensity - @base) * w;
    }

    public static double _decay(double age)
    {
        return (age <= 0L) ? 1.0 : System.Math.Exp((-age) / WeatherField.DryTime);
    }

    public static double _weight(WeatherOverride o, double t)
    {
        if (t < o.From || t > o.Until + Fade)
        {
            return 0.0;
        }
        double enter = D.Clamp((double)((t - o.From) / Fade), 0.0, 1.0);
        double leave = 1L - D.Clamp((double)((t - o.Until) / Fade), 0.0, 1.0);
        return System.Math.Min(enter, leave);
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l2_ =>
        {
            l2_["seed"] = Seed;
            if (Override is not null)
            {
                l2_["override"] = Override.ToJson();
            }
        });
    }

    public static WeatherState FromJson(DartMap<string, object> json)
    {
        return new WeatherState(seed: ((D.NumOrNull(json["seed"])) is { } t3_ ? D.ToInt(t3_) : default(long?)) ?? 0, @override: WeatherOverride.FromJson(json["override"]));
    }
}
