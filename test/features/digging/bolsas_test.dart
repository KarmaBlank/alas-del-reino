import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ores.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Minería simple (`picar.md` §15.2): bolsas de mena en cada trozo, para
/// no andar minando horas.
void main() {
  const r0 = 12500.0;

  double depthOf(double x, double y, double z) =>
      r0 - math.sqrt(x * x + y * y + z * z);

  /// El marco de una parcela de 16 × 16 u en la dirección [d].
  (Vector3, Vector3, Vector3) frame(Vector3 d) {
    final up = d.normalized();
    final helper = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = up.cross(helper)..normalize();
    final e2 = up.cross(e1)..normalize();
    return (up, e1, e2);
  }

  /// Las bolsas con mena cuyo centro cae en la parcela de [d], entre 0,9
  /// y 6 u de hondura.
  List<({double x, double y, double z, double r, DigMaterial ore})> parcel(
      int seed, Vector3 d) {
    final (up, e1, e2) = frame(d);
    final c = up * (r0 - 3.5);
    const half = 8.0;
    // La caja que encierra la parcela (con su hondura) en celdas.
    final lo = Vector3.all(double.infinity), hi = Vector3.all(-double.infinity);
    for (final a in [-half, half]) {
      for (final b in [-half, half]) {
        for (final h in [-3.0, 3.0]) {
          final p = c + e1 * a + e2 * b + up * h;
          Vector3.min(lo, p, lo);
          Vector3.max(hi, p, hi);
        }
      }
    }
    int cell(double v) => (v / DigOres.pocketCell).floor();
    final out = <({double x, double y, double z, double r, DigMaterial ore})>[];
    for (var i = cell(lo.x); i <= cell(hi.x); i++) {
      for (var j = cell(lo.y); j <= cell(hi.y); j++) {
        for (var k = cell(lo.z); k <= cell(hi.z); k++) {
          for (final p in DigOres.pocketsOf(seed, i, j, k, depthOf)) {
            final v = Vector3(p.x, p.y, p.z) - c;
            final dep = depthOf(p.x, p.y, p.z);
            if (v.dot(e1).abs() <= half &&
                v.dot(e2).abs() <= half &&
                dep >= 0.9 &&
                dep <= 6) {
              out.add(p);
            }
          }
        }
      }
    }
    return out;
  }

  Vector3 randomDir(math.Random r) {
    while (true) {
      final v = Vector3(r.nextDouble() * 2 - 1, r.nextDouble() * 2 - 1,
          r.nextDouble() * 2 - 1);
      if (v.length2 > 0.05 && v.length2 < 1) return v.normalized();
    }
  }

  test('igual por semilla', () {
    final d = Vector3(0.3, 0.8, 0.5).normalized();
    expect(parcel(4, d).map((p) => (p.x, p.ore)).toList(),
        parcel(4, d).map((p) => (p.x, p.ore)).toList());
  });

  test('la tabla: nada arriba de 0,9 u; hierro y cristal desde 2 u', () {
    for (var k = 0; k < 200; k++) {
      final roll = k / 200;
      expect(DigOres.pocketOre(0.5, roll), isNull);
      expect(DigOres.pocketOre(1.5, roll),
          anyOf(isNull, DigMaterial.copper));
    }
  });

  test('cada parcela de 16 × 16 u tiene sus bolsas (§15.2)', () {
    final r = math.Random(11);
    var total = 0, least = 1 << 30;
    final kinds = <DigMaterial, int>{};
    const n = 40;
    for (var k = 0; k < n; k++) {
      final ps = parcel(1 + k, randomDir(r));
      total += ps.length;
      least = math.min(least, ps.length);
      for (final p in ps) {
        kinds[p.ore] = (kinds[p.ore] ?? 0) + 1;
      }
    }
    final mean = total / n;
    expect(least, greaterThanOrEqualTo(8), reason: 'promedio $mean');
    expect(mean, inInclusiveRange(12, 18));
    expect(kinds[DigMaterial.copper]! / n, greaterThan(6));
    expect(kinds[DigMaterial.iron]! / n, greaterThan(3.5));
    expect(kinds[DigMaterial.crystal]! / n, greaterThan(1.2));
  });

  test('un pozo de 2 u de ancho y 4 u de hondo en cualquier lado suele '
      'dar con una mena', () {
    final r = math.Random(5);
    var hits = 0;
    const n = 60;
    for (var k = 0; k < n; k++) {
      final (up, e1, e2) = frame(randomDir(r));
      final c = up * r0 + e1 * (r.nextDouble() * 8) + e2 * (r.nextDouble() * 8);
      // Lo que deja al aire un pozo de 2 u de ancho: el centro y dos
      // anillos de 8 puntos a 0,5 y 1 u.
      final ring = <(double, double)>[(0, 0)];
      for (final rr in const [0.5, 1.0]) {
        for (var q = 0; q < 8; q++) {
          final a = q * math.pi / 4;
          ring.add((rr * math.cos(a), rr * math.sin(a)));
        }
      }
      var found = false;
      for (var dep = 0.9; dep <= 4 && !found; dep += 0.15) {
        for (final (a, b) in ring) {
          final p = c - up * dep + e1 * a + e2 * b;
          if (DigOres.at(3 + k, p.x, p.y, p.z, dep) != null) {
            found = true;
            break;
          }
        }
      }
      if (found) hits++;
    }
    expect(hits / n, greaterThanOrEqualTo(0.65), reason: '$hits de $n');
  });
}
