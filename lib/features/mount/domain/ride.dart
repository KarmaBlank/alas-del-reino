import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_abilities.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_physics.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import 'bird.dart';
import 'bird_genome.dart';
import 'bird_pilot.dart';

/// El viajero y su ave: todo lo que se simula del jugador (y lo que se
/// mandará por red en el multijugador, `mount.md` §9).
/// Si el ave es tuya (`mount.md` §16).
enum BirdStatus {
  /// Partida nueva: posada en su nido; se doma con 3 bayas.
  wild,

  /// Tuya: te sigue, la llamas y la montas.
  tame,

  /// Tuya, pero hay una compañera afuera: se fue a descansar.
  resting,
}

class RideState {
  RideState({required this.rider, required this.bird});

  final FlightState rider;
  final BirdState bird;

  bool mounted = false;

  /// Salvaje, domada o descansando (`mount.md` §16).
  BirdStatus status = BirdStatus.tame;

  /// El nido del ave salvaje (null: sin nido).
  Vector3? nest;

  /// Subiendo al lomo: de 0 a 1 en [Ride.mountTime] (−1: no).
  double mountT = -1;

  /// Desde dónde saltó al subir y por qué lado (+1 derecha del ave).
  final Vector3 mountFrom = Vector3.zero();
  double mountSide = 1;

  /// El cuerpo que manda: el ave montada, o el viajero.
  FlightState get active => mounted ? bird.body : rider;

  bool get mounting => mountT >= 0;

  RideState copy() =>
      RideState(rider: rider.copy(), bird: bird.copy())..setFrom(this);

  void setFrom(RideState o) {
    rider.setFrom(o.rider);
    bird.setFrom(o.bird);
    mounted = o.mounted;
    mountT = o.mountT;
    mountFrom.setFrom(o.mountFrom);
    mountSide = o.mountSide;
    status = o.status;
    nest = o.nest;
  }

  /// Lo que se dibuja entre dos pasos de la física.
  void setLerp(RideState a, RideState b, double t) {
    setFrom(b);
    rider.setLerp(a.rider, b.rider, t);
    bird.setLerp(a.bird, b.bird, t);
    if (a.mountT >= 0 && b.mountT >= 0) {
      mountT = a.mountT + (b.mountT - a.mountT) * t;
    }
  }

  /// Dónde se dibuja al viajero mientras sube al lomo: una curva que pasa
  /// por el costado del ave (si estaba frente a la cabeza, la rodea).
  Vector3 mountPoint() {
    final body = bird.body;
    final t = mountT.clamp(0.0, 1.0);
    final k = bird.genome.size;
    final side = body.position +
        body.right * (mountSide * 0.95 * k) +
        body.up * (0.85 * k) -
        body.forward * (0.1 * k);
    final end = bird.saddle;
    final a = mountFrom * ((1 - t) * (1 - t));
    return a + side * (2 * t * (1 - t)) + end * (t * t);
  }
}

/// Las reglas de montar, bajar, caer y llamar al ave (`mount.md` §5–7).
/// Un paso a la vez, en el bucle fijo.
class Ride {
  Ride({required FlightWorld world, required BirdGenome genome})
    : flyerGenome = genome,
      walker = FlightPhysics(
        world: world,
        abilities: walkerAbilities,
        canFly: false,
        tuning: FlightTuning.traveler,
      ),
      flyer = FlightPhysics(
        world: world,
        abilities: birdAbilities,
        tuning: genome.tuning,
      ),
      pilot = BirdPilot(world);

  /// El viajero a pie o cayendo (o montado en una criatura de tierra o
  /// agua, con los números de la montura: [setWalkerTuning]).
  FlightPhysics walker;

  /// Pone los números de una montura de tierra o agua al viajero (null:
  /// vuelve a ser el viajero a pie). `criaturas.md` §7.3. Con [wings]
  /// (las que vuelan con jinete, §20.3) despega y aletea con esos números.
  void setWalkerTuning(FlightTuning? tuning, {FlightAbilities? wings}) {
    walker = FlightPhysics(
      world: walker.world,
      abilities: tuning != null && wings != null ? wings : walkerAbilities,
      canFly: tuning != null && wings != null,
      tuning: tuning ?? FlightTuning.traveler,
    );
  }

  /// El ave montada.
  FlightPhysics flyer;

  /// El ave con la que se armó (o la última de [setGenome]).
  BirdGenome flyerGenome;

