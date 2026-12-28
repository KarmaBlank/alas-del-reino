import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../inventory/domain/item_catalog.dart';
import 'chopping.dart';
import 'falling_log.dart';
import 'planted_trees.dart';
import 'resource_nodes.dart';
import 'tree_chop.dart';

/// Un árbol derribado: lo que queda (tocón) y lo que hace falta para el
/// rebrote (§5.6).
class Felled {
  Felled({
    required this.time,
    required this.base,
    required this.up,
    required this.height,
    required this.radius,
    required this.pine,
    this.stumpBroken = false,
    this.burned = false,
    HitState? stumpHits,
    double? cutHeight,
  })  : stumpHits = stumpHits ?? HitState(),
        cutHeight = cutHeight ?? ResourceNode.cutHeight(height);

  final double time;
  final Vector3 base, up;
  final double height, radius;

  /// Altura del corte (y del tocón) sobre la base: donde pegó el hacha
  /// (§5.13).
  final double cutHeight;
  final bool pine;
  bool stumpBroken;

  /// Se quemó (`fuego.md` §7.1): queda el fuste chamuscado y rebrota
  /// igual que uno talado.
  final bool burned;
  final HitState stumpHits;
}

/// Un tronco caído (entero o corto). Su pose la mueve la física de cada
/// PC; el anfitrión manda la final al dormirse (§10.2).
class LogRecord {
  LogRecord({
    required this.id,
    required this.tree,
    required this.center,
    required this.axis,
    required this.length,
    required this.radius,
    required this.short,
    this.settled = false,
    this.fall,
    this.touched = 0,
    this.bites = const [],
    HitState? hits,
  }) : hits = hits ?? HitState();

  final int id, tree;
  Vector3 center, axis;
  final double length, radius;

  /// Corto: se deshace en madera; si no, se parte en troncos cortos.
  final bool short;
  bool settled;

  /// Hacia dónde cae (solo el tronco entero recién derribado, de pie).
  final Vector3? fall;

  /// Las mordidas con que cayó, con la del último golpe (para partir la
  /// malla del árbol). No se guardan: solo sirven mientras cae.
  final List<ChopBite> bites;
  final HitState hits;

  /// La última vez que alguien lo tocó (nació, un hachazo, un empujón):
  /// a [WorldChanges.expireAfter] de esa hora se funde y se borra
  /// (`rendimiento.md` §9.6).
  double touched;
}

/// Un objeto suelto en el suelo (§6). Sin tocarlo, a
/// [WorldChanges.expireAfter] se funde y se borra (`rendimiento.md` §9.6).
class DropRecord {
  DropRecord(this.id, this.item, this.count, this.position,
      {this.touched = 0});
  final int id;
  final String item;
  int count;
  final Vector3 position;

  /// Cuándo cayó (o se le juntó otro igual).
  double touched;
}

/// Una fogata o un lecho colocado (§7.4).
class PlacedRecord {
  PlacedRecord(this.id, this.type, this.position, this.up, this.yaw,
      this.author);
  final int id;
  final String type;
  final Vector3 position, up;
  final double yaw;
  final String author;
}

/// Los cambios de los jugadores sobre la semilla (§10.2). Todas las PCs
/// tienen una copia; **solo el anfitrión** decide qué cambios hay
/// ([WorldAuthority]) y los demás los aplican con [apply] en el orden en
/// que llegan.
class WorldChanges implements NodeStateView {
  final Map<int, TreeHits> hits = {};
  final Map<int, double> taken = {};
  /// Cuándo se sacudió cada arbusto (§5.7): sus bayas y sus ramas vuelven
  /// a [ChopTuning.smallRegrow] de esa hora. Se guarda con la clave
  /// `bayas` (la de antes) para no romper los mundos guardados.
  final Map<int, double> berries = {};
  final Map<int, Felled> felled = {};

  /// Golpes de pico de cada piedra a medio picar (§5.12): no se curan.
  final Map<int, HitState> chipped = {};

