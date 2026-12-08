/// 1.ª o 3.ª persona al subir y bajar de una montura
/// (`primera_persona.md` §3): al montar cualquier montura (el ave, una
/// criatura de tierra o de agua) se pasa a 3.ª; montado, la rueda puede
/// entrar a 1.ª a mano; al bajar se vuelve a lo que tenías a pie.
///
/// Dart puro: solo mira los cambios de «montado».
class RideCameraMode {
  bool _riding = false;

  /// Lo que se había elegido a pie (1.ª persona por defecto).
  bool footFirstPerson = true;

  bool get riding => _riding;

  /// Cada cuadro, con [riding] (montado o subiendo a cualquier montura) y
  /// la [firstPerson] actual de la cámara. Devuelve la 1.ª persona que hay
  /// que poner, o null si no cambia nada (lo que elija la rueda manda).
  bool? update({required bool riding, required bool firstPerson}) {
    if (riding == _riding) return null;
    _riding = riding;
    if (riding) {
      footFirstPerson = firstPerson;
      return false;
    }
    return footFirstPerson;
  }
}
