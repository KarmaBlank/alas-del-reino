import 'dart:math' as math;

import 'base_grid.dart';
import 'build_state.dart';
import 'pieces.dart';
import 'pillar_depth.dart';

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
      _index(n);
    }
    // Todo de una (al cargar): desde lo que toca el terreno.
    final queue = <_Node>[];
    for (final n in _nodes.values) {
      stability[n.id] = n.grounded ? 1 : 0;
      if (n.grounded) queue.add(n);
    }
    _relax(queue, stability);
  }

  final SupportGround groundAt;

  /// Apoyo de cada pieza de grilla, de 0 (sin apoyo) a 1 (en el suelo).
  final Map<int, double> stability = {};

  final Map<int, _Node> _nodes = {};
  final Map<int, List<_Node>> _at = {};

  /// Las piezas que conoce (para ponerse al día con un cambio).
  Iterable<int> get ids => _nodes.keys;

  /// La construcción entera de [id] (`construccion_v3.md` §7): las piezas
  /// unidas a ella por puntos de apoyo compartidos, ella incluida.
  ///
  /// Los bloques de relleno (el cimiento que pone el asiento de un plano,
  /// [isFill]) cuentan como terreno: se eligen con lo que está parado
  /// encima de su columna, pero no unen de costado. Así dos casas cuyos
  /// cimientos se tocan son dos obras, no un pueblo entero.
  Set<int> connected(int id) {
    final first = _nodes[id];
    if (first == null) return {};
    final seen = <int>{id};
    final todo = [first];
    while (todo.isNotEmpty) {
      final n = todo.removeLast();
      for (final k in n.points) {
        for (final m in _at[k] ?? const <_Node>[]) {
          if (seen.contains(m.id) || !_joins(n, m)) continue;
          seen.add(m.id);
          todo.add(m);
        }
      }
    }
    return seen;
  }

  /// Si [a] y [b], que se tocan, son de la misma obra al elegir.
  static bool _joins(_Node a, _Node b) {
    if (!a.fill && !b.fill) return true;
    // Un relleno solo une su columna: la pila de bloques y lo que se
    // apoya justo encima (o lo que lo tapa, visto desde arriba).
    if (a.column == null || a.column != b.column) return false;
    if (a.fill && b.fill) return true;
    final f = a.fill ? a : b, o = a.fill ? b : a;
    return o.bottom == f.top;
  }

  /// Relleno de cimiento: se elige con su columna, no une de costado.
  static bool isFill(String type) =>
      type == Pieces.bloquePiedra ||
      type == Pieces.bloqueTierra ||
      type == Pieces.cimientoPiedra;

  void _index(_Node n) {
    _nodes[n.id] = n;
    for (final k in n.points) {
      (_at[k] ??= []).add(n);
    }
  }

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
  static const _heavy = heavy;

  /// Los materiales pesados (voladizo 1).
  static const heavy = {'piedra', 'sillar', 'ladrillo', 'adobe'};

  /// Las vigas: cuelgan bajo su pie y un piso encima sube sin perder.
  static bool beam(String id) =>
      id == Pieces.vigaMadera || id == Pieces.vigaTroncos;

  /// Los cimientos se hunden en el terreno hasta 2 niveles (§2.1).
  static bool sinks(PieceDef d) =>
      d.id == Pieces.pilarPiedra ||
      d.id == Pieces.piloteTronco ||
      d.id == Pieces.zocaloPiedra ||
      d.id == Pieces.cimientoPiedra;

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

  /// Pone [p] y sube el apoyo solo donde mejora (incremental: lo que se
  /// agrega nunca baja el apoyo de nadie).
  void add(PieceRecord p) {
    if (_nodes.containsKey(p.id)) return;
    final n = _Node.of(p, groundAt);
    if (n == null) return;
    final s = candidate(p);
    _index(n);
    stability[n.id] = s;
    if (s > eps) _relax([n], stability);
  }

  /// Quita [id] y recalcula solo lo que se apoyaba en ella (§4: < 2 ms
  /// por cambio en una obra de 2 000 piezas).
  void remove(int id) {
    final n = _nodes[id];
    if (n == null) return;
    final after = _afterRemoving(n);
    for (final k in n.points) {
      _at[k]!.remove(n);
      if (_at[k]!.isEmpty) _at.remove(k);
    }
    _nodes.remove(id);
    stability.remove(id);
    stability.addAll(after);
  }

  /// Las piezas que se quedarían sin apoyo si se quita [id].
  List<int> orphansWithout(int id) {
    final n = _nodes[id];
    if (n == null) return const [];
    return [
      for (final e in _afterRemoving(n).entries)
        if (e.value <= eps && (stability[e.key] ?? 0) > eps) e.key,
    ]..sort();
  }

  /// El apoyo nuevo de las piezas que dependían de [gone], sin tocar el
  /// estado. Las «sospechosas» son las que tomaban su apoyo justo de
  /// [gone] (o de otra sospechosa); se vuelven a llenar desde sus vecinas
  /// que no dependían de ella. Lo demás no cambia.
  Map<int, double> _afterRemoving(_Node gone) {
    final suspect = <int, _Node>{};
    final queue = <_Node>[gone];
    for (var head = 0; head < queue.length; head++) {
      final a = queue[head];
      final sa = stability[a.id] ?? 0;
      if (sa <= eps) continue;
      for (final k in a.points) {
        for (final b in _at[k] ?? const <_Node>[]) {
          if (b.id == gone.id || b.grounded || suspect.containsKey(b.id)) {
            continue;
          }
          final sb = stability[b.id] ?? 0;
          if (sb > eps && (sa - _loss(a, b, k) - sb).abs() < 1e-9) {
            suspect[b.id] = b;
            queue.add(b);
          }
        }
      }
    }
    final out = <int, double>{for (final id in suspect.keys) id: 0.0};
    if (suspect.isEmpty) return out;
    // Lo que les llega de afuera (de piezas que no dependían de [gone]).
    final seeds = <_Node>[];
    for (final b in suspect.values) {
      var best = 0.0;
      for (final k in b.points) {
        for (final a in _at[k] ?? const <_Node>[]) {
          if (a.id == gone.id || suspect.containsKey(a.id)) continue;
          final s = (stability[a.id] ?? 0) - _loss(a, b, k);
          if (s > best) best = s;
        }
      }
      if (best > eps) {
        out[b.id] = best;
        seeds.add(b);
      }
    }
    _relax(seeds, out, only: suspect);
    return out;
  }

  /// Sube el apoyo desde [queue] mientras mejore (las pérdidas son
  /// positivas: termina). Con [only], solo dentro de esas piezas.
  void _relax(List<_Node> queue, Map<int, double> out,
      {Map<int, _Node>? only}) {
    for (var head = 0; head < queue.length; head++) {
      final a = queue[head];
      final sa = out[a.id] ?? stability[a.id] ?? 0;
      for (final k in a.points) {
        for (final b in _at[k] ?? const <_Node>[]) {
          if (b.id == a.id) continue;
          if (only != null && !only.containsKey(b.id)) continue;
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
        (a.beam && b.flat && !b.beam && y == b.bottom) ||
        // Un poste que cuelga de lo que tiene encima (bajar por un
        // acantilado, tramo a tramo).
        (b.post && y == b.top);
    return up ? upLoss : 1 / b.reach;
  }
}

/// Una pieza de grilla vista por el apoyo.
class _Node {
  _Node(this.id, this.bottom, this.top, this.flat, this.reach, this.points,
      this.grounded, {this.beam = false, this.fill = false, this.post = false, this.column});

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

  /// Poste o pilar: se cuelga de su tope sin perder como de costado.
  final bool post;

  /// Bloque de relleno ([BuildSupport.isFill]).
  final bool fill;

  /// La celda de una pieza de celda recta (no diagonal), o null.
  final int? column;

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
    // La loma de pasto sube un nivel entero (su malla llega al tope de la
    // pared) y sostiene la tierra del domo encima. Los demás techos son
    // planos (se pasa de costado) y se dibujan sobre el tope de su nivel
    // (el faldón arranca en el tope de la pared de su celda): su pie va
    // un nivel arriba.
    final loma = d.id == Pieces.loma || d.id == Pieces.lomaEsquina;
    final roof = !loma && d.snap == Snap.cell && d.layer == CellLayer.roof;
    final bottom = 2 * lvl + (roof ? 2 : 0);
    // El hastial es una pared con un triángulo encima: su tope (el de la
    // pared) es el de un nivel.
    final rise = loma
        ? 2
        : (d.modelHeight / BaseRules.modelLevel * 2).round().clamp(0, 2);
    final flat = rise == 0 || roof;
    final top = flat ? bottom : bottom + rise;
    final corners = <(int, int)>[];
    switch (kind) {
      case 'c' when d.layer == CellLayer.diagonal:
        // De esquina a esquina: la que sube en x y z, o la otra.
        final rising = math.cos(p.yaw) * math.sin(p.yaw) > 0;
        corners.addAll(rising
            ? [(i, j), (i + 1, j + 1)]
            : [(i + 1, j), (i, j + 1)]);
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
      if (!flat)
        for (final (a, b) in corners) key(a, b, top),
    ];
    // Toca el terreno en alguna esquina o en el centro.
    // Un poste o un cimiento, hasta donde baja de verdad.
    final reach = !BuildSupport.sinks(d)
        ? BuildSupport.groundGap
        : BuildSupport.groundGap +
            (p.mask > 0 && PillarDepth.applies(d.id)
                ? math.min(PillarDepth.depthOf(p.mask), 2 * BaseRules.wallHeight)
                : 2 * BaseRules.wallHeight);
    // El pie que se dibuja: el de un techo, un nivel arriba.
    final foot = p.h + (roof ? BaseRules.wallHeight : 0);
    var grounded = foot - groundAt(p.x, p.z) < reach;
    for (final (a, b) in corners) {
      if (grounded) break;
      grounded = foot - groundAt(a * _c, b * _c) < reach;
    }
    final square = kind == 'c' && d.layer != CellLayer.diagonal;
    return _Node(p.id, bottom, top, flat, BuildSupport.cantilever(d), points,
        grounded,
        beam: BuildSupport.beam(d.id),
        fill: BuildSupport.isFill(d.id),
        post: kind == 'v' && !flat,
        column: square ? key(i, j, 0) : null);
  }
}
