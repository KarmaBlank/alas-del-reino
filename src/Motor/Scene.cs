namespace Worldloom.Motor;

/// <summary>
/// Todo lo que se dibuja y cómo: la raíz de los nodos, el sol, el cielo, la
/// neblina y los efectos finales.
/// </summary>
public class Scene
{
    public Scene()
    {
        Render = new RenderScene();
        Root = new Node("root");
        Root.Enter(this);
    }

    public readonly Node Root;
    public readonly RenderScene Render;
    /// <summary>Nodos que salieron y el dibujante todavía tiene.</summary>
    public readonly List<Node> Gone = [];

    public Camera Camera;
    public DirectionalLight DirectionalLight;
    public Skybox Skybox;
    public SkyEnvironment SkyEnvironment;
    public Matrix3 EnvironmentTransform = Matrix3.Identity();
    public double EnvironmentIntensity = 1, Exposure = 1;
    /// <summary>Luz pareja que se suma al cielo sobre lo opaco (la noche).</summary>
    public (double R, double G, double B) NightFill;
    public readonly Fog Fog = new();
    public readonly GodRaysSettings GodRays = new();
    public readonly PostProcessSettings PostProcess = new();
    public bool AmbientOcclusion;
    public double AmbientOcclusionIntensity = 1;
    public AntiAliasingMode AntiAliasingMode = AntiAliasingMode.Auto;
    public AntiAliasingMode EffectiveAntiAliasingMode => AntiAliasingMode;
    public readonly RenderStats RenderStats = new();
    /// <summary>Cuadros ya entregados.</summary>
    public long PacedFrameCount;
    public long MaxGpuFramesInFlight = 2;
    /// <summary>Lo que ve la cámara, antes de dibujar.</summary>
    public System.Action<Frustum> OnFrameView;
    public readonly List<CustomRenderPass> Passes = [];

    public void Add(Node child) => Root.Add(child);
    public void Remove(Node child) => Root.Remove(child);
    public void AddRenderPass(CustomRenderPass pass) => Passes.Add(pass);
    public bool RemoveRenderPass(CustomRenderPass pass) => Passes.Remove(pass);

    public EnvironmentSettings EnvironmentSettings { set => value.ApplyTo(this); }

    /// <summary>
    /// Prepara los shaders antes de que se vean. Lo hace el dibujante
    /// (`Dibujante.WarmUp`); en las pruebas no hay nada que preparar.
    /// </summary>
    public System.Func<Task> WarmUpBy;
    public Task WarmUp(DartList<RenderView> views, bool includeOffscreen = false, DartDuration sliceBudget = null,
        bool allShadingTiers = false, DartList<Node> extraNodes = null) => WarmUpBy?.Invoke() ?? Task.CompletedTask;

    public static Task InitializeStaticResources() => Task.CompletedTask;

    // Ajustes y medidas del motor de antes que aquí no hacen falta.
    public static bool AlternateFarWork, ShareCuts, DebugAllowRenderGraphCapture;
    public static long DeviceBudget;
    public static System.Action<string, string> DebugOnPrePassMiss;
    public Task<RenderGraphCaptureResult> CaptureRenderGraph(long viewIndex = 0, RenderGraphCaptureRequest request = null, DartDuration timeout = null) =>
        Task.FromResult(new RenderGraphCaptureResult());
}

/// <summary>Lo que hay montado en la escena, por clase.</summary>
public class RenderScene
{
    public readonly List<InstancedMeshComponent> Instanced = [];
    public readonly List<PointLightComponent> Lights = [];
    public readonly List<PlanarReflectorComponent> Reflectors = [];
}

public class RenderView(Camera camera, object target = null, long layerMask = -1)
{
    public readonly Camera Camera = camera;
    public readonly long LayerMask = layerMask;
}

public sealed class AntiAliasingMode(string n, long i) : DartEnum(n, i)
{
    public static readonly AntiAliasingMode None = new("none", 0), Msaa = new("msaa", 1), Fxaa = new("fxaa", 2), Auto = new("auto", 3);
}

