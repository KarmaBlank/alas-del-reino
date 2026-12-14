import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';

/// Objetos y recetas de la granja (`granja.md` §4.1, §5.4, §8). Los
/// catálogos de la fase 3 los suman (`Items.all`, `Recipes.all`).
abstract final class FarmItems {
  static const azada = 'azada';
  static const regadera = 'regadera';
  static const jaula = 'jaula';
  static const dardo = 'dardo_sueno';
  static const lana = 'lana';
  static const leche = 'leche';
  static const trufa = 'trufa';

  /// El lazo (`fauna_por_planeta.md` §3): atas a un animal y lo llevas.
  static const lazo = 'lazo_ganado';

  /// Un animal de granja cargado (`animal_<especie>`), de a 1.
  static String animal(String species) => 'animal_$species';

  /// La especie de un objeto animal (null si no lo es).
  static String? speciesOf(String item) =>
      item.startsWith('animal_') ? item.substring(7) : null;

  /// Nombres de los animales cargados (los pone `FarmAnimals`, sin
  /// depender de él: «Gallina (dormida)»).
  static const _animalNames = {
    'gallina': 'Gallina de monte (dormida)',
    'oveja': 'Oveja de pradera (dormida)',
    'cabra': 'Cabra de risco (dormida)',
    'cerdo': 'Cerdo trufero (dormido)',
    'uro': 'Uro (dormido)',
    'ciervo': 'Ciervo (dormido)',
  };

  static final List<ItemDef> all = [
    const ItemDef(azada, 'Azada', ItemKind.tool),
    const ItemDef(regadera, 'Regadera', ItemKind.tool),
    const ItemDef(jaula, 'Jaula', ItemKind.material, stack: 5),
    const ItemDef(dardo, 'Dardo de sueño', ItemKind.material, stack: 30),
    const ItemDef(lana, 'Lana', ItemKind.material),
    const ItemDef(leche, 'Leche', ItemKind.food, stack: 20),
    const ItemDef(trufa, 'Trufa', ItemKind.food, stack: 20),
    const ItemDef(lazo, 'Lazo', ItemKind.tool),
    for (final e in _animalNames.entries)
      ItemDef(animal(e.key), e.value, ItemKind.material, stack: 1),
  ];

  static const List<Recipe> recipes = [
    Recipe(
      result: azada,
      ingredients: {'palo': 2, 'piedra': 2, 'cuerda': 1},
      learnedBy: {'cuerda'},
      group: RecipeGroup.tools,
    ),
    Recipe(
      result: regadera,
      ingredients: {'madera': 3, 'resina': 1, 'cuerda': 1},
      learnedBy: {'resina'},
      group: RecipeGroup.tools,
    ),
    Recipe(
      result: lazo,
      ingredients: {'cuerda': 1, 'fibra': 2},
      learnedBy: {'cuerda'},
      group: RecipeGroup.tools,
    ),
    Recipe(
      result: jaula,
      ingredients: {'palo': 8, 'cuerda': 3},
      learnedBy: {'cuerda'},
      group: RecipeGroup.tools,
    ),
    Recipe(
      result: dardo,
      count: 3,
      ingredients: {'palo': 1, 'pluma': 1, 'baya': 2},
      learnedBy: {'pluma'},
      group: RecipeGroup.tools,
    ),
    // La lana (§8): rinde más que la fibra.
    Recipe(
      key: 'cuerda_lana',
      result: 'cuerda',
      count: 2,
      ingredients: {lana: 1},
      learnedBy: {lana},
      group: RecipeGroup.materials,
      // Se hila en el telar (`estaciones.md` §2).
      station: Station.loom,
    ),
    Recipe(
      key: 'alforjas_lana',
      result: 'alforjas',
      ingredients: {lana: 4, 'cuerda': 2, 'cuero': 1},
      learnedBy: {lana},
      group: RecipeGroup.mounts,
      station: Station.loom,
    ),
  ];
}
