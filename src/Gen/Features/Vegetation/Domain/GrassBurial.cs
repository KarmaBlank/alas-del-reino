// Traducido de features/vegetation/domain/grass_burial.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Domain;

public static partial class GrassBurialLib
{
    /// <summary>
    /// Hondura (u bajo el suelo natural) desde la que el techo de roca empieza
    /// a esconder la hierba, y donde ya la esconde entera.
    /// </summary>
    public const double CoverFrom = 3.0;
    /// <summary>
    /// Hondura (u bajo el suelo natural) desde la que el techo de roca empieza
    /// a esconder la hierba, y donde ya la esconde entera.
    /// </summary>
    public const double CoverFull = 8.0;
    /// <summary>
    /// Hondura sin techo desde la que se esconde (pasa el hoyo más hondo del
    /// pico, 12 u, `picar.md` §1).
    /// </summary>
    public const double DepthFrom = 14.0;
    /// <summary>
    /// Hondura sin techo desde la que se esconde (pasa el hoyo más hondo del
    /// pico, 12 u, `picar.md` §1).
    /// </summary>
    public const double DepthFull = 18.0;

    /// <summary>
    /// Cuánto se esconde la hierba con la cámara bajo tierra (`grass_v2.md`,
    /// «Bajo tierra»), de 0 (entera) a 1 (sin briznas).
    ///
    /// La hierba vive en la superficie natural y sus briznas son de dos caras;
    /// el terreno de arriba, visto desde abajo, no se dibuja (una cara) y la
    /// roca sin mallar tampoco. Desde una cueva se veía todo el prado de
    /// arriba flotando en lo negro, pegado a las paredes de un pozo
    /// (2026-12-16). La hierba se encoge (el mismo fundido que al volar alto)
    /// cuando:
    ///
    /// - [deep] (`WorldGame.deepCave`, ya suavizado): hondo en la cueva y con
    ///   roca encima, lo mismo que pone la cáscara y deja de dibujar la
    ///   superficie;
    /// - [cover] (roca encima, 0..1) a más de [coverFrom]–[coverFull] u bajo el
    ///   suelo natural ([depth]): una cueva poco honda bajo una entrada;
    /// - [depth] pasa de [depthFrom]–[depthFull] u aunque no haya techo: el
    ///   fondo de un pozo natural (más hondo que todo hoyo del pico, 12 u).
    ///
    /// Un hoyo del pico a cielo abierto (hasta 12 u) o un túnel a menos de
    /// [coverFrom] u bajo el suelo conservan la hierba de afuera.
    /// </summary>
    public static double GrassBuried(double deep, double cover, double depth)
    {
        double roofed = D.Clamp((double)cover, 0.0, 1.0) * GrassBurialLib._smooth(GrassBurialLib.CoverFrom, GrassBurialLib.CoverFull, depth);
        double pit = GrassBurialLib._smooth(GrassBurialLib.DepthFrom, GrassBurialLib.DepthFull, depth);
        double k = D.Clamp((double)deep, 0.0, 1.0);
        if (roofed > k)
        {
            k = roofed;
        }
        if (pit > k)
        {
            k = pit;
        }
        return k;
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
