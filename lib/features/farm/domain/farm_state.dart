import 'dart:math' as math;

import '../../building/domain/plants.dart';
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

  int seq = 0;

  /// Sube con cada cambio (la vista se rearma solo entonces).
  int revision = 0;

  // ── Preguntas ──────────────────────────────────────────────────────

  Map<int, PlotState> plotsOf(int base) => plots[base] ?? const {};

  PlotState? plot(int base, int i, int j) =>
      plots[base]?[PlotRules.key(i, j)];

  int tilledIn(int base) => plots[base]?.length ?? 0;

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
    }
    revision++;
    return fx;
  }

  // ── Guardado ───────────────────────────────────────────────────────

  Map<String, Object?> toJson() => {
        'v': 1,
        'seq': seq,
        'huerta': {
          for (final b in plots.entries)
            '${b.key}': {
              for (final p in b.value.entries) '${p.key}': p.value.toJson(),
            },
        },
      };

  void loadJson(Map<String, Object?> m) {
    plots.clear();
    seq = _int(m['seq']);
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
