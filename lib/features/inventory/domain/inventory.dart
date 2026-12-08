import 'item_catalog.dart';

/// Una pila de objetos en una casilla.
class ItemStack {
  const ItemStack(this.id, this.count);

  final String id;
  final int count;

  ItemDef get def => Items.of(id);

  ItemStack withCount(int n) => ItemStack(id, n);

  @override
  bool operator ==(Object other) =>
      other is ItemStack && other.id == id && other.count == count;

  @override
  int get hashCode => Object.hash(id, count);

  @override
  String toString() => '$id×$count';
}

/// El inventario del jugador (`recursos.md` §4.2): [size] casillas y la
/// fila de arriba ([hotbarSize]) es la barra. Sin peso; las herramientas
/// no se gastan. Dart puro: se prueba solo y se guarda como JSON.
class Inventory {
  Inventory({this.size = 40}) : slots = List.filled(size, null);

  static const hotbarSize = 8;

  final int size;
  final List<ItemStack?> slots;

  /// Sube cada vez que algo cambia (la UI se rearma solo entonces).
  int revision = 0;

  /// Entró [n] de [id] por [add] (para los avisos de botín,
  /// `recursos.md` §8.2). Mover dentro de la mochila no avisa.
  void Function(String id, int n)? onGained;

  bool get isEmpty => slots.every((s) => s == null);

  /// Cuántos [id] hay en total.
  int count(String id) {
    var n = 0;
    for (final s in slots) {
      if (s != null && s.id == id) n += s.count;
    }
    return n;
  }

  /// Cuántos [id] caben todavía.
  int roomFor(String id) {
    final cap = Items.of(id).stack;
    var n = 0;
    for (final s in slots) {
      if (s == null) {
        n += cap;
      } else if (s.id == id) {
        n += cap - s.count;
      }
    }
    return n;
  }

  /// Suma [n] de [id] con la regla de §4.2: primero a pilas que ya
  /// existen (la barra primero), después las herramientas y la luz a la
  /// barra, después a la mochila. Devuelve lo que **no** cupo (queda en
  /// el suelo).
  int add(String id, int n) {
    if (n <= 0) return 0;
    final def = Items.of(id);
    var left = n;
    for (var i = 0; i < size && left > 0; i++) {
      final s = slots[i];
      if (s == null || s.id != id || s.count >= def.stack) continue;
      final put = (def.stack - s.count).clamp(0, left);
      slots[i] = s.withCount(s.count + put);
      left -= put;
    }
    final toBar = def.kind == ItemKind.tool || def.kind == ItemKind.light;
    final order = toBar
        ? [for (var i = 0; i < size; i++) i]
        : [for (var i = hotbarSize; i < size; i++) i,
           for (var i = 0; i < hotbarSize; i++) i];
    for (final i in order) {
      if (left <= 0) break;
      if (slots[i] != null) continue;
      final put = left < def.stack ? left : def.stack;
      slots[i] = ItemStack(id, put);
      left -= put;
    }
    if (left != n) {
      revision++;
      onGained?.call(id, n - left);
    }
    return left;
  }

  /// Quita [n] de [id] (de la mochila primero, para no vaciar la barra).
  /// Devuelve si había suficientes; si no, no quita nada.
  bool remove(String id, int n) {
    if (n <= 0) return true;
    if (count(id) < n) return false;
    var left = n;
    final order = [
      for (var i = size - 1; i >= hotbarSize; i--) i,
      for (var i = hotbarSize - 1; i >= 0; i--) i,
    ];
    for (final i in order) {
      final s = slots[i];
      if (s == null || s.id != id) continue;
      final take = s.count < left ? s.count : left;
      slots[i] = s.count - take == 0 ? null : s.withCount(s.count - take);
      left -= take;
      if (left == 0) break;
    }
    revision++;
    return true;
  }

  /// Mueve la casilla [from] a [to]: junta si es lo mismo, si no cambia
  /// de lugar.
  void move(int from, int to) {
    if (from == to) return;
    final a = slots[from];
    if (a == null) return;
    final b = slots[to];
    if (b != null && b.id == a.id) {
      final cap = a.def.stack;
      final put = (cap - b.count).clamp(0, a.count);
      slots[to] = b.withCount(b.count + put);
      slots[from] = a.count - put == 0 ? null : a.withCount(a.count - put);
    } else {
      slots[to] = a;
      slots[from] = b;
    }
    revision++;
  }

