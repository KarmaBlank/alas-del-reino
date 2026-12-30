#nullable disable
using Worldloom.Features.Combat.Domain;
namespace Worldloom.Features.Scenery.Domain;

public partial class SceneryObstacles
{
    /// <summary>
    /// Lo primero que clava o rompe una flecha entre [a] y [b]. Como
    /// [FirstAlong], pero de un árbol cuenta el tronco que se ve ([shape]: del
    /// id, cuánto del radio hay abajo y en la punta) y no la bola de su copa.
    /// </summary>
    public (object Key, bool Rock, double T)? ArrowAlong(Vector3 a, Vector3 b, double r, System.Func<long, (double Foot, double Top)> shape)
    {
        var seg = b - a;
        var len = seg.Length;
        var mid = (a + b) * 0.5;
        (object Key, bool Rock, double T)? best = null;
        foreach (var e in _patches.Entries)
        {
            var patch = (SceneryObstaclesPatch)(object)e.Value;
            var far = patch.Reach + r + len / 2;
            if (patch.Center.DistanceToSquared(mid) > far * far) continue;
            var f = patch.Data;
            const int st = (int)Obstacle.Stride;
            for (var i = 0; i + st <= f.Length; i += st)
            {
                var c = Vector3.Create(f[i], f[i + 1], f[i + 2]);
                var up = Vector3.Create(f[i + 3], f[i + 4], f[i + 5]);
                double wide = f[i + 6], half = f[i + 7];
                // Un árbol son dos formas con el mismo id: su tronco y su copa.
                var tree = patch.Ids != null && f[i + 8] >= 0 && i + 2 * st <= f.Length && (i / st + 1) < patch.Ids.Length && patch.Ids[i / st] == patch.Ids[i / st + 1];
                double? t = null;
                if (tree)
                {
                    var n = i + st;
                    var crown = Vector3.Create(f[n], f[n + 1], f[n + 2]);
                    var radius = wide / 0.9;
                    var (foot, top) = shape(patch.Ids[i / st]);
                    // Un poco más angosto que su radio nominal: entra en la
                    // corteza en vez de quedar junto a ella.
                    t = TrunkHit.Along(a, b, c - up * (half + radius), crown + up * (f[n + 6] * f[n + 8]), radius * foot, radius * top);
                    i = n;
                }
                else
                {
                    var reach = wide + half + r;
                    var k = len < 1e-9 ? 0 : System.Math.Clamp((c - a).Dot(seg) / (len * len), 0, 1);
                    if ((c - a - seg * k).Length2 > reach * reach) continue;
                    var steps = System.Math.Max(1, (int)System.Math.Ceiling(len / 0.05));
                    for (var s = 0; s <= steps && t == null; s++)
                        if (SceneryObstaclesLib._push(a + seg * ((double)s / steps), r, f[i], f[i + 1], f[i + 2], f[i + 3], f[i + 4], f[i + 5], wide, half, f[i + 8], RockHulls, _cutsOf(patch.Ids, f, i)) is not null)
                            t = (double)s / steps;
                }
                if (t is { } at && (best is null || at < best.Value.T)) best = (e.Key, f[i + 8] < 0, at);
            }
        }
        return best;
    }
}
