import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../storage/domain/chest_rules.dart';
import '../../storage/domain/storage_category.dart';
import 'base_grid.dart';
import 'blueprints.dart';
import 'build_state.dart';
import '../../raft/domain/raft_rules.dart';
import 'pieces.dart';
import 'pillar_depth.dart';
import 'plants.dart';
import 'wall_holes.dart';

/// Quien decide las bases (`construccion.md` §12): el anfitrión, o uno
/// mismo jugando solo. Recibe **pedidos** y devuelve los **cambios** que
/// todos aplican; el primero que llega gana. Como `WorldAuthority` de la
/// fase 3.
class BuildAuthority {
  BuildAuthority(this.state);

  final BuildState state;

  int _ids = 0;
  int _newId() {
    final id = math.max(state.nextId, _ids);
    _ids = id + 1;
    return id;
  }

  /// Arma los cambios de [req] hecho a la hora [now] (reloj del mundo).
  /// No los aplica: los aplica quien los recibe (incluido el anfitrión).
  List<Map<String, Object?>> handle(Map<String, Object?> req, double now) {
    final out = <Map<String, Object?>>[];
    var seq = state.seq;
    void emit(Map<String, Object?> c) => out.add({...c, 's': ++seq, 't': now});
    final who = req['j'] as String? ?? '';

    switch (req['k']) {
      // La fogata ya no funda obras (`construccion_v3.md` §6): `fundar`
      // se ignora; solo fija la reaparición (fase 3).
      case 'fundar_lomo':
        _foundCarried(req, who, emit);
      case 'construir':
        // Una pendiente de andamio: tiene que seguir ahí, la misma.
        final a = req['a'];
        if (a is List && a.length == 2 && _pendingOf(a, req) == null) {
          return out;
        }
        _build(req, who, emit, undo: null);
      case 'proyectar':
        _project(req, who, emit);
      case 'quitar_andamio':
        if (!state.scaffolds.containsKey(_int(req['i']))) return out;
        emit({'k': 'andamio', 'i': _int(req['i']), 'j': who});
      case 'quitar_pendiente':
        final sc = state.scaffolds[_int(req['i'])];
        if (sc == null || !sc.pending.containsKey(_int(req['x']))) return out;
        emit({
          'k': 'pendiente_quitada',
          'i': sc.id,
          'x': _int(req['x']),
          'j': who,
        });
      case 'construir_todo':
        _buildAll(req, who, emit);
      case 'desarmar':
        _dismantle(_int(req['i']), who, emit, undo: null);
      case 'deshacer':
        final t = state.undoTarget();
        if (t == null || t.entry.id != _int(req['e'])) return out;
        if (t.entry.placed) {
          _dismantle(t.entry.piece.id, who, emit, undo: t.pop);
        } else {
          final p = t.entry.piece;
          _build({
            ...req,
            'b': p.base,
            'o': p.type,
            'x': p.x,
            'z': p.z,
            'h': p.h,
            'g': p.yaw,
            if (p.free) 'l': true,
            if (p.tilt case final t?) 'n': [t.$1, t.$2],
          }, who, emit, undo: t.pop);
        }
      case 'cofre':
        final chest = state.chests[_int(req['c'])];
        final item = req['o'] as String?;
        final n = _int(req['n']);
        if (chest == null || item == null || n == 0) return out;
        if (n > 0 && chest.roomFor(item) < n) return out;
        if (n < 0 && chest.count(item) < -n) return out;
        emit({'k': 'cofre', 'c': req['c'], 'o': item, 'n': n, 'j': who});
      // Inventario y cofres (`inventario.md` §8).
      case 'cofre_nivel':
        _upgradeChest(req, who, emit);
      case 'cofre_tipo':
        final id = _int(req['c']);
        if (!state.chests.containsKey(id)) return out;
        final tag = StorageCategory.byName(req['tipo'] as String?);
        emit({'k': 'cofre_tipo', 'c': id, 'tipo': tag?.name, 'j': who});
      case 'cofre_orden':
        final id = _int(req['c']);
        if (!state.chests.containsKey(id)) return out;
        emit({'k': 'cofre_orden', 'c': id, 'o': req['o'], 'j': who});
      case 'deposito':
        final moves = req['d'];
        if (moves is! Map || moves.isEmpty) return out;
        // Todo o nada: cada cofre existe y le cabe lo suyo (lo de la
        // mochila lo mira quien pide: es suya).
        for (final e in moves.entries) {
          final chest = state.chests[int.tryParse('${e.key}') ?? -1];
          final items = e.value;
          if (chest == null || items is! Map) return out;
          final sim = ChestRules.resize(chest, chest.size);
          for (final i in items.entries) {
            final n = _int(i.value);
            if (n <= 0 || sim.add(i.key as String, n) > 0) return out;
          }
        }
        emit({'k': 'deposito', 'd': moves, 'j': who});
      case 'plantar':
        final pot = state.pots[_int(req['m'])];
        final plant = Plants.ofSeed(req['o'] as String? ?? '');
        if (pot == null || pot.plant != null || plant == null) return out;
        emit({'k': 'plantada', 'm': req['m'], 'p': plant.id, 'j': who});
      case 'regar':
        final pot = state.pots[_int(req['m'])];
        if (pot == null || pot.plant == null || pot.ripe(now)) return out;
        emit({'k': 'regada', 'm': [req['m']]});
      case 'cosechar':
        final id = _int(req['m']);
        final pot = state.pots[id];
        final def = pot?.def;
        if (pot == null || def == null || !pot.ripe(now)) return out;
        emit({
          'k': 'cosechada',
          'm': id,
          'j': who,
          'o': PotState.harvest(def, mixRoll(id, now.floor())),
        });
      case 'hueco':
        // Abrir o cerrar cuadros de una pared (`construccion_v3.md` §5).
        final id = _int(req['p']);
        final p = state.pieces[id];
        final m = _int(req['m']);
        if (p == null || WallHoles.why(p.type, m) != null) return out;
        final inv = req['inv'], pay = req['cofres'];
        emit({
          'k': 'huecos',
          'p': id,
          'm': m,
          'j': who,
          'inv': inv is Map ? inv : const <String, int>{},
          'cofres': pay is Map ? pay : const <String, Object>{},
        });
      case 'puerta':
        // Abrir o cerrar una puerta (§7.3): cualquiera, en cualquier base.
        final id = _int(req['p']);
        if (state.pieces[id]?.def.use != PieceUse.door) return out;
        emit({'k': 'puerta', 'p': id, 'a': req['a'] == true});
      case 'ayuda':
        _help(req, now, emit);
    }
    return out;
  }

