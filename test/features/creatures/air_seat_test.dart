import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_lod.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:alas_del_reino/features/flight/domain/fixed_step.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §20.9.6: picando, la silla dibujada va bajo el jinete
/// dibujado, a 60 y a 25 FPS. Se arma el cuadro como en el juego: el
/// jinete a 120 Hz interpolado, el controlador una vez por cuadro (resorte
/// en la silla, `_carry`), el cuerpo a 60 Hz interpolado y luego
/// `seatFramesAt` (`_seatRider`). Sin él, la silla quedaba a 0,42 u a 60
/// FPS y a 0,92 a 25 (Caballo alado, el jinete se corre hasta 0,89).
void main() {
  // Plano 1 s, luego pica a −40° y acelera a 4 u/s² hasta 17,5 u/s.
  Vector3 vel(double t) {
    if (t < 1) return Vector3(6, 0, 0);
    final k = math.min(1.0, (t - 1) / 0.5);
    final pitch = -0.7 * k;
    final speed = math.min(17.5, 6 + 4 * (t - 1));
    return Vector3(math.cos(pitch), math.sin(pitch), 0) * speed;
  }

  ({double lag, double seat}) dive(SpeciesDef s, double fps, bool fix) {
    final g = CreatureGenome(s, 3);
    const gap = 0.05;
    final b = CreatureBody(g, position: Vector3.zero())
      ..ridden = true
      ..accelScale = 6;
    for (var i = 0; i < 30; i++) {
      b.step(1 / 60);
    }
    b.liftOff(Vector3(0, 60, 0));
    final shown = Float64List(b.frames.length);
    final seat = Vector3.zero(), up = Vector3.zero(), fwd = Vector3.zero();
    b.saddleFrom(b.frames, seat, up, fwd, gap: gap);
    var r = seat.clone(), prev = r.clone();
    final rider = FixedStep(), body = StepClock(7);
    var t = 0.0, sim = 0.0, lag = 0.0, worst = 0.0;
    for (var f = 0; f < (5 * fps).round(); f++) {
      final dt = 1 / fps;
      t += dt;
      for (var i = rider.advance(dt); i > 0; i--) {
        prev = r.clone();
        sim += rider.step;
        r += vel(sim) * rider.step;
      }
      final draw = prev + (r - prev) * rider.alpha;
      final err = b.rideError(
        r - Vector3(0, b.saddleRise(gap), 0),
        Vector3(1, 0, 0),
      );
      b.desiredVelocity.setFrom(vel(sim) + err * 6);
      for (var i = body.advance(dt, 60); i > 0; i--) {
        b.step(1 / 60);
      }
      b.interpolatedFrames(body.alpha, shown);
      final moved = fix
          ? b.seatFramesAt(shown, draw, gap: gap, most: 1.5 * g.size)
          : 0.0;
      b.saddleFrom(shown, seat, up, fwd, gap: gap);
      if (t > 1) {
        lag = math.max(lag, moved);
        worst = math.max(worst, seat.distanceTo(draw));
      }
    }
    return (lag: lag, seat: worst);
  }

  final all = [...classicSpecies, ...PlanetCodex.generate(1234).species];
  final mounts = [
    for (final n in const ['Caballo alado', 'Grifo'])
      all.firstWhere((s) => s.name == n),
    all.firstWhere((s) => s.legCount == 4 && s.glidePart == GlidePart.membrane),
  ];

  test('sin el arreglo, a 25 FPS la silla se iba (lo que se arregla)', () {
    final caballo = dive(mounts.first, 25, false);
    expect(caballo.seat, greaterThan(0.6 * 0.6 * 1.48));
  });

  for (final s in mounts) {
    for (final fps in const [60.0, 25.0]) {
      test('${s.name} a $fps FPS: picando, la silla bajo el jinete', () {
        final size = CreatureGenome(s, 3).size;
        final r = dive(s, fps, true);
        // ignore: avoid_print
        print(
          '${s.name} $fps FPS: corre el dibujo ${r.lag.toStringAsFixed(2)} u, '
          'silla a ${r.seat.toStringAsFixed(3)} u',
        );
        expect(r.seat, lessThan(0.02));
        // El tope no muerde: el dibujo nunca va más de 1,5 × tamaño.
        expect(r.lag, lessThan(1.5 * size));
      });
    }
  }

  test('ya en el suelo, el corrimiento se apaga en ~0,25 s', () {
    final b = CreatureBody(
      CreatureGenome(mounts.first, 3),
      position: Vector3.zero(),
    );
    final f = Float64List.fromList(b.frames);
    final seat = Vector3.zero(), up = Vector3.zero(), fwd = Vector3.zero();
    b.saddleFrom(f, seat, up, fwd);
    b.seatFramesAt(f, seat + Vector3(0.5, 0, 0));
    var last = 0.5;
    for (var i = 0; i < 20; i++) {
      final g = Float64List.fromList(b.frames);
      b.fadeSeatFrames(g, 1 / 60);
      final s2 = Vector3.zero();
      b.saddleFrom(g, s2, up, fwd);
      final now = s2.distanceTo(seat);
      expect(now, lessThan(last + 1e-9));
      last = now;
    }
    expect(last, lessThan(0.5 * 0.05));
  });
}
