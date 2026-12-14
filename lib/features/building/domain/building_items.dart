import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';
import '../../creatures/domain/gear.dart';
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
    // El equipo de cualquier criatura (`fauna_por_planeta.md` §5).
    for (final g in GearItems.all)
      ItemDef(g.id, g.name, ItemKind.material, stack: 1),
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
    // Por tipo de cuerpo y las de compañera (`fauna_por_planeta.md` §5).
    Recipe(
      result: GearItems.arnesVuelo,
      ingredients: {'cuero': 3, 'cuerda': 4, pluma: 4},
      learnedBy: {'cuero'},
      group: RecipeGroup.mounts,
      station: Station.workbench,
    ),
    Recipe(
      result: GearItems.aletas,
      ingredients: {'cuero': 2, 'concha': 4, 'resina': 2},
      learnedBy: {'concha'},
      group: RecipeGroup.mounts,
      station: Station.workbench,
    ),
    Recipe(
      result: GearItems.sillaCuero,
      ingredients: {'cuero': 4, 'cuerda': 2, 'madera': 2},
      learnedBy: {'cuero'},
      group: RecipeGroup.mounts,
      station: Station.workbench,
    ),
    Recipe(
      result: GearItems.sillaViaje,
      ingredients: {'cuero': 3, 'lana': 4, 'cuerda': 2},
      learnedBy: {'lana'},
      group: RecipeGroup.mounts,
      station: Station.loom,
    ),
    Recipe(
      result: GearItems.sillaJuncos,
      ingredients: {'cana': 8, 'fibra': 6, 'cuerda': 2},
      learnedBy: {'cana'},
      group: RecipeGroup.mounts,
      station: Station.loom,
    ),
    Recipe(
      result: GearItems.testeraCorteza,
      ingredients: {'madera': 6, 'resina': 3, 'cuerda': 2},
      learnedBy: {'resina'},
      group: RecipeGroup.mounts,
      station: Station.workbench,
    ),
    Recipe(
      result: GearItems.petoEscamas,
      ingredients: {'escama': 6, 'cuero': 2, 'cuerda': 2},
      learnedBy: {'escama'},
      group: RecipeGroup.mounts,
      station: Station.workbench,
    ),
    Recipe(
      result: GearItems.cascabel,
      ingredients: {'concha': 2, cristal: 1, 'cuerda': 1},
      learnedBy: {cristal},
      group: RecipeGroup.mounts,
      station: Station.workbench,
    ),
    Recipe(
      result: GearItems.cintaRoja,
      ingredients: {'lana': 3, 'baya': 6},
      learnedBy: {'lana'},
      group: RecipeGroup.mounts,
      station: Station.loom,
    ),
    Recipe(
      result: GearItems.semillaViva,
      ingredients: {'brote': 2, 'resina': 2, cristal: 1},
      learnedBy: {'brote'},
      group: RecipeGroup.mounts,
      station: Station.workbench,
    ),
  ];
}
