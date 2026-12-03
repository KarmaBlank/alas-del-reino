import 'dart:math' as math;

import 'flight_abilities.dart';
import 'flight_input.dart';
import 'flight_state.dart';
import 'flight_world.dart';

/// Números de "sensación" que no dependen de la progresión.
class FlightTuning {
  const FlightTuning({
    this.walkSpeed = 2.2,
    this.runSpeed = 4.2,
    this.swimFactor = 0.55,
    this.groundTurnRate = 2.6,
    this.groundOffset = 0.12,
    this.jumpLift = 3.2,
    this.stepDownToFall = 0.35,
    this.cruiseSpeed = 4.5,
    this.minAirSpeed = 1.5,
    this.maxSpeed = 22,
    this.boostAccel = 5,
    this.gravity = 7,
    this.drag = 0.6,
    this.momentumDrag = 0.22,
    this.airTurnRate = 1.4,
    this.maxPitch = 0.6,
    this.maxDivePitch = 1.1,
    this.pitchResponse = 3,
    this.liftDecay = 1.5,
    this.flapAttack = 8,
    this.verticalResponse = 4,
    this.groundRecharge = 2.5,
    this.updraftRecharge = 1.2,
    this.ceilingBand = 6,
    this.aboveCeilingSink = 1.5,
    this.bankMax = 0.6,
    this.diveMinSink = 1.2,
    this.swimCruise = 2.0,
    this.waterDrag = 1.1,
    this.waterMaxSpeed = 9,
    this.strokeBoost = 2.2,
    this.buoyancy = 1.4,
    this.waterResponse = 2.5,
    this.breachMinClimb = 1.0,
  });

  // Suelo.
  final double walkSpeed, runSpeed, swimFactor, groundTurnRate;

  /// Altura de los pies al centro del cuerpo.
  final double groundOffset;
  final double jumpLift;

  /// Si el suelo baja más que esto de un paso a otro, te caes (y planeas).
  final double stepDownToFall;

  // Aire.
  final double cruiseSpeed, minAirSpeed, maxSpeed, boostAccel;
  final double gravity, drag, airTurnRate, maxPitch, pitchResponse;

  /// Arrastre cuando vas más rápido que el crucero: bajo, para que la
  /// rapidez ganada en picada dure y se pueda "jugar" con el planeo
  /// (picar, ganar rapidez, subir con ella).
  final double momentumDrag;

  /// Cuánto se puede apuntar la nariz hacia abajo (más que hacia arriba):
  /// picadas de verdad, de ~63°.
  final double maxDivePitch;

  /// Qué tan rápido se desvanece el empuje de un aleteo.
  final double liftDecay;

  /// Qué tan rápido llega el empuje del aleteo (más alto = más brusco).
  final double flapAttack;

  /// Inercia vertical: qué tan rápido la velocidad vertical alcanza la
  /// que piden las alas, el planeo y las corrientes.
  final double verticalResponse;

  // Energía.
  final double groundRecharge, updraftRecharge;

  // Techo suave.
  final double ceilingBand, aboveCeilingSink;

  final double bankMax;

  // Agua.
  /// Velocidad de caída mínima al tocar el agua para zambullirse (si no,
  /// te quedas nadando en la superficie).
  final double diveMinSink;

  /// Rapidez a la que tiende el buceo, el freno del agua y el tope.
  final double swimCruise, waterDrag, waterMaxSpeed;

  /// Empujón de cada brazada (Espacio bajo el agua).
  final double strokeBoost;

  /// Cuánto te empuja el agua hacia arriba.
  final double buoyancy;

  /// Inercia vertical bajo el agua (más baja que en el aire: el agua pesa).
  final double waterResponse;

  /// Velocidad de subida mínima al salir para salir volando (si no, te
  /// quedas flotando en la superficie).
  final double breachMinClimb;
}

/// Movimiento del viajero sobre un planeta esférico: caminar, saltar,
/// planear, aletear y aterrizar.
///
/// La gravedad siempre apunta al centro, así que "arriba" cambia según dónde
/// estés: puedes dar la vuelta al mundo volando derecho.
class FlightPhysics {
  FlightPhysics({
    required this.world,
    this.abilities = const FlightAbilities(
      level: 1,
      flapCharges: 2,
      ceiling: 16,
      glideSink: 0.6,
      flapLift: 2.6,
      airRecharge: 0,
      canBoost: false,
    ),
    this.tuning = const FlightTuning(),
  });

  final FlightWorld world;

  /// Cambia con la progresión; se puede reemplazar en cualquier momento.
  FlightAbilities abilities;
  final FlightTuning tuning;

