import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _dt = 1 / 60;

/// El giro en planta más grande de un tramo de la columna respecto del
/// primero (rad): lo que el dueño veía como «el cuello da 360°». El
/// cabeceo (subir y bajar) no cuenta: lo ponen el apoyo y la flotación.
double _totalYaw(CreatureBody b) {
  final p = b.spine.pos;
  Vector3 seg(int i) =>
      Vector3(p[i * 3 + 3] - p[i * 3], 0, p[i * 3 + 5] - p[i * 3 + 2]);
  final first = seg(0);
  if (first.length2 < 1e-10) return 0;
  first.normalize();
  var worst = 0.0;
  for (var i = 1; i + 1 < b.spine.count; i++) {
    final d = seg(i);
    if (d.length2 < 1e-10) continue;
    worst = math.max(
      worst,
      math.acos(d.normalized().dot(first).clamp(-1.0, 1.0)),
    );
  }
  return worst;
}

/// `criaturas.md` §4.2.1: la columna de las de patas (cuello incluido)
/// nunca se enrosca: 60 s de giros bruscos, a pie y en agua honda, el
/// giro en planta no pasa del tope y no hay NaN.
void main() {
  final legged = [
    for (final s in codexSpecies)
      if (s.implemented && s.legCount >= 2 && s.plan != BodyPlan.bird) s,
  ];
  for (final water in [false, true]) {
    test('giros bruscos ${water ? 'en agua honda' : 'en seco'}', () {
      for (final s in legged) {
        final g = CreatureGenome(s, 3);
        final ground = LocalGround(
          waterHeight: water ? 4 * g.legLength + 1 : 0,
        );
        final b = CreatureBody(g, position: Vector3.zero(), ground: ground);
        var worst = 0.0;
        final rnd = math.Random(7);
        var yaw = 0.0;
        for (var i = 0; i < 60 * 60; i++) {
          // Cada medio segundo, otra dirección al azar (hasta media vuelta).
          if (i % 30 == 0) yaw += (rnd.nextDouble() * 2 - 1) * math.pi;
          final speed = (i ~/ 240).isEven ? 3.0 * g.size : 0.6;
          b.desiredVelocity.setValues(
            math.sin(yaw) * speed,
            0,
            math.cos(yaw) * speed,
          );
          b.lookTarget =
              b.headPosition +
              Vector3(math.sin(yaw + 2), 0.5, math.cos(yaw + 2)) * 5;
          b.step(_dt);
          worst = math.max(worst, _totalYaw(b));
        }
        for (final x in b.frames) {
          expect(x.isFinite, isTrue, reason: s.name);
        }
        expect(
          worst,
          lessThanOrEqualTo(CreatureBody.legBodyBend + 5 * math.pi / 180),
          reason: '${s.name}: ${(worst * 180 / math.pi).round()}°',
        );
      }
    });
  }
}
