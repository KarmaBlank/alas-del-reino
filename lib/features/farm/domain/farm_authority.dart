import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../building/domain/plants.dart';
import '../../wildlife/domain/game_animals.dart';
import 'farm_animals.dart';
import 'farm_state.dart';
import 'helper_jobs.dart';
import 'pens.dart';
import 'plots.dart';

/// Quien decide la granja (`granja.md` §10): el anfitrión, o quien juega
/// solo. Recibe pedidos y devuelve el cambio que todos aplican (o null si
/// no vale). Dart puro.
class FarmAuthority {
  FarmAuthority(this.state, this.build);

  final FarmState state;

  /// Lo construido (para no arar bajo una pieza).
  final BuildState Function() build;

  /// El número del próximo cambio. No toca `state.seq`: ese lo sube
  /// `FarmState.apply`, y quien aplica descarta lo que no sea nuevo
  /// (como `BuildAuthority`).
  int _seq = 0;
  int _nextSeq() => _seq = (_seq > state.seq ? _seq : state.seq) + 1;

  /// Decide el pedido [r] de [who] a la hora del mundo [now].
  Map<String, Object?>? decide(Map<String, Object?> r,
      {required double now, required String who}) {
    final base = _int(r['b']);
    final keys = [for (final k in (r['c'] as List?) ?? const []) _int(k)];
    final have = state.plotsOf(base);
    Map<String, Object?> out(String kind, Map<String, Object?> extra) => {
          'k': kind,
          's': _nextSeq(),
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
      // ── Animales salvajes (§5.3, §5.4) ─────────────────────────────
      case 'cazar':
      case 'cargar':
        final id = _int(r['i']);
        final sp = FarmAnimals.of(r['sp'] as String? ?? '');
        if (sp == null || !state.alive(id, now)) return null;
        return out('ida', {
          'i': id,
          'm': r['k'],
          'h': now + FarmSpawner.respawnSec,
          'o': r['k'] == 'cazar' ? FarmAnimals.loot(sp) : {sp.item: 1},
        });
      case 'armar':
        final p = r['p'];
        if (p is! List || p.length != 3) return null;
        if (state.cages.length >= CageRules.maxPerWorld) return null;
        return out('jaula', {'op': 'armada', 'i': state.nextId, 'p': p});
      case 'levantar':
        final id = _int(r['i']);
        if (!state.cages.containsKey(id)) return null;
        return out('jaula', {'op': 'levantada', 'i': id});
      case 'vaciar':
        final cage = state.cages[_int(r['i'])];
        if (cage == null) return null;
        if (!CageRules.ready(cage.since, now, nearBase: r['base'] == true)) {
          return null;
        }
        final hab = r['hab'] is int &&
                (r['hab'] as int) >= 0 &&
                (r['hab'] as int) < AnimalHabitat.values.length
            ? AnimalHabitat.values[r['hab'] as int]
            : null;
        final sp = CageRules.catchOf(cage.id, cage.since, hab);
        if (sp == null) return null;
        return out('jaula', {'op': 'vaciada', 'i': cage.id, 'o': {sp.item: 1}});
      // ── Corral (§6) ────────────────────────────────────────────────
      case 'soltar':
      case 'encerrar':
        final penId = _int(r['pen']);
        final piece = build().pieces[penId];
        if (piece == null || piece.def.use != PieceUse.pen) return null;
        if (state.pens[penId]?.full ?? false) return null;
        final sp = FarmAnimals.of(r['sp'] as String? ?? '');
        if (sp == null) return null;
        final id = state.nextId;
        final seed = mixRoll(penId, id, now.floor());
        if (r['k'] == 'soltar') {
          return {
            ...out('entra', {
              'pen': penId,
              'a': id,
              'sp': sp.id,
              'sd': seed,
              'o': {sp.item: 1},
            }),
            'b': piece.base,
          };
        }
        // Encerrar al que te seguía con su comida: se gasta 1 (§5.4 a).
        final wild = _int(r['i']);
        final food = r['f'] as String? ?? '';
        if (!state.alive(wild, now) || !sp.eats(food)) return null;
        return {
          ...out('entra', {
            'pen': penId,
            'a': id,
            'sp': sp.id,
            'sd': seed,
            'g': wild,
            'h': now + FarmSpawner.respawnSec,
            'o': {food: 1},
          }),
          'b': piece.base,
        };
      case 'alimentar':
        // Dar de comer (§7): al que pidió quien da (el más cercano en su
        // PC) o, si ya no quiere, al primero que quiera.
        final penId = _int(r['pen']);
        final food = r['f'] as String? ?? '';
        final all = state.penAnimals(penId);
        final pick = all[_int(r['a'])]?.wants(food, now) ?? false
            ? all[_int(r['a'])]
            : ([...all.values]..sort((x, y) => x.id.compareTo(y.id)))
                .where((x) => x.wants(food, now))
                .firstOrNull;
        if (pick == null) return null;
        final change = out('comida', {
          'pen': penId,
          'a': pick.id,
          'o': {food: 1},
        });
        if (!pick.adult(now)) return change;
        // ¿Hay otro de su especie enamorado? Cría al instante, si cabe.
        final mate = ([...all.values]..sort((x, y) => x.id.compareTo(y.id)))
            .where((x) =>
                x.id != pick.id &&
                x.species == pick.species &&
                x.adult(now) &&
                x.inLove(now))
            .firstOrNull;
        if (mate == null || all.length >= PenRules.capacity) return change;
        final id = state.nextId;
        return {
          ...change,
          'cr': {'a': id, 'p': mate.id, 'sd': mixRoll(penId, id, now.floor())},
        };
      case 'recoger':
        final penId = _int(r['pen']);
        final ids = <int>[];
        final loot = <String, int>{};
        for (final a in state.penAnimals(penId).values) {
          final n = ProductRules.ready(a, now);
          if (n <= 0) continue;
          ids.add(a.id);
          loot[a.species.product] = (loot[a.species.product] ?? 0) + n;
        }
        if (ids.isEmpty) return null;
        return out('recogido', {'pen': penId, 'as': ids, 'o': loot});
      // ── Ayudantes del establo (§9) ─────────────────────────────────
      case 'ayudar':
        return _help(r, base, now, out);
      case 'sacar':
        final penId = _int(r['pen']);
        final a = _int(r['a']);
        if (!state.penAnimals(penId).containsKey(a)) return null;
        return out('sale', {'pen': penId, 'a': a});
    }
    return null;
  }