  /// Cambia de ave (otra semilla): su tamaño cambia la física.
  void setGenome(RideState r, BirdGenome genome) {
    r.bird.genome = genome;
    flyerGenome = genome;
    flyer = FlightPhysics(
      world: flyer.world,
      abilities: birdAbilities,
      tuning: genome.tuning,
    );
    if (r.mounted) {
      _sitOnSaddle(r);
    } else if (r.bird.body.isGrounded) {
      pilot.settle(r.bird);
    }
  }
  final BirdPilot pilot;

  static const mountTime = 0.4;

  /// Montar se mide al cuerpo del ave, no a su centro (`mount.md` §15.7):
  /// del viajero a la cápsula cola–pecho ([keepOutOfBird]), en planta.
  /// Con su borde a esto o menos (~1,5 m), «E Montar»; y solo si la miras
  /// (el objetivo bajo el punto de mira, [aimed]).
  static const mountGap = 0.5;

  /// Hasta dónde llega montar, del viajero al centro del ave en el peor
  /// caso (la cola hacia ti): para la oferta de la E y el cono.
  static double mountReach(BirdGenome g) =>
      0.6 * g.size + 0.8 * g.bodyRadius + mountGap;

  /// Al llamarla apunta a posarse con el pecho a esto de ti: se posa
  /// hasta 0,4 u antes (del lado por donde llega) y [keepOutOfBird] no la
  /// deja más cerca de ~0,2 u, así queda entre las dos, a un paso, dentro
  /// de [mountGap].
  static const callGap = 0.05;

  /// Si la E de este paso va dirigida al ave (es el objetivo bajo el
  /// punto de mira, `recursos.md` §5.1). Lo pone el juego antes de cada
  /// [step]. Sin mirarla, la E no la monta ni la trae a tu lado si ya
  /// está cerca (§15.7). Por defecto true: la física sola (pruebas,
  /// vuelo de prueba) se comporta como siempre.
  bool aimed = true;

  /// Cuánto dura subirse desde [from]: [mountTime] al lado; desde más de
  /// 1,5 u, un salto algo más largo.
  static double mountDuration(Vector3 from, Vector3 saddle) =>
      mountTime + 0.15 * math.max(0.0, from.distanceTo(saddle) - 1.5);

  /// En el aire, el ave te atrapa cuando su lomo pasa a menos de esto.
  static const catchReach = 0.8;

  /// Más lejos que esto, al llamarla entra volando desde la niebla.
  static const farCall = 400.0;

  // ── Radio de estancia (`mount.md` §15) ──────────────────────────────

  /// Sola, se queda a su aire mientras estés a menos de esto (sobre el
  /// suelo): posada, picoteando, dando pasitos.
  static const stayRadius = 12.0;

  /// Si quedas más lejos que esto, se acerca un poco (margen sobre
  /// [stayRadius] para que no salte a cada paso).
  static const leaveRadius = 16.0;

  /// Al acercarse se posa a esta distancia de ti: cerca, nunca a la par.
  static const restDistance = 8.0;

  /// Más lejos que esto, despega y te sigue por arriba.
  static const escortDistance = 60.0;

  /// Altura de sus vueltas sobre el suelo que pisas (u).
  static const escortHeight = 30.0;

  /// Radio de esas vueltas (u).
  static const escortRadius = 10.0;

  /// Si te quedas quieto este tiempo (s) bajo ella, baja a posarse.
  static const escortSettle = 5.0;

  /// Más lento que esto (u/s) cuenta como quieto.
  static const stillSpeed = 1.0;

  /// Rapidez de un vuelo corto para acercarse o posarse (u/s).
  static const hopSpeed = 12.0;

  /// Rapidez al llamarla: viene rapidito (u/s).
  static const callSpeed = 26.0;

  /// Rapidez máxima siguiéndote por arriba (alcanza a una montura).
  static const escortSpeed = 34.0;

  /// Vueltas en el aire antes de bajar a posarse (s).
  static const circleTime = 10.0;

  /// Si el viajero puede montar ahora (para el aviso «E Montar»).
  bool canMount(RideState r) =>
      r.status == BirdStatus.tame &&
      !r.mounted &&
      !r.mounting &&
      r.rider.isGrounded &&
      r.rider.tumble <= 0 &&
      r.bird.mode == BirdMode.waiting &&
      bodyGap(r.rider.position, r.bird) <= mountGap;

