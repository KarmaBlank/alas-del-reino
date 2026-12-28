import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'wade_stance.dart';

export 'wade_stance.dart' show WaterStance, WadeRule;

/// En el suelo (caminando o nadando en la superficie), en el aire
/// (planeando con alas que aletean: el ave), cayendo (el viajero: caída
/// libre, picada o planeo corto con las alas de luz, `mount.md` §6) o bajo
/// el agua (buceando).
enum MotionMode { grounded, airborne, falling, diving }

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
    this.afloat = false,
    this.updraft = 0,
    this.tumble = 0,
    this.dodge = 0,
    this.dodgeCooldown = 0,
    this.dodgeSide = 0,
    this.impact = 0,
    Vector3? drift,
    this.hop = false,
    this.sliding = false,
    this.wingsShut = false,
    this.gliding = false,
    this.hooked = false,
    this.fling = false,
  }) : drift = drift ?? Vector3.zero();

  /// Planeando montada, cerró las alas con Espacio y cae (`criaturas.md`
  /// §20.4); Espacio otra vez las abre. Se apaga al tocar el suelo.
  bool wingsShut;

  /// A pie (`santuarios_y_mazmorras.md` §3): [gliding] planea con la tela
  /// de luz; [hooked] cuelga del gancho; [fling] va por el aire con el
  /// impulso que traía al soltarlo o al dejar el planeo.
  bool gliding, hooked, fling;

  /// Deslizándose agachado a pie (`flight.md` «Deslizarse con C»).
  bool sliding;

  /// En el aire porque saltó o bajó un escalón a pie (no soltándose del
  /// ave): ahí se conserva la rapidez (`flight.md` «Momentum a pie»).
  bool hop;

  /// A pie con inercia (`flight.md` «Momentum a pie»): lo que queda de la
  /// velocidad vieja que no va hacia [forward] (el derrape al girar
  /// corriendo, u/s, tangente). Se apaga con el agarre del suelo. No
  /// viaja por red (lo rehace la física de cada uno).
  final Vector3 drift;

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

  /// Flota en agua honda: los pies no tocan el fondo (el viajero a pie,
  /// `pesca_y_cocina.md` §5.4). Vadeando, [inWater] sin [afloat].
  bool afloat;

  /// El viajero a pie en el agua (`pesca_y_cocina.md` §5.4.2): caminar,
  /// vadear o nadar, con histéresis. [stanceHeld]: segundos en él;
  /// [wadeDepth]: la hondura bajo los pies, suavizada (u).
  WaterStance stance = WaterStance.walk;
  double stanceHeld = 0, wadeDepth = 0;

  /// Vadeando: agua de la rodilla al pecho, con el arma en la mano.
  bool get wading => inWater && stance == WaterStance.wade;

  /// Subida que le está dando el aire ahora mismo (para efectos y HUD).
  double updraft;

  /// Segundos que le quedan a la voltereta al caer fuerte al suelo (0: de
  /// pie). Mientras dura no se controla.
  double tumble;

  /// Segundos que le quedan a la esquiva (0: no está esquivando,
  /// `loop_criaturas.md` §14). Mientras dura no se controla.
  double dodge;

  /// Segundos hasta poder esquivar otra vez.
  double dodgeCooldown;

  /// Esquiva montada (`combate.md` §14, salto lateral): −1 a la izquierda,
  /// +1 a la derecha, 0 si la esquiva es la rodada de a pie.
  double dodgeSide;

  /// Rapidez de bajada (u/s) con la que tocó el suelo en este paso, o 0
  /// si no aterrizó. La lee el juego para el daño por caída (§14.1); no
  /// viaja por red.
  double impact;

  /// Una copia independiente.
  FlightState copy() => FlightState(position: position.clone(), forward: forward.clone())
    ..setFrom(this);

  /// Copia [o] en este estado (sin crear vectores nuevos).
  void setFrom(FlightState o) {
    position.setFrom(o.position);
    forward.setFrom(o.forward);
    mode = o.mode;
    speed = o.speed;
    pitchAngle = o.pitchAngle;
    bank = o.bank;
    lift = o.lift;
    flapPower = o.flapPower;
    climb = o.climb;
    charges = o.charges;
    wingPhase = o.wingPhase;
    actionHeld = o.actionHeld;
    inWater = o.inWater;
    afloat = o.afloat;
    stance = o.stance;
    stanceHeld = o.stanceHeld;
    wadeDepth = o.wadeDepth;
    updraft = o.updraft;
    tumble = o.tumble;
    dodge = o.dodge;
    dodgeCooldown = o.dodgeCooldown;
    dodgeSide = o.dodgeSide;
    impact = o.impact;
    drift.setFrom(o.drift);
    hop = o.hop;
    sliding = o.sliding;
    wingsShut = o.wingsShut;
    gliding = o.gliding;
    hooked = o.hooked;
    fling = o.fling;
  }

  /// Este estado pasa a ser el punto [t] (0..1) entre [a] y [b]: lo que se
  /// dibuja entre dos pasos de la física. Lo discreto (modo, agua) es el de
  /// [b].
  void setLerp(FlightState a, FlightState b, double t) {
    double mix(double x, double y) => x + (y - x) * t;
    setFrom(b);
    position
      ..setFrom(a.position)
      ..scale(1 - t)
      ..addScaled(b.position, t);
    // Adelante: entre los dos, tangente al "arriba" nuevo.
    final f = (a.forward * (1 - t))..addScaled(b.forward, t);
    final u = position.normalized();
    f.addScaled(u, -f.dot(u));
    if (f.length2 > 1e-12) forward.setFrom(f.normalized());
    speed = mix(a.speed, b.speed);
    pitchAngle = mix(a.pitchAngle, b.pitchAngle);
    bank = mix(a.bank, b.bank);
    lift = mix(a.lift, b.lift);
    flapPower = mix(a.flapPower, b.flapPower);
    climb = mix(a.climb, b.climb);
    charges = mix(a.charges, b.charges);
    wingPhase = mix(a.wingPhase, b.wingPhase);
    updraft = mix(a.updraft, b.updraft);
    tumble = mix(a.tumble, b.tumble);
    dodge = mix(a.dodge, b.dodge);
    dodgeCooldown = mix(a.dodgeCooldown, b.dodgeCooldown);
    drift
      ..setFrom(a.drift)
      ..scale(1 - t)
      ..addScaled(b.drift, t);
  }

  /// Velocidad en el mundo (horizontal hacia adelante + vertical). En el
  /// aire con alas, [speed] va a lo largo de la nariz inclinada.
  Vector3 get velocity =>
      forward *
          (mode == MotionMode.airborne ? speed * math.cos(pitchAngle) : speed) +
      up * climb +
      drift;

  bool get isGrounded => mode == MotionMode.grounded;
  bool get isDiving => mode == MotionMode.diving;
  bool get isFalling => mode == MotionMode.falling;

  /// "Arriba" local: desde el centro del planeta hacia el jugador.
  Vector3 get up => position.normalized();

  /// Derecha local (regla de la mano derecha: derecha = arriba × adelante).
  Vector3 get right => up.cross(forward)..normalize();
}
