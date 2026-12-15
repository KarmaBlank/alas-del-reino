import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import 'storage_category.dart';

/// El filtro de lo que el cofre acepta de los trabajadores
/// (`progresion_y_automatizacion.md` §4.2, regla 3). El jugador mete lo
/// que quiera; los puestos y el acarreo, solo lo del filtro.
enum ChestFilter {
  all('Todo'),
  fuel('Solo combustible'),
  ores('Solo menas');

  const ChestFilter(this.label);
  final String label;

  static ChestFilter byName(String? name) {
    for (final f in values) {
      if (f.name == name) return f;
    }
    return all;
  }
}

/// Nivel y tipo de un cofre (`inventario.md` §6). Dart puro y
/// serializable (`cofres_meta` de `bases.json`).
class ChestMeta {
  ChestMeta({this.level = 1, this.tag, this.filter = ChestFilter.all,
      this.haul});

  /// 1–[ChestRules.maxLevel].
  int level;

  /// El tipo del cofre (null: Auto).
  StorageCategory? tag;

  /// Lo que aceptan los trabajadores (`progresion_y_automatizacion.md`
  /// §4.2).
  ChestFilter filter;

  /// Cofre de acarreo: a qué cofre de la base lleva lo suyo quien lo
  /// atiende (null: no acarrea; §4.2).
  int? haul;

  Map<String, Object> toJson() => {
    'n': level,
    'tipo': ?tag?.name,
    if (filter != ChestFilter.all) 'f': filter.name,
    'a': ?haul,
  };

  factory ChestMeta.fromJson(Object? j) {
    if (j is! Map) return ChestMeta();
    final n = (j['n'] as num?)?.toInt() ?? 1;
    return ChestMeta(
      level: n.clamp(1, ChestRules.maxLevel),
      tag: StorageCategory.byName(j['tipo'] as String?),
      filter: ChestFilter.byName(j['f'] as String?),
      haul: (j['a'] as num?)?.toInt(),
    );
  }
}

/// Las reglas de los cofres (`inventario.md` §6–§7).
abstract final class ChestRules {
  static const maxLevel = 3;

  /// Casillas de cada nivel.
  static int slotsAt(int level) => switch (level.clamp(1, maxLevel)) {
    1 => 24,
    2 => 36,
    _ => 48,
  };

  /// Lo que cuesta subir AL nivel [level] (vacío si no se puede).
  static Map<String, int> costTo(int level) => switch (level) {
    2 => const {Items.madera: 8, Items.cuerda: 3, Items.resina: 2},
    3 => const {
      Items.madera: 10,
      Items.piedra: 8,
      Items.cuero: 4,
      Items.cuerda: 4,
    },
    _ => const {},
  };

  /// Si subir al nivel [level] pide una mesa de trabajo en la base.
  static bool needsWorkbench(int level) => level >= 3;

  /// Un cofre de [size] casillas con lo de [from] en las mismas casillas
  /// (las nuevas al final). Si se achica (no pasa en el juego), lo que no
  /// entra se junta en las libres; nada se pierde mientras quepa.
  static Inventory resize(Inventory from, int size) {
    final out = Inventory(size: size);
    final extra = <ItemStack>[];
    for (var i = 0; i < from.size; i++) {
      final s = from.slots[i];
      if (s == null) continue;
      if (i < size) {
        out.slots[i] = s;
      } else {
        extra.add(s);
      }
    }
    for (final s in extra) {
      out.add(s.id, s.count);
    }
    out.revision = from.revision + 1;
    return out;
  }

  /// La categoría con más objetos en [chest] (null si está vacío). Empata
  /// la de menor índice, para que todas las PCs digan lo mismo.
  static StorageCategory? dominant(Inventory chest) {
    final n = <StorageCategory, int>{};
    for (final s in chest.slots) {
      if (s == null) continue;
      final c = StorageCategory.of(s.id);
      n[c] = (n[c] ?? 0) + s.count;
    }
    StorageCategory? best;
    for (final c in StorageCategory.values) {
      final v = n[c] ?? 0;
      if (v > 0 && (best == null || v > n[best]!)) best = c;
    }
    return best;
  }

  /// El nombre que se ve: «Cofre de comida», «Cofre».
  static String title(ChestMeta meta) =>
      meta.tag == null ? 'Cofre' : 'Cofre de ${meta.tag!.label.toLowerCase()}';
}
