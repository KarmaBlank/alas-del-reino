import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';

/// El catalejo (`mapa_y_marcas.md` §6.1). Los catálogos lo suman
/// (`Items.all`, `Recipes.all`).
abstract final class MapItems {
  static const catalejo = 'catalejo';

  static final List<ItemDef> all = [
    const ItemDef(catalejo, 'Catalejo', ItemKind.tool),
  ];

  static const List<Recipe> recipes = [
    // Temprano (sesión de recursos, 2026-12-09): resina 2 (lente de
    // resina pulida) + madera 2 + cuerda 1, a mano; se aprende al
    // recoger resina.
    Recipe(
      result: catalejo,
      ingredients: {Items.resina: 2, Items.madera: 2, Items.cuerda: 1},
      learnedBy: {Items.resina},
      group: RecipeGroup.travel,
    ),
  ];
}
