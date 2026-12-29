import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';

/// Los objetos de la energía.
abstract final class EnergyItems {
  static const hilo = 'hilo_urdimbre';

  static const List<ItemDef> all = [
    ItemDef(hilo, 'Hilo de urdimbre', ItemKind.material),
  ];

  static const List<Recipe> recipes = [
    Recipe(
      result: hilo,
      count: 6,
      ingredients: {'fibra': 2, 'cristal': 1},
      learnedBy: {'cristal'},
      group: RecipeGroup.materials,
      station: Station.loom,
      seconds: 8,
    ),
  ];
}
