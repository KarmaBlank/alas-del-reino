import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';

/// Materiales de obra y el martillo (`construccion.md` §2, §5.1). Los
/// catálogos de la fase 3 los suman (`Items.all`, `Recipes.all`).
abstract final class BuildMaterials {
  static const martillo = 'martillo';

  /// Se pica (orillas, playa, pantano): `picar.md`, `DigMaterial.clay`.
  static const arcilla = 'arcilla';
  static const sillar = 'sillar';
  static const ladrillo = 'ladrillo';
  static const teja = 'teja';
  static const adobe = 'adobe';
  static const vidrio = 'vidrio';
  static const grava = 'grava';
  static const cemento = 'cemento';

  static final List<ItemDef> all = [
    const ItemDef(martillo, 'Martillo de obra', ItemKind.tool),
    const ItemDef(arcilla, 'Arcilla', ItemKind.material),
    const ItemDef(sillar, 'Sillar', ItemKind.material),
    const ItemDef(ladrillo, 'Ladrillo', ItemKind.material),
    const ItemDef(teja, 'Teja', ItemKind.material),
    const ItemDef(adobe, 'Adobe', ItemKind.material),
    const ItemDef(vidrio, 'Vidrio', ItemKind.material),
    const ItemDef(grava, 'Grava', ItemKind.material),
    const ItemDef(cemento, 'Cemento', ItemKind.material),
  ];

  static const List<Recipe> recipes = [
    Recipe(
      result: martillo,
      ingredients: {'palo': 2, 'piedra': 2, 'fibra': 1},
      learnedBy: {'piedra'},
      group: RecipeGroup.tools,
    ),
    Recipe(
      result: grava,
      count: 3,
      ingredients: {'piedra': 1},
      learnedBy: {'piedra'},
      group: RecipeGroup.materials,
    ),
    Recipe(
      result: adobe,
      count: 2,
      ingredients: {'barro': 2, 'fibra': 1},
      learnedBy: {'barro'},
      group: RecipeGroup.materials,
    ),
    Recipe(
      result: sillar,
      ingredients: {'piedra': 2},
      learnedBy: {'piedra'},
      group: RecipeGroup.materials,
      station: Station.mason,
    ),
    Recipe(
      result: ladrillo,
      count: 2,
      ingredients: {arcilla: 2},
      learnedBy: {arcilla},
      group: RecipeGroup.materials,
      station: Station.kiln,
    ),
    Recipe(
      result: teja,
      count: 3,
      ingredients: {arcilla: 2},
      learnedBy: {arcilla},
      group: RecipeGroup.materials,
      station: Station.kiln,
    ),
    Recipe(
      result: vidrio,
      ingredients: {'arena': 2},
      learnedBy: {'arena'},
      group: RecipeGroup.materials,
      station: Station.kiln,
    ),
    Recipe(
      result: cemento,
      count: 2,
      ingredients: {'piedra': 2, 'arena': 2},
      learnedBy: {'arena'},
      group: RecipeGroup.materials,
      station: Station.kiln,
    ),
  ];
}
