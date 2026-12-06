import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Una mancha pegada al terreno (`recursos.md` §9.2): el charco de luz de
/// la antorcha y la sombra falsa del viajero. Un disco (o elipse) de
/// anillos cuyos vértices se apoyan uno a uno en el suelo, así nunca queda
/// medio enterrado ni flotando (un disco plano se cortaba de golpe en las
/// lomas). El alfa cae como `(1 − s²)²` hasta 0 en el borde.
///
/// Dart puro: arreglos planos relativos a [center] (para la precisión de
/// float a radio 12 500).
abstract final class GroundDecalMesh {
  /// Caída del alfa a la fracción [s] del radio (1 en el centro, 0 en el
  /// borde, sin escalón).
  static double falloff(double s) {
    final k = 1 - s * s;
    return k <= 0 ? 0 : k * k;
  }

  /// Arma la mancha alrededor de [center] con arriba [up]: eje mayor
  /// [major] (de largo [rMajor]) y menor de largo [rMinor]. [surface]
  /// devuelve el radio del suelo en una dirección unitaria; cada vértice
  /// queda [lift] sobre él.
  static ({List<double> pos, List<double> col, List<int> idx}) build({
    required Vector3 center,
    required Vector3 up,
    required Vector3 major,
    required double rMajor,
    required double rMinor,
    required double Function(Vector3 unitDirection) surface,
    int rings = 5,
    int segments = 18,
    double lift = 0.02,
  }) {
    final u = up.normalized();
    final a = (major - u * major.dot(u));
    if (a.length2 < 1e-12) {
      // Sin eje: cualquiera perpendicular al arriba.
      a.setFrom(u.cross(u.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 0, 1)));
    }
    a.normalize();
    final b = u.cross(a)..normalize();

    final pos = <double>[], col = <double>[];
    final p = Vector3.zero(), dir = Vector3.zero();
    void put(double s, double cs, double sn) {
      p
        ..setFrom(center)
        ..addScaled(a, cs * rMajor * s)
        ..addScaled(b, sn * rMinor * s);
      dir
        ..setFrom(p)
        ..normalize();
      var r = surface(dir);
      if (!r.isFinite) r = p.length;
      p
        ..setFrom(dir)
        ..scale(r + lift)
        ..sub(center);
      pos.addAll([p.x, p.y, p.z]);
      col.addAll([1, 1, 1, falloff(s)]);
    }

    put(0, 0, 0);
    for (var ring = 1; ring <= rings; ring++) {
      final s = ring / rings;
      for (var k = 0; k < segments; k++) {
        final t = k * 2 * math.pi / segments;
        put(s, math.cos(t), math.sin(t));
      }
    }
    final idx = <int>[];
    for (var k = 0; k < segments; k++) {
      final n = (k + 1) % segments;
      idx.addAll([0, 1 + n, 1 + k]);
    }
    for (var ring = 0; ring < rings - 1; ring++) {
      final o = 1 + ring * segments, q = o + segments;
      for (var k = 0; k < segments; k++) {
        final n = (k + 1) % segments;
        idx.addAll([o + k, o + n, q + k, o + n, q + n, q + k]);
      }
    }
    return (pos: pos, col: col, idx: idx);
  }
}
