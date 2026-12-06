import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Una celda de la superficie del planeta (`pesca_y_cocina.md` §3.2):
/// cara del cubo y casilla (i, j). Unas 16 u de lado. Sirve para la fauna
/// y los cardúmenes: lo que nace en una celda sale igual en cualquier
/// máquina.
class SurfaceCell {
  const SurfaceCell(this.face, this.i, this.j);
  final int face, i, j;

  @override
  bool operator ==(Object other) =>
      other is SurfaceCell && other.face == face && other.i == i && other.j == j;

  @override
  int get hashCode => Object.hash(face, i, j);

  @override
  String toString() => 'SurfaceCell($face, $i, $j)';
}

/// La grilla de celdas para un planeta de radio [radius].
class SurfaceGrid {
  SurfaceGrid(this.radius, {this.cellSize = 16})
      : perFace = math.max(1, (math.pi / 2 * radius / cellSize).ceil());

  final double radius, cellSize;

  /// Casillas por lado de cada cara.
  final int perFace;

  /// La celda de la dirección [d] (no hace falta que sea unitaria).
  SurfaceCell cellOf(Vector3 d) {
    final (face, u, v) = _faceUv(d);
    return SurfaceCell(face, _index(u), _index(v));
  }

  int _index(double t) =>
      ((t + 1) / 2 * perFace).floor().clamp(0, perFace - 1);

  /// Dirección unitaria del punto (fu, fv) ∈ [0, 1]² dentro de [c]
  /// (0,5 y 0,5 es el centro).
  Vector3 direction(SurfaceCell c, double fu, double fv, [Vector3? out]) {
    final u = (c.i + fu) / perFace * 2 - 1;
    final v = (c.j + fv) / perFace * 2 - 1;
    final o = out ?? Vector3.zero();
    switch (c.face) {
      case 0:
        o.setValues(1, u, v);
      case 1:
        o.setValues(-1, u, v);
      case 2:
        o.setValues(u, 1, v);
      case 3:
        o.setValues(u, -1, v);
      case 4:
        o.setValues(u, v, 1);
      default:
        o.setValues(u, v, -1);
    }
    return o..normalize();
  }

  /// Las celdas cuyo centro está a ≤ [range] u de [p] (sobre la
  /// superficie). Solo en la cara de [p]: en las aristas del cubo puede
  /// faltar una franja, sin importancia para la fauna.
  List<SurfaceCell> cellsNear(Vector3 p, double range) {
    final c = cellOf(p);
    final k = (range / cellSize).ceil() + 1;
    final out = <SurfaceCell>[];
    final at = p.normalized() * radius;
    final tmp = Vector3.zero();
    final lim = (range + cellSize) * (range + cellSize);
    for (var di = -k; di <= k; di++) {
      for (var dj = -k; dj <= k; dj++) {
        final i = c.i + di, j = c.j + dj;
        if (i < 0 || j < 0 || i >= perFace || j >= perFace) continue;
        final cell = SurfaceCell(c.face, i, j);
        direction(cell, 0.5, 0.5, tmp);
        tmp.scale(radius);
        if (tmp.distanceToSquared(at) <= lim) out.add(cell);
      }
    }
    return out;
  }

  static (int, double, double) _faceUv(Vector3 d) {
    final ax = d.x.abs(), ay = d.y.abs(), az = d.z.abs();
    if (ax >= ay && ax >= az) {
      return (d.x >= 0 ? 0 : 1, d.y / ax, d.z / ax);
    }
    if (ay >= az) return (d.y >= 0 ? 2 : 3, d.x / ay, d.z / ay);
    return (d.z >= 0 ? 4 : 5, d.x / az, d.y / az);
  }
}
