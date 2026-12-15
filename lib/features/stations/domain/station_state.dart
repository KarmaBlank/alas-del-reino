import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../building/domain/build_state.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/recipes.dart';
import '../../storage/domain/chest_rules.dart';
import '../../storage/domain/storage_category.dart';
import 'fuel.dart';
import 'tool_tiers.dart';

/// Números y tablas de las estaciones (`estaciones.md`).
abstract final class StationRules {
  /// E abre el panel a menos de esto (u).
  static const reach = 1.6;

  /// La barra de progreso sobre la estación se ve a menos de esto (u).
  static const barReach = 6.0;

  /// Pedidos por estación y unidades por pedido.
  static const maxOrders = 8, maxPerOrder = 20;

  /// Lo que vale quien atiende: un viajero y una ayudante (§4).
  static const playerSpeed = 1.0, helperSpeed = 0.75, maxSpeed = 2.0;

  /// La pieza de cada estación (`construccion.md` §7, `estaciones.md` §1).
  static const pieceOf = <Station, String>{
    Station.workbench: 'mesa_trabajo',
    Station.kiln: 'horno',
    Station.mason: 'mesa_cantero',
    Station.loom: 'telar',
    Station.anvil: 'yunque',
    Station.woodpile: 'lenera',
  };

  static final Map<String, Station> _byPiece = {
    for (final e in pieceOf.entries) e.value: e.key,
  };

  /// La estación que es la pieza [type], o null.
  static Station? ofPiece(String type) => _byPiece[type];

  /// Segundos por unidad de cada estación cuando la receta no dice.
  static double defaultSeconds(Station s) => switch (s) {
        Station.workbench => 6,
        Station.kiln => 8,
        Station.loom => 6,
        Station.anvil => 10,
        Station.mason => 4,
        Station.woodpile => 15,
        Station.hand || Station.campfire || Station.haul => 0,
      };

  static double secondsOf(Recipe r) =>
      r.seconds ?? defaultSeconds(r.station);

  /// Las recetas de [s], en el orden del catálogo.
  static List<Recipe> recipesOf(Station s) =>
      [for (final r in Recipes.all) if (r.station == s) r];

  static String nameOf(Station s) => switch (s) {
        Station.workbench => 'Mesa de trabajo',
        Station.kiln => 'Horno',
        Station.mason => 'Mesa de cantero',
        Station.loom => 'Telar',
        Station.anvil => 'Yunque',
        Station.woodpile => 'Leñera',
        Station.haul => 'Acarreo',
        Station.campfire => 'Fogata',
        Station.hand => 'A mano',
      };

  /// Una ayudante se anota como `c:<semilla>` (criatura) o `h:<id>`
  /// (gente, `granja.md` §9.7); lo demás es un viajero.
  static bool isHelper(String worker) =>
      worker.startsWith('c:') || worker.startsWith('h:');

  /// Lo que se mantiene en un pedido permanente, por omisión (§4).
  static const defaultKeep = 20;

  static double speedOf(String worker) =>
      isHelper(worker) ? helperSpeed : playerSpeed;

  /// Gente contratada (`h:<id>`, `granja.md` §9.4).
  static bool isPerson(String worker) => worker.startsWith('h:');
}

/// El puesto y su logística agnóstica (`progresion_y_automatizacion.md`
/// §4.2): quien trabaja una estación solo conoce lo que tiene al lado.
abstract final class PostRules {
  /// Los cofres a ≤ esto de la estación son «los de al lado» (u).
  static const reach = 8.0;

  /// Unidades que leña la gente con un hacha antes de gastarla (§4.1: se
  /// gasta despacio).
  static const axeUses = 40;

  /// Calor por segundo que da la llama de una criatura de fuego que
  /// atiende un horno (§4.1: combustible lento, una madera cada 30 s).
  static const flameHeat = 1 / 30;

