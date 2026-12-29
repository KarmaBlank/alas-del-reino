import 'dart:math' as math;

import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../stations/domain/station_state.dart';
import 'energy_rules.dart';

/// Un tramo de hilo entre dos piezas ([a] < [b]).
class EnergyLink {
  const EnergyLink(this.a, this.b, this.cost, this.who);

  final int a, b;

  /// Hilos que costó y quién lo ató.
  final int cost;
  final String who;

  (int, int) get key => (a, b);

  List<Object?> toJson() => [a, b, cost, who];

  static EnergyLink? fromJson(Object? v) {
    if (v is! List || v.length < 4) return null;
    final a = v[0], b = v[1], c = v[2];
    if (a is! num || b is! num || c is! num || a == b) return null;
    return EnergyLink(math.min(a.toInt(), b.toInt()),
        math.max(a.toInt(), b.toInt()), c.toInt(), '${v[3]}');
  }
}

/// Una red: lo que está unido, lo que da y lo que pide
/// (`energia_y_maquinas.md` §5).
class EnergyNet {
  EnergyNet(this.pieces);

  final List<int> pieces;
  double supply = 0, demand = 0;

  /// De [supply], lo que dan las fuentes gratis; el resto son calderas.
  double free = 0;

  /// Qué tan fuerte queman las calderas (0–1): solo lo que falta.
  double get burn => supply <= free
      ? 0
      : ((demand - free) / (supply - free)).clamp(0.0, 1.0);

  /// Lo que falta (negativo: lo que sobra).
  double get missing => demand - supply;

  /// A qué velocidad trabaja lo suyo (0–1).
  double get force =>
      supply <= 0 ? 0 : (demand <= supply ? 1 : supply / demand);
}

/// Lo que un cambio hace en mi mochila: hilos y cristales (± los que
/// vuelven o se ponen).
typedef EnergyEffect = ({int gained, int spent, int crystals});

/// Los hilos de un mundo (`energia_y_maquinas.md` §4, §5, §9). Como
/// `StationState`: cada PC tiene su copia, decide el anfitrión
/// ([EnergyAuthority]) y todos aplican los cambios con [apply].
class EnergyState {
  final Map<(int, int), EnergyLink> links = {};
  int seq = 0;

  /// Los segundos de fuego que le quedan a cada caldera.
  final Map<int, double> fires = {};

  /// Las máquinas forzadas y quién puso el cristal (§5.1).
  final Map<int, String> forced = {};

  /// Sube al atar y desatar.
  int revision = 0;

  /// Las redes, numeradas solo cuando cambian los hilos.
  final List<EnergyNet> nets = [];
  final Map<int, EnergyNet> _netOf = {};
  final Map<int, int> _ties = {};
  int _numbered = -1;

  /// Cuántas veces se numeraron (para las pruebas).
  int numberings = 0;

  static (int, int) keyOf(int a, int b) => a < b ? (a, b) : (b, a);

  bool linked(int a, int b) => links.containsKey(keyOf(a, b));

  int tiesOf(int id) {
    _number();
    return _ties[id] ?? 0;
  }

  /// La red de la pieza [id], o null si no tiene hilo.
  EnergyNet? netOf(int id) {
    _number();
    return _netOf[id];
  }

  void _number() {
    if (_numbered == revision) return;
    _numbered = revision;
    numberings++;
    nets.clear();
    _netOf.clear();
    _ties.clear();
    final next = <int, List<int>>{};
    for (final l in links.values) {
      (next[l.a] ??= []).add(l.b);
      (next[l.b] ??= []).add(l.a);
    }
    for (final e in next.entries) {
      _ties[e.key] = e.value.length;
      if (_netOf.containsKey(e.key)) continue;
      final net = EnergyNet([e.key]);
      _netOf[e.key] = net;
      for (var i = 0; i < net.pieces.length; i++) {
        for (final o in next[net.pieces[i]]!) {
          if (_netOf.containsKey(o)) continue;
          _netOf[o] = net;
          net.pieces.add(o);
        }
      }
      nets.add(net);
    }
  }

