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
  static const cuerda = 'cuerda';
  static const baya = 'baya';
  static const hacha = 'hacha_piedra';
  static const antorcha = 'antorcha';
  static const fogata = 'fogata';
  static const lecho = 'lecho';

  static const List<ItemDef> all = [
    ItemDef(madera, 'Madera', ItemKind.material),
    ItemDef(palo, 'Palo', ItemKind.material),
    ItemDef(hoja, 'Hoja', ItemKind.material),
    ItemDef(fibra, 'Fibra', ItemKind.material),
    ItemDef(piedra, 'Piedra', ItemKind.material),
    ItemDef(pedernal, 'Pedernal', ItemKind.material),
    ItemDef(resina, 'Resina', ItemKind.material),
    ItemDef(cuerda, 'Cuerda', ItemKind.material),
    ItemDef(baya, 'Bayas', ItemKind.food),
    ItemDef(hacha, 'Hacha de piedra', ItemKind.tool),
    ItemDef(antorcha, 'Antorcha', ItemKind.light),
    ItemDef(fogata, 'Fogata', ItemKind.placeable),
    ItemDef(lecho, 'Lecho', ItemKind.placeable),
  ];

  /// Ids reservados (sin fuente aún).
  static const reserved = [
    'pluma', 'escama', 'concha', 'cristal', 'pico_piedra', 'arco', 'flecha',
  ];

  static final Map<String, ItemDef> _byId = {for (final d in all) d.id: d};

  /// El objeto [id]. Uno desconocido (de una versión más nueva) se trata
  /// como material de a 50, con su id como nombre: no se pierde.
  static ItemDef of(String id) =>
      _byId[id] ?? ItemDef(id, id, ItemKind.material);

  static bool isKnown(String id) => _byId.containsKey(id);
}
