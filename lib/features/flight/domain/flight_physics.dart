import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'flight_abilities.dart';
import 'foot_momentum.dart';
import 'grapple.dart';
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
    this.bodyRadius = 0.15,
    this.jumpLift = 3.2,
    this.stepDownToFall = 0.35,
    this.cruiseSpeed = 4.5,
    this.minAirSpeed = 1.5,
    this.maxSpeed = 22,
    this.boostAccel = 5,
    this.gravity = 7,
    this.diveFromSink = 6,
    this.drag = 0.6,
    this.momentumDrag = 0.08,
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
    this.faceTurnRate = 10,
    this.skydiveTerminal = 12,
    this.diveTerminal = 30,
    this.brakeTerminal = 8,
    this.fallTurnRate = 1.6,
    this.fallDrag = 0.6,
    this.tumbleImpact = 9,
    this.tumbleTime = 0.9,
    this.eyeHeight = 0.125,
    this.dodgeTime = 0.35,
    this.dodgeDistance = 2,
    this.dodgeCooldown = 0.6,
    this.dodgeInvulnerable = 0.2,
    this.surfaceDive = false,
    this.hoverOverWater = false,
    this.groundResponse = 8,
    this.groundBrake = 8,
    this.sideGrip = double.infinity,
    this.dodgeSideways = false,
    this.chestReach = 0,
    this.swimDepth = 0,
    this.glideSink = 0,
    this.glideSpeed = 0,
    this.glideDiveSpeed = 0,
    this.glideThermal = 0.8,
    this.glideClimb = 1.8,
    this.glideClimbCeiling = 40,
    this.glideOpenHeight = 3,
    this.glideTurnRate = 0,
    this.glideCatch = 0,
    this.takeoffRun = 0,
    this.stallSpeed = 0,
    this.stallSink = 0,
    this.flapThrust = 0,
    this.flapReady = 1,
    this.freeSwim = false,
    this.swimSpeed = 1.4,
    this.swimBoostSpeed = 2.2,
    this.swimVertical = 1.0,
    this.swimResponse = 3,
    this.swimFloat = 0.15,
    this.diveMinDepth = 0.9,
    this.waterOnly = false,
    this.shoreReach = 0,
    this.footMomentum = false,
    this.wadeDepth = 0,
  });

  /// A pie con inercia (`flight.md` «Momentum a pie», [FootMomentum]):
  /// arranque y frenada en curva, giro más lento corriendo con derrape,
  /// rapidez que se gana bajando y se conserva al saltar y aterrizar.
  /// Solo el viajero; las monturas usan su resorte de siempre.
  final bool footMomentum;

  /// El viajero a pie (`pesca_y_cocina.md` §5.4 y §5.5): nada hundido
  /// hasta el pecho y bucea libre en 3D. Las monturas usan sus propios
  /// números (`mount_tuning.dart`) y el ave los suyos: no lo llevan.
  static const traveler =
      FlightTuning(swimDepth: 0.3, freeSwim: true, footMomentum: true);

  /// Nadando en agua honda, cuánto van los pies bajo la superficie (u):
  /// la línea del agua queda al pecho. 0: el centro va [groundOffset]
  /// sobre el agua, como antes (monturas).
  final double swimDepth;

  /// Bucea a pie (`pesca_y_cocina.md` §5.5): C se sumerge flotando en
  /// agua de al menos [diveMinDepth] u; bajo el agua, nado libre en 3D
  /// hacia [FlightInput.walk] (con la mirada), C baja y Espacio sube.
  final bool freeSwim;

  /// Nado libre: rapidez (u/s), con Shift, de subir o bajar con Espacio
  /// o C, resorte de la velocidad (1/s) y lo que sube solo sin teclas.
  final double swimSpeed, swimBoostSpeed, swimVertical, swimResponse,
      swimFloat;

  /// Hondura mínima del agua (superficie − fondo, u) para sumergirse.
  final double diveMinDepth;

  /// No sale del agua (monturas de agua sin patas, `criaturas.md` §7.3.6):
  /// en la orilla se frena y se desliza a lo largo, sin trepar; al subir
  /// de un buceo queda flotando, nunca salta afuera. Si ya está en
  /// tierra (rara vez: la sacaste ahí), se arrastra como antes.
  final bool waterOnly;

  /// Con [waterOnly]: cuánto por delante de la silla va la cabeza (u). La
  /// orilla se mira ahí, así la cabeza tampoco sube a la playa.
  final double shoreReach;

  /// Monturas de tierra (`criaturas.md` §7.3.8): el agua más honda que
  /// esto (u, superficie − fondo) es un muro. Al llegar se frena y se
  /// desliza a lo largo de la orilla, igual que las de agua en tierra
  /// ([waterOnly]); la orilla se mira en la silla y [shoreReach] más
  /// adelante (el pecho). 0: sin muro.
  final double wadeDepth;

  // Suelo.
  final double walkSpeed, runSpeed, swimFactor, groundTurnRate;

  /// Altura de los pies al centro del cuerpo.
  final double groundOffset;

  /// Radio del cuerpo para chocar con rocas y árboles.
  final double bodyRadius;
  final double jumpLift;

  /// Bajada mínima (u/s) para que W y S cuenten como picada y frenado
  /// cayendo (`mount.md` §13.1): por debajo es un salto, no caída libre.
  final double diveFromSink;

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

  /// Monturas de tierra con alas (`criaturas.md` §17.13): en una caída de
  /// verdad (más que un salto, ~2,6 u) abren las alas y bajan planeando a
  /// lo más [glideSink] u/s, hacia [glideSpeed] u/s adelante. Con W
  /// bajan más rápido. 0: no planea.
  final double glideSink, glideSpeed;

  /// El planeo montado (`criaturas.md` §20.4):
  /// - [glideDiveSpeed]: la rapidez a la que va picando (S);
  /// - [glideThermal]: qué parte del empuje de una térmica la sube;
  /// - [glideClimb]: lo que sube remontando con Shift (u/s, neto), hasta
  ///   [glideClimbCeiling] u sobre el suelo;
  /// - [glideOpenHeight]: con al menos esto debajo, Espacio abre el planeo
  ///   aunque sea un salto.
  final double glideDiveSpeed, glideThermal, glideClimb, glideClimbCeiling;
  final double glideOpenHeight;

  /// Giro planeando (rad/s; 0: el de la caída) y hasta dónde toman las
  /// alas una térmica (u desde el centro del cuerpo): con el giro y el
  /// radio de una columna (3–6 u) a 8–11 u/s, si no, se salía de ella en
  /// cada vuelta y nunca subía (§20.4).
  final double glideTurnRate, glideCatch;

  /// Monturas que vuelan con jinete (`criaturas.md` §20.3), con [canFly]:
  /// - [takeoffRun]: rapidez (u/s) con la que el despegue rinde entero; el
  ///   primer aletazo da `flapLift × (0,5 + 0,5 × rapidez / takeoffRun)`
  ///   sin regalar rapidez. 0: el despegue de siempre (el ave).
  /// - [stallSpeed], [stallSink]: por debajo de esa rapidez las alas no la
  ///   sostienen y se hunde hasta [stallSink] u/s más.
  /// - [flapThrust]: lo que empuja adelante cada aletazo (u/s).
  /// - [flapReady]: un aletazo nuevo solo cuando el anterior bajó de esta
  ///   fracción de `flapLift` (1: cuando quieras).
  final double takeoffRun, stallSpeed, stallSink, flapThrust, flapReady;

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

  /// Qué tan rápido gira el cuerpo hacia donde se camina (rad/s) cuando
  /// se camina en relación a la cámara.
  final double faceTurnRate;

  // Caída libre (`mount.md` §6).
  /// Velocidad final cayendo con los brazos abiertos, en picada (W) y
  /// frenando (S).
  final double skydiveTerminal, diveTerminal, brakeTerminal;

  /// Giro con A/D y freno de la rapidez horizontal cayendo.
  final double fallTurnRate, fallDrag;

  /// Caer más rápido que esto da una voltereta de [tumbleTime] s.
  final double tumbleImpact, tumbleTime;

  /// Altura de los ojos sobre el centro del cuerpo: dónde va la cámara en
  /// primera persona (`loop_criaturas.md` §14). Con el viajero de pie, el
  /// centro queda a [groundOffset] del suelo.
  final double eyeHeight;

  // Esquiva (`loop_criaturas.md` §14).
  /// Cuánto dura la rodada (s) y cuánto avanza (u).
  final double dodgeTime, dodgeDistance;

  /// Espera entre una esquiva y la siguiente (s), contada desde que termina.
  final double dodgeCooldown;

  /// Los primeros segundos de la esquiva no le pegan las técnicas (§6.6).
  final double dodgeInvulnerable;

  /// En la superficie, mantener C bucea (monturas de agua, `mount.md`
  /// §18.4).
  final bool surfaceDive;

  /// Nunca se posa en el agua: la roza planeando (el ave, `mount.md`
  /// §18.2).
  final bool hoverOverWater;

  /// Qué tan rápido llega a la rapidez pedida en el suelo (1/s, resorte
  /// exponencial): acelerando y frenando. A pie, 8 (casi al instante); las
  /// monturas, menos cuanto más grandes (`criaturas.md` §7.3.4).
  final double groundResponse, groundBrake;

  /// Aceleración de lado máxima en el suelo (u/s²): a toda carrera gira
  /// como mucho `sideGrip / rapidez` rad/s, así una montura grande traza
  /// curvas en vez de pivotar (`criaturas.md` §7.3.4). A pie, sin tope.
  final double sideGrip;

  /// La esquiva es un salto lateral que no cambia hacia dónde mira (la
  /// montura, `combate.md` §14); si no, la rodada de a pie.
  final bool dodgeSideways;

  /// Cuánto va el pecho por delante del centro (u; la grupa, 0,8 de eso
  /// por detrás): montado en una criatura larga, también chocan ahí
  /// (`criaturas.md` §7.3.5). 0: no se prueba.
  final double chestReach;
}


