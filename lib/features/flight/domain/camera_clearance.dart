import 'package:vector_math/vector_math.dart';

/// La cámara de 3.ª persona no entra en rocas, troncos ni lomas
/// (`primera_persona.md` §3.1): se acerca al viajero hasta lo primero
/// que tapa. Dart puro.
abstract final class CameraClearance {
  /// Muestras a lo largo del brazo de la cámara.
  static const samples = 8;

  /// Cuánto del brazo de [pivot] a [eye] queda libre (0–1): la última
  /// muestra antes de la primera que [blocked] dice tapada, con un
  /// margen de media muestra. 1 si nada tapa.
  static double reach(
    Vector3 pivot,
    Vector3 eye,
    bool Function(Vector3 p) blocked,
  ) {
    final arm = eye - pivot;
    for (var i = 1; i <= samples; i++) {
      final k = i / samples;
      if (blocked(pivot + arm * k)) {
        return ((i - 1.5) / samples).clamp(0.0, 1.0);
      }
    }
    return 1;
  }
}
