import '../../planet/domain/world_atlas.dart';
import '../../villages/domain/village_planner.dart';
import 'terrain_cost_map.dart';

/// Zonas donde un colosal no entra (`colosales.md` §1).
abstract final class ProtectedZones {
  /// Margen alrededor de cada sitio (u).
  static const margin = 60.0;

  /// Radio alrededor del hogar de un legendario (u).
  static const legendRadius = 150.0;

  /// Del atlas: santuarios, nidos y árboles gigantes. Los asentamientos
  /// del atlas son solo lugares posibles (más de mil): las aldeas de
  /// verdad salen de [fromVillages].
  static List<ProtectedZone> fromAtlas(WorldAtlas atlas) => [
    for (final s in atlas.sites)
      if (s.kind == SiteKind.sanctuary ||
          s.kind == SiteKind.nest ||
          s.kind == SiteKind.giantTree)
        ProtectedZone(s.x, s.y, s.z, s.radius + margin),
  ];

  /// De las aldeas: aldeas, ciudad, campamentos y hogares de legendarios.
  static List<ProtectedZone> fromVillages(VillageWorld world) => [
    for (final v in world.villages)
      ProtectedZone(v.x, v.y, v.z, v.radius + margin),
    for (final h in world.legendHomes)
      ProtectedZone(h.x, h.y, h.z, legendRadius),
  ];
}