  /// Del viajero en [p] al borde del cuerpo del ave posada (la cápsula
  /// cola–pecho de [keepOutOfBird]), en planta.
  static double bodyGap(Vector3 p, BirdState bird) {
    final g = bird.genome;
    final b = bird.body;
    final up = p.normalized();
    final rel = b.position - p;
    final flat = rel - up * rel.dot(up);
    final fwd = b.forward - up * b.forward.dot(up);
    if (fwd.length2 < 1e-8) return flat.length - 0.8 * g.bodyRadius;
    fwd.normalize();
    final along = (-flat.dot(fwd)).clamp(-0.6 * g.size, 0.3 * g.size);
    return (flat + fwd * along).length - 0.8 * g.bodyRadius;
  }

  /// Ya está cerca y esperando: la E sin mirarla no la llama (§15.7).
  bool _settledNear(RideState r) =>
      r.bird.mode == BirdMode.waiting &&
      _flatDistance(r.rider.position, r.bird.body.position) < leaveRadius;

  /// Distancia sobre el suelo (sin la diferencia de altura: el lomo del
  /// ave queda más alto que el viajero).
  static double _flatDistance(Vector3 a, Vector3 b) {
    final up = a.normalized();
    final d = b - a;
    return (d - up * d.dot(up)).length;
  }

  void step(RideState r, FlightInput input, double dt) {
    if (r.mounting) {
      r.mountT += dt / mountDuration(r.mountFrom, r.bird.saddle);
      _sitOnSaddle(r);
      if (r.mountT >= 1) {
        r
          ..mountT = -1
          ..mounted = true;
        r.bird.mode = BirdMode.mounted;
        r.bird.body.actionHeld = true; // la E no cuenta como salto
      }
      return;
    }

    if (r.mounted) {
      flyer.step(r.bird.body, input.copyWith(interact: false), dt);
      _sitOnSaddle(r);
      if (input.interact) _dismount(r);
      return;
    }

    // E antes que la física: si en el mismo paso llega Espacio, el salto
    // no le gana a subirse.
    if (input.interact && aimed && canMount(r)) {
      _startMount(r);
      return;
    }
    walker.step(r.rider, input, dt);
    keepOutOfBird(r.rider, r.bird, walker.tuning.bodyRadius);
    switch (r.status) {
      case BirdStatus.tame:
        if (input.interact && (aimed || !_settledNear(r))) call(r);
        _flyAlone(r, dt);
      case BirdStatus.wild:
        _stayAtNest(r, dt);
      case BirdStatus.resting:
        _rest(r, dt);
    }
  }

  /// Margen extra para la cámara en 1.ª persona (u): el ojo no se mete
  /// en las plumas al retroceder contra el ave (`mount.md` §19).
  static const birdCameraMargin = 0.12;

  /// El cuerpo del ave como cápsula en planta: de la cola al pecho, con
  /// radio 0,8 × [BirdGenome.bodyRadius]. Si el viajero a pie quedó
  /// dentro (más [radius] y [birdCameraMargin]), lo saca de lado, sin
  /// cambiar su altura. No hace nada si el ave está en el aire.
  static void keepOutOfBird(FlightState rider, BirdState bird, double radius) {
    final g = bird.genome;
    final b = bird.body;
    final up = rider.up;
    final rel = b.position - rider.position;
    final h = rel.dot(up);
    if (h.abs() > 1.2 * g.size + 0.3) return;
    final fwd = b.forward - up * b.forward.dot(up);
    if (fwd.length2 < 1e-8) return;
    fwd.normalize();
    // Segmento cola–pecho (u desde el centro del ave).
    final tail = -0.6 * g.size, chest = 0.3 * g.size;
    final flat = rel - up * h; // del viajero al ave, en planta
    final along = (-flat.dot(fwd)).clamp(tail, chest);
    final closest = flat + fwd * along; // del viajero al eje, en planta
    final d = closest.length;
    final need = 0.8 * g.bodyRadius + radius + birdCameraMargin;
    if (d >= need) return;
    final away = d > 1e-6
        ? closest / -d
        : up.cross(fwd).normalized();
    final len = rider.position.length;
    rider.position
      ..addScaled(away, need - d)
      ..normalize()
      ..scale(len);
  }

  /// Pone al viajero en el ave de una (vuelo de prueba, multijugador).
  void mountNow(RideState r) {
    pilot.settle(r.bird);
    r
      ..mounted = true
      ..mountT = -1;
    r.bird.mode = BirdMode.mounted;
    _sitOnSaddle(r);
  }

  /// Llega con el gancho al ave (`santuarios_y_mazmorras.md` §3.2): la
  /// monta de una, posada o volando.
  void hookMount(RideState r) {
    if (r.bird.body.isGrounded) {
      mountNow(r);
    } else {
      _catch(r);
    }
  }

