import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';
import 'cooking.dart';

/// Recetas de la fase 8 (`pesca_y_cocina.md` §4.1, §3.5 y §6.1): caña,
/// trampa y platos. Viven aquí para no chocar con otras fases en
/// `recipes.dart`, que solo las suma.
abstract final class Fase8Recipes {
  static final List<Recipe> all = [
    const Recipe(
      result: Items.cana,
      ingredients: {Items.palo: 3, Items.cuerda: 2},
      learnedBy: {Items.cuerda},
      group: RecipeGroup.tools,
    ),
    const Recipe(
      result: Items.trampa,
      ingredients: {Items.palo: 4, Items.cuerda: 2, Items.piedra: 2},
      learnedBy: {Items.cuerda},
      group: RecipeGroup.tools,
    ),
    for (final d in Dishes.all)
      Recipe(
        result: d.id,
        ingredients: d.ingredients,
        learnedBy: d.learnedBy,
        group: RecipeGroup.cooking,
        station: Station.campfire,
      ),
  ];
}
