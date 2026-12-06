import 'dart:typed_data';

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_lod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Costo por cuadro de las criaturas (`criaturas.md` §10.3): reparto de
/// los pasos entre cuadros y un micro-benchmark del cuerpo con la
/// selección de LOD real.
void main() {
  test('las lejanas no dan el paso todas en el mismo cuadro', () {
    final clocks = [for (var i = 0; i < 30; i++) StepClock(mixSeed(i, 77))];
    final perFrame = <int>[];
    for (var f = 0; f < 600; f++) {
      var n = 0;
      for (final c in clocks) {
        n += c.advance(1 / 60, 15);
      }
      perFrame.add(n);
    }
    perFrame.sort();
    final total = perFrame.fold(0, (a, b) => a + b);
    expect(total / 600, closeTo(30 * 15 / 60, 0.1));
    // Sin desfase serían 30 en un cuadro y 0 en los otros tres.
    expect(perFrame.last, lessThanOrEqualTo(14));
    expect(perFrame[(600 * 0.95).floor()], lessThanOrEqualTo(12));
  });

  test('el reloj no se espiraliza y se queda quieto a 0 Hz', () {
    final c = StepClock(5);
    expect(c.advance(1.0, 60), 4);
    expect(c.acc, lessThan(1 / 60));
    expect(c.advance(1 / 60, 0), 0);
    expect(c.alpha, 1);
  });

  test('30 criaturas variadas: pasos y poses por cuadro (p95)', () {
    final species = [
      for (final s in codexSpecies)
        if (s.implemented && s.plan != BodyPlan.bird) s,
    ];
    final bodies = <CreatureBody>[];
    final lods = <LodCandidate>[];
    final clocks = <StepClock>[];
    final shown = <Float64List>[];
    for (var i = 0; i < 30; i++) {
      final s = species[(i * 37) % species.length];
      final b = CreatureBody(CreatureGenome(s, i), position: Vector3.zero());
      bodies.add(b);
      // De 4 a 110 u: casi todas cerca, como en un prado lleno.
      lods.add(LodCandidate(distance: 4 + i * 3.6));
      clocks.add(StepClock(mixSeed(i, 3)));
      shown.add(Float64List(b.frames.length));
    }
    CreatureLod.select(lods);
    void frame(int f) {
      for (var i = 0; i < bodies.length; i++) {
        final b = bodies[i];
        b.desiredVelocity.setValues(0, 0, (f ~/ 90 + i).isEven ? 0 : 0.8);
        final hz = lods[i].hz;
        final n = clocks[i].advance(1 / 60, hz);
        for (var k = 0; k < n; k++) {
          b.step(1 / hz);
        }
        // Como la presentación: > 30 Hz cada cuadro; si no, al dar paso.
        if (hz > 30 || n > 0) {
          b.interpolatedFrames(hz > 30 ? clocks[i].alpha : 1, shown[i]);
        }
      }
    }

    for (var f = 0; f < 240; f++) {
      frame(f); // calentar el JIT
    }
    final times = <int>[];
    final sw = Stopwatch();
    for (var f = 0; f < 600; f++) {
      sw
        ..reset()
        ..start();
      frame(f);
      sw.stop();
      times.add(sw.elapsedMicroseconds);
    }
    times.sort();
    final p50 = times[300] / 1000, p95 = times[570] / 1000;
    final steps = CreatureLod.stepsPerFrame(lods);
    // ignore: avoid_print
    print(
      'criaturas: ${steps.toStringAsFixed(1)} pasos/cuadro, '
      'p50 ${p50.toStringAsFixed(3)} ms, p95 ${p95.toStringAsFixed(3)} ms '
      '(JIT de prueba; en release es menos)',
    );
    expect(steps, lessThanOrEqualTo(17.5));
    // Holgado: la prueba corre en JIT y con otras cosas en la PC.
    expect(p95, lessThan(3.0));
  });
}
