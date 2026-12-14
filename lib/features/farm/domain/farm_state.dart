import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../building/domain/plants.dart';
import 'farm_animals.dart';
import 'farm_hands.dart';
import 'helper_jobs.dart';
import 'pens.dart';
import 'plots.dart';

/// Lo que un cambio hace en mi inventario.
class FarmEffect {
  final Map<String, int> gained = {}, spent = {};
  bool get isEmpty => gained.isEmpty && spent.isEmpty;
}

/// Todo lo de la granja de un mundo (`granja.md` §10). Como `BuildState`:
/// todas las PCs tienen una copia, **solo el anfitrión** decide
/// (`FarmAuthority`) y todos aplican los cambios con [apply] en el orden
/// en que llegan. Dart puro.
class FarmState {
  /// Huerta: base → clave de celda (`PlotRules.key`) → celda arada.
  final Map<int, Map<int, PlotState>> plots = {};

  /// Animales de granja salvajes cazados o capturados: id → hora del
  /// mundo en que vuelven a nacer (`granja.md` §5.2).
  final Map<int, double> gone = {};

  /// Jaulas armadas (§5.4 c), por id.
  final Map<int, CageState> cages = {};

  /// Corrales con animales (§6), por id de la pieza.
  final Map<int, PenState> pens = {};

  /// Estacas para arar (§9.2): base → claves de celda.
  final Map<int, Set<int>> marks = {};

  /// Saco de semillas de cada base (§9.2): base → semilla → cantidad.
  final Map<int, Map<String, int>> sacks = {};

  /// Gente contratada (§9.4), por id.
  final Map<int, FarmHand> hands = {};

  int seq = 0;

  /// Crías nacidas (la vista lo usa para el aviso; no se guarda).
  int births = 0;
  int nextId = 1;

  /// Sube con cada cambio (la vista se rearma solo entonces).
  int revision = 0;

  // ── Preguntas ──────────────────────────────────────────────────────

  Map<int, PlotState> plotsOf(int base) => plots[base] ?? const {};

  PlotState? plot(int base, int i, int j) =>
      plots[base]?[PlotRules.key(i, j)];

  int tilledIn(int base) => plots[base]?.length ?? 0;

  Set<int> marksOf(int base) => marks[base] ?? const {};

  Map<String, int> sackOf(int base) => sacks[base] ?? const {};

  /// La gente que trabaja en [base].
  Iterable<FarmHand> handsAt(int base) =>
      hands.values.where((h) => h.base == base);

  /// Si el vecino [from] ya recomendó a alguien.
  bool recommended(String from) => hands.values.any((h) => h.from == from);

  /// Si la aldeana [id] se mudó ella misma a una base (`aldeas_y_liga.md`
  /// §15). Un vecino que solo recomendó a un pariente sigue en su casa.
  bool moved(String id) =>
      hands.values.any((h) => h.from == id && h.recruit);

  void _toSack(int base, String seed, int n) {
    if (n <= 0) return;
    final m = sacks.putIfAbsent(base, () => {});
    m[seed] = math.min(HelperJobs.sackMax, (m[seed] ?? 0) + n);
  }

  void _fromSack(int base, String seed, int n) {
    final m = sacks[base];
    if (m == null) return;
    final left = (m[seed] ?? 0) - n;
    if (left > 0) {
      m[seed] = left;
    } else {
      m.remove(seed);
    }
    if (m.isEmpty) sacks.remove(base);
  }

  /// Si el salvaje [id] anda por ahí a la hora [now].
  bool alive(int id, double now) => (gone[id] ?? -1) <= now;

  /// Los animales del corral [pen] (vacío si no hay).
  Map<int, PenAnimal> penAnimals(int pen) => pens[pen]?.animals ?? const {};

  /// Olvida lo ya vuelto a nacer (para el guardado).
  void prune(double now) => gone.removeWhere((_, until) => until <= now);

  // ── Aplicar ────────────────────────────────────────────────────────

