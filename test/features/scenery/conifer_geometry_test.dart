import 'package:alas_del_reino/features/scenery/data/conifer_geometry.dart';
import 'package:flutter_test/flutter_test.dart';

/// Fronda de abeto (`vegetacion_matematica.md` §3.11).
void main() {
  group('fronda (§3.11)', () {
    final f = buildFrond(const FrondParams());

    test('tallo de largo 1 sobre +x, la punta cae y los lados bajan (la «V»)', () {
      var maxX = 0.0, minY = 0.0, maxZ = 0.0, minZ = 0.0;
      for (var i = 0; i < f.vertexCount; i++) {
        final p = f.position(i);
        if (p.x > maxX) maxX = p.x;
        if (p.y < minY) minY = p.y;
        if (p.z > maxZ) maxZ = p.z;
        if (p.z < minZ) minZ = p.z;
      }
      expect(maxX, inInclusiveRange(1.0, 1.15));
      expect(minY, lessThan(-0.2));
      // Abierta a los dos lados por las ramillas.
      expect(maxZ, greaterThan(0.2));
      expect(minZ, lessThan(-0.2));
    });

    test('placa con contraste: abajo oscura, arriba clara (§3.11)', () {
      // Arriba: las agujas que miran al cielo. Abajo: la capa maciza
      // oscura (las caras de una aguja comparten la normal).
      var up = 0.0, nu = 0, under = 0.0, nn = 0;
      for (var i = 0; i < f.vertexCount; i++) {
        final a = f.colors[i * 4 + 3];
        if (a < 0.8 || a > 0.97) continue;
        final l = f.colors[i * 4] + f.colors[i * 4 + 1] + f.colors[i * 4 + 2];
        if (l < 0.4) {
          under += l;
          nn++;
        } else if (f.normal(i).y > 0.7) {
          up += l;
          nu++;
        }
      }
      expect(nn, greaterThan(100));
      expect(nu, greaterThan(100));
      expect(up / nu, greaterThan(3 * under / nn));
    });

    test('misma semilla, misma fronda; otra semilla, otra', () {
      final a = buildFrond(const FrondParams(), seed: 3);
      final b = buildFrond(const FrondParams(), seed: 3);
      final c = buildFrond(const FrondParams(), seed: 4);
      expect(a.positions, b.positions);
      expect(a.colors, isNot(c.colors));
    });
  });
}
