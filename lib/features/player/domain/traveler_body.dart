/// El tamaño dibujado del viajero (`primera_persona.md` §2): el modelo se
/// agranda × [scale] desde los pies; la física (centro a [feetBelowCenter]
/// de los pies, radio, velocidades) no cambia. Lo que sale del tamaño del
/// viajero (ojos, pecho, alcance, golpe) se pregunta aquí. Dart puro.
abstract final class TravelerBody {
  /// Cuánto más grande se dibuja que el modelo original (~0,27 u).
  static const scale = 1.8;

  /// Del centro del cuerpo físico a los pies (`FlightTuning.groundOffset`).
  static const feetBelowCenter = 0.12;

  /// Ojos sobre el centro en el modelo original (`FlightTuning.eyeHeight`).
  static const baseEyeHeight = 0.125;

  /// Cuánto sube la raíz del modelo para que los pies no se hundan. Montado
  /// ([seated] 1) no sube: la pelvis queda en la montura.
  static double rootLift(double seated) =>
      feetBelowCenter * (scale - 1) * (1 - seated.clamp(0.0, 1.0));

  /// Ojos sobre el centro del cuerpo físico (a pie: ~0,32 u; ~0,44 u del
  /// suelo).
  static double eyeAboveCenter({
    double eyeHeight = baseEyeHeight,
    double seated = 0,
  }) =>
      rootLift(seated) + eyeHeight * scale;

  /// El pecho sobre el centro (desde donde se mide el alcance de la E).
  static double get chestAboveCenter => rootLift(0) + 0.08 * scale;

  /// Alcance de la E desde el pecho hasta el borde de lo que tomas
  /// (`recursos.md` §5.1; 0,35 en el modelo original).
  static const reach = 0.55;

  /// Altura del tajo del hacha sobre el suelo: la cintura
  /// (`primera_persona.md` §5.1).
  static const chopHeight = 0.2;

  /// Dónde pega el hacha, relativo al centro: adelante y arriba.
  static const strikeForward = 0.22, strikeUp = 0.08;

  /// Tamaño de lo que se sigue con la cámara de 3.ª persona a pie.
  static const cameraSize = scale;
}