  /// Aplica un cambio del anfitrión. Devuelve lo que gana o gasta [me].
  FarmEffect apply(Map<String, Object?> c, {String? me}) {
    final s = (c['s'] as num?)?.toInt();
    if (s != null) seq = math.max(seq, s);
    final fx = FarmEffect();
    final mine = me != null && c['j'] == me;
    void add(Map<String, int> into, Object? m) {
      if (!mine || m is! Map) return;
      for (final e in m.entries) {
        final n = _int(e.value);
        if (n > 0) into[e.key as String] = (into[e.key] ?? 0) + n;
      }
    }

    final now = _d(c['t']);
    final base = _int(c['b']);
    final keys = [for (final k in (c['c'] as List?) ?? const []) _int(k)];
    switch (c['k']) {
      case 'arada':
        final m = plots.putIfAbsent(base, () => {});
        for (final k in keys) {
          m.putIfAbsent(k, () => PlotState(tilledAt: now));
          marks[base]?.remove(k);
        }
      case 'desarada':
        final m = plots[base];
        for (final k in keys) {
          if (m?[k]?.plant == null) m?.remove(k);
        }
        if (m != null && m.isEmpty) plots.remove(base);
      case 'sembrada':
        final plant = Plants.of(c['p'] as String? ?? '');
        if (plant == null) break;
        var n = 0;
        for (final k in keys) {
          final p = plots[base]?[k];
          if (p == null || p.plant != null) continue;
          p.sow(plant.id, now);
          n++;
        }
        if (n > 0) add(fx.spent, {plant.seed: n});
      case 'regada':
        for (final k in keys) {
          plots[base]?[k]?.water(now);
        }
      case 'cosechada':
        for (final k in keys) {
          plots[base]?[k]?.clear();
        }
        add(fx.gained, c['o']);
      case 'borrada':
        plots.remove(base);
        pens.removeWhere((_, p) => p.base == base);
        marks.remove(base);
        sacks.remove(base);
        hands.removeWhere((_, h) => h.base == base);
      case 'limpia':
        // Bases y corrales que ya no están (§10).
        for (final b in (c['bases'] as List?) ?? const []) {
          plots.remove(_int(b));
          pens.removeWhere((_, p) => p.base == _int(b));
          marks.remove(_int(b));
          sacks.remove(_int(b));
          hands.removeWhere((_, h) => h.base == _int(b));
        }
        for (final p in (c['corrales'] as List?) ?? const []) {
          pens.remove(_int(p));
        }
      case 'entra':
        final sp = FarmAnimals.of(c['sp'] as String? ?? '');
        final id = _int(c['a']);
        if (sp == null) break;
        _bump(id);
        final pen = pens.putIfAbsent(_int(c['pen']), () => PenState(base));
        pen.animals[id] = PenAnimal(
          id: id,
          species: sp,
          seed: _int(c['sd']),
          born: c['n'] == null ? -1e9 : _d(c['n']),
          since: now,
        );
        if (c['g'] != null) gone[_int(c['g'])] = _d(c['h']);
        add(fx.spent, c['o']);
      case 'comida':
        final pen = pens[_int(c['pen'])];
        final a = pen?.animals[_int(c['a'])];
        if (pen == null || a == null) break;
        add(fx.spent, c['o']);
        if (!a.adult(now)) {
          a.fed += BreedRules.feedCut;
          break;
        }
        a.loveUntil = now + BreedRules.loveSec;
        final cr = c['cr'];
        final mate = cr is Map ? pen.animals[_int(cr['p'])] : null;
        if (cr is! Map || mate == null) break;
        final id = _int(cr['a']);
        _bump(id);
        pen.animals[id] = PenAnimal(
          id: id,
          species: a.species,
          seed: _int(cr['sd']),
          born: now,
          since: now,
        );
        for (final p in [a, mate]) {
          p
            ..loveUntil = 0
            ..coolUntil = now + BreedRules.coolSec;
        }
        births++;
      case 'recogido':
        final pen = pens[_int(c['pen'])];
        for (final id in (c['as'] as List?) ?? const []) {
          pen?.animals[_int(id)]?.since = now;
        }
        add(fx.gained, c['o']);
      case 'ayudado':
        // Aradas (de las estacas) y sembradas del saco (§9.3).
        for (final k in (c['ar'] as List?) ?? const []) {
          plots
              .putIfAbsent(base, () => {})
              .putIfAbsent(_int(k), () => PlotState(tilledAt: now));
          marks[base]?.remove(_int(k));
        }
        if (marks[base]?.isEmpty ?? false) marks.remove(base);
        final m = plots[base];
        for (final e in ((c['se'] as Map?) ?? const {}).entries) {
          final p = m?[int.tryParse('${e.key}') ?? -1];
          final plant = Plants.of('${e.value}');
          if (p == null || p.plant != null || plant == null) continue;
          p.sow(plant.id, now);
          _fromSack(base, plant.seed, 1);
        }
        for (final k in keys) {
          m?[k]?.water(now);
        }
        for (final e in ((c['sa'] as Map?) ?? const {}).entries) {
          _toSack(base, '${e.key}', _int(e.value));
        }
        final resow = (c['res'] as Map?) ?? const {};
        for (final k in (c['cos'] as List?) ?? const []) {
          final p = m?[_int(k)];
          if (p == null) continue;
          p.clear();
          final id = resow['$k'];
          if (id is String) p.sow(id, now);
        }
        for (final e in ((c['pens'] as Map?) ?? const {}).entries) {
          final pen = pens[int.tryParse('${e.key}') ?? -1];
          for (final id in (e.value as List?) ?? const []) {
            pen?.animals[_int(id)]?.since = now;
          }
        }
        add(fx.gained, c['o']);
      case 'estacada':
        final on = c['on'] == true;
        final set = marks.putIfAbsent(base, () => {});
        for (final k in keys) {
          if (on) {
            if (!(plots[base]?.containsKey(k) ?? false)) set.add(k);
          } else {
            set.remove(k);
          }
        }
        if (set.isEmpty) marks.remove(base);
      case 'ensacado':
        final seed = c['p'] as String? ?? '';
        final n = _int(c['n']);
        _toSack(base, seed, n);
        add(fx.spent, {seed: n});
      case 'contratada':
        final h = FarmHand.fromJson(c['h']);
        if (h == null) break;
        _bump(h.id);
        hands[h.id] = h;
        add(fx.spent, c['o']);
      case 'tareada':
        hands[_int(c['h'])]?.task = c['ta'] as String? ?? HelperTask.all;
      case 'despedida':
        hands.remove(_int(c['h']));
      case 'sale':
        final pen = pens[_int(c['pen'])];
        final a = pen?.animals.remove(_int(c['a']));
        if (pen != null && pen.animals.isEmpty) pens.remove(_int(c['pen']));
        if (a != null) add(fx.gained, {a.species.item: 1});
      case 'faenado':
        final pen = pens[_int(c['pen'])];
        pen?.animals.remove(_int(c['a']));
        if (pen != null && pen.animals.isEmpty) pens.remove(_int(c['pen']));
        add(fx.gained, c['o']);
      case 'ida':
        gone[_int(c['i'])] = _d(c['h']);
        add(fx.gained, c['o']);
      case 'jaula':
        final id = _int(c['i']);
        _bump(id);
        switch (c['op']) {
          case 'armada':
            final p = c['p'];
            if (p is List && p.length == 3) {
              cages[id] = CageState(id,
                  Vector3(_d(p[0]), _d(p[1]), _d(p[2])), now);
              add(fx.spent, {'jaula': 1});
            }
          case 'levantada':
            if (cages.remove(id) != null) add(fx.gained, {'jaula': 1});
          case 'vaciada':
            cages[id]?.since = now;
            add(fx.gained, c['o']);
        }
    }
    revision++;
    return fx;
  }

