import 'dart:math' as math;

import '../../flight/domain/flight_abilities.dart';
import '../../flight/domain/flight_physics.dart';
import 'body/creature_body.dart';
import 'creature_family.dart';
import 'creature_genome.dart';

/// Física del viajero montado en una criatura de tierra o agua
/// (`criaturas.md` §7.3). Se usa la del viajero a pie (camina, nada y
/// bucea) con los números de la montura: así el agua, el buceo y los
/// choques ya funcionan y no hay una física nueva que mantener.
///
/// Rapidez (§4.6 del paraguas): la terrestre llega al 65 % del aire y la
/// acuática al 55 %; la peor (1 estrella) va un 25 % más lenta que la mejor.
abstract final class MountTuning {
  /// Sprint de la mejor ave (u/s), la referencia de §4.6.
  static const airTop = 22.0;

  static double _rapidity(CreatureGenome g) {
    final stars = g.statPotentials.isEmpty ? 3 : g.statPotentials[0];
    return 0.75 + 0.25 * (stars - 1) / 4; // 1★ = 75 %, 5★ = 100 %
  }

  /// Altura del lomo sobre el suelo: la cadera del viajero va ahí, sentada
  /// a horcajadas (`criaturas.md` §7.3). El centro de la columna queda a
  /// la altura de pie del cuerpo (`CreatureBody`): patas × 0,85 con patas,
  /// su radio sin ellas; el lomo es ese centro más el radio.
  static double saddleHeight(CreatureGenome g) {
    final r = g.spineRadii();
    final back = r[r.length ~/ 2];
    return switch (g.species.plan) {
      // Las de patas largas van más estiradas para no cruzar las
      // rodillas (`CreatureBody.uncrossedStand`, §4.3.5).
      BodyPlan.quadruped =>
        math.max(g.legLength * 0.85, CreatureBody.uncrossedStand(g)) +
            back +
            seatGap,
      BodyPlan.biped => g.legLength * 0.85 + back + seatGap,
      _ => back * 2 + seatGap,
    };
  }

  /// Lo que queda entre el lomo y la cadera del viajero (montura, ropa).
  static const seatGap = 0.015;

  /// Nadando (`criaturas.md` §7.3.10): el lomo sobre el agua cuando una de
  /// patas flota (`CreatureBody.floatSink`: la columna va 0,35 × el radio
  /// bajo el agua, el lomo es la columna más el radio).
  static double afloatSaddle(CreatureGenome g) {
    final r = g.spineRadii();
    final back = r[r.length ~/ 2];
    return back * (1 - CreatureBody.floatSink) + seatGap;
  }

  /// Lo hondo desde lo que el jinete deja de ir por el fondo y flota con
  /// ella (§7.3.10): la silla de pie menos la silla flotando. Así el
  /// jinete va siempre pegado al lomo: vadeando, sobre el fondo; nadando,
  /// a flor de agua (antes iba sobre el agua con la altura de pie y,
  /// con la montura caminando por el fondo, quedaba flotando arriba).
  static double swimDepth(CreatureGenome g) =>
      math.max(0.0, saddleHeight(g) - afloatSaddle(g));

  /// Monturas que no saltan (`criaturas.md` §7.3.2): pesadas, de patas
  /// muy cortas o de cuerpo de foca. Número del Códice.
  static const noJump = <int>{
    26, // Honu anciana
    63, // Guardián del juncal
    65, // Hipopótamo de loto
    82, // Selkie
    102, // Tortuga gigante
    112, // Elefante blanco
  };

  /// Si la montura salta con Espacio.
  static bool jumps(CreatureGenome g) =>
      !noJump.contains(g.species.number) &&
      g.species.legCount >= 2 &&
      (g.species.mount == MountKind.land ||
          g.species.mount == MountKind.amphibious);

  /// Impulso del salto (u/s hacia arriba, la gravedad del viajero es 7):
  /// las de patas largas (ciervo, caballo) saltan más que las cortas
  /// (oso, jaguar). 0 si no salta.
  static double jumpLift(CreatureGenome g) =>
      jumps(g) ? 4.5 * (0.8 + 0.4 * g.species.legLength.clamp(0.3, 1.0)) : 0;

  /// Peso al andar (`criaturas.md` §7.3.4): cuanto más grande, más
  /// despacio arranca, frena y gira. Tamaño acotado a 0,8–2,5.
  static double _heft(CreatureGenome g) => math.sqrt(g.size.clamp(0.8, 2.5));

  /// Giro hacia donde se camina (rad/s), parada o al paso.
  static double faceTurn(CreatureGenome g) => 3.2 / g.size.clamp(0.8, 2.5);

  /// Cómo llega a la rapidez pedida (1/s): arranca y frena con peso.
  static double response(CreatureGenome g) => 3.0 / _heft(g);
  static double brake(CreatureGenome g) => 4.0 / _heft(g);

