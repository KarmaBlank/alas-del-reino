import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/villages/domain/guardian_mood.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  group('Guardián de santuario (aldeas_y_liga.md §9.4)', () {
    test(
      'en reposo mira alrededor; al acercarte se alza, se sacude y te mira',
      () {
        final m = GuardianMood(144);
        final yaws = <double>{};
        for (var i = 0; i < 60 * 20; i++) {
          final w = m.step(1 / 60, 100, 0);
          expect(w.resting, isTrue);
          expect(w.lookAtPlayer, isFalse);
          yaws.add(w.idleYaw);
        }
        expect(yaws.length, greaterThan(2), reason: 'cambia adónde mira');

        var noticed = 0, shakes = 0;
        for (var i = 0; i < 60 * 3; i++) {
          final w = m.step(1 / 60, 20, 1.0);
          if (w.noticed) noticed++;
          if (w.shake) shakes++;
        }
        expect(noticed, 1);
        expect(shakes, 1);
        expect(m.state, GuardianState.watch);
        final w = m.step(1 / 60, 20, 1.0);
        expect(w.lookAtPlayer, isTrue);
        expect(w.resting, isFalse);
        expect(w.facePlayer, isTrue);
        expect(m.step(1 / 60, 20, 0.1).facePlayer, isFalse);
      },
    );

    test('con histéresis: vuelve a echarse solo lejos', () {
      final m = GuardianMood(1);
      for (var i = 0; i < 200; i++) {
        m.step(1 / 60, 20, 0);
      }
      m.step(1 / 60, 35, 0);
      expect(m.state, GuardianState.watch);
      m.step(1 / 60, 50, 0);
      expect(m.state, GuardianState.rest);
    });
  });

  test('las patas vuelven al suelo de verdad estando quieta (§4.7)', () {
    final g = CreatureGenome(speciesByNumber(15)!, 3);
    // El suelo real está 0,4 u más arriba que donde se apoyó al aparecer.
    final body = CreatureBody(g, position: Vector3.zero())
      ..footQuery = (p) => Vector3(p.x, 0.4, p.z);
    for (var i = 0; i < 60; i++) {
      body.step(1 / 60);
    }
    expect(body.settleFeet(), body.feet.length);
    body.ground.point.setValues(0, 0.4, 0);
    for (var i = 0; i < 120; i++) {
      body.step(1 / 60);
    }
    for (final f in body.feet) {
      expect(f.planted.y, closeTo(0.4, 1e-6));
    }
    expect(body.settleFeet(), 0);
  });
}
