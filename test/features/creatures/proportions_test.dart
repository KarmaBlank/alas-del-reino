import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §4.3.1 (hombros), §4.5.3 (ojos) y §4.5.4 (cuello).
void main() {
  final species = [
    for (final s in codexSpecies)
      if (s.implemented && s.plan != BodyPlan.bird) s,
  ];
  final quads = [
    for (final s in species)
      if (s.legCount == 4) s,
  ];

  test('ojos hundidos: el globo asoma poco y la cuenca menos', () {
    for (final s in species) {
      final g = CreatureGenome(s, 1);
      for (final side in [-1.0, 1.0]) {
        final e = CreatureBody.eyeSpot(g, 1, side);
        final out = (e.center - e.onSkull).dot(e.normal) + e.radius;
        expect(
          out,
          lessThanOrEqualTo(0.35 * e.radius + 1e-9),
          reason: '${s.name}: el globo asoma ${out / e.radius} radios',
        );
        // La cuenca asoma menos que el ojo (no lo tapa) y su aro, sobre el
        // cráneo, es apenas más ancho que el del ojo.
        final socket = -CreatureBody.socketSink + CreatureBody.socketScale;
        expect(socket, lessThan(1 - CreatureBody.eyeSink));
        double ring(double sink, double rad) =>
            math.sqrt(math.max(0, rad * rad - sink * sink));
        expect(
          ring(CreatureBody.socketSink, CreatureBody.socketScale),
          greaterThanOrEqualTo(ring(CreatureBody.eyeSink, 1)),
        );
        // El párpado tapa la parte de arriba del globo, no el centro.
        expect(
          CreatureBody.lidRise - CreatureBody.lidHeight,
          inInclusiveRange(0.1, 0.4),
        );
      }
    }
  });

  test('las pupilas miran al frente y al mismo lado (no virolas)', () {
    final g = CreatureGenome(speciesByNumber(17)!, 1);
    final l = CreatureBody.eyeSpot(g, 1, -1).gaze;
    final r = CreatureBody.eyeSpot(g, 1, 1).gaze;
    expect(l.z, greaterThan(0.85));
    expect(r.z, greaterThan(0.85));
    final apart = math.acos(l.dot(r).clamp(-1.0, 1.0));
    expect(apart, lessThan(40 * math.pi / 180));
  });

  test('la cabeza nunca gira más allá del cuello, ni da la vuelta', () {
    for (final s in [species.first, ...quads.take(4)]) {
      final b = CreatureBody(CreatureGenome(s, 2), position: Vector3.zero());
      var maxYaw = 0.0;
      // El objetivo da dos vueltas completas alrededor, y luego salta de
      // un lado al otro por detrás.
      for (var i = 0; i < 60 * 8; i++) {
        final a = i / (60 * 8) * 4 * math.pi;
        b.lookTarget = b.center + Vector3(math.sin(a), 0.2, math.cos(a)) * 5;
        b.step(1 / 60);
        maxYaw = math.max(maxYaw, b.lookYaw.abs());
        expect(b.lookPitch.abs(), lessThanOrEqualTo(1.4));
      }
      expect(maxYaw, lessThanOrEqualTo(b.lookYawMax + 1e-9), reason: s.name);
      double last = b.lookYaw;
      for (var i = 0; i < 120; i++) {
        final side = (i ~/ 20).isEven ? 0.05 : -0.05;
        b.lookTarget = b.center + Vector3(side, 0, -5);
        b.step(1 / 60);
        // Paso a paso, sin saltos (no cruza la nuca de golpe): como
        // mucho 360°/s (`combate.md` §4.6.1).
        expect(
          (b.lookYaw - last).abs(),
          lessThanOrEqualTo(CreatureBody.lookMaxSpeed / 60 + 1e-9),
        );
        last = b.lookYaw;
        expect(b.lookYaw.abs(), lessThanOrEqualTo(b.lookYawMax + 1e-9));
      }
    }
  });

  test('hombros detrás del cuello, lejos del anca y al ancho del pecho', () {
    expect(quads, isNotEmpty);
    for (final s in quads) {
      final g = CreatureGenome(s, 1);
      final b = CreatureBody(g, position: Vector3.zero());
      final n = b.spine.count;
      final len = g.spineLength;
      final at = b.legAnchors;
      final shoulder = at[0] / (n - 1) * len;
      final hip = at[2] / (n - 1) * len;
      // Detrás de la cabeza, salvo en las cabezonas de cuerpo corto,
      // donde manda el tope del 42 % del largo.
      expect(
        shoulder,
        greaterThanOrEqualTo(math.min(b.headRadius * 1.2, len * 0.42) - 1e-9),
        reason: '${s.name}: hombro dentro de la cabeza',
      );
      expect(shoulder / len, inInclusiveRange(0.2 - 1e-9, 0.42 + 1e-9));
      expect(
        (hip - shoulder) / len,
        greaterThanOrEqualTo(0.55),
        reason: '${s.name}: patas apiñadas',
      );
      var chest = 0.0;
      for (var i = 0; i <= n ~/ 2; i++) {
        chest = math.max(chest, b.spine.radii[i]);
      }
      expect(b.legSpread[0], closeTo(CreatureBody.shoulderWidth * chest, 1e-9));
      // Más cuello, hombros más atrás.
      if (s.neckLength > 0.3) {
        expect(shoulder / len, greaterThan(0.25), reason: s.name);
      }
    }
  });

  test('las patas siguen sosteniendo: el lomo no toca el suelo', () {
    for (final s in quads.take(5)) {
      final b = CreatureBody(CreatureGenome(s, 3), position: Vector3.zero());
      for (var i = 0; i < 240; i++) {
        b.desiredVelocity.setValues(0, 0, i < 120 ? 0.6 : 0);
        b.step(1 / 60);
      }
      expect(b.center.y, greaterThan(b.genome.legLength * 0.4), reason: s.name);
    }
  });
}
