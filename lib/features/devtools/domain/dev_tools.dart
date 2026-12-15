import '../../combat/domain/weapons.dart';
import '../../creatures/domain/gear.dart';
import '../../flight/domain/flight_physics.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipes.dart';
import '../../player/domain/health.dart';

/// Las categorías del panel de objetos (`herramientas_dev.md` §2).
enum DevCategory {
  all('Todo'),
  tools('Herramientas'),
  weapons('Armas'),
  materials('Materiales'),
  seeds('Semillas'),
  food('Comida'),
  gear('Equipo de criatura'),
  pieces('Piezas');

  const DevCategory(this.label);
  final String label;
}

/// Las herramientas de desarrollo (`herramientas_dev.md`, dueño
/// 2026-12-15, tipo Too Many Items): se prenden en Ajustes y F10 abre el
/// panel. Nada de esto se guarda como trampa: los interruptores viven en
/// memoria y se apagan al cerrar el juego. Lo único que queda son los
/// objetos que te diste.
abstract final class DevTools {
  /// El ajuste «Herramientas de desarrollo» (`ajustes.json`, apagado por
  /// defecto). Lo pone la vista al arrancar y desde Ajustes.
  static bool enabled = false;

  /// Si se puede usar: prendido y no como invitado de una sala.
  static bool available({required bool guest}) => enabled && !guest;

  /// «Sin daño».
  static bool get noDamage => Health.invulnerable;
  static set noDamage(bool v) => Health.invulnerable = v;

  /// «Volar libre».
  static bool get freeFly => FlightPhysics.devFly;
  static set freeFly(bool v) {
    FlightPhysics.devFly = v;
    if (!v) FlightPhysics.devFlyDown = false;
  }

  /// «Recetas: todas».
  static bool get allRecipes => Crafting.allUnlocked;
  static set allRecipes(bool v) => Crafting.allUnlocked = v;

  /// Algo de lo de arriba está prendido (o el panel está a mano): el sello
  /// «DEV» del HUD.
  static bool get anyCheat => noDamage || freeFly || allRecipes;

  /// Apaga todo (al apagar el ajuste o como invitado).
  static void reset() {
    noDamage = false;
    freeFly = false;
    allRecipes = false;
  }

  /// La categoría de [d] en el panel.
  static DevCategory categoryOf(ItemDef d) {
    if (GearItems.byId(d.id) != null) return DevCategory.gear;
    if (d.id.contains('semilla')) return DevCategory.seeds;
    if (d.kind == ItemKind.food) return DevCategory.food;
    if (!identical(Weapons.of(d.id), Weapons.fists)) return DevCategory.weapons;
    if (d.kind == ItemKind.tool || d.kind == ItemKind.light) {
      return DevCategory.tools;
    }
    if (d.kind == ItemKind.placeable) return DevCategory.pieces;
    return DevCategory.materials;
  }

  /// Los objetos que muestra el panel con [query] (nombre o id, sin
  /// importar mayúsculas ni tildes) y [cat].
  static List<ItemDef> items(String query, DevCategory cat) {
    final q = fold(query.trim());
    return [
      for (final d in Items.all)
        if ((cat == DevCategory.all || categoryOf(d) == cat) &&
            (q.isEmpty || fold(d.name).contains(q) || d.id.contains(q)))
          d,
    ];
  }

  /// Cuánto da un clic: 1, o con Mayús el montón entero.
  static int amountFor(ItemDef d, {required bool shift}) =>
      shift ? d.stack : 1;

  /// Minúsculas y sin tildes (para buscar).
  static String fold(String s) {
    const from = 'áéíóúüñ', to = 'aeiouun';
    final b = StringBuffer();
    for (final c in s.toLowerCase().split('')) {
      final i = from.indexOf(c);
      b.write(i < 0 ? c : to[i]);
    }
    return b.toString();
  }
}
