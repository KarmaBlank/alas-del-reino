import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../inventory/domain/inventory.dart';
import '../domain/chest_rules.dart';
import '../domain/chest_stacks.dart';
import '../domain/quick_deposit.dart';
import '../domain/storage_category.dart';
import 'storage_grid.dart';

/// Lo que el panel de cofres necesita de la construcción (lo implementa
/// `BuildingController`). Así la UI de cofres no depende de su interior.
abstract interface class ChestHost {
  BuildState get state;
  Inventory get inventory;

  /// Dónde está el jugador (mundo).
  vm.Vector3 get playerPos;

  /// El cofre abierto (null: ninguno o las alforjas).
  int? get openChestId;
  set openChestId(int? id);

  /// Manda un pedido al anfitrión (`construccion.md` §12).
  void sendRequest(Map<String, Object?> req);

  /// Pasa la casilla [i] del cofre a la mochila, o de la mochila al cofre.
  void takeFromChest(int i);
  void putInChest(int i);

  /// Aviso corto (zona B).
  void say(String text);

  /// Ordena la mochila (sin la barra) con [key] y la guarda.
  void sortBag(StorageSort key);
}

/// El estado del panel de cofres (`inventario.md` §4): lado con foco,
/// casilla con foco, filtros y las acciones (depositar, mejorar, tipo,
/// ordenar). Vive con la construcción; la vista solo dibuja.
class ChestStorage {
  ChestStorage(this.host);

  final ChestHost host;

  /// Radio del depósito rápido (§5): un almacén.
  static const depositRange = 6.0;

  /// 0: el cofre; 1: la mochila.
  int side = 0;
  int focus = 0;
  int? hover;
  final StorageFilter chestFilter = StorageFilter();
  final StorageFilter bagFilter = StorageFilter();

  /// Sube con cada cambio de foco o lado (la vista se rearma).
  final ValueNotifier<int> tick = ValueNotifier(0);

  void _bump() => tick.value++;

  int? get chestId => host.openChestId;
  Inventory? get chest => chestId == null ? null : host.state.chests[chestId];
  ChestMeta get meta => host.state.metaOf(chestId ?? -1);
  StorageFilter get filter => side == 0 ? chestFilter : bagFilter;

  /// La pila del cofre abierto, de abajo arriba (§7).
  List<int> get stack {
    final id = chestId;
    final p = id == null ? null : host.state.pieces[id];
    if (p == null) return const [];
    return [
      for (final c in ChestStacks.columnOf(
        id!,
        host.state.placedChestsOf(p.base),
        radius: p.def.radius,
      ))
        c.id,
    ];
  }

  /// Nombre de la pestaña [i] de una pila de [n].
  static String stackLabel(int i, int n) {
    if (n <= 1) return 'Cofre';
    if (i == 0) return 'Abajo';
    if (i == n - 1) return 'Arriba';
    return n == 3 ? 'Medio' : 'Medio $i';
  }

  /// Abre el cofre [i] de la pila (1–4 en el teclado).
  void openStack(int i) {
    final s = stack;
    if (i < 0 || i >= s.length) return;
    host.openChestId = s[i];
    focus = 0;
    _bump();
  }

  /// Al abrir un cofre: foco arriba a la izquierda del cofre.
  void opened() {
    side = 0;
    focus = 0;
    hover = null;
    _bump();
  }

  // ── Teclado (§4) ──

  int get _from => side == 0 ? 0 : Inventory.hotbarSize;
  int get _cols => 8;

  /// Las casillas del lado con foco en el orden en que se ven (con
  /// filtro, solo las que coinciden).
  List<int> get _visible {
    final inv = side == 0 ? chest : host.inventory;
    return inv == null ? const [] : filter.order(inv, from: _from);
  }

  /// Flechas: se mueve por lo que se ve; por el borde pasa al otro lado.
  void move(int dx, int dy) {
    final order = _visible;
    var p = order.indexOf(focus);
    if (p < 0) p = 0;
    final col = p % _cols;
    if (dx != 0) {
      final c = col + dx;
      if ((c < 0 && side == 1) || (c >= _cols && side == 0)) {
        switchSide();
        return;
      }
      p += dx;
    }
    p += dy * _cols;
    if (order.isEmpty) return;
    focus = order[p.clamp(0, order.length - 1)];
    _bump();
  }

