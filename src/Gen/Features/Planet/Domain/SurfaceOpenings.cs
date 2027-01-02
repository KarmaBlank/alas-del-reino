// Traducido de features/planet/domain/surface_openings.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>
/// Dónde algo abrió la superficie natural (las bocas y grietas de las
/// cuevas, `cuevas_v3.md` §5.2): ahí no va pasto, flor, mata, roca ni
/// árbol (`scenery_v2.md` §2, `grass_v2.md`). Puro y determinista por
/// semilla; sirve en los isolates.
/// </summary>
public interface SurfaceOpenings
{

    /// <summary>
    /// Si hay alguna abertura a menos de [reach] u de la columna de
    /// (x, y, z) (barato: para descartar de una todo lo lejano).
    /// </summary>
    bool AnyNear(double x, double y, double z, double reach);

    /// <summary>
    /// Si la superficie está abierta en la columna de (x, y, z) (solo
    /// cuenta la dirección), con [ground] el radio del suelo natural ahí.
    /// </summary>
    bool OpenAt(double x, double y, double z, double ground);

    /// <summary>Si algo de [radius] u en [p] taparía la llegada a una boca: su frente queda libre (`worldgen.md` §22.7).</summary>
    bool Blocks(Vector3 p, double radius) => false;
}