  /// Piedras rotas (id → hora): no vuelven (§5.12).
  final Map<int, double> broken = {};
  final Map<int, LogRecord> logs = {};
  final Map<int, DropRecord> drops = {};
  final Map<int, PlacedRecord> placed = {};

  /// Árboles de semilla (§5.16), por id ([PlantedIds]).
  final Map<int, PlantedTree> planted = {};

  /// El próximo id para troncos, sueltos y piezas (lo usa el anfitrión).
  int nextId = 1;

  /// Último número de orden aplicado.
  int seq = 0;

  @override
  int revision = 0;

  /// Tope de objetos sueltos (§6): al pasarse, los viejos se juntan.
  static const maxDrops = 200;

  /// Troncos y sueltos sin tocar se funden y se borran a esta edad (s;
  /// `rendimiento.md` §9.6): el fundido dura [expireFade] y termina justo
  /// a [expireAfter], cuando el anfitrión manda el `vencido`.
  static const expireAfter = 120.0, expireFade = 1.5;

  /// Cuánto se ve (1 entero … 0 borrado) lo tocado a [touched] a la hora
  /// [now]: la escala del fundido de salida.
  static double fadeOf(double touched, double now) {
    final left = touched + expireAfter - now;
    if (left >= expireFade) return 1;
    final t = (left / expireFade).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  /// Los troncos que ya vencieron a la hora [now].
  List<int> expiredLogs(double now) => [
        for (final l in logs.values)
          if (now - l.touched >= expireAfter) l.id,
      ];

  /// Los sueltos que ya vencieron a la hora [now].
  List<int> expiredDrops(double now) => [
        for (final d in drops.values)
          if (now - d.touched >= expireAfter) d.id,
      ];

  /// Quita de la memoria lo que ya volvió a su estado de semilla a la hora
  /// [now] (lo mismo que [toJson] no guarda): golpes curados, bayas y
  /// tomados que rebrotaron, árboles que volvieron a crecer. No cambia lo
  /// que se ve ni lo que se guarda, así que cada PC lo hace sola, sin
  /// cambio del anfitrión. Devuelve cuántos quitó.
  int prune(double now) {
    final before =
        hits.length + taken.length + berries.length + felled.length;
    hits.removeWhere((_, h) => h.healed(now));
    taken.removeWhere((_, t) => now - t >= ChopTuning.smallRegrow);
    berries.removeWhere((_, t) => now - t >= ChopTuning.smallRegrow);
    felled.removeWhere(
        (_, f) => !f.stumpBroken && now - f.time >= ChopTuning.grownAt);
    final gone =
        before - (hits.length + taken.length + berries.length + felled.length);
    if (gone > 0) revision++;
    return gone;
  }

  /// Topes de fogatas y lechos por mundo (§7.4).
  static const maxCampfires = 40, maxBeds = 20;

  /// Trampas por mundo (fase 8, `pesca_y_cocina.md` §3.5).
  static const maxTraps = 30;

  /// Tope de [type] por mundo (0: no se coloca por aquí).
  static int capOf(String type) => switch (type) {
        Items.fogata => maxCampfires,
        Items.lecho => maxBeds,
        Items.trampa => maxTraps,
        _ => 0,
      };

  // ── Cómo se ve cada nodo ───────────────────────────────────────────

  @override
  NodePresence presenceOf(int id, double worldTime) {
    if (broken.containsKey(id)) return NodePresence.gone;
    final f = felled[id];
    if (f != null) {
      if (f.stumpBroken) return NodePresence.gone;
      final age = worldTime - f.time;
      if (age < ChopTuning.sproutAt) return NodePresence.stump;
      if (age < ChopTuning.grownAt) {
        final k = (age - ChopTuning.sproutAt) /
            (ChopTuning.grownAt - ChopTuning.sproutAt);
        // Del brote (5 %) al árbol completo, suave al final.
        final s = k * k * (3 - 2 * k);
        return NodePresence(NodeShow.growing, 0.05 + 0.95 * s);
      }
      return NodePresence.present;
    }
    final t = taken[id];
    if (t != null) {
      final age = worldTime - t;
      if (age < ChopTuning.smallRegrow) return NodePresence.gone;
    }
    return NodePresence.present;
  }

  /// Las bayas del arbusto [id] están puestas.
  bool hasBerries(int id, double worldTime) => canShake(id, worldTime);

  /// Cuánto se ve la fruta del arbusto [id] (§5.7.1): 1 puesta, 0 sin
  /// fruta. Al sacudirlo se va en [ChopTuning.berryFadeOut] y vuelve en
  /// [ChopTuning.berryFadeIn] cuando se recarga (al día). Sale solo de la
  /// hora de la sacudida, que viaja en el cambio `bayas` y se guarda: igual
  /// en todas las PCs. Con el reloj algo atrasado (el invitado) se ve
  /// entera hasta que le llega su hora.
  double berriesShown(int id, double worldTime) {
    final t = berries[id];
    if (t == null) return 1;
    final age = worldTime - t;
    if (age < ChopTuning.smallRegrow) {
      return (1 - age / ChopTuning.berryFadeOut).clamp(0.0, 1.0);
    }
    return ((age - ChopTuning.smallRegrow) / ChopTuning.berryFadeIn)
        .clamp(0.0, 1.0);
  }

  /// La fruta del arbusto [id] está a medio fundido (se va o vuelve).
  bool berriesFading(int id, double worldTime) {
    final k = berriesShown(id, worldTime);
    return k > 0 && k < 1;
  }

  /// El arbusto [id] ya se puede sacudir otra vez (pasó un día desde la
  /// última vez, o nunca se sacudió).
  bool canShake(int id, double worldTime) {
    final t = berries[id];
    return t == null || worldTime - t >= ChopTuning.smallRegrow;
  }

  /// Se puede golpear el árbol [id] (está, o creció más de la mitad). Un
  /// plantado, solo de adulto (§5.16).
  bool treeStanding(int id, double worldTime) {
    final t = planted[id];
    if (t != null && !t.isAdult(worldTime)) return false;
    final p = presenceOf(id, worldTime);
    return p.show == NodeShow.present ||
        (p.show == NodeShow.growing && p.growth > 0.5);
  }

  int count(String type) =>
      placed.values.where((p) => p.type == type).length;

  // ── Aplicar ────────────────────────────────────────────────────────

  /// Aplica un cambio del anfitrión. Devuelve los objetos que entran al
  /// inventario de [me] (si el cambio es para mí).
  Map<String, int> apply(Map<String, Object?> c, {String? me}) {
    final s = (c['s'] as num?)?.toInt();
    if (s != null) seq = math.max(seq, s);
    final gained = <String, int>{};
    void gain(Object? items) {
      if (items is! Map) return;
      for (final e in items.entries) {
        final n = (e.value as num).toInt();
        gained[e.key as String] = (gained[e.key as String] ?? 0) + n;
      }
    }

    final now = (c['t'] as num?)?.toDouble() ?? 0;
    switch (c['k']) {
      case 'golpe':
        final n = _int(c['n']);
        (hits[n] ??= TreeHits()).hit(_d(c['a']), _d(c['d']), now,
            height: (c['y'] as num?)?.toDouble());
      case 'caida':
        final n = _int(c['n']);
        final chopped = hits.remove(n);
        felled[n] = Felled(
          time: now,
          base: _v(c['b']),
          up: _v(c['u']),
          height: _d(c['h']),
          radius: _d(c['r']),
          pine: c['p'] == true,
          cutHeight: (c['ch'] as num?)?.toDouble(),
        );
        final l = _int(c['l']);
        logs[l] = LogRecord(
          id: l,
          tree: n,
          center: _v(c['lc']),
          axis: _v(c['la']),
          length: _d(c['ll']),
          radius: _d(c['r']),
          short: false,
          fall: _v(c['fd']),
          touched: now,
          bites: chopped?.bites(ChopTuning.hitsToFell(_d(c['r'])),
                  felled[n]!.cutHeight) ??
              const [],
        );
        _bump(l);
      case 'quemado':
        final n = _int(c['n']);
        hits.remove(n);
        felled[n] = Felled(
          time: now,
          base: _v(c['b']),
          up: _v(c['u']),
          height: _d(c['h']),
          radius: _d(c['r']),
          pine: c['p'] == true,
          cutHeight: (c['ch'] as num?)?.toDouble(),
          burned: true,
        );
      case 'tocon':
        final f = felled[_int(c['n'])];
        f?.stumpHits.hit(_d(c['a']), _d(c['d']), now);
      case 'picar':
        (chipped[_int(c['n'])] ??= HitState())
            .hit(_d(c['a']), _d(c['d']), now, heals: false);
      case 'roca':
        final n = _int(c['n']);
        chipped.remove(n);
        broken[n] = now;
      case 'toconRoto':
        felled[_int(c['n'])]?.stumpBroken = true;
      case 'golpeTronco':
        final log = logs[_int(c['l'])];
        log?.hits.hit(_d(c['a']), _d(c['d']), now);
        log?.touched = now;
      case 'tronco':
        final log = logs[_int(c['l'])];
        if (log != null) {
          log
            ..center = _v(c['c'])
            ..axis = _v(c['x'])
            ..settled = true
            ..touched = now;
        }
      case 'partir':
        final old = logs.remove(_int(c['l']));
        for (final p in (c['nuevos'] as List?) ?? const []) {
          final m = p as Map;
          final id = _int(m['l']);
          logs[id] = LogRecord(
            id: id,
            tree: old?.tree ?? 0,
            center: _v(m['c']),
            axis: _v(m['x']),
            length: _d(m['ll']),
            radius: old?.radius ?? _d(m['r']),
            short: true,
            touched: now,
          );
          _bump(id);
        }
      case 'deshecho':
        logs.remove(_int(c['l']));
      case 'vencido':
        // Lo que nadie tocó en [expireAfter] (§9.6): ya se fundió.
        for (final l in (c['l'] as List?) ?? const []) {
          logs.remove(_int(l));
        }
        for (final d in (c['i'] as List?) ?? const []) {
          drops.remove(_int(d));
        }
      case 'tomado':
        taken[_int(c['n'])] = now;
        if (c['j'] == me) gain(c['o']);
      case 'bayas':
        berries[_int(c['n'])] = now;
        if (c['j'] == me) gain(c['o']);
      case 'suelto':
        final id = _int(c['i']);
        drops[id] = DropRecord(id, c['o'] as String, _int(c['c']), _v(c['p']),
            touched: now);
        _bump(id);
        _capDrops();
      case 'recogido':
        final d = drops.remove(_int(c['i']));
        if (d != null && c['j'] == me) gain({d.item: d.count});
      case 'colocado':
        final id = _int(c['i']);
        placed[id] = PlacedRecord(id, c['o'] as String, _v(c['p']),
            _v(c['u']), _d(c['g']), (c['j'] as String?) ?? '');
        _bump(id);
      case 'desarmado':
        final p = placed.remove(_int(c['i']));
        if (p != null && c['j'] == me) gain(c['o']);
      case 'plantado':
        final t = PlantedTree(
          id: _int(c['i']),
          kind: _int(c['e']),
          position: _v(c['p']),
          up: _v(c['u']),
          yaw: _d(c['g']),
          plantedAt: now,
          author: (c['j'] as String?) ?? '',
        );
        planted[t.id] = t;
        _bump(t.id - PlantedIds.base);
      case 'arbolRegado':
        planted[_int(c['i'])]?.water(now);
    }
    // Lo que se suelta junto con otro cambio (la copa al caer, la madera
    // de un tronco, el tocón roto).
    for (final d in (c['sueltos'] as List?) ?? const []) {
      apply({...(d as Map).cast<String, Object?>(), 'k': 'suelto', 't': now});
    }
    revision++;
    return gained;
  }

  void _bump(int id) {
    if (id >= nextId) nextId = id + 1;
  }

  /// Más de [maxDrops]: el más viejo se suma al más cercano del mismo
  /// objeto (no se pierde nada).
  void _capDrops() {
    while (drops.length > maxDrops) {
      final oldest = drops.keys.reduce(math.min);
      final d = drops.remove(oldest)!;
      DropRecord? best;
      var bestD = double.infinity;
      for (final o in drops.values) {
        if (o.item != d.item) continue;
        final dist = o.position.distanceToSquared(d.position);
        if (dist < bestD) {
          bestD = dist;
          best = o;
        }
      }
      if (best != null) {
        best.count += d.count;
        best.touched = math.max(best.touched, d.touched);
      } else {
        // No hay otro igual: vuelve a entrar como el más nuevo.
        final id = nextId++;
        drops[id] =
            DropRecord(id, d.item, d.count, d.position, touched: d.touched);
        break;
      }
    }
  }

  // ── Guardado y envío al entrar ─────────────────────────────────────

  /// Todo el estado, compacto: lo que ya volvió a crecer no se guarda.
  Map<String, Object> toJson(double now) => {
        'v': 1,
        'seq': seq,
        'next': nextId,
        'golpes': {
          for (final e in hits.entries)
            if (!e.value.healed(now)) '${e.key}': e.value.toJson(),
        },
        'tomados': {
          for (final e in taken.entries)
            if (now - e.value < ChopTuning.smallRegrow) '${e.key}': e.value,
        },
        'bayas': {
          for (final e in berries.entries)
            if (now - e.value < ChopTuning.smallRegrow) '${e.key}': e.value,
        },
        'talados': {
          for (final e in felled.entries)
            if (e.value.stumpBroken || now - e.value.time < ChopTuning.grownAt)
              '${e.key}': {
                't': e.value.time,
                'b': _j(e.value.base),
                'u': _j(e.value.up),
                'h': e.value.height,
                'r': e.value.radius,
                'p': e.value.pine,
                'roto': e.value.stumpBroken,
                'ch': e.value.cutHeight,
                if (e.value.burned) 'q': true,
                'g': e.value.stumpHits.toJson(),
              },
        },
        'picadas': {
          for (final e in chipped.entries) '${e.key}': e.value.toJson(),
        },
        'rotas': {
          for (final e in broken.entries) '${e.key}': e.value,
        },
        'troncos': [
          for (final l in logs.values)
            {
              'l': l.id,
              'n': l.tree,
              'c': _j(l.center),
              'x': _j(l.axis),
              'll': l.length,
              'r': l.radius,
              'corto': l.short,
              'g': l.hits.toJson(),
              'v': l.touched,
            },
        ],
        'sueltos': [
          for (final d in drops.values)
            {
              'i': d.id,
              'o': d.item,
              'c': d.count,
              'p': _j(d.position),
              'v': d.touched,
            },
        ],
        'piezas': [
          for (final p in placed.values)
            {
              'i': p.id,
              'o': p.type,
              'p': _j(p.position),
              'u': _j(p.up),
              'g': p.yaw,
              'j': p.author,
            },
        ],
        'plantados': [for (final t in planted.values) t.toJson()],
      };

  void loadJson(Map<String, Object?> m) {
    // Lo guardado antes de §9.6 no tiene `v`: cuenta desde la carga.
    final loaded = (m['edad'] as num?)?.toDouble() ?? 0;
    hits.clear();
    taken.clear();
    berries.clear();
    felled.clear();
    chipped.clear();
    broken.clear();
    logs.clear();
    drops.clear();
    placed.clear();
    planted.clear();
    seq = _int(m['seq']);
    nextId = math.max(1, _int(m['next']));
    for (final e in ((m['golpes'] as Map?) ?? const {}).entries) {
      hits[int.parse(e.key as String)] =
          TreeHits.fromJson((e.value as Map).cast());
    }
    for (final e in ((m['picadas'] as Map?) ?? const {}).entries) {
      chipped[int.parse(e.key as String)] =
          HitState.fromJson((e.value as Map).cast());
    }
    for (final e in ((m['rotas'] as Map?) ?? const {}).entries) {
      broken[int.parse(e.key as String)] = _d(e.value);
    }
    for (final e in ((m['tomados'] as Map?) ?? const {}).entries) {
      taken[int.parse(e.key as String)] = _d(e.value);
    }
    for (final e in ((m['bayas'] as Map?) ?? const {}).entries) {
      berries[int.parse(e.key as String)] = _d(e.value);
    }
    for (final e in ((m['talados'] as Map?) ?? const {}).entries) {
      final f = e.value as Map;
      felled[int.parse(e.key as String)] = Felled(
        time: _d(f['t']),
        base: _v(f['b']),
        up: _v(f['u']),
        height: _d(f['h']),
        radius: _d(f['r']),
        pine: f['p'] == true,
        stumpBroken: f['roto'] == true,
        cutHeight: (f['ch'] as num?)?.toDouble(),
        burned: f['q'] == true,
        stumpHits: HitState.fromJson(((f['g'] as Map?) ?? const {}).cast()),
      );
    }
    for (final l in (m['troncos'] as List?) ?? const []) {
      final r = l as Map;
      final id = _int(r['l']);
      final center = _v(r['c']), axis = _v(r['x']);
      logs[id] = LogRecord(
        id: id,
        tree: _int(r['n']),
        center: center,
        axis: axis,
        length: _d(r['ll']),
        radius: _d(r['r']),
        short: r['corto'] == true,
        // Guardado a media caída (empinado): se carga despierto para que
        // termine de caer (§5.10).
        settled: !FallingLog.tooSteep(center, axis),
        hits: HitState.fromJson(((r['g'] as Map?) ?? const {}).cast()),
        touched: (r['v'] as num?)?.toDouble() ?? loaded,
      );
      _bump(id);
    }
    for (final d in (m['sueltos'] as List?) ?? const []) {
      final r = d as Map;
      final id = _int(r['i']);
      drops[id] = DropRecord(id, r['o'] as String, _int(r['c']), _v(r['p']),
          touched: (r['v'] as num?)?.toDouble() ?? loaded);
      _bump(id);
    }
    for (final p in (m['piezas'] as List?) ?? const []) {
      final r = p as Map;
      final id = _int(r['i']);
      placed[id] = PlacedRecord(id, r['o'] as String, _v(r['p']), _v(r['u']),
          _d(r['g']), (r['j'] as String?) ?? '');
      _bump(id);
    }
    for (final t in (m['plantados'] as List?) ?? const []) {
      final p = PlantedTree.fromJson((t as Map).cast());
      planted[p.id] = p;
      _bump(p.id - PlantedIds.base);
    }
    revision++;
  }
}

// ── Ayudas de JSON ───────────────────────────────────────────────────

int _int(Object? v) => (v as num?)?.toInt() ?? 0;
double _d(Object? v) => (v as num?)?.toDouble() ?? 0;
Vector3 _v(Object? v) {
  if (v is List && v.length == 3) {
    return Vector3(_d(v[0]), _d(v[1]), _d(v[2]));
  }
  return Vector3.zero();
}

List<double> _j(Vector3 v) => [v.x, v.y, v.z];

/// Para armar cambios fuera de este archivo.
List<double> vecJson(Vector3 v) => _j(v);
Vector3 vecFromJson(Object? v) => _v(v);
