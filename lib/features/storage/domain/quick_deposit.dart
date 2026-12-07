import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import 'chest_rules.dart';
import 'storage_category.dart';

/// Un cofre candidato para el depósito rápido, ya en el orden en que se
/// prueba: el más cercano primero y, en una pila, de abajo arriba
/// (`inventario.md` §5).
typedef DepositChest = ({int id, Inventory inv, ChestMeta meta});

/// Lo que hará el depósito rápido: cuánto de cada objeto va a cada cofre
/// y qué se queda en la mochila (y por qué categoría).
class DepositPlan {
  final Map<int, Map<String, int>> moves = {};
  final Map<String, int> left = {};

  bool get isEmpty => moves.isEmpty;

  /// Cuántos objetos se mueven en total.
  int get total =>
      moves.values.fold(0, (a, m) => a + m.values.fold(0, (b, n) => b + n));

  /// Las categorías que quedaron sin cofre.
  Set<StorageCategory> get homeless => {
    for (final id in left.keys) StorageCategory.of(id),
  };

  /// `{"cofre": {objeto: n}}` para el pedido `deposito` (§8).
  Map<String, Object> toJson() => {
    for (final e in moves.entries) '${e.key}': Map<String, int>.of(e.value),
  };
}

/// El depósito rápido (`inventario.md` §5). Dart puro: no cambia nada,
/// solo dice adónde va cada cosa; el anfitrión lo aplica.
abstract final class QuickDeposit {
  /// Qué deja la mochila: casillas 8 en adelante, sin herramientas, luz
  /// ni equipo. `{id: total}` en el orden en que aparecen.
  static Map<String, int> offered(Inventory bag) {
    final out = <String, int>{};
    for (var i = Inventory.hotbarSize; i < bag.size; i++) {
      final s = bag.slots[i];
      if (s == null || !StorageCategory.deposits(s.id)) continue;
      out[s.id] = (out[s.id] ?? 0) + s.count;
    }
    return out;
  }

  /// Arma el plan para dejar lo de [bag] en [chests] (ya ordenados).
  static DepositPlan plan(Inventory bag, List<DepositChest> chests) {
    final plan = DepositPlan();
    // Copias: se simula cuánto cabe a medida que se llenan.
    final sim = [
      for (final c in chests)
        (id: c.id, inv: ChestRules.resize(c.inv, c.inv.size), meta: c.meta),
    ];
    // La categoría de cada cofre en Auto (la dominante, o la que gana al
    // recibir algo estando vacío).
    final auto = <int, StorageCategory?>{
      for (final c in sim)
        if (c.meta.tag == null) c.id: ChestRules.dominant(c.inv),
    };

    int put(DepositChest c, String id, int n) {
      final room = c.inv.roomFor(id);
      final give = n < room ? n : room;
      if (give <= 0) return 0;
      c.inv.add(id, give);
      final m = plan.moves[c.id] ??= {};
      m[id] = (m[id] ?? 0) + give;
      return give;
    }

    for (final MapEntry(key: id, value: total) in offered(bag).entries) {
      var left = total;
      final cat = StorageCategory.of(id);
      // 1. Los que ya lo tienen, el que tiene más primero (empate: el
      // orden de la lista).
      final having = [
        for (final c in sim)
          if (c.inv.count(id) > 0) c,
      ];
      final order = [for (var i = 0; i < having.length; i++) i]
        ..sort((a, b) {
          final d = having[b].inv.count(id).compareTo(having[a].inv.count(id));
          return d != 0 ? d : a.compareTo(b);
        });
      for (final i in order) {
        if (left == 0) break;
        left -= put(having[i], id, left);
      }
      // 2. Los de su tipo.
      for (final c in sim) {
        if (left == 0) break;
        if (c.meta.tag == cat) left -= put(c, id, left);
      }
      // 3. Los Auto de su categoría.
      for (final c in sim) {
        if (left == 0) break;
        if (c.meta.tag == null && auto[c.id] == cat) left -= put(c, id, left);
      }
      // 4. Un Auto vacío: queda de esa categoría.
      for (final c in sim) {
        if (left == 0) break;
        if (c.meta.tag == null && auto[c.id] == null && c.inv.isEmpty) {
          auto[c.id] = cat;
          left -= put(c, id, left);
        }
      }
      // 5. Lo que sobra se queda en la mochila.
      if (left > 0) plan.left[id] = left;
    }
    return plan;
  }

  /// El aviso al terminar (zona B, §5).
  static String notice(DepositPlan plan) {
    if (plan.isEmpty && plan.left.isEmpty) return 'No hay nada para depositar';
    final parts = <String>[];
    if (!plan.isEmpty) {
      final n = plan.moves.length;
      parts.add(
        'Depositaste ${plan.total} en $n ${n == 1 ? 'cofre' : 'cofres'}',
      );
    }
    if (plan.left.isNotEmpty) {
      final cats = plan.homeless.map((c) => c.label).join(', ');
      parts.add('Quedó en la mochila: $cats (sin cofre)');
    }
    return parts.join(' · ');
  }

  /// Nombre corto de [id] (para la ficha).
  static String name(String id) => Items.of(id).name;
}
