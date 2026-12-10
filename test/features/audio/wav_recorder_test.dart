import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/audio/data/wav_recorder.dart';
import 'package:flutter_test/flutter_test.dart';

// El audio del video por cuadros (`trailer.md` §6): de 44,1 a 48 kHz,
// 1/60 s por cuadro, sin cortes entre bloques.
void main() {
  test('un segundo a 44,1 kHz en bloques de un cuadro da 48 000 muestras '
      'y el mismo tono', () {
    final rec = WavRecorder(inRate: 44100);
    const hz = 440.0;
    var n = 0;
    for (var f = 0; f < 60; f++) {
      final block = Int16List(735 * 2);
      for (var i = 0; i < 735; i++, n++) {
        final v = (math.sin(2 * math.pi * hz * n / 44100) * 20000).round();
        block[2 * i] = v;
        block[2 * i + 1] = -v;
      }
      rec.add(block, 735);
    }
    expect(rec.frames, inInclusiveRange(47998, 48001));
    final wav = rec.toWav();
    final b = ByteData.sublistView(wav);
    expect(String.fromCharCodes(wav.sublist(0, 4)), 'RIFF');
    expect(b.getUint32(24, Endian.little), 48000);
    expect(b.getUint32(40, Endian.little), rec.frames * 4);
    // Cada muestra de salida es el seno en su tiempo (sin saltos en los
    // bordes de los bloques).
    var worst = 0.0;
    for (var k = 1; k < rec.frames - 1; k++) {
      final l = b.getInt16(44 + 4 * k, Endian.little);
      final r = b.getInt16(44 + 4 * k + 2, Endian.little);
      final t = (k - 1) / 48000 + 0; // la primera repite la muestra 0
      final want = math.sin(2 * math.pi * hz * (t + 1 / 48000 - 1 / 44100)) *
          20000;
      worst = math.max(worst, (l - want).abs());
      expect(r, -l);
    }
    // Interpolación lineal de un seno de 440 Hz: error chico.
    expect(worst, lessThan(400));
  });
}
