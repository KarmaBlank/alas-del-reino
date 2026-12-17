import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_flight.dart';
import 'package:flutter_test/flutter_test.dart';

// Las alas se usan (`criaturas.md` §17.13.1).

void main() {
  CompanionLift why({
    double dist = 3,
    double playerAlt = 0,
    bool water = false,
    double gap = 0,
    bool stretching = false,
  }) => CompanionFlight.why(
    dist: dist,
    playerAlt: playerAlt,
    goalOverWater: water,
    heightGap: gap,
    stretching: stretching,
  );

  test('el Cachorro alado vuela; las que se montan, todavía no', () {
    final pup = codexSpecies.firstWhere((s) => s.name == 'Cachorro alado');
    expect(CompanionFlight.flies(pup), isTrue);
    for (final s in codexSpecies) {
      if (s.rideable) expect(CompanionFlight.flies(s), isFalse, reason: s.name);
      if (!s.wings) expect(CompanionFlight.flies(s), isFalse, reason: s.name);
    }
  });

  test('despega por lejos, agua, desnivel o contigo en el aire', () {
    expect(why(), CompanionLift.none);
    expect(why(dist: 20), CompanionLift.catchUp);
    expect(why(water: true), CompanionLift.water);
    expect(why(gap: -4), CompanionLift.drop);
    expect(why(playerAlt: 10), CompanionLift.withYou);
    expect(why(stretching: true), CompanionLift.stretch);
  });

  test('ya en el aire, te alcanza del todo antes de aterrizar', () {
    CompanionLift flying(double dist) => CompanionFlight.why(
      dist: dist,
      playerAlt: 0,
      goalOverWater: false,
      heightGap: 0,
      stretching: false,
      flying: true,
    );
    expect(flying(10), CompanionLift.catchUp);
    expect(flying(3), CompanionLift.none);
  });

  test('contigo en el aire vuela a tu altura; sin motivo, aterriza', () {
    expect(CompanionFlight.goalHeight(CompanionLift.withYou, 20), 19.5);
    expect(CompanionFlight.goalHeight(CompanionLift.none, 20), 0);
    expect(
      CompanionFlight.goalHeight(CompanionLift.withYou, 0),
      greaterThan(CreatureFlight.takeOff),
    );
    expect(
      CompanionFlight.goalHeight(CompanionLift.stretch, 0),
      greaterThan(CreatureFlight.takeOff),
    );
  });

  test('te alcanza aunque vayas rápido montado', () {
    expect(CompanionFlight.speed(0.5, 20, 10), greaterThan(20));
    expect(CompanionFlight.speed(0.5, 0, 0.5), lessThan(5));
  });

  test('vuelos cortos de vez en cuando, no seguido', () {
    expect(CompanionFlight.nextStretch(0), greaterThanOrEqualTo(20));
    expect(CompanionFlight.nextStretch(1), lessThanOrEqualTo(70));
  });
}
