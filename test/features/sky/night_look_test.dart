import 'package:alas_del_reino/features/sky/domain/night_look.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('NightLook (lighting.md, «Noche más oscura»)', () {
    test('de día y en el crepúsculo no toca la exposición', () {
      expect(NightLook.exposureScale(0), 1);
    });

    test('con la luna alta, la mitad', () {
      expect(NightLook.exposureScale(1), closeTo(0.5, 1e-9));
    });

    test('baja de a poco, sin salto', () {
      var last = NightLook.exposureScale(0);
      for (var i = 1; i <= 20; i++) {
        final now = NightLook.exposureScale(i / 20);
        expect(now, lessThan(last));
        expect(last - now, lessThan(0.03));
        last = now;
      }
    });

    test('la luna alumbra menos que antes (1,7 → 0,85 → 0,4)', () {
      expect(NightLook.moonIntensity, lessThan(0.85));
      expect(NightLook.moonIntensity, greaterThan(0));
    });
  });
}