/// Movimiento del viajero sobre un planeta esférico: caminar, saltar,
/// planear, aletear y aterrizar.
///
/// La gravedad siempre apunta al centro, así que "arriba" cambia según dónde
/// estés: puedes dar la vuelta al mundo volando derecho.
class FlightPhysics {
  /// Alto (u) del centro de las esferas bajas del pecho y la grupa
  /// montado (`criaturas.md` §7.3.5).
  static const chestKnee = 0.15;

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
    this.canFly = true,
  });

  final FlightWorld world;

  /// Cambia con la progresión; se puede reemplazar en cualquier momento.
  FlightAbilities abilities;

  /// La brisa de las plumas (`fauna_por_planeta.md` §5): cuánto rinde el
  /// impulso y cuánto sube la rapidez máxima con impulso (1 = sin plumas).
  /// Planeando, [topSpeedScale] también sube la rapidez hacia adelante.
  double boostScale = 1, topSpeedScale = 1;

  /// El equipo de la montura (§5): × de lo que cae planeando (amuleto de
  /// planeo, arnés) y × del nado (aletas). 1 sin efecto.
  double glideScale = 1, swimScale = 1;

  /// La comida de la montura (`pesca_y_cocina.md` §6.5): × la carrera y
  /// el nado con boost (1 sin efecto).
  double runScale = 1;
  final FlightTuning tuning;

  /// Clima (`clima.md` §10.9), lo pone el juego cada cuadro:
  /// - [gust]: ráfaga de tormenta (u/s, mundo) que empuja en el aire (en
  ///   vuelo, cayendo o planeando; nunca en el suelo). Ya viene con tope.
  /// - [groundSpeedScale]: caminar en nieve honda es más lento (1 normal).
  /// - [airDrain]: aleteos (cargas/s) que cuesta volar en tormenta: la
  ///   montura se cansa más.
  Vector3 gust = Vector3.zero();
  double groundSpeedScale = 1, airDrain = 0;

  /// Rozando el agua planeando (ave, `mount.md` §18.2): a esta altura
  /// sobre ella. La estela la pone su `WakeEmitter` (`water.md` §11.2).
  static const skimHeight = 0.3;

  /// Si tiene alas que aletean (el ave). Sin ellas (el viajero) todo lo
  /// que deja el suelo cae: caída libre, picada o planeo corto.
  final bool canFly;

  /// El hilo prendido del viajero a pie, o null (lo pone la vista del
  /// gancho). Se quita solo al llegar o al soltarse con Espacio.
  GrappleLine? grapple;

  /// Llegó al ancla en este paso (la vista monta o suena); la lee y la
  /// apaga quien la use.
  bool grappleArrived = false;

  /// El hilo de Viento del viajero (planear), o null si no lo tiene.
  GlideLevel? footGlide;

  /// Avanza [s] un paso de [dt] segundos (lo modifica en el lugar).
  void step(FlightState s, FlightInput input, double dt) {
    final pressed = input.action && !s.actionHeld;
    s.actionHeld = input.action;
    s.impact = 0;
    if (s.mode != MotionMode.falling) {
      s
        ..hop = false
        ..wingsShut = false;
    }
    s.dodgeCooldown = math.max(0, s.dodgeCooldown - dt);
    if (!s.isGrounded && s.dodge > 0) {
      // Se acabó el suelo a mitad de la rodada: se corta.
      s
        ..dodge = 0
        ..dodgeCooldown = tuning.dodgeCooldown;
    }
    if (devFly && !canFly) {
      _devFly(s, input, dt);
      return;
    }
    if (!s.isGrounded) _floatSurface = null;
    if (s.mode != MotionMode.falling) {
      s
        ..gliding = false
        ..fling = false;
    }
    final line = canFly ? null : grapple;
    if (line == null || s.isDiving) {
      s.hooked = false;
    } else {
      _swing(s, line, input, pressed, dt);
      return;
    }
    switch (s.mode) {
      case MotionMode.grounded:
        _ground(s, input, pressed, dt);
      case MotionMode.airborne:
        _air(s, input, pressed, dt);
      case MotionMode.falling:
        _fall(s, input, pressed, dt);
      case MotionMode.diving:
        _dive(s, input, pressed, dt);
    }
    s.charges = s.charges.clamp(0.0, abilities.flapCharges.toDouble());
  }

  /// Herramientas de desarrollo (`herramientas_dev.md` §4): el viajero
  /// vuela libre (sin gravedad ni choques). Espacio sube, [devFlyDown]
  /// baja, Mayús va rápido. No se guarda.
  static bool devFly = false;

  /// Lo pone la vista con C mantenida (a pie, C no llega a [FlightInput]).
  static bool devFlyDown = false;

  void _devFly(FlightState s, FlightInput input, double dt) {
    final up = s.position.normalized();
    final move = input.walk?.clone() ?? (s.forward * input.pitch);
    move.sub(up * move.dot(up));
    final rise = (input.action ? 1.0 : 0.0) - (devFlyDown ? 1.0 : 0.0);
    final speed = input.boost ? 16.0 : 6.0;
    s.position.addScaled(move, speed * dt);
    s.position.addScaled(up, rise * speed * dt);
    // Nunca bajo el suelo.
    final floor = world.surfaceRadius(s.position.normalized()) + 0.05;
    if (s.position.length < floor) {
      s.position.setFrom(s.position.normalized() * floor);
    }
    if (move.length2 > 1e-6) s.forward = move.normalized();
    s
      ..mode = MotionMode.airborne
      ..speed = 0;
  }

  /// Pone la velocidad [v] (mundo) en el estado: lo horizontal manda hacia
  /// dónde mira el cuerpo.
  void _setVelocity(FlightState s, Vector3 v) {
    final up = s.up;
    s.climb = v.dot(up);
    final flat = v - up * s.climb;
    final h = flat.length;
    if (h > 0.05) s.forward = flat / h;
    s
      ..speed = h
      ..drift.setZero();
  }

  /// Suelta el gancho conservando todo el impulso.
  void releaseGrapple(FlightState s) {
    grapple = null;
    if (!s.hooked) return;
    s
      ..hooked = false
      ..fling = s.isFalling
      ..hop = s.isFalling;
  }

  /// Colgado del gancho (`santuarios_y_mazmorras.md` §3.2).
  void _swing(FlightState s, GrappleLine line, FlightInput input,
      bool pressed, double dt) {
    final t = tuning;
    if (!s.hooked) {
      final v = s.velocity;
      if (s.isGrounded) v.addScaled(s.up, math.max(0.0, 1.6 - v.dot(s.up)));
      s
        ..mode = MotionMode.falling
        ..hooked = true
        ..gliding = false
        ..sliding = false
        ..inWater = false
        ..afloat = false
        ..lift = 0
        ..flapPower = 0
        ..tumble = 0;
      _setVelocity(s, v);
    }
    final v = line.swing(
        s.position, s.velocity, s.up, input.walk, t.gravity, dt);
    if (pressed) {
      v.addScaled(s.up, GrappleTuning.jumpOff);
      _setVelocity(s, v);
      releaseGrapple(s);
      _reproject(s);
      return;
    }
    var next = s.position + v * dt;
    final push = world.obstaclePush(next, t.bodyRadius);
    if (push != null) {
      next = next + push;
      final n = push.normalized();
      final into = v.dot(n);
      if (into < 0) v.addScaled(n, -into);
    }
    final dir = next.normalized();
    final floor = world.surfaceRadius(dir) + t.groundOffset;
    final under = floor - next.length;
    if (under > 0) {
      if (under > 0.45) {
        // Una pared: no se sube de golpe; se trepa pegado a ella.
        final up = s.up;
        final rise = math.max(v.dot(up), math.min(v.length, 6.0));
        next = s.position + up * (rise * dt);
        v.setFrom(up * rise);
      } else {
        next = dir * floor;
        final down = v.dot(dir);
        if (down < 0) v.addScaled(dir, -down);
      }
    }
    s.position = next;
    _setVelocity(s, v);
    s
      ..updraft = 0
      ..wingPhase += dt * 1.5
      ..pitchAngle += (0 - s.pitchAngle) * _ease(6, dt)
      ..bank += (0 - s.bank) * _ease(4, dt);
    if (line.anchor().distanceTo(s.position) < line.arrive) {
      s.climb = math.max(s.climb * 0.5, GrappleTuning.mantle);
      s.speed = math.min(s.speed, 5);
      releaseGrapple(s);
      grappleArrived = true;
    }
    _reproject(s);
  }

  /// La tela de luz abierta (§3.1): Espacio apretado en el aire la abre y
  /// soltarlo la cierra.
  void _stepFootGlide(FlightState s, FlightInput input, bool pressed) {
    if (footGlide == null || !tuning.footMomentum) {
      s.gliding = false;
      return;
    }
    if (s.gliding && !input.action) {
      s
        ..gliding = false
        ..fling = true
        ..hop = true;
    } else if (!s.gliding && pressed) {
      final below = s.position.length -
          world.surfaceRadius(s.position.normalized()) -
          tuning.groundOffset;
      if (below >= FootGlide.openHeight) s.gliding = true;
    }
  }

  void _glideOnFoot(FlightState s, FlightInput input, double dt) {
    final level = footGlide!;
    s
      ..updraft = FootGlide.thermal * world.updraft(s.position)
      ..hop = false;
    final sinkTo = -level.sink + s.updraft;
    if (s.climb > sinkTo + 0.2 && s.updraft <= 0) {
      // Venía subiendo: sigue su arco y se acomoda sin tirón.
      s.climb = math.max(sinkTo, s.climb - tuning.gravity * 0.8 * dt);
    } else {
      s.climb += (sinkTo - s.climb) * _ease(FootGlide.catchRate, dt);
    }
    var turned = 0.0;
    final w = input.walk;
    final ahead = input.pitch;
    if (w != null) {
      final flat = w - s.up * w.dot(s.up);
      // Con S se frena sin darse vuelta.
      if (flat.length > 0.05 && ahead > -0.3) {
        final d = flat.normalized();
        final angle =
            math.atan2(s.forward.cross(d).dot(s.up), s.forward.dot(d));
        turned = angle.clamp(
            -FootGlide.turnRate * dt, FootGlide.turnRate * dt);
        _yaw(s, turned);
      }
    }
    final target = ahead > 0.3
        ? level.fast
        : (ahead < -0.3 ? FootGlide.slow : level.cruise);
    final rate = s.speed > target && ahead > -0.3
        ? FootGlide.carryRate
        : FootGlide.speedRate;
    s.speed += (target - s.speed) * _ease(rate, dt);
    s.drift.scale(math.exp(-3 * dt));
    final lean = (turned / (FootGlide.turnRate * dt)).clamp(-1.0, 1.0);
    s.bank += (lean * 0.35 - s.bank) * _ease(4, dt);
    s.pitchAngle += (0 - s.pitchAngle) * _ease(4, dt);
  }

  /// Volando con el impulso del gancho: casi no se frena y WASD lo dirige
  /// un poco, sin regalar rapidez.
  void _flingControl(FlightState s, Vector3? walk, double dt) {
    if (walk == null) return;
    final up = s.up;
    final v = s.forward * s.speed + s.drift;
    final most = math.max(v.length, tuning.runSpeed);
    v.addScaled(walk - up * walk.dot(up), GrappleTuning.airControl * dt);
    if (v.length > most) v.scale(most / v.length);
    final climb = s.climb;
    _setVelocity(s, v);
    s.climb = climb;
  }

  /// Altura sobre lo que hay debajo (suelo o agua). El techo de las alas
  /// se mide desde aquí: con montañas de más de 100 unidades, un techo
  /// medido desde el mar no dejaría ni aletear en una ladera.
  double altitudeOf(FlightState s) {
    final r = s.position.length;
    return r - world.surfaceRadius(s.position / r);
  }

  /// Si está en los primeros [FlightTuning.dodgeInvulnerable] s de una
  /// esquiva: las técnicas no le pegan (`loop_criaturas.md` §6.6).
  bool invulnerable(FlightState s) =>
      s.dodge > tuning.dodgeTime - tuning.dodgeInvulnerable;

  /// 1 lejos del techo, 0 en el techo: cuánto rinden los aleteos y el aire.
  double ceilingFactor(FlightState s) => abilities.ceiling.isInfinite
      ? 1
      : 1 -
      _smooth(
        abilities.ceiling - tuning.ceilingBand,
        abilities.ceiling,
        altitudeOf(s),
      );

  void _ground(FlightState s, FlightInput input, bool pressed, double dt) {
    final t = tuning;
    var target = 0.0;
    var dodgeSlide = 0.0;
    final walk = input.walk;
    final mom = t.footMomentum;
    final oldFwd = s.forward.clone();
    // Deslizarse (§ «Deslizarse con C»): corriendo y C entra; soltar C o
    // perder rapidez lo levanta. En el agua C sigue siendo bucear.
    if (mom) {
      final want = input.descend && !s.inWater && s.dodge <= 0 && s.tumble <= 0;
      if (!s.sliding && want && s.speed >= FootSlide.start) s.sliding = true;
      if (s.sliding && (!want || s.speed < FootSlide.stop)) s.sliding = false;
    } else {
      s.sliding = false;
    }
    if (s.dodge <= 0 &&
        input.dodge &&
        s.dodgeCooldown <= 0 &&
        s.tumble <= 0 &&
        !s.inWater) {
      _startDodge(s, walk);
    }
    if (s.dodge > 0) {
      // Esquivando: sin control. La rapidez sale de la curva de la rodada
      // (rápida al empezar, frena al final) y conserva el sentido.
      s.dodge = math.max(0, s.dodge - dt);
      final u = 1 - s.dodge / t.dodgeTime;
      final v = 1.5 * t.dodgeDistance / t.dodgeTime * (1 - u * u);
      // De lado (montada): la rapidez hacia adelante se conserva.
      if (s.dodgeSide == 0) s.speed = s.speed.isNegative ? -v : v;
      dodgeSlide = v * s.dodgeSide;
      if (s.dodge <= 0) s.dodgeCooldown = t.dodgeCooldown;
      pressed = false;
    } else if (s.tumble > 0) {
      // Voltereta: sin control, rodando hasta pararse.
      s.tumble = math.max(0, s.tumble - dt);
      pressed = false;
    } else if (s.sliding) {
      // Deslizando: solo se corrige un poco la dirección.
      if (walk != null) {
        final up = s.up;
        final w = walk - up * walk.dot(up);
        if (w.length > 0.05) {
          final d = w.normalized();
          final angle =
              math.atan2(s.forward.cross(d).dot(up), s.forward.dot(d));
          final most = FootSlide.steer * dt;
          _yaw(s, angle.clamp(-most, most));
        }
      }
    } else if (walk != null) {
      // En relación a la cámara: el cuerpo gira hacia donde se camina.
      final up = s.up;
      final w = walk - up * walk.dot(up);
      final amount = math.min(1.0, w.length);
      if (amount > 0.05) {
        final d = w.normalized();
        final angle = math.atan2(s.forward.cross(d).dot(up), s.forward.dot(d));
        // Con agarre (monturas), a más rapidez gira menos (§7.3.4).
        var rate = math.min(
          t.faceTurnRate,
          t.sideGrip / math.max(0.1, s.speed.abs()),
        );
        // Con inercia, corriendo gira más ancho (§ «Momentum a pie»).
        if (mom) rate = math.min(rate, FootMomentum.turnRate(s.speed));
        final most = rate * dt;
        _yaw(s, angle.clamp(-most, most));
        // Mientras gira mucho, avanza menos (no patina de lado).
        final facing = math.max(0.0, math.cos(angle));
        target = amount *
            facing *
            (input.boost ? t.runSpeed * runScale : t.walkSpeed);
      }
    } else {
      _yaw(s, input.turn * t.groundTurnRate * dt);
      target = input.pitch >= 0
          ? input.pitch * (input.boost ? t.runSpeed * runScale : t.walkSpeed)
          : input.pitch * t.walkSpeed * 0.6;
    }
    if (mom && target > 0 && !s.inWater) {
      // Cuesta abajo se gana rapidez; cuesta arriba se pierde un poco.
      final here = world.surfaceRadius(s.position.normalized());
      final ahead = world.surfaceRadius(
          (s.position + s.forward * FootMomentum.slopeProbe).normalized());
      target *= FootMomentum.slopeScale((ahead - here) / FootMomentum.slopeProbe);
    }
    if (s.inWater) {
      // A pie (`pesca_y_cocina.md` §5.4.2): bajo la rodilla casi igual,
      // vadeando más lento y nadando como siempre.
      // Solo el viajero vadea (§5.4.2); las monturas, como siempre.
      target *= !t.freeSwim || s.stance == WaterStance.swim
          ? t.swimFactor
          : (s.stance == WaterStance.wade
              ? WadeRule.wadeSpeed
              : WadeRule.shallowSpeed);
    }
    target *= groundSpeedScale;
    if (mom) {
      // El derrape: al girar, la velocidad vieja que ya no va hacia
      // adelante queda de lado y se apaga con el agarre.
      if (s.dodge > 0 || s.tumble > 0 && s.speed.abs() < 0.05) {
        s.drift.setZero();
      } else {
        s.drift.addScaled(oldFwd - s.forward, s.speed);
      }
      s.drift.scale(math.exp(
          -(s.inWater ? FootMomentum.waterGrip : FootMomentum.grip) * dt));
      if (s.drift.length > FootMomentum.driftMax) {
        s.drift.scale(FootMomentum.driftMax / s.drift.length);
      }
    }
    if (s.dodge <= 0) {
      if (s.sliding) {
        final here = world.surfaceRadius(s.position.normalized());
        final ahead = world.surfaceRadius(
            (s.position + s.forward * FootMomentum.slopeProbe).normalized());
        s.speed = FootSlide.next(
            s.speed, (ahead - here) / FootMomentum.slopeProbe, dt);
      } else if (mom) {
        s.speed = FootMomentum.approach(s.speed, target, dt,
            carryAbove: t.runSpeed);
      } else {
        final k =
            target.abs() > s.speed.abs() ? t.groundResponse : t.groundBrake;
        s.speed += (target - s.speed) * _ease(k, dt);
      }
    }

    final before = s.position.length - t.groundOffset;
    var moved = s.position + s.forward * (s.speed * dt);
    if (mom) moved.addScaled(s.drift, dt);
    if (dodgeSlide != 0) {
      moved.addScaled(s.up.cross(s.forward), dodgeSlide * dt);
    }
    // Rocas y troncos: se resbala por el costado (solo de lado; el suelo
    // sigue mandando en la altura).
    var push = world.obstaclePush(moved, t.bodyRadius);
    // Montado en algo alto, el cuerpo pasa por encima de una cerca baja:
    // también chocan las patas, una esfera a la altura de las rodillas
    // del viajero (0,12 u o menos): así empuja de lado aun contra el
    // borde de la huerta (`granja.md` §4.7, §6.1).
    if (t.groundOffset - t.bodyRadius > 0.05) {
      final knee = math.min(t.bodyRadius, 0.12);
      final feet = moved - moved.normalized() * (t.groundOffset - knee);
      final low = world.obstaclePush(feet, t.bodyRadius);
      if (low != null) push = push == null ? low : push + low;
    }
    // Montado en una criatura larga, la cabeza y la grupa van lejos de
    // la silla: pecho y grupa, a media altura y a la de las patas (abajo,
    // una cerca la toca de lado; `criaturas.md` §7.3.5).
    if (t.chestReach > 0) {
      final up = moved.normalized();
      final f = s.forward;
      for (final h in [
        math.max(0.0, t.groundOffset - t.bodyRadius) * 0.5,
        t.groundOffset - math.min(t.bodyRadius, chestKnee),
      ]) {
        final at = moved - up * h;
        for (final k in const [1.0, -0.8]) {
          final hit =
              world.obstaclePush(at + f * (t.chestReach * k), t.bodyRadius);
          if (hit != null) push = push == null ? hit : push + hit;
        }
      }
    }
    if (push != null) {
      final up = moved.normalized();
      moved = moved + push - up * push.dot(up);
      // Contra una roca no se sigue derrapando.
      if (mom) s.drift.scale(0.3);
    }
    if (t.waterOnly && s.inWater) {
      moved = _keepIn(s, moved, dt, world.isWater, shoreBrake);
    } else if (t.wadeDepth > 0) {
      moved = _keepIn(s, moved, dt, _wadeable, wallBrake);
    }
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
      s.inWater = world.isWater(dir);
      s.afloat = false;
      if (t.freeSwim && t.swimDepth > 0) _wade(s, moved, dt);
      if (s.inWater && t.swimDepth > 0) {
        // Hundido hasta el pecho nadando; caminando o vadeando, por el
        // fondo. Entre una y otra, un resorte (`pesca_y_cocina.md` §5.4).
        // Nadar o no lo decide el vadeo, con histéresis (§5.4.2): una
        // sola muestra hacía saltitos en una orilla despareja.
        final floor = world.floorRadius(dir) + t.groundOffset;
        final float = surface + t.groundOffset - t.swimDepth;
        // Las monturas siguen flotando con el agua sobre su altura de nado.
        s.afloat = t.freeSwim ? s.stance == WaterStance.swim : float > floor;
        // La ola lleva al que flota: el resorte solo no alcanza las de mar
        // abierto y la cabeza quedaba bajo cada cresta (`water.md` §19).
        final last = _floatSurface;
        final carry = s.afloat && last != null && identical(_floating, s)
            ? (surface - last).clamp(-1.0, 1.0)
            : 0.0;
        _floatSurface = s.afloat ? surface : null;
        _floating = s;
        final cur = moved.length + carry;
        final want = s.afloat ? math.max(floor, float) : floor;
        s.position = dir * math.max(floor, cur + (want - cur) * _ease(8, dt));
      } else {
        s.position = dir * (surface + t.groundOffset);
      }
      if (mom) s.drift.addScaled(dir, -s.drift.dot(dir));
      if (s.inWater && t.hoverOverWater && canFly) {
        // El ave no se para en el agua (`mount.md` §18.2): alza el vuelo.
        _takeOff(s, lift: math.max(t.jumpLift, 2));
        _reproject(s);
        return;
      }
      if (s.inWater &&
          input.descend &&
          t.freeSwim &&
          !canFly &&
          surface - world.floorRadius(dir) >= t.diveMinDepth) {
        // C flotando en agua honda: a pie se sumerge (§5.5).
        s
          ..mode = MotionMode.diving
          ..afloat = false
          ..speed = s.speed.abs()
          ..climb = -0.6;
        _reproject(s);
        return;
      }
      if (s.inWater && input.descend && t.surfaceDive) {
        // C en la superficie: bucea con el jinete (`mount.md` §18.4).
        s
          ..mode = MotionMode.diving
          ..position = dir * (surface - 0.05)
          ..pitchAngle = -0.5
          ..speed = math.max(s.speed.abs(), t.swimCruise)
          ..climb = -1;
        _reproject(s);
        return;
      }
      // Sin impulso (monturas que no saltan, `criaturas.md` §7.3.2): nada.
      if (pressed && t.jumpLift > 0) {
        _takeOff(s, lift: t.jumpLift * (s.inWater ? 0.7 : 1));
      }
    }
    _reproject(s);
  }

  /// Empieza una esquiva: con dirección, gira hacia ella y rueda hacia
  /// adelante; sin dirección, da un paso atrás sin girarse.
  void _startDodge(FlightState s, Vector3? walk) {
    final up = s.up;
    final w = walk == null ? null : walk - up * walk.dot(up);
    s.dodge = tuning.dodgeTime;
    s.dodgeSide = 0;
    if (tuning.dodgeSideways) {
      // Salto lateral hacia el lado de la dirección pedida (sin dirección,
      // a la derecha); no gira ni frena.
      final side = up.cross(s.forward);
      s.dodgeSide = w != null && w.dot(side) < 0 ? -1 : 1;
      return;
    }
    if (w != null && w.length > 0.2) {
      s.forward = w.normalized();
      s.speed = 1;
    } else {
      s.speed = -1;
    }
  }

  /// Un salto sí da el empujón de inmediato (las piernas empujan); al caer
  /// de un risco se empieza sin velocidad vertical y el planeo entra suave.
  void _takeOff(FlightState s, {required double lift}) {
    if (!canFly) {
      s
        ..mode = MotionMode.falling
        ..hop = true
        ..sliding = false
        ..climb = lift + _slopeClimb(s)
        ..lift = 0
        ..flapPower = 0
        ..inWater = false;
      return;
    }
    final run = tuning.takeoffRun;
    if (run > 0 && lift > 0) {
      // Montura que vuela (`criaturas.md` §20.3): el primer aletazo rinde
      // con la carrera; la altura se gana aleteando.
      final k = 0.5 + 0.5 * (s.speed / run).clamp(0.0, 1.0);
      final flap = abilities.flapLift * k;
      s
        ..mode = MotionMode.airborne
        ..lift = 0
        ..flapPower = flap
        ..climb = flap * 0.5
        ..inWater = false
        ..speed = math.max(s.speed, tuning.minAirSpeed) + tuning.flapThrust;
      return;
    }
    s
      ..mode = MotionMode.airborne
      ..lift = lift
      ..flapPower = lift
      ..climb = lift
      ..inWater = false
      ..speed = math.max(s.speed, tuning.minAirSpeed);
  }

  /// La térmica que toman las alas abiertas (§20.4): la mejor entre el
  /// cuerpo y 6 puntos alrededor a [reach] u.
  double _thermalCatch(FlightState s, double reach) {
    var best = world.updraft(s.position);
    if (reach <= 0) return best;
    final up = s.up;
    final f = s.forward - up * s.forward.dot(up);
    if (f.length2 < 1e-9) return best;
    f.normalize();
    final side = up.cross(f);
    for (var k = 0; k < 6; k++) {
      final a = k * math.pi / 3;
      final p = s.position +
          f * (reach * math.cos(a)) +
          side * (reach * math.sin(a));
      best = math.max(best, world.updraft(p));
    }
    return best;
  }

  /// Lo que subía por la cuesta al despegar (u/s): corriendo cuesta
  /// arriba se conserva, así el salto se aleja del suelo como en el llano
  /// (antes en una ladera de 35° subía 0,26 u en vez de 1,5,
  /// `criaturas.md` §4.3.2). Cuesta abajo no resta; tope a la rapidez.
  double _slopeClimb(FlightState s) {
    final v = s.speed;
    if (v <= 0 || s.inWater) return 0;
    const ahead = 0.5;
    final here = s.position.normalized();
    final next = (s.position + s.forward * ahead).normalized();
    final rise =
        (world.surfaceRadius(next) - world.surfaceRadius(here)) / ahead;
    return (0.8 * rise * v).clamp(0.0, v);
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
    final boosting = input.boost && a.canBoost;
    if (boosting) accel += t.boostAccel * boostScale;
    s.speed = (s.speed + accel * dt).clamp(
        t.minAirSpeed, t.maxSpeed * (boosting ? topSpeedScale : 1));

    final ceiling = ceilingFactor(s);

    // Aletear: un impulso por carga. Cerca del techo rinde menos y, en el
    // techo, no gasta (para no castigar).
    if (pressed &&
        s.charges >= 1 &&
        ceiling > 0.05 &&
        s.flapPower <= t.flapReady * a.flapLift) {
      s.flapPower = math.max(s.flapPower, a.flapLift * ceiling);
      s.charges -= 1;
      s.speed += t.flapThrust;
    }
    s.flapPower *= math.exp(-t.liftDecay * dt);
    s.lift += (s.flapPower - s.lift) * _ease(t.flapAttack, dt);

    s.updraft = world.updraft(s.position) * ceiling;
    if (s.updraft > 0.5) s.charges += t.updraftRecharge * dt;
    s.charges += (a.airRecharge - airDrain) * dt;

    var vertical =
        s.speed * math.sin(s.pitchAngle) -
        a.glideSink * glideScale +
        s.lift +
        s.updraft;
    // Lenta, las alas no la sostienen (§20.3).
    if (s.speed < t.stallSpeed) {
      vertical -= t.stallSink * (1 - s.speed / t.stallSpeed);
    }
    if (altitudeOf(s) > a.ceiling) vertical -= t.aboveCeilingSink;
    s.climb += (vertical - s.climb) * _ease(t.verticalResponse, dt);
    final horizontal = s.speed * math.cos(s.pitchAngle);
    s.position = s.position +
        s.forward * (horizontal * dt) +
        up * (s.climb * dt) +
        gust * dt;

    // Rocas y árboles: te sacan de ellos. Si es desde arriba, te posas
    // (no se cae a través); si es de frente o de lado, frena.
    final push = world.obstaclePush(s.position, t.bodyRadius);
    if (push != null) {
      s.position = s.position + push;
      if (push.normalized().dot(up) > 0.6) {
        s.climb = math.max(s.climb, 0);
      } else {
        s.speed = math.max(t.minAirSpeed, s.speed * math.exp(-4 * dt));
      }
    }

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
    if (t.hoverOverWater &&
        world.isWater(dir) &&
        s.position.length <= minR + skimHeight) {
      // El ave no se posa en el agua: la roza planeando (`mount.md` §18.2).
      s
        ..position = dir * (minR + skimHeight)
        ..climb = math.max(s.climb, 0)
        ..speed = math.max(s.speed, t.minAirSpeed);
    } else if (s.position.length <= minR && s.climb > 0.5) {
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

  /// Caída libre del viajero (`mount.md` §6, §13.1): como paracaidista
  /// cae hasta ~12 u/s; con W, de cabeza, hasta ~30; con S se abre y
  /// frena. No tiene alas: no planea. La rapidez horizontal se conserva al
  /// saltar del ave y se apaga de a poco.
  void _fall(FlightState s, FlightInput input, bool pressed, double dt) {
    final t = tuning;
    final gliding = t.glideSink > 0 && !s.hop && !s.wingsShut;
    _stepFootGlide(s, input, pressed);
    if (s.gliding) {
      _glideOnFoot(s, input, dt);
      _fallMove(s, input, dt);
      return;
    }
    if (s.fling) {
      s.hop = true;
      _flingControl(s, input.walk, dt);
    }
    if (!s.fling) {
      _yaw(
        s,
        input.turn *
            (gliding && t.glideTurnRate > 0
                ? t.glideTurnRate
                : t.fallTurnRate) *
            dt,
      );
    }

    // W solo es picada en una caída de verdad: al saltar caminando con W
    // apretada se iba de cabeza (y la cámara miraba al suelo). Un salto o
    // un escalón nunca pasan de ~[jumpLift] de bajada.
    final falling = -s.climb > t.diveFromSink;
    // Con alas (§17.13): pasada la bajada de un salto, planea hasta el
    // suelo (`hop` se apaga al empezar a caer de verdad y no vuelve).
    if (falling && !s.fling) s.hop = false;
    final wings = t.glideSink > 0;
    // Espacio en el aire (§20.4): planeando, cierra las alas y cae; con al
    // menos [glideOpenHeight] debajo, las abre (también recién saltada).
    final below = wings
        ? s.position.length -
              world.surfaceRadius(s.position.normalized()) -
              t.groundOffset
        : 0.0;
    if (wings && pressed) {
      if (!s.hop && !s.wingsShut) {
        s.wingsShut = true;
      } else if (below >= t.glideOpenHeight) {
        s
          ..hop = false
          ..wingsShut = false;
      }
    }
    final glide = wings && !s.hop && !s.wingsShut;
    // Con alas, S pica y W levanta la nariz (las teclas del aire,
    // `flight.md`); a pie y sin alas, W es la picada de siempre.
    final dive = glide ? input.pitch < -0.3 : falling && !s.fling && input.pitch > 0.3;
    final brake = glide ? input.pitch > 0.3 : falling && input.pitch < -0.3;
    s.updraft = 0;
    if (glide) {
      // Planeando (§20.4): baja a [glideSink] (más picando o con la nariz
      // arriba), sube en las térmicas y remontando con Shift.
      final base = t.glideSink * glideScale;
      final sink = dive
          ? base * (1 + 1.5 * math.min(1.0, -input.pitch))
          : (brake ? base * 1.3 : base);
      s.updraft = t.glideThermal * _thermalCatch(s, t.glideCatch);
      var want = -sink + s.updraft;
      if (input.boost) {
        final room = (1 - (below - (t.glideClimbCeiling - 4)) / 4).clamp(
          0.0,
          1.0,
        );
        want = math.max(want, t.glideClimb * room + s.updraft * room);
      }
      // Al abrir las alas cayendo rápido, frenan firme (como el planeo de
      // antes, ~2 g); subir o bajar en el planeo, más suave.
      s.climb += (want - s.climb) * _ease(s.climb < want - 0.5 ? 4 : 2, dt);
    } else {
      final terminal = dive
          ? t.diveTerminal
          : (brake ? t.brakeTerminal : t.skydiveTerminal);
      // Gravedad contra el aire (arrastre ∝ v²): se llega solo a la
      // velocidad final, y al abrirse desde una picada se frena firme
      // pero sin tirón (como mucho 2 g).
      final v = -s.climb;
      var accel = -t.gravity + t.gravity * v * v.abs() / (terminal * terminal);
      accel = accel.clamp(-t.gravity, 2 * t.gravity);
      s.climb += accel * dt;
    }
    // Saltando o bajando un escalón a pie, casi toda la rapidez se
    // conserva (§ «Momentum a pie»); la caída de verdad frena como antes.
    final hop = t.footMomentum && s.hop;
    if (glide) {
      // Planeando, las alas llevan hacia adelante: picando, más rápido;
      // con la nariz arriba, frena.
      // Girando fuerte frena (−30 %): la vuelta se cierra y entra en
      // una térmica (§20.4).
      final turning = 1 - 0.3 * input.turn.abs().clamp(0.0, 1.0);
      final target = dive
          ? math.max(t.glideDiveSpeed, t.glideSpeed) * topSpeedScale
          : (brake
                ? t.glideSpeed * 0.6
                : t.glideSpeed * topSpeedScale * turning);
      s.speed += (target - s.speed) * _ease(dive ? 0.8 : 1.5, dt);
    } else {
      s.speed += -s.speed *
          (dive ? 0.15 : (s.fling
                  ? GrappleTuning.flingDrag
                  : (hop ? FootMomentum.hopDrag : t.fallDrag))) *
          dt;
    }
    if (t.footMomentum) {
      s.drift.scale(math.exp(-(hop ? 0.8 : t.fallDrag) * dt));
    }
    final pitchTarget = glide
        ? (dive ? -0.5 : (brake ? 0.15 : -0.08))
        : (dive ? -1.3 : (brake ? 0.1 : -0.05));
    s.pitchAngle += (pitchTarget - s.pitchAngle) * _ease(3, dt);
    _fallMove(s, input, dt);
    s.bank += (input.turn * t.bankMax - s.bank) * _ease(4, dt);
  }

  /// Con qué rapidez resbala de un borde quien quedó apoyado en él (u/s).
  static const lipSlide = 0.8;

  /// Mueve al que cae o planea, choca y aterriza.
  void _fallMove(FlightState s, FlightInput input, double dt) {
    final t = tuning;
    final up = s.up;
    s.lift = 0;

    s.position = s.position +
        s.forward * (s.speed * dt) +
        up * (s.climb * dt) +
        gust * dt;
    if (t.footMomentum) s.position.addScaled(s.drift, dt);

    final push = world.obstaclePush(s.position, t.bodyRadius);
    if (push != null) {
      s.position = s.position + push;
      final top = push.normalized().dot(up);
      if (top > 0.6) s.climb = math.max(s.climb, 0);
      // En el labio de un borde no se queda colgado: resbala hacia afuera
      // y deja de empujar contra él (`mazmorras.md` §2.3).
      if (t.footMomentum && !s.gliding && top < 0.95) {
        final side = push - up * push.dot(up);
        if (side.length2 > 1e-12 && (top > 0.6 || s.climb < -0.5)) {
          side.normalize();
          if (top > 0.6) s.position.addScaled(side, lipSlide * dt);
          final against = -s.forward.dot(side);
          if (against > 0) {
            s.speed *= math.exp(-12 * against * against * dt);
          }
        }
      }
    }

    // De clavado al agua (`water.md` §6): entra con toda la velocidad.
    final dir = s.position.normalized();
    if (world.isWater(dir) &&
        s.position.length <= world.surfaceRadius(dir) + t.groundOffset &&
        -s.climb >= t.diveMinSink) {
      final total = math.sqrt(s.speed * s.speed + s.climb * s.climb);
      s
        ..mode = MotionMode.diving
        ..position =
            dir * math.min(s.position.length, world.surfaceRadius(dir) - 0.02)
        ..pitchAngle = math.atan2(s.climb, math.max(s.speed, 0.1))
        ..speed = math.min(total, t.waterMaxSpeed)
        ..lift = 0
        ..updraft = 0;
      _reproject(s);
      return;
    }

    final minR = world.surfaceRadius(dir) + t.groundOffset;
    if (s.position.length <= minR) {
      final impact = -s.climb;
      final water = world.isWater(dir);
      s
        ..position = dir * minR
        ..mode = MotionMode.grounded
        ..hop = false
        ..inWater = water
        // Caer al agua no golpea (§14.1).
        ..impact = water ? 0 : impact
        // Con inercia, las piernas absorben y se sigue: se conserva lo
        // ganado (hasta 1,6 × correr) menos lo que cuesta el golpe.
        ..speed = t.footMomentum
            ? s.speed.clamp(
                    0.0,
                    s.fling || s.gliding
                        ? GrappleTuning.flingLand
                        : t.runSpeed * FootMomentum.landCarry) *
                (water ? 1.0 : FootMomentum.landKeep(impact))
            : s.speed.clamp(0.0, t.runSpeed)
        ..lift = 0
        ..climb = 0
        ..updraft = 0
        // Caer fuerte no hace daño: rueda y se levanta.
        ..tumble = impact > t.tumbleImpact ? t.tumbleTime : 0;
    }

    _reproject(s);
    s.wingPhase += dt * 1.5;
  }

  /// La altura del agua en el paso anterior del que flota ([_floating]).
  double? _floatSurface;
  FlightState? _floating;

  /// Bajo el agua: como volar, pero el agua frena, empuja hacia arriba y
  /// tiene más inercia. Espacio da brazadas para tomar velocidad; si sales
  /// rápido hacia arriba, sales volando con todo ese impulso.
  void _dive(FlightState s, FlightInput input, bool pressed, double dt) {
    final t = tuning;
    if (t.freeSwim && !canFly) {
      _swimFree(s, input, dt);
      return;
    }
    final up = s.up;

    _yaw(s, input.turn * t.airTurnRate * dt);
    // C mantenida (monturas de agua): la nariz abajo (`mount.md` §18.4).
    final wantPitch = input.descend && t.surfaceDive
        ? -t.maxPitch * 1.3
        : input.pitch * t.maxPitch * 1.3;
    s.pitchAngle += (wantPitch - s.pitchAngle) * _ease(t.pitchResponse, dt);

    final accel = -t.waterDrag * (s.speed - t.swimCruise);
    if (pressed) s.speed += t.strokeBoost;
    s.speed = (s.speed + accel * dt).clamp(0.5, t.waterMaxSpeed);

    s.charges += t.groundRecharge * 0.5 * dt;

    final vertical = s.speed * math.sin(s.pitchAngle) + t.buoyancy;
    s.climb += (vertical - s.climb) * _ease(t.waterResponse, dt);
    final horizontal = s.speed * math.cos(s.pitchAngle);
    var next =
        s.position + s.forward * (horizontal * dt) + up * (s.climb * dt);
    if (t.waterOnly) next = _keepIn(s, next, dt, world.isWater, shoreBrake);
    s.position = next;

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
      // Solo agua: llega a la superficie y queda flotando (no salta).
      if (s.climb >= t.breachMinClimb && !t.waterOnly) {
        // ¡Fuera del agua! El impulso de subida se vuelve empuje que se
        // apaga solo, igual que un aleteo grande.
        final glide = s.speed * math.sin(s.pitchAngle) - abilities.glideSink;
        final burst = math.max(0.0, s.climb - glide);
        if (!canFly) {
          s
            ..mode = MotionMode.falling
            ..position = dir * (world.surfaceRadius(dir) + t.groundOffset);
          _reproject(s);
          return;
        }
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

  /// Buceo a pie (`pesca_y_cocina.md` §5.5): la velocidad sigue con un
  /// resorte a la pedida, en 3D: [FlightInput.walk] (con la mirada) por
  /// la rapidez, C baja y Espacio sube; sin nada, sube despacio. Al
  /// llegar a la superficie vuelve a flotar, sin salir disparado.
  /// Caminar, vadear o nadar (`pesca_y_cocina.md` §5.4.2): la hondura
  /// bajo los pies con cinco muestras, suavizada, y el estado con
  /// histéresis y tiempo mínimo.
  void _wade(FlightState s, Vector3 at, double dt) {
    final raw = WadeRule.sample(at, s.forward, (d) {
      if (!world.isWater(d)) return 0;
      return world.surfaceRadius(d) - world.floorRadius(d);
    });
    final (depth, stance, held) =
        WadeRule.step(s.wadeDepth, raw, s.stance, s.stanceHeld, dt);
    s
      ..wadeDepth = depth
      ..stance = stance
      ..stanceHeld = held;
  }

  void _swimFree(FlightState s, FlightInput input, double dt) {
    final t = tuning;
    final up = s.up;
    final want = Vector3.zero();
    final w = input.walk;
    final moving = w != null && w.length2 > 0.0025;
    if (moving) {
      want.addScaled(
          w,
          swimScale *
              (input.boost ? t.swimBoostSpeed * runScale : t.swimSpeed));
    }
    var vertical = 0.0;
    if (input.descend) vertical -= t.swimVertical;
    if (input.action) vertical += t.swimVertical;
    if (!moving && vertical == 0) vertical = t.swimFloat;
    want.addScaled(up, vertical);

    // Velocidad de ahora (al entrar de un clavado, con tope).
    final vel = s.forward * s.speed + up * s.climb;
    if (vel.length > t.waterMaxSpeed) vel.scale(t.waterMaxSpeed / vel.length);
    vel.add((want - vel)..scale(_ease(t.swimResponse, dt)));
    s.climb = vel.dot(up);
    final flat = vel - up * s.climb;
    final h = flat.length;
    if (h > 1e-3) {
      // El cuerpo gira hacia donde nada (como al caminar).
      final d = flat / h;
      final angle = math.atan2(s.forward.cross(d).dot(up), s.forward.dot(d));
      final most = t.faceTurnRate * dt;
      _yaw(s, angle.clamp(-most, most));
      _reproject(s);
    }
    s.speed = flat.dot(s.forward);
    // Sin cabeceo: la cámara lo sigue fuera del suelo y nadar hacia donde
    // miras se volvería un círculo. La pose sale de la velocidad.
    s.pitchAngle += (0 - s.pitchAngle) * _ease(6, dt);
    s.charges += t.groundRecharge * 0.5 * dt;
    s.updraft = 0;
    s.position = s.position + vel * dt;

    final push = world.obstaclePush(s.position, t.bodyRadius);
    if (push != null) s.position = s.position + push;

    // No atravesar el fondo.
    var dir = s.position.normalized();
    final floor = world.floorRadius(dir) + t.groundOffset;
    if (s.position.length < floor) {
      s.position = dir * floor;
      s.climb = math.max(s.climb, 0);
    }

    // La superficie (o una orilla): a flotar o de pie.
    dir = s.position.normalized();
    final surface = world.surfaceRadius(dir);
    final water = world.isWater(dir);
    final float = surface + t.groundOffset - t.swimDepth;
    if (!water || (s.position.length >= float && s.climb >= 0)) {
      final floorHere = world.floorRadius(dir) + t.groundOffset;
      s
        ..mode = MotionMode.grounded
        ..inWater = water
        ..afloat = water && float > floorHere
        ..position = dir *
            (water ? math.max(float, floorHere) : surface + t.groundOffset)
        ..speed = s.speed.clamp(-t.walkSpeed, t.walkSpeed)
        ..climb = 0;
      if (s.afloat) {
        // Sale a la superficie nadando (§5.4.2).
        s
          ..stance = WaterStance.swim
          ..stanceHeld = 0
          ..wadeDepth = surface - world.floorRadius(dir);
      }
    }
    _reproject(s);
    s.bank += (0 - s.bank) * _ease(4, dt);
    s.wingPhase += dt * (moving ? 6 : 3);
  }

  /// Frenado contra la orilla (1/s) cuando se va de frente.
  static const shoreBrake = 8.0;

  /// Lo mismo contra el agua honda de las de tierra (§7.3.8): arrancan
  /// con más fuerza que las de agua; con 8 seguían «corriendo» a 1,1–1,5
  /// u/s de frente al muro (en la prueba). Con 30, < 1.
  static const wallBrake = 30.0;

  /// Si una montura de tierra puede pisar en [dir]: tierra, o agua de
  /// a lo más [FlightTuning.wadeDepth] de hondo (§7.3.8).
  bool _wadeable(Vector3 dir) =>
      !world.isWater(dir) ||
      world.surfaceRadius(dir) - world.floorRadius(dir) <= tuning.wadeDepth;

  /// La orilla de su medio (§7.3.6, §7.3.8): [inside] dice qué puede
  /// pisar (las de agua: el agua; las de tierra: lo vadeable). Si [to] (o
  /// la cabeza, [FlightTuning.shoreReach] más adelante) cae fuera, se
  /// saca del paso lo que va hacia afuera (se desliza a lo largo), se
  /// frena y el cuerpo gira de a poco a lo largo de la orilla. Solo
  /// consulta de más cerca del borde. Si ya está fuera (cayó al agua
  /// honda), no se la traba: sale nadando.
  Vector3 _keepIn(
    FlightState s,
    Vector3 to,
    double dt,
    bool Function(Vector3 dir) inside,
    double brake,
  ) {
    final t = tuning;
    final up = to.normalized();
    final fwd = s.forward - up * s.forward.dot(up);
    if (fwd.length2 > 1e-10) fwd.normalize();
    final head = to + fwd * t.shoreReach;
    if (inside(to.normalized()) && inside(head.normalized())) {
      return to;
    }
    if (!inside(s.position.normalized())) return to;
    // Hacia dónde está la tierra: suma de las direcciones con tierra
    // alrededor de la cabeza (8 muestras a 1,5 u).
    final side = up.cross(fwd);
    final land = Vector3.zero();
    const n = 8;
    for (var i = 0; i < n; i++) {
      final a = i * 2 * math.pi / n;
      final o = fwd * math.cos(a) + side * math.sin(a);
      if (!inside((head + o * 1.5).normalized())) land.add(o);
    }
    if (land.length2 < 1e-8) land.setFrom(fwd);
    land.normalize();
    final step = to - s.position;
    final vertical = up * step.dot(up);
    final flat = step - vertical;
    final wanted = flat.length;
    final into = flat.dot(land);
    if (into > 0) flat.addScaled(land, -into);
    // Cuánto del paso queda a lo largo (1 rozando, 0 de frente).
    final along = wanted > 1e-9 ? flat.length / wanted : 1.0;
    // Un empujoncito de vuelta al agua (que no se quede pegada).
    flat.addScaled(land, -0.4 * dt);
    var out = s.position + flat + vertical;
    if (!inside(out.normalized())) out = s.position + vertical;
    // Frena más cuanto más de frente (al cuadrado): contra la orilla se
    // para; al rozarla casi no frena y, girando a lo largo, sigue.
    final frontal = 1 - along;
    s.speed -= s.speed * math.min(1.0, frontal * frontal * brake * dt);
    // Y gira hacia lo largo de la orilla (el lado más cercano al frente).
    final tangent = fwd - land * fwd.dot(land);
    if (tangent.length2 > 1e-6) {
      tangent.normalize();
      final ang = math.atan2(fwd.cross(tangent).dot(up), fwd.dot(tangent));
      final most = t.faceTurnRate * dt;
      _yaw(s, ang.clamp(-most, most));
    }
    return out;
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
