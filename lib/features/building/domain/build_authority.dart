import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../storage/domain/chest_rules.dart';
import '../../storage/domain/storage_category.dart';
import 'build_state.dart';
import 'pieces.dart';
import 'plants.dart';

/// Quien decide las bases (`construccion.md` §12): el anfitrión, o uno
/// mismo jugando solo. Recibe **pedidos** y devuelve los **cambios** que
/// todos aplican; el primero que llega gana. Como `WorldAuthority` de la
/// fase 3.
class BuildAuthority {
  BuildAuthority(this.state, {required this.campfireAt});

  final BuildState state;

  /// Dónde está la fogata [id] de la fase 3 (null si ya no está).
  final Vector3? Function(int id) campfireAt;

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
      case 'fundar':
        _found(req, who, emit);
      case 'construir':
        _build(req, who, emit, undo: null);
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
      case 'ayuda':
        _help(req, now, emit);
    }
    return out;
  }

  void _found(Map<String, Object?> req, String who,
      void Function(Map<String, Object?>) emit) {
    final fire = _int(req['f']);
    final at = campfireAt(fire);
    if (at == null) return;
    if (state.baseAt(at) != null) return;
    for (final b in state.bases.values) {
      if (b.campfire == fire) return;
    }
    _foundAt(at, req['u'], who, emit, fire: fire);
  }

  /// Funda una base en [at] (con fogata [fire] o sin ella). Devuelve su
  /// id, o null si no se puede (§4).
  int? _foundAt(Vector3 at, Object? up, String who,
      void Function(Map<String, Object?>) emit,
      {int? fire}) {
    if (state.foundProblem(at) != null) return null;
    final id = _newId();
    final seeds = <String, int>{};
    for (var k = 0; k < 3; k++) {
      final p = Plants.pick(mixRoll(id, k, fire ?? 0));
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
      'f': fire,
      'nombre': name,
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
      final id = _foundAt(at, fb['u'], who, pending.add);
      if (id == null) return;
      // Se valida contra la base que nacería.
      final probe = BuildState()
        ..bases[id] = BuildBase(id, at, buildVecFromJson(fb['u']), '');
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
  bool _paid(PieceDef def, Map<String, Object?> req, int base) {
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
    for (final e in def.cost.entries) {
      if ((paid[e.key] ?? 0) < e.value) return false;
    }
    return true;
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
    emit({
      'k': 'construida',
      'i': _newId(),
      'b': base,
      'o': req['o'],
      'x': stack?.x ?? x,
      'z': stack?.z ?? z,
      'h': stack?.h ?? h,
      'g': stack?.yaw ?? yaw,
      if (req['l'] == true) 'l': true,
      if (tilt is List && tilt.length == 2) 'n': tilt,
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
    emit({
      'k': 'desarmada',
      'i': id,
      'j': who,
      'o': p.def.cost,
      'e': undo == null ? _newId() : 0,
      if (undo != null) 'u': true,
      'pop': ?undo,
    });
    // Sin piezas ni fogata, la base se va.
    final b = state.bases[p.base];
    if (b != null && state.countOf(b.id) <= 1) {
      final fire = b.campfire;
      if (fire == null || campfireAt(fire) == null) {
        emit({'k': 'borrada', 'b': b.id});
      }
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
