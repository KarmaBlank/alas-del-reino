import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_abilities.dart';
import '../../flight/domain/flight_state.dart';
import 'bird_genome.dart';

/// Qué está haciendo el ave (`mount.md` §4–7).
enum BirdMode {
  /// Quieta en el suelo (o flotando en el agua), esperando.
  waiting,

  /// Viene volando sola hacia el viajero (llamada con E, o porque te
  /// alejaste mucho).
  coming,

  /// Baja a posarse en [BirdState.anchor].
  landing,

  /// Da vueltas en el aire alrededor de [BirdState.anchor] (te bajaste en
  /// pleno vuelo).
  circling,

  /// Con el viajero encima: la controla el jugador.
  mounted,

  /// Quedaste muy lejos: vuela en círculos bien arriba de ti, lista para
  /// bajar cuando la llames (`mount.md` §15). Va al final: el coop manda
  /// el índice.
  escort,
}

/// Aletea cuanto quieras y no hay techo.
const birdAbilities = FlightAbilities(
  level: 5,
  flapCharges: 99,
  ceiling: double.infinity,
  glideSink: 0.35,
  flapLift: 3.8,
  airRecharge: 99,
  canBoost: true,
);

/// El viajero a pie: no aletea (solo cae y planea corto, `mount.md` §8).
const walkerAbilities = FlightAbilities(
  level: 1,
  flapCharges: 0,
  ceiling: 16,
  glideSink: 0.6,
  flapLift: 0,
  airRecharge: 0,
  canBoost: false,
);

/// Estado del ave. Cuerpo como [FlightState] (lo mismo que se dibuja y se
/// manda por red) y, volando sola, su velocidad en el mundo.
class BirdState {
  BirdState({
    required this.body,
    required this.genome,
    Vector3? velocity,
    Vector3? anchor,
    this.mode = BirdMode.waiting,
    this.timer = 0,
  }) : velocity = velocity ?? Vector3.zero(),
       anchor = anchor ?? Vector3.zero();

  final FlightState body;

  /// Qué ave es (tamaño, colores, forma): sale de una semilla.
  BirdGenome genome;

  /// Velocidad en el mundo mientras vuela sola (el piloto la integra).
  final Vector3 velocity;

  /// Centro de las vueltas o punto donde se posa.
  final Vector3 anchor;
  BirdMode mode;

  /// Segundos en el modo actual (las vueltas duran un rato y luego baja).
  double timer;

  BirdState copy() =>
      BirdState(body: body.copy(), genome: genome)..setFrom(this);

  void setFrom(BirdState o) {
    body.setFrom(o.body);
    velocity.setFrom(o.velocity);
    anchor.setFrom(o.anchor);
    mode = o.mode;
    timer = o.timer;
    genome = o.genome;
  }

  void setLerp(BirdState a, BirdState b, double t) {
    setFrom(b);
    body.setLerp(a.body, b.body, t);
    velocity
      ..setFrom(a.velocity)
      ..scale(1 - t)
      ..addScaled(b.velocity, t);
  }

  /// Dónde va sentado el viajero: sobre el lomo, según la inclinación y el
  /// alabeo del ave.
  Vector3 get saddle => saddleOf(body, genome.saddleHeight);

  static Vector3 saddleOf(FlightState body, double height) {
    final up = body.up;
    final cp = math.cos(body.pitchAngle), sp = math.sin(body.pitchAngle);
    final nose = body.forward * cp + up * sp;
    final pitchedUp = up * cp - body.forward * sp;
    final cb = math.cos(body.bank), sb = math.sin(body.bank);
    final u = pitchedUp * cb + body.right * sb;
    return body.position + u * height - nose * (height * 0.12);
  }
}