  /// Los cofres de la estación [id]: los de al lado (≤ [reach]), del más
  /// cercano al más lejano; si no tiene ninguno al lado, los de la base
  /// del más viejo al más nuevo (lo de antes).
  static List<(int, Inventory)> chestsFor(BuildState build, int id) {
    final p = build.pieces[id];
    if (p == null) return const [];
    final all = build.chestsOf(p.base);
    final at = StationState.positionOf(build, id);
    if (at == null) return all;
    final near = <(int, Inventory, double)>[];
    for (final (cid, c) in all) {
      final d = StationState.positionOf(build, cid)?.distanceTo(at);
      if (d != null && d <= reach) near.add((cid, c, d));
    }
    if (near.isEmpty) return all;
    near.sort((a, b) {
      final c = a.$3.compareTo(b.$3);
      return c != 0 ? c : a.$1.compareTo(b.$1);
    });
    return [for (final (cid, c, _) in near) (cid, c)];
  }

  /// Si el cofre [id] acepta [item] de un trabajador: su tipo
  /// (`inventario.md` §7) y su filtro (§4.2, regla 3); sin nada, todo.
  static bool accepts(BuildState build, int id, String item) {
    final m = build.chestMeta[id];
    if (m == null) return true;
    final tag = m.tag;
    if (tag != null && StorageCategory.of(item) != tag) return false;
    return passes(m.filter, item);
  }

  /// Si [item] pasa el filtro [f].
  static bool passes(ChestFilter f, String item) => switch (f) {
        ChestFilter.all => true,
        ChestFilter.fuel => Fuel.isFuel(item),
        ChestFilter.ores => isOre(item),
      };

  /// Las menas (lo que se funde): `mena_…`.
  static bool isOre(String item) => item.startsWith('mena_');

  // ── El cofre de acarreo (§4.2) ─────────────────────────────────────

  /// Segundos de cada vuelta a ×1 y cuánto lleva por vuelta.
  static const haulSeconds = 12.0, haulLoad = 8;

  /// El cofre al que acarrea [id] (null: no acarrea o ya no existe).
  static int? haulTarget(BuildState build, int id) {
    final to = build.chestMeta[id]?.haul;
    if (to == null || to == id) return null;
    final a = build.pieces[id], b = build.pieces[to];
    if (a == null || b == null || a.base != b.base) return null;
    if (!build.chests.containsKey(id) || !build.chests.containsKey(to)) {
      return null;
    }
    return to;
  }

  /// Una vuelta de acarreo de [from] a [to]: hasta [haulLoad] de lo que
  /// [to] acepta y le cabe, en el orden de las casillas de [from].
  static Map<String, int> haulTrip(BuildState build, int from, int to) {
    final a = build.chests[from], b = build.chests[to];
    if (a == null || b == null) return const {};
    final out = <String, int>{};
    var left = haulLoad;
    final room = <String, int>{};
    for (final s in a.slots) {
      if (left <= 0) break;
      if (s == null) continue;
      final id = s.id;
      if (!accepts(build, to, id)) continue;
      final have = a.count(id) - (out[id] ?? 0);
      final fits = (room[id] ??= b.roomFor(id)) - (out[id] ?? 0);
      final n = [have, fits, left].reduce(math.min);
      if (n <= 0) continue;
      out[id] = (out[id] ?? 0) + n;
      left -= n;
    }
    return out;
  }

  /// El mejor hacha de los cofres de al lado de [id]: (cofre, hacha).
  static (int, String)? bestAxe(BuildState build, int id) {
    (int, String)? best;
    var tier = -1;
    for (final (cid, c) in chestsFor(build, id)) {
      for (final t in ToolTiers.all) {
        if (t.kind != ToolKind.axe || t.tier <= tier) continue;
        if (c.count(t.id) > 0) {
          tier = t.tier;
          best = (cid, t.id);
        }
      }
    }
    return best;
  }
}