public sealed class ToneMappingMode(string n, long i) : DartEnum(n, i)
{
    public static readonly ToneMappingMode PbrNeutral = new("pbrNeutral", 0), Aces = new("aces", 1);
}

public sealed class AmbientOcclusionMethod(string n, long i) : DartEnum(n, i)
{
    public static readonly AmbientOcclusionMethod Obscurance = new("obscurance", 0), GroundTruth = new("groundTruth", 1);
}

// ── Luces ──────────────────────────────────────────────────────────────

public sealed class ShadowCastingMode(string n, long i) : DartEnum(n, i)
{
    public static readonly ShadowCastingMode Off = new("off", 0), On = new("on", 1),
        DoubleSided = new("doubleSided", 2), ShadowsOnly = new("shadowsOnly", 3);
}

public sealed class DirectionalShadowFilter(string n, long i) : DartEnum(n, i)
{
    public static readonly DirectionalShadowFilter RotatedPoisson = new("rotatedPoisson", 0), BilinearPcf = new("bilinearPcf", 3);
}

public class DirectionalLight(
    Vector3 direction = null, Vector3 color = null, double intensity = 3.0, bool castsShadow = false,
    double shadowFadeRange = 2.0, double shadowSoftness = 0.08, long shadowCascadeCount = 4,
    double shadowMaxDistance = 150.0, double shadowCascadeSplitLambda = 0.6, long shadowMapResolution = 1024,
    double shadowDepthBias = 0.02, double shadowNormalBias = 0.02, DirectionalShadowFilter shadowFilter = null)
{
    /// <summary>Hacia dónde va la luz.</summary>
    public Vector3 Direction = direction ?? Vector3.Create(-0.3, -1.0, -0.2);
    public Vector3 Color = color ?? Vector3.Create(1, 1, 1);
    public double Intensity = intensity;
    public bool CastsShadow = castsShadow;
    /// <summary>Cuánto oscurece la sombra (0 a 1).</summary>
    public double ShadowStrength = 1.0;
    public readonly double ShadowFadeRange = shadowFadeRange, ShadowSoftness = shadowSoftness,
        ShadowMaxDistance = shadowMaxDistance, ShadowCascadeSplitLambda = shadowCascadeSplitLambda,
        ShadowDepthBias = shadowDepthBias, ShadowNormalBias = shadowNormalBias;
    public readonly long ShadowCascadeCount = shadowCascadeCount, ShadowMapResolution = shadowMapResolution;
}

public class PointLight(
    Vector3 color = null, double intensity = 1.0, double range = 0.0, double falloffExponent = 2.0,
    double radius = 0.0, bool castsShadow = false)
{
    public Vector3 Color = color ?? Vector3.Create(1, 1, 1);
    public double Intensity = intensity, Range = range, FalloffExponent = falloffExponent, Radius = radius;
}

// ── Cielo y aire ───────────────────────────────────────────────────────

/// <summary>El cielo: de arriba al horizonte y al suelo, con su sol.</summary>
public class GradientSkySource(
    Vector3 zenithColor = null, Vector3 horizonColor = null, Vector3 groundColor = null,
    Vector3 sunDirection = null, Vector3 sunColor = null, double sunSharpness = 400.0)
{
    public Vector3 ZenithColor = zenithColor ?? Vector3.Create(0.1, 0.2, 0.5);
    public Vector3 HorizonColor = horizonColor ?? Vector3.Create(0.6, 0.7, 0.8);
    public Vector3 GroundColor = groundColor ?? Vector3.Create(0.3, 0.3, 0.3);
    public Vector3 SunDirection = sunDirection ?? Vector3.Create(0, 1, 0);
    public Vector3 SunColor = sunColor ?? Vector3.Create(1, 1, 1);
    public readonly double SunSharpness = sunSharpness;

    /// <summary>
    /// La misma cuenta que `SkyRadiance` en `motor.gdshaderinc`, para la luz
    /// de relleno ([SkyEnvironment]).
    /// </summary>
    public (double, double, double) At(double x, double y, double z)
    {
        var t = System.Math.Sqrt(System.Math.Abs(y));
        var to = y >= 0 ? ZenithColor : GroundColor;
        var s = System.Math.Max(x * SunDirection.X + y * SunDirection.Y + z * SunDirection.Z, 0) /
            System.Math.Max(SunDirection.Length, 1e-9);
        var sun = System.Math.Pow(s, SunSharpness) + 0.15 * System.Math.Pow(s, 8);
        double C(int i) => HorizonColor.Storage[i] + (to.Storage[i] - HorizonColor.Storage[i]) * t + SunColor.Storage[i] * sun;
        return (C(0), C(1), C(2));
    }
}

