/// Las vistas que alterna F3 (`primera_persona.md` §3.2), en orden:
/// 1.ª persona → 3.ª detrás → 3.ª de frente → 1.ª. Dart puro.
enum CameraView {
  first,
  behind,
  front;

  /// La que sigue al apretar F3.
  CameraView get next => values[(index + 1) % values.length];

  bool get firstPerson => this == first;

  /// La cámara delante del viajero, mirándole la cara.
  bool get facing => this == front;

  /// La vista de ahora, de lo que tiene la cámara.
  static CameraView of({required bool firstPerson, required bool facing}) =>
      firstPerson
          ? first
          : facing
          ? front
          : behind;
}
