import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';

/// El balde (`water.md` §12.4).
abstract final class LiquidItems {
  static const balde = 'balde';
  static const baldeAgua = 'balde_agua';

  /// Lo que lleva un balde lleno (8 celdas llenas).
  static const bucket = 512;

  /// Menos que esto en las celdas: «Hay muy poca agua».
  static const minTake = 64;

  static final List<ItemDef> all = [
    const ItemDef(balde, 'Balde', ItemKind.tool),
    const ItemDef(baldeAgua, 'Balde con agua', ItemKind.tool),
  ];

  /// A mano; se aprende al recoger cuerda.
  static const List<Recipe> recipes = [
    Recipe(
      result: balde,
      ingredients: {Items.madera: 4, Items.cuerda: 1},
      learnedBy: {Items.cuerda},
      group: RecipeGroup.tools,
    ),
  ];
}
