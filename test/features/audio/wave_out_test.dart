import 'dart:io';

import 'package:alas_del_reino/features/audio/data/wave_out.dart';
import 'package:flutter_test/flutter_test.dart';

/// La salida de Windows por `waveOut` (`audio.md` §8.1): abre, toca dos
/// búferes de **silencio**, la placa los devuelve y cierra. Sin placa de
/// sonido (o fuera de Windows) `open` da null y no hay nada que probar.
void main() {
  test('waveOut: abre, devuelve los búferes y cierra', () async {
    final out = WaveOut.open(frames: 1024, buffers: 2);
    if (out == null) {
      expect(Platform.isWindows, anyOf(isTrue, isFalse));
      return;
    }
    for (var k = 0; k < 2; k++) {
      final b = out.freeBuffer();
      expect(b, isNotNull);
      expect(b!.length, 2048);
      b.fillRange(0, b.length, 0);
      out.submit();
    }
    expect(out.freeBuffer(), isNull);
    // Dos búferes de ~23 ms: en medio segundo ya volvieron.
    final until = DateTime.now().add(const Duration(seconds: 2));
    while (out.freeBuffer() == null && DateTime.now().isBefore(until)) {
      await Future<void>.delayed(const Duration(milliseconds: 20));
    }
    expect(out.freeBuffer(), isNotNull);
    out.close();
  });
}