  /// Revisa lo que da y lo que pide cada red. [supplyOf] y [working] solo
  /// se preguntan por lo que está unido.
  void measure(BuildState build,
      {required double Function(int id, EnergyRole role) supplyOf,
      required bool Function(int id, EnergyRole role) working}) {
    _number();
    for (final n in nets) {
      var supply = 0.0, demand = 0.0, free = 0.0;
      for (final id in n.pieces) {
        final p = build.pieces[id];
        final role = p == null ? null : EnergyRules.roleOf(p.type);
        if (role == null || role == EnergyRole.post) continue;
        if (role == EnergyRole.boiler) {
          if ((fires[id] ?? 0) > 0) supply += EnergyRules.boilerOutput;
        } else if (EnergyRules.isSource(role)) {
          final s = supplyOf(id, role);
          supply += s;
          free += s;
        } else if (role == EnergyRole.tower && supplyOf(id, role) > 0) {
          // La torre terminada es una fuente más (`obras_grandes.md` §5).
          supply += supplyOf(id, role);
          free += supplyOf(id, role);
        } else if (working(id, role)) {
          demand += demandOf(id, role);
        }
      }
      n
        ..supply = supply
        ..free = free
        ..demand = demand;
    }
  }

  /// La fuerza que le llega a la pieza [id] (0 sin hilo).
  double forceOf(int id) => netOf(id)?.force ?? 0;

  /// Lo que pide la pieza [id] trabajando.
  double demandOf(int id, EnergyRole role) =>
      EnergyRules.demandOf(role) *
      (forced.containsKey(id) ? EnergyRules.forcedDemand : 1);

  /// Lo que le faltaría a su red si se fuerza la pieza [id] (≤ 0: alcanza).
  double missingIfForced(int id, EnergyRole role, {required bool working}) {
    final n = netOf(id);
    if (n == null) return 0;
    final base = EnergyRules.demandOf(role);
    return n.missing +
        base * EnergyRules.forcedDemand -
        (working ? demandOf(id, role) : 0);
  }

  /// A qué velocidad trabaja: su fuerza, el doble si está forzada.
  double speedOf(int id) =>
      forceOf(id) * (forced.containsKey(id) ? EnergyRules.forcedSpeed : 1);

  /// Pasan [dt] s de fuego. Cada PC lo cuenta igual; el anfitrión manda
  /// cuánto queda con cada combustible que entra.
  void burn(double dt) {
    for (final n in nets) {
      final k = n.burn;
      if (k <= 0) continue;
      for (final id in n.pieces) {
        final f = fires[id];
        if (f != null && f > 0) fires[id] = math.max(0, f - dt * k);
      }
    }
  }

  /// Por qué no se puede atar [a] con [b], o null.
  String? tieProblem(BuildState build, int a, int b) {
    if (a == b) return 'Es la misma pieza';
    final pa = build.pieces[a], pb = build.pieces[b];
    final ra = pa == null ? null : EnergyRules.roleOf(pa.type);
    final rb = pb == null ? null : EnergyRules.roleOf(pb.type);
    if (pa == null || pb == null || ra == null || rb == null) {
      return 'Ahí no se ata el hilo';
    }
    if (pa.base != pb.base &&
        (build.bases[pa.base]?.carrier != null ||
            build.bases[pb.base]?.carrier != null)) {
      return 'Eso se mueve: el hilo se cortaría';
    }
    if (spanOf(build, a, b)! > EnergyRules.spanOf(pa.type, pb.type)) {
      return 'Muy lejos: pon un poste en el camino';
    }
    for (final (id, p) in [(a, pa), (b, pb)]) {
      if (tiesOf(id) >= EnergyRules.maxTies(p.type)) {
        return '${p.def.name}: no le caben más hilos';
      }
    }
    return null;
  }

