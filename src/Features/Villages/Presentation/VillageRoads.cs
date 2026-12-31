#nullable disable
using Worldloom.Features.Building.Domain;
using Worldloom.Features.Building.Presentation;
namespace Worldloom.Features.Villages.Presentation;

/// <summary>
/// Las calles y la plaza del asentamiento más cercano, para que la hierba no crezca
/// encima (`aldeas_y_liga.md` §19.6). Se arma una vez por asentamiento.
/// </summary>
public sealed class VillageRoads
{
    /// <summary>Desde dónde se buscan (u), y qué parte del ancho queda sin hierba: en la orilla se mete un poco.</summary>
    const double Far = 140, Bare = 0.86;
    Domain.Village _last;
    FolkRoads _roads;

    public FolkRoads Near(Domain.VillageWorld world, double radius, Vector3 at)
    {
        Domain.Village best = null;
        double near = Far;
        foreach (var v in world?.Villages ?? new DartList<Domain.Village>())
        {
            if (v.PlazaGround is null && (v.Streets.IsEmpty || v.StreetWidth <= 0)) continue;
            double r = radius + v.Ground, x = v.X * r - at.X, y = v.Y * r - at.Y, z = v.Z * r - at.Z, d = System.Math.Sqrt(x * x + y * y + z * z);
            if (d < near) (best, near) = (v, d);
        }
        if (ReferenceEquals(best, _last)) return _roads;
        _last = best;
        return _roads = best is null ? null : Of(best, radius);
    }

    static FolkRoads Of(Domain.Village v, double radius)
    {
        var parts = new List<(Vector3, Vector3, Vector3)>();
        var (e1, e2) = v.Basis;
        foreach (var l in v.Streets)
        {
            for (var i = 0; i + 5 < l.Length; i += 3)
            {
                double du = (l[i + 3] - l[i]) / 2.0, dv = (l[i + 4] - l[i + 1]) / 2.0, len = System.Math.Sqrt(du * du + dv * dv);
                if (len < 1e-6) continue;
                double k = v.StreetWidth / 2 * Bare / len;
                parts.Add((v.At(l[i] + du, l[i + 1] + dv, radius) * (radius + (l[i + 2] + l[i + 5]) / 2.0),
                    e1 * du + e2 * dv, e1 * (-dv * k) + e2 * (du * k)));
            }
        }
        const double plaza = 2.5 * Domain.FolkHouses.C;
        if (v.PlazaGround is not null) parts.Add((v.Direction * (radius + v.Ground), e1 * plaza, e2 * plaza));
        return new(new BaseFrame(v.Direction * (radius + v.Ground), v.Direction), parts);
    }
}