  void _startMount(RideState r) {
    final body = r.bird.body;
    final rel = r.rider.position - body.position;
    r
      ..mountT = 0
      ..mountSide = rel.dot(body.right) >= 0 ? 1 : -1;
    r.mountFrom.setFrom(r.rider.position);
  }

  /// El viajero va sentado: misma orientación que el ave, alas plegadas.
  void _sitOnSaddle(RideState r) {
    final b = r.bird.body;
    r.rider
      ..position = r.mounting ? r.mountPoint() : r.bird.saddle
      ..forward = b.forward.clone()
      ..pitchAngle = b.pitchAngle
      ..bank = b.bank
      ..mode = MotionMode.grounded
      ..speed = 0
      ..climb = 0
      ..tumble = 0
      ..inWater = false;
  }

  void _dismount(RideState r) {
    final b = r.bird;
    final body = b.body;
    r.mounted = false;
    final rider = r.rider;
    if (body.isGrounded) {
      // Baja por un costado.
      final side = body.position + body.right * 1.1;
      final dir = side.normalized();
      rider
        ..position = dir * (walker.world.surfaceRadius(dir) +
            walker.tuning.groundOffset)
        ..mode = MotionMode.grounded
        ..pitchAngle = 0
        ..bank = 0;
      pilot.settle(b);
    } else {
      // En pleno vuelo: sale con la velocidad del ave, en caída libre.
      final v = body.velocity;
      final up = body.up;
      final vertical = v.dot(up);
      final horizontal = v - up * vertical;
      rider
        ..mode = MotionMode.falling
        ..speed = horizontal.length
        ..climb = vertical
        ..pitchAngle = 0
        ..actionHeld = false;
      if (horizontal.length2 > 1e-6) rider.forward = horizontal.normalized();
      b.velocity.setFrom(v);
      b
        ..mode = BirdMode.circling
        ..timer = 0;
      // Da vueltas al lado de donde te soltaste.
      b.anchor.setFrom(body.position - body.right * 10);
    }
    rider.actionHeld = true;
  }

  /// X (o E sin poder montar): el ave viene rapidito a donde estás
  /// (`mount.md` §7, §15). Montado o subiendo, nada.
  void call(RideState r) {
    final b = r.bird;
    if (r.status == BirdStatus.wild) return;
    if (r.status == BirdStatus.resting) {
      // Vuelve de descansar (`mount.md` §16): entra desde lejos.
      r.status = BirdStatus.tame;
      b.mode = BirdMode.waiting;
    }
    if (r.mounted || r.mounting || b.mode == BirdMode.coming) return;
    final rider = r.rider.position;
    final away = b.body.position - rider;
    if (away.length > farCall) {
      // Muy lejos: entra volando desde el borde de la niebla, del lado
      // donde estaba (no aparece de golpe a la vista).
      final up = rider.normalized();
      var flat = away - up * away.dot(up);
      if (flat.length2 < 1e-6) flat = r.rider.forward.clone();
      final ground = walker.world.surfaceRadius(up);
      final start = rider + flat.normalized() * (farCall * 0.95);
      final dir = start.normalized();
      // A tu altura si estás en lo alto (p. ej. en el lomo de un titán
      // del cielo, `colosales.md` §12.6.1): si no, subía 700 u.
      b.body.position = dir *
          math.max(
            math.max(walker.world.surfaceRadius(dir), ground) + 30,
            rider.length + 10,
          );
      b.velocity.setFrom(-flat.normalized() * 14);
    } else if (b.body.isGrounded) {
      // Despega: un saltito hacia arriba.
      b.velocity.setFrom(b.body.up * 4 + b.body.forward * 2);
    }
    b
      ..mode = BirdMode.coming
      ..timer = 0;
  }

