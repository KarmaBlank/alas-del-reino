import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Calidad del movimiento (`criaturas.md` §4.9): el mismo cuidado que las
/// aves en cada plan de cuerpo. Nada de saltos, nada bajo el suelo y, en
/// el agua, el cuerpo siempre casi horizontal.

CreatureGenome _g(int number, [int seed = 1]) =>
    CreatureGenome(speciesByNumber(number)!, seed);

const _dt = 1 / 60;

/// Ángulo (grados) de cada tramo de la columna con la horizontal y
/// cuánto queda la cola por encima de la cabeza.
({double maxTilt, double tailOverHead}) _waterPose(CreatureBody b) {
  final s = b.spine;
  final up = b.ground.normal;
  var maxTilt = 0.0;
  for (var i = 1; i < s.count; i++) {
    final d = s.point(i) - s.point(i - 1);
    final len = d.length;
    if (len < 1e-6) continue;
    final sinA = (d.dot(up) / len).abs().clamp(0.0, 1.0);
    maxTilt = math.max(maxTilt, math.asin(sinA) * 180 / math.pi);
  }
  final head = s.point(0).dot(up);
  final tail = s.point(s.count - 1).dot(up);
  return (maxTilt: maxTilt, tailOverHead: tail - head);
}

/// Revisa un cuadro: todo finito, nada bajo el suelo y ninguna
/// articulación salta más de lo que puede avanzar en un paso.
class _Checker {
  _Checker(this.body) : _last = List.of(body.frames);
  final CreatureBody body;
  List<double> _last;
  double maxJump = 0, maxLegJump = 0, minHeight = double.infinity;

  void check() {
    final f = body.frames;
    final g = body.ground;
    for (final v in f) {
      expect(v.isFinite, isTrue);
    }
    for (var j = 0; j < body.joints.length; j++) {
      final o = j * 12;
      final dx = f[o] - _last[o], dy = f[o + 1] - _last[o + 1];
      final dz = f[o + 2] - _last[o + 2];
      final d = math.sqrt(dx * dx + dy * dy + dz * dz);
      final kind = body.joints[j].kind;
      if (kind == JointKind.thigh || kind == JointKind.shin) {
        maxLegJump = math.max(maxLegJump, d);
      } else {
        maxJump = math.max(maxJump, d);
      }
      minHeight = math.min(minHeight, g.heightOf(f[o], f[o + 1], f[o + 2]));
    }
    for (final foot in body.feet) {
      final p = foot.position;
      minHeight = math.min(minHeight, g.heightOf(p.x, p.y, p.z));
    }
    _last = List.of(f);
  }
}

