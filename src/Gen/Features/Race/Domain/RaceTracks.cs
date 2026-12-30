// Traducido de features/race/domain/race_tracks.dart.
#nullable disable
namespace Worldloom.Features.Race.Domain;


/// <summary>
/// Una pista del mundo: dónde está su poste (o muelle) y hacia dónde
/// sale (`carreras_tierra_agua.md` §3). El circuito se arma aparte, con
/// [TerrainCourse.build].
/// </summary>
public partial class RaceTrack
{
    /// <summary>Estable: sitio × 2 (+1 si es de agua).</summary>
    public readonly long Id;
    public readonly long SiteId;
    public readonly RaceKind Kind;
    /// <summary>Dirección unitaria de la salida (el poste o el muelle).</summary>
    public readonly Vector3 Start;
    public readonly Vector3 Forward;

    public RaceTrack(long id, long siteId, RaceKind kind, Vector3 start, Vector3 forward)
    {
        this.Id = id;
        this.SiteId = siteId;
        this.Kind = kind;
        this.Start = start;
        this.Forward = forward;
    }

    public string Name
    {
        get => (Kind == RaceKind.Water) ? "Pista de agua" : "Pista de tierra";
    }
}

/// <summary>Las pistas que salen de los sitios `track` del atlas (§3).</summary>
public static partial class RaceTracks
{
    /// <summary>Hasta dónde se busca agua honda para el muelle (u).</summary>
    public const double WaterReach = 400.0;
    public const double _golden = 2.399963229728653;
    /// <summary>Hasta dónde se corre el poste para quedar en tierra firme (u).</summary>
    public const double LandReach = 200.0;
    /// <summary>
    /// Agua honda alrededor del muelle: un disco de este radio (u). Así no
    /// sale de una laguna chica de los llanos.
    /// </summary>
    public const double RoomRadius = 60.0;

    /// <summary>
    /// Las pistas de los sitios `track` a ≤ [range] u de [dir] (todos si
    /// [dir] es null).
    /// </summary>
    public static DartList<RaceTrack> Near(WorldAtlas atlas, CourseGround ground, Vector3 dir = null, double range = double.PositiveInfinity)
    {
        IEnumerable<Site> sites = (dir is null) ? (IEnumerable<Site>)(atlas.Sites.Where((Site s) => s.Kind == SiteKind.Track)) : (IEnumerable<Site>)(atlas.SitesNear(dir, range, kinds: DartSet<SiteKind>.Of(new SiteKind[] { SiteKind.Track })));
        return D.Build(new DartList<RaceTrack>(), l1_ =>
        {
            foreach (var s in sites)
            {
                l1_.AddAll(OfSite(s, ground));
            }
        });
    }

    /// <summary>La de tierra del sitio y, si hay agua honda cerca, la de agua.</summary>
    public static DartList<RaceTrack> OfSite(Site s, CourseGround ground)
    {
        var up = Vector3.Create(s.X, s.Y, s.Z);
        up.Normalize();
        var (e1, e2) = _basis(up);
        double a = s.Id * _golden;
        var forward = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
        // Los sitios de la costa caen a veces en el bajo: el poste va a la
        // tierra firme más cercana.
        var post = NearestLand(up, ground);
        var @out = D.Build(new DartList<RaceTrack>(), l2_ =>
        {
            if (post is not null)
            {
                l2_.Add(new RaceTrack(id: s.Id * 2, siteId: s.Id, kind: RaceKind.Land, start: post, forward: forward));
            }
        });
        var water = NearestWater(up, ground);
        if (water is not null)
        {
            // Corre a lo largo de la costa: de costado a la dirección del agua.
            var toWater = water - (up * water.Dot(up));
            Vector3 along = (toWater.Length2 > 1e-14) ? up.Cross(toWater.Normalized()) : forward;
            @out.Add(new RaceTrack(id: s.Id * 2 + 1, siteId: s.Id, kind: RaceKind.Water, start: water, forward: D.Also(along, o3_ => { o3_.Normalize(); })));
        }
        return @out;
    }

    /// <summary>
    /// [up] si es tierra firme (≥ [TerrainCourse.minLand] sobre el mar, sin
    /// lago); si no, la más cercana a ≤ [landReach] u, o null.
    /// </summary>
    public static Vector3 NearestLand(Vector3 up, CourseGround ground)
    {
        bool dry(Vector3 p)
        {
            (double Height, double? Water) q = ground.Probe(p);
            return (q.Water is null) && q.Height >= TerrainCourse.MinLand + 1L;
        }
        if (dry(up))
        {
            return up;
        }
        var (e1, e2) = _basis(up);
        for (double d = 20.0; d <= LandReach; d += 20L)
        {
            for (long k = 0; k < 12; k++)
            {
                double a = (k * System.Math.PI) / 6L;
                var p = (up + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * (d / ground.Radius)));
                p.Normalize();
                if (dry(p))
                {
                    return p;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// El agua honda más cercana a ≤ [waterReach] u de [up] con lugar para
    /// correr (un disco de [roomRadius] u, todo de ≥
    /// [TerrainCourse.minDepth] de hondo), o null.
    /// </summary>
    public static Vector3 NearestWater(Vector3 up, CourseGround ground)
    {
        var (e1, e2) = _basis(up);
        bool deep(Vector3 p)
        {
            (double Height, double? Water) q = ground.Probe(p);
            double? w = q.Water;
            return (w is not null) && w.Value - q.Height >= TerrainCourse.MinDepth;
        }
        for (double d = 30.0; d <= WaterReach; d += 30L)
        {
            for (long k = 0; k < 12; k++)
            {
                double a = (k * System.Math.PI) / 6L;
                var p = (up + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * (d / ground.Radius)));
                p.Normalize();
                if (!deep(p))
                {
                    continue;
                }
                var (f1, f2) = _basis(p);
                bool room = true;
                for (long j = 0; j < 8 && room; j++)
                {
                    double b = (j * System.Math.PI) / 4L;
                    var q = (p + (((f1 * System.Math.Cos(b)) + (f2 * System.Math.Sin(b))) * (RoomRadius / ground.Radius)));
                    q.Normalize();
                    if (!deep(q))
                    {
                        room = false;
                    }
                }
                if (room)
                {
                    return p;
                }
            }
        }
        return null;
    }

    public static (Vector3, Vector3) _basis(Vector3 up)
    {
        Vector3 helper = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = up.Cross(helper);
        e1.Normalize();
        var e2 = up.Cross(e1);
        e2.Normalize();
        return (e1, e2);
    }
}
