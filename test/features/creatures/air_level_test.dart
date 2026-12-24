import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Planeando sobre lomas (`criaturas.md` §4.3.4): el cuerpo va a nivel y
/// no copia el terreno de abajo; de un salto pasa al aire sin que los
/// pies busquen el suelo.
void main() {
  // Lomas de ±0,8 u cada ~5 u.
  Vector3 hill(Vector3 p) => Vector3(
      p.x, 0.8 * math.sin(p.x * 1.2) * math.cos(p.z * 1.2 + 0.7), p.z);
  LocalGround fit(Vector3 p, double reach) =>
      LocalGround.fit(p, hill, up: Vector3(0, 1, 0), reach: reach);

  for (final s in [
    for (final s in PlanetCodex.generate(42).species)
      if (s.wings && s.rideable) s,
  ]) {
    test('${s.name}: a nivel sobre lomas y pies junto al cuerpo', () {
      final g = CreatureGenome(s, 1);
      final b = CreatureBody(g, position: hill(Vector3.zero()))
        ..groundSource = fit
        ..footQuery = hill
        ..ridden = true
        ..accelScale = 6;
      for (var i = 0; i < 60; i++) {
        b.desiredVelocity.setValues(5, 0, 0);
        b.step(1 / 60);
      }
      var rest = 0.0;
      for (final f in b.feet) {
        rest = math.max(rest, f.position.distanceTo(b.center));
      }
      // Su postura de pie en llano: el lomo de algunas ya va inclinado.
      final flat = CreatureBody(g, position: Vector3.zero())..ridden = true;
      for (var i = 0; i < 60; i++) {
        flat.step(1 / 60);
      }
      final seat = Vector3.zero(), up = Vector3.zero(), fwd = Vector3.zero();
      flat.saddleFrom(flat.frames, seat, up, fwd, gap: 0);
      final still = math.acos(up.y.clamp(-1.0, 1.0));
      // Salta: el cuerpo sigue abajo y se dibuja subido.
      for (var i = 1; i <= 20; i++) {
        b.lift = i * 0.1;
        b.step(1 / 60);
      }
      b.liftOff(Vector3(0, 25, 0));
      var tilt = 0.0, shake = 0.0, far = 0.0;
      Vector3? prev;
      for (var i = 0; i < 300; i++) {
        b.desiredVelocity.setValues(9, -1.2, 0);
        b.step(1 / 60);
        for (final f in b.feet) {
          far = math.max(far, f.position.distanceTo(b.center));
        }
        b.saddleFrom(b.frames, seat, up, fwd, gap: 0);
        if (i > 60) {
          tilt = math.max(tilt, math.acos(up.y.clamp(-1.0, 1.0)));
          if (prev != null) shake = math.max(shake, up.distanceTo(prev));
        }
        prev = up.clone();
      }
      const deg = 180 / math.pi;
      // ignore: avoid_print
      print('${s.name}: inclinación ${(tilt * deg).toStringAsFixed(1)}° · '
          'sacudida ${(shake * deg * 60).toStringAsFixed(0)}°/s · '
          'pies ${(far / rest).toStringAsFixed(2)}×');
      expect((tilt - still) * deg, lessThan(8));
      expect(shake * deg * 60, lessThan(20));
      expect(far, lessThan(rest * 1.6));
      // Al bajar vuelve a sentir el suelo real.
      b.airborne = false;
      b.step(1 / 60);
      expect(b.ground.normal.dot(Vector3(0, 1, 0)), lessThan(1 - 1e-6));
    });
  }
}
