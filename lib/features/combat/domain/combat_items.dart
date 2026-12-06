import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';

/// Objetos y recetas de la fase 6 (`combate.md` §8). La mesa de trabajo es
/// de la fase 9 (`construccion.md`); aquí solo lo que se hace en ella.
/// Los catálogos de la fase 3 los suman (`Items.all`, `Recipes.all`).
abstract final class CombatItems {
  static const espada = 'espada';
  static const arco = 'arco';
  static const flecha = 'flecha';

  /// Lo que deja a veces una victoria (§6.4); la pluma es de la fase 8.
  static const escama = 'escama';
  static const pluma = 'pluma';

  static const List<ItemDef> all = [
    ItemDef(espada, 'Espada de madera dura', ItemKind.tool),
    ItemDef(arco, 'Arco', ItemKind.tool),
    ItemDef(flecha, 'Flecha', ItemKind.material),
    ItemDef(escama, 'Escama', ItemKind.material),
  ];

  /// Se aprenden al tener cuerda (espada y arco) y con el arco (flechas).
  static const List<Recipe> recipes = [
    Recipe(
      result: espada,
      ingredients: {Items.madera: 3, Items.pedernal: 2, Items.cuerda: 1},
      learnedBy: {Items.cuerda},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
    Recipe(
      result: arco,
      ingredients: {Items.palo: 3, Items.cuerda: 3, Items.resina: 1},
      learnedBy: {Items.cuerda},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
    Recipe(
      result: flecha,
      count: 4,
      ingredients: {Items.palo: 1, Items.pedernal: 1, Items.hoja: 2},
      learnedBy: {arco},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
  ];
}