  /// El ave sin jinete: espera, viene, da vueltas o se posa.
  void _flyAlone(RideState r, double dt) {
    final b = r.bird;
    final rider = r.rider;
    b.timer += dt;
    final distance = rider.position.distanceTo(b.body.position);
    switch (b.mode) {
      case BirdMode.waiting:
      case BirdMode.mounted:
        b.mode = BirdMode.waiting;
        if (b.body.isGrounded) {
          b.body.wingPhase += dt;
        } else {
          // Sobre el agua no se posa: suspendida (`mount.md` §18.1).
          pilot.hover(b, dt, b.anchor);
        }
        if (rider.isFalling) break;
        // Radio de estancia (§15): lejísimos, te sigue por arriba; fuera
        // del radio, se acerca un poco con un vuelo corto.
        final flat = _flatDistance(rider.position, b.body.position);
        if (flat > escortDistance) {
          _takeOff(b);
          b
            ..mode = BirdMode.escort
            ..timer = 0;
        } else if (flat > leaveRadius) {
          _takeOff(b);
          b
            ..mode = BirdMode.landing
            ..timer = 0;
          b.anchor.setFrom(_restSpot(r));
        }
      case BirdMode.escort:
        _escort(r, dt);
      case BirdMode.circling:
        _circle(b, b.anchor, dt);
        if (b.timer > circleTime) {
          final dir = b.body.position.normalized();
          b
            ..mode = BirdMode.landing
            ..timer = 0;
          b.anchor.setFrom(_landSpot(b, dir));
        }
      case BirdMode.landing:
        if (!rider.isFalling &&
            _flatDistance(rider.position, b.body.position) > escortDistance) {
          b
            ..mode = BirdMode.escort
            ..timer = 0;
          break;
        }
        _approach(b, b.anchor, dt, face: null, maxSpeed: hopSpeed);
      case BirdMode.coming:
        if (rider.isFalling) {
          // A atraparlo: apunta a donde estará, debajo, a su velocidad.
          final v = rider.velocity;
          final lead = (distance / 30).clamp(0.0, 1.0);
          // Que su LOMO (no su centro) quede donde estará el viajero: en
          // picada el lomo va de lado, no arriba.
          final saddle = b.saddle - b.body.position;
          final target = rider.position + v * lead - saddle;
          // Llega a tiempo si la llamaste con caída por delante
          // (`combate.md` §17.10.3): de lejos acelera más.
          final fast = (distance * 1.1).clamp(34.0, 60.0);
          pilot.fly(b, dt, target: target, targetVelocity: v, maxSpeed: fast);
          if (b.saddle.distanceTo(rider.position) <
              catchReach) {
            _catch(r);
          }
        } else {
          // Se posa cerca del viajero (a su alcance para montar), del lado
          // por donde llega.
          final up = rider.up;
          var side = b.body.position - rider.position;
          side.addScaled(up, -side.dot(up));
          if (side.length2 < 1e-6) side = rider.forward.clone();
          // De frente a ti: el pecho queda a [callGap] (§15.7).
          final g = b.genome;
          final spot = rider.position +
              side.normalized() * (0.3 * g.size + 0.8 * g.bodyRadius + callGap);
          final dir = spot.normalized();
          // Si nadas, se queda suspendida a tu lado (`mount.md` §18.1).
          final point = pilot.world.isWater(dir)
              ? pilot.hoverPoint(b, spot)
              : dir * (pilot.world.surfaceRadius(dir) + b.genome.groundOffset);
          _approach(b, point, dt, face: rider.position, maxSpeed: callSpeed);
        }
    }
  }

  // ── Salvaje y descansando (`mount.md` §16) ───────────────────────────

  /// Bayas que pide para dejarse domar.
  static const tameBerries = 3;

  /// A esta distancia (sobre el suelo) aparece «E Dar bayas».
  static const tameReach = 3.0;

  /// Lo que tarda en irse a descansar antes de desaparecer.
  static const restFade = 3.0;

  /// El nido queda entre estas distancias del inicio.
  static const nestMin = 300.0, nestMax = 700.0;

  /// Puntos que se prueban para la cima del nido.
  static const nestTries = 64;

  /// Libre de rocas y árboles alrededor del nido (u).
  static const nestClear = 6.0;

  /// A esta distancia sus rocas ya están cargadas: ahí se corre al claro.
  static const nestSettle = 100.0;
  Vector3? _nestClean;

  /// El claro más cercano a [nest] (hasta 40 u), en tierra; si no hay, el
  /// mismo. Las rocas son de la semilla: siempre sale el mismo.
  Vector3 _clearNest(Vector3 nest, double groundOffset) {
    final world = pilot.world;
    bool clear(Vector3 dir) =>
        !world.isWater(dir) &&
        world.obstaclePush(
              dir * (world.surfaceRadius(dir) + 1),
              nestClear,
            ) ==
            null;
    final up = nest.normalized();
    if (clear(up)) return nest;
    var e1 = up.cross(Vector3(0, 1, 0));
    if (e1.length2 < 1e-6) e1 = up.cross(Vector3(1, 0, 0));
    e1.normalize();
    final e2 = up.cross(e1);
    for (var r = 5.0; r <= 40; r += 5) {
      for (var k = 0; k < 12; k++) {
        final a = k * math.pi / 6;
        final dir = (nest + (e1 * math.cos(a) + e2 * math.sin(a)) * r)
            .normalized();
        if (clear(dir)) {
          return dir * (world.surfaceRadius(dir) + groundOffset);
        }
      }
    }
    return nest;
  }