  /// La obra del lomo de un titán recién domado (`colosales.md` §11.3):
  /// una por titán; su marco (centro, arriba y x) lo da quien conoce la
  /// pose y después lo mueve cada cuadro.
  void _foundCarried(Map<String, Object?> req, String who,
      void Function(Map<String, Object?>) emit) {
    final carrier = req['lomo'];
    if (carrier is! String || carrier.isEmpty) return;
    for (final b in state.bases.values) {
      if (b.carrier == carrier) return;
    }
    if (state.bases.length >= BaseRules.maxBases) return;
    final c = req['c'], u = req['u'], e = req['e'];
    if (c == null || u == null || e == null) return;
    final id = _newId();
    emit({
      'k': 'fundada',
      'b': id,
      'c': c,
      'u': u,
      'e': e,
      'lomo': carrier,
      'nombre': (req['nombre'] as String?) ?? 'Lomo',
      'j': who,
    });
  }

  /// Funda una obra en [at]. Devuelve su id, o null si no se puede (§4;
  /// sin fogata desde `construccion_v3.md` §6).
  int? _foundAt(Vector3 at, Object? up, String who,
      void Function(Map<String, Object?>) emit, {bool raft = false}) {
    if (state.foundProblem(at) != null) return null;
    final id = _newId();
    final seeds = <String, int>{};
    for (var k = 0; k < 3; k++) {
      final p = Plants.pick(mixRoll(id, k, 0));
      seeds[p.seed] = (seeds[p.seed] ?? 0) + 1;
    }
    final used = {for (final b in state.bases.values) b.name};
    final name = BuildState.names.firstWhere((n) => !used.contains(n),
        orElse: () => BuildState.names[id % BuildState.names.length]);
    emit({
      'k': 'fundada',
      'b': id,
      'c': buildVecJson(at),
      'u': up ?? buildVecJson(at.normalized()),
      if (raft) 'lomo': '${RaftRules.carrierPrefix}$id',
      if (raft) 'e': buildVecJson(BaseFrame(at, at.normalized()).east),
      'nombre': raft ? 'Balsa' : name,
      'j': who,
      'o': seeds,
    });
    return id;
  }

