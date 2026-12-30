// Traducido de features/world/presentation/sky_rig.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;


/// <summary>
/// Cielo, sol y luna para un mundo redondo con ciclo de día
/// (`lighting.md` §2).
///
/// El cielo del motor supone que "arriba" es +Y. En un planeta, arriba es
/// la dirección desde el centro hacia ti, así que cada cuadro se rota el
/// cielo (`environmentTransform`) para que su +Y coincida con tu arriba.
/// El sol gira alrededor del planeta según [DayCycle]: amanece, atardece y
/// anochece de verdad según dónde estés.
/// </summary>
public partial class SkyRig
{
    /// <summary>Color de la luz de luna (fría, algo cian: `NightLook.moonColor`).</summary>
    public static readonly Vector3 MoonColor = NightLook.MoonColor;
    /// <summary>
    /// Intensidad de la luz de la luna (`lighting.md`, «Noche más oscura»).
    /// `WL_LUNA=&lt;número&gt;` la cambia para comparar en las fotos.
    /// </summary>
    public static readonly double MoonIntensity = DartDouble.TryParse(DartPlatform.Environment["WL_LUNA"] ?? "") ?? NightLook.MoonIntensity;
    public static readonly Vector3 _yUp = Vector3.Create(0.0, 1.0, 0.0);
    // Paletas del cielo (lineales).
    // De día, como la referencia del dueño: arriba azul turquesa, el
    // horizonte casi blanco verdoso-cian (aire lleno de luz).
    public static readonly SkyPalette _day = new SkyPalette(zenith: Vector3.Create(0.03, 0.24, 0.58), horizon: Vector3.Create(0.4, 0.7, 0.8), ground: Vector3.Create(0.4, 0.55, 0.52));
    public static readonly SkyPalette _golden = new SkyPalette(zenith: Vector3.Create(0.16, 0.22, 0.48), horizon: Vector3.Create(0.95, 0.55, 0.32), ground: Vector3.Create(0.55, 0.40, 0.36));
    // Noche verde azulada (`lighting.md`, «Noche como BotW»), no negra: el
    // cielo más claro que el suelo y el paisaje se lee.
    public static readonly SkyPalette _night = new SkyPalette(zenith: NightLook.SkyZenith, horizon: NightLook.SkyHorizon, ground: NightLook.SkyGround);
    public const double _sunStep = 0.004363323129985824;
    public static readonly double _sunStepCos = System.Math.Cos(_sunStep);
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly DayCycle Cycle;
    /// <summary>Dirección hacia el sol ahora, en coordenadas del mundo.</summary>
    public Vector3 SunDirection;
    /// <summary>Color de la luz del sol ahora (para nubes y agua).</summary>
    public Vector3 SunColor = Vector3.Create(1.0, 0.95, 0.85);
    /// <summary>Colores del cielo ahora: arriba y cerca del horizonte.</summary>
    public Vector3 SkyTop = Vector3.Create(0.62, 0.74, 0.92);
    public Vector3 SkyBottom = Vector3.Create(0.42, 0.5, 0.62);
    /// <summary>Color del cielo en lo alto (para lo que refleja el agua).</summary>
    public Vector3 SkyZenith = Vector3.Create(0.05, 0.19, 0.62);
    /// <summary>Color del horizonte (para la neblina azul de lo lejano).</summary>
    public Vector3 SkyHorizon = Vector3.Create(0.5, 0.68, 0.92);
    /// <summary>Qué tan de día es donde estás (0 noche, 1 pleno día).</summary>
    public double Daylight = 1.0;
    /// <summary>
    /// Qué tan dorada es la hora (1 con el sol en el horizonte, 0 con el sol
    /// alto o de noche): el ambiente se entibia solo al amanecer y al
    /// atardecer, como la referencia del dueño.
    /// </summary>
    public double GoldenHour = 0.0;
    /// <summary>
    /// Cuánto alumbra la luna (0 de día y en el crepúsculo, 1 con el sol
    /// bien bajo el horizonte). `lighting.md`, «Noche con luna».
    /// </summary>
    public double Moonlight = 0.0;
    /// <summary>
    /// Cuánto se ve el disco de la luna en el cielo (entra antes que su
    /// luz: se ve salir).
    /// </summary>
    public double MoonGlow = 0.0;
    /// <summary>
    /// Cielo gris del clima (`clima.md` §10.2): 0 limpio, 1 tormenta. El
    /// cielo pierde color y se oscurece, el sol pierde fuerza y la hora
    /// dorada se apaga. Lo pone el clima antes de [update].
    /// </summary>
    public double Gloom = 0.0;
    /// <summary>
    /// Bajo techo de roca (`picar.md` §13): 0 al aire, 1 en una cueva. El
    /// sol (y la luna) se apagan con él.
    /// </summary>
    public double Cover = 0.0;
    public GradientSkySource _sky;
    public DirectionalLight _light;
    public readonly Vector3 _lightDir = new Vector3(default(Vector3.CtorZero));

