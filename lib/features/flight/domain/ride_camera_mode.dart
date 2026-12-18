/// 1.ª o 3.ª persona al subir y bajar de una montura
/// (`primera_persona.md` §3, §3.3): al montar cualquier montura (el ave,
/// una criatura de tierra o de agua) se pasa a 3.ª; montado, F3 alterna
/// las vistas (§3.2); **a pie siempre 1.ª** y F3 no hace nada (dueño,
/// obra-v3: «si no vas en montura, no se puede pasar a tercera»).
///
/// Dart puro: solo mira los cambios de «montado».
class RideCameraMode {
  bool _riding = false;

  /// La vista a pie al bajar: siempre 1.ª (§3.3). Solo el tráiler la
  /// cambia, para sus tomas.
  bool footFirstPerson = true;

  bool get riding => _riding;

  /// Si F3 cambia la vista: solo montado (§3.3).
  bool get canCycle => _riding;

  /// Cada cuadro, con [riding] (montado o subiendo a cualquier montura) y
  /// la [firstPerson] actual de la cámara. Devuelve la 1.ª persona que hay
  /// que poner, o null si no cambia nada (lo que elija F3 manda).
  bool? update({required bool riding, required bool firstPerson}) {
    if (riding == _riding) return null;
    _riding = riding;
    if (riding) return false;
    return footFirstPerson;
  }
}