  void switchSide() {
    side = 1 - side;
    final order = _visible;
    focus = order.isEmpty ? _from : order.first;
    _bump();
  }

  /// Enter: pasa la pila con foco al otro lado.
  void transfer() {
    side == 0 ? host.takeFromChest(focus) : host.putInChest(focus);
    _bump();
  }

  /// Clic en la grilla del cofre.
  void tapChest(int i) {
    side = 0;
    focus = i;
    host.takeFromChest(i);
    _bump();
  }

  /// Clic en la grilla de la mochila.
  void tapBag(int i) {
    side = 1;
    focus = i;
    host.putInChest(i);
    _bump();
  }

  /// T: toma del cofre todo lo que pasa el filtro.
  void takeFiltered() {
    final c = chest;
    if (c == null) return;
    for (var i = 0; i < c.size; i++) {
      final s = c.slots[i];
      if (s != null && chestFilter.shows(s.id)) host.takeFromChest(i);
    }
    _bump();
  }

  /// R: ordena el lado con foco con el orden elegido.
  void sort([StorageSort? key]) {
    final k = key ?? filter.sort;
    filter.sort = k;
    if (side == 0) {
      final id = chestId;
      if (id != null) {
        host.sendRequest({'k': 'cofre_orden', 'c': id, 'o': k.name});
      }
    } else {
      host.sortBag(k);
    }
    _bump();
  }

  /// R repetida: la siguiente clave de orden.
  void cycleSort() => sort(
    StorageSort.values[(filter.sort.index + 1) % StorageSort.values.length],
  );

  /// El tipo del cofre abierto (§6.2; null: Auto).
  void setTag(StorageCategory? tag) {
    final id = chestId;
    if (id == null) return;
    host.sendRequest({'k': 'cofre_tipo', 'c': id, 'tipo': tag?.name});
    _bump();
  }

  /// El filtro siguiente para los trabajadores (Todo → Solo combustible →
  /// Solo menas → Todo; `progresion_y_automatizacion.md` §4.2).
  void cycleFilter() {
    final id = chestId;
    if (id == null) return;
    const all = ChestFilter.values;
    final next = all[(meta.filter.index + 1) % all.length];
    host.sendRequest({'k': 'cofre_filtro', 'c': id, 'f': next.name});
    _bump();
  }

  /// Los otros cofres de la base del abierto, del más cercano al más
  /// lejano, con su distancia (u): adónde puede acarrear.
  List<(int, double)> get haulTargets {
    final id = chestId;
    final st = host.state;
    final p = id == null ? null : st.pieces[id];
    final b = p == null ? null : st.bases[p.base];
    if (p == null || b == null) return const [];
    final at = b.frame.toWorld(p.x, p.z, p.h);
    final out = <(int, double)>[
      for (final (cid, _) in st.chestsOf(p.base))
        if (cid != id)
          if (st.pieces[cid] case final q?)
            (cid, b.frame.toWorld(q.x, q.z, q.h).distanceTo(at)),
    ]..sort((a, c) => a.$2.compareTo(c.$2));
    return out;
  }

  /// El destino siguiente del acarreo (no → el más cercano → … → no).
  void cycleHaul() {
    final id = chestId;
    if (id == null) return;
    final targets = haulTargets;
    final now = meta.haul;
    final i = targets.indexWhere((t) => t.$1 == now);
    final next = i + 1 < targets.length ? targets[i + 1].$1 : null;
    host.sendRequest({'k': 'cofre_acarreo', 'c': id, 'a': next});
    _bump();
  }

  /// «Acarreo: no» o «Acarreo → cofre a 6 u».
  String get haulLabel {
    final to = meta.haul;
    if (to == null) return 'Acarreo: no';
    for (final (cid, d) in haulTargets) {
      if (cid == to) return 'Acarreo → cofre a ${d.round()} u';
    }
    return 'Acarreo: no';
  }

