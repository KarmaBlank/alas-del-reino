import '../../belts/domain/belt_rules.dart';
import '../../creatures/domain/mount_class.dart';
import '../../building/domain/build_materials.dart';
import '../../building/domain/building_items.dart';
import '../../combat/domain/combat_items.dart';
import '../../cooking/domain/cooking.dart';
import '../../digging/domain/dig_materials.dart';
import '../../creatures/domain/planet_codex.dart';
import '../../farm/domain/farm_animals.dart';
import '../../farm/domain/farm_items.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../liquid/domain/liquid_items.dart';
import '../../map/domain/map_items.dart';
import '../../resources/domain/planted_trees.dart';
import '../../energy/domain/energy_items.dart';
import '../../stations/domain/metal_items.dart';

/// Qué tipo de objeto es (`recursos.md` §4.1).
enum ItemKind { material, food, tool, light, placeable }

/// Un objeto del juego. El [id] es texto estable: lo usa el guardado y
/// nunca cambia.
class ItemDef {
  const ItemDef(this.id, this.name, this.kind, {int? stack})
      : stack = stack ??
            (kind == ItemKind.tool || kind == ItemKind.light
                ? 1
                : kind == ItemKind.placeable
                    ? 5
                    : 50);

  final String id;
  final String name;
  final ItemKind kind;

  /// Cuántos caben en una casilla.
  final int stack;

  /// Lo que se lleva en la mano derecha y se usa con clic.
  bool get isTool => kind == ItemKind.tool;
}

/// Todos los objetos (`recursos.md` §4.1). Los ids de fases futuras están
/// reservados en [reserved] para que los guardados no cambien de forma.
abstract final class Items {
  static const madera = 'madera';
  static const palo = 'palo';
  static const hoja = 'hoja';
  static const fibra = 'fibra';
  static const piedra = 'piedra';
  static const pedernal = 'pedernal';
  static const resina = 'resina';

  /// Lo que deja un árbol quemado (`fuego.md` §7.1).
  static const carbon = 'carbon';

  /// Lo que deja una planta que brilla (`scenery_v2.md` §21.2).
  static const broteLuz = 'brote_luz';
  static const cuerda = 'cuerda';
  static const baya = 'baya';
  static const hacha = 'hacha_piedra';
  static const antorcha = 'antorcha';
  static const fogata = 'fogata';
  static const lecho = 'lecho';

  // Fase 8 (`pesca_y_cocina.md` §7).
  static const cana = 'cana';
  static const trampa = 'trampa';
  static const carne = 'carne';
  static const cuero = 'cuero';
  static const hueso = 'hueso';
  static const pluma = 'pluma';
  static const concha = 'concha';
  static const huevo = 'huevo';

  /// La olla de piedra para la fogata (`pesca_y_cocina.md` §6.4).
  static const olla = 'olla';

  static final List<ItemDef> all = [
    const ItemDef(madera, 'Madera', ItemKind.material),
    const ItemDef(palo, 'Palo', ItemKind.material),
    const ItemDef(hoja, 'Hoja', ItemKind.material),
    const ItemDef(fibra, 'Fibra', ItemKind.material),
    const ItemDef(piedra, 'Piedra', ItemKind.material),
    const ItemDef(pedernal, 'Pedernal', ItemKind.material),
    const ItemDef(resina, 'Resina', ItemKind.material),
    const ItemDef(carbon, 'Carbón vegetal', ItemKind.material),
    const ItemDef(broteLuz, 'Brote de luz', ItemKind.material),
    const ItemDef(cuerda, 'Cuerda', ItemKind.material),
    const ItemDef(baya, 'Bayas', ItemKind.food),
    // La primera, de pedernal (tier 0); la de piedra es `hacha_roca`
    // (`progresion_y_automatizacion.md` §2.1).
    const ItemDef(hacha, 'Hacha de pedernal', ItemKind.tool),
    const ItemDef(antorcha, 'Antorcha', ItemKind.light),
    const ItemDef(fogata, 'Fogata', ItemKind.placeable),
    const ItemDef(lecho, 'Lecho', ItemKind.placeable),
    const ItemDef(cana, 'Caña de pesca', ItemKind.tool),
    const ItemDef(trampa, 'Trampa', ItemKind.placeable),
    const ItemDef(carne, 'Carne cruda', ItemKind.food),
    const ItemDef(cuero, 'Cuero', ItemKind.material),
    const ItemDef(hueso, 'Hueso', ItemKind.material),
    const ItemDef(pluma, 'Pluma', ItemKind.material),
    const ItemDef(concha, 'Concha', ItemKind.material),
    const ItemDef(huevo, 'Huevo silvestre', ItemKind.food, stack: 20),
    const ItemDef(olla, 'Olla de piedra', ItemKind.tool, stack: 1),
    // Semillas de árbol (`recursos.md` §5.16).
    for (final (id, name) in TreeSeeds.bySpecies)
      ItemDef(id, name, ItemKind.material),
    for (final f in FishCatalog.all)
      ItemDef(f.itemId, f.name, ItemKind.food, stack: 20),
    // Fase 9 (`construccion.md` §7, §8, §10).
    ...BuildingItems.all,
    ...BuildMaterials.all,
    // Fase 6 (`combate.md` §8): espada, arco, flechas y escama.
    ...CombatItems.all,
    // Granja (`granja.md`): azada, regadera, jaula, dardos y productos.
    ...FarmItems.all,
    // El pico y los cubitos (`picar.md` §3).
    ...DigItems.all,
    // El balde (`water.md` §12.4).
    ...LiquidItems.all,
    // El catalejo (`mapa_y_marcas.md` §6).
    ...MapItems.all,
    // Menas, lingotes, tela y herramientas de hierro (`estaciones.md` §2).
    ...MetalItems.all,
    // El hilo de la energía (`energia_y_maquinas.md` §4).
    ...EnergyItems.all,
    // La cinta que lleva cosas (`cintas.md`).
    ...BeltItems.all,
    ...Reins.items,
    // La harina, para el pan y el pastel (`fauna_por_planeta.md` §4).
    const ItemDef(Dishes.harina, 'Harina', ItemKind.material, stack: 30),
    for (final d in Dishes.all) ...[
      ItemDef(d.id, d.name, ItemKind.food, stack: 10),
      ItemDef(d.fineId, '${d.name} (fino)', ItemKind.food, stack: 10),
      ItemDef(d.burntId, '${d.name} (quemado)', ItemKind.food, stack: 10),
    ],
  ];

  /// Ids reservados (sin fuente aún).
  static const reserved = <String>[];

  static final Map<String, ItemDef> _byId = {for (final d in all) d.id: d};

  /// El objeto [id]. Uno desconocido (de una versión más nueva) se trata
  /// como material de a 50, con su id como nombre: no se pierde.
  static ItemDef of(String id) {
    final d = _byId[id] ?? ItemDef(id, id, ItemKind.material);
    // El ganado cargado lleva el nombre del planeta (`fauna_por_planeta.md`
    // §6.2): «Tavua (gallina) dormida».
    final codex = PlanetCodex.active;
    if (codex.isClassic || FarmItems.speciesOf(id) == null) return d;
    final s = FarmAnimals.ofItem(id);
    if (s == null) return d;
    return _planetItems[(codex.seed, id)] ??=
        ItemDef(id, s.sleepingName, d.kind, stack: d.stack);
  }

  static final Map<(int, String), ItemDef> _planetItems = {};

  static bool isKnown(String id) => _byId.containsKey(id);
}
