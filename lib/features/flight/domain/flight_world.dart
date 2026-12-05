import 'package:vector_math/vector_math.dart';

/// Lo que el vuelo necesita saber del mundo. La física no conoce el ruido
/// ni las mallas: solo hace estas preguntas.
abstract interface class FlightWorld {
  /// Radio del nivel del mar.
  double get seaRadius;

  /// Distancia del centro a lo primero sólido (suelo, o agua si el suelo
  /// queda bajo el mar) en la dirección unitaria dada.
  double surfaceRadius(Vector3 unitDirection);

  /// Distancia del centro al suelo de verdad, aunque esté bajo el agua
  /// (el fondo del mar). En tierra firme es igual a [surfaceRadius].
  double floorRadius(Vector3 unitDirection);

  /// Si en esa dirección la superficie es agua.
  bool isWater(Vector3 unitDirection);

  /// Velocidad vertical extra (hacia arriba) que da el aire en [position]:
  /// corrientes ascendentes. 0 en aire quieto.
  double updraft(Vector3 position);

  /// Cuánto hay que mover una esfera de radio [radius] en [position] para
  /// sacarla de rocas, troncos y copas (null si no toca nada).
  Vector3? obstaclePush(Vector3 position, double radius);
}