public class Skybox(GradientSkySource source, double intensity = 1.0)
{
    public readonly GradientSkySource Source = source;
    public readonly double Intensity = intensity;
}

public sealed class SkyEnvironmentRefresh(string n, long i) : DartEnum(n, i)
{
    public static readonly SkyEnvironmentRefresh Manual = new("manual", 0), Interval = new("interval", 2);
}

/// <summary>
/// La luz que da el cielo de cada lado, en nueve términos (armónicos
/// esféricos): se rehace cada tanto, no en cada cuadro.
/// </summary>
public class SkyEnvironment(
    GradientSkySource source, SkyEnvironmentRefresh refresh = null, DartDuration interval = null,
    long faceResolution = 128, long equirectWidth = 512)
{
    public readonly GradientSkySource Source = source;
    public readonly double Interval = (interval?.InMicroseconds ?? 1_000_000) / 1e6;
    public readonly double[] Terms = new double[27];

    public void Bake()
    {
        const int rows = 24, cols = 48;
        System.Array.Clear(Terms);
        System.Span<double> b = stackalloc double[9];
        var cell = 2 * System.Math.PI * System.Math.PI / (rows * cols);
        for (var j = 0; j < rows; j++)
        {
            var lat = ((j + 0.5) / rows - 0.5) * System.Math.PI;
            double cy = System.Math.Cos(lat), y = System.Math.Sin(lat);
            for (var i = 0; i < cols; i++)
            {
                var lon = ((i + 0.5) / cols - 0.5) * 2 * System.Math.PI;
                double x = cy * System.Math.Cos(lon), z = cy * System.Math.Sin(lon);
                var (r, g, l) = Source.At(x, y, z);
                b[0] = 0.282095; b[1] = 0.488603 * y; b[2] = 0.488603 * z; b[3] = 0.488603 * x;
                b[4] = 1.092548 * x * y; b[5] = 1.092548 * y * z; b[6] = 0.315392 * (3 * z * z - 1);
                b[7] = 1.092548 * x * z; b[8] = 0.546274 * (x * x - y * y);
                for (var k = 0; k < 9; k++)
                {
                    // Repartir la luz de cada banda (Lambert, ya sin π).
                    var w = b[k] * cy * cell * (k == 0 ? 1 : k <= 3 ? 2.0 / 3 : 0.25);
                    Terms[k * 3] += r * w; Terms[k * 3 + 1] += g * w; Terms[k * 3 + 2] += l * w;
                }
            }
        }
    }
}

public sealed class FogMode(string n, long i) : DartEnum(n, i)
{
    public static readonly FogMode None = new("none", 0), Linear = new("linear", 1), Exponential = new("exponential", 2);
}

public class Fog
{
    public bool Enabled;
    public Vector3 Color = Vector3.Create(0.6, 0.7, 0.8);
    public double SkyColorInfluence, Density = 0.02, Start, MaxOpacity = 1, SunInScatter, SunInScatterExponent = 8;
}

// ── Efectos finales ────────────────────────────────────────────────────

public class GodRaysSettings
{
    public bool Enabled;
    public double Intensity = 1, Density = 0.5, Anisotropy = 0.7, MaxDistance = 200;
    public long StepCount = 24;
    public Vector3 Color = Vector3.Create(1, 1, 1);
}

public class PostProcessSettings
{
    public readonly ColorGradingSettings ColorGrading = new();
    public readonly VignetteSettings Vignette = new();
    public readonly BloomSettings Bloom = new();
}

