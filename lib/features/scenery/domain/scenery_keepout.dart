import 'package:vector_math/vector_math.dart';

/// Un lugar donde la escenografía no pone nada (`tutorial_combate.md`
/// §2): una cápsula sobre el suelo, del punto [a] al [b], de radio
/// [radius] (u). Dart puro; viaja en los trabajos de los isolates.
class SceneryKeepout {
  const SceneryKeepout(this.a, this.b, this.radius);

  final Vector3 a, b;
  final double radius;

  /// Si [p] cae dentro. Sin crear vectores: se llama por cada candidato
  /// de cada parche, contra todos los claros.
  bool covers(Vector3 p) {
    final ax = a.x, ay = a.y, az = a.z;
    final abx = b.x - ax, aby = b.y - ay, abz = b.z - az;
    final px = p.x - ax, py = p.y - ay, pz = p.z - az;
    final l2 = abx * abx + aby * aby + abz * abz;
    var t = l2 < 1e-12 ? 0.0 : (px * abx + py * aby + pz * abz) / l2;
    if (t < 0) t = 0;
    if (t > 1) t = 1;
    final dx = px - abx * t, dy = py - aby * t, dz = pz - abz * t;
    return dx * dx + dy * dy + dz * dz < radius * radius;
  }

  /// Si [p] cae dentro de alguno de [all].
  static bool any(List<SceneryKeepout> all, Vector3 p) {
    for (final k in all) {
      if (k.covers(p)) return true;
    }
    return false;
  }
}

/// Claros que piden otros sistemas para la semilla en curso (los
/// asentamientos, `aldeas_y_liga.md` §14.10): la escenografía los suma a
/// los suyos al armar cada parche.
abstract final class SceneryClearings {
  static final Map<String, List<SceneryKeepout>> _by = {};
  static List<SceneryKeepout> _all = const [];

  /// Reemplaza los claros de [owner] (lista vacía: los quita).
  static void put(String owner, List<SceneryKeepout> keepouts) {
    if (keepouts.isEmpty) {
      _by.remove(owner);
    } else {
      _by[owner] = List.unmodifiable(keepouts);
    }
    _all = List.unmodifiable([for (final l in _by.values) ...l]);
  }

  /// Todos los claros registrados.
  static List<SceneryKeepout> get all => _all;
}
