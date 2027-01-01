// Traducido de features/sky/presentation/cloud_renderer.dart.
#nullable disable
namespace Worldloom.Features.Sky.Presentation;


/// <summary>
/// Dibuja la capa de nubes con [CloudPass] (`clouds.md` §3 y §14): el
/// rayo corre a media resolución en un pase de pantalla y se pega sobre la
/// escena respetando la profundidad. Es el único render de nubes: la
/// esfera con `clouds.fmat` (respaldo y F9) se quitó el 2026-12-13
/// (pedido del dueño: «así debería quedar»). Si el pase no carga o falla,
/// no hay nubes y el error queda en `nubes_error.txt` (nunca tumban el
/// juego).
/// </summary>
public partial class CloudRenderer
{
    /// <summary>`--sin-capa-alta`: sin la capa alta de nubes (§12; para comparar).</summary>
    public static bool HighLayer = true;
    /// <summary>Las nubes pintadas (`clouds.md` §16). `WL_NUBES=humo` vuelve a las de §15, para comparar.</summary>
    public static bool Painted = System.Environment.GetEnvironmentVariable("WL_NUBES") != "humo";
    /// <summary>
    /// `--nubes-corte-duro`: la nube se corta contra las montañas como antes,
    /// sin borde suave ni manto en la ladera (§13; para comparar).
    /// </summary>
    public static bool SoftContact = true;
    /// <summary>
    /// `--sin-sol`: sin el disco del sol (`lighting.md`, «Sol de verdad y
    /// estrellas»; para comparar).
    /// </summary>
    public static bool SunDisc = true;
    /// <summary>
    /// `--sin-estrellas`: sin estrellas de noche. En calidad Baja (pasos
    /// de nube ×2) se apagan solas.
    /// </summary>
    public static bool Stars = true;
    /// <summary>Tamaño del disco del sol (×; 1 = 0,6° al mediodía, 1° al ponerse).</summary>
    public static double SunDiscScale = 1.0;
    /// <summary>Fuerza de los rayos de sol entre nubes (§8.2.8); 0 los apaga.</summary>
    public const double ShaftStrength = 0.6;
    /// <summary>
    /// El titán del cielo más cercano, para su sombra en las nubes
    /// (`colosales.md` §12.4): xyz centro, w medio ancho; null sin titán.
    /// [titanAxis]: xyz adelante, w largo/ancho. Los pone el controlador
    /// de colosos.
    /// </summary>
    public static Vector4 TitanShadow;
    public static Vector4 TitanAxis = Vector4.Create(0.0, 0.0, 1.0, 1.0);
    public bool _visible = true;
    public CloudField _field;
    public readonly CloudPass _pass;
    public readonly SunShaftPass _shafts;
    /// <summary>
    /// Cuánto de [shaftStrength] queda con el clima (1 cielo limpio, casi 0
    /// con nubes de tormenta: no hay sol que se cuele).
    /// </summary>
    public double ShaftScale = 1.0;
    /// <summary>
    /// Cuánto tapa el sol la sombra de un titán donde está la cámara (0 a
    /// 1, `colosales.md` §12.3): los rayos bajan con ella (hasta 90 %). El
    /// disco del sol no: lo tapa la profundidad del cuerpo.
    /// </summary>
    public double TitanShade = 0.0;
    public double _stepScale = 1.0;
    public Vector3 _lastMoon = Vector3.Create(0.0, -1.0, 0.0);

    public struct CtorPrivate { }
    public CloudRenderer(CtorPrivate _, CloudField _field, CloudPass _pass, SunShaftPass _shafts)
    {
        this._field = _field;
        this._pass = _pass;
        this._shafts = _shafts;
    }

    public static async Task<CloudRenderer> Create(CloudField @field)
    {
        if (Painted) global::Worldloom.Features.Sky.Domain.CloudPuffs.Prepare();
        var pass = await CloudPass.Load();
        var shafts = await SunShaftPass.Load();
        var renderer = new CloudRenderer(default(CloudRenderer.CtorPrivate), @field, pass, shafts);
        if (pass is not null)
        {
            renderer._putInfo(0L, renderer._shell);
            renderer._putInfo(1L, Vector4.Create(@field.CoverageScale, @field.ShapeScale, 0.0, 0.0));
            renderer._putInfo3(2L, CloudField.Wind);
            renderer._putInfo3(3L, @field.SeedOffset);
            // misc: x tiempo, y far_fade (alcance del fundido lejano).
            renderer._putInfo(9L, Vector4.Create(0.0, 1200.0, 0.0, 0.0));
            renderer._putHigh();
        }
        return renderer;
    }

    public Vector4 _shell
    {
        get => Vector4.Create(Field.InnerRadius, Field.OuterRadius, Field.SeaRadius, Field.Coverage);
    }

    /// <summary>
    /// El sol y las estrellas (slot 43 de `CloudInfo`): el disco se apaga
    /// con el cielo gris (como los rayos entre nubes).
    /// </summary>
    public void _putSky()
    {
        _putInfo(43L, Vector4.Create(SunDisc ? D.Clamp((double)ShaftScale, 0.0, 1.0) : 0.0, (Stars && _stepScale < 1.9) ? 1.0 : 0.0, SunDiscScale, Painted ? 1.0 : 0.0));
    }

