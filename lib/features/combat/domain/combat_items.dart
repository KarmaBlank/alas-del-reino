import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';

/// Objetos y recetas del combate (`combate.md` §5.1 y §6): armas, flechas,
/// armaduras y complementos. Los catálogos de la fase 3 los suman
/// (`Items.all`, `Recipes.all`). Armaduras y complementos son de casilla
/// única (`ItemKind.tool`): se seleccionan en la barra y el clic se los
/// pone (§6).
abstract final class CombatItems {
  // Armas (§6.3).
  static const espada = 'espada';

  /// Espada y escudo, y mandoble (§17.2).
  static const espadaEscudo = 'espada_escudo';
  static const mandoble = 'mandoble';
  static const lanza = 'lanza';
  static const maza = 'maza';
  static const arco = 'arco';
  static const flecha = 'flecha';

  /// Lo que deja a veces una victoria (§8.5); la pluma es de la fase 8.
  static const escama = 'escama';
  static const pluma = 'pluma';

  // Armaduras (§6.1).
  static const petoCorteza = 'peto_corteza';
  static const cotaCuero = 'cota_cuero';
  static const cotaEscamas = 'cota_escamas';
  static const mantoPlumas = 'manto_plumas';

  // Complementos (§6.2).
  static const colmillo = 'colmillo';
  static const plumaLigera = 'pluma_ligera';
  static const brote = 'brote';
  static const lazo = 'lazo';
  static const ojoHalcon = 'ojo_halcon';

  static const armors = [petoCorteza, cotaCuero, cotaEscamas, mantoPlumas];
  static const trinkets = [colmillo, plumaLigera, brote, lazo, ojoHalcon];

  static const List<ItemDef> all = [
    ItemDef(espada, 'Espada de madera dura', ItemKind.tool),
    ItemDef(espadaEscudo, 'Espada y escudo', ItemKind.tool),
    ItemDef(mandoble, 'Mandoble', ItemKind.tool),
    ItemDef(lanza, 'Lanza de hueso', ItemKind.tool),
    ItemDef(maza, 'Maza de piedra', ItemKind.tool),
    ItemDef(arco, 'Arco', ItemKind.tool),
    ItemDef(flecha, 'Flecha', ItemKind.material),
    ItemDef(escama, 'Escama', ItemKind.material),
    ItemDef(petoCorteza, 'Peto de corteza', ItemKind.tool),
    ItemDef(cotaCuero, 'Cota de cuero', ItemKind.tool),
    ItemDef(cotaEscamas, 'Cota de escamas', ItemKind.tool),
    ItemDef(mantoPlumas, 'Manto de plumas', ItemKind.tool),
    ItemDef(colmillo, 'Colmillo', ItemKind.tool),
    ItemDef(plumaLigera, 'Pluma ligera', ItemKind.tool),
    ItemDef(brote, 'Brote', ItemKind.tool),
    ItemDef(lazo, 'Lazo de vínculo', ItemKind.tool),
    ItemDef(ojoHalcon, 'Ojo de halcón', ItemKind.tool),
  ];

  static const List<Recipe> recipes = [
    // Armas en la mesa; se aprenden al tener cuerda (o el material).
    Recipe(
      result: espada,
      ingredients: {Items.madera: 3, Items.pedernal: 2, Items.cuerda: 1},
      learnedBy: {Items.cuerda},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
    // Espada y escudo, y mandoble (§17.2).
    Recipe(
      result: espadaEscudo,
      ingredients: {espada: 1, Items.madera: 4, Items.cuero: 2},
      learnedBy: {espada},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
    Recipe(
      result: mandoble,
      ingredients: {Items.madera: 5, Items.pedernal: 4, Items.cuerda: 2},
      learnedBy: {Items.cuerda},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
    Recipe(
      result: lanza,
      ingredients: {Items.palo: 2, Items.hueso: 2, Items.cuerda: 1},
      learnedBy: {Items.hueso},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
    Recipe(
      result: maza,
      ingredients: {Items.madera: 2, Items.piedra: 4, Items.cuerda: 1},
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
    // Flechas fáciles (§5.1): a mano, con lo de cualquier bosque.
    Recipe(
      result: flecha,
      count: 8,
      ingredients: {Items.palo: 1, Items.pedernal: 1},
      learnedBy: {arco},
      group: RecipeGroup.tools,
    ),
    // Armaduras (§6.1).
    Recipe(
      result: petoCorteza,
      ingredients: {Items.madera: 4, Items.fibra: 4},
      learnedBy: {Items.madera},
      group: RecipeGroup.tools,
    ),
    Recipe(
      result: cotaCuero,
      ingredients: {Items.cuero: 4, Items.cuerda: 2},
      learnedBy: {Items.cuero},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
    Recipe(
      result: cotaEscamas,
      ingredients: {escama: 6, Items.cuero: 2, Items.cuerda: 2},
      learnedBy: {escama},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
    Recipe(
      result: mantoPlumas,
      ingredients: {Items.pluma: 8, Items.fibra: 4},
      learnedBy: {Items.pluma},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
    // Complementos (§6.2).
    Recipe(
      result: colmillo,
      ingredients: {Items.hueso: 2, Items.cuerda: 1},
      learnedBy: {Items.hueso},
      group: RecipeGroup.tools,
    ),
    Recipe(
      result: plumaLigera,
      ingredients: {Items.pluma: 3, Items.cuerda: 1},
      learnedBy: {Items.pluma},
      group: RecipeGroup.tools,
    ),
    Recipe(
      result: brote,
      ingredients: {Items.hoja: 6, Items.resina: 1},
      learnedBy: {Items.resina},
      group: RecipeGroup.tools,
    ),
    Recipe(
      result: lazo,
      ingredients: {Items.fibra: 4, escama: 1},
      learnedBy: {escama},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
    Recipe(
      result: ojoHalcon,
      ingredients: {Items.pluma: 2, Items.pedernal: 2, Items.resina: 1},
      learnedBy: {Items.pluma},
      group: RecipeGroup.tools,
      station: Station.workbench,
    ),
  ];
}