/// Un pedido de la cola: [left] unidades de [recipe] que encargó [who],
/// con lo que adelantó de su mochila ([paid]). Uno **permanente** ([keep])
/// no se acaba: hace mientras en los cofres de la base haya menos de
/// [keep] del resultado (`granja.md` §9.7).
class StationOrder {
  StationOrder(this.id, this.recipe, this.left, this.who,
      [Map<String, int>? paid, this.keep])
      : paid = paid ?? {};

  final int id;
  final String recipe;
  int left;
  final String who;
  final Map<String, int> paid;
  final int? keep;

  Recipe? get def => Recipes.byId(recipe);

  Map<String, Object?> toJson() => {
        'o': id,
        'r': recipe,
        'n': left,
        'j': who,
        if (paid.isNotEmpty) 'p': paid,
        'm': ?keep,
      };

  static StationOrder? fromJson(Object? m) {
    if (m is! Map || m['r'] is! String) return null;
    return StationOrder(_int(m['o']), m['r'] as String, _int(m['n']),
        (m['j'] as String?) ?? '', _items(m['p']), (m['m'] as num?)?.toInt());
  }
}

/// La unidad a medias: de qué pedido, cuánto le falta (s), cuánto dura y
/// lo que ya se gastó en ella (vuelve si se cancela).
class StationUnit {
  StationUnit(this.order, this.left, this.total, this.used);

  final int order;
  double left;
  final double total;
  final Map<String, int> used;

  double get progress =>
      total <= 0 ? 1 : (1 - left / total).clamp(0.0, 1.0).toDouble();

  Map<String, Object?> toJson() =>
      {'o': order, 'l': left, 't': total, 'g': used};

  static StationUnit? fromJson(Object? m) {
    if (m is! Map) return null;
    return StationUnit(
        _int(m['o']), _d(m['l']), _d(m['t']), _items(m['g']));
  }
}

/// La cola de una estación (la pieza [id] de la obra).
class StationQueue {
  StationQueue(this.id);

  final int id;
  final List<StationOrder> orders = [];
  StationUnit? unit;

  /// Lo hecho que no cupo en un cofre, y lo devuelto al cancelar.
  final Map<String, int> tray = {};

  /// Quién atiende ahora (no se guarda).
  final Set<String> workers = {};

  /// El calor que sobró del último combustible (`Fuel`): lo usa la unidad
  /// siguiente.
  double heat = 0;

  /// La leñera: el hacha que tomó de un cofre de al lado y las unidades
  /// que le quedan (la gente solo leña con hacha, §4.1). Se guarda.
  String? axe;
  int axeLeft = 0;

  /// Si es una leñera (lo anota quien arma la cola).
  bool woodpile = false;

  /// Las criaturas de fuego que atienden un horno: su llama calienta
  /// (§4.1). No se guarda: lo manda quien atiende, como [workers].
  final Set<String> flames = {};

  /// Con un hacha que todavía sirve.
  bool get hasAxe => axe != null && axeLeft > 0;

  bool get idle => orders.isEmpty && unit == null;

  /// Qué tan rápido avanza (0: nadie atiende).
  double get speed {
    var s = 0.0;
    for (final w in workers) {
      // En la leñera la gente necesita hacha y rinde según su tier.
      if (woodpile && StationRules.isPerson(w)) {
        if (hasAxe) s += StationRules.speedOf(w) * ToolTiers.power(axe);
        continue;
      }
      s += StationRules.speedOf(w);
    }
    return math.min(s, StationRules.maxSpeed);
  }

  StationOrder? orderById(int id) {
    for (final o in orders) {
      if (o.id == id) return o;
    }
    return null;
  }

  Map<String, Object?> toJson({bool live = false}) => {
        'i': id,
        'p': [for (final o in orders) o.toJson()],
        if (unit != null) 'u': unit!.toJson(),
        if (tray.isNotEmpty) 'b': tray,
        if (heat > 0) 'h': heat,
        if (axe != null) 'ha': axe,
        if (axe != null) 'hu': axeLeft,
        if (live && workers.isNotEmpty) 'w': workers.toList(),
      };
}

