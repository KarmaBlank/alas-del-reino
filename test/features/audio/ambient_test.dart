import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/audio/domain/ambient_director.dart';
import 'package:alas_del_reino/features/audio/domain/music/ambient_synth.dart';
import 'package:alas_del_reino/features/audio/domain/music/synth.dart';
import 'package:alas_del_reino/features/audio/domain/music_director.dart';
import 'package:flutter_test/flutter_test.dart';

/// Ambiente sintetizado: viento, ráfagas, hojas y nube (`audio.md` §9).
void main() {
  group('director', () {
    AmbientLevels lv(AmbientContext c) => AmbientDirector.levels(c);

    test('en calma, casi silencio; el viento llega con la brisa', () {
      final calm = lv(const AmbientContext());
      final breeze = lv(const AmbientContext(breeze: 1));
      expect(calm.wind, lessThan(0.05));
      expect(breeze.wind, greaterThan(0.35));
      // Caminar no sopla; volar rápido, sí.
      expect(lv(const AmbientContext(speed: 6)).wind, lessThan(0.1));
      expect(lv(const AmbientContext(speed: 30)).wind, greaterThan(0.75));
      // La brisa en lo alto sopla más.
      expect(lv(const AmbientContext(heightAboveGround: 150, breeze: 1)).wind,
          greaterThan(breeze.wind));
      expect(lv(const AmbientContext(heightAboveGround: 150, speed: 30, breeze: 1))
          .wind, 1);
      expect(breeze.gust, greaterThan(calm.gust));
    });

    test('con tormenta, más presente pero sutil', () {
      final calm = lv(const AmbientContext());
      final storm = lv(const AmbientContext(windBase: 1));
      final stormGust = lv(const AmbientContext(windBase: 1, breeze: 1));
      expect(storm.wind, greaterThan(calm.wind * 3));
      expect(storm.wind, lessThan(lv(const AmbientContext(breeze: 1)).wind));
      expect(stormGust.wind, greaterThan(lv(const AmbientContext(breeze: 1)).wind));
      expect(stormGust.wind, lessThan(1));
    });

    test('hojas solo de día, en bosque y cerca del suelo; con la brisa', () {
      const f = AmbientContext(forest: true, breeze: 1);
      expect(lv(f).leaves, greaterThan(0.5));
      expect(lv(const AmbientContext(forest: true)).leaves, lessThan(0.1));
      expect(lv(const AmbientContext(breeze: 1)).leaves, 0);
      expect(lv(const AmbientContext(
              forest: true, breeze: 1, heightAboveGround: 25))
          .leaves, 0);
      expect(lv(const AmbientContext(forest: true, breeze: 1, daylight: 0.05))
          .leaves, 0);
    });

    test('de noche, más quieto; en la nube, apagado', () {
      const day = AmbientContext(heightAboveGround: 60, breeze: 1);
      const night =
          AmbientContext(heightAboveGround: 60, breeze: 1, daylight: 0);
      expect(lv(night).wind, closeTo(lv(day).wind * 0.6, 1e-9));
      expect(lv(night).gust, closeTo(lv(day).gust * 0.5, 1e-9));
      const cloud = AmbientContext(heightAboveGround: 60, breeze: 1, cloud: 1);
      expect(lv(cloud).muffle, 1);
      expect(lv(cloud).wind, lessThan(lv(day).wind));
    });

    test('bajo el agua: apagado, sin hojas y con menos viento', () {
      const dry = AmbientContext(heightAboveGround: 2, breeze: 1, forest: true);
      const wet = AmbientContext(
          heightAboveGround: 2, breeze: 1, forest: true, underwater: 1);
      expect(lv(wet).muffle, 1);
      expect(lv(wet).leaves, 0);
      expect(lv(wet).wind, lessThan(lv(dry).wind * 0.5));
      const half = AmbientContext(heightAboveGround: 2, underwater: 0.5);
      expect(lv(half).muffle, closeTo(0.5, 1e-9));
    });

    test('ida y vuelta por mensaje', () {
      const a = AmbientLevels(wind: 0.5, gust: 0.4, leaves: 0.3, muffle: 0.2);
      final b = AmbientLevels.fromList(a.toList());
      expect(b.near(a, 1e-12), isTrue);
      expect(AmbientLevels.fromList(const [2, -1, 'x']).toList(), [1, 0, 0, 0, 0, 0]);
    });
  });

  group('agua (§9.6)', () {
    AmbientLevels lv(AmbientContext c) => AmbientDirector.levels(c);

    test('el mar suena cerca, nada lejos ni en lo alto', () {
      expect(lv(const AmbientContext()).water, 0);
      final shore = lv(const AmbientContext(water: 0.6, sea: 1));
      expect(shore.water, greaterThan(0.25));
      expect(
          lv(const AmbientContext(water: 0.6, sea: 1, heightAboveGround: 30))
              .water,
          0);
      expect(
          lv(const AmbientContext(water: 0.6, sea: 1, underwater: 1)).water,
          lessThan(shore.water));
    });

    test('lago o charco: agua calma, sin sonido (dueño 2026-12-18)', () {
      expect(lv(const AmbientContext(water: 1)).water, 0);
      expect(lv(const AmbientContext(water: 0.6, sea: 0.2)).water, 0);
    });

    test('el mar suena a mar; el lago, a lago', () {
      expect(lv(const AmbientContext(water: 1, sea: 1)).surf, 1);
      expect(lv(const AmbientContext(water: 1)).surf, 0);
    });

    test('los niveles viajan al isolate con el agua', () {
      const a = AmbientLevels(wind: 0.2, water: 0.7, surf: 0.4);
      final b = AmbientLevels.fromList(a.toList());
      expect(b.water, closeTo(0.7, 1e-9));
      expect(b.surf, closeTo(0.4, 1e-9));
    });
  });

  group('síntesis', () {
    /// [seconds] s del ambiente solo; da (pico, rms, salto máximo).
    (double, double, double) render(AmbientSynth a, double seconds) {
      final n = (seconds * musicRate).round();
      final l = Float64List(n), r = Float64List(n);
      a.render(l, r, n);
      var peak = 0.0, sum = 0.0, jump = 0.0;
      for (var i = 0; i < n; i++) {
        expect(l[i].isFinite && r[i].isFinite, isTrue);
        peak = math.max(peak, math.max(l[i].abs(), r[i].abs()));
        sum += l[i] * l[i] + r[i] * r[i];
        if (i > 0) jump = math.max(jump, (l[i] - l[i - 1]).abs());
      }
      return (peak, math.sqrt(sum / (2 * n)), jump);
    }

    test('suena, sin NaN ni pasarse, y bajo la música', () {
      final a = AmbientSynth()
        ..volume = 1
        ..target = const AmbientLevels(wind: 1, gust: 1, leaves: 1);
      render(a, 6); // que llegue a los niveles
      final (peak, rms, _) = render(a, 10);
      expect(peak, lessThan(0.5));
      // Pleno viento con hojas: entre −40 y −30 dBFS (§9.5).
      final db = 20 * math.log(rms) / math.ln10;
      expect(db, inInclusiveRange(-40, -30));
    });

    test('el agua suena suave, bajo el viento pleno, y va y viene', () {
      for (final surf in [0.0, 1.0]) {
        final a = AmbientSynth()
          ..volume = 1
          ..target = AmbientLevels(water: 1, surf: surf);
        render(a, 6);
        // De a 0,5 s: tiene que haber olas y calmas.
        final rmsByPart = <double>[];
        for (var k = 0; k < 24; k++) {
          final (_, rms, jump) = render(a, 0.5);
          expect(jump, lessThan(0.05));
          rmsByPart.add(rms);
        }
        final loud = rmsByPart.reduce(math.max);
        final quiet = rmsByPart.reduce(math.min);
        final db = 20 * math.log(loud) / math.ln10;
        // §10.11: 11 dB más bajo que antes (era −52…−32).
        expect(db, inInclusiveRange(-64, -44), reason: 'surf $surf');
        expect(quiet, lessThan(loud * 0.6), reason: 'va y viene, surf $surf');
      }
    });

    test('los cambios van en rampa: sin cortes', () {
      final a = AmbientSynth()..volume = 1;
      a.target = const AmbientLevels(wind: 1, gust: 1, leaves: 1);
      final (_, _, jumpIn) = render(a, 2);
      a.target = const AmbientLevels();
      final (_, _, jumpOut) = render(a, 2);
      // Ningún salto entre muestras como el de un corte.
      expect(jumpIn, lessThan(0.05));
      expect(jumpOut, lessThan(0.05));
      // A los 1,5 s del cambio ya bajó más de la mitad y no a cero.
      final b = AmbientSynth()..target = const AmbientLevels(wind: 1);
      render(b, 8);
      b.target = const AmbientLevels();
      render(b, 1.5);
      expect(b.wind, inExclusiveRange(0.2, 0.5));
    });

    test('la nube apaga los agudos', () {
      double bright(double muffle) {
        final a = AmbientSynth()
          ..volume = 1
          ..target = AmbientLevels(wind: 1, gust: 0.5, leaves: 1, muffle: muffle);
        render(a, 5);
        final n = 3 * musicRate;
        final l = Float64List(n), r = Float64List(n);
        a.render(l, r, n);
        // Energía de la diferencia entre muestras (los agudos).
        var d = 0.0;
        for (var i = 1; i < n; i++) {
          d += (l[i] - l[i - 1]) * (l[i] - l[i - 1]);
        }
        return d;
      }

      expect(bright(1), lessThan(bright(0) * 0.2));
    });

    test('el volumen en 0 calla el ambiente; la música no lo apaga', () {
      final m = MusicMixer({'a': MusicTheme.day.piece});
      m.ambient.target = const AmbientLevels(wind: 1);
      final out = Int16List(2 * 2048);
      m.volume = 0; // música en 0: el viento sigue
      for (var k = 0; k < 40; k++) {
        m.render(out, 2048);
      }
      expect(out.any((x) => x != 0), isTrue);
      m.ambient.volume = 0;
      m.render(out, 2048);
      expect(out.every((x) => x == 0), isTrue);
    });

    test('se sintetiza muy por debajo del tiempo real', () {
      final a = AmbientSynth()
        ..target = const AmbientLevels(wind: 1, gust: 1, leaves: 1, muffle: 0.5);
      final watch = Stopwatch()..start();
      render(a, 10);
      expect(watch.elapsedMilliseconds, lessThan(3000));
    });
  });
}
