import 'dart:math' as math;

/// La franja de voxels del corte (`primera_persona.md` §5.3): un anillo de
/// cubitos en el tronco a la altura del tajo, [around] alrededor × [rows]
/// de alto × [layers] de hondo. Con cada golpe faltan más, siempre desde
/// el lado golpeado y de afuera hacia adentro; al último queda la bisagra
/// del lado opuesto. Determinista por id del árbol. Dart puro.
abstract final class NotchVoxels {
  static const around = 12, rows = 3, layers = 2;
  static const count = around * rows * layers;

  static int index(int a, int row, int layer) =>
      (layer * rows + row) * around + a;
  static int aroundOf(int i) => i % around;
  static int rowOf(int i) => (i ~/ around) % rows;

  /// 0 la capa de afuera (corteza), 1 la de adentro (madera).
  static int layerOf(int i) => i ~/ (around * rows);

  /// Ángulo del cubito alrededor del tronco (rad), como `angleAround`.
  static double angleOf(int i) => aroundOf(i) * 2 * math.pi / around;

  /// Qué tan tarde se va el cubito [i] con el corte del lado [side]: 0
  /// el primero; la bisagra (lado opuesto, adentro) pasa de 1.
  static double order(int i, double side, int seed) {
    var d = (angleOf(i) - side).abs() % (2 * math.pi);
    if (d > math.pi) d = 2 * math.pi - d;
    final row = (rowOf(i) - 1).abs();
    return d / math.pi + 0.3 * layerOf(i) + 0.08 * row + 0.1 * _jitter(seed, i);
  }

  /// Falta el cubito [i] con hondura [depth] (0..1) desde [side].
  static bool missing(int i, double depth, double side, int seed) =>
      depth > 0 && order(i, side, seed) < depth;

  static int missingCount(double depth, double side, int seed) {
    var n = 0;
    for (var i = 0; i < count; i++) {
      if (missing(i, depth, side, seed)) n++;
    }
    return n;
  }

  /// Ruido 0..1 por árbol y cubito (el mismo en todas las PCs).
  static double _jitter(int seed, int i) {
    var h = (seed * 0x9E3779B1 + i * 0x85EBCA77) & 0xffffffff;
    h ^= h >> 15;
    h = (h * 0x2C1B3C6D) & 0xffffffff;
    h ^= h >> 12;
    return (h & 0xffff) / 0xffff;
  }
}
