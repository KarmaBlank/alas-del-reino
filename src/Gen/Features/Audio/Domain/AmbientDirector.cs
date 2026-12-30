// Traducido de features/audio/domain/ambient_director.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain;


/// <summary>Lo que el ambiente mira del juego.</summary>
public partial class AmbientContext
{
    /// <summary>Alto del viajero (o su ave) sobre el suelo, en u.</summary>
    public readonly double HeightAboveGround;
    /// <summary>Rapidez (u/s).</summary>
    public readonly double Speed;
    /// <summary>0 noche cerrada, 1 pleno día.</summary>
    public readonly double Daylight;
    /// <summary>En bosque, bosque frío o pantano.</summary>
    public readonly bool Forest;
    /// <summary>Densidad de nube donde está la cámara (0..1).</summary>
    public readonly double Cloud;
    /// <summary>La brisa que pasa (0 calma, 1 cumbre; `Breeze.at`, §9.5).</summary>
    public readonly double Breeze;
    /// <summary>La fuerza del viento del clima en el lugar (0 calma, 1 tormenta).</summary>
    public readonly double WindBase;
    /// <summary>
    /// Cuánto está la cámara bajo el agua (0..1, con su fundido; `water.md`
    /// §6.2).
    /// </summary>
    public readonly double Underwater;
    /// <summary>
    /// Cuánta agua hay cerca (0 nada, 1 rodeado; `audio.md` §9.6): la
    /// fracción de puntos con agua a 2, 5 y 10 u, los cercanos pesan más.
    /// </summary>
    public readonly double Water;
    /// <summary>
    /// Cuánto es mar abierto el agua de al lado (0 lago o río, 1 mar con
    /// marejada; `TerrainSampler.swell`).
    /// </summary>
    public readonly double Sea;

    public AmbientContext(double heightAboveGround = 0.0, double speed = 0.0, double daylight = 1.0, bool forest = false, double cloud = 0.0, double breeze = 0.0, double windBase = 0.0, double underwater = 0.0, double water = 0.0, double sea = 0.0)
    {
        this.HeightAboveGround = heightAboveGround;
        this.Speed = speed;
        this.Daylight = daylight;
        this.Forest = forest;
        this.Cloud = cloud;
        this.Breeze = breeze;
        this.WindBase = windBase;
        this.Underwater = underwater;
        this.Water = water;
        this.Sea = sea;
    }
}

/// <summary>
/// Niveles buscados de las capas (0..1); el isolate los sigue con
/// fundidos (§9.2).
/// </summary>
public partial class AmbientLevels
{
    /// <summary>Volumen del viento.</summary>
    public readonly double Wind;
    /// <summary>Hondura de las ráfagas.</summary>
    public readonly double Gust;
    /// <summary>Volumen del susurro de hojas.</summary>
    public readonly double Leaves;
    /// <summary>Cuánto apaga la nube (0 aire limpio, 1 dentro de una espesa).</summary>
    public readonly double Muffle;
    /// <summary>Volumen del agua que lame la orilla (§9.6).</summary>
    public readonly double Water;
    /// <summary>
    /// Cómo suena esa agua: 0 lago (golpecitos cortos), 1 mar (olas largas
    /// que van y vienen).
    /// </summary>
    public readonly double Surf;

    public AmbientLevels(double wind = 0.0, double gust = 0.0, double leaves = 0.0, double muffle = 0.0, double water = 0.0, double surf = 0.0)
    {
        this.Wind = wind;
        this.Gust = gust;
        this.Leaves = leaves;
        this.Muffle = muffle;
        this.Water = water;
        this.Surf = surf;
    }

    public DartList<double> ToList()
    {
        return DartList<double>.Of(new double[] { Wind, Gust, Leaves, Muffle, Water, Surf });
    }

    public static AmbientLevels FromList(DartList<object> v)
    {
        double at(long i)
        {
            return (i < v.Length && (D.IsNum(v[i]))) ? D.Clamp((double)(D.Num(v[i])), 0.0, 1.0) : 0.0;
        }
        return new AmbientLevels(wind: at(0L), gust: at(1L), leaves: at(2L), muffle: at(3L), water: at(4L), surf: at(5L));
    }