  /// Lo que mide el tramo de [a] a [b] (u, de pie a pie).
  static double? spanOf(BuildState build, int a, int b) {
    final pa = StationState.positionOf(build, a);
    final pb = StationState.positionOf(build, b);
    return pa == null || pb == null ? null : pa.distanceTo(pb);
  }

  EnergyEffect apply(Map<String, Object?> c, BuildState build,
      {required String me}) {
    const nothing = (gained: 0, spent: 0, crystals: 0);
    final s = (c['s'] as num?)?.toInt();
    if (s != null) {
      if (s <= seq) return nothing;
      seq = s;
    }
    switch (c['k']) {
      case 'ene_ata':
        final l = EnergyLink.fromJson(c['l']);
        if (l == null) return nothing;
        links[l.key] = l;
        revision++;
        return (gained: 0, spent: l.who == me ? l.cost : 0, crystals: 0);
      case 'ene_suelta':
        final l = EnergyLink.fromJson(c['l']);
        if (l == null || links.remove(l.key) == null) return nothing;
        revision++;
        return (gained: c['j'] == me ? l.cost : 0, spent: 0, crystals: 0);
      case 'ene_quema':
        final id = (c['i'] as num?)?.toInt(), t = (c['t'] as num?)?.toDouble();
        if (id == null || t == null) return nothing;
        fires[id] = t;
        // Si salió de un cofre, se descuenta en todas las PCs.
        final from = build.chests[(c['c'] as num?)?.toInt() ?? -1];
        if (from != null && c['o'] is String) {
          from.remove(c['o'] as String, (c['n'] as num?)?.toInt() ?? 1);
          build.revision++;
        }
      case 'ene_fuerza':
        final id = (c['i'] as num?)?.toInt();
        if (id == null || forced.containsKey(id)) return nothing;
        forced[id] = '${c['j']}';
        return (gained: 0, spent: 0, crystals: c['j'] == me ? -1 : 0);
      case 'ene_afloja':
        if (forced.remove((c['i'] as num?)?.toInt()) == null) return nothing;
        return (gained: 0, spent: 0, crystals: c['j'] == me ? 1 : 0);
      case 'ene_apaga':
        fires.remove((c['i'] as num?)?.toInt());
      case 'ene_saca':
        final chest = build.chests[(c['c'] as num?)?.toInt() ?? -1];
        final item = c['o'];
        if (chest != null && item is String) {
          chest.add(item, (c['n'] as num?)?.toInt() ?? 1);
          build.revision++;
        }
    }
    return nothing;
  }

  Map<String, Object?> toJson() => {
        'v': 1,
        'seq': seq,
        'hilos': [for (final l in links.values) l.toJson()],
        if (forced.isNotEmpty)
          'forzadas': [
            for (final e in forced.entries) [e.key, e.value],
          ],
        'fuegos': [
          for (final e in fires.entries) [e.key, e.value.roundToDouble()],
        ],
      };

  void loadJson(Map<String, Object?> m) {
    links.clear();
    fires.clear();
    forced.clear();
    for (final e in (m['forzadas'] as List?) ?? const []) {
      if (e case [final num id, final String who]) forced[id.toInt()] = who;
    }
    for (final e in (m['fuegos'] as List?) ?? const []) {
      if (e case [final num id, final num t]) fires[id.toInt()] = t.toDouble();
    }
    seq = (m['seq'] as num?)?.toInt() ?? 0;
    for (final e in (m['hilos'] as List?) ?? const []) {
      if (EnergyLink.fromJson(e) case final l?) links[l.key] = l;
    }
    revision++;
  }
}

/// Quien decide (`energia_y_maquinas.md` §9): el anfitrión, o uno mismo
/// jugando solo. Devuelve cambios numerados; no los aplica.
class EnergyAuthority {
  EnergyAuthority(this.state, this.build, {this.host = '0'});

  final EnergyState state;
  final BuildState build;
  final String host;
  int _seq = 0;

  /// Lo que lleva cada taladro de su mena (0–1; no se guarda).
  final Map<int, double> progress = {};
  int _seenLayout = -1, _seenLinks = -1;

