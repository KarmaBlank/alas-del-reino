import '../../belts/domain/belt_rules.dart';
import '../../creatures/domain/mount_class.dart';
import '../../building/domain/build_materials.dart';
import '../../building/domain/building_items.dart';
import '../../combat/domain/combat_items.dart';
import '../../cooking/domain/cooking.dart';
import '../../cooking/domain/fase8_recipes.dart';
import '../../digging/domain/dig_materials.dart';
import '../../farm/domain/farm_items.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../liquid/domain/liquid_items.dart';
import '../../map/domain/map_items.dart';
import '../../energy/domain/energy_items.dart';
import '../../stations/domain/metal_items.dart';
import 'inventory.dart';
import 'item_catalog.dart';

/// Dónde se hace una receta (`recursos.md` §7.1; la mesa de trabajo es de
/// la fase 9; el horno y la mesa de cantero, de `construccion.md` §5.1;
/// el telar y el yunque, de `estaciones.md` §1).
enum Station { hand, campfire, workbench, kiln, mason, loom, anvil, woodpile }

/// Grupos del crafteo (pestañas, §8.2).
enum RecipeGroup { tools, fire, materials, rest, mounts, travel, cooking }

/// Una receta: datos puros, la UI solo la muestra.
class Recipe {
  const Recipe({
    required this.result,
    required this.ingredients,
    required this.learnedBy,
    required this.group,
    this.count = 1,
    this.station = Station.hand,
    this.key,
    this.seconds,
    this.fuel,
  });

  final String result;
  final int count;
  final Map<String, int> ingredients;
  final Station station;
  final RecipeGroup group;

  /// Recoger por primera vez cualquiera de estos objetos la enseña.
  final Set<String> learnedBy;

  /// Id propio cuando hay otra receta del mismo resultado (la cuerda de
  /// lana, `granja.md` §8); si no, el id es el resultado.
  final String? key;

  String get id => key ?? result;

  /// Segundos por unidad en su estación (`estaciones.md` §2); null: lo
  /// de la estación.
  final double? seconds;

  /// Calor por unidad (`progresion_y_automatizacion.md` §2); null: el de
  /// la estación (1 en el horno, `Fuel.needOf`).
  final double? fuel;
}

