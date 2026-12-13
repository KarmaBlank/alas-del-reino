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
    /// [ground] s en el suelo y luego [seconds] s en el aire con la fuerza
    /// [strength] (o la de [strengthAt]) y el ala a [rate] rad/s.
    List<(double, SfxEvent)> fly(WingSounds w,
        {required double seconds,
        double rate = 16,
        double strength = 0.9,
        double Function(double t)? strengthAt,
        double speed = 10,
        double ground = 0.5,
        double distance = 3}) {
      final out = <(double, SfxEvent)>[];
      var phase = 0.0;
      for (var t = 0.0; t < ground + seconds; t += 1 / 60) {
        final air = t >= ground;
        phase += (air ? rate : 0) / 60;
        for (final e in w.step(1 / 60,
            wingPhase: phase,
            strength: air ? (strengthAt?.call(t - ground) ?? strength) : 0,
            airborne: air,
            speed: air ? speed : 0,
            distance: distance)) {
          out.add((t - ground, e));
        }
      }
      return out;
    }

    int flaps(List<(double, SfxEvent)> e) =>
        e.where((x) => x.$2.kind == SfxKind.flap).length;

    test('al despegar, solo los primeros golpes; después, viento suave', () {
      final e = fly(WingSounds(), seconds: 12);
      expect(flaps(e), WingSounds.takeoffBeats);
      expect(e.where((x) => x.$2.kind == SfxKind.flap).last.$1,
          lessThan(1.5));
      final wind = e.where((x) => x.$2.kind == SfxKind.glide).toList();
      expect(wind.length, inInclusiveRange(2, 5));
      // Aleteando seguido, el viento es más suave que al planear.
      final glide = fly(WingSounds(), seconds: 12, rate: 2.5, strength: 0.1)
          .where((x) => x.$2.kind == SfxKind.glide);
      expect(wind.first.$2.gain, lessThan(glide.first.$2.gain));
    });

    test('al volver a subir tras planear, un par de golpes', () {
      // 3 s aleteando, 4 s planeando y otros 3 s aleteando.
      final e = fly(WingSounds(),
          seconds: 10, strengthAt: (t) => t < 3 || t > 7 ? 0.9 : 0.1);
      expect(flaps(e), WingSounds.takeoffBeats + WingSounds.climbBeats);
      // Un toque para sostenerse poco después de otro: nada nuevo.
      final taps = fly(WingSounds(),
          seconds: 20, strengthAt: (t) => (t % 1.5) < 0.6 ? 0.9 : 0.1);
      expect(flaps(taps), WingSounds.takeoffBeats);
    });

    test('cada golpe varía un poco de tono y volumen', () {
      final e = fly(WingSounds(seed: 7), seconds: 2)
          .where((x) => x.$2.kind == SfxKind.flap)
          .map((x) => x.$2)
          .toList();
      expect(e.map((x) => x.pitch).toSet().length, e.length);
      expect(e.map((x) => x.gain).toSet().length, e.length);
      for (final x in e) {
        expect(x.pitch, inInclusiveRange(0.93, 1.07));
      }
    });

    test('en el suelo no suena; aleteo flojo y lento tampoco', () {
      expect(fly(WingSounds(), seconds: 0, ground: 3), isEmpty);
      expect(fly(WingSounds(), seconds: 3, rate: 2.5, strength: 0.1, speed: 2),
          isEmpty);
    });

    test('planeando rápido, el viento en las plumas cada ~3 s', () {
      final e = fly(WingSounds(), seconds: 12, rate: 2.5, strength: 0.1,
          speed: 20);
      final glides = e.where((x) => x.$2.kind == SfxKind.glide).toList();
      expect(glides.length, inInclusiveRange(3, 5));
      expect(glides.first.$2.length, greaterThan(1));
    });

    test('de lejos más suave, y muy lejos nada', () {
      final near = fly(WingSounds(), seconds: 2, strength: 1);
      final far = fly(WingSounds(), seconds: 2, strength: 1, distance: 30);
      expect(far.first.$2.gain, lessThan(near.first.$2.gain * 0.3));
      expect(fly(WingSounds(), seconds: 2, strength: 1, distance: 400),
          isEmpty);
    });

    test('60 s de crucero sobre el agua: nunca pasa de −30 dBFS', () {
      // Sostenerse sobre el agua: un toque cada 0,7 s, a 15 u/s, con la
      // cámara a 4 u (pedido del dueño, 2026-12-10).
      final w = WingSounds();
      final s = SfxSynth()..volume = 1;
      var phase = 0.0;
      var peakCruise = 0.0, peakAll = 0.0;
      const block = 735; // 1/60 s
      for (var f = 0; f < 62 * 60; f++) {
        final t = f / 60;
        final air = t >= 0.5;
        final tap = air && ((t - 0.5) % 0.7) < 0.35;
        phase += (air ? (tap ? 16 : 2.5) : 0) / 60;
        for (final e in w.step(1 / 60,
            wingPhase: phase,
            strength: tap ? 0.9 : 0.1,
            airborne: air,
            speed: air ? 15 : 0,
            distance: 4)) {
          s.play(e);
        }
        final l = Float64List(block), r = Float64List(block);
        s.render(l, r, block);
        for (var i = 0; i < block; i++) {
          final a = math.max(l[i].abs(), r[i].abs());
          peakAll = math.max(peakAll, a);
          if (t > 3) peakCruise = math.max(peakCruise, a);
        }
      }
      double db(double x) => 20 * math.log(x) / math.ln10;
      expect(db(peakCruise), lessThan(-30));
      expect(peakCruise, greaterThan(0), reason: 'el viento suave se oye');
      // El despegue, unos 9 dB por debajo de antes (≈ −21 dBFS).
      expect(db(peakAll), lessThan(-29));
    });
  });

  test('dos chapuzones seguidos del mismo cuerpo no se pisan', () {
    final g = SplashGate();
    expect(g.step(1 / 60, true), isTrue);
    expect(g.step(0.2, true), isFalse);
    expect(g.step(0.2, false), isFalse);
    expect(g.step(0.3, true), isTrue);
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

    test('el plop del pez (§10.9.5): suave, más bajo que el corcho', () {
      double db(double x) => 20 * math.log(x) / math.ln10;
      final (cork, _) = play(const SfxEvent(SfxKind.bobberPlop, gain: 0.8));
      final big = fishPlop(size: 1, distance: 0)!;
      final small = fishPlop(size: 0.3, distance: 0)!;
      final (pb, rb) = play(big);
      final (ps, _) = play(small);
      expect(rb, greaterThan(1e-4));
      expect(pb, lessThan(cork), reason: 'chill: bajo el corcho');
      // §10.11: 9 dB más bajo que antes (era −30…−20,5).
      expect(db(pb), inInclusiveRange(-38, -28));
      expect(ps, lessThan(pb * 0.7), reason: 'la sombra que sube, finita');
    });
  });

  group('peces a la vista (§10.9.5)', () {
    test('el plop se oye cerca y casi nada lejos', () {
      final near = fishPlop(size: 1, distance: 2)!;
      final mid = fishPlop(size: 1, distance: 14)!;
      expect(near.kind, SfxKind.fishPlop);
      expect(mid.gain, lessThan(near.gain * 0.6));
      expect(fishPlop(size: 1, distance: 70), isNull);
      expect(fishPlop(size: 0.3, distance: 2)!.gain, lessThan(near.gain));
      // La sombra que sube, solo cerca.
      expect(fishPlop(size: 0.3, distance: 18), isNull);
      expect(fishPlop(size: 0.3, distance: 8), isNotNull);
      expect(fishPlop(size: 1, distance: 18), isNotNull);
    });
  });
}
