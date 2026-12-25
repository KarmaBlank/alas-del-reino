import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §20.9.6: montada en una ladera, la columna va atada al
/// rumbo. Suelta, solo seguía a la cabeza: la silla se corría ladera
/// abajo, el resorte del jinete empujaba la cabeza hacia atrás y la cadena
/// se plegaba como un remolque en reversa. Grozis daba vueltas en el lugar
/// (rumbo hasta 180°, cabeceo hasta 1682°/s en 40°).
void main() {
  const radius = 12500.0;
  final mounts = <SpeciesDef>{
    for (final seed in const [7, 42, 1234])
      ...PlanetCodex.generate(seed).species.where(
            (s) =>
                s.legCount == 4 &&
                (s.glidePart == GlidePart.membrane ||
                    s.glidePart == GlidePart.ribSail),
          ),
    ...classicSpecies.where((s) => s.fliesMounted).take(1),
  };

  for (final fps in const [60, 25]) {
    for (final deg in const [0.0, 20.0, 40.0]) {
      for (final walk in const [0.0, 1.5]) {
        test(
            '$fps FPS, ladera de $deg°, ${walk == 0 ? 'quieta' : 'andando'}: '
            'no gira en el lugar', () {
          final a = deg * math.pi / 180;
          // Plano que sube hacia +x; el jinete mira a lo largo (+z).
          final n = Vector3(-math.sin(a), math.cos(a), 0);
          final base = Vector3(0, radius, 0);
          final up = Vector3(0, 1, 0);
          final fwd = Vector3(0, 0, 1);
          Vector3 onGround(Vector3 p) =>
              Vector3(p.x, base.y + math.tan(a) * (p.x - base.x), p.z);
          final out = StringBuffer();
          for (final s in mounts) {
            final g = CreatureGenome(s, 3);
            final b = CreatureBody(
              g,
              position: base.clone(),
              ground: LocalGround(point: base.clone(), normal: n),
            )
              ..ridden = true
              ..accelScale = 6;
            var target = onGround(b.saddleSpine);
            var yawMax = 0.0, rate = 0.0, miss = 0.0;
            double? last;
            final dt = 1 / fps;
            var acc = 0.0;
            for (var i = 0; i < fps * 4; i++) {
              final v = fwd * walk;
              target = onGround(target + v * dt);
              // Como `CreatureController._carry`: el error en planta.
              final err = b.rideError(target, fwd)..y = 0;
              b
                ..desiredVelocity.setFrom(v + err * 6)
                ..faceTarget = b.center + fwd * 10
                ..lookTarget = b.headPosition + fwd * 5
                ..gesture = BodyGesture.stand;
              acc += dt;
              while (acc >= 1 / 60 - 1e-9) {
                b.step(1 / 60);
                acc -= 1 / 60;
              }
              final p = Vector3.zero(), u = Vector3.zero(), f = Vector3.zero();
              b.saddleFrom(b.frames, p, u, f, gap: 0.05);
              final yaw = math.atan2(f.x, f.z) * 180 / math.pi;
              final pitch =
                  math.asin(f.dot(up).clamp(-1.0, 1.0)) * 180 / math.pi;
              if (i > fps) {
                yawMax = math.max(yawMax, yaw.abs());
                if (last != null) {
                  rate = math.max(rate, (pitch - last).abs() / dt);
                }
                final d = b.saddleSpine - target
                  ..y = 0;
                miss = math.max(miss, d.length);
              }
              last = pitch;
            }
            out.writeln(
              '  ${s.name}: rumbo ${yawMax.toStringAsFixed(0)}°, cabeceo '
              '${rate.toStringAsFixed(0)}°/s, silla a ${miss.toStringAsFixed(2)} u',
            );
            expect(yawMax, lessThan(40), reason: s.name);
            expect(rate, lessThan(60), reason: s.name);
            expect(miss, lessThan(0.15), reason: s.name);
          }
          // ignore: avoid_print
          print('$fps FPS, ladera $deg°, anda $walk\n$out');
        });
      }
    }
  }
}