/// Una estación con trabajo, para las ayudantes (`estaciones.md` §4.1):
/// el pedido de ahora, si le faltan materiales y, si es permanente,
/// cuánto mantener y cuánto hay.
typedef OpenStation = ({
  int station,
  Station kind,
  String recipe,
  Vector3 at,
  Set<String> workers,
  bool missing,
  int? keep,
  int? have,
});

/// Lo que un cambio hace en mi mochila.
class StationEffect {
  final Map<String, int> gained = {}, spent = {};
}

/// Las colas de todas las estaciones de un mundo (`estaciones.md` §4,
/// §5). Como `BuildState`: todas las PCs tienen una copia, **solo el
/// anfitrión** decide (`StationAuthority`) y todos aplican los cambios
/// en orden con [apply]. Los cofres son los de [BuildState]. Dart puro.
class StationState {
  final Map<int, StationQueue> queues = {};
  int seq = 0;
  int nextId = 1;

  /// Sube con cada cambio (la UI se rearma solo entonces).
  int revision = 0;

  StationQueue queueOf(int id) => queues[id] ??= StationQueue(id);

  /// La estación que es la pieza [id] de [build], o null.
  static Station? stationOf(BuildState build, int id) {
    final p = build.pieces[id];
    return p == null ? null : StationRules.ofPiece(p.type);
  }

  /// Dónde está la pieza [id] en el mundo.
  static Vector3? positionOf(BuildState build, int id) {
    final p = build.pieces[id];
    final b = p == null ? null : build.bases[p.base];
    if (p == null || b == null) return null;
    return b.frame.toWorld(p.x, p.z, p.h);
  }

  /// Avanza las unidades [dt] s con quien las atiende. El anfitrión lo
  /// hace en [StationAuthority.tick]; un invitado, solo para la barra.
  /// [only]: solo esas colas (la cuenta de una base dormida, `PostSim`).
  void advance(double dt, {Set<int>? only}) {
    for (final q in queues.values) {
      if (only != null && !only.contains(q.id)) continue;
      // La llama de las criaturas de fuego: combustible lento, hasta el
      // calor de una unidad.
      if (q.flames.isNotEmpty && q.heat < 1) {
        q.heat = math.min(
            1.0, q.heat + dt * PostRules.flameHeat * q.flames.length);
      }
      final u = q.unit;
      if (u == null) continue;
      u.left = math.max(0, u.left - dt * q.speed);
    }
  }

  /// Los trabajos de la base [base] (§4.1): estaciones con un pedido por
  /// hacer. El de ahora es el de la unidad a medias, o el primero que se
  /// puede empezar; si ninguno, el primero sin cumplir, con [missing].
  /// Los permanentes ya cumplidos no cuentan.
  List<OpenStation> openJobs(BuildState build, int base) {
    final out = <OpenStation>[];
    // Los cofres de acarreo con algo que llevar (§4.2).
    for (final (id, _) in build.chestsOf(base)) {
      final to = PostRules.haulTarget(build, id);
      if (to == null) continue;
      final trip = PostRules.haulTrip(build, id, to);
      final at = positionOf(build, id);
      if (trip.isEmpty || at == null) continue;
      out.add((
        station: id,
        kind: Station.haul,
        recipe: trip.keys.first,
        at: at,
        workers: {...?queues[id]?.workers},
        missing: false,
        keep: null,
        have: null,
      ));
    }
    for (final q in queues.values) {
      final p = build.pieces[q.id];
      if (p == null || p.base != base) continue;
      final kind = StationRules.ofPiece(p.type);
      final at = positionOf(build, q.id);
      if (kind == null || at == null) continue;
      StationOrder? order;
      var missing = false;
      if (q.unit case final u?) {
        order = q.orderById(u.order);
      } else {
        for (final o in q.orders) {
          if (planUnit(build, q, o) != null) {
            order = o;
            break;
          }
        }
        if (order == null) {
          for (final o in q.orders) {
            if (!satisfied(build, q, o)) {
              order = o;
              missing = true;
              break;
            }
          }
        }
      }
      if (order == null) continue;
      out.add((
        station: q.id,
        kind: kind,
        recipe: order.recipe,
        at: at,
        workers: {...q.workers},
        missing: missing,
        keep: order.keep,
        have: order.keep == null ? null : haveOf(build, q, order),
      ));
    }
    return out;
  }

