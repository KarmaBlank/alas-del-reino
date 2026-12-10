import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Proyección azimutal equidistante alrededor de [center]
/// (`mapa_y_marcas.md` §4): las distancias desde el centro son reales.
///
/// El plano tiene x a la derecha (este) e y hacia arriba (norte, o hacia
/// [heading] si se da), en unidades del mundo sobre la superficie de un
/// planeta de radio [radius].
class MapProjection {
  MapProjection(Vector3 center, this.radius, {Vector3? heading})
    : up = center.normalized() {
    north = _northOf(up, heading);
    // Igual que la cámara y el radar: derecha = arriba × adelante.
    east = up.cross(north);
  }

  final Vector3 up;
  final double radius;

  /// «Arriba» del mapa, tangente en [up].
  late final Vector3 north;

  /// Derecha del mapa.
  late final Vector3 east;

  /// El norte del planeta es +Y (§4). Con [heading], arriba es esa
  /// dirección (el minimapa: hacia donde miras).
  static Vector3 _northOf(Vector3 up, Vector3? heading) {
    var n = heading ?? Vector3(0, 1, 0);
    n = n - up * n.dot(up);
    if (n.length2 < 1e-10) {
      // En el polo: cualquier tangente.
      final a = up.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 0, 1);
      n = a - up * a.dot(up);
    }
    return n..normalize();
  }

  /// (x, y) en u de la dirección [d].
  ({double x, double y}) toPlane(Vector3 d) {
    final p = d.normalized();
    final c = p.dot(up).clamp(-1.0, 1.0);
    final ang = math.acos(c);
    final t = p - up * c;
    final tl = t.length;
    if (tl < 1e-12) return (x: 0, y: 0);
    final dist = ang * radius;
    return (x: t.dot(east) / tl * dist, y: t.dot(north) / tl * dist);
  }

  /// La dirección unitaria de (x, y) en u.
  Vector3 toSphere(double x, double y) {
    final dist = math.sqrt(x * x + y * y);
    if (dist < 1e-9) return up.clone();
    final ang = dist / radius;
    final dir = (east * (x / dist)) + (north * (y / dist));
    return (up * math.cos(ang) + dir * math.sin(ang))..normalize();
  }

  /// La rumbo de [v] (tangente) en el plano, en radianes desde arriba,
  /// positivo hacia la derecha.
  double bearingOf(Vector3 v) => math.atan2(v.dot(east), v.dot(north));
}