  /// [undo]: entradas que salen de la lista si esto es un deshacer.
  void _build(Map<String, Object?> req, String who,
      void Function(Map<String, Object?>) emit,
      {required int? undo}) {
    final type = req['o'] as String? ?? '';
    final def = Pieces.of(type);
    if (def == null) return;
    final x = _d(req['x']), z = _d(req['z']), yaw = _d(req['g']);
    final h = _d(req['h']);
    final free = req['l'] == true;
    // El camino que se cambia de material (§6) vuelve a quien construye.
    final old = state.pieces[_int(req['reemplaza'])];
    final replace = old != null && old.def.isPath && def.isPath ? old : null;
    // La primera pieza fuera de toda base funda una (§4): su centro es
    // el pie de la pieza, que queda en (0, 0, 0).
    final fb = req['fb'];
    if (!req.containsKey('b') && fb is Map) {
      final at = buildVecFromJson(fb['c']);
      if (state.foundProblem(at) != null) return;
      if (req['cofres'] is Map && (req['cofres'] as Map).isNotEmpty) return;
      final pending = <Map<String, Object?>>[];
      final raft = type == Pieces.balsaTroncos;
      if (raft != (fb['balsa'] == true)) return;
      final id = _foundAt(at, fb['u'], who, pending.add, raft: raft);
      if (id == null) return;
      // Se valida contra la base que nacería.
      final probe = BuildState()
        ..bases[id] = BuildBase(id, at, buildVecFromJson(fb['u']), '',
            carrier: raft ? '${RaftRules.carrierPrefix}$id' : null);
      if (probe.placementProblem(id, type, x, z, yaw, h: h, free: free) !=
          null) {
        return;
      }
      if (!_paid(def, req, id)) return;
      pending.forEach(emit);
      _emitBuilt(req, who, emit, undo: undo, base: id, x: x, z: z, h: h,
          yaw: yaw);
      return;
    }
    final base = _int(req['b']);
    if (state.placementProblem(base, type, x, z, yaw,
            h: h, free: free, replacing: replace?.id) !=
        null) {
      return;
    }
    // Apoyo (`construccion_v3.md` §4). Deshacer no lo mira: vuelve a
    // dejar lo que había.
    if (undo == null &&
        state.supportProblem(base, type, x, z, yaw, h,
                free: free, mask: _maskOf(req)) !=
            null) {
      return;
    }
    if (!_paid(def, req, base)) return;
    if (replace != null) {
      emit({'k': 'desarmada', 'i': replace.id, 'j': who, 'o': replace.def.cost,
          'e': _newId()});
    }
    _emitBuilt(req, who, emit, undo: undo, base: base, x: x, z: z, h: h,
        yaw: yaw);
  }

  /// Lo que se paga alcanza: lo de los cofres de [base] tiene que estar
  /// (el inventario lo mira quien pide: es suyo).
  bool _paid(PieceDef def, Map<String, Object?> req, int base) =>
      _paidCost(def.cost, req, base);

  bool _paidCost(Map<String, int> cost, Map<String, Object?> req, int base) {
    // Lo que se paga de los cofres tiene que estar (el inventario lo
    // mira quien pide: es suyo).
    final pay = req['cofres'];
    final paid = <String, int>{};
    if (pay is Map) {
      for (final e in pay.entries) {
        final chest = state.chests[int.tryParse('${e.key}') ?? -1];
        final items = e.value;
        if (chest == null || items is! Map) return false;
        final owner = state.pieces[int.tryParse('${e.key}') ?? -1];
        if (owner == null || owner.base != base) return false;
        for (final i in items.entries) {
          final n = _int(i.value);
          if (chest.count(i.key as String) < n) return false;
          paid[i.key as String] = (paid[i.key] ?? 0) + n;
        }
      }
    }
    final inv = req['inv'];
    if (inv is Map) {
      for (final e in inv.entries) {
        paid[e.key as String] = (paid[e.key] ?? 0) + _int(e.value);
      }
    }
    for (final e in cost.entries) {
      if ((paid[e.key] ?? 0) < e.value) return false;
    }
    return true;
  }

  // ── Planos (§9) ────────────────────────────────────────────────────

  /// La pendiente [a] = [andamio, índice] si sigue y es la que se pide.
  PlanPiece? _pendingOf(List a, Map<String, Object?> req) {
    final sc = state.scaffolds[_int(a[0])];
    final p = sc?.pending[_int(a[1])];
    if (sc == null || p == null) return null;
    if (req['o'] != p.type || _int(req['b']) != sc.base) return null;
    if ((_d(req['x']) - p.x).abs() > 1e-3 ||
        (_d(req['z']) - p.z).abs() > 1e-3 ||
        (_d(req['h']) - p.h).abs() > 1e-3) {
      return null;
    }
    return p;
  }

