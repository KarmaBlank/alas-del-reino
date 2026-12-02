/// Coordenadas del "clima" del terreno que leen las curvas. El orden es el
/// índice en el arreglo que recibe [TerrainSpline.at].
abstract final class ClimateAxis {
  static const continentalness = 0;
  static const erosion = 1;
  static const peaksValleys = 2;
  static const count = 3;
}

/// Curva editable que convierte valores de ruido en forma del terreno.
///
/// Es una curva por tramos (Hermite cúbica) sobre un eje del clima; el
/// valor de cada punto puede ser un número o **otra curva** sobre otro eje.
/// Así se escribe, por ejemplo, "tierra adentro, la altura depende de la
/// erosión, y en terreno poco erosionado depende de picos y valles".
sealed class TerrainSpline {
  const TerrainSpline();

  double at(List<double> climate);
}

/// Un valor fijo.
final class ConstSpline extends TerrainSpline {
  const ConstSpline(this.value);
  final double value;

  @override
  double at(List<double> climate) => value;
}

/// Un punto de la curva: en [location] vale [value] con pendiente [slope].
class SplinePoint {
  const SplinePoint(this.location, this.value, [this.slope = 0]);

  /// Atajo para un valor fijo.
  SplinePoint.v(this.location, double value, [this.slope = 0])
    : value = ConstSpline(value);

  final double location;
  final TerrainSpline value;
  final double slope;
}

final class CubicSpline extends TerrainSpline {
  CubicSpline(this.axis, this.points)
    : assert(points.length >= 2),
      assert(_sorted(points));

  /// Qué coordenada del clima recorre (ver [ClimateAxis]).
  final int axis;
  final List<SplinePoint> points;

  static bool _sorted(List<SplinePoint> p) {
    for (var i = 1; i < p.length; i++) {
      if (p[i].location <= p[i - 1].location) return false;
    }
    return true;
  }

  @override
  double at(List<double> climate) {
    final x = climate[axis];
    final first = points.first, last = points.last;
    // Fuera del rango: recta con la pendiente del extremo.
    if (x <= first.location) {
      return first.value.at(climate) + first.slope * (x - first.location);
    }
    if (x >= last.location) {
      return last.value.at(climate) + last.slope * (x - last.location);
    }
    var i = 1;
    while (points[i].location < x) {
      i++;
    }
    final a = points[i - 1], b = points[i];
    final span = b.location - a.location;
    final t = (x - a.location) / span;
    final va = a.value.at(climate), vb = b.value.at(climate);
    // Hermite escrita como recta + corrección: con pendientes 0 queda una
    // "S" suave entre los dos valores (mesetas planas en los puntos).
    final p = a.slope * span - (vb - va);
    final q = -b.slope * span + (vb - va);
    return va + (vb - va) * t + t * (1 - t) * (p + (q - p) * t);
  }
}
