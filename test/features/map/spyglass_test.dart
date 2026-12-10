import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/map/domain/map_items.dart';
import 'package:alas_del_reino/features/map/domain/spy_ray.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  const r = 12500.0;

  group('rayo del catalejo (mapa_y_marcas.md §6.2)', () {
    // Un planeta liso con una loma de 40 u en +X.
    double ground(Vector3 d) =>
        r + 40 * (d.x > 0.999 ? (d.x - 0.999) / 0.001 : 0).clamp(0, 1);

    test('mirando abajo da en el suelo, a la distancia justa', () {
      final eye = Vector3(0, r + 10, 0);
      final view = Vector3(0, -1, 1)..normalize();
      final hit = spyRay(eye, view, (_) => r)!;
      expect(hit.length, closeTo(r, 1e-3));
      // Baja 10 u en 45°: ~14 u adelante.
      expect(hit.distanceTo(eye), closeTo(14.14, 0.1));
    });

    test('mirando al cielo no da en nada', () {
      final eye = Vector3(0, r + 10, 0);
      expect(spyRay(eye, Vector3(0, 1, 0), (_) => r), isNull);
    });

    test('lejos (>4000 u) no da en nada', () {
      final eye = Vector3(0, r + 2000, 0);
      final view = Vector3(0, -0.2, 1)..normalize();
      expect(spyRay(eye, view, (_) => r, reach: 4000), isNull);
    });

    test('da en la loma antes que en el suelo de atrás', () {
      // Desde arriba del polo +Y hacia +X, rasante: la loma de +X ataja.
      final eye = Vector3(r * 0.04, r + 5, 0);
      final target = Vector3(1, 0.035, 0)..normalize();
      final view = (target * (r + 30) - eye)..normalize();
      final hit = spyRay(eye, view, ground, reach: 20000);
      expect(hit, isNotNull);
    });
  });

  test('el catalejo: herramienta, con receta temprana a mano', () {
    final def = Items.of(MapItems.catalejo);
    expect(def.kind, ItemKind.tool);
    expect(Items.isKnown(MapItems.catalejo), isTrue);
    final recipe = Recipes.byId(MapItems.catalejo)!;
    expect(recipe.station, Station.hand);
    expect(recipe.ingredients,
        {Items.resina: 2, Items.madera: 2, Items.cuerda: 1});
    expect(recipe.learnedBy, contains(Items.resina));
  });
}
