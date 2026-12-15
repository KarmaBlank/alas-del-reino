import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';
import 'tool_tiers.dart';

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

  // Tiers de la fase A (`progresion_y_automatizacion.md` §2.1).
  static const hachaRoca = ToolTiers.hachaRoca;
  static const hachaCobre = ToolTiers.hachaCobre;
  static const picoCobre = ToolTiers.picoCobre;
  static const azadaCobre = ToolTiers.azadaCobre;
  static const azadaHierro = ToolTiers.azadaHierro;
  static const regaderaCobre = ToolTiers.regaderaCobre;
  static const regaderaHierro = ToolTiers.regaderaHierro;

  /// Carbón de piedra, de su veta (§2).
  static const carbonMineral = 'carbon_mineral';

  static const List<ItemDef> all = [
    ItemDef(menaCobre, 'Mena de cobre', ItemKind.material),
    ItemDef(menaHierro, 'Mena de hierro', ItemKind.material),
    ItemDef(lingoteCobre, 'Lingote de cobre', ItemKind.material),
    ItemDef(lingoteHierro, 'Lingote de hierro', ItemKind.material),
    ItemDef(tela, 'Tela', ItemKind.material),
    ItemDef(hachaHierro, 'Hacha de hierro', ItemKind.tool),
    ItemDef(picoHierro, 'Pico de hierro', ItemKind.tool),
    ItemDef(hachaRoca, 'Hacha de piedra', ItemKind.tool),
    ItemDef(hachaCobre, 'Hacha de cobre', ItemKind.tool),
    ItemDef(picoCobre, 'Pico de cobre', ItemKind.tool),
    ItemDef(azadaCobre, 'Azada de cobre', ItemKind.tool),
    ItemDef(azadaHierro, 'Azada de hierro', ItemKind.tool),
    ItemDef(regaderaCobre, 'Regadera de cobre', ItemKind.tool),
    ItemDef(regaderaHierro, 'Regadera de hierro', ItemKind.tool),
    ItemDef(carbonMineral, 'Carbón de piedra', ItemKind.material),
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
      // La madera de antes ahora es combustible del horno (§2).
      ingredients: {menaHierro: 2},
      learnedBy: {menaHierro},
      group: RecipeGroup.materials,
      station: Station.kiln,
      seconds: 12,
    ),
    // La leñera (`progresion_y_automatizacion.md` §4, fase B): no pide
    // nada; la atiende quien sabe leñar y sale madera.
    Recipe(
      key: 'lena',
      result: 'madera',
      ingredients: {},
      learnedBy: {'madera'},
      group: RecipeGroup.materials,
      station: Station.woodpile,
      seconds: 15,
    ),
    // Carbón vegetal: madera en el horno, sin más combustible (se quema
    // a sí misma, `progresion_y_automatizacion.md` §2).
    Recipe(
      result: Items.carbon,
      count: 2,
      ingredients: {'madera': 3},
      learnedBy: {menaCobre, menaHierro, carbonMineral},
      group: RecipeGroup.materials,
      station: Station.kiln,
      seconds: 10,
      fuel: 0,
    ),
    Recipe(
      result: hachaRoca,
      ingredients: {'palo': 2, 'piedra': 3, 'cuerda': 1},
      learnedBy: {'piedra'},
      group: RecipeGroup.tools,
    ),
    Recipe(
      result: hachaCobre,
      ingredients: {lingoteCobre: 2, 'palo': 2, 'cuerda': 1},
      learnedBy: {lingoteCobre},
      group: RecipeGroup.tools,
      station: Station.anvil,
      seconds: 12,
    ),
    Recipe(
      result: picoCobre,
      ingredients: {lingoteCobre: 3, 'palo': 2, 'cuerda': 1},
      learnedBy: {lingoteCobre},
      group: RecipeGroup.tools,
      station: Station.anvil,
      seconds: 14,
    ),
    Recipe(
      result: azadaCobre,
      ingredients: {lingoteCobre: 2, 'palo': 2},
      learnedBy: {lingoteCobre},
      group: RecipeGroup.tools,
      station: Station.anvil,
      seconds: 10,
    ),
    Recipe(
      result: regaderaCobre,
      ingredients: {lingoteCobre: 3, 'resina': 1},
      learnedBy: {lingoteCobre},
      group: RecipeGroup.tools,
      station: Station.anvil,
      seconds: 12,
    ),
    Recipe(
      result: azadaHierro,
      ingredients: {lingoteHierro: 2, 'palo': 2},
      learnedBy: {lingoteHierro},
      group: RecipeGroup.tools,
      station: Station.anvil,
      seconds: 12,
    ),
    Recipe(
      result: regaderaHierro,
      ingredients: {lingoteHierro: 3, 'resina': 1},
      learnedBy: {lingoteHierro},
      group: RecipeGroup.tools,
      station: Station.anvil,
      seconds: 14,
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

/// Cuánto rinde cada herramienta de golpe (`estaciones.md` §2.1). Desde
/// la fase A sale de los tiers (`progresion_y_automatizacion.md` §2.1).
abstract final class ToolPower {
  /// Un golpe del pico de hierro vale tanto como esto de piedra.
  static const iron = 1.6;

  /// Cuánto más ancho es el cráter del pico de hierro (`picar.md`).
  static const ironCrater = 1.25;

  static bool isAxe(String? id) => ToolTiers.isKind(id, ToolKind.axe);
  static bool isPick(String? id) => ToolTiers.isKind(id, ToolKind.pick);

  /// Lo que vale un golpe con [id] en la mano.
  static double of(String? id) => ToolTiers.power(id);

  /// Golpes de [id] para lo que pide [need] golpes de piedra.
  static int hitsWith(String? id, int need) => (need / of(id) - 1e-9).ceil();
}
