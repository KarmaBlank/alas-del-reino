import 'package:alas_del_reino/core/math/far_motion.dart';
import 'package:flutter_test/flutter_test.dart';

/// Lo lejano se redibuja antes de moverse un quinto de píxel en 4K
/// (`rendimiento.md` §10.19).
void main() {
  test('entre dos dibujos nunca avanza más de 0,2 píxeles', () {
    for (final d in [1.0, 50.0, 300.0, 3000.0]) {
      for (final v in [0.5, 1.5, 8.0]) {
        expect(FarMotion.period(d, v) * v / d * 2000, closeTo(0.2, 1e-9));
      }
    }
  });

  test('al lado, en cada cuadro; quieto o comparando, sin espera', () {
    expect(FarMotion.period(0, 1), 0);
    expect(FarMotion.period(500, 0), 0);
    FarMotion.always = true;
    addTearDown(() => FarMotion.always = false);
    expect(FarMotion.period(3000, 1), 0);
  });
}