  /// Cuántos del resultado de [o] hay en los cofres de la base.
  static int haveOf(BuildState build, StationQueue q, StationOrder o) {
    final p = build.pieces[q.id];
    final item = o.def?.result;
    if (p == null || item == null) return 0;
    var n = 0;
    for (final (_, c) in PostRules.chestsFor(build, q.id)) {
      n += c.count(item);
    }
    return n;
  }

  /// Un permanente con lo que pide ya en los cofres: espera sin faltar
  /// nada.
  static bool satisfied(BuildState build, StationQueue q, StationOrder o) =>
      o.keep != null && haveOf(build, q, o) >= o.keep!;

  /// Cómo pagar una unidad de [o]: primero su adelanto, lo que falte de
  /// los cofres de la base (del más viejo al más nuevo), y el combustible
  /// que pida (`Fuel`) con el mismo orden. null si no alcanza. [heat]: el
  /// calor que queda en la estación después.
  static ({
    Map<String, int> paid,
    Map<int, Map<String, int>> chests,
    double heat,
  })? planUnit(BuildState build, StationQueue q, StationOrder o) {
    final r = o.def;
    final p = build.pieces[q.id];
    if (r == null || p == null || satisfied(build, q, o)) return null;
    final paid = <String, int>{};
    final fromChests = <int, Map<String, int>>{};
    final chests = PostRules.chestsFor(build, q.id);
    for (final e in r.ingredients.entries) {
      var need = e.value;
      final mine = math.min(need, o.paid[e.key] ?? 0);
      if (mine > 0) paid[e.key] = mine;
      need -= mine;
      for (final (id, c) in chests) {
        if (need <= 0) break;
        final take = math.min(need, c.count(e.key));
        if (take <= 0) continue;
        (fromChests[id] ??= {})[e.key] = take;
        need -= take;
      }
      if (need > 0) return null;
    }
    // El combustible (`progresion_y_automatizacion.md` §2): primero el
    // calor que sobró, después lo adelantado y los cofres.
    final want = Fuel.needOf(r);
    var heat = q.heat;
    if (want > 0 && heat < want - 1e-9) {
      final have = <String, int>{
        for (final f in Fuel.values.keys)
          f: math.max(0, (o.paid[f] ?? 0) - (paid[f] ?? 0)),
      };
      final fromPaid = Fuel.cover(want - heat, have);
      if (fromPaid != null) {
        for (final e in fromPaid.take.entries) {
          paid[e.key] = (paid[e.key] ?? 0) + e.value;
        }
        heat += fromPaid.heat;
      } else {
        // Lo adelantado entero y el resto de los cofres.
        for (final e in have.entries) {
          if (e.value <= 0) continue;
          paid[e.key] = (paid[e.key] ?? 0) + e.value;
          heat += Fuel.valueOf(e.key) * e.value;
        }
        for (final (id, c) in chests) {
          if (heat >= want - 1e-9) break;
          final left = <String, int>{
            for (final f in Fuel.values.keys)
              f: c.count(f) - (fromChests[id]?[f] ?? 0),
          };
          final got = Fuel.cover(want - heat, left);
          final take = got?.take ?? {
            for (final e in left.entries)
              if (e.value > 0) e.key: e.value,
          };
          for (final e in take.entries) {
            final m = fromChests[id] ??= {};
            m[e.key] = (m[e.key] ?? 0) + e.value;
            heat += Fuel.valueOf(e.key) * e.value;
          }
        }
        if (heat < want - 1e-9) return null;
      }
    }
    return (paid: paid, chests: fromChests, heat: heat - want);
  }

