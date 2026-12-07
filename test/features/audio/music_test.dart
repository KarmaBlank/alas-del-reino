import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/audio/domain/music/score.dart';
import 'package:alas_del_reino/features/audio/domain/music/synth.dart';
import 'package:alas_del_reino/features/audio/domain/music_director.dart';
import 'package:flutter_test/flutter_test.dart';

/// Música de piano sutil (`docs/specs/audio.md` §8, §8.8).
void main() {
  /// Toca [p] [seconds] s en bloques de 2048 y devuelve el canal izquierdo.
  Float64List renderPiece(PiecePlayer p, double seconds) {
    final n = (seconds * musicRate).round();
    final out = Float64List(n);
    final l = Float64List(2048), r = Float64List(2048);
    for (var done = 0; done < n; done += 2048) {
      final k = math.min(2048, n - done);
      l.fillRange(0, k, 0);
      r.fillRange(0, k, 0);
      p.render(l, r, 0, k, 1);
      out.setRange(done, done + k, l);
    }
    return out;
  }

  group('piezas', () {
    test('los cinco temas cargan; cada frase es de piano y no hay pelea', () {
      expect(MusicTheme.values.map((t) => t.name),
          ['day', 'night', 'flight', 'forest', 'shrine']);
      for (final t in MusicTheme.values) {
        final piece = t.piece();
        expect(piece.phrases.length, inInclusiveRange(5, 7), reason: t.name);
        for (final ph in piece.phrases) {
          expect(ph.loop, isFalse, reason: ph.id);
          // Frases de 4 a 12 s.
          expect(ph.seconds, inInclusiveRange(4, 12), reason: ph.id);
          for (final tr in ph.tracks) {
            expect(tr.steps, ph.steps, reason: '${ph.id}/${tr.name}');
            expect(tr.instrument.voice,
                anyOf(Voice.piano, Voice.strings), reason: '${ph.id}/${tr.name}');
          }
          expect(ph.tracks.first.instrument.voice, Voice.piano);
          expect(ph.tracks.first.events.where((e) => e.midi != null),
              isNotEmpty, reason: ph.id);
        }
      }
    });

    test('el colchón solo de noche, en vuelo alto y en el santuario', () {
      for (final t in MusicTheme.values) {
        final pad = t.piece().phrases.any(
            (p) => p.tracks.any((tr) => tr.instrument.voice == Voice.strings));
        expect(pad, {MusicTheme.night, MusicTheme.flight, MusicTheme.shrine}
            .contains(t), reason: t.name);
      }
    });
  });

  group('frases y silencios', () {
    test('silencio inicial, silencios del rango y nunca la misma frase', () {
      for (final t in MusicTheme.values) {
        final piece = t.piece();
        final p = PiecePlayer(piece);
        renderPiece(p, 150);
        final log = p.log;
        expect(log.length, greaterThanOrEqualTo(4), reason: t.name);
        final first = log.first.start / musicRate;
        expect(first, inInclusiveRange(piece.startMin, piece.startMax + 0.05),
            reason: t.name);
        for (var i = 1; i < log.length; i++) {
          final gap = (log[i].start - log[i - 1].end) / musicRate;
          expect(gap, inInclusiveRange(piece.gapMin - 0.05, piece.gapMax + 0.05),
              reason: '${t.name} #$i');
          expect(log[i].phrase, isNot(log[i - 1].phrase), reason: t.name);
          if (i >= 2 && piece.phrases.length > 2) {
            expect(log[i].phrase, isNot(log[i - 2].phrase), reason: t.name);
          }
        }
      }
    });

    test('la cola de una frase sigue sonando en el silencio', () {
      final p = PiecePlayer(MusicTheme.day.piece());
      // Hasta el final de la primera frase.
      while (p.log.isEmpty || p.log.first.end < 0) {
        renderPiece(p, 0.1);
      }
      expect(p.phrase, isNull);
      final tail = renderPiece(p, 0.5);
      expect(tail.any((x) => x.abs() > 1e-4), isTrue);
      // Y después de un rato, silencio de verdad.
      renderPiece(p, 6);
      if (p.phrase == null) {
        expect(p.voices, 0);
      }
    });

    test('determinista: la misma semilla, la misma música', () {
      final a = renderPiece(PiecePlayer(MusicTheme.forest.piece()), 20);
      final b = renderPiece(PiecePlayer(MusicTheme.forest.piece()), 20);
      expect(a, b);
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

    test('el piano tiene cola larga y toque humano', () {
      const ins = Instrument(voice: Voice.piano, volume: 0.3, decay: 4);
      final song = Song(
        id: 'p',
        title: 'p',
        bpm: 60,
        stepsPerBeat: 1,
        loop: false,
        tracks: [Track('n', ins, 'A4:4 A4:4')],
      );
      final p = SongPlayer(song);
      final n = 8 * musicRate;
      final l = Float64List(n), r = Float64List(n);
      p.render(l, r, 0, n, 1);
      double rms(int from, int len) {
        var s = 0.0;
        for (var i = from; i < from + len; i++) {
          s += l[i] * l[i];
        }
        return math.sqrt(s / len);
      }

      // 3 s después del golpe sigue sonando (pedal), más bajo.
      final hit = rms(0, 4410), late = rms(3 * musicRate, 4410);
      expect(late, greaterThan(hit * 0.05));
      expect(late, lessThan(hit));
      // Dos notas iguales no salen idénticas (fuerza y entrada al azar).
      final a = l.sublist(0, 2205);
      final b = l.sublist(4 * musicRate, 4 * musicRate + 2205);
      var diff = 0.0;
      for (var i = 0; i < a.length; i++) {
        diff += (a[i] - b[i]).abs();
      }
      expect(diff, greaterThan(1));
      // Y la pieza sin bucle no vuelve a empezar.
      expect(p.finished, isTrue);
    });

    test('un bucle vuelve al principio sin cortar lo que suena', () {
      const ins = Instrument(voice: Voice.piano, volume: 0.3, decay: 4);
      final p = SongPlayer(Song(
          id: 'b',
          title: 'b',
          bpm: 120,
          tracks: [Track('n', ins, 'C5:4 E5:4 G5:8')]));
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
      expect(l.sublist(900, 1100).any((x) => x != 0), isTrue);
    });
  });

  group('mezcla', () {
    test('sube el tema, se apaga para la pelea y vuelve', () {
      final m = MusicMixer({'a': MusicTheme.flight.piece});
      final out = Int16List(2 * 2048);
      m.play('a', fadeIn: 1);
      var loud = 0;
      // ~30 s: silencio inicial, frases y silencios.
      for (var k = 0; k < 646; k++) {
        m.render(out, 2048);
        if (out.any((x) => x != 0)) loud++;
      }
      expect(m.level('a'), 1);
      expect(loud, greaterThan(100));
      // La pelea: silencio en 1,5 s.
      m.play(null, fadeIn: 0, fadeOut: MusicDirector.fightFadeOut);
      for (var k = 0; k < 22; k++) {
        m.render(out, 2048);
      }
      expect(m.level('a'), inExclusiveRange(0, 0.7));
      for (var k = 0; k < 20; k++) {
        m.render(out, 2048);
      }
      expect(m.level('a'), 0);
      // Vuelve desde su silencio inicial.
      m.play('a', fadeIn: MusicDirector.afterFightFadeIn);
      expect(m.player('a').log, isEmpty);
      // El volumen en 0 calla todo.
      m.volume = 0;
      m.render(out, 2048);
      expect(out.every((x) => x == 0), isTrue);
    });

    test('normalizada: ni muda ni saturada', () {
      for (final t in MusicTheme.values) {
        final g = measureGain(t.piece(), seconds: 3);
        expect(g, inInclusiveRange(0.05, 40), reason: t.name);
      }
    });

    test('se sintetiza más rápido que en tiempo real', () {
      // Lo más cargado: una frase del santuario (eco y colchón) seguida.
      final piece = MusicTheme.shrine.piece();
      final watch = Stopwatch()..start();
      var seconds = 0.0;
      for (final ph in piece.phrases) {
        final p = SongPlayer(ph);
        final n = p.loopLength;
        final l = Float64List(n), r = Float64List(n);
        p.render(l, r, 0, n, 1);
        seconds += n / musicRate;
      }
      // Sin optimizar (pruebas, JIT): igual tiene que ir sobrado.
      expect(watch.elapsedMilliseconds / 1000, lessThan(seconds * 0.6));
    });
  });

  group('director', () {
    test('prioridad: santuario, vuelo alto, bosque, noche, día; pelea muda',
        () {
      MusicTheme? p(MusicContext c) => MusicDirector.pick(c);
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
      expect(p(const MusicContext(nearShrine: true, fighting: true)), isNull);
    });

    test('histéresis de 2 s; la pelea apaga al instante y se vuelve en 4 s',
        () {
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
      expect(fight.theme, isNull);
      expect(fight.fadeOut, 1.5);
      expect(d.update(const MusicContext(fighting: true), 0.5), isNull);
      for (var k = 0; k < 3; k++) {
        expect(d.update(forest, 0.5), isNull);
      }
      final back = d.update(forest, 0.5)!;
      expect(back.theme, MusicTheme.forest);
      expect(back.fadeIn, 4);
      // Si arranca en pelea, no suena nada hasta que termina.
      final e = MusicDirector();
      expect(e.update(const MusicContext(fighting: true), 0.5), isNull);
      expect(e.current, isNull);
    });
  });
}
