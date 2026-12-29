import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../energy/domain/energy_rules.dart';
import '../../inventory/domain/inventory.dart';
import '../../stations/domain/station_state.dart';
import 'belt_rules.dart';

/// Un tramo de cinta que lleva de la pieza [from] a la [to] (`cintas.md`).
class Belt {
  Belt(this.from, this.to, this.cost, this.who, this.length);

  final int from, to;

  /// Cintas que costó y quién la tendió.
  final int cost;
  final String who;
  final double length;

  /// Lo único que lleva, o null si lleva de todo.
  String? only;

  /// La carga, de la primera en llegar a la última en subir.
  final List<String> items = [];

  /// `gaps[0]` es lo que le falta a la primera para llegar; `gaps[i]`, lo
  /// que hay entre la `i − 1` y la `i`.
  final List<double> gaps = [];
  double _sum = 0;

  /// La última que subió: para alternar.
  String? last;

  (int, int) get key => (from, to);

  /// Lo libre desde el comienzo hasta la última cosa (u).
  double get tail => items.isEmpty ? double.infinity : length - _sum;
  bool get open => tail >= BeltRules.spacing - 1e-6;
  bool get ready => items.isNotEmpty && gaps.first <= 1e-6;

  /// ¿Algo avanza?
  bool get moving => _firstLoose >= 0;

  int get _firstLoose {
    for (var i = 0; i < gaps.length; i++) {
      if (gaps[i] > (i == 0 ? 0 : BeltRules.spacing) + 1e-6) return i;
    }
    return -1;
  }

  /// Todo avanza [d] u. Se toca una sola distancia: la primera con lugar
  /// por delante arrastra a las que vienen detrás.
  void advance(double d) {
    while (d > 1e-9) {
      final i = _firstLoose;
      if (i < 0) return;
      final room = gaps[i] - (i == 0 ? 0 : BeltRules.spacing);
      final m = math.min(room, d);
      gaps[i] -= m;
      _sum -= m;
      d -= m;
    }
  }

  void push(String item) {
    final gap = items.isEmpty ? length : math.max(0.0, length - _sum);
    items.add(item);
    gaps.add(gap);
    _sum += gap;
    last = item;
  }

  String? pop() {
    if (items.isEmpty) return null;
    final it = items.removeAt(0), g = gaps.removeAt(0);
    if (gaps.isNotEmpty) {
      gaps[0] += g;
    } else {
      _sum = 0;
    }
    return it;
  }

  /// Dónde va cada cosa desde el comienzo (u), [ahead] u más adelante de lo
  /// que dice la cuenta (para dibujar entre pasos).
  List<double> places(double ahead) {
    final out = <double>[];
    var at = length, slack = 0.0;
    for (var i = 0; i < gaps.length; i++) {
      at -= gaps[i];
      slack += math.max(0.0, gaps[i] - (i == 0 ? 0 : BeltRules.spacing));
      out.add((at + math.min(ahead, slack)).clamp(0.0, length));
    }
    return out;
  }

  Map<String, int> get load {
    final out = <String, int>{};
    for (final i in items) {
      out[i] = (out[i] ?? 0) + 1;
    }
    return out;
  }

  List<Object?> toJson() => [
        from, to, cost, who, length, only, items, //
        [for (final g in gaps) double.parse(g.toStringAsFixed(3))],
      ];

  static Belt? fromJson(Object? v) {
    if (v is! List || v.length < 8) return null;
    final a = v[0], b = v[1], c = v[2], len = v[4], items = v[6], gaps = v[7];
    if (a is! num || b is! num || c is! num || len is! num || a == b) {
      return null;
    }
    if (len <= 0 || items is! List || gaps is! List) return null;
    if (items.length != gaps.length) return null;
    final out = Belt(a.toInt(), b.toInt(), c.toInt(), '${v[3]}', len.toDouble())
      ..only = v[5] as String?;
    for (var i = 0; i < items.length; i++) {
      final g = gaps[i];
      if (items[i] is! String || g is! num) return null;
      out.items.add(items[i] as String);
      out.gaps.add(math.max(0.0, g.toDouble()));
      out._sum += out.gaps.last;
    }
    if (out.items.isNotEmpty) out.last = out.items.last;
    return out;
  }
}

/// Lo que un cambio hace en mi mochila.
typedef BeltEffect = ({Map<String, int> gained, int spent});

