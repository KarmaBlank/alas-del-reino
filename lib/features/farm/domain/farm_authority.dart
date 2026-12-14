import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../building/domain/plants.dart';
import '../../wildlife/domain/game_animals.dart';
import 'farm_animals.dart';
import 'farm_items.dart';
import 'farm_hands.dart';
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

  /// Lechos puestos dentro de cada base (los da el campamento; sin
  /// gancho, ninguno). Una aldeana reclutada necesita uno libre.
  int Function(int base)? beds;

  /// Lechos de [base] que no ocupa ninguna aldeana reclutada.
  int freeBeds(int base) =>
      (beds?.call(base) ?? 0) -
      state.handsAt(base).where((h) => h.recruit).length;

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
          // Dónde murió: ahí cae el botín (`HuntLoot`).
          if (r['p'] is List) 'p': r['p'],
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
        // Con el lazo (`fauna_por_planeta.md` §3) no se gasta nada.
        final wild = _int(r['i']);
        final food = r['f'] as String? ?? '';
        final lasso = food == FarmItems.lazo;
        if (!state.alive(wild, now) || !(lasso || sp.eats(food))) return null;
        return {
          ...out('entra', {
            'pen': penId,
            'a': id,
            'sp': sp.id,
            'sd': seed,
            'g': wild,
            'h': now + FarmSpawner.respawnSec,
            'o': lasso ? const <String, int>{} : {food: 1},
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
          final got = ProductRules.lootOf(a, now);
          if (got.isEmpty) continue;
          ids.add(a.id);
          for (final e in got.entries) {
            loot[e.key] = (loot[e.key] ?? 0) + e.value;
          }
        }
        if (ids.isEmpty) return null;
        return out('recogido', {'pen': penId, 'as': ids, 'o': loot});
      // ── Ayudantes del establo (§9) ─────────────────────────────────
      case 'ayudar':
        return _help(r, base, now, out);
      // ── Estacas, saco y gente (§9.2, §9.4) ────────────────────────
      case 'estacar':
        final on = r['on'] == true;
        final marks = state.marksOf(base);
        if (!on) {
          final ok = [for (final k in keys.toSet()) if (marks.contains(k)) k];
          return ok.isEmpty ? null : out('estacada', {'c': ok, 'on': false});
        }
        final b = build();
        if (!b.bases.containsKey(base)) return null;
        var room = PlotRules.maxPerBase - have.length - marks.length;
        final ok = <int>[];
        for (final k in keys.toSet()) {
          if (room <= 0) break;
          if (have.containsKey(k) || marks.contains(k)) continue;
          final (i, j) = PlotRules.unkey(k);
          if (PlotRules.blocked(b, base, i, j) != null) continue;
          ok.add(k);
          room--;
        }
        return ok.isEmpty ? null : out('estacada', {'c': ok, 'on': true});
      case 'saco':
        final seed = r['p'] as String? ?? '';
        if (Plants.ofSeed(seed) == null) return null;
        final room = HelperJobs.sackMax - (state.sackOf(base)[seed] ?? 0);
        final n = _int(r['n']).clamp(0, room);
        if (n <= 0) return null;
        return out('ensacado', {'p': seed, 'n': n});
      case 'contratar':
        if (!build().bases.containsKey(base)) return null;
        final from = r['de'] as String? ?? '';
        final name = r['n'] as String? ?? '';
        final village = r['ald'] as String? ?? '';
        // La que se muda va una vez; cada vecino recomienda a un pariente.
        final taken = village.isNotEmpty
            ? state.moved(from)
            : state.recommended(from);
        if (from.isEmpty || name.isEmpty || taken) return null;
        if (state.handsAt(base).length >= HelperJobs.peoplePerBase) {
          return null;
        }
        // La que se muda necesita cama libre (`aldeas_y_liga.md` §15.3).
        if (village.isNotEmpty && freeBeds(base) <= 0) return null;
        final hand = FarmHand(
          id: state.nextId,
          name: name,
          tint: _int(r['co']),
          base: base,
          from: from,
          who: who,
          hiredAt: now,
          trade: HandTrade.values.asNameMap()[r['of']] ?? HandTrade.campo,
          skin: (r['pi'] as num?)?.toInt(),
          tall: (r['al'] as num?)?.toDouble() ?? 1,
          wide: (r['an'] as num?)?.toDouble() ?? 1,
          village: village,
        );
        return out('contratada', {'h': hand.toJson(), 'o': r['o']});
      case 'tarea':
        final h = state.hands[_int(r['h'])];
        final task = r['ta'] as String? ?? '';
        if (h == null ||
            !HelperJobs.cycle(h.skills).contains(task) ||
            h.task == task) {
          return null;
        }
        return out('tareada', {'h': h.id, 'ta': task});
      case 'despedir':
        if (!state.hands.containsKey(_int(r['h']))) return null;
        return out('despedida', {'h': _int(r['h'])});
      case 'sacar':
        final penId = _int(r['pen']);
        final a = _int(r['a']);
        if (!state.penAnimals(penId).containsKey(a)) return null;
        return out('sale', {'pen': penId, 'a': a});
      case 'faenar':
        // Faenar en el corral (`fauna_por_planeta.md` §3): se desvanece y
        // suelta su botín; la cría no se faena.
        final penId = _int(r['pen']);
        final a = state.penAnimals(penId)[_int(r['a'])];
        if (a == null || !a.adult(now)) return null;
        return out('faenado', {
          'pen': penId,
          'a': a.id,
          'o': FarmAnimals.loot(a.species),
        });
    }
    return null;
  }

  /// Lo que hacen en la huerta y los corrales de [base] las ayudantes
  /// (`granja.md` §9.3): arar hasta [r]`arar` estacas, sembrar del saco
  /// ([r]`sembrar`), regar ([r]`regar`), cosechar con el nivel
  /// [r]`cultivar` (0: nadie) y cuidar los animales ([r]`cargar`). Con
  /// [r]`solo` (claves) solo esas celdas y estacas; con [r]`pen`, solo ese
  /// corral (los viajes que se ven). Lo cosechado y lo cuidado va a quien
  /// pide (que lo deja en el cofre); las semillas que sobran, al saco.
  Map<String, Object?>? _help(Map<String, Object?> r, int base, double now,
      Map<String, Object?> Function(String, Map<String, Object?>) out) {
    final plots = state.plotsOf(base);
    final only = r['solo'] is List
        ? {for (final k in r['solo'] as List) _int(k)}
        : null;
    bool here(int k) => only == null || only.contains(k);
    final wet = <int>[], cut = <int>[], tilled = <int>[];
    final resow = <String, String>{}, sown = <String, String>{};
    final loot = <String, int>{}, sack = <String, int>{};
    void add(Map<String, int> m) {
      for (final e in m.entries) {
        if (e.value > 0) loot[e.key] = (loot[e.key] ?? 0) + e.value;
      }
    }

    // Arar las estacas (en orden de clave: igual en todas las PCs).
    final till = _int(r['arar']);
    if (till > 0) {
      final b = build();
      var room = PlotRules.maxPerBase - plots.length;
      for (final k in [...state.marksOf(base)]..sort()) {
        if (tilled.length >= till || room <= 0) break;
        if (!here(k) || plots.containsKey(k)) continue;
        final (i, j) = PlotRules.unkey(k);
        if (PlotRules.blocked(b, base, i, j) != null) continue;
        tilled.add(k);
        room--;
      }
    }
    final level = _int(r['cultivar']);
    final left = {...state.sackOf(base)};
    for (final e in plots.entries) {
      if (!here(e.key)) continue;
      final p = e.value, def = p.def;
      if (def == null) {
        // Sembrar lo vacío con su plan, si hay semilla en el saco.
        final plan = Plants.of(p.plan ?? '');
        if (r['sembrar'] == true &&
            plan != null &&
            (left[plan.seed] ?? 0) > 0) {
          left[plan.seed] = left[plan.seed]! - 1;
          sown['${e.key}'] = plan.id;
        }
        continue;
      }
      if (p.ripe(now)) {
        if (level <= 0) continue;
        final roll = mixRoll(base, e.key, now.floor());
        final got = HelperJobs.harvest(PlotState.harvest(def, roll), level, roll);
        cut.add(e.key);
        // Vuelve a sembrar con una semilla de lo que dio; las que sobran,
        // al saco.
        final seeds = got.remove(def.seed) ?? 0;
        if (seeds > 0) resow['${e.key}'] = def.id;
        if (seeds > 1) sack[def.seed] = (sack[def.seed] ?? 0) + seeds - 1;
        add(got);
      } else if (r['regar'] == true && !p.wetAt(now)) {
        wet.add(e.key);
      }
    }
    final pens = <String, List<int>>{};
    if (r['cargar'] == true) {
      final onlyPen = r['pen'] == null ? null : _int(r['pen']);
      for (final e in state.pens.entries) {
        if (e.value.base != base) continue;
        if (onlyPen != null && e.key != onlyPen) continue;
        final ids = <int>[];
        for (final a in e.value.animals.values) {
          final got = ProductRules.lootOf(a, now);
          if (got.isEmpty) continue;
          ids.add(a.id);
          add(got);
        }
        if (ids.isNotEmpty) pens['${e.key}'] = ids;
      }
    }
    if (wet.isEmpty &&
        cut.isEmpty &&
        pens.isEmpty &&
        tilled.isEmpty &&
        sown.isEmpty) {
      return null;
    }
    return out('ayudado', {
      'c': wet,
      'cos': cut,
      'res': resow,
      'pens': pens,
      'o': loot,
      if (tilled.isNotEmpty) 'ar': tilled,
      if (sown.isNotEmpty) 'se': sown,
      if (sack.isNotEmpty) 'sa': sack,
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
