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
    /// <summary>
    /// Número de onda (rad/u) y pulsación (rad/s) de la ola principal: cada
    /// ~21 u, corre a 5 u/s.
    /// </summary>
    public const double K1 = 0.3;
    /// <summary>
    /// Número de onda (rad/u) y pulsación (rad/s) de la ola principal: cada
    /// ~21 u, corre a 5 u/s.
    /// </summary>
    public const double W1 = 1.5;
    /// <summary>La marejada que la hace subir y bajar (cada ~110 u, más lenta).</summary>
    public const double K2 = 0.057;
    /// <summary>La marejada que la hace subir y bajar (cada ~110 u, más lenta).</summary>
    public const double W2 = 0.45;
    /// <summary>De costado: la ola no es una raya recta de lado a lado (cada ~80 u).</summary>
    public const double K3 = 0.078;
    /// <summary>El rumbo del viento en el suelo de la cámara (unitario).</summary>
    public readonly Vector3 Axis = Vector3.Create(1.0, 0.0, 0.0);
    /// <summary>El costado (unitario, en el suelo).</summary>
    public readonly Vector3 Side = Vector3.Create(0.0, 0.0, 1.0);
    /// <summary>Fases en la cámara (rad, ya en 0..2π): principal, marejada, costado.</summary>
    public double Phase1 = 0.0;
    /// <summary>Fases en la cámara (rad, ya en 0..2π): principal, marejada, costado.</summary>
    public double Phase2 = 0.0;
    /// <summary>Fases en la cámara (rad, ya en 0..2π): principal, marejada, costado.</summary>
    public double Phase3 = 0.0;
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
        Phase1 = _wrap(K1 * _along - W1 * time);
        Phase2 = _wrap(K2 * _along - W2 * time);
        Phase3 = _wrap(K3 * _across);
    }

    /// <summary>La ola (0..1) en [rel], la posición relativa a la cámara.</summary>
    public double At(Vector3 rel)
    {
        return ValueAt(rel.Dot(Axis), rel.Dot(Side), Phase1, Phase2, Phase3);
    }

    /// <summary>
    /// La misma cuenta que `BreezeWave` del shader: [along] y [across] en u
    /// desde la cámara.
    /// </summary>
    public static double ValueAt(double along, double across, double p1, double p2, double p3)
    {
        double bend = System.Math.Sin(K3 * across + p3) * 1.6;
        double band = System.Math.Sin(K1 * along + p1 + bend);
        double crest = _smooth(-0.1, 1.0, band);
        double swell = 0.5 + 0.5 * System.Math.Sin(K2 * along + p2 + 0.5 * bend);
        return crest * crest * (0.35 + 0.65 * swell);
    }

    /// <summary>
    /// Cuánto se nota la ola con el viento de fondo [base] (0..1): en calma
    /// también corre, más suave.
    /// </summary>
    public static double Amplitude(double @base)
    {
        return 0.45 + 0.55 * _smooth(0.0, 0.6, @base);
    }

    public static double _wrap(double a)
    {
        const double tau = 6.283185307179586;
        double r = D.Mod(a, tau);
        return (r < 0L) ? r + tau : r;
    }

    public static double _smooth(double a, double b, double x)
    {
        double t = D.Clamp((double)((x - a) / (b - a)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