  /// Lo que hacen en la huerta y los corrales de [base] las compañeras
  /// del establo: regar ([r]`regar`), cultivar con el nivel [r]`cultivar`
  /// (0: nadie) y cargar los productos ([r]`cargar`). Lo cosechado y lo
  /// cargado va a quien pide (que lo deja en el cofre).
  Map<String, Object?>? _help(Map<String, Object?> r, int base, double now,
      Map<String, Object?> Function(String, Map<String, Object?>) out) {
    final plots = state.plotsOf(base);
    final wet = <int>[], cut = <int>[];
    final resow = <String, String>{};
    final loot = <String, int>{};
    void add(Map<String, int> m) {
      for (final e in m.entries) {
        if (e.value > 0) loot[e.key] = (loot[e.key] ?? 0) + e.value;
      }
    }

    final level = _int(r['cultivar']);
    for (final e in plots.entries) {
      final p = e.value, def = p.def;
      if (def == null) continue;
      if (p.ripe(now)) {
        if (level <= 0) continue;
        final roll = mixRoll(base, e.key, now.floor());
        final got = HelperJobs.harvest(PlotState.harvest(def, roll), level, roll);
        cut.add(e.key);
        // Vuelve a sembrar con una semilla de lo que dio.
        if ((got[def.seed] ?? 0) > 0) {
          got[def.seed] = got[def.seed]! - 1;
          resow['${e.key}'] = def.id;
        }
        add(got);
      } else if (r['regar'] == true && !p.wetAt(now)) {
        wet.add(e.key);
      }
    }
    final pens = <String, List<int>>{};
    if (r['cargar'] == true) {
      for (final e in state.pens.entries) {
        if (e.value.base != base) continue;
        final ids = <int>[];
        for (final a in e.value.animals.values) {
          final n = ProductRules.ready(a, now);
          if (n <= 0) continue;
          ids.add(a.id);
          add({a.species.product: n});
        }
        if (ids.isNotEmpty) pens['${e.key}'] = ids;
      }
    }
    if (wet.isEmpty && cut.isEmpty && pens.isEmpty) return null;
    return out('ayudado', {
      'c': wet,
      'cos': cut,
      'res': resow,
      'pens': pens,
      'o': loot,
    });
  }

  /// Bases y corrales que ya no están (los borró la construcción): un
  /// cambio que los quita de la granja, o null si todo sigue.
  Map<String, Object?>? cleanup(double now) {
    final b = build();
    final bases = {
      ...state.plots.keys,
      for (final p in state.pens.values) p.base,
    }.where((id) => !b.bases.containsKey(id)).toList();
    final pens = [
      for (final e in state.pens.entries)
        if (b.bases.containsKey(e.value.base) &&
            b.pieces[e.key]?.def.use != PieceUse.pen)
          e.key,
    ];
    if (bases.isEmpty && pens.isEmpty) return null;
    return {
      'k': 'limpia',
      's': _nextSeq(),
      't': now,
      'bases': bases,
      'corrales': pens,
    };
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
      's': _nextSeq(),
      't': now,
      'b': base,
      'c': keys,
    };
  }
}

int _int(Object? v) => (v as num?)?.toInt() ?? 0;
