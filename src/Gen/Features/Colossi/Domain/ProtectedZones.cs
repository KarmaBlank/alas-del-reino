// Traducido de features/colossi/domain/protected_zones.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


/// <summary>Zonas donde un colosal no entra (`colosales.md` §1).</summary>
public static partial class ProtectedZones
{
    /// <summary>Margen alrededor de cada sitio (u).</summary>
    public const double Margin = 60.0;
    /// <summary>Radio alrededor del hogar de un legendario (u).</summary>
    public const double LegendRadius = 150.0;

    /// <summary>
    /// Del atlas: santuarios, nidos y árboles gigantes. Los asentamientos
    /// del atlas son solo lugares posibles (más de mil): las aldeas de
    /// verdad salen de [fromVillages].
    /// </summary>
    public static DartList<ProtectedZone> FromAtlas(WorldAtlas atlas)
    {
        return D.Build(new DartList<ProtectedZone>(), l1_ =>
        {
            foreach (var s in atlas.Sites)
            {
                if ((s.Kind == SiteKind.Sanctuary) || (s.Kind == SiteKind.Nest) || (s.Kind == SiteKind.GiantTree))
                {
                    l1_.Add(new ProtectedZone(s.X, s.Y, s.Z, s.Radius + Margin));
                }
            }
        });
    }

    /// <summary>De las aldeas: aldeas, ciudad, campamentos y hogares de legendarios.</summary>
    public static DartList<ProtectedZone> FromVillages(VillageWorld world)
    {
        return D.Build(new DartList<ProtectedZone>(), l2_ =>
        {
            foreach (var v in world.Villages)
            {
                l2_.Add(new ProtectedZone(v.X, v.Y, v.Z, v.Radius + Margin));
            }
            foreach (var h in world.LegendHomes)
            {
                l2_.Add(new ProtectedZone(h.X, h.Y, h.Z, LegendRadius));
            }
        });
    }
}
