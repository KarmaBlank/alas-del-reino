import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Cuánto le falta a un punto (x afuera, y arriba, desde lo alto del
/// lomo) para quedar fuera del corte, con la piel que cede.
double _clear(
  List<(double, double, double)> sec,
  double x,
  double y,
  double r,
) {
  var worst = double.infinity;
  for (final (cx, cy, cr) in sec) {
    worst = math.min(
      worst,
      math.sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - cr - r,
    );
  }
  return worst;
}

/// `criaturas.md` §7.3.7: piernas a horcajadas por geometría.
void main() {
  final mounts = [
    for (final s in codexSpecies)
      if (s.implemented &&
          s.rideable &&
          s.mount != MountKind.air &&
          s.mount != MountKind.none)
        s,
  ];

  test('la cadera y la rodilla ponen el muslo y la caña donde van', () {
    for (final s in mounts) {
      final b = CreatureBody(CreatureGenome(s, 1), position: Vector3.zero());
      final leg = TravelerBody.rideLeg(b.rideSection);
      for (final l in [leg, leg.mirror]) {
        // Como lo pone el nodo (la matriz de la rotación; `rotated` de
        // vector_math gira al revés).
        final hip = l.hip.asRotationMatrix();
        final kneeM = Quaternion.axisAngle(
          Vector3(1, 0, 0),
          l.knee,
        ).asRotationMatrix();
        final t = hip.transformed(Vector3(0, -1, 0));
        final sh = hip.transformed(kneeM.transformed(Vector3(0, -1, 0)));
        expect(t.distanceTo(l.thigh), lessThan(1e-6), reason: s.name);
        expect(sh.distanceTo(l.shin), lessThan(1e-6), reason: s.name);
        // La rodilla se dobla como rodilla (0 a 180°).
        expect(l.knee, inInclusiveRange(0, math.pi), reason: s.name);
      }
      expect(leg.mirror.thigh.x, closeTo(-leg.thigh.x, 1e-9));
    }
  });

  test('en cada montura, muslo y caña quedan fuera del cuerpo', () {
    for (final s in mounts) {
      for (final seed in [1, 2]) {
        final b = CreatureBody(
          CreatureGenome(s, seed),
          position: Vector3.zero(),
        );
        final sec = b.rideSection;
        final leg = TravelerBody.rideLeg(sec);
        const hx = TravelerBody.hipHalf, hy = TravelerBody.hipAboveBack;
        final kx = hx + leg.thigh.x * TravelerBody.thigh;
        final ky = hy + leg.thigh.y * TravelerBody.thigh;
        const give = 1 - TravelerBody.skinGive;
        var worst = double.infinity;
        for (final u in [0.6, 0.8, 1.0]) {
          worst = math.min(
            worst,
            _clear(
              sec,
              hx + (kx - hx) * u,
              hy + (ky - hy) * u,
              TravelerBody.thighRadius * give,
            ),
          );
          worst = math.min(
            worst,
            _clear(
              sec,
              kx + leg.shin.x * TravelerBody.shin * u,
              ky + leg.shin.y * TravelerBody.shin * u,
              TravelerBody.shinRadius * give,
            ),
          );
        }
        // Las anchas (oso, elefante): la caña roza el flanco, a lo más
        // 5–6 cm dentro de la piel que cede (§7.3.7).
        expect(worst, greaterThan(-0.06), reason: '${s.name} #$seed');
        // Afuera, la rodilla por fuera de la cadera; la caña baja.
        expect(leg.thigh.x, greaterThan(0), reason: s.name);
        expect(leg.shin.y, lessThan(0), reason: s.name);
      }
    }
  });
}
