import 'base_grid.dart';
import 'build_state.dart';
import 'pieces.dart';

/// El alto del terreno en (x, z) del marco de la base.
typedef SupportGround = double Function(double x, double z);

/// Apoyo entre piezas (`construccion_v3.md` §4). Dart puro: se calcula de
/// las piezas, no se guarda, y da lo mismo en todas las máquinas.
///
/// Cada pieza de grilla toca **puntos** de la grilla: las esquinas de su
/// celda o de su borde (o su vértice), a la altura de su pie y, si es
/// vertical, de su tope. Dos piezas que comparten un punto se apoyan.
/// El apoyo vale 1 en lo que toca el terreno y baja al pasar de una
/// pieza a otra: poco hacia arriba (una pared sobre otra, un piso sobre
/// una pared), 1/voladizo de costado (un piso que sale de otro).
class BuildSupport {
  BuildSupport(Iterable<PieceRecord> pieces, this.groundAt) {
    for (final p in pieces) {
      final n = _Node.of(p, groundAt);
      if (n == null) continue;
      _nodes[p.id] = n;
      for (final k in n.points) {
        (_at[k] ??= []).add(n);
      }
    }
    _spread(_nodes.values, stability);
  }

  final SupportGround groundAt;

  /// Apoyo de cada pieza de grilla, de 0 (sin apoyo) a 1 (en el suelo).
  final Map<int, double> stability = {};

  final Map<int, _Node> _nodes = {};
  final Map<int, List<_Node>> _at = {};

  /// Lo que se pierde al subir (una pared sobre otra).
  static const upLoss = 0.02;

  /// Por debajo de esto no hay apoyo.
  static const eps = 1e-6;

  /// Un pie a menos de esto sobre el terreno lo toca.
  static const groundGap = 0.2;

  /// Celdas que sale de costado cada material, contando la que toca lo
  /// que la sostiene: madera 3, techos 2, piedra 1.
  static int cantilever(PieceDef d) {
    if (d.layer == CellLayer.roof && d.snap == Snap.cell) return 2;
    for (final k in d.cost.keys) {
      if (_heavy.contains(k)) return 1;
    }
    return 3;
  }

  // La tierra con pasto (el domo del Hobbit) no: se traba como un domo y
  // su centro va de costado.
  static const _heavy = {'piedra', 'sillar', 'ladrillo', 'adobe'};

  /// Los cimientos se hunden en el terreno hasta 2 niveles (§2.1).
  static bool sinks(PieceDef d) =>
      d.id == Pieces.pilarPiedra || d.id == Pieces.zocaloPiedra;

  /// El apoyo de [id] (las que no son de grilla, muebles y caminos,
  /// siempre tienen).
  double of(int id) => stability[id] ?? 1;

  bool supported(int id) => of(id) > eps;

  /// El apoyo que tendría [p] si se pusiera ahora.
  double candidate(PieceRecord p) {
    final n = _Node.of(p, groundAt);
    if (n == null) return 1;
    if (n.grounded) return 1;
    var best = 0.0;
    for (final k in n.points) {
      for (final a in _at[k] ?? const <_Node>[]) {
        final s = (stability[a.id] ?? 0) - _loss(a, n, k);
        if (s > best) best = s;
      }
    }
    return best;
  }

  /// Las piezas que se quedarían sin apoyo si se quita [id].
  List<int> orphansWithout(int id) {
    if (!_nodes.containsKey(id)) return const [];
    final out = <int, double>{};
    _spread([
      for (final n in _nodes.values)
        if (n.id != id) n,
    ], out, skip: id);
    return [
      for (final e in stability.entries)
        if (e.key != id && e.value > eps && (out[e.key] ?? 0) <= eps) e.key,
    ]..sort();
  }

  /// Reparte el apoyo desde lo que toca el terreno (Bellman-Ford con
  /// cola: las pérdidas son positivas, así que termina).
  void _spread(Iterable<_Node> nodes, Map<int, double> out, {int? skip}) {
    final queue = <_Node>[];
    for (final n in nodes) {
      out[n.id] = n.grounded ? 1 : 0;
      if (n.grounded) queue.add(n);
    }
    var head = 0;
    while (head < queue.length) {
      final a = queue[head++];
      final sa = out[a.id]!;
      for (final k in a.points) {
        for (final b in _at[k] ?? const <_Node>[]) {
          if (b.id == a.id || b.id == skip) continue;
          final s = sa - _loss(a, b, k);
          if (s > (out[b.id] ?? 0) + 1e-9) {
            out[b.id] = s;
            queue.add(b);
          }
        }
      }
    }
  }