  /// Agarre de lado (u/s²): a toda carrera traza curvas, no pivota.
  static double grip(CreatureGenome g) => 18 / _heft(g);

  /// Pecho por delante de la silla (u): la cabeza y la grupa también
  /// chocan (`criaturas.md` §7.3.5).
  static double chestReach(CreatureGenome g) => 0.4 * g.spineLength;

  /// Tope nadando de las monturas de agua (u/s, con Shift): 35 % del aire
  /// (§7.3.6; antes 55 %, «va súper rápido»).
  static double waterTop(CreatureGenome g) => airTop * 0.35 * _rapidity(g);

  /// De la silla a la punta de la cabeza (u, en reposo) más 1,5 u de
  /// margen: la orilla se mira ahí (§7.3.6). Sin el margen, nadando la
  /// cabeza se adelanta y en la prueba quedaba sobre la playa.
  static double headReach(CreatureGenome g) =>
      g.spineLength * CreatureBody.saddleShare(g.species) +
      g.spineRadii().first +
      shoreMargin;

  static const shoreMargin = 1.5;

  /// Las de tierra con alas planean montadas (`criaturas.md` §17.13):
  /// toda ala tiene una función que se ve.
  /// Con medio de aire (`criaturas.md` §20), lo que diga; las clásicas
  /// con alas sin él, como hasta ahora. Las que vuelan (§20.3) planean
  /// también mientras su vuelo no esté.
  static bool glides(SpeciesDef s) =>
      s.mount == MountKind.land &&
      !flies(s) &&
      (s.airStyle == AirStyle.glide || s.airStyle == AirStyle.none && s.wings);

  /// Vuela con jinete (`criaturas.md` §20.3): despega desde el suelo.
  static bool flies(SpeciesDef s) =>
      s.mount == MountKind.land && s.airStyle == AirStyle.fly;

  /// Pesada (tamaño ≥ 1,8, §20.3): más lenta, gira más abierto y le
  /// cuesta más despegar (aleteo más bajo).  Sube igual de alto.
  static bool heavyFlyer(CreatureGenome g) => g.size >= 1.8;

  /// Techo de las que vuelan con jinete (u sobre lo de debajo; null: sin
  /// techo, como el ave). El dueño decidió «sin techo» el 2026-12-23
  /// (§20.3): la regla vive solo aquí.
  static const double? flyCeiling = null;

  /// Lo que pueden sus alas montada (null: no vuela), §20.3: aletea
  /// cuanto quiera, sin techo ([flyCeiling]).
  static FlightAbilities? abilities(CreatureGenome g) {
    if (!flies(g.species)) return null;
    final heavy = heavyFlyer(g);
    return FlightAbilities(
      level: 5,
      flapCharges: 99,
      ceiling: flyCeiling ?? double.infinity,
      glideSink: heavy ? 0.5 : 0.4,
      flapLift: heavy ? 2.6 : 3.0,
      airRecharge: 99,
      canBoost: true,
    );
  }

  /// Planeando: lo más que baja (u/s) y hacia qué rapidez va adelante.
  /// (§20.4: 1,2 u/s; antes de §20, 2,5, que solo «caía lento».)
  static const glideSink = 1.2;
  static double glideSpeed(CreatureGenome g) => airTop * 0.5 * _rapidity(g);

  /// Picando planeando (S, §20.4).
  static double glideDiveSpeed(CreatureGenome g) =>
      airTop * 0.75 * _rapidity(g);

  /// Hasta qué hondura vadea una de tierra (u): el largo de sus patas.
  /// Más honda, el agua es un muro (§7.3.8).
  static double wadeDepth(CreatureGenome g) => math.max(0.2, g.legLength);

