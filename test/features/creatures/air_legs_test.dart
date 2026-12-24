import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _dt = 1 / 60;

/// Patas en el aire (`criaturas.md` §4.3.3): no hacen el paso, se
/// recogen al despegar, solo se balancean unos grados en vuelo y se
/// estiran al bajar.
void main() {
  // Una pesada, una que vuela en la pelea y una que salta lejos.
  for (final n in const [68, 70, 135, 69, 20, 67]) {
    final sp = speciesByNumber(n)!;
    test('${sp.name}: en vuelo las patas se mueven ≤ 5°', () {
      final g = CreatureGenome(sp, 1);
      final b = CreatureBody(
        g,
        position: Vector3.zero(),
        ground: LocalGround(),
      );
      for (var i = 0; i < 60; i++) {
        b.desiredVelocity.setValues(2, 0, 0);
        b.step(_dt);
      }
      b.teleport(b.center + Vector3(0, 8 * g.size + 6, 0));
      b.airborne = true;
      final lo = List.filled(b.feet.length, double.infinity);
      final hi = List.filled(b.feet.length, -double.infinity);
      // 8 s: acelera, aletea (sube y baja a 1 Hz) y gira en círculo.
      for (var i = 0; i < 480; i++) {
        final t = i * _dt;
        final v = 4 + 4 * math.min(1.0, t / 2);
        final yaw = t > 3 ? (t - 3) * 0.8 : 0.0;
        b.desiredVelocity.setValues(
          v * math.cos(yaw),
          1.5 * math.sin(2 * math.pi * t),
          v * math.sin(yaw),
        );
        b.step(_dt);
        // Pasado el recogido (0,3 s, con margen).
        if (t < 1) continue;
        expect(b.reachingGround, isFalse);
        for (var l = 0; l < b.feet.length; l++) {
          final a = b.legPitch(l);
          lo[l] = math.min(lo[l], a);
          hi[l] = math.max(hi[l], a);
        }
      }
      for (var l = 0; l < b.feet.length; l++) {
        final amp = (hi[l] - lo[l]) * 180 / math.pi;
        expect(amp, lessThanOrEqualTo(5), reason: 'pata $l: $amp°');
      }
      // Dobladas y sueltas bajo el cuerpo (dueño, 2026-12-23: estiradas
      // hacia atrás se veían «super raras»).
      final hind = b.feet.length - 1;
      expect(b.legPitch(hind) * 180 / math.pi, inInclusiveRange(-30, -5));
      for (final f in b.feet) {
        expect(f.position.distanceTo(b.center), lessThan(3 * g.size));
      }
    });
  }

  test('al bajar se estiran hacia el suelo antes de tocar', () {
    final g = CreatureGenome(speciesByNumber(68)!, 1);
    final b = CreatureBody(g, position: Vector3.zero(), ground: LocalGround());
    for (var i = 0; i < 30; i++) {
      b.step(_dt);
    }
    b.teleport(b.center + Vector3(0, 6, 0));
    b.airborne = true;
    var reachedAt = -1.0, t = 0.0;
    while (t < 10) {
      b.desiredVelocity.setValues(4, -2, 0);
      b.step(_dt);
      t += _dt;
      if (reachedAt < 0 && b.reachingGround) reachedAt = t;
      final h = b.center.y;
      if (h < g.legLength * 0.9) break;
    }
    expect(reachedAt, greaterThan(0));
    // Estiradas: la trasera ya no va hacia atrás.
    expect(b.legPitch(b.feet.length - 1) * 180 / math.pi, greaterThan(-10));
  });
}