  /// Proyecta un plano como andamio (sin costo). Fuera de toda obra la
  /// funda, como la primera pieza.
  void _project(Map<String, Object?> req, String who,
      void Function(Map<String, Object?>) emit) {
    final pieces = Scaffold.parse(req['p']);
    final rows = req['p'];
    if (pieces.isEmpty || rows is! List || pieces.length != rows.length) {
      return;
    }
    var base = _int(req['b']);
    final pending = <Map<String, Object?>>[];
    final fb = req['fb'];
    if (!req.containsKey('b') && fb is Map) {
      final at = buildVecFromJson(fb['c']);
      final id = _foundAt(at, fb['u'], who, pending.add);
      if (id == null) return;
      base = id;
    } else if (!state.bases.containsKey(base)) {
      return;
    }
    for (final p in pieces.values) {
      if (math.sqrt(p.x * p.x + p.z * p.z) > BaseRules.maxSpan) return;
    }
    // Nada que choque con lo construido ni con otro andamio (§9.2).
    if (pending.isEmpty &&
        state.planClashes(base, pieces.values.toList()).isNotEmpty) {
      return;
    }
    pending.forEach(emit);
    emit({
      'k': 'proyectado',
      'i': _newId(),
      'b': base,
      'nombre': '${req['nombre'] ?? 'Plano'}',
      'p': rows,
      'j': who,
    });
  }

  /// Construye de una las pendientes [x] del andamio [i] (Enter, §9.2):
  /// todas o ninguna, con un solo pago.
  void _buildAll(Map<String, Object?> req, String who,
      void Function(Map<String, Object?>) emit) {
    final sc = state.scaffolds[_int(req['i'])];
    final list = req['x'];
    if (sc == null || list is! List || list.isEmpty) return;
    final cost = <String, int>{};
    final todo = <(int, PlanPiece)>[];
    for (final k in list) {
      final i = _int(k);
      final p = sc.pending[i];
      if (p == null || todo.any((t) => t.$1 == i)) return;
      if (state.placementProblem(sc.base, p.type, p.x, p.z, p.yaw, h: p.h) !=
          null) {
        return;
      }
      for (final e in Pieces.of(p.type)!.cost.entries) {
        cost[e.key] = (cost[e.key] ?? 0) + e.value;
      }
      todo.add((i, p));
    }
    if (!_paidCost(cost, req, sc.base)) return;
    var first = true;
    for (final (i, p) in todo) {
      _emitBuilt({
        'o': p.type,
        'a': [sc.id, i],
        'inv': first ? req['inv'] : const <String, int>{},
        'cofres': first ? req['cofres'] : const <String, Object>{},
      }, who, emit, undo: null, base: sc.base, x: p.x, z: p.z, h: p.h,
          yaw: p.yaw);
      first = false;
    }
  }

  /// La máscara de lo que se pide construir: la pendiente de un andamio
  /// lleva la suya (§5 v3).
  int _maskOf(Map<String, Object?> req) {
    final ref = req['a'];
    final m = ref is List && ref.length == 2
        ? state.scaffolds[_int(ref[0])]?.masks[_int(ref[1])] ?? 0
        : _int(req['m'] ?? 0);
    return PieceMasks.valid(req['o'] as String? ?? '', m) ? m : 0;
  }

  void _emitBuilt(Map<String, Object?> req, String who,
      void Function(Map<String, Object?>) emit,
      {required int? undo,
      required int base,
      required double x,
      required double z,
      required double h,
      required double yaw}) {
    final pay = req['cofres'];
    final inv = req['inv'];
    final tilt = req['n'];
    // Un cofre sobre otro se apila (`inventario.md` §7).
    final stack = Pieces.of(req['o'] as String? ?? '')?.use == PieceUse.chest
        ? state.chestStackAt(base, x, z)
        : null;
    final mask = _maskOf(req);
    emit({
      'k': 'construida',
      'i': _newId(),
      if (mask != 0 && PieceMasks.valid(req['o'] as String? ?? '', mask))
        'm': mask,
      'b': base,
      'o': req['o'],
      'x': stack?.x ?? x,
      'z': stack?.z ?? z,
      'h': stack?.h ?? h,
      'g': stack?.yaw ?? yaw,
      if (req['l'] == true) 'l': true,
      if (tilt is List && tilt.length == 2) 'n': tilt,
      if (req['a'] case final List a when a.length == 2) 'a': a,
      'j': who,
      'inv': inv is Map ? inv : const <String, int>{},
      'cofres': pay is Map ? pay : const <String, Object>{},
      'e': undo == null ? _newId() : 0,
      if (undo != null) 'u': true,
      'pop': ?undo,
    });
  }

