import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/follow_unstuck.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'creature_solids_test.dart' show solidsOf;

/// `criaturas.md` §7.2: la compañera que te sigue no se queda trabada
/// contra algo sólido: rodea, salta y, al final, aparece a tu lado.
void main() {
  const dt = 0.1;

  /// Pasos hasta la primera acción distinta de `none`, sin avanzar.
  (UnstuckAction, double) until(FollowUnstuck u, {double d = 5}) {
    for (var t = 0.0; t < 20; t += dt) {
      final a = u.step(dt, d, moving: true);
      if (a != UnstuckAction.none) return (a, t + dt);
    }
    return (UnstuckAction.none, double.infinity);
  }

  test('sin avanzar: a los 3 s rodea, luego salta, luego aparece', () {
    final u = FollowUnstuck();
    final (a1, t1) = until(u);
    expect(a1, UnstuckAction.detour);
    expect(t1, closeTo(FollowUnstuck.stuckTime, 0.15));
    expect(u.detourSide, isNot(0));
    final (a2, _) = until(u);
    expect(a2, UnstuckAction.hop);
    expect(u.hopping, isTrue);
    final (a3, _) = until(u);
    expect(a3, UnstuckAction.reappear);
    expect(u.tries, 0);
  });

  test('si avanza, no pasa nada; si llega, vuelve a empezar', () {
    final u = FollowUnstuck();
    var d = 30.0;
    for (var t = 0.0; t < 10; t += dt) {
      d -= 0.2;
      expect(u.step(dt, d, moving: true), UnstuckAction.none);
    }
    final (a, _) = until(u, d: d);
    expect(a, UnstuckAction.detour);
    u.step(dt, 0.5, moving: true);
    expect(u.tries, 0);
    expect(u.detourSide, 0);
  });

  test('quieta (no quiere moverse) no cuenta como trabada', () {
    final u = FollowUnstuck();
    for (var t = 0.0; t < 10; t += dt) {
      expect(u.step(dt, 5, moving: false), UnstuckAction.none);
    }
  });

  test('rodeando va abierta 75°, cada vez del otro lado', () {
    final u = FollowUnstuck();
    final up = Vector3(0, 1, 0), to = Vector3(5, 0, 0);
    expect(u.steer(to, up).x, closeTo(1, 1e-9));
    until(u);
    final s1 = u.steer(to, up);
    expect(math.acos(s1.x), closeTo(FollowUnstuck.detourAngle, 1e-6));
    // Termina el rodeo, avanza y se vuelve a trabar: el otro lado.
    for (var t = 0.0; t < 2; t += dt) {
      u.step(dt, 5 - t, moving: true);
    }
    u.step(dt, 1.5, moving: true);
    final (a, _) = until(u, d: 1.5);
    expect(a, UnstuckAction.detour);
    expect(u.steer(to, up).z.sign, -s1.z.sign);
  });

  test('con el cuerpo: detrás de una pared corta, llega a su puesto', () {
    // Una pared de 3 u de ancho, de frente, entre ella y su puesto.
    final w = solidsOf([
      Obstacle(Vector3(3, 0.3, 0), Vector3(0, 0, 1), 0.3, halfLength: 1.5),
    ]);
    final s = codexSpecies.firstWhere((s) => s.mount == MountKind.land);
    final b = CreatureBody(
      CreatureGenome(s, 1),
      position: Vector3(0, 1, 0),
      heading: Vector3(1, 0, 0),
      ground: LocalGround(),
    );
    final goal = Vector3(8, 0, 0);
    final u = FollowUnstuck();
    final up = Vector3(0, 1, 0);
    var acts = <UnstuckAction>[];
    var reached = false;
    final sp = 2.0 * math.max(0.6, s.maxSize);
    var brain = 0.0;
    for (var i = 0; i < 60 * 30 && !reached; i++) {
      b.solids = u.hopping ? null : w.push;
      brain += 1 / 60;
      if (brain >= dt) {
        brain = 0;
        final to = goal - b.center
          ..y = 0;
        final a = u.step(dt, to.length, moving: true);
        if (a != UnstuckAction.none) acts.add(a);
        if (a == UnstuckAction.reappear) {
          // El controlador la trae con el fundido (aquí: llegó).
          reached = true;
          break;
        }
        b.desiredVelocity.setFrom(u.steer(to, up) * sp);
      }
      b.step(1 / 60);
      final flat = goal - b.center
        ..y = 0;
      if (flat.length < 1.5) reached = true;
    }
    expect(reached, isTrue, reason: 'acciones: $acts');
    expect(acts, isNot(contains(UnstuckAction.reappear)));
  });
}
