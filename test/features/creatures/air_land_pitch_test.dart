import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §20.9.6: por el aire el lomo va a nivel también cayendo
/// rápido, y al posarse no cabecea. `_levelInAir` frenaba la bajada de
/// todo el cuerpo: a −9,5 u/s (picada o alas cerradas) el lomo quedaba
/// ~1 u sobre la cabeza, de nariz a −69°, y al tocar se enderezaba de golpe
/// (en el juego, Grozis cabeceó ±35° a 470°/s).
void main() {
  double pitchOf(CreatureBody b) {
    final seat = Vector3.zero(), up = Vector3.zero(), fwd = Vector3.zero();
    b.saddleFrom(b.frames, seat, up, fwd, gap: 0.05);
    return math.atan2(fwd.y, math.sqrt(fwd.x * fwd.x + fwd.z * fwd.z)) *
        180 /
        math.pi;
  }

  final mounts = <SpeciesDef>{
    for (final seed in const [7, 42, 1234])
      ...PlanetCodex.generate(seed).species.where(
        (s) =>
            s.legCount == 4 &&
            (s.glidePart == GlidePart.membrane ||
                s.glidePart == GlidePart.ribSail),
      ),
    ...classicSpecies.where((s) => s.fliesMounted).take(2),
  };

  for (final s in mounts) {
    test('${s.name}: cae a 9,5 u/s y se posa sin cabecear', () {
      final g = CreatureGenome(s, 3);
      final b = CreatureBody(g, position: Vector3.zero())
        ..ridden = true
        ..accelScale = 6;
      for (var i = 0; i < 90; i++) {
        b.step(1 / 60);
      }
      final rest = pitchOf(b);
      final seatH = MountTuning.saddleHeight(g);
      final rise = b.saddleRise(0.05);
      var r = b.saddleSpine + Vector3(0, rise + 6, 0);
      final v = Vector3(9, -9.5, 0);
      b.liftOff(Vector3(0, 6, 0));
      var landed = -1;
      var air = 0.0, rate = 0.0, last = pitchOf(b);
      for (var i = 0; i < 300; i++) {
        if (landed < 0 && r.y <= seatH) {
          landed = i;
          r.y = seatH;
          v.y = 0;
          b.airborne = false;
        }
        if (landed >= 0) v.x = math.max(0, v.x - 6 / 60);
        r += v / 60;
        final err = b.rideError(
          r - Vector3(0, landed < 0 ? rise : seatH, 0),
          Vector3(1, 0, 0),
        );
        final dv = v.clone();
        if (landed >= 0) {
          err.y = 0;
          dv.y = 0;
        }
        b.desiredVelocity.setFrom(dv + err * 6);
        b.step(1 / 60);
        final p = pitchOf(b);
        // Nariz abajo cayendo (las de cuello alto van de nariz arriba).
        if (landed < 0 && i > 30) air = math.max(air, -p);
        // Pasado el golpe (3 cuadros: la cabeza toca su tope en el aire
        // y se posa), sin vaivén.
        if (landed >= 0 && i > landed + 3) {
          rate = math.max(rate, (p - last).abs() * 60);
        }
        last = p;
      }
      // ignore: avoid_print
      print(
        '${s.name}: cayendo nariz abajo ${air.toStringAsFixed(1)}°, al posarse '
        '${rate.toStringAsFixed(0)}°/s (de pie ${rest.toStringAsFixed(1)}°)',
      );
      expect(landed, greaterThan(0));
      expect(air, lessThan(15));
      expect(rate, lessThan(200));
    });
  }
}