    /// <summary>La capa alta y el contacto con el suelo (slots 41 y 42 de `CloudInfo`).</summary>
    public void _putHigh()
    {
        var high = _field.High;
        _putInfo(41L, Vector4.Create(high.SeaRadius + HighClouds.Bottom, high.SeaRadius + (Painted ? global::Worldloom.Features.Sky.Domain.PaintedClouds.HighTop : HighClouds.Top), HighClouds.BaseLow, HighLayer ? high.Coverage : 0.0));
        _putInfo(42L, Vector4.Create(HighClouds.CoverageScale, HighClouds.ShapeScale, HighClouds.WindScale, SoftContact ? 1.0 : 0.0));
    }

    public void _putInfo(long slot, Vector4 v)
    {
        float[] info = _pass.Info;
        info[slot * 4] = (float)(v.X);
        info[slot * 4 + 1] = (float)(v.Y);
        info[slot * 4 + 2] = (float)(v.Z);
        info[slot * 4 + 3] = (float)(v.W);
    }

    public void _putInfo3(long slot, Vector3 v, double w = 0.0)
    {
        _putInfo(slot, Vector4.Create(v.X, v.Y, v.Z, w));
    }

    /// <summary>Las pone en la escena (el pase, si cargó, y los rayos de sol).</summary>
    public void AddTo(Scene scene)
    {
        var pass = _pass;
        if (pass is not null)
        {
            scene.AddRenderPass(pass);
        }
        // Los rayos de sol, después de las nubes (pasan por sus huecos).
        var shafts = _shafts;
        if (shafts is not null)
        {
            scene.AddRenderPass(shafts);
        }
    }

    /// <summary>Las saca de la escena.</summary>
    public void RemoveFrom(Scene scene)
    {
        var pass = _pass;
        if (pass is not null)
        {
            scene.RemoveRenderPass(pass);
        }
        var shafts = _shafts;
        if (shafts is not null)
        {
            scene.RemoveRenderPass(shafts);
        }
    }

    /// <summary>Si se dibujan (para medir con `WL_SIN=nubes`, bajo el agua no).</summary>
    public bool Visible
    {
        set
        {
            _visible = @value;
            if (_pass is { } t1_) t1_.Enabled = @value;
        }
    }

    /// <summary>
    /// La capa de nubes. El clima (`clima.md` §10.2) la cambia: más
    /// cobertura y la base más baja al cargarse; aquí solo se mueven sus
    /// parámetros, nunca el shader.
    /// </summary>
    public CloudField Field
    {
        get => _field;
        set
        {
            _field = @value;
            if (_pass is not null)
            {
                _putInfo(0L, _shell);
                _putHigh();
            }
        }
    }

    /// <summary>
    /// Calidad (`render_quality.md`): pasos del rayo más largos (1 = los
    /// de siempre). Va en `scales.z`.
    /// </summary>
    /// <summary>
    /// Cada nube usa el clima de su lugar (`clouds.md` §15): el mapa, hasta
    /// dónde llegan la capa y el dibujo, y la luz que ya trae el de aquí.
    /// </summary>
    public void SetWeather(global::Worldloom.Features.Weather.Domain.WeatherMap map, CloudField clear, double lowerBy, double lightHere)
    {
        if (_pass is null) return;
        if (_pass.WeatherVersion != map.Version) (_pass.Weather, _pass.WeatherSize, _pass.WeatherVersion) = (map.Cells, global::Worldloom.Features.Weather.Domain.WeatherMap.Size, map.Version);
        _putInfo3(44L, map.At, global::Worldloom.Features.Weather.Domain.WeatherMap.Half);
        _putInfo3(45L, map.X, map.Blend);
        _putInfo3(46L, map.Y, clear.Bottom);
        _putInfo(47L, Vector4.Create(clear.Top, global::Worldloom.Features.Weather.Domain.CloudWeather.StormTop, lowerBy, lightHere));
        _putInfo(0L, Vector4.Create(clear.SeaRadius + clear.Bottom - lowerBy * global::Worldloom.Features.Weather.Domain.CloudWeather.Lower(map.Seen), clear.SeaRadius + global::Worldloom.Features.Weather.Domain.CloudWeather.Top(clear.Top, map.Seen), clear.SeaRadius, clear.Coverage));
        _pass.Info[9 * 4 + 1] = (float)global::Worldloom.Features.Weather.Domain.CloudWeather.Reach(map.Seen);
    }

    /// <summary>Cuánto viran a violeta las sombras (`SkyRig.CloudDusk`).</summary>
    public double Dusk;

    public double StepScale
    {
        set
        {
            _stepScale = @value;
            var scales = Vector4.Create(Field.CoverageScale, Field.ShapeScale, @value, 0.0);
            if (_pass is not null)
            {
                _putInfo(1L, scales);
            }
        }
    }