    public SkyRig(global::Worldloom.Motor.Scene scene, DayCycle cycle = null)
    {
        cycle ??= new DayCycle();
        this.Scene = scene;
        this.Cycle = cycle;
        SunDirection = Cycle.SunDirection(0.0);
        _sky = new GradientSkySource(sunDirection: SunDirection, zenithColor: _day.Zenith, horizonColor: _day.Horizon, groundColor: _day.Ground, sunColor: Vector3.Create(4.5, 3.9, 3.0), sunSharpness: 600.0);
        _light = new DirectionalLight(direction: -SunDirection, intensity: 3.0, castsShadow: true, shadowMaxDistance: 220.0, shadowCascadeCount: 4L, shadowMapResolution: 2048L, shadowFilter: DirectionalShadowFilter.BilinearPcf, shadowSoftness: 0.16, shadowFadeRange: 30.0);
        var o1_ = Scene;
        o1_.Skybox = new Skybox(_sky);
        // La luz ambiental se re-hornea cada medio segundo: el sol se mueve
        // despacio.
        o1_.SkyEnvironment = new SkyEnvironment(_sky, refresh: SkyEnvironmentRefresh.Interval, interval: new DartDuration(milliseconds: 500L));
        o1_.DirectionalLight = _light;
    }

    /// <summary>Dirección hacia la luna: siempre llena, del lado contrario al sol.</summary>
    public Vector3 MoonDirection
    {
        get => -SunDirection;
    }

    /// <summary>
    /// Color del contraluz (puntas del pasto, hojas): el sol de día, la luna
    /// de noche.
    /// </summary>
    public Vector3 GlowColor
    {
        get => (Daylight > 0.02) ? SunColor * Daylight : MoonColor * (0.25 * Moonlight);
    }

