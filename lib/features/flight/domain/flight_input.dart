import 'package:vector_math/vector_math.dart';

/// Lo que el jugador pide en este cuadro, ya normalizado.
/// No sabe de teclados ni pantallas táctiles: eso lo traduce la UI.
class FlightInput {
  const FlightInput({
    this.turn = 0,
    this.pitch = 0,
    this.action = false,
    this.boost = false,
    this.walk,
    this.interact = false,
    this.dodge = false,
    this.descend = false,
  });

  /// -1 izquierda … +1 derecha.
  final double turn;

  /// En el aire: -1 picar … +1 subir. En el suelo: -1 atrás … +1 adelante.
  /// Cayendo: +1 (W) es picada, -1 (S) frena abriéndose.
  final double pitch;

  /// En el suelo: saltar. En el aire (ave): aletear. Bajo el agua: brazada.
  final bool action;

  /// En el suelo: correr. En el aire: impulso (si la habilidad lo permite).
  final bool boost;

  /// En el suelo, hacia dónde caminar en el mundo (tangente, largo 0..1),
  /// ya en relación a la cámara (`mount.md` §3). Null: A/D giran y W/S
  /// avanzan como antes.
  final Vector3? walk;

  /// E: montar, desmontar o llamar al ave (cuenta al presionar).
  final bool interact;

  /// Ctrl: esquivar (`loop_criaturas.md` §14). Cuenta al presionar: la
  /// vista lo retiene hasta el siguiente paso de la física, como [interact].
  final bool dodge;

  /// C mantenida: en el agua, montado en una de agua, bucea (`mount.md`
  /// §18.4). A pie es agacharse (no llega aquí).
  final bool descend;

  /// La misma entrada con otra [walk], [interact], [action] o [dodge].
  FlightInput copyWith({
    Vector3? walk,
    bool? interact,
    bool? action,
    bool? dodge,
    bool? descend,
    bool? boost,
  }) =>
      FlightInput(
        turn: turn,
        pitch: pitch,
        action: action ?? this.action,
        boost: boost ?? this.boost,
        walk: walk ?? this.walk,
        interact: interact ?? this.interact,
        dodge: dodge ?? this.dodge,
        descend: descend ?? this.descend,
      );

  static const none = FlightInput();
}
