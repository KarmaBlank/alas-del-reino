import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' show Vector3;

import '../../building/domain/base_grid.dart';
import '../../building/domain/blueprints.dart';
import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../cooking/domain/cooking.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../villages/domain/village.dart';
import 'tower_plan.dart';

/// Una ofrenda de un tramo: cualquier objeto que acepte (§4).
class WorkGift {
  const WorkGift(this.id, this.label, this.amount, this.items);

  final String id, label;
  final int amount;

  /// Los objetos que valen, o null si es una clase ([id]).
  final Set<String>? items;

  bool accepts(String item) => switch (id) {
        'plato' => _dishes.contains(item),
        'pescado' => FishCatalog.isFish(item),
        _ => items!.contains(item),
      };

  static final Set<String> _dishes = {
    for (final d in Dishes.all) ...[d.id, d.fineId],
  };
}

/// Los números de las obras grandes (`obras_grandes.md`).
abstract final class WorksRules {
  /// Segundos por pieza sin hilo y con los pulsos que pide.
  static const slowPiece = 3.0, fastPiece = 0.6;
  static const demand = 6.0, output = 12.0;

  /// Quien firma las piezas que suben solas: nadie las paga ni las deshace.
  static const author = 'obra';

  static const gifts = <List<WorkGift>>[
    [
      WorkGift('lena', 'leña o carbón', 20,
          {'madera', 'carbon', 'carbon_mineral'}),
    ],
    [
      WorkGift('hierro', 'lingotes de hierro', 12, {'lingote_hierro'}),
      WorkGift('cobre', 'lingotes de cobre', 12, {'lingote_cobre'}),
    ],
    [
      WorkGift('plato', 'platos cocinados', 8, null),
      WorkGift('pescado', 'pescados', 8, null),
    ],
    [
      WorkGift('hilo', 'hilo de urdimbre', 24, {'hilo_urdimbre'}),
      WorkGift('brote', 'brotes de luz', 6, {'brote_luz'}),
    ],
  ];

  /// Lo que cuesta una pieza: la mitad que con el martillo (el corazón pone
  /// el resto), y a cambio desarmarla no devuelve nada.
  static Map<String, int> costOf(String type) => {
        for (final e in Pieces.of(type)!.cost.entries)
          e.key: (e.value + 1) ~/ 2,
      };

  /// Piezas por segundo con la fuerza [force] (0–1) de su red.
  static double speed(double force) =>
      1 / slowPiece + (1 / fastPiece - 1 / slowPiece) * force.clamp(0.0, 1.0);
}

/// Busca el sitio (u, v) de la torre en una ruina: el más llano de 40, lejos
/// de muros y calles. De a un candidato, para repartirlo entre cuadros.
class SpotSearch {
  SpotSearch(this.village, this.groundAt);

  final Village village;

  /// El alto del suelo en (u, v), o null si es agua.
  final double? Function(double u, double v) groundAt;

  static const candidates = 40;
  (double, double)? best;
  double _cost = double.infinity;
  int _k = 0;

  bool get done => _k >= candidates;

  void step() {
    if (done) return;
    const half = TowerPlan.size * BaseRules.cell / 2;
    final k = _k++;
    // Espiral de Vogel: cubre el disco sin azar.
    final r = 5 + 26 * math.sqrt((k + 0.5) / candidates);
    final a = k * 2.399963 + village.id;
    final u = r * math.cos(a), w = r * math.sin(a);
    if (!village.clearOf(u, w, 4.5)) return;
    var lo = double.infinity, hi = -double.infinity;
    for (var i = -1; i <= 1; i++) {
      for (var j = -1; j <= 1; j++) {
        final g = groundAt(u + i * half, w + j * half);
        if (g == null) return;
        lo = math.min(lo, g);
        hi = math.max(hi, g);
      }
    }
    final cost = (hi - lo) + r * 0.01;
    if (cost < _cost) {
      _cost = cost;
      best = (u, w);
    }
  }
}

/// Una torre del mundo. Lo que falta sale de las piezas que hay.
class Tower {
  Tower(this.village, this.base, this.heart, this.level);

  /// La ruina, su obra y la pieza del corazón.
  final int village, base, heart;

  /// Nivel de la grilla donde queda el piso.
  final int level;

  /// 0 dormida, 1–4 el tramo en curso, 5 terminada.
  int stage = 0;

  /// Lo que pone el asiento bajo el pie (cimiento, escalones).
  List<List<Object>> feet = const [];
  final Map<String, int> store = {}, given = {};
  final Set<String> helpers = {};