  /// Lo que pierde el apoyo al pasar de [a] a [b] por el punto [k].
  static double _loss(_Node a, _Node b, int k) {
    final y = _Node.yOf(k);
    // a ofrece su tope en y: un piso (plano) o el tope de algo vertical.
    final aTop = a.flat ? y == a.bottom : y == a.top;
    final up = (aTop && !b.flat && y == b.bottom) ||
        (!a.flat && y == a.top && b.flat && y == b.bottom) ||
        // Un piso sobre una viga (la viga cuelga bajo su pie).
        (a.beam && b.flat && !b.beam && y == b.bottom);
    return up ? upLoss : 1 / b.reach;
  }
}

/// Una pieza de grilla vista por el apoyo.
class _Node {
  _Node(this.id, this.bottom, this.top, this.flat, this.reach, this.points,
      this.grounded, {this.beam = false});

  final int id;

  /// Pie y tope en medios niveles.
  final int bottom, top;

  /// Piso, techo: sin tope propio (se pasa de costado).
  final bool flat;

  /// Voladizo de su material (§4).
  final int reach;
  final List<int> points;
  final bool grounded;

  /// Viga: plana, pero lo que se apoya encima sube sin perder (§4).
  final bool beam;

  static const _c = BaseRules.cell;

  static int key(int i, int j, int y) =>
      ((i + 4096) * 8192 + (j + 4096)) * 2048 + (y + 1024);

  static int yOf(int k) => k % 2048 - 1024;

  static _Node? of(PieceRecord p, SupportGround groundAt) {
    if (p.free) return null;
    final d = Pieces.of(p.type);
    if (d == null || d.isPath) return null;
    final slot = p.slot;
    if (slot == null) return null;
    final parts = slot.split(':');
    final kind = parts[0];
    final i = int.parse(parts[1]), j = int.parse(parts[2]);
    final lvl = p.level;
    final bottom = 2 * lvl;
    // La loma de pasto sube un nivel entero (su malla llega al tope de la
    // pared) y sostiene la tierra del domo encima; los demás techos son
    // planos (se pasa de costado).
    final loma = d.id == Pieces.loma;
    final rise = loma
        ? 2
        : (d.modelHeight / BaseRules.modelLevel * 2).round().clamp(0, 2);
    final flat = rise == 0 ||
        (!loma && d.snap == Snap.cell && d.layer == CellLayer.roof);
    // Los hastiales y techos no ofrecen esquinas arriba (terminan en punta).
    final gable = d.modelHeight > BaseRules.modelLevel * 1.2;
    final top = flat ? bottom : bottom + rise;
    final corners = <(int, int)>[];
    switch (kind) {
      case 'c':
        corners.addAll([(i, j), (i + 1, j), (i, j + 1), (i + 1, j + 1)]);
      case 'e':
        final o = int.parse(parts[3]);
        corners.addAll(o == 0 ? [(i, j), (i + 1, j)] : [(i, j), (i, j + 1)]);
      case 'v':
        corners.add((i, j));
      default:
        return null;
    }
    final points = <int>[
      for (final (a, b) in corners) key(a, b, bottom),
      if (!flat && !gable)
        for (final (a, b) in corners) key(a, b, top),
    ];
    // Toca el terreno en alguna esquina o en el centro.
    final reach = BuildSupport.sinks(d)
        ? 2 * BaseRules.wallHeight + BuildSupport.groundGap
        : BuildSupport.groundGap;
    var grounded = p.h - groundAt(p.x, p.z) < reach;
    for (final (a, b) in corners) {
      if (grounded) break;
      grounded = p.h - groundAt(a * _c, b * _c) < reach;
    }
    return _Node(p.id, bottom, top, flat, BuildSupport.cantilever(d), points,
        grounded, beam: d.id == Pieces.vigaMadera);
  }
}
