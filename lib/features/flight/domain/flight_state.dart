import 'package:vector_math/vector_math.dart';

/// En el suelo (caminando o nadando en la superficie), en el aire
/// (planeando) o bajo el agua (buceando).
enum MotionMode { grounded, airborne, diving }

/// Estado del movimiento de un jugador. Es justo lo que se mandará por red.
class FlightState {
  FlightState({
    required this.position,
    required this.forward,
    this.mode = MotionMode.grounded,
    this.speed = 0,
    this.pitchAngle = 0,
    this.bank = 0,
    this.lift = 0,
    this.flapPower = 0,
    this.climb = 0,
    this.charges = 0,
    this.wingPhase = 0,
    this.actionHeld = false,
    this.inWater = false,
    this.updraft = 0,
  });

  /// Posición en el mundo (el centro del planeta es el origen).
  Vector3 position;

  /// Dirección horizontal hacia donde mira, tangente a la superficie.
  Vector3 forward;

  MotionMode mode;

  /// Rapidez horizontal (unidades/segundo). En el suelo puede ser negativa
  /// (caminar hacia atrás).
  double speed;

  /// Inclinación de la nariz en radianes (+ sube, − pica).
  double pitchAngle;

  /// Alabeo visual al girar, en radianes.
  double bank;

  /// Empuje hacia arriba que dan las alas ahora mismo. Sigue a
  /// [flapPower] con un poco de retraso: así el aleteo crece y se apaga
  /// suave en vez de dar un tirón.
  double lift;

  /// Cuánto empuje pidió el último aleteo; se desvanece solo.
  double flapPower;

  /// Velocidad vertical real (con inercia: no cambia de golpe).
  double climb;

  /// Aleteos disponibles (puede ser fraccionario mientras recarga).
  double charges;

  /// Fase de la animación de alas o de pasos (radianes, crece sin límite).
  double wingPhase;

  /// Si el cuadro anterior tenía la acción presionada (para el flanco).
  bool actionHeld;

  /// Si está parado o flotando sobre agua.
  bool inWater;

  /// Subida que le está dando el aire ahora mismo (para efectos y HUD).
  double updraft;

  bool get isGrounded => mode == MotionMode.grounded;
  bool get isDiving => mode == MotionMode.diving;

  /// "Arriba" local: desde el centro del planeta hacia el jugador.
  Vector3 get up => position.normalized();

  /// Derecha local (regla de la mano derecha: derecha = arriba × adelante).
  Vector3 get right => up.cross(forward)..normalize();
}