    /// <summary>Ninguna capa cambió más que [eps].</summary>
    public bool Near(AmbientLevels o, double eps = 0.01)
    {
        var a = ToList();
        var b = o.ToList();
        for (long i = 0; i < a.Length; i++)
        {
            if (System.Math.Abs((a[i] - b[i])) > eps)
            {
                return false;
            }
        }
        return true;
    }

    public override string ToString()
    {
        return $"AmbientLevels({ToList().Map((System.Func<double, string>)((double x) => D.ToStringAsFixed(x, 2L))).Join(", ")})";
    }
}

/// <summary>Reglas del ambiente (`audio.md` §9.1).</summary>
public static partial class AmbientDirector
{
    /// <summary>Alto desde el que el viento sopla pleno (u).</summary>
    public const double FullHeight = 120.0;
    /// <summary>Rapidez con la que el viento sopla pleno (u/s).</summary>
    public const double FullSpeed = 30.0;
    /// <summary>Hasta este alto se oyen las hojas (u).</summary>
    public const double LeavesBelow = 20.0;
    /// <summary>El aire que queda en calma: casi nada (§9.5).</summary>
    public const double Calm = 0.04;

    public static double _clamp01(double x)
    {
        return (x < 0L) ? 0.0 : ((x > 1L) ? 1.0 : x);
    }

    public static double _smooth(double a, double b, double x)
    {
        double t = _clamp01((x - a) / (b - a));
        return t * t * (3L - 2L * t);
    }

    public static AmbientLevels Levels(AmbientContext c)
    {
        double h = _clamp01(c.HeightAboveGround / FullHeight);
        double s = _clamp01(c.Speed / FullSpeed);
        double b = _clamp01(c.Breeze);
        double @base = _clamp01(c.WindBase);
        // 1 de día, 0 de noche (con el anochecer suave).
        double day = _smooth(0.1, 0.35, c.Daylight);
        // Bajo el agua, todo apagado como en la nube más espesa (§9.1).
        double under = _clamp01(c.Underwater);
        double muffle = _clamp01((c.Cloud > under) ? c.Cloud : under);
        // En calma, casi silencio; el viento llega con la brisa (más en lo
        // alto) y con la rapidez (al cuadrado: caminar no sopla, volar sí).
        // Con tormenta, un fondo más presente y ráfagas más fuertes, pero
        // siempre sutil.
        double wind = _clamp01(Calm + 0.2 * @base + b * (0.4 + 0.3 * h + 0.2 * @base) + 0.8 * s * s);
        // De noche, más quieto (§9.1); dentro de la nube, algo más bajo.
        wind *= (0.6 + 0.4 * day) * (1L - 0.3 * muffle) * (1L - 0.6 * under);
        double gust = (0.2 + 0.5 * b + 0.2 * @base + 0.3 * ((h > s) ? h : s)) * (0.5 + 0.5 * day);
        double leaves = (c.Forest && under < 1L) ? 0.9 * day * (0.08 + 0.92 * b) * (1L - _clamp01(c.HeightAboveGround / LeavesBelow)) * (1L - under) : 0.0;
        // El agua (§9.6): cerca de la orilla y abajo; se va del todo a 25 u
        // de alto. Con viento del clima, algo más (olas más vivas). Bajo el
        // agua se oye a la mitad (y apagada por [muffle]).
        // Solo cerca (§10.11): con la potencia 1,5, en la orilla misma
        // (≈ 1) igual; a media agua alrededor (0,5), a un tercio.
        double near = D.Pow(_clamp01(c.Water), 1.5);
        double low = 1L - _smooth(4.0, 25.0, c.HeightAboveGround);
        double water = _clamp01(near * low * _smooth(0.3, 0.8, c.Sea) * (1L + 0.3 * @base) * (1L - 0.5 * under));
        return new AmbientLevels(wind: wind, gust: _clamp01(gust), leaves: leaves, muffle: muffle, water: water, surf: _clamp01(c.Sea));
    }
}
