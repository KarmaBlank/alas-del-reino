import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../villages/data/village_mesh_builder.dart';

/// La piedra del lomo (`colosales.md` §11.2): un menhir facetado de seis
/// caras, ~3,5 u de alto, un poco torcido, y sus runas aparte (la malla
/// que brilla). Pie en el origen, arriba +y, la cara de las runas hacia +z.
/// Sin motor gráfico.
abstract final class TitanStoneMesh {
  static const height = 3.5, radius = 0.75;

  static ({VillageMesh stone, VillageMesh runes}) build() {
    final stone = _Arrays(), runes = _Arrays();
    const sides = 6;
    final rng = math.Random(11);
    // Anillos: pie, medio y punta (se angosta y se tuerce apenas).
    final rings = <List<Vector3>>[];
    for (final (h, r, twist) in [
      (-0.4, radius * 1.05, 0.0),
      (height * 0.55, radius * 0.88, 0.08),
      (height * 0.92, radius * 0.55, 0.15),
    ]) {
      rings.add([
        for (var k = 0; k < sides; k++)
          Vector3(
            math.cos(k / sides * 2 * math.pi + twist) *
                r *
                (0.9 + rng.nextDouble() * 0.2),
            h,
            math.sin(k / sides * 2 * math.pi + twist) *
                r *
                (0.9 + rng.nextDouble() * 0.2),
          ),
      ]);
    }
    final tip = Vector3(0.05, height, -0.04);
    final grey = Vector3(0.5, 0.5, 0.47), dark = Vector3(0.36, 0.37, 0.35);
    for (var r = 0; r < rings.length - 1; r++) {
      for (var k = 0; k < sides; k++) {
        final a = rings[r][k], b = rings[r][(k + 1) % sides];
        final c = rings[r + 1][(k + 1) % sides], d = rings[r + 1][k];
        final col = (k + r).isEven ? grey : dark * 1.15;
        stone.tri(a, c, b, col);
        stone.tri(a, d, c, col * 0.96);
      }
    }
    for (var k = 0; k < sides; k++) {
      stone.tri(rings.last[k], tip, rings.last[(k + 1) % sides], grey * 1.05);
    }
    // Runas: tres marcas en la cara que mira adelante, apenas afuera.
    final gold = Vector3(1, 1, 1);
    for (var i = 0; i < 3; i++) {
      final y = 0.9 + i * 0.75;
      final z = radius * (0.98 - i * 0.07) + 0.03;
      final w = 0.22 - i * 0.03;
      runes.tri(
        Vector3(-w, y, z),
        Vector3(w, y, z),
        Vector3(0, y + 0.42, z - 0.03),
        gold,
      );
      runes.tri(
        Vector3(-w * 0.4, y - 0.18, z),
        Vector3(w * 0.4, y - 0.18, z),
        Vector3(0, y + 0.05, z),
        gold,
      );
    }
    return (stone: stone.mesh(), runes: runes.mesh());
  }
}

class _Arrays {
  final List<double> p = [], n = [], c = [];

  /// Un triángulo facetado (normal de la cara, hacia afuera de a→b→c
  /// según la mano derecha).
  void tri(Vector3 a, Vector3 b, Vector3 c, Vector3 col) {
    final nor = (b - a).cross(c - a)..normalize();
    for (final v in [a, b, c]) {
      p.addAll([v.x, v.y, v.z]);
      n.addAll([nor.x, nor.y, nor.z]);
      this.c.addAll([col.x, col.y, col.z, 1]);
    }
  }

  VillageMesh mesh() {
    final count = p.length ~/ 3;
    return VillageMesh(
      positions: Float32List.fromList(p),
      normals: Float32List.fromList(n),
      colors: Float32List.fromList(c),
      uvs: Float32List(count * 2),
      indices: Uint32List.fromList([for (var i = 0; i < count; i++) i]),
    );
  }
}