    /// <summary>
    /// Pone la esfera en la cámara y pasa al shader el tiempo, el sol, los
    /// colores del cielo y el rastro del viajero.
    /// </summary>
    public void Update(Vector3 camera, double time, Vector3 sunDirection, Vector3 sunColor, Vector3 skyTop, Vector3 skyBottom, DartList<(Vector4 A, Vector4 B, double Size)> wakes, Vector3 moonDirection = null, double moonGlow = 0.0)
    {
        // Estelas (`clouds.md` §4.1): los tubos vacíos con grosor 0.
        var zero = new Vector4(default(Vector4.CtorZero));
        var sizes = DartList<double>.Filled(CloudWakes.MaxSegments, 0.0);
        for (long i = 0; i < CloudWakes.MaxSegments; i++)
        {
            (Vector4 A, Vector4 B, double Size)? s = (i < wakes.Length) ? ((Vector4 A, Vector4 B, double Size)?)(wakes[i]) : ((Vector4 A, Vector4 B, double Size)?)(null);
            sizes[i] = (s is { } t2_ ? t2_.Size : default(double?)) ?? 0.0;
        }
        // Sombra del titán del cielo (`colosales.md` §12.4).
        var shadow = TitanShadow ?? new Vector4(default(Vector4.CtorZero));
        Vector4 axis = (TitanShadow is null) ? Vector4.Create(0.0, 0.0, 1.0, 0.0) : TitanAxis;
        if (_pass is not null)
        {
            _putInfo(39L, shadow);
            _putInfo(40L, axis);
        }
        _updateShafts(camera, time, sunDirection, sunColor);
        if (_pass is not null)
        {
            _putSky();
            _putInfo3(4L, sunDirection);
            _putInfo3(5L, sunColor);
            _putInfo3(6L, skyTop);
            _putInfo3(7L, skyBottom);
            _putInfo3(8L, moonDirection ?? _lastMoon, moonGlow);
            if (moonDirection is not null)
            {
                _lastMoon = moonDirection.Clone();
            }
            _pass.Info[9L * 4L] = (float)(time);
            _pass.Info[9L * 4L + 2L] = (float)Dusk;
            _putInfo(10L, CelStyle.CloudParams);
            _putInfo(11L, CloudWakes.Bounds(wakes));
            for (long k = 0; k < 3; k++)
            {
                _putInfo(12 + k, Vector4.Create(sizes[4 * k], sizes[4 * k + 1], sizes[4 * k + 2], sizes[4 * k + 3]));
            }
            for (long i = 0; i < CloudWakes.MaxSegments; i++)
            {
                (Vector4 A, Vector4 B, double Size)? s = (i < wakes.Length) ? ((Vector4 A, Vector4 B, double Size)?)(wakes[i]) : ((Vector4 A, Vector4 B, double Size)?)(null);
                _putInfo(15 + 2 * i, (s is { } t3_ ? t3_.A : default(Vector4)) ?? zero);
                _putInfo(15 + 2 * i + 1, (s is { } t4_ ? t4_.B : default(Vector4)) ?? zero);
            }
        }
    }

    /// <summary>
    /// Rayos de sol entre las nubes (§8.2.8): de día, si no es calidad
    /// Baja (pasos de nube ×2) y con las nubes a la vista.
    /// </summary>
    public void _updateShafts(Vector3 camera, double time, Vector3 sunDirection, Vector3 sunColor)
    {
        var shafts = _shafts;
        if (shafts is null)
        {
            return;
        }
        var sun = sunDirection.Normalized();
        double sunUp = sun.Dot(camera.Normalized());
        double day = D.Clamp((double)((sunUp + 0.02) / 0.22), 0.0, 1.0);
        bool on = _visible && _stepScale < 1.9 && day > 0L && ShaftScale > 0.02;
        shafts.Enabled = on;
        var o5_ = shafts.Composite;
        o5_[0] = (float)(sunColor.X * 1.0);
        o5_[1] = (float)(sunColor.Y * 0.88);
        o5_[2] = (float)(sunColor.Z * 0.62);
        o5_[3] = (float)(on ? ShaftStrength * ShaftScale * day * (1L - TitanShade) : 0.0);
        if (!on)
        {
            return;
        }
        float[] info = shafts.Info;
        void put(long slot, double x, double y, double z, double w)
        {
            info[slot * 4] = (float)(x);
            info[slot * 4 + 1] = (float)(y);
            info[slot * 4 + 2] = (float)(z);
            info[slot * 4 + 3] = (float)(w);
        }
        put(0L, Field.InnerRadius, Field.OuterRadius, Field.SeaRadius, Field.Coverage);
        put(1L, Field.CoverageScale, Field.ShapeScale, 0.0, 0.0);
        var wind = CloudField.Wind;
        put(2L, wind.X, wind.Y, wind.Z, time);
        var seed = Field.SeedOffset;
        put(3L, seed.X, seed.Y, seed.Z, 0.0);
        put(4L, sun.X, sun.Y, sun.Z, 0.0);
        var o6_ = shafts.BlurInfo;
        o6_[0] = (float)(sun.X);
        o6_[1] = (float)(sun.Y);
        o6_[2] = (float)(sun.Z);
    }
}
