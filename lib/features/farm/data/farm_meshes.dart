import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../building/data/piece_meshes.dart';
import '../../building/domain/base_grid.dart';
import '../../scenery/data/mesh_arrays.dart';

/// Mallas de la granja (`granja.md` §11), en el marco de su celda o de su
/// objeto: x a lo largo, y arriba, z de frente; el origen en el suelo.
/// Facetadas, con las marcas de `scenery.fmat` como las piezas.
abstract final class FarmMeshes {
  static const _c = BaseRules.cell;

  static final _soil = Vector3(0.36, 0.24, 0.15);
  static final _soilDark = Vector3(0.27, 0.17, 0.1);
  static final _wood = Vector3(0.62, 0.44, 0.27);
  static final _woodDark = Vector3(0.42, 0.28, 0.17);
  static final _straw = Vector3(0.86, 0.72, 0.4);

  /// Alto de la cara de arriba del cantero (sobre el suelo): las plantas
  /// nacen ahí.
  static const soilTop = 0.04;

  /// Tierra arada: un cantero apenas alzado ([soilTop]) con tres surcos a
  /// lo largo de x, que baja 0,12 u bajo tierra para que no se vean huecos
  /// en pendientes suaves. Alzado para que el terreno facetado (que puede
  /// pasar unos centímetros sobre el suelo medido) no lo tape.
  static MeshArrays soil() {
    final b = MeshBuilder();
    const h = _c / 2 - 0.01, y0 = soilTop;
    PieceMeshes.box(b, Vector3(-h, -0.12, -h), Vector3(h, y0, h), _soilDark,
        SurfaceMark.stone);
    // Tres lomos (surcos) con las caras de arriba inclinadas.
    for (var k = 0; k < 3; k++) {
      final z = -h + (k + 0.5) * (2 * h / 3);
      const w = 0.045, top = y0 + 0.024;
      final c = _soil * (0.94 + 0.04 * k);
      final p = [
        Vector3(-h + 0.01, y0 - 0.002, z - w),
        Vector3(h - 0.01, y0 - 0.002, z - w),
        Vector3(h - 0.01, top, z - w * 0.25),
        Vector3(-h + 0.01, top, z - w * 0.25),
        Vector3(-h + 0.01, top, z + w * 0.25),
        Vector3(h - 0.01, top, z + w * 0.25),
        Vector3(h - 0.01, y0 - 0.002, z + w),
        Vector3(-h + 0.01, y0 - 0.002, z + w),
      ];
      _quad(b, [p[0], p[1], p[2], p[3]], c, Vector3(0, 1, -1));
      _quad(b, [p[3], p[2], p[5], p[4]], c * 1.05, Vector3(0, 1, 0));
      _quad(b, [p[4], p[5], p[6], p[7]], c * 0.97, Vector3(0, 1, 1));
      // Puntas.
      _quad(b, [p[7], p[0], p[3], p[4]], c * 0.9, Vector3(-1, 0, 0));
      _quad(b, [p[1], p[6], p[5], p[2]], c * 0.9, Vector3(1, 0, 0));
    }
    // Terrones sueltos.
    final r = math.Random(17);
    for (var k = 0; k < 5; k++) {
      final x = (r.nextDouble() - 0.5) * 2 * (h - 0.03);
      final z = (r.nextDouble() - 0.5) * 2 * (h - 0.03);
      const s = 0.012;
      PieceMeshes.box(b, Vector3(x - s, y0 - 0.004, z - s),
          Vector3(x + s, y0 + 0.016, z + s),
          _soil * 0.9, SurfaceMark.stone);
    }
    return b.build();
  }

  /// Jaula trampa (`granja.md` §5.4): base de tablas, barrotes de palo y
  /// una puerta levadiza arriba. 0,3 × 0,22 × 0,2 u.
  static MeshArrays cage() {
    final b = MeshBuilder();
    const hx = 0.15, hz = 0.11, top = 0.2, bar = 0.008;
    PieceMeshes.box(b, Vector3(-hx, 0, -hz), Vector3(hx, 0.02, hz), _woodDark,
        SurfaceMark.bark);
    PieceMeshes.box(b, Vector3(-hx, top - 0.015, -hz),
        Vector3(hx, top, hz), _wood, SurfaceMark.bark);
    for (var k = 0; k <= 6; k++) {
      final x = -hx + k * (2 * hx / 6);
      for (final z in [-hz, hz]) {
        PieceMeshes.box(b, Vector3(x - bar, 0.02, z - bar),
            Vector3(x + bar, top - 0.015, z + bar), _wood, SurfaceMark.bark);
      }
    }
    for (var k = 1; k < 4; k++) {
      final z = -hz + k * (2 * hz / 4);
      PieceMeshes.box(b, Vector3(-hx - bar, 0.02, z - bar),
          Vector3(-hx + bar, top - 0.015, z + bar), _wood, SurfaceMark.bark);
    }
    // Puerta levadiza (al frente, +x) y un poco de paja de cebo.
    PieceMeshes.box(b, Vector3(hx - 0.01, 0.02, -hz + 0.01),
        Vector3(hx + 0.01, top - 0.02, hz - 0.01), _woodDark,
        SurfaceMark.bark);
    PieceMeshes.box(b, Vector3(-0.05, 0.02, -0.04), Vector3(0.03, 0.035, 0.05),
        _straw, SurfaceMark.bark);
    return b.build();
  }

  /// Una cara plana de 4 esquinas, vista desde [out] (el lado de afuera):
  /// antihoraria como las cajas de `PieceMeshes.box`.
  static void _quad(MeshBuilder b, List<Vector3> q, Vector3 color,
      Vector3 out) {
    var n = (q[1] - q[0]).cross(q[2] - q[0]);
    if (n.dot(out) < 0) {
      q = q.reversed.toList();
      n = -n;
    }
    n.normalize();
    final ids = [for (final p in q) b.vertex(p, n, color, SurfaceMark.stone)];
    b
      ..triangle(ids[0], ids[1], ids[2])
      ..triangle(ids[0], ids[2], ids[3]);
  }
}