  /// Da vueltas sobre su cima los últimos [nestFly] s de cada
  /// [nestCycle], a [nestHeight] u de alto, si no estás a [nestShy] u
  /// (`doma_ganada.md` §5).
  static const nestCycle = 60.0, nestFly = 25.0;
  static const nestHeight = 30.0, nestShy = 40.0;

  /// Si el viajero puede darle las bayas ahora.
  bool canTame(RideState r) =>
      r.status == BirdStatus.wild &&
      !r.mounted &&
      r.rider.isGrounded &&
      _flatDistance(r.rider.position, r.bird.body.position) <
          math.max(tameReach, mountReach(r.bird.genome));

  /// Con las bayas se deja montar por primera vez (`doma_ganada.md` §5):
  /// sigue siendo salvaje hasta que la aguantes.
  bool tryWild(RideState r) {
    if (!canTame(r)) return false;
    _startMount(r);
    return true;
  }

  /// Terminó la prueba: [tamed], es tuya y sigues volando; si no, te bajas
  /// (rodando con [thrown]) y vuelve a su nido.
  void endWild(RideState r, {required bool tamed, bool thrown = false}) {
    if (r.status != BirdStatus.wild) return;
    if (tamed) {
      r.status = BirdStatus.tame;
      return;
    }
    r.mountT = -1;
    if (r.mounted) _dismount(r);
    if (thrown) r.rider.tumble = walker.tuning.tumbleTime;
    r.bird.timer = 0;
  }

  /// Se deja domar: ya es tuya y espera donde está.
  void tame(RideState r) {
    if (r.status != BirdStatus.wild) return;
    r.status = BirdStatus.tame;
    r.bird
      ..mode = BirdMode.waiting
      ..timer = 0;
  }

  /// Sale una compañera: el ave se va a descansar (vuela arriba y lejos y
  /// se desvanece). Montada o salvaje, nada.
  void rest(RideState r) {
    if (r.status != BirdStatus.tame || r.mounted || r.mounting) return;
    final b = r.bird;
    r.status = BirdStatus.resting;
    _takeOff(b);
    final up = r.rider.position.normalized();
    var away = b.body.position - r.rider.position;
    away.addScaled(up, -away.dot(up));
    if (away.length2 < 1e-6) away = -r.rider.forward;
    b
      ..mode = BirdMode.escort
      ..timer = 0;
    b.anchor.setFrom(
      b.body.position + away.normalized() * 120 + up * 60,
    );
  }

  /// V: la guardas (`criaturas.md` §7.1.1). Se va al momento: el
  /// efecto de absorción lo pone el juego. Montada, subiendo o salvaje,
  /// nada (false).
  bool store(RideState r) {
    if (r.status != BirdStatus.tame || r.mounted || r.mounting) return false;
    r.status = BirdStatus.resting;
    r.bird
      ..mode = BirdMode.waiting
      ..timer = restFade;
    r.bird.velocity.setZero();
    return true;
  }

  /// V: la invocas en [point] (el suelo o la superficie del agua bajo su
  /// centro, de `SummonSpot`), mirando a [forward]. Sobre el agua queda
  /// flotando posada (§18.1). En el aire ([air]) sale debajo de ti y te
  /// atrapa ([point] no se usa). Salvaje, montada o subiendo, nada (false).
  bool summon(
    RideState r,
    Vector3 point,
    Vector3 forward, {
    bool air = false,
  }) {
    if (r.status == BirdStatus.wild || r.mounted || r.mounting) return false;
    r.status = BirdStatus.tame;
    final b = r.bird;
    b
      ..timer = 0
      ..mode = BirdMode.waiting;
    b.velocity.setZero();
    final up = point.normalized();
    final f = forward - up * forward.dot(up);
    if (f.length2 > 1e-8) b.body.forward = f.normalized();
    if (air) {
      // Sale debajo de ti y te atrapa al momento, a tu velocidad (cayendo
      // o planeando no hay dónde posarla).
      b.body.position = r.rider.position.clone();
      b.body.position = r.rider.position - (b.saddle - b.body.position);
      b.velocity.setFrom(r.rider.velocity);
      _catch(r);
      return true;
    }
    b.body.position = up * (point.length + b.genome.groundOffset);
    pilot.settle(b);
    return true;
  }

  /// Descansando y ya fuera de la vista: no se dibuja ni se simula.
  static bool hidden(RideState r) =>
      r.status == BirdStatus.resting && r.bird.timer >= restFade;

