import 'package:vector_math/vector_math.dart';

/// Un lugar donde la escenografía no pone nada (`tutorial_combate.md`
/// §2): una cápsula sobre el suelo, del punto [a] al [b], de radio
/// [radius] (u). Dart puro; viaja en los trabajos de los isolates.
class SceneryKeepout {
  const SceneryKeepout(this.a, this.b, this.radius);

  final Vector3 a, b;
  final double radius;

  /// Si [p] cae dentro.
  bool covers(Vector3 p) {
    final ab = b - a;
    final l2 = ab.length2;
    final t = l2 < 1e-12 ? 0.0 : ((p - a).dot(ab) / l2).clamp(0.0, 1.0);
    return (a + ab * t).distanceToSquared(p) < radius * radius;
  }

  /// Si [p] cae dentro de alguno de [all].
  static bool any(List<SceneryKeepout> all, Vector3 p) {
    for (final k in all) {
      if (k.covers(p)) return true;
    }
    return false;
  }
}