  Map<String, Object?> _stamp(Map<String, Object?> c) {
    _seq = math.max(_seq, state.seq) + 1;
    return {...c, 's': _seq};
  }

  /// Atar o, si ya están unidas, desatar.
  List<Map<String, Object?>> handle(Map<String, Object?> req) {
    if (req['k'] == 'ene_echa') return _load(req);
    if (req['k'] == 'ene_forzar') return _force(req);
    if (req['k'] != 'ene_hilo') return const [];
    final a = (req['a'] as num?)?.toInt(), b = (req['b'] as num?)?.toInt();
    final who = '${req['j'] ?? ''}';
    if (a == null || b == null) return const [];
    final was = state.links[EnergyState.keyOf(a, b)];
    if (was != null) {
      return [_stamp({'k': 'ene_suelta', 'l': was.toJson(), 'j': who})];
    }
    if (state.tieProblem(build, a, b) != null) return const [];
    final cost = EnergyRules.costOf(EnergyState.spanOf(build, a, b)!);
    if (((req['n'] as num?)?.toInt() ?? 0) < cost) return const [];
    final (x, y) = EnergyState.keyOf(a, b);
    return [_stamp({'k': 'ene_ata', 'l': [x, y, cost, who]})];
  }

  /// Engastar el cristal o, si ya tiene, sacarlo (§5.1).
  List<Map<String, Object?>> _force(Map<String, Object?> req) {
    final id = (req['i'] as num?)?.toInt(), who = '${req['j'] ?? ''}';
    if (id == null) return const [];
    if (state.forced.containsKey(id)) {
      return [_stamp({'k': 'ene_afloja', 'i': id, 'j': who})];
    }
    final p = build.pieces[id];
    if (p == null || !EnergyRules.canForce(EnergyRules.roleOf(p.type))) {
      return const [];
    }
    if (state.tiesOf(id) == 0 || ((req['n'] as num?) ?? 0) < 1) return const [];
    return [_stamp({'k': 'ene_fuerza', 'i': id, 'j': who})];
  }

  /// Echar a mano hasta [EnergyRules.handful] de un combustible.
  List<Map<String, Object?>> _load(Map<String, Object?> req) {
    final id = (req['i'] as num?)?.toInt(), item = req['o'];
    if (id == null || item is! String) return const [];
    if (build.pieces[id]?.type != Pieces.caldera) return const [];
    final n = loadable(state.fires[id] ?? 0, item, (req['n'] as num?) ?? 0);
    if (n <= 0) return const [];
    return [
      _stamp({
        'k': 'ene_quema',
        'i': id,
        'o': item,
        'n': n,
        'j': '${req['j'] ?? ''}',
        't': (state.fires[id] ?? 0) + EnergyRules.fuel[item]! * n,
      }),
    ];
  }

  /// Cuántos [item] caben en un fuego de [now] s, teniendo [have].
  static int loadable(double now, String item, num have) {
    final each = EnergyRules.fuel[item];
    if (each == null) return 0;
    final room = ((EnergyRules.fireMax - now) / each + 1e-9).floor();
    return math.min(math.min(have.toInt(), EnergyRules.handful), room);
  }

  /// Las calderas a punto de apagarse toman carbón de los cofres de al
  /// lado; las que se desarmaron se olvidan.
  List<Map<String, Object?>> stoke() {
    final out = <Map<String, Object?>>[];
    for (final id in state.fires.keys) {
      if (!build.pieces.containsKey(id)) {
        out.add(_stamp({'k': 'ene_apaga', 'i': id}));
      }
    }
    // Lo que ya se prometió en esta vuelta de cada cofre.
    final used = <(int, String), int>{};
    for (final n in state.nets) {
      // Sin quien pida, o si alcanza con lo gratis, no se enciende nada.
      if (n.demand <= n.free) continue;
      for (final id in n.pieces) {
        if (build.pieces[id]?.type != Pieces.caldera) continue;
        final now = state.fires[id] ?? 0;
        if (now > 1) continue;
        final got = _coalFor(id, used);
        if (got == null) continue;
        used[got] = (used[got] ?? 0) + 1;
        out.add(_stamp({
          'k': 'ene_quema',
          'i': id,
          'c': got.$1,
          'o': got.$2,
          'n': 1,
          't': now + EnergyRules.fuel[got.$2]!,
        }));
      }
    }
    return out;
  }

