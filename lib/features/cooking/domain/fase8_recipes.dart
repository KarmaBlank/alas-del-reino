import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';
import 'cooking.dart';

/// Recetas de la fase 8 (`pesca_y_cocina.md` §4.1, §3.5 y §6.4): caña,
/// trampa y la olla. Viven aquí para no chocar con otras fases en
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
    // Los platos no se fabrican: se cocinan con las manos en la fogata
    // (§6.3, §6.4). La olla sí.
    const Recipe(
      result: Items.olla,
      ingredients: {Items.piedra: 5},
      learnedBy: {Items.carne, Items.hueso, Items.huevo, Dishes.fishTag},
      group: RecipeGroup.cooking,
    ),
    // La harina (`fauna_por_planeta.md` §4): trigo molido en la mesa.
    const Recipe(
      result: Dishes.harina,
      ingredients: {'trigo_dorado': 2},
      learnedBy: {'trigo_dorado'},
      group: RecipeGroup.cooking,
      station: Station.workbench,
    ),
  ];
}
