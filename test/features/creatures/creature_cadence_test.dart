import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/leg_ik.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _dt = 1 / 60;

/// Lo medido corriendo derecho a [speed] u/s, después de 3 s.
({double cycles, double speed, double flight, int maxUp}) _run(
  CreatureGenome g,
  double speed,
) {
  final b = CreatureBody(g, position: Vector3.zero(), ground: LocalGround());
  final pl = b.planner!;
  int t0 = 0;
  var x0 = 0.0, air = 0, n = 0, maxUp = 0;
  const warm = 3 * 60, meas = 6 * 60;
  for (var i = 0; i < warm + meas; i++) {
    b.desiredVelocity.setValues(0, 0, speed);
    b.lookTarget = b.headPosition + Vector3(0, 0, 5);
    b.step(_dt);
    if (i == warm) {
      t0 = pl.touchdowns;
      x0 = b.center.z;
    }
    if (i > warm) {
      final up = b.feet.where((f) => f.swinging).length;
      maxUp = math.max(maxUp, up);
      if (up == b.feet.length) air++;
      n++;
    }
  }
  for (final x in b.frames) {
    expect(x.isFinite, isTrue, reason: g.species.name);
  }
  return (
    cycles: (pl.touchdowns - t0) / b.feet.length / (meas * _dt),
    speed: (b.center.z - x0) / (meas * _dt),
    flight: air / n,
    maxUp: maxUp,
  );
}

/// Correr no es caminar rápido (`criaturas.md` §4.3.1): la rapidez sale de
/// la zancada; la cadencia sube a lo más 20–30 % con el doble de rapidez.
void main() {
  final legged = [
    for (final s in codexSpecies)
      if (s.implemented &&
          s.legCount >= 2 &&
          s.plan != BodyPlan.bird &&
          !s.aquatic)
        s,
  ];

  test('la regla: al doble de rapidez, la cadencia × 1,2–1,3', () {
    final p = StepPlanner(legCount: 4, legLength: 1);
    for (final v in [1.0, 1.5, 2.5]) {
      expect(p.cyclesFor(2 * v) / p.cyclesFor(v), inInclusiveRange(1.2, 1.3));
      expect(p.strideFor(2 * v) / p.strideFor(v), greaterThan(1.5));
    }
    // Continua en el borde del paso.
    expect(p.cyclesFor(0.8001), closeTo(p.cyclesFor(0.8), 1e-3));
  });

  test('en el cuerpo: medida, cadencia contenida y zancada larga', () {
    final lines = <String>[];
    for (final s in legged) {
      final g = CreatureGenome(s, 3);
      final t = MountTuning.forGenome(g);
      // La rapidez de correr montada (o 3 largos de pata por segundo).
      final run = t?.runSpeed ?? 3 * g.legLength;
      final half = _run(g, run / 2), full = _run(g, run);
      final ratio = full.cycles / half.cycles;
      lines.add(
        '${s.name} (pata ${g.legLength.toStringAsFixed(2)}): ${half.speed.toStringAsFixed(1)}→'
        '${full.speed.toStringAsFixed(1)} u/s, '
        '${half.cycles.toStringAsFixed(2)}→${full.cycles.toStringAsFixed(2)} '
        'ciclos/s (×${ratio.toStringAsFixed(2)}), en el aire '
        '${(full.flight * 100).round()} %',
      );
      expect(
        ratio,
        lessThan(1.4 * full.speed / (2 * half.speed)),
        reason: lines.last,
      );
      // Nunca más de ~3 ciclos por segundo (6 pasos por pata y segundo era
      // el «pasito, pasito» del dueño).
      expect(full.cycles, lessThan(9), reason: lines.last);
    }
    // ignore: avoid_print
    print(lines.join('\n'));
  });

  test('al galope, las de cuatro patas tienen fase en el aire', () {
    for (final s in legged.where((s) => s.legCount == 4)) {
      final g = CreatureGenome(s, 3);
      final r = _run(g, 3.2 * g.legLength);
      expect(r.flight, greaterThan(0.04), reason: s.name);
    }
  });
}
