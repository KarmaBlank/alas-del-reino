/// Lo que el jugador pide en este cuadro, ya normalizado.
/// No sabe de teclados ni pantallas táctiles: eso lo traduce la UI.
class FlightInput {
  const FlightInput({
    this.turn = 0,
    this.pitch = 0,
    this.action = false,
    this.boost = false,
  });

  /// -1 izquierda … +1 derecha.
  final double turn;

  /// En el aire: -1 picar … +1 subir. En el suelo: -1 atrás … +1 adelante.
  final double pitch;

  /// En el suelo: saltar. En el aire: aletear. Cuenta al presionar, no al
  /// mantener.
  final bool action;

  /// En el suelo: correr. En el aire: impulso (si la habilidad lo permite).
  final bool boost;

  static const none = FlightInput();
}