public class ColorGradingSettings
{
    public bool Enabled;
    public double Brightness = 1, Contrast = 1, Saturation = 1, Temperature, Tint;
    public Vector3 Lift = Vector3.All(0), Gamma = Vector3.All(1), Gain = Vector3.All(1);
}

public class VignetteSettings
{
    public bool Enabled;
    public double Intensity = 0.5, Radius = 0.75, Smoothness = 0.5;
}

public class BloomSettings
{
    public bool Enabled;
    public double Threshold = 1, Intensity = 0.15, Scatter = 0.7;
    public readonly LensFlareSettings LensFlare = new();
}

public class LensFlareSettings
{
    public bool Enabled;
    public double Intensity = 1, GhostSpacing = 0.3, HaloRadius = 0.35, HaloIntensity = 1, ChromaticAberration = 0.005;
    public long GhostCount = 4;
}

/// <summary>El aspecto entero de una vez (`WorldGame._setUpLook`).</summary>
public class EnvironmentSettings(
    Matrix3 environmentTransform = null, Skybox skybox = null, SkyEnvironment skyEnvironment = null,
    ToneMappingMode toneMapping = null, double environmentIntensity = 1.0, double exposure = 1.0,
    bool colorGradingEnabled = false, double brightness = 1.0, double contrast = 1.0, double saturation = 1.0,
    double temperature = 0.0, double tint = 0.0, Vector3 lift = null, Vector3 gamma = null, Vector3 gain = null,
    bool bloomEnabled = false, double bloomThreshold = 1.0, double bloomIntensity = 0.15, double bloomScatter = 0.7,
    bool lensFlareEnabled = false, double lensFlareIntensity = 1.0, long lensFlareGhostCount = 4,
    double lensFlareGhostSpacing = 0.3, double lensFlareHaloRadius = 0.35, double lensFlareHaloIntensity = 1.0,
    double lensFlareChromaticAberration = 0.005, bool vignetteEnabled = false, double vignetteIntensity = 0.5,
    double vignetteRadius = 0.75, double vignetteSmoothness = 0.5, bool ambientOcclusionEnabled = false,
    AmbientOcclusionMethod ambientOcclusionMethod = null, double ambientOcclusionRadius = 0.33,
    double ambientOcclusionIntensity = 1.0, bool fogEnabled = false, FogMode fogMode = null, Vector3 fogColor = null,
    double fogSkyColorInfluence = 0.0, double fogDensity = 0.02, double fogStart = 0.0, double fogMaxOpacity = 1.0,
    double fogSunInScatter = 0.0, double fogSunInScatterExponent = 8.0, bool godRaysEnabled = false,
    double godRaysIntensity = 1.0, double godRaysDensity = 0.5, double godRaysAnisotropy = 0.7,
    long godRaysStepCount = 24, double godRaysMaxDistance = 200.0, Vector3 godRaysColor = null)
{
    internal void ApplyTo(Scene s)
    {
        s.EnvironmentTransform = environmentTransform ?? Matrix3.Identity();
        s.Skybox = skybox;
        s.SkyEnvironment = skyEnvironment;
        s.EnvironmentIntensity = environmentIntensity;
        s.Exposure = exposure;
        var c = s.PostProcess.ColorGrading;
        (c.Enabled, c.Brightness, c.Contrast, c.Saturation) = (colorGradingEnabled, brightness, contrast, saturation);
        (c.Temperature, c.Tint) = (temperature, tint);
        c.Lift = lift ?? Vector3.All(0);
        c.Gamma = gamma ?? Vector3.All(1);
        c.Gain = gain ?? Vector3.All(1);
        var b = s.PostProcess.Bloom;
        (b.Enabled, b.Threshold, b.Intensity, b.Scatter) = (bloomEnabled, bloomThreshold, bloomIntensity, bloomScatter);
        var l = b.LensFlare;
        (l.Enabled, l.Intensity, l.GhostCount, l.GhostSpacing) = (lensFlareEnabled, lensFlareIntensity, lensFlareGhostCount, lensFlareGhostSpacing);
        (l.HaloRadius, l.HaloIntensity, l.ChromaticAberration) = (lensFlareHaloRadius, lensFlareHaloIntensity, lensFlareChromaticAberration);
        var v = s.PostProcess.Vignette;
        (v.Enabled, v.Intensity, v.Radius, v.Smoothness) = (vignetteEnabled, vignetteIntensity, vignetteRadius, vignetteSmoothness);
        (s.AmbientOcclusion, s.AmbientOcclusionIntensity) = (ambientOcclusionEnabled, ambientOcclusionIntensity);
        var f = s.Fog;
        (f.Enabled, f.SkyColorInfluence, f.Density, f.Start) = (fogEnabled, fogSkyColorInfluence, fogDensity, fogStart);
        (f.MaxOpacity, f.SunInScatter, f.SunInScatterExponent) = (fogMaxOpacity, fogSunInScatter, fogSunInScatterExponent);
        f.Color = fogColor ?? Vector3.Create(0.6, 0.7, 0.8);
        var g = s.GodRays;
        (g.Enabled, g.Intensity, g.Density, g.Anisotropy) = (godRaysEnabled, godRaysIntensity, godRaysDensity, godRaysAnisotropy);
        (g.StepCount, g.MaxDistance) = (godRaysStepCount, godRaysMaxDistance);
        g.Color = godRaysColor ?? Vector3.Create(1, 1, 1);
    }
}

