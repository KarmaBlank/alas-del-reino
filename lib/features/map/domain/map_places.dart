import 'package:vector_math/vector_math.dart';

import '../../villages/domain/village.dart';

/// Los lugares importantes que el mapa grande anota solo
/// (`mapa_y_marcas.md` §5.3), de más a menos importante.
enum MapPlaceKind { ciudad, pueblo, ruina, santuario }

/// Un lugar donde ya entraste: dónde (dirección unitaria), qué es y cómo
/// se llama (vacío: sin nombre).
class MapPlace {
  const MapPlace(this.kind, this.dir, [this.name = '']);
  final MapPlaceKind kind;
  final Vector3 dir;
  final String name;
}

abstract final class MapPlaces {
  /// Qué es [v] en el mapa, o null si no se anota: los caseríos y los
  /// campamentos, si te interesan, los marcas tú.
  static MapPlaceKind? kindOf(VillageKind v) => switch (v) {
    VillageKind.city || VillageKind.metropolis => MapPlaceKind.ciudad,
    VillageKind.village || VillageKind.town => MapPlaceKind.pueblo,
    VillageKind.ruin => MapPlaceKind.ruina,
    VillageKind.hamlet || VillageKind.camp => null,
  };

  /// Solo donde ya entraste: los asentamientos de [visited] y los
  /// santuarios despiertos ([shrines], sus pies).
  static List<MapPlace> of({
    required Iterable<Village> villages,
    required Set<int> visited,
    required Iterable<Vector3> shrines,
  }) => [
    for (final v in villages)
      if (visited.contains(v.id))
        if (kindOf(v.kind) case final kind?)
          MapPlace(
            kind,
            v.direction,
            kind == MapPlaceKind.ruina ? 'Ruinas de ${v.name}' : v.name,
          ),
    for (final s in shrines) MapPlace(MapPlaceKind.santuario, s.normalized()),
  ]..sort((a, b) => a.kind.index.compareTo(b.kind.index));
}
