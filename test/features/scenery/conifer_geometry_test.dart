import 'package:alas_del_reino/features/scenery/data/conifer_geometry.dart';
import 'package:alas_del_reino/features/scenery/data/leaf_atlas.dart';
import 'package:alas_del_reino/features/scenery/data/leaf_geometry.dart';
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

  group('atlas de frondas (§3.11, etapa 2)', () {
    final atlas = buildClumpAtlas(LeafKind.oak);

    // Si el punto (x, z) del plano de la fronda cae dentro del polígono
    // convexo [poly] (x, z).
    bool inside(List<(double, double)> poly, double x, double z) {
      var pos = 0, neg = 0;
      for (var k = 0; k < poly.length; k++) {
        final (ax, az) = poly[k];
        final (bx, bz) = poly[(k + 1) % poly.length];
        final c = (bx - ax) * (z - az) - (bz - az) * (x - ax);
        if (c > 1e-9) pos++;
        if (c < -1e-9) neg++;
      }
      return pos == 0 || neg == 0;
    }

    test('4 frondas después de las hojas sueltas; el contorno abraza lo opaco', () {
      expect(atlas.frondVariants, 4);
      expect(atlas.frondTile(0), atlas.clumpVariants + atlas.leafVariants);
      final cell = atlas.size ~/ atlas.tiles;
      for (var i = 0; i < atlas.frondVariants; i++) {
        final f = atlas.frondFrames[i];
        final v = atlas.frondTile(i);
        final tx = v % atlas.tiles, ty = v ~/ atlas.tiles;
        final halves = [
          for (final (h, sign) in [(f.halves[0], 1.0), (f.halves[1], -1.0)])
            [for (final q in h) (q.x, sign * q.z)],
        ];
        final hex = [for (final q in f.coarseOutline) (q.x, q.y)];
        var opaque = 0;
        for (var y = 0; y < cell; y++) {
          for (var x = 0; x < cell; x++) {
            final o = ((ty * cell + y) * atlas.size + tx * cell + x) * 4;
            if (atlas.rgba[o + 3] < 128) continue;
            opaque++;
            final lx = f.cx + ((x + 0.5) / cell - 0.5) * f.span;
            final lz = f.cz + ((y + 0.5) / cell - 0.5) * f.span;
            expect(inside(halves[lz >= 0 ? 0 : 1], lx, lz.abs() < 1e-9 ? 0 : lz),
                isTrue, reason: 'fronda $i: ($lx, $lz) fuera de su mitad');
            expect(inside(hex, lx, lz), isTrue, reason: 'fronda $i: fuera del hexágono');
          }
        }
        // Una placa maciza: buena parte de la casilla.
        expect(opaque, greaterThan(cell * cell ~/ 4));
      }
    });
  });
}
