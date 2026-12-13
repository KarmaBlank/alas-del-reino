import 'package:alas_del_reino/features/sky/domain/cloud_veil.dart';
import 'package:alas_del_reino/features/sky/domain/night_look.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  group('NightLook (lighting.md, «Noche más oscura» y «Noche como BotW»)', () {
    test('de día y en el crepúsculo no toca la exposición', () {
      expect(NightLook.exposureScale(0), 1);
    });

    test('con la luna alta baja a exposureKeep', () {
      expect(NightLook.exposureScale(1), closeTo(NightLook.exposureKeep, 1e-9));
      expect(NightLook.exposureKeep, inExclusiveRange(0.5, 1));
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

    test('la luna alumbra menos que la de 1,7 y 0,85, más que la de 0,4', () {
      expect(NightLook.moonIntensity, lessThan(0.85));
      expect(NightLook.moonIntensity, greaterThan(0.4));
    });

    // Verde claramente sobre el rojo y el azul sin pasar mucho al verde
    // (el azul marino de antes tenía z ≈ 2,5 × y).
    bool teal(Vector3 c) => c.y >= c.x * 1.6 && c.z <= c.y * 1.4;

    test('el cielo es verde azulado, no azul marino', () {
      for (final c in [
        NightLook.skyZenith,
        NightLook.skyHorizon,
        NightLook.skyGround,
      ]) {
        expect(teal(c), isTrue, reason: '$c');
        // Nunca negro.
        expect(NightLook.luma(c), greaterThan(0.02));
      }
    });

    test('el horizonte, más claro que arriba y que el suelo (siluetas)', () {
      final h = NightLook.luma(NightLook.skyHorizon);
      expect(h, greaterThan(NightLook.luma(NightLook.skyZenith)));
      expect(h, greaterThan(NightLook.luma(NightLook.skyGround)));
    });

    test('relleno, rebote y neblina verde azulados', () {
      expect(teal(NightLook.fill), isTrue);
      expect(teal(NightLook.bounce), isTrue);
      expect(teal(NightLook.hazeColor), isTrue);
    });

    test('la luna, blanca fría (más verde que antes, no azul)', () {
      final m = NightLook.moonColor;
      expect(m.z, greaterThanOrEqualTo(m.y));
      expect(m.y, greaterThan(0.8));
      expect(m.x, greaterThan(0.6));
    });
  });

  group('CloudVeil (clouds.md §14)', () {
    test('entra y sale lento: más de medio segundo', () {
      // Con ritmo r, en t segundos sube 1 − e^(−r·t): a 0,2 s, poco.
      expect(CloudVeil.rate, lessThanOrEqualTo(2));
    });

    test('dentro de la nube, a 200 u se sigue viendo algo del paisaje', () {
      final d = CloudVeil.density(1);
      expect(d, lessThan(0.006));
      // e^(−0,005·200) ≈ 0,37.
      expect(d, greaterThan(CloudVeil.density(0)));
      expect(CloudVeil.density(4), d);
    });
  });
}