  /// El tipo siguiente (Auto → Materiales → … → Auto).
  void cycleTag() {
    const all = StorageCategory.values;
    final t = meta.tag;
    final n = t == null ? 0 : all.indexOf(t) + 1;
    setTag(n >= all.length ? null : all[n]);
  }

  // ── Niveles (§6.1) ──

  /// Lo que falta para subir el cofre abierto (vacío: alcanza), o null si
  /// ya está al máximo.
  Map<String, int>? get upgradeMissing {
    final next = meta.level + 1;
    if (next > ChestRules.maxLevel) return null;
    final id = chestId;
    final p = id == null ? null : host.state.pieces[id];
    if (p == null) return null;
    final plan = BuildState.planPayment(
      ChestRules.costTo(next),
      host.inventory,
      host.state.chestsOf(p.base),
    );
    if (plan != null) return const {};
    final out = <String, int>{};
    for (final e in ChestRules.costTo(next).entries) {
      final have = host.state.available(e.key, host.inventory, p.base);
      if (have < e.value) out[e.key] = e.value - have;
    }
    return out;
  }

  /// Si falta la mesa para el nivel siguiente.
  bool get needsWorkbench {
    final id = chestId;
    final p = id == null ? null : host.state.pieces[id];
    if (p == null) return false;
    return ChestRules.needsWorkbench(meta.level + 1) &&
        !host.state.hasUse(p.base, PieceUse.workbench);
  }

  /// U: sube el cofre abierto un nivel.
  void upgrade() {
    final id = chestId;
    final p = id == null ? null : host.state.pieces[id];
    if (p == null) return;
    final next = meta.level + 1;
    if (next > ChestRules.maxLevel) {
      host.say('El cofre ya está al máximo');
      return;
    }
    if (needsWorkbench) {
      host.say('Para el nivel 3: una mesa de trabajo en la base');
      return;
    }
    final plan = BuildState.planPayment(
      ChestRules.costTo(next),
      host.inventory,
      host.state.chestsOf(p.base),
    );
    if (plan == null) {
      host.say('Faltan materiales para mejorar el cofre');
      return;
    }
    host.sendRequest({
      'k': 'cofre_nivel',
      'c': id,
      'n': next,
      'inv': plan.inv,
      'cofres': {for (final e in plan.chests.entries) '${e.key}': e.value},
    });
    _bump();
  }

  // ── Depósito rápido (§5) ──

  /// Los cofres de la base a ≤ [depositRange] del jugador, del más
  /// cercano al más lejano; en una pila, de abajo arriba.
  List<DepositChest> nearbyChests() {
    final pos = host.playerPos;
    final base = host.state.baseAt(pos, extra: 2);
    if (base == null) return const [];
    final placed = host.state.placedChestsOf(base.id);
    final def = Pieces.of(Pieces.cofre)!;
    final cols = ChestStacks.columns(placed, radius: def.radius);
    final near = <(double, List<PlacedChest>)>[];
    for (final col in cols) {
      final b = col.first;
      final d = base.frame.toWorld(b.x, b.z, b.h).distanceTo(pos);
      if (d <= depositRange) near.add((d, col));
    }
    near.sort((a, b) => a.$1.compareTo(b.$1));
    return [
      for (final (_, col) in near)
        for (final c in col)
          if (host.state.chests[c.id] case final inv?)
            (id: c.id, inv: inv, meta: host.state.metaOf(c.id)),
    ];
  }

  /// K: deja la mochila en los cofres cercanos. Devuelve el plan.
  DepositPlan deposit() {
    final plan = QuickDeposit.plan(host.inventory, nearbyChests());
    if (!plan.isEmpty) {
      host.sendRequest({'k': 'deposito', 'd': plan.toJson()});
    }
    host.say(QuickDeposit.notice(plan));
    _bump();
    return plan;
  }

  /// Ocupación «18 / 36».
  String get usage {
    final c = chest;
    if (c == null) return '';
    final used = c.slots.where((s) => s != null).length;
    return '$used / ${c.size}';
  }

  void dispose() {
    chestFilter.dispose();
    bagFilter.dispose();
    tick.dispose();
  }
}