/// Las cintas de un mundo (`cintas.md` §8). Cada PC tiene su copia, decide
/// el anfitrión ([BeltAuthority]) y todos aplican los cambios con [apply].
class BeltState {
  final Map<(int, int), Belt> belts = {};
  int seq = 0;

  /// Sube al tender, recoger o cambiar qué lleva una cinta.
  int revision = 0;

  final Map<int, List<Belt>> _out = {}, _in = {};
  int _indexed = -1;

  void _index() {
    if (_indexed == revision) return;
    _indexed = revision;
    _out.clear();
    _in.clear();
    for (final b in belts.values) {
      (_out[b.from] ??= []).add(b);
      (_in[b.to] ??= []).add(b);
    }
  }

  List<Belt> outOf(int id) {
    _index();
    return _out[id] ?? const [];
  }

  List<Belt> into(int id) {
    _index();
    return _in[id] ?? const [];
  }

  int tiesOf(int id) => outOf(id).length + into(id).length;

  /// Lo que iba de sobra del último paso (s).
  double rest = 0;

  /// Pasan [dt] s. [each] corre después de cada paso fijo.
  void advance(double dt, [void Function()? each]) {
    rest += math.min(dt, 0.5);
    while (rest >= BeltRules.step - 1e-9) {
      rest -= BeltRules.step;
      for (final b in belts.values) {
        b.advance(BeltRules.speed * BeltRules.step);
      }
      each?.call();
    }
    if (rest < 0) rest = 0;
  }

  /// Dónde se apoya la banda en la pieza [id], mirando hacia [other].
  static Vector3? anchor(BuildState build, int id, Vector3 other) {
    final p = build.pieces[id], at = StationState.positionOf(build, id);
    final up = build.bases[p?.base]?.frame.up;
    if (p == null || at == null || up == null) return null;
    final to = other - at;
    final flat = to - up * to.dot(up);
    final r = p.type == Pieces.rodillo ? 0.0 : p.def.radius * 0.85;
    if (flat.length2 > 1e-9) flat.normalize();
    return at + flat * r + up * BeltRules.height;
  }

  /// Las dos puntas de un tramo entre [a] y [b].
  static (Vector3, Vector3)? endsOf(BuildState build, int a, int b) {
    final pa = StationState.positionOf(build, a);
    final pb = StationState.positionOf(build, b);
    if (pa == null || pb == null) return null;
    return (anchor(build, a, pb)!, anchor(build, b, pa)!);
  }

  /// Por qué no se puede tender de [a] a [b], o null.
  String? tieProblem(BuildState build, int a, int b) {
    if (a == b) return 'Es la misma pieza';
    final pa = build.pieces[a], pb = build.pieces[b];
    if (pa == null || pb == null) return 'Ahí no va una cinta';
    final ea = BeltRules.endOf(pa.type), eb = BeltRules.endOf(pb.type);
    if (ea == null || eb == null) return whyNot(ea == null ? pa.type : pb.type);
    if (eb == BeltEnd.drill) return 'El taladro solo saca: empieza en él';
    if (belts.containsKey((b, a))) return 'Ya hay una cinta al revés';
    if (pa.base != pb.base &&
        (build.bases[pa.base]?.carrier != null ||
            build.bases[pb.base]?.carrier != null)) {
      return 'Eso se mueve: la cinta se cortaría';
    }
    final (p, q) = endsOf(build, a, b)!;
    final len = p.distanceTo(q);
    if (len > BeltRules.maxSpan) return 'Muy lejos: pon un rodillo en el camino';
    if (len < BeltRules.minSpan) return 'Muy cerca';
    final up = build.bases[pa.base]!.frame.up;
    if (((q - p).dot(up) / len).abs() > BeltRules.maxRise) {
      return 'Muy empinado: dale más vuelta';
    }
    for (final (id, e, piece) in [(a, ea, pa), (b, eb, pb)]) {
      if (tiesOf(id) >= BeltRules.maxTies(e)) {
        return '${piece.def.name}: no le caben más cintas';
      }
    }
    if (belts.length >= BeltRules.maxBelts) return 'Este mundo ya tiene muchas';
    return null;
  }