  /// Cuánto se ve (1 → 0 mientras se va a descansar).
  static double fade(RideState r) => r.status == BirdStatus.resting
      ? (1 - r.bird.timer / restFade).clamp(0.0, 1.0)
      : 1;

  void _rest(RideState r, double dt) {
    final b = r.bird;
    if (b.timer >= restFade) return;
    b.timer += dt;
    pilot.fly(
      b,
      dt,
      target: b.anchor,
      targetVelocity: Vector3.zero(),
      maxSpeed: callSpeed,
    );
  }

  /// La salvaje se queda en su nido (si la apartan, vuelve a él).
  void _stayAtNest(RideState r, double dt) {
    final b = r.bird;
    var nest = r.nest;
    b.body.wingPhase += dt;
    if (nest == null) return;
    b.timer += dt;
    if (!identical(nest, _nestClean) &&
        r.rider.position.distanceTo(nest) < nestSettle) {
      nest = r.nest = _nestClean = _clearNest(nest, b.genome.groundOffset);
    }
    final away = r.rider.position.distanceTo(nest) > nestShy;
    if (away && b.timer % nestCycle > nestCycle - nestFly) {
      final up = nest.normalized();
      _circle(b, nest + up * nestHeight, dt);
      return;
    }
    if (b.body.isGrounded && b.body.position.distanceTo(nest) < 1) return;
    _approach(b, nest, dt, face: null, maxSpeed: hopSpeed);
  }

  /// El nido del ave salvaje: la cima más alta de 64 puntos de tierra a
  /// 300–700 u de
  /// [start], elegidos con la [seed] del planeta (igual en toda PC).
  static Vector3 nestFor(
    FlightWorld world,
    Vector3 start,
    int seed,
    double groundOffset,
  ) {
    final up = start.normalized();
    var e1 = up.cross(Vector3(0, 1, 0));
    if (e1.length2 < 1e-6) e1 = up.cross(Vector3(1, 0, 0));
    e1.normalize();
    final e2 = up.cross(e1);
    final rng = math.Random(seed ^ 0x6e1d0);
    final radius = world.surfaceRadius(up);
    Vector3? best;
    var bestH = double.negativeInfinity;
    for (var i = 0; i < nestTries; i++) {
      final a = rng.nextDouble() * 2 * math.pi;
      final d = nestMin + rng.nextDouble() * (nestMax - nestMin);
      final dir = (up + (e1 * math.cos(a) + e2 * math.sin(a)) * (d / radius))
        ..normalize();
      // En el agua, solo si no hay tierra.
      final h = world.surfaceRadius(dir) - (world.isWater(dir) ? 1e6 : 0);
      if (h > bestH) {
        bestH = h;
        best = dir;
      }
    }
    // De ahí se sube hasta la cumbre: el más alto de la muestra suele
    // quedar en una ladera.
    var top = best!, h = world.surfaceRadius(top);
    for (final step in const [24.0, 12.0, 6.0, 3.0]) {
      for (var moved = true, n = 0; moved && n < 12; n++) {
        moved = false;
        for (var k = 0; k < 8; k++) {
          final a = k * math.pi / 4;
          final d = (top + (e1 * math.cos(a) + e2 * math.sin(a)) *
              (step / radius))
            ..normalize();
          final far = d.angleTo(up) * radius;
          if (far < nestMin || far > nestMax || world.isWater(d)) continue;
          final r = world.surfaceRadius(d);
          if (r <= h + 0.05) continue;
          top = d;
          h = r;
          moved = true;
        }
      }
    }
    return top * (h + groundOffset);
  }

  /// Despega con un saltito (si estaba posada).
  void _takeOff(BirdState b) {
    if (!b.body.isGrounded) return;
    b.velocity.setFrom(b.body.up * 4 + b.body.forward * 1.5);
  }

  /// Dónde se posa al acercarse: a [restDistance] de ti, del lado por
  /// donde viene y un poco girada (no en tu camino ni a la par).
  Vector3 _restSpot(RideState r) {
    final rider = r.rider;
    final up = rider.position.normalized();
    var side = r.bird.body.position - rider.position;
    side.addScaled(up, -side.dot(up));
    if (side.length2 < 1e-4) {
      side = rider.right - up * rider.right.dot(up);
    }
    side.normalize();
    Quaternion.axisAngle(up, 0.5).rotate(side);
    final spot = rider.position + side * restDistance;
    return _landSpot(r.bird, spot);
  }

