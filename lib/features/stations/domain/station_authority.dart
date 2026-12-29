import 'dart:math' as math;

import '../../building/domain/build_state.dart';
import '../../inventory/domain/recipes.dart';
import 'fuel.dart';
import 'station_state.dart';

/// Quien decide las colas (`estaciones.md` §5): el anfitrión, o uno mismo
/// jugando solo. Recibe **pedidos** y devuelve **cambios** numerados que
/// todos aplican con [StationState.apply]. No los aplica: los aplica quien
/// los recibe (incluido el anfitrión).
class StationAuthority {
  StationAuthority(this.state, this.build, {this.host = '0'});

  final StationState state;
  final BuildState build;

  /// Mi id (el del anfitrión): recibe lo que nadie más puede.
  final String host;

  int _ids = 0;
  int _seq = 0;

  int _newId() {
    final id = math.max(state.nextId, _ids);
    _ids = id + 1;
    return id;
  }

  Map<String, Object?> _stamp(Map<String, Object?> c) {
    _seq = math.max(_seq, state.seq) + 1;
    return {...c, 's': _seq};
  }

  /// Los cambios de un pedido [req] de `j`.
  List<Map<String, Object?>> handle(Map<String, Object?> req) {
    final out = <Map<String, Object?>>[];
    void emit(Map<String, Object?> c) => out.add(_stamp(c));
    final who = req['j'] as String? ?? '';
    final id = _int(req['i']);
    final kind = StationState.stationOf(build, id);
    if (kind == null) return out;
    final q = state.queues[id];

    switch (req['k']) {
      case 'est_pedir':
        final r = Recipes.byId(req['r'] as String? ?? '');
        if (r == null || r.station != kind) return out;
        if ((q?.orders.length ?? 0) >= StationRules.maxOrders) return out;
        final n = _int(req['n']).clamp(1, StationRules.maxPerOrder);
        // Permanente: mantener tantos en los cofres (sin adelanto).
        final keep = req['m'] == null
            ? null
            : _int(req['m']).clamp(1, 999);
        // El adelanto: nunca más de lo que pide el pedido entero.
        final inv = <String, int>{};
        final m = req['inv'];
        if (m is Map && keep == null) {
          for (final e in r.ingredients.entries) {
            final give = math.min(_int(m[e.key]), e.value * n);
            if (give > 0) inv[e.key] = give;
          }
          // Y el combustible que pide (`Fuel`), nunca más de lo justo.
          final fuel = Fuel.advance(r, n, {
            for (final e in m.entries) '${e.key}': _int(e.value),
          });
          for (final e in fuel.entries) {
            inv[e.key] = (inv[e.key] ?? 0) + e.value;
          }
        }
        emit({
          'k': 'est_orden',
          'i': id,
          'o': _newId(),
          'r': r.id,
          'n': n,
          'j': who,
          if (inv.isNotEmpty) 'inv': inv,
          'm': ?keep,
        });
      case 'est_cancelar':
        if (q?.orderById(_int(req['o'])) == null) return out;
        emit({'k': 'est_cancelada', 'i': id, 'o': _int(req['o']), 'j': who});
      case 'est_atender':
        final w = (req['w'] as String?) ?? who;
        final on = req['on'] == true;
        if ((q?.workers.contains(w) ?? false) == on) return out;
        emit({
          'k': 'est_atiende',
          'i': id,
          'w': w,
          'on': on,
          // La llama de una criatura de fuego calienta el horno (§4.1).
          if (on && req['fuego'] == true && kind == Station.kiln)
            'fuego': true,
          if (q?.unit != null) 'l': q!.unit!.left,
        });
      case 'est_recoger':
        if (q == null || q.tray.isEmpty) return out;
        emit({'k': 'est_recogida', 'i': id, 'j': who, 'o': {...q.tray}});
    }
    return out;
  }

  /// El paso del anfitrión: avanza las unidades [dt] s y devuelve los
  /// cambios de lo que empieza, termina o se quedó sin estación. Avanzar
  /// toca el estado directo (cada invitado lo imita); lo demás, solo con
  /// los cambios.
  List<Map<String, Object?>> tick(double dt) {
    final out = <Map<String, Object?>>[];
    rememberBases();
    state.advance(dt);
    for (final q in state.queues.values.toList()) {
      if (StationState.stationOf(build, q.id) == null) {
        if (!q.idle || q.tray.isNotEmpty) out.add(_stamp(_gone(q)));
        continue;
      }
      q.woodpile = StationState.stationOf(build, q.id) == Station.woodpile;
      if (q.unit == null && q.asleep(build)) continue;
      final before = out.length;
      // La gente de la leñera necesita hacha: la toma del mejor cofre de
      // al lado (`progresion_y_automatizacion.md` §4.1).
      if (q.woodpile &&
          !q.hasAxe &&
          q.workers.any(StationRules.isPerson) &&
          !_axeAsked.contains(q.id)) {
        if (PostRules.bestAxe(build, q.id) case (final c, final axe)) {
          _axeAsked.add(q.id);
          out.add(_stamp({'k': 'est_hacha', 'i': q.id, 'c': c, 'ha': axe}));
        }
      }
      if (q.hasAxe) _axeAsked.remove(q.id);
      final u = q.unit;
      if (u != null) {
        if (u.left <= 0) out.add(_stamp(_done(q, u)));
        continue;
      }
      if (q.workers.isEmpty && (q.power <= 0 || q.woodpile)) continue;
      for (final o in q.orders) {
        final plan = StationState.planUnit(build, q, o);
        if (plan == null) continue;
        out.add(_stamp({
          'k': 'est_empieza',
          'i': q.id,
          'o': o.id,
          'sec': StationRules.secondsOf(o.def!),
          if (plan.paid.isNotEmpty) 'pago': plan.paid,
          'h': plan.heat,
          if (plan.chests.isNotEmpty)
            'cofres': {
              for (final e in plan.chests.entries) '${e.key}': e.value,
            },
        }));
        break;
      }
      if (out.length == before) q.sleep(build);
    }
    return out;
  }