  (int, String)? _coalFor(int id, Map<(int, String), int> used) {
    final at = StationState.positionOf(build, id);
    if (at == null) return null;
    for (final item in EnergyRules.autoFuel) {
      for (final (cid, c) in PostRules.chestsFor(build, id)) {
        final d = StationState.positionOf(build, cid)?.distanceTo(at);
        if (d == null || d > PostRules.reach) continue;
        if (c.count(item) > (used[(cid, item)] ?? 0)) return (cid, item);
      }
    }
    return null;
  }

  /// Los hilos de lo que se desarmó vuelven a quien los ató si está en la
  /// sala ([here]), o al anfitrión.
  List<Map<String, Object?>> prune(bool Function(String who) here) {
    if (_seenLayout == build.layoutRev && _seenLinks == state.revision) {
      return const [];
    }
    _seenLayout = build.layoutRev;
    _seenLinks = state.revision;
    return [
      for (final l in state.links.values)
        if (!build.pieces.containsKey(l.a) || !build.pieces.containsKey(l.b))
          _stamp({
            'k': 'ene_suelta',
            'l': l.toJson(),
            'j': here(l.who) ? l.who : host,
          }),
      for (final e in state.forced.entries)
        if (!build.pieces.containsKey(e.key))
          _stamp({
            'k': 'ene_afloja',
            'i': e.key,
            'j': here(e.value) ? e.value : host,
          }),
    ];
  }

  /// Las cintas que salen de un taladro (`cintas.md` §6): si tiene una,
  /// todo va por ahí.
  ({
    bool Function(int id) has,
    bool Function(int id, String item) free,
    void Function(int id, String item) put,
  })? belts;

  /// ¿Tiene dónde dejar una de [item]?
  bool canDrop(int id, String item) => (belts?.has(id) ?? false)
      ? belts!.free(id, item)
      : chestFor(id, item) != null;

  /// El cofre donde el taladro [id] deja una unidad de [item], o null.
  int? chestFor(int id, String item) {
    final p = build.pieces[id];
    final at = StationState.positionOf(build, id);
    if (p == null || at == null) return null;
    for (final (cid, c) in PostRules.chestsFor(build, id)) {
      final d = StationState.positionOf(build, cid)?.distanceTo(at);
      if (d == null || d > PostRules.reach) continue;
      if (PostRules.accepts(build, cid, item) && c.roomFor(item) > 0) {
        return cid;
      }
    }
    return null;
  }

  /// Avanza los taladros [dt] s. [oreOf]: la mena de su veta, o null.
  List<Map<String, Object?>> drill(
      double dt, String? Function(int id) oreOf) {
    final out = <Map<String, Object?>>[];
    for (final n in state.nets) {
      final f = n.force;
      if (f <= 0) continue;
      for (final id in n.pieces) {
        if (build.pieces[id]?.type != Pieces.taladro) continue;
        final ore = oreOf(id);
        if (ore == null) continue;
        var k = (progress[id] ?? 0) +
            dt * state.speedOf(id) / EnergyRules.drillSeconds;
        if (k >= 1) {
          final onBelt = belts?.has(id) ?? false;
          final chest = onBelt ? null : chestFor(id, ore);
          if (onBelt && belts!.free(id, ore)) {
            k -= 1;
            belts!.put(id, ore);
          } else if (chest == null) {
            k = 1; // lista, esperando lugar
          } else {
            k -= 1;
            out.add(_stamp(
                {'k': 'ene_saca', 'i': id, 'c': chest, 'o': ore, 'n': 1}));
          }
        }
        progress[id] = math.min(k, 1);
      }
    }
    return out;
  }
}
