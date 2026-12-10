import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';
import 'mount_gear.dart';
import 'plants.dart';
import 'travel.dart';

/// Objetos y recetas de la fase 9 (`construccion.md` §7, §8, §10). Los
/// catálogos de la fase 3 los suman (`Items.all`, `Recipes.all`).
abstract final class BuildingItems {
  static const cristal = 'cristal';
  static const pluma = 'pluma';

  /// La pluma ya la define la fase 8 (caza); aquí solo lo que es nuevo.
  static final List<ItemDef> all = [
    const ItemDef(cristal, 'Cristal', ItemKind.material),
    const ItemDef(TravelRules.crystal, 'Cristal de viaje', ItemKind.material,
        stack: 20),
    const ItemDef(GearItems.silla, 'Silla de montura', ItemKind.material,
        stack: 1),
    const ItemDef(GearItems.alforjas, 'Alforjas', ItemKind.material, stack: 1),
    const ItemDef(GearItems.amuletoSaciedad, 'Amuleto de saciedad',
        ItemKind.material, stack: 1),
    const ItemDef(GearItems.amuletoAliento, 'Amuleto de aliento',
        ItemKind.material, stack: 1),
    const ItemDef(GearItems.amuletoPlaneo, 'Amuleto de planeo',
        ItemKind.material, stack: 1),
    for (final p in Plants.all) ...[
      ItemDef(p.seed, _seedName(p), ItemKind.material),
      ItemDef(p.crop, p.name, ItemKind.food),
    ],
  ];

  static String _seedName(PlantDef p) {
    final first = p.name.split(' ').first.toLowerCase();
    return switch (p.id) {
      'helecho_dulce' || 'seta_reloj' => 'Espora de $first',
      'cebolla_cobre' => 'Bulbo de cebolla',
      _ => 'Semilla de $first',
    };
  }

  /// Recetas de la mesa de trabajo.
  static const List<Recipe> recipes = [
    Recipe(
      result: TravelRules.crystal,
      ingredients: {cristal: 1, pluma: 2, 'resina': 1},
      learnedBy: {cristal, pluma},
      group: RecipeGroup.travel,
      station: Station.workbench,
    ),
    Recipe(
      result: GearItems.silla,
      ingredients: {'madera': 3, 'cuerda': 3, 'fibra': 4},
      learnedBy: {'cuerda'},
      group: RecipeGroup.mounts,
      station: Station.workbench,
    ),
    Recipe(
      result: GearItems.alforjas,
      ingredients: {'fibra': 8, 'cuerda': 4, 'hoja': 6},
      learnedBy: {'cuerda'},
      group: RecipeGroup.mounts,
      // Se tejen (`estaciones.md` §2).
      station: Station.loom,
    ),
    Recipe(
      result: GearItems.amuletoSaciedad,
      ingredients: {'resina': 2, cristal: 1, 'baya': 5},
      learnedBy: {cristal},
      group: RecipeGroup.mounts,
      station: Station.workbench,
    ),
    Recipe(
      result: GearItems.amuletoAliento,
      ingredients: {'resina': 2, cristal: 1, pluma: 2},
      learnedBy: {cristal},
      group: RecipeGroup.mounts,
      station: Station.workbench,
    ),
    Recipe(
      result: GearItems.amuletoPlaneo,
      ingredients: {'resina': 2, cristal: 1, 'hoja': 6},
      learnedBy: {cristal},
      group: RecipeGroup.mounts,
      station: Station.workbench,
    ),
  ];
}