  /// Las leñeras que ya pidieron hacha (hasta que el cambio llegue).
  final Set<int> _axeAsked = {};

  /// La unidad terminó: a la mochila de quien la encargó si la atiende,
  /// si no al cofre de al lado más cercano que la acepte y tenga lugar
  /// (`progresion_y_automatizacion.md` §4.2); lo que no quepa, a la
  /// bandeja.
  Map<String, Object?> _done(StationQueue q, StationUnit u) {
    final o = q.orderById(u.order);
    final r = o?.def;
    final item = r?.result ?? '';
    final n = r?.count ?? 0;
    // La gente que leña gasta el hacha: una unidad menos.
    final wear = q.woodpile &&
        q.hasAxe &&
        q.workers.any(StationRules.isPerson);
    final hu = wear ? {'hu': q.axeLeft - 1} : const <String, Object?>{};
    if (o != null && q.workers.contains(o.who)) {
      return {
        'k': 'est_hecho',
        'i': q.id,
        'o': u.order,
        'item': item,
        'n': n,
        'para': o.who,
        ...hu,
      };
    }
    int? chest;
    final near = PostRules.chestsFor(build, q.id);
    for (final whole in [true, false]) {
      for (final (id, c) in near) {
        if (!PostRules.accepts(build, id, item)) continue;
        if (whole ? c.roomFor(item) >= n : c.roomFor(item) > 0) {
          chest = id;
          break;
        }
      }
      if (chest != null) break;
    }
    // Ningún cofre lo acepta por su tipo: el primero con lugar.
    if (chest == null) {
      for (final (id, c) in near) {
        if (c.roomFor(item) > 0) {
          chest = id;
          break;
        }
      }
    }
    return {
      'k': 'est_hecho',
      'i': q.id,
      'o': u.order,
      'item': item,
      'n': n,
      'c': ?chest,
      ...hu,
    };
  }

  /// La estación se desarmó (§4): todo lo suyo a los cofres de la base;
  /// lo que no quepa, a quien hizo el último pedido.
  Map<String, Object?> _gone(StationQueue q) {
    final all = <String, int>{...q.tray};
    void add(Map<String, int> m) {
      for (final e in m.entries) {
        all[e.key] = (all[e.key] ?? 0) + e.value;
      }
    }

    for (final o in q.orders) {
      add(o.paid);
    }
    if (q.unit case final u?) add(u.used);
    // El hacha de la leñera vuelve.
    if (q.hasAxe) add({q.axe!: 1});
    // La base ya no conoce la pieza: la de los cofres es la del pedido.
    final base = _baseOfGone(q);
    final toChests = <int, Map<String, int>>{};
    if (base != null) {
      final room = {for (final (id, c) in build.chestsOf(base)) id: c};
      for (final e in all.entries.toList()) {
        var left = e.value;
        for (final r in room.entries) {
          if (left <= 0) break;
          final put = math.min(left, r.value.roomFor(e.key));
          if (put <= 0) continue;
          (toChests[r.key] ??= {})[e.key] = put;
          left -= put;
        }
        left > 0 ? all[e.key] = left : all.remove(e.key);
      }
    }
    final last = q.orders.isEmpty ? host : q.orders.last.who;
    return {
      'k': 'est_borrada',
      'i': q.id,
      if (toChests.isNotEmpty)
        'cofres': {for (final e in toChests.entries) '${e.key}': e.value},
      if (all.isNotEmpty) 'o': all,
      'j': last,
    };
  }

  /// La base de una estación desarmada: la recuerda [rememberBases].
  int? _baseOfGone(StationQueue q) => _bases[q.id];

  final Map<int, int> _bases = {};

  /// Anota la base de cada estación con cola mientras existe (para
  /// devolver lo suyo si se desarma).
  void rememberBases() {
    for (final q in state.queues.values) {
      if (build.pieces[q.id] case final p?) _bases[q.id] = p.base;
    }
  }
}

int _int(Object? v) => (v as num?)?.toInt() ?? 0;
