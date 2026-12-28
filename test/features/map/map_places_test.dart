import 'package:alas_del_reino/features/map/domain/map_places.dart';
import 'package:alas_del_reino/features/villages/domain/culture.dart';
import 'package:alas_del_reino/features/villages/domain/village.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `mapa_y_marcas.md` §5.3.
void main() {
  Village village(int id, VillageKind kind) => Village(
    id: id,
    name: 'Lugar$id',
    kind: kind,
    culture: CultureId.values.first,
    continentId: 0,
    x: 1,
    y: 0,
    z: 0,
    ground: 0,
    radius: 10,
    buildings: const [],
    people: const [],
    level: 1,
  );
  final all = [
    village(0, VillageKind.ruin),
    village(1, VillageKind.town),
    village(2, VillageKind.metropolis),
    village(3, VillageKind.hamlet),
    village(4, VillageKind.camp),
  ];

  test('nada se anota antes de entrar', () {
    expect(
      MapPlaces.of(villages: all, visited: {}, shrines: const []),
      isEmpty,
    );
  });

  test('al entrar, solo los importantes, del más al menos', () {
    final got = MapPlaces.of(
      villages: all,
      visited: {0, 1, 2, 3, 4},
      shrines: [Vector3(0, 500, 0)],
    );
    expect(got.map((p) => p.kind), [
      MapPlaceKind.ciudad,
      MapPlaceKind.pueblo,
      MapPlaceKind.ruina,
      MapPlaceKind.santuario,
    ]);
    expect(got[2].name, 'Ruinas de Lugar0');
    expect(got.last.dir.length, closeTo(1, 1e-9));
  });
}