void main() {
  group('En el agua: siempre casi horizontal (§4.4)', () {
    for (final number in [23, 24, 25, 27]) {
      test('#$number nada 30 s con órdenes muy verticales', () {
        final ground = LocalGround(waterHeight: 8);
        final body = CreatureBody(
          _g(number),
          position: Vector3(0, 3, 0),
          ground: ground,
        );
        final size = body.genome.size;
        var worstTilt = 0.0, worstTail = -double.infinity;
        for (var i = 0; i < 30 * 60; i++) {
          final t = i / 60;
          // Huir hacia arriba, bajar en picada, girar: lo que pide el
          // cerebro cuando el jugador está en la orilla.
          final vUp = (t % 6 < 3 ? 1.0 : -1.0) * 2.5 * size;
          body.desiredVelocity.setValues(
            math.sin(t * 0.7) * 1.5 * size,
            vUp,
            math.cos(t * 0.7) * 1.5 * size,
          );
          body.lookTarget = body.headPosition + Vector3(0, t % 4 < 2 ? 5 : -5, 1);
          body.step(_dt);
          if (t < 2) continue; // se acomoda
          final pose = _waterPose(body);
          worstTilt = math.max(worstTilt, pose.maxTilt);
          worstTail = math.max(worstTail, pose.tailOverHead);
        }
        expect(worstTilt, lessThan(20), reason: 'inclinación máx $worstTilt°');
        expect(
          worstTail,
          lessThan(0.05 * size),
          reason: 'cola sobre la cabeza: $worstTail',
        );
      });
    }
  });

  group('Estable en cada plan de cuerpo (§4.9)', () {
    // Bípedo, cuadrúpedos, pez, mantas, serpiente y la tortuga anfibia.
    const planes = {
      12: 'bípedo',
      13: 'cuadrúpedo',
      15: 'cuadrúpedo de nueve colas',
      17: 'cuadrúpedo grande',
      23: 'pez',
      24: 'manta',
      26: 'tortuga',
      27: 'serpiente',
    };
    for (final MapEntry(key: number, value: name) in planes.entries) {
      final species = speciesByNumber(number)!;
      final swims = species.plan == BodyPlan.fish ||
          species.plan == BodyPlan.manta ||
          species.plan == BodyPlan.serpent;

      CreatureBody make() => CreatureBody(
        _g(number),
        position: Vector3(0, swims ? 2 : 0, 0),
        ground: LocalGround(waterHeight: swims ? 6 : 0),
      );

      test('$name (#$number) en reposo: quieto y respirando', () {
        final body = make();
        for (var i = 0; i < 60; i++) {
          body.step(_dt);
        }
        final check = _Checker(body);
        final start = body.center;
        for (var i = 0; i < 8 * 60; i++) {
          body.step(_dt);
          check.check();
        }
        final size = body.genome.size;
        expect(body.center.distanceTo(start), lessThan(0.15 * size));
        expect(check.maxJump, lessThan(0.02 * size + 0.01));
        expect(check.maxLegJump, lessThan(0.02 * size + 0.01));
        expect(check.minHeight, greaterThan(-0.005));
      });

      test('$name (#$number) ${swims ? 'nadando' : 'caminando'} 12 s: '
          'sin saltos ni atravesar el suelo', () {
        final body = make();
        final size = body.genome.size;
        for (var i = 0; i < 60; i++) {
          body.step(_dt);
        }
        final check = _Checker(body);
        var maxSpeed = 0.0;
        for (var i = 0; i < 12 * 60; i++) {
          final t = i / 60;
          // Arranca, gira, acelera y frena de golpe.
          final s = (t % 4 < 3 ? 1.0 : 0.0) * (t < 6 ? 0.8 : 2.2) * size;
          body.desiredVelocity.setValues(
            math.sin(t * 0.5) * s,
            0,
            math.cos(t * 0.5) * s,
          );
          body.lookTarget = Vector3(math.sin(t) * 5, 1, 5);
          body.step(_dt);
          check.check();
          maxSpeed = math.max(maxSpeed, body.velocity.length);
        }
        // Ninguna articulación salta más que unas veces lo que el cuerpo
        // avanza en un paso.
        expect(
          check.maxJump,
          lessThan((maxSpeed * _dt) * 3 + 0.03 * size),
          reason: 'salto máx ${check.maxJump}',
        );
        // Una pata en el aire va más rápido que el cuerpo (el paso dura
        // menos que el apoyo), pero tampoco salta. Girando en el lugar
        // (§4.5.6) la cadera se mueve además hasta `pivotTop` × la pata.
        expect(
          check.maxLegJump,
          lessThan(
            (maxSpeed * _dt) * 6 +
                0.03 * size +
                CreatureBody.pivotTop * _dt * body.genome.legLength,
          ),
          reason: 'salto de pata máx ${check.maxLegJump}',
        );
        expect(check.minHeight, greaterThan(-0.005));
        // Las colas no se disparan: quedan a su largo del cuerpo.
        for (final tail in body.tails) {
          expect(tail.measuredLength(), lessThan(tail.restLength * 1.05));
        }
      });
    }
  });
}
