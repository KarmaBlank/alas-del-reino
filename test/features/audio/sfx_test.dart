import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/audio/domain/music/sfx_synth.dart';
import 'package:alas_del_reino/features/audio/domain/music/synth.dart';
import 'package:alas_del_reino/features/audio/domain/music_director.dart';
import 'package:alas_del_reino/features/audio/domain/sfx_rules.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/sky/domain/breeze.dart';
import 'package:alas_del_reino/features/sky/domain/wind_wisps.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Efectos y música más sutil (`docs/specs/audio.md` §10).
void main() {
  group('suelo', () {
    test('según bioma, agua y nieve', () {
      Surface s(Biome b, {bool sea = false, double c = 0.3}) =>
          SfxRules.surface(b, r: c, g: c, b: c, underSea: sea);
      expect(s(Biome.meadow), Surface.grass);
      expect(s(Biome.dryGrass), Surface.grass);
      expect(s(Biome.beach), Surface.sand);
      expect(s(Biome.rock), Surface.rock);
      expect(s(Biome.cliffs), Surface.rock);
      expect(s(Biome.forest), Surface.dirt);
      expect(s(Biome.swamp), Surface.dirt);
      expect(s(Biome.meadow, sea: true), Surface.water);
      expect(s(Biome.shallowSea), Surface.water);
      // El color de la nieve manda sobre el bioma.
      expect(s(Biome.rock, c: 0.9), Surface.snow);
      expect(s(Biome.tundra, c: 0.9), Surface.snow);
    });

    test('roce: fuerte con hierba alta, suave en pradera, nada en roca', () {
      expect(SfxRules.brush(tallPlants: true, surface: Surface.dirt), 0.9);
      expect(SfxRules.brush(tallPlants: false, surface: Surface.grass),
          inExclusiveRange(0, 0.9));
      expect(SfxRules.brush(tallPlants: false, surface: Surface.rock), 0);
    });
  });

  group('zancada', () {
    test('dos pasos por ciclo, con la cadencia del viajero', () {
      final c = StepClock();
      var steps = 0;
      // 10 s caminando a 2 u/s: 1,6 ciclos/s → 32 pasos.
      for (var k = 0; k < 600; k++) {
        steps += c.advance(1 / 60, SfxRules.travelerCycles(2), moving: true);
      }
      expect(steps, inInclusiveRange(31, 33));
    });

    test('quieto o en el aire no pisa; al arrancar el paso llega pronto',
        () {
      final c = StepClock();
      for (var k = 0; k < 120; k++) {
        expect(c.advance(1 / 60, 3, moving: false), 0);
      }
      var t = 0.0;
      while (c.advance(1 / 60, SfxRules.travelerCycles(2), moving: true) == 0) {
        t += 1 / 60;
      }
      expect(t, lessThan(0.25));
    });

    test('alterna los pies', () {
      final c = StepClock();
      final feet = <int>[];
      for (var k = 0; k < 300; k++) {
        if (c.advance(1 / 60, 1, moving: true) > 0) feet.add(c.foot);
      }
      for (var i = 1; i < feet.length; i++) {
        expect(feet[i], isNot(feet[i - 1]));
      }
    });
  });

  group('coloso', () {
    test('más suave cuanto más lejos, se calla lejos y llega con retraso',
        () {
      final near = SfxRules.colossusStep(10, 1)!;
      final mid = SfxRules.colossusStep(80, 1)!;
      final far = SfxRules.colossusStep(400, 1)!;
      expect(near.gain, greaterThan(mid.gain));
      expect(mid.gain, greaterThan(far.gain));
      expect(far.bright, lessThan(near.bright));
      expect(SfxRules.colossusStep(700, 1), isNull);
      // Uno más grande se oye más lejos y más grave.
      expect(SfxRules.colossusStep(700, 2), isNotNull);
      expect(SfxRules.colossusStep(50, 2)!.pitch, lessThan(near.pitch));
      expect(mid.delay, closeTo(80 / 340, 1e-9));
    });
  });

  group('mensajes', () {
    test('ida y vuelta, y basura descartada', () {
      const e = SfxEvent(SfxKind.step,
          surface: Surface.snow, gain: 0.7, pan: 0.3, pitch: 0.8, delay: 0.1);
      final b = SfxEvent.fromList(e.toList())!;
      expect(b.kind, SfxKind.step);
      expect(b.surface, Surface.snow);
      expect(b.gain, closeTo(0.7, 1e-9));
      expect(b.delay, closeTo(0.1, 1e-9));
      expect(SfxEvent.fromList(const [99, 0, 1, 0.5, 1, 0, 1, 0]), isNull);
      expect(SfxEvent.fromList(const [0, 0, 'x']), isNull);
    });
  });

  group('síntesis', () {
    (double peak, double rms, int firstSound) play(SfxEvent e,
        {double seconds = 2.5}) {
      final s = SfxSynth()..volume = 1;
      s.play(e);
      final n = (seconds * musicRate).round();
      final l = Float64List(n), r = Float64List(n);
      for (var done = 0; done < n; done += 1024) {
        final k = math.min(1024, n - done);
        final bl = Float64List(k), br = Float64List(k);
        s.render(bl, br, k);
        l.setRange(done, done + k, bl);
        r.setRange(done, done + k, br);
      }
      var peak = 0.0, sum = 0.0, first = -1;
      for (var i = 0; i < n; i++) {
        expect(l[i].isFinite && r[i].isFinite, isTrue);
        final a = math.max(l[i].abs(), r[i].abs());
        if (first < 0 && a > 1e-4) first = i;
        peak = math.max(peak, a);
        sum += l[i] * l[i] + r[i] * r[i];
      }
      expect(s.voices, 0, reason: 'se termina solo');
      return (peak, math.sqrt(sum / (2 * n)), first);
    }

    test('cada paso suena, sin NaN ni pasarse', () {
      for (final surface in Surface.values) {
        final (peak, rms, _) =
            play(SfxEvent(SfxKind.step, surface: surface, gain: 1.2));
        expect(peak, inExclusiveRange(0.01, 0.9), reason: surface.name);
        expect(rms, greaterThan(1e-4), reason: surface.name);
      }
    });

    test('roce, soplo, recoger y coloso suenan sin pasarse', () {
      for (final e in [
        const SfxEvent(SfxKind.brush, gain: 0.9),
        const SfxEvent(SfxKind.whoosh, gain: 1, length: 3, pan: 0.15),
        const SfxEvent(SfxKind.pickup),
        SfxRules.colossusStep(5, 2)!,
      ]) {
        final (peak, rms, _) = play(e, seconds: 4);
        expect(peak, inExclusiveRange(0.005, 0.95), reason: e.kind.name);
        expect(rms, greaterThan(1e-4), reason: e.kind.name);
      }
    });

    test('los del combate suenan cortos y sin pasarse (§10.8.1)', () {
      for (final k in [
        SfxKind.swish,
        SfxKind.hitFlesh,
        SfxKind.hitHard,
        SfxKind.hitWet,
        SfxKind.clang,
        SfxKind.parry,
        SfxKind.cloth,
        SfxKind.bowString,
        SfxKind.spellFire,
        SfxKind.spellIce,
        SfxKind.spellZap,
        SfxKind.spellEarth,
        SfxKind.spellWater,
        SfxKind.spellHeal,
        SfxKind.spellWind,
        SfxKind.hurt,
        SfxKind.pant,
        SfxKind.thump,
      ]) {
        for (final pitch in [0.7, 1.0, 1.3]) {
          final (peak, rms, _) =
              play(SfxEvent(k, gain: 1.2, pitch: pitch), seconds: 1.2);
          expect(peak, inExclusiveRange(0.005, 0.5), reason: k.name);
          expect(rms, greaterThan(1e-4), reason: k.name);
        }
      }
    });

    test('el retraso se respeta y el volumen en 0 calla', () {
      final (_, _, first) =
          play(const SfxEvent(SfxKind.pickup, delay: 0.5), seconds: 1.5);
      expect(first / musicRate, inInclusiveRange(0.5, 0.52));
      final s = SfxSynth()..volume = 0;
      s.play(const SfxEvent(SfxKind.pickup));
      final l = Float64List(2048), r = Float64List(2048);
      s.render(l, r, 2048);
      expect(l.every((x) => x == 0), isTrue);
    });

    test('tope de efectos a la vez', () {
      final s = SfxSynth();
      for (var k = 0; k < 40; k++) {
        s.play(const SfxEvent(SfxKind.colossus));
      }
      expect(s.voices, SfxSynth.maxVoices);
    });

    test('el mezclador los suma con el volumen de ambiente', () {
      final m = MusicMixer({'a': MusicTheme.day.piece})..volume = 0;
      m.sfx.play(const SfxEvent(SfxKind.step, gain: 1.2));
      final out = Int16List(2 * 2048);
      m.render(out, 2048);
      expect(out.any((x) => x != 0), isTrue);
    });
  });

  group('hilos de viento', () {
    test('avisan cuando un hilo empieza a verse, con su vida', () {
      final w = WindWisps();
      final births = <double>[];
      // Desde que empieza una brisa (§9.5), cuando nacen.
      final (t0, _) = Breeze.window(0);
      for (var k = 0; k < 600; k++) {
        w.update(t0 + k / 60, Vector3(0, 0, 12500), Vector3(3.2, 0, 1.1));
        births.addAll(w.takeBirths());
      }
      // 10 s con 8 hilos de 2,6–4,4 s.
      expect(births.length, inInclusiveRange(6, 40));
      for (final life in births) {
        expect(life, inInclusiveRange(2.6, 4.4));
      }
      expect(w.takeBirths(), isEmpty);
    });
  });

  group('música más sutil', () {
    test('más baja y con silencios más largos', () {
      expect(20 * math.log(musicTargetRms) / math.ln10, closeTo(-27, 0.1));
      final gaps = {
        MusicTheme.day: (14.0, 30.0),
        MusicTheme.night: (20.0, 40.0),
        MusicTheme.flight: (8.0, 18.0),
        MusicTheme.forest: (16.0, 34.0),
        MusicTheme.shrine: (7.0, 16.0),
      };
      for (final e in gaps.entries) {
        final p = e.key.piece();
        expect((p.gapMin, p.gapMax), e.value, reason: e.key.name);
        expect((p.startMin, p.startMax), (4.0, 9.0), reason: e.key.name);
      }
    });
  });
}
