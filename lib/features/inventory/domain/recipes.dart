import 'inventory.dart';
import 'item_catalog.dart';

/// Dónde se hace una receta (`recursos.md` §7.1).
enum Station { hand, campfire }

/// Grupos del crafteo (pestañas, §8.2).
enum RecipeGroup { tools, fire, materials, rest }

/// Una receta: datos puros, la UI solo la muestra.
class Recipe {
  const Recipe({
    required this.result,
    required this.ingredients,
    required this.learnedBy,
    required this.group,
    this.count = 1,
    this.station = Station.hand,
  });

  final String result;
  final int count;
  final Map<String, int> ingredients;
  final Station station;
  final RecipeGroup group;

  /// Recoger por primera vez cualquiera de estos objetos la enseña.
  final Set<String> learnedBy;

  String get id => result;
}

/// Las recetas de la fase 3 (§7.1).
abstract final class Recipes {
  static const List<Recipe> all = [
    Recipe(
      result: Items.hacha,
      ingredients: {Items.palo: 3, Items.pedernal: 2, Items.fibra: 2},
      learnedBy: {Items.pedernal},
      group: RecipeGroup.tools,
    ),
    Recipe(
      result: Items.cuerda,
      ingredients: {Items.fibra: 3},
      learnedBy: {Items.fibra},
      group: RecipeGroup.materials,
    ),
    Recipe(
      result: Items.antorcha,
      ingredients: {Items.palo: 1, Items.fibra: 2},
      learnedBy: {Items.palo, Items.fibra},
      group: RecipeGroup.fire,
    ),
    Recipe(
      result: Items.fogata,
      ingredients: {Items.piedra: 5, Items.madera: 3},
      learnedBy: {Items.madera, Items.piedra},
      group: RecipeGroup.fire,
    ),
    Recipe(
      result: Items.lecho,
      ingredients: {Items.madera: 4, Items.hoja: 10, Items.cuerda: 2},
      learnedBy: {Items.hoja},
      group: RecipeGroup.rest,
    ),
  ];

  static Recipe? byId(String id) {
    for (final r in all) {
      if (r.id == id) return r;
    }
    return null;
  }
}

/// Qué recetas conoce el jugador y cómo se fabrican (§7.2).
class Crafting {
  Crafting([Set<String>? known]) : known = known ?? {};

  /// Ids de las recetas conocidas.
  final Set<String> known;

  /// Al recoger [item]: devuelve las recetas nuevas que enseña.
  List<Recipe> learnFrom(String item) {
    final fresh = <Recipe>[];
    for (final r in Recipes.all) {
      if (!known.contains(r.id) && r.learnedBy.contains(item)) {
        known.add(r.id);
        fresh.add(r);
      }
    }
    return fresh;
  }

  List<Recipe> get knownRecipes =>
      [for (final r in Recipes.all) if (known.contains(r.id)) r];

  /// Le alcanzan los materiales.
  static bool hasIngredients(Recipe r, Inventory inv) =>
      r.ingredients.entries.every((e) => inv.count(e.key) >= e.value);

  /// Está en la estación que pide.
  static bool atStation(Recipe r, {required bool nearCampfire}) =>
      r.station == Station.hand || nearCampfire;

  static bool canCraft(Recipe r, Inventory inv, {required bool nearCampfire}) =>
      hasIngredients(r, inv) && atStation(r, nearCampfire: nearCampfire);

  /// Fabrica una vez: quita los ingredientes y suma el resultado.
  /// Devuelve lo que no cupo (cae al suelo junto al jugador), o null si no
  /// se pudo fabricar.
  static int? craft(Recipe r, Inventory inv, {required bool nearCampfire}) {
    if (!canCraft(r, inv, nearCampfire: nearCampfire)) return null;
    for (final e in r.ingredients.entries) {
      inv.remove(e.key, e.value);
    }
    return inv.add(r.result, r.count);
  }
}
