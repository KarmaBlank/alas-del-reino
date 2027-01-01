// Traducido de features/weather/domain/wind_waves.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// Las olas de la brisa (`clima.md` §11.7, TABLERO 17): bandas que corren
/// por el prado a favor del viento, siempre (también en calma, más
/// suaves), y que mecen el pasto y las copas al pasar. Las ráfagas de
/// [WindField] van encima.
///
/// En el planeta, el rumbo del viento proyectado en el suelo cambia de un
/// lugar a otro, y a 12 500 u del centro la GPU no tiene precisión para
/// `dot(posición, rumbo)`. Así que las olas se miden **relativas a la
/// cámara**, sobre el rumbo del suelo de ahí ([axis]), y la fase de la
/// cámara se acumula aquí en doble precisión a medida que se mueve
/// ([advance]). Al moverse, la ola de un punto fijo no salta (prueba
/// `wind_waves_test.dart`).
///
/// El shader (`grass_tiles.fmat` y `scenery.fmat`, `BreezeWave`) hace la
/// misma cuenta que [at].
/// </summary>
public partial class WindWaves
{
    /// <summary>A cuánto corren las manchas (u/s).</summary>
    public const double Speed = 9.0;
    /// <summary>Lo que mide un casillero a favor del viento y de costado (u).</summary>
    public const double Long = 18.0, Wide = 46.0;
    /// <summary>Cada cuántos casilleros se repite el dibujo.</summary>
    public const double Period = 64.0;
    /// <summary>El rumbo del viento en el suelo de la cámara (unitario).</summary>
    public readonly Vector3 Axis = Vector3.Create(1.0, 0.0, 0.0);
    /// <summary>El costado (unitario, en el suelo).</summary>
    public readonly Vector3 Side = Vector3.Create(0.0, 0.0, 1.0);
    /// <summary>El casillero de la cámara: a favor del viento y de costado.</summary>
    public double Along = 0.0, Across = 0.0;
    // Lo andado a favor del viento y de costado (doble precisión).
    public double _along = 0.0;
    // Lo andado a favor del viento y de costado (doble precisión).
    public double _across = 0.0;
    public Vector3 _last;

    /// <summary>
    /// Avanza a la cámara [camera] al tiempo [time] con el rumbo del mundo
    /// [wind] (el de las nubes).
    /// </summary>
    public void Advance(Vector3 camera, double time, Vector3 wind)
    {
        var up = camera.Normalized();
        var w = wind - (up * wind.Dot(up));
        if (w.Length2 > 1e-10)
        {
            w.Normalize();
            Axis.SetFrom(w);
            Side.SetFrom(D.Also(up.Cross(w), o1_ => { o1_.Normalize(); }));
        }
        var last = _last;
        if (last is not null)
        {
            var d = camera - last;
            // Un salto grande (teletransporte): empezar de nuevo no se nota.
            if (d.Length < 500L)
            {
                _along += d.Dot(Axis);
                _across += d.Dot(Side);
            }
        }
        _last = camera.Clone();
        Along = _wrap((_along - Speed * time) / Long);
        Across = _wrap(_across / Wide);
    }

    /// <summary>La mancha (0..1) en [rel], la posición relativa a la cámara.</summary>
    public double At(Vector3 rel)
    {
        return ValueAt(rel.Dot(Axis), rel.Dot(Side), Along, Across);
    }

    /// <summary>
    /// La misma cuenta que `WindPatch` de `viento.gdshaderinc`: [along] y
    /// [across] en u desde la cámara, que está en el casillero ([x], [y]).
    /// </summary>
    public static double ValueAt(double along, double across, double x, double y)
    {
        double q = across / Wide + y;
        double p = along / Long + x + 0.35 * System.Math.Sin(q * System.Math.PI);
        // Pocas y anchas, sin compás: entre una y otra el prado descansa.
        double n = 0.7 * _noise(p, q, Period) + 0.3 * _noise(p * 2L, q * 2L, Period * 2L);
        // Adentro, hebras finas: de cerca también se ve correr.
        return _smooth(0.50, 0.70, n) * (0.8 + 0.2 * _noise(p * 8L, q * 8L, Period * 8L));
    }

    public static double _noise(double x, double y, double period)
    {
        double i = System.Math.Floor(x), j = System.Math.Floor(y), f = x - i, g = y - j;
        f = f * f * (3L - 2L * f);
        g = g * g * (3L - 2L * g);
        double low = _speck(i, j, period) * (1L - f) + _speck(i + 1L, j, period) * f;
        double high = _speck(i, j + 1L, period) * (1L - f) + _speck(i + 1L, j + 1L, period) * f;
        return low * (1L - g) + high * g;
    }

    public static double _speck(double i, double j, double period)
    {
        static double Part(double a) => a - System.Math.Floor(a);
        i = D.Mod(i, period);
        j = D.Mod(j, period);
        double a = Part(i * 0.1031), b = Part(j * 0.1030), c = Part(i * 0.0973);
        double k = a * (b + 33.33) + b * (c + 33.33) + c * (a + 33.33);
        return Part((a + k + b + k) * (c + k));
    }

    /// <summary>
    /// Cuánto se nota la ola con el viento de fondo [base] (0..1): en calma
    /// también corre, más suave.
    /// </summary>
    public static double Amplitude(double @base)
    {
        return 0.7 + 0.3 * _smooth(0.0, 0.6, @base);
    }

    public static double _wrap(double a)
    {
        return D.Mod(a, Period);
    }

    public static double _smooth(double a, double b, double x)
    {
        double t = D.Clamp((double)((x - a) / (b - a)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
