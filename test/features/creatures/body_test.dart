import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/leg_ik.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

CreatureGenome _g(int number, [int seed = 1]) =>
    CreatureGenome(speciesByNumber(number)!, seed);

void main() {
  group('Cadena de Verlet (§4.2)', () {
    test('no se estira más de 2 % ni pasa bajo el suelo', () {
      final c = VerletChain(
        segmentLengths: List.filled(8, 0.1),
        radii: List.filled(9, 0.02),
        maxBend: 0.8,
      )..layOut(Vector3(0, 1, 0), Vector3(1, 0, 0));
      final ground = LocalGround();
      for (var i = 0; i < 600; i++) {
        c.setRoot(math.sin(i * 0.05) * 0.5, 1, math.cos(i * 0.03) * 0.5);
        c.step(1 / 60, ground);
      }
      expect((c.measuredLength() - c.restLength).abs() / c.restLength,
          lessThan(0.02));
      for (var i = 0; i < c.count; i++) {
        expect(c.pos[i * 3 + 1], greaterThanOrEqualTo(0.02 - 1e-9));
      }
    });

    test('respeta el ángulo máximo entre tramos', () {
      final c = VerletChain(
        segmentLengths: List.filled(5, 0.2),
        radii: List.filled(6, 0.01),
        maxBend: 0.3,
        gravity: 0,
      )..layOut(Vector3(0, 2, 0), Vector3(1, 0, 0));
      // Un tirón brusco de la raíz.
      c.setRoot(0, 3, 1);
      c.step(1 / 60, LocalGround());
      for (var i = 2; i < c.count; i++) {
        final a = c.point(i - 1) - c.point(i - 2);
        final b = c.point(i) - c.point(i - 1);
        final ang = math.acos(a.normalized().dot(b.normalized()).clamp(-1, 1));
        expect(ang, lessThanOrEqualTo(0.3 + 1e-6));
      }
    });
  });

  group('IK de dos huesos (§4.3)', () {
    test('alcanza un objetivo alcanzable con error < 1 mm', () {
      final hip = Vector3(0, 1, 0);
      final target = Vector3(0.3, 0.2, 0.1);
      final knee = solveTwoBone(hip, target, 0.6, 0.5, Vector3(0, 0, 1));
      expect((knee - hip).length, closeTo(0.6, 1e-6));
      expect((target - knee).length, closeTo(0.5, 1e-3));
      // Dobla hacia el polo.
      expect(knee.z, greaterThan(0));
    });

    test('un objetivo lejano estira la pata sin NaN', () {
      final knee = solveTwoBone(
        Vector3.zero(),
        Vector3(0, -10, 0),
        0.5,
        0.5,
        Vector3(0, -1, 0),
      );
      expect(knee.x.isNaN || knee.y.isNaN || knee.z.isNaN, isFalse);
      expect(knee.y, closeTo(-0.5, 1e-3));
    });
  });

  group('Pasos planificados (§4.3)', () {
    test('el andar cambia con la velocidad', () {
      expect(StepPlanner.gaitFor(0.2, 0.5), Gait.walk);
      expect(StepPlanner.gaitFor(0.6, 0.5), Gait.trot);
      expect(StepPlanner.gaitFor(1.5, 0.5), Gait.gallop);
    });

    test('un zorro al trote nunca tiene más de 2 pies en el aire y los '
        'apoyados no se deslizan', () {
      final body = CreatureBody(_g(14));
      final speed = body.genome.legLength * 1.2; // trote
      body.desiredVelocity.setValues(0, 0, speed);
      final planted = <int, Vector3>{};
      var maxAir = 0;
      for (var i = 0; i < 600; i++) {
        body.step(1 / 60);
        maxAir = math.max(maxAir, StepPlanner.airborne(body.feet));
        for (var l = 0; l < body.feet.length; l++) {
          final f = body.feet[l];
          if (f.swinging) {
            planted.remove(l);
          } else {
            final was = planted[l];
            if (was != null) {
              expect(f.planted.distanceTo(was), lessThan(1e-9));
            }
            planted[l] = f.planted.clone();
          }
        }
      }
      expect(maxAir, lessThanOrEqualTo(2));
      expect(body.gait, Gait.trot);
      // Avanzó y sigue de pie.
      expect(body.center.z, greaterThan(speed * 10 * 0.8));
      expect(body.center.y, greaterThan(body.genome.legLength * 0.5));
    });
  });

  group('Cuerpo entero', () {
    for (final number in [12, 13, 15, 16, 17, 23, 24, 25, 26, 27]) {
      test('#$number se simula 10 s sin NaN', () {
        final ground = LocalGround(waterHeight: number >= 23 ? 3 : 0);
        final body = CreatureBody(
          _g(number),
          position: Vector3(0, number >= 23 && number != 26 ? 1.5 : 0, 0),
          ground: ground,
        );
        body.lookTarget = Vector3(2, 1, 2);
        for (var i = 0; i < 600; i++) {
          final t = i / 60;
          body.desiredVelocity.setValues(
            math.sin(t) * body.genome.size,
            0,
            math.cos(t) * body.genome.size,
          );
          body.step(1 / 60);
        }
        for (final v in body.frames) {
          expect(v.isFinite, isTrue);
        }
        expect(body.frames.length, body.joints.length * 12);
      });
    }

    test('el nivel B tiene menos articulaciones', () {
      final a = CreatureBody(_g(15));
      final b = CreatureBody(_g(15), reduced: true);
      expect(b.joints.length, lessThan(a.joints.length));
      expect(a.joints.length, lessThanOrEqualTo(64));
    });

    test('mismo resultado con cualquier ritmo de cuadros (paso fijo)', () {
      List<double> run(double frameDt) {
        final body = CreatureBody(_g(13));
        body.desiredVelocity.setValues(0.3, 0, 0.2);
        var acc = 0.0;
        for (var t = 0.0; t < 3; t += frameDt) {
          acc += frameDt;
          while (acc >= 1 / 60) {
            body.step(1 / 60);
            acc -= 1 / 60;
          }
        }
        return body.frames.sublist(0, 3);
      }

      final a = run(1 / 30), b = run(1 / 144);
      for (var i = 0; i < 3; i++) {
        expect(a[i], closeTo(b[i], 0.05));
      }
    });
  });
}
