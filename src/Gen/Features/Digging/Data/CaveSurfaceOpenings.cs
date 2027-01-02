// Traducido de features/digging/data/cave_surface_openings.dart.
#nullable disable
namespace Worldloom.Features.Digging.Data;


public partial class CaveSurfaceOpenings : SurfaceOpenings
{
    public readonly CaveSurface Surface;

    public CaveSurfaceOpenings(CaveSurface surface)
    {
        this.Surface = surface;
    }

    // Una sola pregunta para descartar un objeto o una tesela entera lejos
    // de bocas y barrancos (Recursos, 6331783).
    public bool AnyNear(double x, double y, double z, double reach)
    {
        return Surface.AnyNear(x, y, z, reach);
    }

    public bool OpenAt(double x, double y, double z, double ground)
    {
        return Surface.OpenAt(x, y, z, ground);
    }

    public bool Blocks(Vector3 p, double radius)
    {
        var f = Surface.Field;
        foreach (var site in f.EntrancesNear(p.X, p.Y, p.Z, Grotto.Approach + radius + 3))
            if (f.GrottoOf(site) is { } g && g.Blocks(p, radius)) return true;
        return false;
    }
}
public static partial class CaveSurfaceOpeningsLib
{

    /// <summary>
    /// Las bocas y barrancos de las cuevas de [config] como
    /// [SurfaceOpenings] (para no poner vegetación sobre ellas): el
    /// [CaveSurface] de [caveSurfaceOf], uno por isolate. Sin lo picado por
    /// el jugador (eso lo esconde el dibujo, `picar.md` §1).
    /// </summary>
    public static SurfaceOpenings CaveOpeningsOf(PlanetConfig config)
    {
        return new CaveSurfaceOpenings(CaveV3SwitchLib.CaveSurfaceOf(config));
    }
}
