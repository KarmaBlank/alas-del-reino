import 'package:alas_del_reino/features/sky/domain/breeze.dart';
import 'package:flutter_test/flutter_test.dart';

/// Brisas de vez en cuando (`audio.md` §9.5).
void main() {
  test('cada 16 a 56 s, de 4 a 8 s, sin cruzarse', () {
    var lastEnd = double.negativeInfinity;
    for (var k = -5; k < 200; k++) {
      final (start, length) = Breeze.window(k);
      expect(length, inInclusiveRange(4, 8));
      expect(start, greaterThanOrEqualTo(k * Breeze.slot + Breeze.margin));
      expect(start + length,
          lessThanOrEqualTo((k + 1) * Breeze.slot - Breeze.margin));
      if (lastEnd.isFinite) {
        expect(start - lastEnd, inInclusiveRange(16, 56));
      }
      lastEnd = start + length;
    }
  });

  test('sube y baja suave, y en calma no hay nada', () {
    final (start, length) = Breeze.window(3);
    expect(Breeze.at(start - 0.5), 0);
    expect(Breeze.at(start + length + 0.5), 0);
    final top = Breeze.at(start + length / 2);
    expect(top, inInclusiveRange(Breeze.minPeak, 1));
    // Sin saltos: de 0,05 s en 0,05 s cambia poco.
    var last = Breeze.at(start - 1);
    for (var t = start - 1; t < start + length + 1; t += 0.05) {
      final b = Breeze.at(t);
      expect((b - last).abs(), lessThan(0.06));
      last = b;
    }
  });

  test('casi todo el tiempo es calma; la misma para todos', () {
    var on = 0;
    const n = 40000;
    for (var i = 0; i < n; i++) {
      if (Breeze.at(i * 0.1) > 0) on++;
    }
    // Una brisa de ~6 s cada 40 s: ~15 % del tiempo.
    expect(on / n, inInclusiveRange(0.1, 0.2));
    expect(Breeze.at(1234.5), Breeze.at(1234.5));
    expect(Breeze.window(5, seed: 9), isNot(Breeze.window(5)));
  });
}
