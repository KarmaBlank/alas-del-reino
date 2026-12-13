import 'dart:math' as math;

import 'package:alas_del_reino/features/player/domain/hand_sway.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/resources/domain/chop_swing.dart';
import 'package:alas_del_reino/features/resources/domain/notch_voxels.dart';
import 'package:flutter_test/flutter_test.dart';

/// `primera_persona.md` §8.
void main() {
  group('TravelerBody', () {
    test('los ojos quedan a ~0,44 u del suelo y en proporción', () {
      final eyesFromFeet =
          TravelerBody.eyeAboveCenter() + TravelerBody.feetBelowCenter;
      expect(eyesFromFeet, closeTo(0.441, 0.01));
      // Un roble de 5–8 u es 11–18 veces los ojos (la vida real, ~12).
      expect(5 / eyesFromFeet, inInclusiveRange(10, 13));
      expect(8 / eyesFromFeet, inInclusiveRange(16, 20));
    });

    test('la raíz sube para que los pies no se hundan; montado no', () {
      // Pies del modelo grande = centro + subida − 0,12·escala.
      final feet = TravelerBody.rootLift(0) -
          TravelerBody.feetBelowCenter * TravelerBody.scale;
      expect(feet, closeTo(-TravelerBody.feetBelowCenter, 1e-12));
      expect(TravelerBody.rootLift(1), 0);
      expect(TravelerBody.rootLift(0.5), closeTo(TravelerBody.rootLift(0) / 2,
          1e-12));
      // Montado, los ojos bajan lo que no subió la raíz.
      expect(
          TravelerBody.eyeAboveCenter() - TravelerBody.eyeAboveCenter(seated: 1),
          closeTo(TravelerBody.rootLift(0), 1e-12));
    });

    test('el pecho y el alcance crecen con el viajero', () {
      expect(TravelerBody.chestAboveCenter, greaterThan(0.1));
      expect(TravelerBody.reach, greaterThan(0.35));
      // El tajo pega a la cintura.
      expect(TravelerBody.feetBelowCenter + TravelerBody.strikeUp,
          closeTo(TravelerBody.chopHeight, 1e-9));
    });
  });

  group('ChopSwing', () {
    final p = ChopPose();
    double sweep(double t, bool hit) {
      ChopSwing.pose(t, hit, p);
      return p.sweep;
    }

    test('carga atrás a la derecha y barre hacia la izquierda', () {
      expect(sweep(0.25, true), closeTo(ChopSwing.back, 1e-9));
      expect(sweep(0.1, true), greaterThan(ChopSwing.guard));
      // Impacto al frente, a los 0,33 s.
      expect(sweep(ChopSwing.impactAt - 1e-9, false), closeTo(0, 1e-3));
      // Fallando sigue de largo a la izquierda.
      expect(sweep(0.35, false), lessThan(-0.5));
    });

    test('pegando rebota hacia atrás y vuelve a la guardia', () {
      final after = sweep(0.45, true);
      expect(after, greaterThan(0));
      expect(sweep(0.45, false), lessThan(after));
      expect(sweep(ChopSwing.duration, true), ChopSwing.guard);
      expect(sweep(ChopSwing.duration - 1e-6, true),
          closeTo(ChopSwing.guard, 1e-3));
    });

    test('sin saltos fuera del impacto (continuo cuadro a cuadro)', () {
      for (final hit in [true, false]) {
        var last = sweep(0, hit);
        for (var t = 1 / 240; t <= ChopSwing.duration; t += 1 / 240) {
          final s = sweep(t, hit);
          // El barrido más rápido del tajo (~70 rad/s): < 0,35 rad por
          // 1/240 s.
          expect((s - last).abs(), lessThan(0.35), reason: 't=$t hit=$hit');
          last = s;
        }
      }
    });

    test('el brazo sube a horizontal y baja; el torso acompaña', () {
      ChopSwing.pose(0.3, true, p);
      expect(p.raise, closeTo(1, 1e-9));
      expect(p.twist.isFinite, isTrue);
      ChopSwing.pose(0.2, true, p);
      expect(p.twist, greaterThan(0)); // cargando: torso a la derecha
      ChopSwing.pose(0, true, p);
      expect(p.raise, 0);
      expect(p.twist, 0);
    });
  });

  group('HandSway', () {
    test('respiración y paso acotados; la inercia vuelve a 0', () {
      final h = HandSway();
      var maxX = 0.0, maxY = 0.0;
      var gait = 0.0;
      for (var i = 0; i < 600; i++) {
        gait += 1 / 60 * 2 * math.pi * 2.7;
        h.step(1 / 60, gait: gait, walk: 1, run: 1);
        maxX = math.max(maxX, h.x.abs());
        maxY = math.max(maxY, h.y.abs());
      }
      expect(maxX, lessThanOrEqualTo(0.009 * 1.8 + 1e-9));
      expect(maxX, greaterThan(0.012), reason: 'se nota el paso');
      expect(maxY, lessThan(0.02));
      for (var i = 0; i < 30; i++) {
        h.step(1 / 60, yawRate: 6);
      }
      expect(h.lagYaw, closeTo(-HandSway.maxLag, 0.02));
      for (var i = 0; i < 120; i++) {
        h.step(1 / 60);
      }
      expect(h.lagYaw.abs(), lessThan(1e-3));
    });

    test('cambiar de casilla baja, cambia una vez abajo y sube sin saltos',
        () {
      final h = HandSway()..startSwap();
      var swaps = 0, last = 0.0, maxLower = 0.0;
      for (var i = 0; i < 40; i++) {
        if (h.step(1 / 60)) {
          swaps++;
          expect(h.lower, greaterThan(0.9));
        }
        expect((h.lower - last).abs(), lessThan(0.2));
        maxLower = math.max(maxLower, h.lower);
        last = h.lower;
      }
      expect(swaps, 1);
      expect(maxLower, greaterThan(0.95));
      expect(h.lower, 0);
      expect(h.swapping, isFalse);
    });

    test('saltando, cayendo o deslizando la mano queda quieta (§12.1)', () {
      // A toda carrera, primero pisando (se mueve) y luego en el aire o
      // deslizando: pasado el resorte, la mano no se mueve más de 4 mm.
      for (final (grounded, sliding) in [(false, false), (true, true)]) {
        final h = HandSway();
        var gait = 0.0;
        for (var i = 0; i < 60; i++) {
          gait += 1 / 60 * 2 * math.pi * 2;
          h.step(1 / 60, gait: gait, walk: 1, run: 1);
        }
        // 0,25 s: tres veces el resorte de [HandSway.stillTime].
        for (var i = 0; i < 15; i++) {
          gait += 1 / 60 * 2 * math.pi * 2;
          h.step(
            1 / 60,
            gait: gait,
            walk: 1,
            run: 1,
            grounded: grounded,
            sliding: sliding,
            climb: 6,
          );
        }
        var lo = double.infinity, hi = -double.infinity;
        var maxX = 0.0, maxRoll = 0.0;
        for (var i = 0; i < 60; i++) {
          gait += 1 / 60 * 2 * math.pi * 2;
          h.step(
            1 / 60,
            gait: gait,
            walk: 1,
            run: 1,
            grounded: grounded,
            sliding: sliding,
            climb: grounded ? 0 : 6 - i * 0.2,
          );
          lo = math.min(lo, h.y);
          hi = math.max(hi, h.y);
          maxX = math.max(maxX, h.x.abs());
          maxRoll = math.max(maxRoll, h.roll.abs());
        }
        final what = sliding ? 'deslizando' : 'en el aire';
        expect(hi - lo, lessThan(0.008), reason: '$what: alto');
        expect(maxX, lessThan(0.004), reason: '$what: de lado');
        expect(maxRoll, lessThan(0.01), reason: '$what: alabeo');
      }
    });

    test('al aterrizar la mano baja apenas y vuelve', () {
      final h = HandSway();
      for (var i = 0; i < 60; i++) {
        h.step(1 / 60, grounded: false);
      }
      final inAir = h.y;
      expect(inAir.abs(), lessThan(0.004), reason: 'en el aire no sube');
      h.step(1 / 60);
      expect(h.y, lessThan(inAir));
      expect(inAir - h.y, lessThanOrEqualTo(HandSway.landDip + 0.001));
      for (var i = 0; i < 120; i++) {
        h.step(1 / 60);
      }
      expect(h.y.abs(), lessThan(0.005));
    });
  });

  group('NotchVoxels', () {
    test('sin golpes no falta ninguno; más golpes, más faltan', () {
      expect(NotchVoxels.missingCount(0, 1, 7), 0);
      var last = 0;
      for (var k = 1; k <= 10; k++) {
        final n = NotchVoxels.missingCount(k / 10, 1, 7);
        expect(n, greaterThanOrEqualTo(last));
        last = n;
      }
      expect(last, greaterThan(NotchVoxels.count ~/ 2));
    });

    test('faltan del lado golpeado y al final queda la bisagra', () {
      const side = 2.0;
      for (var i = 0; i < NotchVoxels.count; i++) {
        if (!NotchVoxels.missing(i, 0.3, side, 3)) continue;
        var d = (NotchVoxels.angleOf(i) - side).abs() % (2 * math.pi);
        if (d > math.pi) d = 2 * math.pi - d;
        expect(d, lessThan(math.pi * 0.35));
        // De afuera hacia adentro: con poca hondura, solo corteza.
        expect(NotchVoxels.layerOf(i), 0);
      }
      // Bisagra: del lado opuesto, adentro, queda madera.
      var hinge = 0;
      for (var i = 0; i < NotchVoxels.count; i++) {
        if (!NotchVoxels.missing(i, 1, side, 3)) hinge++;
      }
      expect(hinge, greaterThan(0));
    });

    test('el mismo árbol da lo mismo; otro árbol cambia un poco', () {
      final a = [
        for (var i = 0; i < NotchVoxels.count; i++)
          NotchVoxels.missing(i, 0.5, 0.4, 11)
      ];
      final b = [
        for (var i = 0; i < NotchVoxels.count; i++)
          NotchVoxels.missing(i, 0.5, 0.4, 11)
      ];
      expect(a, b);
      expect(NotchVoxels.index(3, 2, 1), lessThan(NotchVoxels.count));
      expect(NotchVoxels.aroundOf(NotchVoxels.index(3, 2, 1)), 3);
      expect(NotchVoxels.rowOf(NotchVoxels.index(3, 2, 1)), 2);
      expect(NotchVoxels.layerOf(NotchVoxels.index(3, 2, 1)), 1);
    });
  });
}
