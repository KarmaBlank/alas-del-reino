import '../../combat/domain/combat_items.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';

/// Categoría de un objeto para filtrar, ordenar y repartir en cofres
/// (`inventario.md` §2). Cada objeto cae en una sola.
enum StorageCategory {
  materials('Materiales'),
  food('Comida'),
  tools('Herramientas'),
  gear('Equipo'),
  building('Construcción');

  const StorageCategory(this.label);
  final String label;

  static final Set<String> _gearIds = {
    for (final d in CombatItems.all)
      if (d.id != CombatItems.escama) d.id,
  };

  /// La categoría de [id].
  static StorageCategory of(String id) {
    if (_gearIds.contains(id)) return gear;
    return switch (Items.of(id).kind) {
      ItemKind.material => materials,
      ItemKind.food => food,
      ItemKind.tool || ItemKind.light => tools,
      ItemKind.placeable => building,
    };
  }

  /// Lo que el depósito rápido deja en los cofres (§5): no herramientas,
  /// luz ni equipo.
  static bool deposits(String id) {
    final c = of(id);
    return c != tools && c != gear;
  }

  static StorageCategory? byName(String? name) {
    for (final c in values) {
      if (c.name == name) return c;
    }
    return null;
  }
}

/// Las claves de «Ordenar ▼» (`inventario.md` §3).
enum StorageSort {
  type('Tipo'),
  name('Nombre'),
  count('Cantidad');

  const StorageSort(this.label);
  final String label;

  static StorageSort byName(String? name) {
    for (final s in values) {
      if (s.name == name) return s;
    }
    return type;
  }
}

/// Buscador, filtro y orden (Dart puro; la grilla solo dibuja).
abstract final class StorageQuery {
  /// Minúsculas sin tildes (como `foldSearch` de Ecos).
  static String fold(String s) {
    const from = 'áéíóúüñ';
    const to = 'aeiouun';
    final b = StringBuffer();
    for (final ch in s.toLowerCase().split('')) {
      final i = from.indexOf(ch);
      b.write(i < 0 ? ch : to[i]);
    }
    return b.toString();
  }

  /// Si [id] pasa el [filter] (null: todo) y la búsqueda [query]: todas
  /// las palabras tienen que aparecer en su nombre o su categoría.
  static bool matches(String id, {StorageCategory? filter, String query = ''}) {
    final cat = StorageCategory.of(id);
    if (filter != null && cat != filter) return false;
    final words = fold(query)
        .split(RegExp(r'\s+'))
        .where((w) => w.isNotEmpty)
        .toList();
    if (words.isEmpty) return true;
    final text = fold('${Items.of(id).name} ${cat.label} $id');
    return words.every(text.contains);
  }

  /// Cuántas casillas de [inv] (desde [from]) hay de cada categoría.
  static Map<StorageCategory, int> counts(Inventory inv, {int from = 0}) {
    final out = <StorageCategory, int>{};
    for (var i = from; i < inv.size; i++) {
      final s = inv.slots[i];
      if (s == null) continue;
      final c = StorageCategory.of(s.id);
      out[c] = (out[c] ?? 0) + 1;
    }
    return out;
  }

  /// Compara dos ids para [key], con los totales en [totals] (para
  /// «Cantidad»). Siempre termina en el id: el orden es el mismo en
  /// todas las PCs (`inventario.md` §8).
  static int compare(
    String a,
    String b,
    StorageSort key,
    Map<String, int> totals,
  ) {
    int byName() {
      final c = fold(Items.of(a).name).compareTo(fold(Items.of(b).name));
      return c != 0 ? c : a.compareTo(b);
    }

    switch (key) {
      case StorageSort.type:
        final c = StorageCategory.of(a).index
            .compareTo(StorageCategory.of(b).index);
        return c != 0 ? c : byName();
      case StorageSort.name:
        return byName();
      case StorageSort.count:
        final c = (totals[b] ?? 0).compareTo(totals[a] ?? 0);
        return c != 0 ? c : byName();
    }
  }

  /// Ordena [inv] desde la casilla [from] (0 en un cofre; la barra queda
  /// fuera en la mochila): junta las pilas y las pone en el orden de
  /// [key]. Nada se pierde.
  static void sort(Inventory inv, StorageSort key, {int from = 0}) {
    final totals = <String, int>{};
    for (var i = from; i < inv.size; i++) {
      final s = inv.slots[i];
      if (s != null) totals[s.id] = (totals[s.id] ?? 0) + s.count;
      inv.slots[i] = null;
    }
    final ids = totals.keys.toList()
      ..sort((a, b) => compare(a, b, key, totals));
    var k = from;
    for (final id in ids) {
      var left = totals[id]!;
      final cap = Items.of(id).stack;
      while (left > 0 && k < inv.size) {
        final put = left < cap ? left : cap;
        inv.slots[k++] = ItemStack(id, put);
        left -= put;
      }
    }
    inv.revision++;
  }
}