    /// <summary>
    /// Mueve el sol a la hora de [time] y orienta el cielo para quien está
    /// parado con su "arriba" en [localUp].
    /// </summary>
    public void Update(Vector3 localUp, double time)
    {
        SunDirection = Cycle.SunDirection(time);
        var up = localUp.Normalized();
        // Rotación mundo → cielo que lleva el arriba local a +Y.
        var toSky = Quaternion.FromTwoVectors(up, _yUp).AsRotationMatrix();
        Scene.EnvironmentTransform = toSky;
        _sky.SunDirection = toSky.Transformed(SunDirection);
        double elevation = SunDirection.Dot(up);
        Daylight = _smoothstep(-0.12, 0.15, elevation);
        double grey = D.Clamp((double)Gloom, 0.0, 1.0);
        double golden = (1L - _smoothstep(0.0, 0.35, elevation)) * (1L - 0.8 * grey);
        GoldenHour = golden * Daylight;
        Moonlight = _smoothstep(-0.1, -0.3, elevation);
        MoonGlow = _smoothstep(-0.02, -0.2, elevation);
        // Cielo: noche → dorado → día.
        var dusk = _night.Lerp(_golden, _smoothstep(-0.15, 0.02, elevation));
        var sky = dusk.Lerp(_day, _smoothstep(0.02, 0.3, elevation));
        // Nublado: el mismo cielo pasado a gris azulado y algo más oscuro.
        if (grey > 0L)
        {
            sky = sky.Lerp(sky.Overcast(1L - 0.4 * grey), 0.8 * grey);
        }
        var o2_ = _sky;
        o2_.ZenithColor = sky.Zenith;
        o2_.HorizonColor = sky.Horizon;
        o2_.GroundColor = sky.Ground;
        o2_.SunColor = Vector3.Create(6.0, 5.2 - 1.8 * golden, 4.0 - 2.6 * golden) * Daylight;
        SkyTop = (sky.Zenith * 0.6) + (sky.Horizon * 0.4);
        SkyBottom = sky.Horizon * 0.75;
        SkyHorizon = sky.Horizon;
        SkyZenith = sky.Zenith;
        if (Daylight > 0.02)
        {
            // De día: el sol, cálido al amanecer y al atardecer.
            // Sol dorado y cálido aun a mediodía (Ghibli / BotW).
            SunColor = Vector3.Create(1.0, 0.9 - 0.3 * golden, 0.72 - 0.42 * golden);
            // Bajo nubes de lluvia la luz llega blanca y difusa.
            if (grey > 0L)
            {
                double w = 0.6 * grey;
                SunColor = (SunColor * (1L - w)) + (Vector3.Create(0.92, 0.94, 1.0) * w);
            }
            var o3_ = _light;
            o3_.Direction = _stepped(-SunDirection);
            // Sol fuerte (referencia del dueño): cimas brillantes y sombras
            // marcadas; el cielo solo rellena.
            // Se apaga del todo antes de pasarle la luz a la luna (si no,
            // la luz saltaba de 0,1 a 0,45 al cambiar de dirección).
            o3_.Intensity = 5.8 * Daylight * _smoothstep(0.02, 0.1, Daylight) * (1L - 0.72 * grey) * (1L - Cover);
            o3_.Color = SunColor;
            o3_.CastsShadow = Daylight > 0.2;
        }
        else
        {
            // De noche: la luna (del lado contrario), fría y suave; entra de a
            // poco después del crepúsculo.
            SunColor = MoonColor.Clone();
            var o4_ = _light;
            o4_.Direction = SunDirection;
            // `lighting.md`, «Noche más oscura»: 1,7 → 0,85 → 0,4.
            o4_.Intensity = MoonIntensity * Moonlight * (1L - 0.8 * grey) * (1L - Cover);
            o4_.Color = SunColor;
            o4_.CastsShadow = false;
        }
    }

    /// <summary>
    /// La luz gira a pasos de [_sunStep] (`rendimiento.md` §7): con el sol
    /// quieto entre pasos, la sombra del terreno (`shadowStatic`) se guarda
    /// entre cuadros en vez de rehacerse en cada uno. Un cuarto de grado no
    /// se nota.
    /// </summary>
    public Vector3 _stepped(Vector3 dir)
    {
        if (_lightDir.Dot(dir) < _sunStepCos)
        {
            _lightDir.SetFrom(dir);
        }
        return _lightDir;
    }

    public static double _smoothstep(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}

public partial class SkyPalette
{
    public readonly Vector3 Zenith;
    public readonly Vector3 Horizon;
    public readonly Vector3 Ground;

    public SkyPalette(Vector3 zenith, Vector3 horizon, Vector3 ground)
    {
        this.Zenith = zenith;
        this.Horizon = horizon;
        this.Ground = ground;
    }

    /// <summary>
    /// El mismo cielo cubierto: cada color a su brillo en gris azulado,
    /// por [dim].
    /// </summary>
    public SkyPalette Overcast(double dim)
    {
        Vector3 g(Vector3 c)
        {
            double l = 0.3 * c.X + 0.55 * c.Y + 0.15 * c.Z;
            return Vector3.Create(l * 0.95, l, l * 1.08) * dim;
        }
        // Arriba casi tan claro como el horizonte: el cielo cubierto es
        // parejo, no un degradado azul.
        var h = g(Horizon);
        return new SkyPalette(zenith: (g(Zenith) * 0.4) + (h * 0.6), horizon: h, ground: g(Ground));
    }

    public SkyPalette Lerp(SkyPalette o, double t)
    {
        return new SkyPalette(zenith: Zenith + ((o.Zenith - Zenith) * t), horizon: Horizon + ((o.Horizon - Horizon) * t), ground: Ground + ((o.Ground - Ground) * t));
    }
}
