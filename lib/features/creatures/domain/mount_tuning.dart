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
      BodyPlan.quadruped || BodyPlan.biped =>
        g.legLength * 0.85 + back + seatGap,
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

  /// Las de tierra con alas vuelan montadas, alto como las aves
  /// (`criaturas.md` §17.13.1): toda ala tiene una función que se ve.
  static bool flies(SpeciesDef s) => s.fliesMounted;

  /// Lo que pueden sus alas montada (null: no vuela). Las mismas que el
  /// ave (`birdAbilities`, sin techo); el aletazo rinde más y el planeo
  /// baja más: pesan más.
  static FlightAbilities? abilities(CreatureGenome g) => flies(g.species)
      ? const FlightAbilities(
          level: 5,
          flapCharges: 99,
          ceiling: double.infinity,
          glideSink: 0.9,
          flapLift: 4.6,
          airRecharge: 99,
          canBoost: true,
        )
      : null;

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
          shoreReach: chestReach(g),
          // Las de alas, en el aire (§17.13.1): tan alto como el ave, pero
          // pesadas. Giro más abierto, arranque lento, despegue a
          // aletazos y con carrera. Las demás, los números de siempre.
          cruiseSpeed: fly ? 8 + g.size : 4.5,
          minAirSpeed: fly ? 4 : 1.5,
          maxSpeed: fly ? 20 + 3 * g.size : 22,
          boostAccel: fly ? 3 : 5,
          airTurnRate: fly ? 0.8 / math.sqrt(g.size.clamp(0.8, 2.5)) : 1.4,
          maxPitch: fly ? 0.5 : 0.6,
          maxDivePitch: fly ? 0.7 : 1.1,
          pitchResponse: fly ? 1.4 : 3,
          flapAttack: fly ? 3 : 8,
          liftDecay: fly ? 0.8 : 1.5,
          verticalResponse: fly ? 2.2 : 4,
          bankMax: fly ? 0.45 : 0.6,
          // No se zambulle: se posa en el agua y nada (§7.3.10).
          diveMinSink: fly ? 1e9 : 1.2,
          takeoffRun: fly ? top * 0.6 : 0,
          stallSpeed: fly ? 9 + g.size : 0,
          stallSink: fly ? 3 : 0,
          flapThrust: fly ? 1.5 : 0,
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