  bool get done => stage > TowerPlan.stages;
  bool get rising => stage > 0 && !done;

  /// Las filas del tramo en curso, en el marco de la obra.
  List<List<Object>> rows() {
    if (!rising) return const [];
    const o = -TowerPlan.size * BaseRules.cell / 2;
    return [
      if (stage == 1) ...feet,
      for (final p in TowerPlan.all[stage - 1]
          .placed(o, o, level * BaseRules.wallHeight, 0))
        Scaffold.row(p),
    ];
  }

  Map<String, Object?> toJson() => {
        'v': village,
        'b': base,
        'c': heart,
        'n': level,
        't': stage,
        if (feet.isNotEmpty) 'pie': feet,
        'tiene': store,
        'dado': given,
        'gente': helpers.toList()..sort(),
      };

  static Tower? fromJson(Object? m) {
    if (m is! Map) return null;
    int? i(String k) => (m[k] as num?)?.toInt();
    final v = i('v'), b = i('b'), c = i('c'), n = i('n');
    if (v == null || b == null || c == null || n == null) return null;
    Map<String, int> counts(Object? x) => {
          if (x is Map)
            for (final e in x.entries)
              if (e.value is num) '${e.key}': (e.value as num).toInt(),
        };
    return Tower(v, b, c, n)
      ..stage = (i('t') ?? 0).clamp(0, TowerPlan.stages + 1)
      ..feet = _rows(m['pie'])
      ..store.addAll(counts(m['tiene']))
      ..given.addAll(counts(m['dado']))
      ..helpers.addAll([for (final g in (m['gente'] as List?) ?? const []) '$g']);
  }

  static List<List<Object>> _rows(Object? x) => [
        if (x is List)
          for (final r in x)
            if (r is List) r.cast<Object>(),
      ];
}

/// Las torres de un mundo (`obras.json`). Decide el anfitrión
/// ([WorksAuthority]); todos aplican los cambios.
class WorksState {
  final Map<int, Tower> towers = {};
  int seq = 0;

  bool get allDone => towers.isNotEmpty && towers.values.every((t) => t.done);

  Tower? ofHeart(int piece) {
    for (final t in towers.values) {
      if (t.heart == piece) return t;
    }
    return null;
  }

  /// Aplica un cambio; devuelve lo que gasta [me] de su mochila.
  Map<String, int> apply(Map<String, Object?> c, BuildState build,
      {required String me}) {
    final s = (c['s'] as num?)?.toInt();
    if (s != null) {
      if (s <= seq) return const {};
      seq = s;
    }
    if (c['k'] == 'ob_nace') {
      final t = Tower.fromJson(c['o']);
      if (t != null) towers[t.village] = t;
      return const {};
    }
    final t = towers[(c['v'] as num?)?.toInt()];
    if (t == null) return const {};
    switch (c['k']) {
      case 'ob_despierta':
        t
          ..stage = math.max(1, t.stage)
          ..feet = Tower._rows(c['pie'])
          ..helpers.add('${c['nombre'] ?? ''}');
      case 'ob_entrega':
        final items = c['o'];
        if (items is! Map) return const {};
        final chest = build.chests[(c['c'] as num?)?.toInt() ?? -1];
        final out = <String, int>{};
        for (final e in items.entries) {
          final item = '${e.key}', n = (e.value as num).toInt();
          _receive(t, item, n);
          chest?.remove(item, n);
          out[item] = n;
        }
        if (chest != null) build.revision++;
        final who = c['nombre'];
        if (who is String && who.isNotEmpty) t.helpers.add(who);
        if (chest == null && c['j'] == me) return out;
      case 'ob_gasta':
        final items = c['o'];
        if (items is! Map) return const {};
        for (final e in items.entries) {
          final left = (t.store[e.key] ?? 0) - (e.value as num).toInt();
          if (left > 0) {
            t.store['${e.key}'] = left;
          } else {
            t.store.remove(e.key);
          }
        }
      case 'ob_tramo':
        t
          ..stage = (c['t'] as num).toInt()
          ..given.clear();
    }
    return const {};
  }

  /// Primero la ofrenda, después las piezas.
  static void _receive(Tower t, String item, int n) {
    var left = n;
    if (t.rising) {
      for (final g in WorksRules.gifts[t.stage - 1]) {
        if (!g.accepts(item)) continue;
        final take = math.min(left, g.amount - (t.given[g.id] ?? 0));
        if (take <= 0) continue;
        t.given[g.id] = (t.given[g.id] ?? 0) + take;
        left -= take;
      }
    }
    if (left > 0) t.store[item] = (t.store[item] ?? 0) + left;
  }

