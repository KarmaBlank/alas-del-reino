import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';

/// El metal y la tela de las estaciones (`estaciones.md` §2). Los
/// catálogos de la fase 3 los suman (`Items.all`, `Recipes.all`).
abstract final class MetalItems {
  /// Las menas que da el pico (`picar.md` §14).
  static const menaCobre = 'mena_cobre';
  static const menaHierro = 'mena_hierro';

  static const lingoteCobre = 'lingote_cobre';
  static const lingoteHierro = 'lingote_hierro';
  static const tela = 'tela';
  static const hachaHierro = 'hacha_hierro';
  static const picoHierro = 'pico_hierro';

  static const List<ItemDef> all = [
    ItemDef(menaCobre, 'Mena de cobre', ItemKind.material),
    ItemDef(menaHierro, 'Mena de hierro', ItemKind.material),
    ItemDef(lingoteCobre, 'Lingote de cobre', ItemKind.material),
    ItemDef(lingoteHierro, 'Lingote de hierro', ItemKind.material),
    ItemDef(tela, 'Tela', ItemKind.material),
    ItemDef(hachaHierro, 'Hacha de hierro', ItemKind.tool),
    ItemDef(picoHierro, 'Pico de hierro', ItemKind.tool),
  ];

  static const List<Recipe> recipes = [
    Recipe(
      result: lingoteCobre,
      ingredients: {menaCobre: 2},
      learnedBy: {menaCobre},
      group: RecipeGroup.materials,
      station: Station.kiln,
      seconds: 10,
    ),
    Recipe(
      result: lingoteHierro,
      ingredients: {menaHierro: 2, 'madera': 1},
      learnedBy: {menaHierro},
      group: RecipeGroup.materials,
      station: Station.kiln,
      seconds: 12,
    ),
    Recipe(
      result: tela,
      ingredients: {'lana': 2},
      learnedBy: {'lana'},
      group: RecipeGroup.materials,
      station: Station.loom,
    ),
    Recipe(
      result: hachaHierro,
      ingredients: {lingoteHierro: 2, 'palo': 2, 'cuero': 1},
      learnedBy: {lingoteHierro},
      group: RecipeGroup.tools,
      station: Station.anvil,
      seconds: 14,
    ),
    Recipe(
      result: picoHierro,
      ingredients: {lingoteHierro: 3, 'palo': 2, 'cuero': 1},
      learnedBy: {lingoteHierro},
      group: RecipeGroup.tools,
      station: Station.anvil,
      seconds: 16,
    ),
  ];
}

/// Cuánto rinde cada herramienta de golpe (`estaciones.md` §2.1).
abstract final class ToolPower {
  /// Un golpe de hierro vale tanto como esto de piedra.
  static const iron = 1.6;

  /// Cuánto más ancho es el cráter del pico de hierro (`picar.md`).
  static const ironCrater = 1.25;

  static const axes = {Items.hacha, MetalItems.hachaHierro};
  static const picks = {'pico_piedra', MetalItems.picoHierro};

  static bool isAxe(String? id) => axes.contains(id);
  static bool isPick(String? id) => picks.contains(id);

  /// Lo que vale un golpe con [id] en la mano.
  static double of(String? id) =>
      id == MetalItems.hachaHierro || id == MetalItems.picoHierro ? iron : 1;

  /// Golpes de [id] para lo que pide [need] golpes de piedra.
  static int hitsWith(String? id, int need) => (need / of(id) - 1e-9).ceil();
}
