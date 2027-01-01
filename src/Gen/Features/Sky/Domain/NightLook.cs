// Traducido de features/sky/domain/night_look.dart.
#nullable disable
namespace Worldloom.Features.Sky.Domain;


/// <summary>
/// Cómo se ve la noche (`lighting.md`, «Noche más oscura» y «Noche como
/// BotW»).
///
/// - 2026-12-09/11: la luz de la luna casi no movía el prado; lo aclaraban
///   la exposición de noche y el relleno del cielo. Con la luna alta, la
///   exposición baja a [exposureKeep] de la de siempre y la luz de la
///   luna queda en [moonIntensity].
/// - 2026-12-13 (el dueño: «la noche está un poco rara», con capturas de
///   referencia): salía azul marino arriba y negra abajo. Ahora es una
///   paleta fría y legible:
///   - cielo verde azulado (teal), más claro que el suelo, así lomas y
///     árboles se recortan contra él;
///   - luz de luna blanca fría, algo cian;
///   - relleno y rebote verde azulados, no azul marino;
///   - neblina azulada en lo lejano y lo bajo.
///   Lo oscuro sigue legible; el charco de la antorcha sigue destacando.
/// </summary>
public static partial class NightLook
{
    /// <summary>Intensidad de la luz de la luna (1,7 → 0,85 → 0,4 → 0,65).</summary>
    public const double MoonIntensity = 0.65;
    /// <summary>Cuánto queda de la exposición con la luna alta (0,5 → 0,62).</summary>
    public const double ExposureKeep = 0.62;
    /// <summary>
    /// El cielo de noche (lineal): arriba verde azulado oscuro, el horizonte
    /// teal más claro y lo de abajo entre los dos. Antes (0,012; 0,03;
    /// 0,085), (0,05; 0,09; 0,17) y (0,03; 0,05; 0,09): azul marino.
    /// </summary>
    public static readonly Vector3 SkyZenith = Vector3.Create(0.010, 0.040, 0.055);
    public static readonly Vector3 SkyHorizon = Vector3.Create(0.060, 0.150, 0.160);
    public static readonly Vector3 SkyGround = Vector3.Create(0.035, 0.080, 0.085);
    /// <summary>
    /// Color de la luz de la luna: blanco frío con algo de cian (antes
    /// (0,62; 0,74; 1): azul).
    /// </summary>
    public static readonly Vector3 MoonColor = Vector3.Create(0.66, 0.86, 0.94);
    /// <summary>
    /// Lo que no alumbra la luna: relleno del cielo y rebote del suelo,
    /// verde azulados (antes (0,042; 0,062; 0,13) y (0,015; 0,02; 0,03)).
    /// </summary>
    public static readonly Vector3 Fill = Vector3.Create(0.065, 0.14, 0.13);
    /// <summary>La luz pareja de la noche sobre todo lo opaco: nada queda negro.</summary>
    public static readonly Vector3 Everywhere = Vector3.Create(0.12, 0.17, 0.17);
    public static readonly Vector3 Bounce = Vector3.Create(0.03, 0.055, 0.045);
    /// <summary>
    /// Neblina de noche: color teal que se suma al del aire y densidad de
    /// más con la luna alta (los valles y lo lejano se pierden en azul
    /// verdoso, como en la referencia). La de día es 0,0007.
    /// </summary>
    public static readonly Vector3 HazeColor = Vector3.Create(0.05, 0.12, 0.13);
    public const double HazeDensity = 0.0009;

    /// <summary>
    /// Factor de la exposición para [moonlight] (0 de día y en el
    /// crepúsculo, 1 con la luna alta): baja de a poco, sin salto.
    /// </summary>
    public static double ExposureScale(double moonlight, double keep = 0.62)
    {
        return 1L - (1L - keep) * D.Clamp((double)moonlight, 0.0, 1.0);
    }

    /// <summary>Luminancia (para las pruebas: qué tan claro es un color).</summary>
    public static double Luma(Vector3 c)
    {
        return 0.2126 * c.X + 0.7152 * c.Y + 0.0722 * c.Z;
    }
}