  /// Si el pedido [o] se puede empezar ya (para «Faltan materiales»).
  bool canStart(BuildState build, StationQueue q, StationOrder o) =>
      planUnit(build, q, o) != null;

  /// Le faltan materiales (un permanente cumplido no: espera).
  bool lacks(BuildState build, StationQueue q, StationOrder o) =>
      !satisfied(build, q, o) && planUnit(build, q, o) == null;

  // ── Aplicar cambios ────────────────────────────────────────────────

  /// Aplica un cambio del anfitrión. [me] es mi id; lo que me toca va en
  /// el efecto (lo suma o lo quita la fase 3).
  StationEffect apply(Map<String, Object?> c, BuildState build,
      {required String me}) {
    final fx = StationEffect();
    final s = (c['s'] as num?)?.toInt();
    if (s != null) {
      if (s <= seq) return fx;
      seq = s;
    }
    void add(Map<String, int> to, Map<String, int> m) {
      for (final e in m.entries) {
        if (e.value > 0) to[e.key] = (to[e.key] ?? 0) + e.value;
      }
    }

    final id = _int(c['i']);
    switch (c['k']) {
      case 'est_orden':
        final o = StationOrder(_int(c['o']), c['r'] as String? ?? '',
            _int(c['n']), c['j'] as String? ?? '', _items(c['inv']),
            (c['m'] as num?)?.toInt());
        queueOf(id).orders.add(o);
        _bump(o.id);
        if (o.who == me) add(fx.spent, o.paid);
      case 'est_cancelada':
        final q = queues[id];
        if (q == null) break;
        final o = q.orderById(_int(c['o']));
        if (o == null) break;
        q.orders.remove(o);
        add(q.tray, o.paid);
        if (q.unit?.order == o.id) {
          add(q.tray, q.unit!.used);
          q.unit = null;
        }
      case 'est_atiende':
        final q = queueOf(id);
        final w = c['w'] as String? ?? '';
        c['on'] == true ? q.workers.add(w) : q.workers.remove(w);
        c['on'] == true && c['fuego'] == true
            ? q.flames.add(w)
            : q.flames.remove(w);
        q.woodpile = stationOf(build, id) == Station.woodpile;
        // El anfitrión dice cuánto le falta a la unidad: así se empareja.
        if (c['l'] case final num l) q.unit?.left = l.toDouble();
      case 'est_empieza':
        final q = queueOf(id);
        final o = q.orderById(_int(c['o']));
        if (o == null) break;
        final paid = _items(c['pago']);
        for (final e in paid.entries) {
          final left = (o.paid[e.key] ?? 0) - e.value;
          left > 0 ? o.paid[e.key] = left : o.paid.remove(e.key);
        }
        final used = {...paid};
        final m = c['cofres'];
        if (m is Map) {
          for (final e in m.entries) {
            final chest = build.chests[int.tryParse('${e.key}') ?? -1];
            final items = _items(e.value);
            if (chest == null) continue;
            for (final i in items.entries) {
              chest.remove(i.key, i.value);
            }
            add(used, items);
          }
          build.revision++;
        }
        final sec = _d(c['sec']);
        q.unit = StationUnit(o.id, sec, sec, used);
        if (c['h'] case final num h) q.heat = h.toDouble();
      case 'est_hecho':
        final q = queues[id];
        if (q == null) break;
        final o = q.orderById(_int(c['o']));
        q.unit = null;
        // La gente de la leñera gasta el hacha (§4.1).
        if (c['hu'] case final num hu) {
          q.axeLeft = hu.toInt();
          if (q.axeLeft <= 0) q.axe = null;
        }
        // Un permanente no se acaba (§4).
        if (o != null && o.keep == null && --o.left <= 0) q.orders.remove(o);
        final item = c['item'] as String? ?? '';
        var n = _int(c['n']);
        if (c['para'] case final String to) {
          if (to == me) fx.gained[item] = (fx.gained[item] ?? 0) + n;
          break;
        }
        final chest = build.chests[_int(c['c'])];
        if (chest != null) {
          n = chest.add(item, n);
          build.revision++;
        }
        if (n > 0) q.tray[item] = (q.tray[item] ?? 0) + n;
      case 'est_acarreo':
        // Una vuelta del cofre de acarreo [id] al cofre `a` (§4.2).
        final from = build.chests[id];
        final to = build.chests[_int(c['a'])];
        if (from != null && to != null) {
          for (final e in _items(c['o']).entries) {
            final took = math.min(e.value, from.count(e.key));
            from.remove(e.key, took);
            final left = to.add(e.key, took);
            // Lo que no cupo (otro jugador llenó el cofre) vuelve.
            if (left > 0) from.add(e.key, left);
          }
          build.revision++;
        }
      case 'est_hacha':
        // La leñera toma un hacha del cofre de al lado (la gente leña con
        // hacha, §4.1).
        final q = queueOf(id);
        final axe = c['ha'] as String? ?? '';
        build.chests[_int(c['c'])]?.remove(axe, 1);
        build.revision++;
        q
          ..axe = axe
          ..axeLeft = PostRules.axeUses;
      case 'est_recogida':
        final q = queues[id];
        if (q == null) break;
        final items = _items(c['o']);
        for (final e in items.entries) {
          final left = (q.tray[e.key] ?? 0) - e.value;
          left > 0 ? q.tray[e.key] = left : q.tray.remove(e.key);
        }
        if (c['j'] == me) add(fx.gained, items);
      case 'est_borrada':
        queues.remove(id);
        final m = c['cofres'];
        if (m is Map) {
          for (final e in m.entries) {
            final chest = build.chests[int.tryParse('${e.key}') ?? -1];
            if (chest == null) continue;
            for (final i in _items(e.value).entries) {
              chest.add(i.key, i.value);
            }
          }
          build.revision++;
        }
        if (c['j'] == me) add(fx.gained, _items(c['o']));
    }
    revision++;
    return fx;
  }

