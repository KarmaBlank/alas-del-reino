import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/leg_ik.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _dt = 1 / 60;

CreatureBody _body(int n) => CreatureBody(
  CreatureGenome(speciesByNumber(n)!, 3),
  position: Vector3.zero(),
);

Vector3 _jointPos(CreatureBody b, int j) =>
    Vector3(b.frames[j * 12], b.frames[j * 12 + 1], b.frames[j * 12 + 2]);

Vector3 _jointY(CreatureBody b, int j) =>
    Vector3(b.frames[j * 12 + 6], b.frames[j * 12 + 7], b.frames[j * 12 + 8]);

void main() {
  group('Animación con peso (criaturas.md §4.5)', () {
    test('al arrancar el anca baja; al frenar baja el pecho', () {
      final b = _body(17);
      for (var i = 0; i < 60; i++) {
        b.step(_dt);
      }
      final n = b.spine.count;
      double pitch() => b.spine.point(0).y - b.spine.point(n - 1).y;
      final rest = pitch();
      var start = rest;
      for (var i = 0; i < 30; i++) {
        b.desiredVelocity.setValues(0, 0, 2.5 * b.genome.size);
        b.step(_dt);
        if (i == 25) start = pitch();
      }
      for (var i = 0; i < 120; i++) {
        b.desiredVelocity.setValues(0, 0, 2.5 * b.genome.size);
        b.step(_dt);
      }
      var brake = rest;
      for (var i = 0; i < 20; i++) {
        b.desiredVelocity.setZero();
        b.step(_dt);
        if (i == 12) brake = pitch();
      }
      expect(start, greaterThan(brake), reason: 'arranca $start, frena $brake');
    });

    test('se inclina hacia dentro de la curva', () {
      final b = _body(17);
      for (var i = 0; i < 4 * 60; i++) {
        final t = i * _dt;
        // Curva hacia la derecha (+X) a buena velocidad.
        final v = 2.5 * b.genome.size;
        b.desiredVelocity.setValues(
          math.sin(t * 0.8) * v,
          0,
          math.cos(t * 0.8) * v,
        );
        b.step(_dt);
      }
      expect(b.bank, greaterThan(0.03));
      // El eje Y del lomo se inclina hacia la derecha del cuerpo.
      final mid = b.spine.count ~/ 2;
      final right = Vector3(0, 1, 0).cross(b.forward)..normalize();
      expect(_jointY(b, mid).dot(right), greaterThan(0.02));
    });

    test('las orejas se van atrás al correr y vuelven en reposo', () {
      final b = _body(13);
      final ears = [
        for (var j = 0; j < b.joints.length; j++)
          if (b.joints[j].kind == JointKind.ear) j,
      ];
      expect(ears, hasLength(2));
      final head = b.joints.indexWhere((j) => j.kind == JointKind.head);
      double tilt() {
        // Cuánto se echa atrás la oreja respecto de la cabeza.
        final ey = _jointY(b, ears[0]),
            hz = Vector3(
              b.frames[head * 12 + 9],
              b.frames[head * 12 + 10],
              b.frames[head * 12 + 11],
            );
        return -ey.dot(hz);
      }

      for (var i = 0; i < 60; i++) {
        b.step(_dt);
      }
      final calm = tilt();
      for (var i = 0; i < 90; i++) {
        b.desiredVelocity.setValues(0, 0, 3 * b.genome.size);
        b.step(_dt);
      }
      expect(tilt(), greaterThan(calm + 0.05));
      expect(
        _jointPos(b, ears[0]).distanceTo(_jointPos(b, head)),
        lessThan(b.genome.size),
      );
    });

    test('en reposo mira alrededor sin que nadie se lo pida', () {
      final b = _body(13);
      final dirs = <String>{};
      for (var i = 0; i < 12 * 60; i++) {
        b.step(_dt);
        if (i % 60 == 0) {
          final h = b.joints.indexWhere((j) => j.kind == JointKind.head);
          dirs.add(b.frames[h * 12 + 9].toStringAsFixed(1));
        }
      }
      expect(dirs.length, greaterThan(2));
    });

    test('al llevarte montado, el lomo sube y baja con los pasos', () {
      final b = _body(15);
      var lo = 0.0, hi = 0.0;
      for (var i = 0; i < 4 * 60; i++) {
        b.desiredVelocity.setValues(0, 0, 2 * b.genome.size);
        b.step(_dt);
        if (i > 60) {
          lo = math.min(lo, b.riderBob);
          hi = math.max(hi, b.riderBob);
        }
      }
      expect(hi - lo, greaterThan(0.002 * b.genome.size));
      expect(lo, greaterThan(-0.1 * b.genome.size), reason: 'suave');
    });

    test('los andares no saltan de uno a otro en el borde', () {
      const leg = 1.0;
      expect(StepPlanner.gaitFor(0.81, leg), Gait.trot);
      // Ya trotando, a 0,78 sigue trotando; caminando, a 0,82 sigue igual.
      expect(StepPlanner.gaitFor(0.78, leg, Gait.trot), Gait.trot);
      expect(StepPlanner.gaitFor(0.82, leg, Gait.walk), Gait.walk);
      expect(StepPlanner.gaitFor(0.7, leg, Gait.trot), Gait.walk);
      expect(StepPlanner.gaitFor(1.75, leg, Gait.gallop), Gait.gallop);
    });
  });
}
