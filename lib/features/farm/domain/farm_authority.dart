import '../../building/domain/build_state.dart';
import '../../building/domain/plants.dart';
import 'farm_state.dart';
import 'plots.dart';

/// Quien decide la granja (`granja.md` §10): el anfitrión, o quien juega
/// solo. Recibe pedidos y devuelve el cambio que todos aplican (o null si
/// no vale). Dart puro.
class FarmAuthority {
  FarmAuthority(this.state, this.build);

  final FarmState state;

  /// Lo construido (para no arar bajo una pieza).
  final BuildState Function() build;

  /// Decide el pedido [r] de [who] a la hora del mundo [now].
  Map<String, Object?>? decide(Map<String, Object?> r,
      {required double now, required String who}) {
    final base = _int(r['b']);
    final keys = [for (final k in (r['c'] as List?) ?? const []) _int(k)];
    final have = state.plotsOf(base);
    Map<String, Object?> out(String kind, Map<String, Object?> extra) => {
          'k': kind,
          's': ++state.seq,
          't': now,
          'b': base,
          'j': who,
          ...extra,
        };

    switch (r['k']) {
      case 'arar':
        final b = build();
        if (!b.bases.containsKey(base)) return null;
        var room = PlotRules.maxPerBase - have.length;
        final ok = <int>[];
        for (final k in keys.toSet()) {
          if (room <= 0) break;
          if (have.containsKey(k)) continue;
          final (i, j) = PlotRules.unkey(k);
          if (PlotRules.blocked(b, base, i, j) != null) continue;
          ok.add(k);
          room--;
        }
        return ok.isEmpty ? null : out('arada', {'c': ok});
      case 'desarar':
        final ok = [
          for (final k in keys.toSet())
            if (have[k] case final p? when p.plant == null) k,
        ];
        return ok.isEmpty ? null : out('desarada', {'c': ok});
      case 'sembrar':
        final plant = Plants.of(r['p'] as String? ?? '');
        if (plant == null) return null;
        var left = _int(r['n']);
        final ok = <int>[];
        for (final k in keys) {
          if (left <= 0) break;
          final p = have[k];
          if (p == null || p.plant != null || ok.contains(k)) continue;
          ok.add(k);
          left--;
        }
        return ok.isEmpty ? null : out('sembrada', {'c': ok, 'p': plant.id});
      case 'regar':
        final ok = [
          for (final k in keys.toSet())
            if (have.containsKey(k)) k,
        ];
        return ok.isEmpty ? null : out('regada', {'c': ok});
      case 'cosechar':
        final loot = <String, int>{};
        final ok = <int>[];
        for (final k in keys.toSet()) {
          final p = have[k];
          final def = p?.def;
          if (p == null || def == null || !p.ripe(now)) continue;
          ok.add(k);
          for (final e in PlotState.harvest(
                  def, mixRoll(base, k, now.floor()))
              .entries) {
            loot[e.key] = (loot[e.key] ?? 0) + e.value;
          }
        }
        return ok.isEmpty ? null : out('cosechada', {'c': ok, 'o': loot});
    }
    return null;
  }

  /// Lluvia sobre [base] (`granja.md` §4.4): moja lo sembrado.
  Map<String, Object?>? rain(int base, double now) {
    final keys = [
      for (final e in state.plotsOf(base).entries)
        if (e.value.plant != null && !e.value.ripe(now)) e.key,
    ];
    if (keys.isEmpty) return null;
    return {
      'k': 'regada',
      's': ++state.seq,
      't': now,
      'b': base,
      'c': keys,
    };
  }
}

int _int(Object? v) => (v as num?)?.toInt() ?? 0;