  void _bump(int id) {
    if (id >= nextId) nextId = id + 1;
  }

  // ── Guardado ───────────────────────────────────────────────────────

  static const formatVersion = 1;

  /// [live]: con quién atiende (para pasarle el mundo a un invitado).
  Map<String, Object?> toJson({bool live = false}) => {
        'v': formatVersion,
        'seq': seq,
        'next': nextId,
        'colas': [
          for (final q in queues.values)
            if (!q.idle || q.tray.isNotEmpty || (live && q.workers.isNotEmpty))
              q.toJson(live: live),
        ],
      };

  void loadJson(Map<String, Object?> m) {
    queues.clear();
    seq = _int(m['seq']);
    nextId = math.max(1, _int(m['next']));
    for (final e in (m['colas'] as List?) ?? const []) {
      if (e is! Map) continue;
      final q = queueOf(_int(e['i']));
      for (final o in (e['p'] as List?) ?? const []) {
        final r = StationOrder.fromJson(o);
        if (r == null) continue;
        q.orders.add(r);
        _bump(r.id);
      }
      q.unit = StationUnit.fromJson(e['u']);
      q.tray.addAll(_items(e['b']));
      q.heat = _d(e['h']);
      q.axe = e['ha'] as String?;
      q.axeLeft = _int(e['hu']);
      for (final w in (e['w'] as List?) ?? const []) {
        if (w is String) q.workers.add(w);
      }
    }
    revision++;
  }
}

// ── Ayudas de JSON ───────────────────────────────────────────────────

int _int(Object? v) => (v as num?)?.toInt() ?? 0;
double _d(Object? v) => (v as num?)?.toDouble() ?? 0;

Map<String, int> _items(Object? m) => {
      if (m is Map)
        for (final e in m.entries)
          if (_int(e.value) > 0) '${e.key}': _int(e.value),
    };