  void _dismantle(int id, String who,
      void Function(Map<String, Object?>) emit,
      {required int? undo}) {
    final p = state.pieces[id];
    if (p == null) return;
    if (!(state.chests[id]?.isEmpty ?? true)) return;
    if (state.chestHasAbove(id)) return;
    if (state.dismantleGuard?.call(p) != null) return;
    if (undo == null && state.removalProblem(id) != null) return;
    emit({
      'k': 'desarmada',
      'i': id,
      'j': who,
      // Lo que subió solo en una obra grande no costó entero.
      'o': p.author == BuildState.worksAuthor
          ? const <String, int>{}
          : p.def.cost,
      'e': undo == null ? _newId() : 0,
      if (undo != null) 'u': true,
      'pop': ?undo,
    });
    // Sin piezas, la obra se va (la fogata ya no la sostiene, §6).
    final b = state.bases[p.base];
    // La obra del lomo es la plaza del titán: no se borra vacía.
    if (b != null &&
        (b.carrier == null || RaftRules.isRaft(b.carrier)) &&
        state.countOf(b.id) <= 1) {
      emit({'k': 'borrada', 'b': b.id});
    }
  }

  void _help(Map<String, Object?> req, double now,
      void Function(Map<String, Object?>) emit) {
    final base = _int(req['b']);
    if (!state.bases.containsKey(base)) return;
    final chests = state.chestsOf(base);
    final items = <String, int>{};
    final want = req['o'];
    if (chests.isNotEmpty && want is Map) {
      final chest = chests.first.$2;
      for (final e in want.entries) {
        final n = math.min(_int(e.value), chest.roomFor(e.key as String));
        if (n > 0) items[e.key as String] = n;
      }
    }
    final pots = req['regar'] == true
        ? [
            for (final p in state.piecesOf(base))
              if (state.pots[p.id] case final pot?
                  when pot.plant != null && !pot.ripe(now))
                p.id,
          ]
        : const <int>[];
    if (items.isEmpty && pots.isEmpty) return;
    emit({
      'k': 'ayuda',
      'b': base,
      'c': chests.isEmpty ? null : chests.first.$1,
      'o': items,
      'm': pots,
    });
  }
  /// Subir un cofre de nivel (`inventario.md` §6.1): el nivel siguiente,
  /// mesa si es el 3 y el pago completo (de la mochila y de los cofres
  /// de la base, como construir).
  void _upgradeChest(Map<String, Object?> req, String who,
      void Function(Map<String, Object?>) emit) {
    final id = _int(req['c']);
    final piece = state.pieces[id];
    if (piece == null || !state.chests.containsKey(id)) return;
    final n = _int(req['n']);
    if (n != state.metaOf(id).level + 1 || n > ChestRules.maxLevel) return;
    if (ChestRules.needsWorkbench(n) &&
        !state.hasUse(piece.base, PieceUse.workbench)) {
      return;
    }
    final paid = <String, int>{};
    final pay = req['cofres'];
    if (pay is Map) {
      for (final e in pay.entries) {
        final cid = int.tryParse('${e.key}') ?? -1;
        final chest = state.chests[cid];
        final items = e.value;
        if (chest == null || items is! Map) return;
        if (state.pieces[cid]?.base != piece.base) return;
        for (final i in items.entries) {
          final k = _int(i.value);
          if (chest.count(i.key as String) < k) return;
          paid[i.key as String] = (paid[i.key] ?? 0) + k;
        }
      }
    }
    final inv = req['inv'];
    if (inv is Map) {
      for (final e in inv.entries) {
        paid[e.key as String] = (paid[e.key] ?? 0) + _int(e.value);
      }
    }
    for (final e in ChestRules.costTo(n).entries) {
      if ((paid[e.key] ?? 0) < e.value) return;
    }
    emit({
      'k': 'cofre_nivel',
      'c': id,
      'n': n,
      'j': who,
      'inv': inv is Map ? inv : const <String, int>{},
      'cofres': pay is Map ? pay : const <String, Object>{},
    });
  }
}

int _int(Object? v) => (v as num?)?.toInt() ?? 0;
double _d(Object? v) => (v as num?)?.toDouble() ?? 0;
