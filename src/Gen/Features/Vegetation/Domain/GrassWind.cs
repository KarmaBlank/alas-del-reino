// Traducido de features/vegetation/domain/grass_wind.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Domain;


/// <summary>
/// La mecida del pasto (`assets/materials/grass_tiles.fmat`, «Viento»)
/// en Dart, para que lo que se recoge (matas de pasto alto) se mezca con
/// el prado: mismas ondas, mismo viento y mismo reloj. Da el corrimiento
/// de la punta de una brizna en [wp] (u); la base no se mueve.
/// Dart puro y sin reservar.
/// </summary>
public static partial class GrassWind
{
    [System.ThreadStatic] static Vector3 _wOwn; [System.ThreadStatic] static bool _wHas;
    public static Vector3 _w
    {
        get { if (!_wHas) { _wOwn = new Vector3(default(Vector3.CtorZero)); _wHas = true; } return _wOwn; }
        set { _wOwn = value; _wHas = true; }
    }
    [System.ThreadStatic] static Vector3 _sideOwn; [System.ThreadStatic] static bool _sideHas;
    public static Vector3 _side
    {
        get { if (!_sideHas) { _sideOwn = new Vector3(default(Vector3.CtorZero)); _sideHas = true; } return _sideOwn; }
        set { _sideOwn = value; _sideHas = true; }
    }
    public static readonly Vector3 _k = Vector3.Create(0.11, 0.09, 0.13);
    public static readonly Vector3 _k2 = Vector3.Create(0.05, 0.04, 0.06);
    public static readonly Vector3 _k3 = Vector3.Create(13.1, 11.7, 9.3);
    public static readonly Vector3 _tiny = Vector3.All(1e-5);

    /// <summary>
    /// Escribe en [out] el corrimiento de la punta. [up]: arriba del suelo
    /// (unitario); [wind]: el del cielo (`CloudField.wind`); [time]: el del
    /// pasto (`WorldGame.worldTime`); [breeze] 0,8 a ras del suelo (como el
    /// shader) y más alto, más.
    /// </summary>
    public static void TipOffset(Vector3 wp, Vector3 up, Vector3 wind, double time, Vector3 @out, double breeze = 0.8)
    {
        var o1_ = _w;
        o1_.SetFrom(wind);
        o1_.AddScaled(up, -wind.Dot(up));
        o1_.Add(_tiny);
        _w.Normalize();
        double along = wp.Dot(_w);
        double wave = 0.5 + 0.5 * System.Math.Sin(along * 0.35 - time * 1.4 + System.Math.Sin(wp.Dot(_k)) * 1.2);
        double swell = 0.5 + 0.5 * System.Math.Sin(along * 0.07 + wp.Dot(_k2) - time * 0.45);
        double gust = wave * (0.55 + 0.45 * swell);
        double flutter = System.Math.Sin(time * 5.0 + wp.Dot(_k3));
        up.CrossInto(_w, _side);
        _side.Normalize();
        var o2_ = @out;
        o2_.SetFrom(_w);
        o2_.Scale(0.018 + 0.03 * gust);
        o2_.AddScaled(_side, 0.006 * flutter);
        o2_.Scale(breeze);
    }
}