  /// Lo que se dice al llevar la cinta a algo que no la recibe.
  static String whyNot(String type) => EnergyRules.roleOf(type) == null
      ? 'Ahí no va una cinta'
      : 'Toma sola de los cofres de al lado: lleva la cinta a un cofre';

  BeltEffect apply(Map<String, Object?> c, BuildState build,
      {required String me}) {
    const nothing = (gained: <String, int>{}, spent: 0);
    final s = (c['s'] as num?)?.toInt();
    if (s != null) {
      if (s <= seq) return nothing;
      seq = s;
    }
    if (c['k'] == 'cin_tiende') {
      final b = Belt.fromJson(c['l']);
      if (b == null) return nothing;
      belts[b.key] = b;
      revision++;
      return (gained: const {}, spent: b.who == me ? b.cost : 0);
    }
    final a = c['a'], z = c['b'];
    if (a is! num || z is! num) return nothing;
    final b = belts[(a.toInt(), z.toInt())];
    if (b == null) return nothing;
    switch (c['k']) {
      case 'cin_quita':
        belts.remove(b.key);
        revision++;
        if (c['j'] != me) return nothing;
        return (gained: {...b.load, BeltItems.cinta: b.cost}, spent: 0);
      case 'cin_solo':
        b.only = c['o'] as String?;
        revision++;
      case 'cin_sube':
        final item = c['o'];
        if (item is! String) return nothing;
        final chest = build.chests[(c['c'] as num?)?.toInt() ?? -1];
        if (chest != null) {
          chest.remove(item, 1);
          build.revision++;
        }
        b.push(item);
      case 'cin_llega':
        final item = b.pop();
        final chest = build.chests[b.to];
        if (item != null && chest != null) {
          chest.add(item, 1);
          build.revision++;
        }
      case 'cin_pasa':
        final next = belts[(b.to, (c['d'] as num?)?.toInt() ?? -1)];
        if (next == null) return nothing;
        if (b.pop() case final item?) next.push(item);
    }
    return nothing;
  }

  Map<String, Object?> toJson() => {
        'v': 1,
        'seq': seq,
        'cintas': [for (final b in belts.values) b.toJson()],
      };

  void loadJson(Map<String, Object?> m) {
    belts.clear();
    seq = (m['seq'] as num?)?.toInt() ?? 0;
    for (final e in (m['cintas'] as List?) ?? const []) {
      if (Belt.fromJson(e) case final b?) belts[b.key] = b;
    }
    revision++;
  }
}

/// Quien decide (`cintas.md` §8): el anfitrión, o uno mismo jugando solo.
class BeltAuthority {
  BeltAuthority(this.state, this.build, {this.host = '0'});

  final BeltState state;
  final BuildState build;
  final String host;
  int _seq = 0;

  Map<String, Object?> _stamp(Map<String, Object?> c) {
    _seq = math.max(_seq, state.seq) + 1;
    return {...c, 's': _seq};
  }

  Map<String, Object?> _on(Belt b, Map<String, Object?> c) =>
      _stamp({...c, 'a': b.from, 'b': b.to});

  /// Tender, recoger o elegir qué lleva.
  List<Map<String, Object?>> handle(Map<String, Object?> req) {
    final a = (req['a'] as num?)?.toInt(), b = (req['b'] as num?)?.toInt();
    final who = '${req['j'] ?? ''}';
    if (a == null || b == null) return const [];
    final was = state.belts[(a, b)];
    switch (req['k']) {
      case 'cin_tender':
        if (was != null || state.tieProblem(build, a, b) != null) {
          return const [];
        }
        final (p, q) = BeltState.endsOf(build, a, b)!;
        final len = p.distanceTo(q), cost = BeltRules.costOf(len);
        if (((req['n'] as num?)?.toInt() ?? 0) < cost) return const [];
        return [
          _stamp({'k': 'cin_tiende', 'l': Belt(a, b, cost, who, len).toJson()}),
        ];
      case 'cin_recoger':
        return was == null ? const [] : [_on(was, {'k': 'cin_quita', 'j': who})];
      case 'cin_elegir':
        final o = req['o'];
        if (was == null || o is! String) return const [];
        return [
          _on(was, {'k': 'cin_solo', 'o': was.only == o ? null : o}),
        ];
    }
    return const [];
  }

  int _seenLayout = -1, _seenBelts = -1;

