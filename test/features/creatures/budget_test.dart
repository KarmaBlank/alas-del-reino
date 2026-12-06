import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_lod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Presupuesto de las criaturas (`criaturas.md` §10): ≤ 30 draws en la
/// escena, sombra solo a < 40 u (≤ 8), lógica ≤ 0,8 ms.

/// Una criatura de mentira: posición y fundido, como en el controlador.
class _Fake {
  _Fake(this.pos, this.cost, {this.companion = false});
  Vector3 pos;
  final int cost;
  final bool companion;
  double fade = 0;
  final LodCandidate lod = LodCandidate();
  bool get visible => fade > 0;
}

void main() {
  group('Draws y sombras (§10.2)', () {
    for (final scene in ['pradera llena', 'cardumen', 'vuelo rápido']) {
      test('$scene: nunca más de 30 draws ni 8 sombras', () {
        final r = math.Random(scene.hashCode);
        // 60 criaturas (más que las 48 activas) alrededor del origen; en
        // el cardumen, todas pegadas a la cámara.
        final spread = scene == 'cardumen' ? 25.0 : 220.0;
        final all = [
          for (var i = 0; i < 60; i++)
            _Fake(
              Vector3(
                (r.nextDouble() * 2 - 1) * spread,
                0,
                (r.nextDouble() * 2 - 1) * spread,
              ),
              r.nextDouble() < 0.4 ? 2 : 1,
            ),
          _Fake(Vector3(2, 0, 2), 2, companion: true),
        ];
        final cam = Vector3.zero();
        final speed = scene == 'vuelo rápido' ? 25.0 : 4.0;
        const dt = 1 / 60;
        var maxDraws = 0, maxShadows = 0, maxSteps = 0.0;
        for (var f = 0; f < 60 * 20; f++) {
          final t = f * dt;
          cam.setValues(math.sin(t * 0.3) * speed * 6, 0, t * speed);
          final items = <LodCandidate>[];
          for (final c in all) {
            items.add(
              c.lod
                ..distance = c.pos.distanceTo(cam)
                ..cost = c.cost
                ..priority = c.companion
                ..shownNow = c.visible,
            );
          }
          CreatureLod.select(items);
          var draws = 0, shadows = 0;
          for (final c in all) {
            final target = c.lod.draw ? 1.0 : 0.0;
            c.fade = (c.fade + (target > c.fade ? dt : -dt) / 0.5).clamp(
              0.0,
              1.0,
            );
            if (c.visible) draws += c.cost;
            if (c.visible && c.lod.shadow) {
              shadows++;
              expect(c.lod.distance, lessThan(CreatureLod.shadowOff));
            }
            // Lo que no se dibuja ni se desvanece no gasta lógica de cuerpo.
            if (c.lod.distance > CreatureLod.drawRadius + 10 && !c.companion) {
              expect(c.lod.hz, 0);
            }
          }
          // La compañera se ve siempre.
          expect(all.last.lod.draw, isTrue);
          maxDraws = math.max(maxDraws, draws);
          maxShadows = math.max(maxShadows, shadows);
          maxSteps = math.max(maxSteps, CreatureLod.stepsPerFrame(items));
          // La compañera viaja con la cámara.
          all.last.pos.setFrom(cam + Vector3(2, 0, 2));
        }
        expect(maxDraws, lessThanOrEqualTo(CreatureLod.maxDraws));
        expect(maxShadows, lessThanOrEqualTo(CreatureLod.maxShadows));
        // Solo las dibujadas (≤ 30): 8 a 60 Hz, 12 a 30 y el resto a 15,
        // más la compañera.
        expect(maxSteps, lessThanOrEqualTo(18));
      });
    }

    test('una nueva más cercana desplaza a la más lejana (con fundido)', () {
      final items = [
        for (var i = 0; i < 15; i++)
          LodCandidate(distance: 50.0 + i, cost: 2, shownNow: true),
        LodCandidate(distance: 5, cost: 2),
      ];
      CreatureLod.select(items);
      final newcomer = items.firstWhere((c) => c.distance == 5);
      final farthest = items.firstWhere((c) => c.distance == 64);
      // No cabe todavía (no se pasa de 30), pero la lejana empieza a irse.
      expect(newcomer.draw, isFalse);
      expect(farthest.draw, isFalse);
    });
  });

  group('Lógica (§10.1)', () {
    test('el peor caso cabe en 0,8 ms por cuadro', () {
      // 48 activas pegadas al jugador (lo peor): especies variadas.
      const numbers = [12, 13, 15, 16, 17, 23, 24, 25, 26, 27];
      final ground = LocalGround();
      final water = LocalGround(waterHeight: 6);
      final bodies = <CreatureBody>[];
      final items = <LodCandidate>[];
      for (var i = 0; i < 48; i++) {
        final sp = speciesByNumber(numbers[i % numbers.length])!;
        final w = sp.aquatic;
        bodies.add(
          CreatureBody(
            CreatureGenome(sp, i + 1),
            position: Vector3(i * 0.5, w ? 2 : 0, 0),
            ground: w ? water : ground,
          )..footQuery = (p) => Vector3(p.x, 0, p.z),
        );
        items.add(LodCandidate(distance: 5.0 + i * 0.5, cost: 1));
      }
      CreatureLod.select(items);
      final acc = List<double>.filled(48, 0);
      void frame(int f) {
        for (var i = 0; i < 48; i++) {
          final hz = items[i].hz;
          if (hz <= 0) continue;
          acc[i] += 1 / 60;
          while (acc[i] >= 1 / hz) {
            acc[i] -= 1 / hz;
            bodies[i].desiredVelocity.setValues(
              math.sin(f / 60 + i) * 0.6,
              0,
              0.6,
            );
            bodies[i].step(1 / hz);
          }
        }
      }

      for (var f = 0; f < 120; f++) {
        frame(f); // calienta el JIT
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
      final median = times[times.length ~/ 2] / 1000;
      // Cuerpos ≤ 0,5 ms (el resto del presupuesto es del cerebro, el suelo
      // y posar). En release corre más rápido que en el test.
      expect(median, lessThan(0.5), reason: 'mediana $median ms');
      expect(CreatureLod.stepsPerFrame(items), lessThanOrEqualTo(18));
    });
  });
}
