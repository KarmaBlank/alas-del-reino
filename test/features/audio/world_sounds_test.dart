import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/audio/domain/music/sfx_synth.dart';
import 'package:alas_del_reino/features/audio/domain/music/synth.dart';
import 'package:alas_del_reino/features/audio/domain/sfx_rules.dart';
import 'package:alas_del_reino/features/audio/domain/world_sounds.dart';
import 'package:alas_del_reino/features/fishing/domain/fishing_minigame.dart';
import 'package:flutter_test/flutter_test.dart';

/// El ave, el agua y la pesca (`docs/specs/audio.md` §10.9).
void main() {
  group('alas', () {
    List<SfxEvent> fly(WingSounds w,
        {required double seconds,
        required double rate,
        required double strength,
        double speed = 10,
        bool airborne = true,
        double distance = 3}) {
      final out = <SfxEvent>[];
      var phase = 0.0;
      for (var t = 0.0; t < seconds; t += 1 / 60) {
        phase += rate / 60;
        out.addAll(w.step(1 / 60,
            wingPhase: phase,
            strength: strength,
            airborne: airborne,
            speed: speed,
            distance: distance));
      }
      return out;
    }

    test('un golpe por cada bajada del ala al aletear fuerte', () {
      // 16 rad/s: ~2,5 aleteos por segundo (`flight_physics`).
      final e = fly(WingSounds(), seconds: 4, rate: 16, strength: 0.9);
      final flaps = e.where((x) => x.kind == SfxKind.flap).length;
      expect(flaps, inInclusiveRange(9, 11));
      expect(e.where((x) => x.kind == SfxKind.glide), isEmpty);
      // El despegue suena pleno; subiendo largo baja hasta ~la mitad.
      expect(e.last.gain, closeTo(e.first.gain * 0.5, e.first.gain * 0.1));
    });

    test('en el suelo no suena; aleteo flojo tampoco', () {
      expect(
          fly(WingSounds(), seconds: 3, rate: 16, strength: 0.9, airborne: false),
          isEmpty);
      expect(
          fly(WingSounds(), seconds: 3, rate: 2.5, strength: 0.1, speed: 2),
          isEmpty);
    });

    test('planeando rápido, el viento en las plumas cada ~3 s', () {
      final e = fly(WingSounds(), seconds: 12, rate: 2.5, strength: 0.1,
          speed: 20);
      final glides = e.where((x) => x.kind == SfxKind.glide).toList();
      expect(glides.length, inInclusiveRange(3, 5));
      expect(glides.first.length, greaterThan(1));
    });

    test('de lejos más suave, y muy lejos nada', () {
      final near = fly(WingSounds(), seconds: 2, rate: 16, strength: 1);
      final far =
          fly(WingSounds(), seconds: 2, rate: 16, strength: 1, distance: 30);
      expect(far.first.gain, lessThan(near.first.gain * 0.3));
      expect(
          fly(WingSounds(), seconds: 2, rate: 16, strength: 1, distance: 400),
          isEmpty);
    });
  });

  group('agua', () {
    test('caer de alto suena más grande que entrar nadando o salir', () {
      final fall = splash(entering: true, down: 25, distance: 2)!;
      final swim = splash(entering: true, down: 1, distance: 2)!;
      final out = splash(entering: false, down: 0, distance: 2)!;
      expect(fall.bright, 1);
      expect(swim.bright, lessThan(0.5));
      expect(out.bright, lessThan(swim.bright));
      expect(fall.gain, greaterThan(swim.gain));
      expect(swim.gain, greaterThan(out.gain));
      expect(splash(entering: true, down: 25, distance: 500), isNull);
    });
  });

  group('el grito', () {
    test('contesta con retraso; de lejos más tarde y apagado, pero se oye',
        () {
      final near = birdCall(distance: 5);
      final far = birdCall(distance: 400);
      expect(near.delay, closeTo(0.3, 0.05));
      expect(far.delay, greaterThan(near.delay + 1));
      expect(far.gain, greaterThanOrEqualTo(0.35));
      expect(far.bright, lessThan(near.bright));
    });
  });

  test('pan: a la derecha de la mirada suena a la derecha', () {
    const look = (x: 0.0, y: 0.0, z: -1.0), up = (x: 0.0, y: 1.0, z: 0.0);
    expect(panFor((x: 1, y: 0, z: 0), look, up), greaterThan(0.8));
    expect(panFor((x: -1, y: 0, z: 0), look, up), lessThan(0.2));
    expect(panFor((x: 0, y: 0, z: -1), look, up), closeTo(0.5, 1e-9));
  });

  test('la pesca avisa el lance y el corcho al cambiar de fase', () {
    final seen = <(FishPhase, FishPhase)>[];
    FishingMinigame.onPhase = (a, b) => seen.add((a, b));
    final f = FishingMinigame(() => 0.5)
      ..phase = FishPhase.charging
      ..phase = FishPhase.flying
      ..phase = FishPhase.flying
      ..phase = FishPhase.waiting;
    FishingMinigame.onPhase = null;
    expect(f.phase, FishPhase.waiting);
    expect(seen, [
      (FishPhase.idle, FishPhase.charging),
      (FishPhase.charging, FishPhase.flying),
      (FishPhase.flying, FishPhase.waiting),
    ]);
  });

  group('síntesis', () {
    (double peak, double rms) play(SfxEvent e, {double seconds = 2.5}) {
      final s = SfxSynth()..volume = 1;
      s.play(e);
      final n = (seconds * musicRate).round();
      var peak = 0.0, sum = 0.0;
      for (var done = 0; done < n; done += 1024) {
        final k = math.min(1024, n - done);
        final l = Float64List(k), r = Float64List(k);
        s.render(l, r, k);
        for (var i = 0; i < k; i++) {
          expect(l[i].isFinite && r[i].isFinite, isTrue);
          peak = math.max(peak, math.max(l[i].abs(), r[i].abs()));
          sum += l[i] * l[i] + r[i] * r[i];
        }
      }
      expect(s.voices, 0, reason: 'se termina solo');
      return (peak, math.sqrt(sum / (2 * n)));
    }

    test('ave, agua y pesca suenan, sin NaN ni pasarse', () {
      for (final e in [
        const SfxEvent(SfxKind.flap, gain: 1),
        const SfxEvent(SfxKind.flap, gain: 1, pitch: 0.7),
        const SfxEvent(SfxKind.glide, gain: 1, length: 1.8),
        const SfxEvent(SfxKind.birdCall),
        const SfxEvent(SfxKind.birdCall, bright: 0.3),
        const SfxEvent(SfxKind.splash, gain: 1.4, bright: 1),
        const SfxEvent(SfxKind.splash, gain: 0.8, bright: 0.4),
        const SfxEvent(SfxKind.splash, gain: 0.4, bright: 0.18),
        const SfxEvent(SfxKind.lineCast),
        const SfxEvent(SfxKind.bobberPlop, gain: 0.8),
      ]) {
        final (peak, rms) = play(e);
        expect(peak, inExclusiveRange(0.005, 0.5),
            reason: '${e.kind.name} ${e.bright}');
        expect(rms, greaterThan(1e-4), reason: e.kind.name);
      }
    });
  });
}