  void _bump(int id) {
    if (id >= nextId) nextId = id + 1;
  }

  // ── Guardado ───────────────────────────────────────────────────────

  Map<String, Object?> toJson() => {
        'v': 1,
        'seq': seq,
        'next': nextId,
        'idos': {for (final e in gone.entries) '${e.key}': e.value},
        'jaulas': [for (final c in cages.values) c.toJson()],
        'corrales': {
          for (final e in pens.entries) '${e.key}': e.value.toJson(),
        },
        if (marks.isNotEmpty)
          'estacas': {
            for (final e in marks.entries) '${e.key}': e.value.toList(),
          },
        if (sacks.isNotEmpty)
          'sacos': {for (final e in sacks.entries) '${e.key}': e.value},
        if (hands.isNotEmpty)
          'gente': [for (final h in hands.values) h.toJson()],
        'huerta': {
          for (final b in plots.entries)
            '${b.key}': {
              for (final p in b.value.entries) '${p.key}': p.value.toJson(),
            },
        },
      };

  void loadJson(Map<String, Object?> m) {
    plots.clear();
    gone.clear();
    cages.clear();
    pens.clear();
    marks.clear();
    sacks.clear();
    hands.clear();
    for (final e in ((m['estacas'] as Map?) ?? const {}).entries) {
      final id = int.tryParse('${e.key}');
      final l = e.value;
      if (id == null || l is! List) continue;
      marks[id] = {for (final k in l) _int(k)};
    }
    for (final e in ((m['sacos'] as Map?) ?? const {}).entries) {
      final id = int.tryParse('${e.key}');
      final v = e.value;
      if (id == null || v is! Map) continue;
      sacks[id] = {
        for (final s in v.entries)
          if (_int(s.value) > 0) '${s.key}': _int(s.value),
      };
    }
    for (final j in (m['gente'] as List?) ?? const []) {
      final h = FarmHand.fromJson(j);
      if (h == null) continue;
      hands[h.id] = h;
      _bump(h.id);
    }
    seq = _int(m['seq']);
    nextId = math.max(1, _int(m['next']));
    for (final e in ((m['idos'] as Map?) ?? const {}).entries) {
      final id = int.tryParse('${e.key}');
      if (id != null) gone[id] = _d(e.value);
    }
    for (final j in (m['jaulas'] as List?) ?? const []) {
      final c = CageState.fromJson(j);
      if (c != null) {
        cages[c.id] = c;
        _bump(c.id);
      }
    }
    for (final e in ((m['corrales'] as Map?) ?? const {}).entries) {
      final id = int.tryParse('${e.key}');
      final p = PenState.fromJson(e.value);
      if (id == null || p == null) continue;
      pens[id] = p;
      for (final a in p.animals.keys) {
        _bump(a);
      }
    }
    for (final b in ((m['huerta'] as Map?) ?? const {}).entries) {
      final id = int.tryParse('${b.key}');
      final cells = b.value;
      if (id == null || cells is! Map) continue;
      final out = <int, PlotState>{};
      for (final p in cells.entries) {
        final k = int.tryParse('${p.key}');
        if (k != null) out[k] = PlotState.fromJson(p.value);
      }
      if (out.isNotEmpty) plots[id] = out;
    }
    revision++;
  }
}

int _int(Object? v) => (v as num?)?.toInt() ?? 0;
double _d(Object? v) => (v as num?)?.toDouble() ?? 0;