  /// Avanza [s] un paso de [dt] segundos (lo modifica en el lugar).
  void step(FlightState s, FlightInput input, double dt) {
    final pressed = input.action && !s.actionHeld;
    s.actionHeld = input.action;
    switch (s.mode) {
      case MotionMode.grounded:
        _ground(s, input, pressed, dt);
      case MotionMode.airborne:
        _air(s, input, pressed, dt);
      case MotionMode.diving:
        _dive(s, input, pressed, dt);
    }
    s.charges = s.charges.clamp(0.0, abilities.flapCharges.toDouble());
  }

  /// Altura sobre lo que hay debajo (suelo o agua). El techo de las alas
  /// se mide desde aquí: con montañas de más de 100 unidades, un techo
  /// medido desde el mar no dejaría ni aletear en una ladera.
  double altitudeOf(FlightState s) {
    final r = s.position.length;
    return r - world.surfaceRadius(s.position / r);
  }

  /// 1 lejos del techo, 0 en el techo: cuánto rinden los aleteos y el aire.
  double ceilingFactor(FlightState s) =>
      1 -
      _smooth(
        abilities.ceiling - tuning.ceilingBand,
        abilities.ceiling,
        altitudeOf(s),
      );

  void _ground(FlightState s, FlightInput input, bool pressed, double dt) {
    final t = tuning;
    _yaw(s, input.turn * t.groundTurnRate * dt);

    var target = input.pitch >= 0
        ? input.pitch * (input.boost ? t.runSpeed : t.walkSpeed)
        : input.pitch * t.walkSpeed * 0.6;
    if (s.inWater) target *= t.swimFactor;
    s.speed += (target - s.speed) * _ease(8, dt);

    final before = s.position.length - t.groundOffset;
    final moved = s.position + s.forward * (s.speed * dt);
    final dir = moved.normalized();
    final surface = world.surfaceRadius(dir);

    s.charges += t.groundRecharge * dt;
    s.pitchAngle += (0 - s.pitchAngle) * _ease(6, dt);
    s.bank += (0 - s.bank) * _ease(6, dt);
    s.wingPhase += dt * s.speed.abs() * 5;
    s.updraft = 0;

    if (before - surface > t.stepDownToFall) {
      // Se acabó el suelo (un risco): a planear.
      s.position = moved;
      _takeOff(s, lift: 0);
    } else {
      s.position = dir * (surface + t.groundOffset);
      s.inWater = world.isWater(dir);
      if (pressed) _takeOff(s, lift: t.jumpLift * (s.inWater ? 0.7 : 1));
    }
    _reproject(s);
  }

  /// Un salto sí da el empujón de inmediato (las piernas empujan); al caer
  /// de un risco se empieza sin velocidad vertical y el planeo entra suave.
  void _takeOff(FlightState s, {required double lift}) {
    s
      ..mode = MotionMode.airborne
      ..lift = lift
      ..flapPower = lift
      ..climb = lift
      ..inWater = false
      ..speed = math.max(s.speed, tuning.minAirSpeed);
  }

  void _air(FlightState s, FlightInput input, bool pressed, double dt) {
    final t = tuning;
    final a = abilities;
    final up = s.up;

    _yaw(s, input.turn * t.airTurnRate * dt);
    final pitchLimit = input.pitch < 0 ? t.maxDivePitch : t.maxPitch;
    s.pitchAngle +=
        (input.pitch * pitchLimit - s.pitchAngle) * _ease(t.pitchResponse, dt);

    // Subir cuesta rapidez y picar la da. Por debajo del crucero el aire
    // te devuelve a él; por encima frena poco: la rapidez de una picada se
    // conserva y se puede cambiar por altura.
    final excess = s.speed - t.cruiseSpeed;
    var accel =
        -t.gravity * math.sin(s.pitchAngle) -
        (excess > 0 ? t.momentumDrag : t.drag) * excess;
    if (input.boost && a.canBoost) accel += t.boostAccel;
    s.speed = (s.speed + accel * dt).clamp(t.minAirSpeed, t.maxSpeed);

    final ceiling = ceilingFactor(s);

    // Aletear: un impulso por carga. Cerca del techo rinde menos y, en el
    // techo, no gasta (para no castigar).
    if (pressed && s.charges >= 1 && ceiling > 0.05) {
      s.flapPower = math.max(s.flapPower, a.flapLift * ceiling);
      s.charges -= 1;
    }
    s.flapPower *= math.exp(-t.liftDecay * dt);
    s.lift += (s.flapPower - s.lift) * _ease(t.flapAttack, dt);

    s.updraft = world.updraft(s.position) * ceiling;
    if (s.updraft > 0.5) s.charges += t.updraftRecharge * dt;
    s.charges += a.airRecharge * dt;

    var vertical =
        s.speed * math.sin(s.pitchAngle) - a.glideSink + s.lift + s.updraft;
    if (altitudeOf(s) > a.ceiling) vertical -= t.aboveCeilingSink;
    s.climb += (vertical - s.climb) * _ease(t.verticalResponse, dt);
    final horizontal = s.speed * math.cos(s.pitchAngle);
    s.position =
        s.position + s.forward * (horizontal * dt) + up * (s.climb * dt);

    // Tocar el agua con fuerza: zambullirse (sin perder la velocidad).
    final dir = s.position.normalized();
    if (world.isWater(dir) &&
        s.position.length <= world.surfaceRadius(dir) + t.groundOffset &&
        -s.climb >= t.diveMinSink) {
      s
        ..mode = MotionMode.diving
        // Justo bajo la superficie, para no "salir" en el mismo cuadro.
        ..position =
            dir * math.min(s.position.length, world.surfaceRadius(dir) - 0.02)
        ..lift = 0
        ..flapPower = 0
        ..updraft = 0;
      _reproject(s);
      return;
    }

    // Aterrizar al tocar suelo o agua.
    final minR = world.surfaceRadius(dir) + t.groundOffset;
    if (s.position.length <= minR && s.climb > 0.5) {
      // Subiendo con fuerza (al salir del agua o rozando una ladera): el
      // suelo te empuja hacia arriba, no te detiene.
      s.position = dir * minR;
    } else if (s.position.length <= minR) {
      s
        ..position = dir * minR
        ..mode = MotionMode.grounded
        ..inWater = world.isWater(dir)
        ..speed = s.speed.clamp(0.0, t.runSpeed)
        ..lift = 0
        ..flapPower = 0
        ..climb = 0
        ..updraft = 0;
    }

    _reproject(s);
    s.bank += (input.turn * t.bankMax - s.bank) * _ease(4, dt);
    s.wingPhase += dt * (s.lift > 0.8 ? 16 : 2.5);
  }

