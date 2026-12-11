import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../domain/cavern_decor.dart';

/// Una malla suelta (arreglos planos, sin motor): colores de a 4.
class CavernMesh {
  CavernMesh(
    this.origin,
    this.positions,
    this.normals,
    this.colors,
    this.uvs,
    this.indices,
  );

  /// Lo demás va relativo a este punto (para encogerla al borrarse).
  final Vector3 origin;
  final Float32List positions, normals, colors, uvs;
  final Uint32List indices;
}

/// Las mallas de la poza y la cascada de una caverna (`picar.md` §15.3).
abstract final class CavernMeshes {
  /// La cascada de la caverna es corta: las bandas de `waterfall.fmat`
  /// (pensadas para cascadas de decenas de u) corren así a buen ritmo.
  static const fallUvScale = 9.0;

  /// La poza: un disco de 24 lados, tapa de `liquid.fmat` (color de
  /// vértice gris = sin corriente; alfa 1 = tapa).
  static CavernMesh pool(CavernDecor d) {
    final p = d.pool!;
    final up = p.center.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    const sides = 24;
    final pos = <double>[0, 0, 0], nor = <double>[up.x, up.y, up.z];
    for (var i = 0; i < sides; i++) {
      final a = i * 2 * math.pi / sides;
      final v = (e1 * math.cos(a) + e2 * math.sin(a)) * p.radius;
      pos.addAll([v.x, v.y, v.z]);
      nor.addAll([up.x, up.y, up.z]);
    }
    final idx = <int>[];
    for (var i = 0; i < sides; i++) {
      idx.addAll([0, 1 + i, 1 + (i + 1) % sides]);
    }
    final n = sides + 1;
    return CavernMesh(
      p.center,
      Float32List.fromList(pos),
      Float32List.fromList(nor),
      Float32List.fromList([
        for (var i = 0; i < n; i++) ...[0.5, 0.5, 0.5, 1],
      ]),
      Float32List(n * 2),
      Uint32List.fromList(idx),
    );
  }

  /// La cascada: una cinta de 3 columnas por la pared y, al pie, dos
  /// tarjetas cruzadas de niebla (color.g = 1, como `waterfall.fmat`).
  static CavernMesh fall(CavernDecor d) {
    final pts = d.fall;
    final foot = pts.last;
    final up = foot.normalized();
    final hall = d.hall.center;
    final pos = <double>[], nor = <double>[], col = <double>[], uv = <double>[];
    final idx = <int>[];
    var count = 0;
    void vertex(Vector3 p, Vector3 n, double g, double b, double u, double v) {
      final q = p - foot;
      pos.addAll([q.x, q.y, q.z]);
      nor.addAll([n.x, n.y, n.z]);
      col.addAll([1, g, b, 1]);
      uv.addAll([u, v]);
      count++;
    }

    var along = 0.0;
    final rows = <int>[];
    for (var i = 0; i < pts.length; i++) {
      final c = pts[i];
      if (i > 0) along += (c - pts[i - 1]).length;
      // Hacia el centro de la sala (la cara que se ve).
      final inward = (hall - c)..sub(up * (hall - c).dot(up));
      if (inward.length2 < 1e-8) inward.setFrom(CavernDecor.axes(up).$1);
      inward.normalize();
      final side = inward.cross(up)..normalize();
      final f = i / (pts.length - 1);
      final half = d.fallWidth * 0.5 * (0.85 + 0.3 * f);
      rows.add(count);
      for (var k = 0; k < 3; k++) {
        final across = k / 2;
        final bulge = k == 1 ? 0.06 : 0.0;
        vertex(
          c + side * ((across - 0.5) * 2 * half) + inward * bulge,
          inward,
          0,
          0,
          across,
          along * fallUvScale,
        );
      }
    }
    for (var i = 0; i < rows.length - 1; i++) {
      for (var k = 0; k < 2; k++) {
        final a = rows[i] + k, b = rows[i] + k + 1;
        final c = rows[i + 1] + k + 1, e = rows[i + 1] + k;
        idx.addAll([a, b, c, a, c, e]);
      }
    }
    // Niebla al pie.
    final size = d.fallWidth * 1.4;
    final center = foot + up * (size * 0.3);
    final (t1, _) = CavernDecor.axes(up);
    for (var k = 0; k < 2; k++) {
      final s = Quaternion.axisAngle(up, k * math.pi / 2).rotated(t1);
      final first = count;
      for (final (u, v) in const [
        (0.0, 0.0),
        (1.0, 0.0),
        (1.0, 1.0),
        (0.0, 1.0),
      ]) {
        vertex(
          center + s * ((u - 0.5) * 2 * size) + up * ((v - 0.5) * size),
          up,
          1,
          k / 2,
          u,
          v,
        );
      }
      idx.addAll([first, first + 1, first + 2, first, first + 2, first + 3]);
    }
    return CavernMesh(
      foot,
      Float32List.fromList(pos),
      Float32List.fromList(nor),
      Float32List.fromList(col),
      Float32List.fromList(uv),
      Uint32List.fromList(idx),
    );
  }
}
