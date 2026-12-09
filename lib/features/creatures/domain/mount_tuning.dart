import 'dart:math' as math;

import '../../flight/domain/flight_physics.dart';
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

  /// Los números del viajero mientras la monta (null: no se monta así).
  static FlightTuning? forGenome(CreatureGenome g) {
    final kind = g.species.mount;
    final k = _rapidity(g);
    final seat = saddleHeight(g);
    switch (kind) {
      case MountKind.land:
        final top = airTop * 0.65 * k;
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
        );
      case MountKind.water:
        final top = airTop * 0.55 * k;
        return FlightTuning(
          // En tierra se arrastra al 15 %.
          walkSpeed: top * 0.15 * 0.5,
          runSpeed: top * 0.15,
          // En la superficie: swimFactor × runSpeed = su tope.
          swimFactor: 1 / 0.15,
          groundOffset: seat,
          bodyRadius: 0.3 * g.size,
          jumpLift: 1,
          swimCruise: top * 0.5,
          waterMaxSpeed: top,
          strokeBoost: top * 0.25,
          waterDrag: 0.8,
          // Se bucea con el viajero encima; sale sola a flote despacio.
          buoyancy: 0.6,
          diveMinSink: 0.6,
          // C bucea con el jinete encima (`criaturas.md` §18.1).
          surfaceDive: true,
          faceTurnRate: 4,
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
          surfaceDive: true,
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
