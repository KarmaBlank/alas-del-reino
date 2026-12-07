import 'package:alas_del_reino/features/combat/data/zone_wall_mesh.dart';
import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:flutter_test/flutter_test.dart';

/// Presupuesto de la zona (`combate.md` §13): la pared es una malla chica
/// (el de la lógica está en `action_fight_test.dart`).
void main() {
  test('la pared es chica: ≤ 2 000 triángulos', () {
    final ring = ZoneWallMesh.ring(24, 8, List.filled(32, 0));
    expect(ring.triangles, lessThanOrEqualTo(2000));
    expect(ZoneWallMesh.sphere(24).triangles, lessThanOrEqualTo(2000));
  });

  test('recetas de la mesa: espada y arco (las flechas, a mano)', () {
    for (final id in [CombatItems.espada, CombatItems.arco]) {
      final r = Recipes.byId(id)!;
      expect(r.station, Station.workbench);
      expect(Items.isKnown(id), isTrue);
    }
    final c = Crafting()..learnFrom(Items.cuerda);
    expect(c.known, containsAll([CombatItems.espada, CombatItems.arco]));
    expect(c.learnFrom(CombatItems.arco).map((r) => r.id), contains(CombatItems.flecha));
  });
}