/// <summary>
/// Un paso propio después de la escena (nubes, rayos de sol entre nubes):
/// un shader de cálculo de `assets/passes` con sus números.
/// </summary>
public abstract class CustomRenderPass
{
    public bool Enabled = true;
    public abstract string Name { get; }
}

// ── Lo que tapa ────────────────────────────────────────────────────────

/// <summary>Lo que esconde el terreno: lo que está detrás no se dibuja.</summary>
public abstract class Occlusion
{
    public static Occlusion Active;
    public static bool Enabled = true;
    public static Occlusion ForEye(Vector3 eye, bool primaryView) =>
        primaryView && Enabled && Active is { } o && o.Accepts(eye) ? o : null;
    public abstract long Version { get; }
    public abstract bool Accepts(Vector3 eye);
    public abstract bool Hides(double x0, double y0, double z0, double x1, double y1, double z1);
    public abstract bool Spend(long count);
    public abstract bool Granted { get; }
    public abstract bool StillHolds(long version);
}

public static class RenderLayersLib
{
    public const long KRenderLayerDefault = 1, KRenderLayerAll = 0xFFFFFFFF;
}

public static class SceneDepthReuse { public static bool Enabled; }
public static class ShadowReceiverCullingLib { public static bool DebugDisableShadowReceiverCulling; }

// ── Medidas ────────────────────────────────────────────────────────────

public class RenderCounters { public long Culled, Draws, Instances, PipelineBinds, PipelineBuilds, Submitted; }
public class RenderPassStats { public string Name = ""; public long CpuMicros; public readonly RenderCounters Counters = new(); }
public class RenderViewStats { public readonly DartList<RenderPassStats> Passes = new(); }
public class RenderFrameStats
{
    public readonly DartList<RenderViewStats> Views = new();
    public readonly RenderCounters Counters = new();
    public long CpuMicros, PipelineCacheSize;
}
public class RenderStats { public RenderFrameStats Latest; }
public static class DrawCensus { public static bool On; public static string Take() => ""; }
public sealed class DrawPhase(string n, long i) : DartEnum(n, i)
{
    public static readonly DrawPhase Shadow = new("shadow", 0), Opaque = new("opaque", 1), Translucent = new("translucent", 2);
}
public class CapturedDraw { public DrawPhase Phase; public string NodePath; public long InstanceCount, VertexCount; }
public class CapturedPass { public string Name; public long CpuMicros; public readonly DartList<CapturedDraw> Draws = new(); }
public class RenderGraphCaptureRequest(bool captureImages = true, long? thumbnailMaxDim = 256, bool fullResolution = false, DartSet<string> onlyKeys = null);
public class RenderGraphCaptureResult { public readonly DartList<CapturedPass> Passes = new(); }
