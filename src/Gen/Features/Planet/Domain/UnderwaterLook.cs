// Traducido de features/planet/domain/underwater_look.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>
/// Cómo se ve bajo el agua (`water.md` §6.1 y §6.2): la neblina y el color
/// de la imagen cuando la cámara está bajo la superficie. Todo se mezcla
/// con el fundido de entrada (0..1) que ya tenía la neblina turquesa.
///
/// Antes solo había neblina (0,12, verde azulada): el fondo a 3–5 u
/// quedaba como arena pálida bajo el sol y no se sentía estar abajo.
/// </summary>
public static partial class UnderwaterLook
{
    /// <summary>
    /// Neblina cerca de la superficie: color y densidad (exponencial; a 4 u
    /// tapa ~50 %).
    /// </summary>
    public static readonly Vector3 FogColor = Vector3.Create(0.03, 0.2, 0.28);
    public const double FogDensity = 0.17;
    /// <summary>
    /// Neblina en lo hondo ([deepAt] u bajo la superficie o más): más
    /// oscura y más espesa.
    /// </summary>
    public static readonly Vector3 DeepFogColor = Vector3.Create(0.008, 0.06, 0.13);
    public const double DeepFogDensity = 0.3;
    public const double DeepAt = 14.0;
    /// <summary>
    /// Ganancia por canal: el rojo se apaga primero (como en el agua de
    /// verdad), así hasta lo cercano se ve verde azulado.
    /// </summary>
    public static readonly Vector3 Gain = Vector3.Create(0.7, 0.9, 1.0);
    /// <summary>Balance de blancos (− más frío) y viñeta que se suma.</summary>
    public const double Temperature = -0.25;
    /// <summary>Balance de blancos (− más frío) y viñeta que se suma.</summary>
    public const double Vignette = 0.25;
    /// <summary>Cuánto baja la exposición: en la superficie y en lo hondo.</summary>
    public const double Dim = 0.12;
    /// <summary>Cuánto baja la exposición: en la superficie y en lo hondo.</summary>
    public const double DeepDim = 0.35;
    /// <summary>
    /// Rayos de sol del motor bajo el agua (`godRays`): intensidad cerca de
    /// la superficie (se apagan hacia lo hondo) y su color.
    /// </summary>
    public const double Rays = 0.3;
    public static readonly Vector3 RaysColor = Vector3.Create(0.75, 1.0, 0.95);
    /// <summary>Fuerza de las cáusticas en el fondo (`terrain.fmat`).</summary>
    public const double Caustics = 1.0;

    /// <summary>0 en la superficie, 1 a [deepAt] u o más (suave).</summary>
    public static double Deepness(double depth)
    {
        double t = D.Clamp((double)(depth / DeepAt), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    /// <summary>El color de la neblina a [depth] u bajo la superficie.</summary>
    public static Vector3 FogColorAt(double depth)
    {
        double k = Deepness(depth);
        return (FogColor * (1L - k)) + (DeepFogColor * k);
    }

    public static double FogDensityAt(double depth)
    {
        return FogDensity + (DeepFogDensity - FogDensity) * Deepness(depth);
    }

    public static double DimAt(double depth)
    {
        return Dim + (DeepDim - Dim) * Deepness(depth);
    }

    public static double RaysAt(double depth)
    {
        return Rays * System.Math.Exp((-depth) / 9L) * (1L - 0.5 * Deepness(depth));
    }
}
