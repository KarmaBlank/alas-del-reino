import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/audio/domain/music/score.dart';
import 'package:alas_del_reino/features/audio/domain/music/synth.dart';
import 'package:alas_del_reino/features/audio/domain/music_director.dart';
import 'package:flutter_test/flutter_test.dart';

/// Música sintetizada (`docs/specs/audio.md` §8).
void main() {
  group('partituras', () {
    test('los seis temas cargan, con todas sus pistas del mismo largo', () {
      for (final t in MusicTheme.values) {
        final song = t.song();
        expect(song.steps, greaterThan(0), reason: t.name);
        expect(song.tracks, isNotEmpty, reason: t.name);
        for (final tr in song.tracks) {
          expect(tr.steps, song.steps, reason: '${t.name}/${tr.name}');
        }
        // Las melodías son las de Ecos: notas de verdad, no solo ritmo.
        expect(song.tracks.first.events.where((e) => e.midi != null),
            isNotEmpty, reason: t.name);
      }
    });
  });

  group('voces', () {
    (double peak, double rms) play(Song song, double seconds) {
      final p = SongPlayer(song);
      final n = (seconds * musicRate).round();
      final l = Float64List(n), r = Float64List(n);
      p.render(l, r, 0, n, 1);
      var peak = 0.0, sum = 0.0;
      for (var i = 0; i < n; i++) {
        expect(l[i].isFinite && r[i].isFinite, isTrue);
        peak = math.max(peak, math.max(l[i].abs(), r[i].abs()));
        sum += l[i] * l[i];
      }
      return (peak, math.sqrt(sum / n));
    }

    test('cada voz suena, sin NaN ni pasarse', () {
      for (final v in Voice.values) {
        final ins = Instrument(voice: v, volume: 0.3, release: 0.2);
        final song = Song(
          id: v.name,
          title: v.name,
          bpm: 120,
          tracks: [
            v == Voice.drums
                ? Track.drums('d', 'k:4 s:4 h:2 o:2 t:2 T:2 c:4 r:4 q:4 b:4 a:4')
                : Track('n', ins, 'A4:8 C5+E5:8 . . . . . . . .'),
          ],
        );
        final (peak, rms) = play(song, 2);
        expect(rms, greaterThan(1e-3), reason: v.name);
        expect(peak, lessThan(1.5), reason: v.name);
      }
    });

    test('el bucle vuelve al principio sin cortar lo que suena', () {
      final p = SongPlayer(MusicTheme.forest.song());
      final len = p.loopLength;
      final l = Float64List(4096), r = Float64List(4096);
      var left = len - 1000;
      while (left > 0) {
        final n = math.min(4096, left);
        p.render(l, r, 0, n, 1);
        left -= n;
      }
      expect(p.position, len - 1000);
      final before = p.voices;
      l.fillRange(0, 4096, 0);
      p.render(l, r, 0, 4096, 1);
      expect(p.position, 4096 - 1000);
      expect(before, greaterThan(0));
      // Lo que sonaba sigue después de la vuelta (no se corta).
      expect(l.sublist(900, 1100).any((x) => x != 0), isTrue);
    });
  });

  group('mezcla', () {
    test('sube el tema, la pelea entra rápido y el otro se va', () {
      final m = MusicMixer({
        'a': MusicTheme.day.song,
        'b': MusicTheme.fight.song,
      });
      final out = Int16List(2 * 2048);
      m.play('a', fadeIn: 1);
      var loud = 0;
      for (var k = 0; k < 44; k++) {
        m.render(out, 2048);
        if (out.any((x) => x != 0)) loud++;
      }
      expect(m.level('a'), 1);
      expect(loud, greaterThan(30));
      m.play('b', fadeIn: 1.2, fadeOut: 4);
      for (var k = 0; k < 30; k++) {
        m.render(out, 2048);
      }
      // ~1,4 s después: la pelea entera, el día a medio irse.
      expect(m.level('b'), 1);
      expect(m.level('a'), inExclusiveRange(0.4, 0.8));
      for (var k = 0; k < 70; k++) {
        m.render(out, 2048);
      }
      expect(m.level('a'), 0);
      // El volumen en 0 calla todo.
      m.volume = 0;
      m.render(out, 2048);
      expect(out.every((x) => x == 0), isTrue);
    });

    test('normalizada: ni muda ni saturada', () {
      for (final t in MusicTheme.values) {
        final g = measureGain(t.song(), seconds: 3);
        expect(g, inInclusiveRange(0.05, 40), reason: t.name);
      }
    });

    test('se sintetiza más rápido que en tiempo real', () {
      final m = MusicMixer({'a': MusicTheme.day.song})..warmUp();
      m.play('a', fadeIn: 0.1);
      final out = Int16List(2 * 2048);
      final watch = Stopwatch()..start();
      const blocks = 108; // ~5 s
      for (var k = 0; k < blocks; k++) {
        m.render(out, 2048);
      }
      final seconds = blocks * 2048 / musicRate;
      // Sin optimizar (pruebas, JIT): igual tiene que ir sobrado.
      expect(watch.elapsedMilliseconds / 1000, lessThan(seconds * 0.6));
    });
  });

  group('director', () {
    test('prioridad: pelea, santuario, vuelo alto, bosque, noche, día', () {
      MusicTheme p(MusicContext c) => MusicDirector.pick(c);
      expect(p(const MusicContext()), MusicTheme.day);
      expect(p(const MusicContext(daylight: 0.1)), MusicTheme.night);
      expect(p(const MusicContext(daylight: 0.1, forest: true)),
          MusicTheme.forest);
      expect(p(const MusicContext(forest: true, flying: true,
              heightAboveGround: 80)), MusicTheme.flight);
      expect(p(const MusicContext(flying: true, heightAboveGround: 20)),
          MusicTheme.day);
      expect(p(const MusicContext(nearShrine: true, flying: true,
              heightAboveGround: 80)), MusicTheme.shrine);
      expect(p(const MusicContext(nearShrine: true, fighting: true)),
          MusicTheme.fight);
    });

    test('histéresis de 2 s; la pelea entra al instante', () {
      final d = MusicDirector();
      expect(d.update(const MusicContext(), 0.5)!.theme, MusicTheme.day);
      const forest = MusicContext(forest: true);
      expect(d.update(forest, 0.5), isNull);
      expect(d.update(const MusicContext(), 0.5), isNull);
      // Volver al día un momento reinicia la cuenta.
      expect(d.update(forest, 1.0), isNull);
      expect(d.update(forest, 0.9), isNull);
      expect(d.update(forest, 0.2)!.theme, MusicTheme.forest);
      final fight = d.update(const MusicContext(fighting: true), 0.1)!;
      expect(fight.theme, MusicTheme.fight);
      expect(fight.fadeIn, 1.2);
      for (var k = 0; k < 3; k++) {
        d.update(forest, 0.5);
      }
      final back = d.update(forest, 0.5)!;
      expect(back.theme, MusicTheme.forest);
      expect(back.fadeOut, 4);
    });
  });
}
