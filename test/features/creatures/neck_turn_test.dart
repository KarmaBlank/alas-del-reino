import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §4.5.6: el cuello tiene topes reales y el cuerpo gira
/// para seguir lo que mira. Antes, al dar la vuelta, la cabeza iba
/// directo hacia atrás y la columna se plegaba 180° sobre el cuerpo.

/// Ángulo en planta (grados, con signo) de [d] respecto del frente.
double _yawOf(CreatureBody b, Vector3 d) {
  final up = b.ground.normal;
  final t = d - up * d.dot(up);
  if (t.length2 < 1e-12) return 0;
  t.normalize();
  final f = b.forward;
  return math.atan2(up.dot(f.cross(t)), f.dot(t)) * 180 / math.pi;
}

/// El cuello (cabeza respecto del eslabón siguiente).
double _neck(CreatureBody b) =>
    _yawOf(b, b.spine.point(0) - b.spine.point(1)).abs();

/// La columna de punta a punta.
double _spine(CreatureBody b) =>
    _yawOf(b, b.spine.point(0) - b.spine.point(b.spine.count - 1)).abs();

void main() {
  final legged = codexSpecies
      .where((s) => s.plan == BodyPlan.quadruped || s.plan == BodyPlan.biped)
      .toList();

  test('hay especies con patas', () => expect(legged, isNotEmpty));

  test('dar la vuelta y zigzaguear: el cuello no se pliega', () {
    for (final s in legged) {
      final b = CreatureBody(
        CreatureGenome(s, 1),
        position: Vector3(0, 3, 0),
        ground: LocalGround(),
      );
      final sp = 2.0 * math.max(0.6, s.maxSize);
      var neck = 0.0, spine = 0.0;
      for (var i = 0; i < 60 * 9; i++) {
        final t = i / 60;
        if (t < 3) {
          b.desiredVelocity.setValues(sp, 0, 0);
        } else if (t < 6) {
          // De golpe hacia atrás.
          b.desiredVelocity.setValues(-sp, 0, 0);
        } else {
          b.desiredVelocity.setValues(0, 0, t % 1 < 0.5 ? sp : -sp);
        }
        b.step(1 / 60);
        if (t > 0.5) {
          neck = math.max(neck, _neck(b));
          spine = math.max(spine, _spine(b));
        }
      }
      // Antes: 180° en casi todas.
      expect(neck, lessThan(80), reason: '${s.name}: cuello $neck°');
      expect(spine, lessThan(90), reason: '${s.name}: columna $spine°');
    }
  });

  test('pedirle ir atrás: gira primero, no recula', () {
    final b = CreatureBody(
      CreatureGenome(speciesByNumber(15)!, 1),
      position: Vector3.zero(),
      ground: LocalGround(),
    );
    for (var i = 0; i < 120; i++) {
      b.desiredVelocity.setValues(0, 0, 2);
      b.step(1 / 60);
    }
    for (var i = 0; i < 180; i++) {
      b.desiredVelocity.setValues(0, 0, -2);
      b.step(1 / 60);
      // Nunca va hacia donde tiene la cola.
      if (b.velocity.length > 0.05) {
        expect(b.velocity.normalized().dot(b.forward), greaterThan(0.5));
      }
    }
    expect(b.forward.z, lessThan(-0.9), reason: 'terminó dada vuelta');
  });

  test('quieta, mira algo detrás: gira el cuerpo entero hacia ahí', () {
    for (final n in [12, 13, 15, 17]) {
      final b = CreatureBody(
        CreatureGenome(speciesByNumber(n)!, 1),
        position: Vector3.zero(),
        ground: LocalGround(),
      );
      for (var i = 0; i < 60; i++) {
        b.step(1 / 60);
      }
      final f0 = b.forward.clone();
      final side = Vector3(-f0.z, 0, f0.x);
      b.lookTarget = b.center + side * 4 - f0 * 3 + Vector3(0, 0.3, 0);
      for (var i = 0; i < 240; i++) {
        b.step(1 / 60);
      }
      final turned = _yawOf(b, f0).abs();
      expect(turned, greaterThan(40), reason: '#$n giró $turned°');
      // La columna giró con el cuerpo (no solo las patas).
      expect(_spine(b), lessThan(15), reason: '#$n columna');
      // Y la cabeza mira la meta, dentro de su tope.
      expect(b.lookYaw.abs(), lessThanOrEqualTo(b.lookYawMax + 1e-6));
      expect(
        _yawOf(b, b.lookTarget! - b.center).abs(),
        lessThan(b.lookYawMax * 180 / math.pi),
      );
    }
  });
}