  Map<String, Object?> toJson() => {
        'v': 1,
        's': seq,
        'torres': [for (final t in towers.values) t.toJson()],
      };

  void loadJson(Map<String, Object?> m) {
    seq = ((m['s'] as num?) ?? 0).toInt();
    towers.clear();
    for (final e in (m['torres'] as List?) ?? const []) {
      final t = Tower.fromJson(e);
      if (t != null) towers[t.village] = t;
    }
  }
}

/// Lo que le falta a un tramo: piezas (por material) y ofrendas.
class WorkNeeds {
  WorkNeeds(this.items, this.gifts, this.pieces);

  final Map<String, int> items;
  final List<(WorkGift, int)> gifts;

  /// Piezas que faltan subir.
  final int pieces;

  bool get isEmpty => items.isEmpty && gifts.isEmpty;

  /// Cuántos [item] sirven todavía.
  int roomFor(String item) {
    var n = items[item] ?? 0;
    for (final (g, left) in gifts) {
      if (g.accepts(item)) n += left;
    }
    return n;
  }
}

/// Decide sobre las obras (el anfitrión o quien juega solo).
class WorksAuthority {
  WorksAuthority(this.state, this.build);

  final WorksState state;
  final BuildState build;
  int _s = 0;

  Map<String, Object?> _stamp(Map<String, Object?> c) {
    _s = math.max(_s, state.seq) + 1;
    return {...c, 's': _s};
  }

  /// El andamio del tramo en curso, o null si no hay.
  Scaffold? scaffoldOf(Tower t) {
    for (final sc in build.scaffolds.values) {
      if (sc.base == t.base && sc.name == nameOf(t.stage)) return sc;
    }
    return null;
  }

  static String nameOf(int stage) => 'Torre del hilo, tramo $stage';

  static String _key(String type, double x, double z, double h) =>
      '$type:${(x * 50).round()}:${(z * 50).round()}:${(h * 50).round()}';

  /// Las filas del tramo que todavía no están puestas.
  List<List<Object>> missing(Tower t) {
    final have = {
      for (final p in build.piecesOf(t.base)) _key(p.type, p.x, p.z, p.h),
    };
    double d(Object o) => (o as num).toDouble();
    return [
      for (final r in t.rows())
        if (!have.contains(_key('${r[0]}', d(r[1]), d(r[2]), d(r[3])))) r,
    ];
  }

  WorkNeeds needsOf(Tower t) {
    if (!t.rising) return WorkNeeds(const {}, const [], 0);
    final sc = scaffoldOf(t);
    final cost = <String, int>{};
    for (final p in sc?.pending.values ?? const <PlanPiece>[]) {
      for (final e in WorksRules.costOf(p.type).entries) {
        cost[e.key] = (cost[e.key] ?? 0) + e.value;
      }
    }
    return WorkNeeds(
      {
        for (final e in cost.entries)
          if (e.value > (t.store[e.key] ?? 0))
            e.key: e.value - (t.store[e.key] ?? 0),
      },
      [
        for (final g in WorksRules.gifts[t.stage - 1])
          if ((t.given[g.id] ?? 0) < g.amount)
            (g, g.amount - (t.given[g.id] ?? 0)),
      ],
      sc?.pending.length ?? 0,
    );
  }

  /// Lo que se entrega de [have] (la mochila), lo que sirva.
  static Map<String, int> offerOf(WorkNeeds needs, Map<String, int> have) {
    final items = {...needs.items};
    final gifts = {for (final (g, n) in needs.gifts) g: n};
    final out = <String, int>{};
    for (final e in have.entries) {
      var left = e.value;
      for (final g in gifts.keys) {
        if (!g.accepts(e.key)) continue;
        final n = math.min(left, gifts[g]!);
        gifts[g] = gifts[g]! - n;
        left -= n;
      }
      final n = math.min(left, items[e.key] ?? 0);
      left -= n;
      if (left < e.value) out[e.key] = e.value - left;
    }
    return out;
  }

