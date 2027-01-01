#nullable disable
using System.Collections.Generic;
using Worldloom.Features.Digging.Domain;
namespace Worldloom.Features.Dungeons.Domain;

/// <summary>
/// Una guarida (`mazmorras_v2.md` §12): la cámara al costado de la garganta de
/// una cueva. Todo sale de la semilla; los puntos ya llevan el serpenteo.
/// </summary>
public sealed record LairSite(long Id, Vector3 Floor, Vector3 Nest, Vector3 Store, Vector3 Door, Vector3 Mouth, double Radius, Vector3[] Way)
{
    public Vector3 Up => Floor.Normalized();

    /// <summary>La guarida de la entrada de la celda (i, j, k), o null.</summary>
    public static LairSite At(CaveField f, long i, long j, long k)
    {
        if (f.EntranceSite(i, j, k) is not { } site || !Grotto.MayDen(site, f.Seed) || f.GrottoOf(site) is not { HasDen: true } g) return null;
        return Of(f, g, ((i + 512) << 20) | ((j + 512) << 10) | (k + 512));
    }

    static LairSite Of(CaveField f, Grotto g, long id)
    {
        Vector3 at(Vector3 p) => f.SwayOf(g, p);
        // De la boca a la puerta, y por el pasillo al nido.
        var way = new List<Vector3>();
        var door = at(g.DenDoor);
        var path = f.PathOf(g);
        int near = 0;
        for (int n = 1; n < path.Length; n++) if (path[n].DistanceTo(door) < path[near].DistanceTo(door)) near = n;
        for (int n = 0; n <= near; n++) way.Add(path[n]);
        way.Add(door);
        for (int n = 1; n <= 4; n++) way.Add(at(g.DenDoor + (g.DenFloor - g.DenDoor) * (n / 4.0)));
        return new(id, at(g.DenFloor), at(g.DenNest), at(g.DenStore), door, way[0], g.DenRadius, way.ToArray());
    }

    /// <summary>Las guaridas con la boca a menos de [range] u de [p].</summary>
    public static List<LairSite> Near(CaveField f, Vector3 p, double range)
    {
        var found = new List<LairSite>();
        var c = p.Normalized() * f.Sea;
        long m = (long)System.Math.Ceiling(range / CaveField.EntranceCell), ci = D.Floor(c.X / CaveField.EntranceCell), cj = D.Floor(c.Y / CaveField.EntranceCell), ck = D.Floor(c.Z / CaveField.EntranceCell);
        double thick = CaveField.EntranceCell * 0.87 + 1;
        for (long i = ci - m; i <= ci + m; i++)
            for (long j = cj - m; j <= cj + m; j++)
                for (long k = ck - m; k <= ck + m; k++)
                {
                    // Solo las celdas que toca la esfera del mar.
                    double x = (i + 0.5) * CaveField.EntranceCell, y = (j + 0.5) * CaveField.EntranceCell, z = (k + 0.5) * CaveField.EntranceCell;
                    if (System.Math.Abs(System.Math.Sqrt(x * x + y * y + z * z) - f.Sea) > thick) continue;
                    if (f.EntranceSite(i, j, k) is not { } s || s.DistanceTo(c) > range) continue;
                    if (At(f, i, j, k) is { } lair) found.Add(lair);
                }
        return found;
    }
}