  /// Lleva [id] a la barra (`tutorial_combate.md` §5: el armero te lo
  /// deja a mano). Si ya está en la barra, esa casilla. Si no, a la
  /// primera casilla vacía de la barra; con la barra llena, cambia de
  /// lugar con la casilla de la barra que diga [swapWith] (lo que había
  /// ahí va a la mochila, a donde estaba [id]). Devuelve la casilla de la
  /// barra, o null si no hay [id].
  int? bringToBar(String id, {required int Function() swapWith}) {
    for (var i = 0; i < hotbarSize; i++) {
      if (slots[i]?.id == id) return i;
    }
    final from = slots.indexWhere((s) => s?.id == id);
    if (from < 0) return null;
    var to = -1;
    for (var i = 0; i < hotbarSize; i++) {
      if (slots[i] == null) {
        to = i;
        break;
      }
    }
    if (to < 0) to = swapWith().clamp(0, hotbarSize - 1);
    final a = slots[from], b = slots[to];
    slots[to] = a;
    slots[from] = b;
    revision++;
    return to;
  }

  /// Parte la pila [i] a la mitad hacia la primera casilla libre de la
  /// mochila (o de la barra). Devuelve dónde quedó la mitad, o null.
  int? split(int i) {
    final s = slots[i];
    if (s == null || s.count < 2) return null;
    final free = _firstFree(preferBag: true);
    if (free == null) return null;
    final half = s.count ~/ 2;
    slots[i] = s.withCount(s.count - half);
    slots[free] = s.withCount(half);
    revision++;
    return free;
  }

  /// Mayús + clic: de la barra a la mochila o al revés.
  void quickMove(int i) {
    final s = slots[i];
    if (s == null) return;
    final inBar = i < hotbarSize;
    final range = inBar
        ? [for (var k = hotbarSize; k < size; k++) k]
        : [for (var k = 0; k < hotbarSize; k++) k];
    var left = s.count;
    for (final k in range) {
      final t = slots[k];
      if (t != null && t.id == s.id && t.count < s.def.stack) {
        final put = (s.def.stack - t.count).clamp(0, left);
        slots[k] = t.withCount(t.count + put);
        left -= put;
        if (left == 0) break;
      }
    }
    if (left > 0) {
      for (final k in range) {
        if (slots[k] == null) {
          slots[k] = s.withCount(left);
          left = 0;
          break;
        }
      }
    }
    slots[i] = left == 0 ? null : s.withCount(left);
    revision++;
  }

  /// Quita la casilla [i] entera (para tirarla al suelo).
  ItemStack? takeSlot(int i) {
    final s = slots[i];
    if (s == null) return null;
    slots[i] = null;
    revision++;
    return s;
  }

  /// Ordena la mochila (no la barra): por tipo y por id, juntando pilas.
  void sort() {
    final totals = <String, int>{};
    for (var i = hotbarSize; i < size; i++) {
      final s = slots[i];
      if (s != null) totals[s.id] = (totals[s.id] ?? 0) + s.count;
      slots[i] = null;
    }
    final ids = totals.keys.toList()
      ..sort((a, b) {
        final ka = Items.of(a).kind.index, kb = Items.of(b).kind.index;
        return ka != kb ? ka.compareTo(kb) : a.compareTo(b);
      });
    var k = hotbarSize;
    for (final id in ids) {
      var left = totals[id]!;
      final cap = Items.of(id).stack;
      while (left > 0 && k < size) {
        final put = left < cap ? left : cap;
        slots[k++] = ItemStack(id, put);
        left -= put;
      }
    }
    revision++;
  }

  int? _firstFree({bool preferBag = false}) {
    final order = preferBag
        ? [for (var i = hotbarSize; i < size; i++) i,
           for (var i = 0; i < hotbarSize; i++) i]
        : [for (var i = 0; i < size; i++) i];
    for (final i in order) {
      if (slots[i] == null) return i;
    }
    return null;
  }

  // ── Guardado ───────────────────────────────────────────────────────

  /// `[[casilla, id, cantidad], …]`. Un id desconocido se conserva.
  List<Object> toJson() => [
        for (var i = 0; i < size; i++)
          if (slots[i] case final s?) [i, s.id, s.count],
      ];

  void loadJson(Object? data) {
    for (var i = 0; i < size; i++) {
      slots[i] = null;
    }
    if (data is! List) return;
    for (final e in data) {
      if (e is! List || e.length < 3) continue;
      final i = e[0], id = e[1], n = e[2];
      if (i is! num || id is! String || n is! num) continue;
      final k = i.toInt();
      if (k < 0 || k >= size || n <= 0) continue;
      slots[k] = ItemStack(id, n.toInt());
    }
    revision++;
  }
}
