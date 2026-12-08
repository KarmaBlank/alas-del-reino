import 'dart:math' as math;

/// La retícula del parche fino del terreno (`picar.md` §2, §5): los
/// vértices de los parches más finos caen cada [uvStep] en (u, v) de cada
/// cara, y cada celda se parte en dos triángulos por la diagonal
/// (1, 0)–(0, 1) (como `buildTerrainPatch`). La superficie natural del
/// picado es la interpolación en esos triángulos: así lo re-mallado calza
/// con lo que se ve. Dart puro.
class DigLattice {
  /// [maxLevel] y [patchResolution] de `PlanetConfig`: el parche más fino
  /// tiene `2^maxLevel · patchResolution` celdas por lado de cara.
  DigLattice({required int maxLevel, required int patchResolution})
      : steps = (1 << maxLevel) * patchResolution;

  /// Celdas por lado de cara.
  final int steps;

  double get uvStep => 2 / steps;

  /// La coordenada u del vértice [a].
  double uOf(int a) => -1 + a * uvStep;

  /// La celda que contiene [u] y la fracción adentro (0..1).
  (int, double) locate(double u) {
    final x = (u + 1) / uvStep;
    final a = math.min(steps - 1, math.max(0, x.floor()));
    return (a, x - a);
  }

  /// El valor en (s, t) de la celda con esquinas [h00] (0,0), [h10] (1,0),
  /// [h01] (0,1) y [h11] (1,1), en sus dos triángulos.
  static double interp(
      double h00, double h10, double h01, double h11, double s, double t) {
    if (s + t <= 1) return h00 + s * (h10 - h00) + t * (h01 - h00);
    return h11 + (1 - s) * (h01 - h11) + (1 - t) * (h10 - h11);
  }

  /// Pesos de las cuatro esquinas (00, 10, 01, 11) en (s, t): los de
  /// [interp] (para mezclar colores).
  static (double, double, double, double) weights(double s, double t) {
    if (s + t <= 1) return (1 - s - t, s, t, 0);
    return (0, 1 - t, 1 - s, s + t - 1);
  }
}