  /// Un pedido de un jugador: despertar o entregar.
  List<Map<String, Object?>> handle(Map<String, Object?> req) {
    final t = state.towers[(req['v'] as num?)?.toInt()];
    if (t == null) return const [];
    if (req['k'] == 'ob_despertar' && t.stage == 0) {
      return [
        _stamp({
          'k': 'ob_despierta',
          'v': t.village,
          'pie': req['pie'],
          'nombre': req['nombre'],
        }),
      ];
    }
    final items = req['o'];
    if (req['k'] != 'ob_dar' || items is! Map || !t.rising) return const [];
    final give = offerOf(needsOf(t), {
      for (final e in items.entries) '${e.key}': (e.value as num).toInt(),
    });
    if (give.isEmpty) return const [];
    return [
      _stamp({
        'k': 'ob_entrega',
        'v': t.village,
        'o': give,
        'j': req['j'],
        'nombre': req['nombre'],
      }),
    ];
  }

  /// Toma de los cofres [near] lo que falta, de a [handful] por objeto.
  List<Map<String, Object?>> pull(Tower t, Iterable<int> near,
      {int handful = 10}) {
    final out = <Map<String, Object?>>[];
    final needs = needsOf(t);
    if (needs.isEmpty) return out;
    for (final cid in near) {
      final chest = build.chests[cid];
      if (chest == null || chest.isEmpty) continue;
      final has = <String, int>{};
      for (final s in chest.slots) {
        if (s == null || needs.roomFor(s.id) <= 0) continue;
        has[s.id] = math.min((has[s.id] ?? 0) + s.count, handful);
      }
      final give = offerOf(needs, has);
      if (give.isEmpty) continue;
      out.add(_stamp(
          {'k': 'ob_entrega', 'v': t.village, 'c': cid, 'o': give}));
      break; // el que sigue, en la próxima vuelta: ya cambió lo que falta
    }
    return out;
  }

  /// La próxima pieza que se puede pagar, de abajo hacia arriba.
  (int, Map<String, int>)? next(Tower t, {Set<int> skip = const {}}) {
    final sc = scaffoldOf(t);
    if (sc == null) return null;
    (int, Map<String, int>)? best;
    var bh = double.infinity, bi = 1 << 30;
    for (final e in sc.pending.entries) {
      final h = e.value.h;
      if (h > bh + 1e-6 || (h > bh - 1e-6 && e.key > bi)) continue;
      if (skip.contains(e.key)) continue;
      final cost = WorksRules.costOf(e.value.type);
      if (cost.entries.any((c) => (t.store[c.key] ?? 0) < c.value)) continue;
      best = (e.key, cost);
      bh = h;
      bi = e.key;
    }
    return best;
  }

  Map<String, Object?> spend(Tower t, Map<String, int> cost) =>
      _stamp({'k': 'ob_gasta', 'v': t.village, 'o': cost});

  Map<String, Object?> born(Tower t) => _stamp({'k': 'ob_nace', 'o': t.toJson()});

  /// El tramo que sigue, si este ya está.
  Map<String, Object?>? advance(Tower t) {
    if (!t.rising || scaffoldOf(t) != null || !needsOf(t).isEmpty) return null;
    return _stamp({'k': 'ob_tramo', 'v': t.village, 't': t.stage + 1});
  }
}

/// Lo que se guardó en dos archivos y pudo quedar a medias
/// (`obras_grandes.md` §7).
abstract final class WorksRepair {
  /// Torres cuyo corazón ya no está en la obra: se vuelven a poner.
  static List<int> lost(WorksState s, BuildState b) => [
        for (final t in s.towers.values)
          if (b.pieces[t.heart]?.type != Pieces.corazonTorre ||
              b.pieces[t.heart]?.base != t.base)
            t.village,
      ];

  /// Un corazón de la obra sin torre, a menos de [reach] de [at].
  static PieceRecord? orphan(WorksState s, BuildState b, Vector3 at,
      {double reach = 60}) {
    for (final base in b.bases.values) {
      if (base.center.distanceTo(at) > reach) continue;
      for (final p in b.piecesOf(base.id)) {
        if (p.type == Pieces.corazonTorre && s.ofHeart(p.id) == null) return p;
      }
    }
    return null;
  }
}

/// Los arcos entre torres terminadas (§6): el árbol más corto.
abstract final class WorksWeave {
  static List<(int, int)> pairs(int n, double Function(int a, int b) far) {
    if (n < 2) return const [];
    final inTree = <int>{0};
    final out = <(int, int)>[];
    while (inTree.length < n) {
      var a = -1, b = -1, d = double.infinity;
      for (final i in inTree) {
        for (var j = 0; j < n; j++) {
          if (inTree.contains(j)) continue;
          final x = far(i, j);
          if (x < d) {
            d = x;
            a = i;
            b = j;
          }
        }
      }
      inTree.add(b);
      out.add((a, b));
    }
    return out;
  }
}