  /// Las cintas de lo que se desarmó vuelven con su carga a quien las puso
  /// si está en la sala ([here]), o al anfitrión.
  List<Map<String, Object?>> prune(bool Function(String who) here) {
    if (_seenLayout == build.layoutRev && _seenBelts == state.revision) {
      return const [];
    }
    _seenLayout = build.layoutRev;
    _seenBelts = state.revision;
    return [
      for (final b in state.belts.values)
        if (!build.pieces.containsKey(b.from) ||
            !build.pieces.containsKey(b.to))
          _on(b, {'k': 'cin_quita', 'j': here(b.who) ? b.who : host}),
    ];
  }

  /// ¿El cofre [id] recibe [item] ahora?
  bool _takes(int id, String item) {
    final c = build.chests[id];
    return c != null &&
        PostRules.accepts(build, id, item) &&
        c.roomFor(item) > 0;
  }

  /// ¿[b] lleva [item] a alguien que lo quiera y tenga lugar?
  bool wanted(Belt b, String item, [Set<(int, int)>? seen]) {
    if (b.only != null && b.only != item) return false;
    if (build.pieces[b.to]?.type != Pieces.rodillo) return _takes(b.to, item);
    final been = seen ?? {};
    if (!been.add(b.key)) return false;
    return state.outOf(b.to).any((n) => wanted(n, item, been));
  }

  final Map<(int, int), double> _sleep = {};
  final Map<int, int> _turn = {};
  double _clock = 0;

  /// Un paso fijo, después de avanzar: lo que llegó baja o pasa, y lo que
  /// espera sube. Cada cambio se aplica al momento con [emit].
  void step(void Function(Map<String, Object?> change) emit) {
    _clock += BeltRules.step;
    // Primero la que hace más que no pasa: así juntar es por turnos.
    final ready = [
      for (final b in state.belts.values)
        if (b.ready) b,
    ]..sort((x, y) => (_served[x.key] ?? 0).compareTo(_served[y.key] ?? 0));
    for (final b in ready) {
      final item = b.items.first;
      if (build.pieces[b.to]?.type != Pieces.rodillo) {
        // Lo que ya va en camino llega aunque después cambien el tipo.
        if ((build.chests[b.to]?.roomFor(item) ?? 0) > 0) {
          emit(_on(b, {'k': 'cin_llega'}));
        }
        continue;
      }
      final outs = state.outOf(b.to);
      final first = _turn[b.to] ?? 0;
      for (var i = 0; i < outs.length; i++) {
        final n = outs[(first + i) % outs.length];
        if (!n.open || !wanted(n, item)) continue;
        _turn[b.to] = (first + i + 1) % outs.length;
        emit(_on(b, {'k': 'cin_pasa', 'd': n.to}));
        _served[b.key] = _clock;
        break;
      }
    }
    for (final b in state.belts.values.toList()) {
      final chest = build.chests[b.from];
      if (chest == null || !b.open) continue;
      if ((_sleep[b.key] ?? 0) > _clock) continue;
      final item = _pick(b, chest);
      if (item == null) {
        _sleep[b.key] = _clock + BeltRules.retry;
        continue;
      }
      emit(_on(b, {'k': 'cin_sube', 'o': item, 'c': b.from}));
    }
  }

  final Map<(int, int), double> _served = {};

  /// Lo que sigue a lo último que subió, si alguien lo quiere.
  String? _pick(Belt b, Inventory chest) {
    final kinds = <String>{for (final s in chest.slots) ?s?.id}.toList()
      ..sort();
    if (kinds.isEmpty) return null;
    final at = b.last == null
        ? 0
        : math.max(0, kinds.indexWhere((k) => k.compareTo(b.last!) > 0));
    for (var i = 0; i < kinds.length; i++) {
      final k = kinds[(at + i) % kinds.length];
      if (wanted(b, k)) return k;
    }
    return null;
  }

  // ── El taladro (§6) ────────────────────────────────────────────────

  bool hasOutlet(int drill) => state.outOf(drill).isNotEmpty;

  /// La cinta del taladro [drill] si puede llevarse una de [item].
  Belt? outlet(int drill, String item) {
    for (final b in state.outOf(drill)) {
      if (b.open && wanted(b, item)) return b;
    }
    return null;
  }

  Map<String, Object?> loadFrom(Belt b, String item) =>
      _on(b, {'k': 'cin_sube', 'o': item});
}