  /// Los números del viajero mientras la monta (null: no se monta así).
  static FlightTuning? forGenome(CreatureGenome g) {
    final kind = g.species.mount;
    final k = _rapidity(g);
    final seat = saddleHeight(g);
    switch (kind) {
      case MountKind.land:
        final top = airTop * 0.65 * k;
        final fly = flies(g.species);
        final heavy = heavyFlyer(g);
        return FlightTuning(
          walkSpeed: top * 0.45,
          runSpeed: top,
          // En el agua avanza cada vez más lento (§4.4): con el agua al
          // pecho, ~35 %.
          swimFactor: 0.35,
          groundTurnRate: 2.2 / g.size.clamp(0.8, 2.0),
          groundOffset: seat,
          bodyRadius: 0.3 * g.size,
          jumpLift: jumpLift(g),
          stepDownToFall: 0.5 * g.size,
          faceTurnRate: faceTurn(g),
          groundResponse: response(g),
          groundBrake: brake(g),
          sideGrip: grip(g),
          dodgeSideways: true,
          dodgeDistance: 1.2 * g.size.clamp(0.8, 2.5),
          chestReach: chestReach(g),
          eyeHeight: 0.125,
          // No nada (§7.3.8): el agua más honda que sus patas es un muro.
          wadeDepth: wadeDepth(g),
          // Vadeando, el jinete va con ella por el fondo (§7.3.10).
          swimDepth: swimDepth(g),
          glideSink: glides(g.species) ? glideSink : 0,
          glideSpeed: glides(g.species) ? glideSpeed(g) : 0,
          glideDiveSpeed: glides(g.species) ? glideDiveSpeed(g) : 0,
          // Gira como para quedarse en una térmica y la toma con las alas
          // (§20.4).
          glideTurnRate: glides(g.species) ? 2.4 : 0,
          glideCatch: glides(g.species) ? 1.0 + 1.2 * g.size : 0,
          shoreReach: chestReach(g),
          // Las que vuelan (§20.3): más lentas y menos ágiles que el ave;
          // despegan a aletazos, mejor con carrera. Las demás, lo de
          // siempre (no vuelan: estos números no se usan).
          cruiseSpeed: fly ? (heavy ? 5.5 : 6) : 4.5,
          minAirSpeed: fly ? 3 : 1.5,
          maxSpeed: fly ? airTop * (heavy ? 0.75 : 0.85) * k : 22,
          boostAccel: fly ? 3 : 5,
          airTurnRate: fly ? 1.0 / math.sqrt(g.size.clamp(0.8, 2.5)) : 1.4,
          maxPitch: fly ? 0.5 : 0.6,
          maxDivePitch: fly ? 0.8 : 1.1,
          pitchResponse: fly ? 1.8 : 3,
          flapAttack: fly ? 4 : 8,
          liftDecay: fly ? 1.0 : 1.5,
          verticalResponse: fly ? 2.5 : 4,
          bankMax: fly ? 0.5 : 0.6,
          // No se zambulle: al tocar el agua, las reglas de tierra.
          diveMinSink: fly ? 1e9 : 1.2,
          takeoffRun: fly ? top * 0.6 : 0,
          stallSpeed: fly ? 4 : 0,
          stallSink: fly ? 2 : 0,
          flapThrust: fly ? 1.0 : 0,
          flapReady: fly ? 0.35 : 1,
        );
      case MountKind.water:
        // Sin patas: solo agua (§7.3.6). Rapidez de crucero manejable y
        // un tope que no marea; arranca, frena y gira con su peso.
        final top = waterTop(g);
        final heft = _heft(g);
        return FlightTuning(
          // Si queda en tierra (rara vez), se arrastra muy lento.
          walkSpeed: 0.6,
          runSpeed: 1.0,
          // En la superficie: swimFactor × runSpeed = su tope; sin Shift,
          // el 60 % (walkSpeed).
          swimFactor: top,
          groundOffset: seat,
          bodyRadius: 0.3 * g.size,
          // No salta: en el agua Espacio es subir o dar brazada (§7.3.2).
          jumpLift: 0,
          swimCruise: top * 0.45,
          waterMaxSpeed: top,
          strokeBoost: top * 0.12,
          waterDrag: 0.8,
          // Se bucea con el viajero encima; sale sola a flote despacio.
          buoyancy: 0.6,
          diveMinSink: 0.6,
          // C bucea con el jinete encima (`criaturas.md` §18.1).
          surfaceDive: true,
          faceTurnRate: 2.6 / heft,
          groundTurnRate: 1.6 / heft,
          airTurnRate: 1.6 / heft,
          groundResponse: 1.5 / heft,
          groundBrake: 2.0 / heft,
          sideGrip: 8 / heft,
          pitchResponse: 1.8,
          waterResponse: 1.8,
          waterOnly: true,
          shoreReach: headReach(g),
        );
      case MountKind.amphibious:
        final top = airTop * 0.45 * k;
        return FlightTuning(
          walkSpeed: top * 0.4,
          runSpeed: top * 0.6,
          swimFactor: 1.4,
          groundOffset: seat,
          bodyRadius: 0.3 * g.size,
          jumpLift: jumpLift(g) * 0.6,
          swimCruise: top * 0.4,
          waterMaxSpeed: top * 0.6,
          strokeBoost: top * 0.15,
          buoyancy: 0.8,
          diveMinSink: 0.8,
          // No bucea (§7.3.8): su cuerpo de patas nada a ras del agua y,
          // con C, solo bajaba el jinete. C no hace nada.
          surfaceDive: false,
          // Vadea por el fondo y, hondo, flota con el lomo a flor de agua
          // y el jinete encima, con las piernas mojadas (§7.3.10).
          swimDepth: swimDepth(g),
          faceTurnRate: math.min(3, faceTurn(g)),
          groundResponse: response(g),
          groundBrake: brake(g),
          sideGrip: grip(g),
          dodgeSideways: true,
          dodgeDistance: 1.2 * g.size.clamp(0.8, 2.5),
          chestReach: chestReach(g),
        );
      case MountKind.air:
      case MountKind.none:
        return null;
    }
  }
}