  /// Tierra cerca de [spot] donde posarse; si solo hay agua, el punto
  /// suspendido sobre ella (`mount.md` §18.1).
  Vector3 _landSpot(BirdState b, Vector3 spot) =>
      pilot.dryNear(spot, b.genome.groundOffset) ??
      pilot.hoverPoint(b, spot);

  /// Te sigue en círculos bien arriba (§15). Si te quedas quieto un rato,
  /// baja a posarse cerca.
  void _escort(RideState r, double dt) {
    final b = r.bird;
    final rider = r.rider;
    final up = rider.position.normalized();
    final r0 = math.max(
      pilot.world.surfaceRadius(up) + escortHeight,
      rider.position.length + escortHeight * 0.6,
    );
    final center = up * r0;
    final rel = b.body.position - center;
    rel.addScaled(up, -rel.dot(up));
    var e1 = up.cross(Vector3(0, 1, 0));
    if (e1.length2 < 1e-6) e1 = up.cross(Vector3(1, 0, 0));
    e1.normalize();
    final e2 = up.cross(e1);
    final angle = math.atan2(rel.dot(e2), rel.dot(e1)) + 0.5;
    final target = center +
        (e1 * math.cos(angle) + e2 * math.sin(angle)) * escortRadius;
    final v = rider.velocity;
    final tangent = (e2 * math.cos(angle) - e1 * math.sin(angle)) * 6
      ..addScaled(v, 1)
      ..addScaled(up, -v.dot(up));
    pilot.fly(
      b,
      dt,
      target: target,
      targetVelocity: tangent,
      maxSpeed: escortSpeed,
    );
    final moving = rider.isFalling || v.length > stillSpeed;
    if (moving) b.timer = 0;
    if (b.timer > escortSettle) {
      b
        ..mode = BirdMode.landing
        ..timer = 0;
      b.anchor.setFrom(_restSpot(r));
    }
  }

  /// Vuela hacia [point] y, al llegar, se posa ahí.
  void _approach(
    BirdState b,
    Vector3 point,
    double dt, {
    Vector3? face,
    double maxSpeed = 18,
  }) {
    final up = point.normalized();
    final rel = point - b.body.position;
    final flat = (rel - up * rel.dot(up)).length;
    // De lejos llega por arriba y baja al final (no a ras del suelo).
    final target = flat > 8 ? point + up * (4 + flat * 0.12) : point;
    pilot.fly(
      b,
      dt,
      target: target,
      targetVelocity: Vector3.zero(),
      maxSpeed: maxSpeed,
      landing: true,
    );
    if (b.body.position.distanceTo(point) < 0.4 && b.velocity.length < 2.5) {
      pilot.settle(b, face: face);
    }
  }

  /// Da vueltas de 10 u de radio alrededor de [anchor].
  void _circle(BirdState b, Vector3 anchor, double dt) {
    final up = anchor.normalized();
    final rel = b.body.position - anchor;
    rel.addScaled(up, -rel.dot(up));
    // Base fija del círculo (no depende de lo que haga el viajero).
    var e1 = up.cross(Vector3(0, 1, 0));
    if (e1.length2 < 1e-6) e1 = up.cross(Vector3(1, 0, 0));
    e1.normalize();
    final e2 = up.cross(e1);
    final angle = math.atan2(rel.dot(e2), rel.dot(e1)) + 0.6;
    const radius = 10.0;
    // Arriba del suelo al menos 15.
    final r0 = math.max(
      anchor.length,
      pilot.world.surfaceRadius(up) + 15,
    );
    final center = up * r0;
    final target =
        center + (e1 * math.cos(angle) + e2 * math.sin(angle)) * radius;
    final tangent = (e2 * math.cos(angle) - e1 * math.sin(angle)) * 8;
    pilot.fly(b, dt, target: target, targetVelocity: tangent, maxSpeed: 14);
  }

  /// El ave atrapó al viajero en el aire: sigue volando, ya montada.
  void _catch(RideState r) {
    final b = r.bird;
    final body = b.body;
    final v = b.velocity;
    final up = body.up;
    final vertical = v.dot(up);
    final hs = (v - up * vertical).length;
    body
      ..mode = MotionMode.airborne
      ..pitchAngle = math.atan2(vertical, math.max(hs, 0.5)).clamp(-1.1, 0.6)
      ..speed = math.max(
        math.sqrt(hs * hs + vertical * vertical),
        flyer.tuning.minAirSpeed,
      )
      ..climb = vertical
      ..actionHeld = true;
    r.mounted = true;
    b.mode = BirdMode.mounted;
    _sitOnSaddle(r);
  }
}
