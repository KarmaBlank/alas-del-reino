import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'village_mesh_builder.dart';

/// El aldeano de una pieza (`aldeas_y_liga.md` §10), en su marco propio:
/// +Y arriba, +Z al frente, pies en y = 0, ~0,21 u de alto. Dos mallas
/// para dos `InstancedMesh`: el cuerpo (blanco, se tiñe con el color de
/// cada instancia: la ropa) y la cabeza con el sombrero (sus colores).
class PersonMesh {
  static const height = 0.21;

  static (VillageMesh body, VillageMesh head) build() {
    final body = _Faceted(), head = _Faceted();
    const cloth = [1.0, 1.0, 1.0];
    const boots = [0.35, 0.3, 0.28];
    // Piernas.
    for (final x in [-0.016, 0.016]) {
      body.prism(Vector3(x, 0, 0), 0.012, 0.012, 0.0, 0.07, 5, boots);
    }
    // Túnica: más ancha abajo.
    body.frustum(Vector3(0, 0, 0), 0.042, 0.03, 0.06, 0.14, 7, cloth);
    // Brazos.
    for (final x in [-0.04, 0.04]) {
      body.prism(Vector3(x, 0, 0.004), 0.009, 0.009, 0.085, 0.135, 4, cloth);
    }
    // Cabeza y sombrero (o pelo).
    const skin = [0.86, 0.66, 0.5];
    const hat = [0.3, 0.22, 0.16];
    head.frustum(Vector3(0, 0, 0), 0.022, 0.026, 0.14, 0.165, 7, skin);
    head.frustum(Vector3(0, 0, 0), 0.026, 0.018, 0.165, 0.185, 7, skin);
    head.frustum(Vector3(0, 0, 0), 0.044, 0.02, 0.18, 0.2, 8, hat);
    head.frustum(Vector3(0, 0, 0), 0.02, 0.004, 0.2, 0.215, 8, hat);
    // Ojos (dos puntitos al frente).
    for (final x in [-0.009, 0.009]) {
      head.prism(Vector3(x, 0, 0.024), 0.003, 0.002, 0.162, 0.168, 4,
          const [0.08, 0.06, 0.05]);
    }
    return (body.finish(), head.finish());
  }

  /// El hacha en la mano (`progresion_y_automatizacion.md` §4.1): el mango
  /// (sus colores) y la cabeza (blanca: se tiñe con el tier). Marco de la
  /// mano: el puño en el origen, el mango hacia +Y y el filo hacia +Z.
  static (VillageMesh handle, VillageMesh head) axe() {
    final handle = _Faceted(), head = _Faceted();
    handle.prism(Vector3(0, 0, 0), 0.004, 0.004, -0.012, 0.075, 5,
        const [0.42, 0.27, 0.14]);
    // La cabeza: una cuña chata hacia el frente.
    head.prism(Vector3(0, 0, 0.01), 0.006, 0.018, 0.054, 0.082, 4,
        const [1.0, 1.0, 1.0]);
    head.frustum(Vector3(0, 0, 0.026), 0.007, 0.007, 0.05, 0.086, 4,
        const [0.92, 0.92, 0.92]);
    return (handle.finish(), head.finish());
  }
}

class _Faceted {
  final _pos = <double>[], _nor = <double>[], _col = <double>[];
  final _uv = <double>[];
  final _idx = <int>[];

  void _face(List<Vector3> pts, Vector3 outward, List<double> c) {
    final n = (pts[1] - pts[0]).cross(pts[2] - pts[0]);
    if (n.length2 < 1e-16) return;
    n.normalize();
    var order = pts;
    if (n.dot(outward) < 0) {
      order = pts.reversed.toList();
      n.negate();
    }
    final first = _pos.length ~/ 3;
    for (final p in order) {
      _pos.addAll([p.x, p.y, p.z]);
      _nor.addAll([n.x, n.y, n.z]);
      _col.addAll([c[0], c[1], c[2], 1]);
      _uv.addAll([0, 0]);
    }
    for (var k = 1; k < order.length - 1; k++) {
      _idx.addAll([first, first + k, first + k + 1]);
    }
  }

  /// Tronco de cono de [sides] lados, con tapa arriba.
  void frustum(Vector3 c, double r0, double r1, double y0, double y1,
      int sides, List<double> col) {
    for (var k = 0; k < sides; k++) {
      final a0 = k / sides * math.pi * 2, a1 = (k + 1) / sides * math.pi * 2;
      Vector3 p(double r, double a, double y) =>
          Vector3(c.x + math.sin(a) * r, y, c.z + math.cos(a) * r);
      final mid = (a0 + a1) / 2;
      _face([p(r0, a0, y0), p(r0, a1, y0), p(r1, a1, y1), p(r1, a0, y1)],
          Vector3(math.sin(mid), 0.2, math.cos(mid)), col);
      _face([p(r1, a0, y1), p(r1, a1, y1), Vector3(c.x, y1, c.z)],
          Vector3(0, 1, 0), col);
    }
  }

  /// Prisma recto de [sides] lados (piernas, brazos).
  void prism(Vector3 c, double rx, double rz, double y0, double y1, int sides,
      List<double> col) {
    for (var k = 0; k < sides; k++) {
      final a0 = k / sides * math.pi * 2, a1 = (k + 1) / sides * math.pi * 2;
      Vector3 p(double a, double y) =>
          Vector3(c.x + math.sin(a) * rx, y, c.z + math.cos(a) * rz);
      final mid = (a0 + a1) / 2;
      _face([p(a0, y0), p(a1, y0), p(a1, y1), p(a0, y1)],
          Vector3(math.sin(mid), 0, math.cos(mid)), col);
    }
  }

  VillageMesh finish() => VillageMesh(
    positions: Float32List.fromList(_pos),
    normals: Float32List.fromList(_nor),
    colors: Float32List.fromList(_col),
    uvs: Float32List.fromList(_uv),
    indices: Uint32List.fromList(_idx),
  );
}
