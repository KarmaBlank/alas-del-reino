#nullable disable
namespace Worldloom.Features.Sky.Presentation;

/// <summary>
/// Las nubes: sus datos. Las dibuja `Efectos` a media resolución sobre la
/// escena (`clouds.md` §14).
/// </summary>
public sealed class CloudPass : CustomRenderPass
{
    public static Task<CloudPass> Load() => Task.FromResult(new CloudPass());
    // Con el suavizado al pegarlas, 0,42 se ve igual que 0,5 (`clouds.md` §16.12).
    public double ResolutionScale = 0.42;
    /// <summary>44 vec4 para el shader (`CloudInfo`).</summary>
    public readonly float[] Info = new float[48 * 4];
    /// <summary>Las nubes (`CloudKeeper`): cuatro de cabecera y tres por nube.</summary>
    public readonly float[] Clouds = new float[(4 + SkyClouds.Most * 3) * 4];
    /// <summary>El clima alrededor (`WeatherMap`): dos números por punto, y cuándo cambió.</summary>
    public float[] Weather;
    public int WeatherSize;
    public long WeatherVersion;
    public override string Name => "clouds_half_res";
    public bool Failed = false;
}

/// <summary>Los rayos del sol entre las nubes: sus datos.</summary>
public sealed class SunShaftPass : CustomRenderPass
{
    public static Task<SunShaftPass> Load() => Task.FromResult(new SunShaftPass());
    public const double ResolutionScale = 0.25;
    /// <summary>5 vec4 (`ShaftInfo`).</summary>
    public readonly float[] Info = new float[5 * 4];
    /// <summary>Lugar del sol en pantalla, paso y caída (`BlurInfo`).</summary>
    public readonly float[] BlurInfo = [0, 1, 0, 0, 0.85f, 0.965f, 0, 0];
    /// <summary>Color y fuerza de los rayos; velo del cielo (`ShaftComposite`).</summary>
    public readonly float[] Composite = [1, 0.85f, 0.6f, 0, 1, 1, 1, 0];
    public bool HasShafts => Composite[3] > 0.001f;
    public bool Draws => Enabled && (HasShafts || Composite[7] > 0.001f);
    public override string Name => "sun_shafts";
    public bool Failed = false;
}