/// Las recetas de la fase 3 (§7.1) y de la fase 8 (`pesca_y_cocina.md`
/// §4.1, §3.5 y §6.1).
abstract final class Recipes {
  static final List<Recipe> all = [
    const Recipe(
      result: Items.hacha,
      ingredients: {Items.palo: 3, Items.pedernal: 2, Items.fibra: 2},
      learnedBy: {Items.pedernal},
      group: RecipeGroup.tools,
    ),
    const Recipe(
      result: Items.cuerda,
      ingredients: {Items.fibra: 3},
      learnedBy: {Items.fibra},
      group: RecipeGroup.materials,
    ),
    const Recipe(
      result: Items.antorcha,
      ingredients: {Items.palo: 1, Items.fibra: 2},
      learnedBy: {Items.palo, Items.fibra},
      group: RecipeGroup.fire,
    ),
    const Recipe(
      result: Items.fogata,
      ingredients: {Items.piedra: 5, Items.madera: 3},
      learnedBy: {Items.madera, Items.piedra},
      group: RecipeGroup.fire,
    ),
    const Recipe(
      result: Items.lecho,
      ingredients: {Items.madera: 4, Items.hoja: 10, Items.cuerda: 2},
      learnedBy: {Items.hoja},
      group: RecipeGroup.rest,
    ),
    // Fase 9 (`construccion.md` §7–§8): en la mesa de trabajo.
    ...BuildingItems.recipes,
    ...BuildMaterials.recipes,
    // Granja (`granja.md` §4.1, §5.4): a mano.
    ...FarmItems.recipes,
    // El pico (`picar.md` §6): a mano.
    ...DigItems.recipes,
    ...LiquidItems.recipes,
    // Fase 8 (`pesca_y_cocina.md`): caña, trampa y platos.
    ...Fase8Recipes.all,
    // Fase 6 (`combate.md` §8): en la mesa de trabajo.
    ...CombatItems.recipes,
    // El catalejo (`mapa_y_marcas.md` §6.1): en la mesa de trabajo.
    ...MapItems.recipes,
    // Metal y tela (`estaciones.md` §2): en el horno, el telar y el yunque.
    ...MetalItems.recipes,
    ...EnergyItems.recipes,
    ...BeltItems.recipes,
    ...Reins.recipes,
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
      final tagged = FishCatalog.isFish(item) && r.learnedBy.contains(Dishes.fishTag);
      if (!known.contains(r.id) && (r.learnedBy.contains(item) || tagged)) {
        known.add(r.id);
        fresh.add(r);
      }
    }
    return fresh;
  }

  /// Lo que ya hay en [inv] enseña sus recetas (al cargar una partida o
  /// el kit de prueba): así no hace falta recogerlo de nuevo. Devuelve las
  /// recetas nuevas.
  List<Recipe> learnFromInventory(Inventory inv) => [
        for (final id in {
          for (final s in inv.slots)
            if (s != null) s.id,
        })
          ...learnFrom(id),
      ];

  List<Recipe> get knownRecipes => allUnlocked
      ? Recipes.all
      : [for (final r in Recipes.all) if (known.contains(r.id)) r];

  /// Herramientas de desarrollo (`herramientas_dev.md` §4): todas las
  /// recetas a la vista mientras esté prendido. No se aprenden: al
  /// apagarlo vuelven las de siempre.
  static bool allUnlocked = false;

  /// Le alcanzan los materiales.
  static bool hasIngredients(Recipe r, Inventory inv) =>
      r.ingredients.entries.every((e) => countOf(e.key, inv) >= e.value);

  /// Ids que cumplen [key]: él mismo, o todos los peces para `#pez`
  /// (primero los más comunes: se gastan antes).
  static List<String> membersOf(String key) => key == Dishes.fishTag
      ? [
          for (final r in FishRarity.values)
            for (final f in FishCatalog.all)
              if (f.rarity == r) f.itemId,
        ]
      : [key];

  /// Cuántos hay de [key] (sumando los peces para `#pez`).
  static int countOf(String key, Inventory inv) {
    var n = 0;
    for (final id in membersOf(key)) {
      n += inv.count(id);
    }
    return n;
  }

  /// Si hay un horno o una mesa de cantero cerca (lo engancha la
  /// construcción; sin gancho, no).
  static bool Function(Station s)? nearStation;

  /// Se hace desde el Tab (`estaciones.md` §2): a mano o junto a la
  /// fogata. Lo demás se encarga en su estación.
  static bool inTab(Recipe r) =>
      r.station == Station.hand || r.station == Station.campfire;

  /// Está en la estación que pide.
  static bool atStation(Recipe r,
          {required bool nearCampfire, bool nearWorkbench = false}) =>
      switch (r.station) {
        Station.hand => true,
        Station.campfire => nearCampfire,
        Station.workbench => nearWorkbench,
        Station.kiln ||
        Station.mason ||
        Station.loom ||
        Station.anvil ||
        Station.woodpile =>
          nearStation?.call(r.station) ?? false,
      };

  static bool canCraft(Recipe r, Inventory inv,
          {required bool nearCampfire, bool nearWorkbench = false}) =>
      hasIngredients(r, inv) &&
      atStation(r, nearCampfire: nearCampfire, nearWorkbench: nearWorkbench);

  /// Fabrica una vez: quita los ingredientes y suma el resultado.
  /// Devuelve lo que no cupo (cae al suelo junto al jugador), o null si no
  /// se pudo fabricar.
  static int? craft(Recipe r, Inventory inv,
      {required bool nearCampfire, bool nearWorkbench = false}) {
    if (!canCraft(r, inv,
        nearCampfire: nearCampfire, nearWorkbench: nearWorkbench)) {
      return null;
    }
    // `#pez` gasta primero los peces más comunes.
    for (final e in r.ingredients.entries) {
      var need = e.value;
      for (final id in membersOf(e.key)) {
        if (need == 0) break;
        final have = inv.count(id);
        final take = need < have ? need : have;
        if (take == 0) continue;
        inv.remove(id, take);
        need -= take;
      }
    }
    return inv.add(r.result, r.count);
  }
}
