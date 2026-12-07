import 'package:alas_del_reino/features/loop/domain/beam_gate.dart';
import 'package:alas_del_reino/features/player/domain/crouch.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/resources/domain/pickup_feedback.dart';
import 'package:alas_del_reino/features/vegetation/domain/grass_wind.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `primera_persona.md` §10–11, `recursos.md` §2.1 y §5.9,
/// `coop_loop.md` §3.1.
void main() {
  group('Crouch', () {
    test('baja con resorte sin saltos y vuelve al soltar', () {
      final c = Crouch();
      var last = 0.0;
      for (var i = 0; i < 60; i++) {
        c.step(1 / 60, held: true, allowed: true);
        expect(c.amount - last, lessThan(0.2));
        expect(c.amount, greaterThanOrEqualTo(last));
        last = c.amount;
      }
      expect(c.amount, closeTo(1, 1e-3));
      expect(c.crouched, isTrue);
      for (var i = 0; i < 60; i++) {
        c.step(1 / 60, held: false, allowed: true);
      }
      expect(c.amount, closeTo(0, 1e-3));
      expect(c.crouched, isFalse);
    });

    test('montado o en el aire no se agacha', () {
      final c = Crouch();
      for (var i = 0; i < 60; i++) {
        c.step(1 / 60, held: true, allowed: false);
      }
      expect(c.amount, 0);
    });

    test('más bajo y más lento; con Shift no corre', () {
      final c = Crouch()..amount = 1;
      final eyes = (TravelerBody.eyeAboveCenter() +
              TravelerBody.feetBelowCenter) *
          c.eyeScale;
      expect(eyes, closeTo(0.256, 0.01));
      const walk = 2.2, run = 4.2;
      expect(c.walkScale(boost: false, walkSpeed: walk, runSpeed: run) * walk,
          closeTo(Crouch.speedFactor * walk, 1e-9));
      expect(c.walkScale(boost: true, walkSpeed: walk, runSpeed: run) * run,
          closeTo(Crouch.speedFactor * walk, 1e-9));
      // Agachado del todo, más lento que el «despacio» de las criaturas.
      expect(Crouch.speedFactor * walk, lessThan(1.6));
      final up = Crouch();
      expect(up.walkScale(boost: true, walkSpeed: walk, runSpeed: run), 1);
      expect(up.eyeScale, 1);
    });

    test('escondido solo agachado y con cubierta que llegue a los ojos', () {
      const eyes = 0.256;
      // La mata de pasto alto más chica (0,34 × 0,8).
      expect(Crouch.hidden(crouched: true, coverHeight: 0.27,
          eyeAboveFeet: eyes), isTrue);
      expect(Crouch.hidden(crouched: false, coverHeight: 0.27,
          eyeAboveFeet: eyes), isFalse);
      expect(Crouch.hidden(crouched: true, coverHeight: 0,
          eyeAboveFeet: eyes), isFalse);
      // Pasto bajo: no tapa.
      expect(Crouch.hidden(crouched: true, coverHeight: 0.12,
          eyeAboveFeet: eyes), isFalse);
      // De pie (0,44) la mata no te tapa.
      expect(Crouch.hidden(crouched: true, coverHeight: 0.27,
          eyeAboveFeet: 0.44), isFalse);
    });
  });

  group('GrassWind', () {
    test('la punta se corre a favor del viento, acotada y suave', () {
      final up = Vector3(0, 1, 0);
      final wind = Vector3(3.2, 0, 1.1);
      final out = Vector3.zero();
      final p = Vector3(12, 0, -4);
      var maxLen = 0.0;
      Vector3? last;
      for (var t = 0.0; t < 20; t += 1 / 30) {
        GrassWind.tipOffset(p, up, wind, t, out);
        expect(out.dot(up).abs(), lessThan(1e-6));
        expect(out.dot(Vector3(3.2, 0, 1.1).normalized()), greaterThan(0));
        maxLen = maxLen > out.length ? maxLen : out.length;
        if (last != null) expect((out - last).length, lessThan(0.01));
        last = out.clone();
      }
      // Como el shader: 0,8·(0,018 + 0,03 + 0,006) como mucho.
      expect(maxLen, lessThanOrEqualTo(0.8 * 0.054 + 1e-9));
    });

    test('dos matas lejanas no se mecen igual (la ola recorre el prado)', () {
      final up = Vector3(0, 1, 0), wind = Vector3(3.2, 0, 1.1);
      final a = Vector3.zero(), b = Vector3.zero();
      GrassWind.tipOffset(Vector3(0, 0, 0), up, wind, 3, a);
      GrassWind.tipOffset(Vector3(9, 0, 3), up, wind, 3, b);
      expect((a - b).length, greaterThan(1e-4));
    });
  });

  group('PickupFlight', () {
    final from = Vector3(1, 0, 0), to = Vector3(0, 0.3, 0.2);
    final up = Vector3(0, 1, 0);
    final out = Vector3.zero();

    test('sale de donde estaba, llega a la mano y va en arco', () {
      PickupFlight.position(0, from, to, up, out);
      expect((out - from).length, lessThan(1e-9));
      PickupFlight.position(PickupFlight.duration, from, to, up, out);
      expect((out - to).length, lessThan(1e-9));
      PickupFlight.position(PickupFlight.duration / 2, from, to, up, out);
      final straight = from + (to - from) * 0.5;
      expect(out.y, greaterThan(straight.y - 0.2));
      expect(PickupFlight.done(PickupFlight.duration), isTrue);
      expect(PickupFlight.done(0.1), isFalse);
    });

    test('crece al despegar y se achica al llegar, sin saltos', () {
      expect(PickupFlight.scale(0), closeTo(1, 1e-9));
      expect(PickupFlight.scale(0.05), greaterThan(1));
      expect(PickupFlight.scale(PickupFlight.duration), lessThan(0.2));
      var last = PickupFlight.scale(0);
      for (var t = 0.0; t <= PickupFlight.duration; t += 1 / 240) {
        final s = PickupFlight.scale(t);
        expect((s - last).abs(), lessThan(0.05), reason: 't=$t');
        last = s;
      }
    });
  });

  group('GrabGesture', () {
    test('se estira, cierra cuando llega el objeto y vuelve', () {
      expect(GrabGesture.reach(-1), 0);
      expect(GrabGesture.reach(0), 0);
      expect(GrabGesture.reach(GrabGesture.closeAt), closeTo(1, 1e-9));
      expect(GrabGesture.reach(GrabGesture.duration), 0);
      expect(GrabGesture.close(0.05), 0);
      expect(GrabGesture.close(GrabGesture.closeAt), greaterThan(0.9));
      expect(GrabGesture.close(GrabGesture.duration), 0);
      // El objeto llega con la mano cerrándose.
      expect((PickupFlight.duration - GrabGesture.closeAt).abs(),
          lessThan(0.05));
    });
  });

  group('BeamGate', () {
    final base = Vector3(0, 100, 0);

    test('cruzar el rayo volando lo larga; al lado o abajo, no', () {
      expect(BeamGate.crossed(base, Vector3(-10, 130, 0), Vector3(10, 130, 0)),
          isTrue);
      expect(BeamGate.crossed(base, Vector3(-10, 130, 8), Vector3(10, 130, 8)),
          isFalse);
      // Caminando junto al pedestal.
      expect(BeamGate.crossed(base, Vector3(-2, 101, 0), Vector3(2, 101, 0)),
          isFalse);
      // Más arriba del rayo.
      expect(BeamGate.crossed(base, Vector3(-3, 260, 0), Vector3(3, 260, 0)),
          isFalse);
    });

    test('distancia al eje para rearmarlo', () {
      expect(BeamGate.offAxis(base, Vector3(3, 150, 4)), closeTo(5, 1e-9));
    });
  });
}