  /// Bajo el agua: como volar, pero el agua frena, empuja hacia arriba y
  /// tiene más inercia. Espacio da brazadas para tomar velocidad; si sales
  /// rápido hacia arriba, sales volando con todo ese impulso.
  void _dive(FlightState s, FlightInput input, bool pressed, double dt) {
    final t = tuning;
    final up = s.up;

    _yaw(s, input.turn * t.airTurnRate * dt);
    s.pitchAngle +=
        (input.pitch * t.maxPitch * 1.3 - s.pitchAngle) *
        _ease(t.pitchResponse, dt);

    final accel = -t.waterDrag * (s.speed - t.swimCruise);
    if (pressed) s.speed += t.strokeBoost;
    s.speed = (s.speed + accel * dt).clamp(0.5, t.waterMaxSpeed);

    s.charges += t.groundRecharge * 0.5 * dt;

    final vertical = s.speed * math.sin(s.pitchAngle) + t.buoyancy;
    s.climb += (vertical - s.climb) * _ease(t.waterResponse, dt);
    final horizontal = s.speed * math.cos(s.pitchAngle);
    s.position =
        s.position + s.forward * (horizontal * dt) + up * (s.climb * dt);

    // No atravesar el fondo.
    var dir = s.position.normalized();
    final floor = world.floorRadius(dir) + t.groundOffset;
    if (s.position.length < floor) {
      s.position = dir * floor;
      s.climb = math.max(s.climb, 0);
    }

    // Llegar a la superficie (o a una orilla que sale del agua).
    dir = s.position.normalized();
    if (s.position.length >= world.surfaceRadius(dir) || !world.isWater(dir)) {
      if (s.climb >= t.breachMinClimb) {
        // ¡Fuera del agua! El impulso de subida se vuelve empuje que se
        // apaga solo, igual que un aleteo grande.
        final glide = s.speed * math.sin(s.pitchAngle) - abilities.glideSink;
        final burst = math.max(0.0, s.climb - glide);
        s
          ..mode = MotionMode.airborne
          ..position = dir * (world.surfaceRadius(dir) + t.groundOffset)
          ..speed = math.max(s.speed, t.minAirSpeed)
          ..flapPower = burst
          ..lift = burst;
      } else {
        s
          ..mode = MotionMode.grounded
          ..inWater = world.isWater(dir)
          ..position = dir * (world.surfaceRadius(dir) + t.groundOffset)
          ..speed = s.speed.clamp(0.0, t.walkSpeed)
          ..climb = 0;
      }
    }

    _reproject(s);
    s.bank += (input.turn * t.bankMax - s.bank) * _ease(4, dt);
    s.wingPhase += dt * (pressed ? 20 : 4);
  }

  void _yaw(FlightState s, double angle) {
    s.forward = s.forward * math.cos(angle) + s.right * math.sin(angle);
  }

  /// "Adelante" debe seguir tangente a la superficie donde estás.
  void _reproject(FlightState s) {
    final dir = s.position.normalized();
    s.forward = (s.forward - dir * s.forward.dot(dir))..normalize();
  }

  static double _ease(double rate, double dt) => 1 - math.exp(-rate * dt);

  static double _smooth(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
