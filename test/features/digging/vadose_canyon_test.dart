import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/phreatic_gallery.dart';
import 'package:alas_del_reino/features/digging/domain/vadose_canyon.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `cuevas_v3.md` §4 y §7, etapa 3: el cañón vadoso y la cerradura.
void main() {
  const sea = 12500.0;
  final geo = CaveGeology(42, sea);
  final o = (Vector3(1, 0.12, -0.3)..normalize()) * (sea - 25);
  final gal = PhreaticGallery(geo, o.x, o.y, o.z);
  final can = VadoseCanyon(gal);
  final key = KeyholeCave(gal, can);

  final e1 = Vector3(gal.e1.$1, gal.e1.$2, gal.e1.$3);
  final e2 = Vector3(gal.e2.$1, gal.e2.$2, gal.e2.$3);
  final n = Vector3(gal.normal.$1, gal.normal.$2, gal.normal.$3);
  final dir = e1 * gal.dir.$1 + e2 * gal.dir.$2;
  final side = e1 * -gal.dir.$2 + e2 * gal.dir.$1;

  /// El punto a [a] a lo largo, [b] de costado y [t] desde el techo.
  Vector3 at(double a, double b, double t) {
    var p = o + dir * a + side * b;
    for (var i = 0; i < 2; i++) {
      p += n * (gal.ceiling + t - geo.strataHeight(p.x, p.y, p.z));
    }
    return p;
  }

  test('las medidas del spec: 0,8–2 u de ancho, 3–6 u bajo el tubo', () {
    expect(can.halfWidth, inInclusiveRange(0.4, 1.0));
    expect(can.depth, inInclusiveRange(3.0, 6.0));
    expect(can.amplitude, greaterThanOrEqualTo(1.0));
  });

  test('cerradura: el cañón abre el piso del tubo y baja hasta el fondo', () {
    var through = 0, n = 0;
    for (var a = -30.0; a <= 30; a += 3) {
      n++;
      bool airAt(double t) {
        for (var b = -5.0; b < 5; b += 0.05) {
          final p = at(a, gal.meanderAt(a) + b, t);
          if (key.distance(p.x, p.y, p.z) < 0) return true;
        }
        return false;
      }

      // Bajo el piso de sedimento hay aire (el cañón lo abrió), y también
      // casi en el fondo; y en el tubo, sobre el piso.
      if (airAt(gal.floorAt(a) + 0.3) &&
          airAt(gal.floorAt(a) - 0.5) &&
          airAt(can.floorAt(a) + 0.3)) {
        through++;
      }
    }
    expect(through, n);
  });

  test('el cañón es angosto: a media altura, el aire mide 0,6–2,6 u', () {
    for (var a = -20.0; a <= 20; a += 4) {
      final t = (gal.floorAt(a) + can.floorAt(a)) / 2;
      var first = double.nan, last = double.nan;
      for (var b = -8.0; b < 8; b += 0.02) {
        final p = at(a, gal.meanderAt(a) + b, t);
        if (can.distance(p.x, p.y, p.z) < 0) {
          if (first.isNaN) first = b;
          last = b;
        }
      }
      expect(first.isNaN, isFalse, reason: 'a=$a');
      expect(last - first, inInclusiveRange(0.6, 2.6), reason: 'a=$a');
    }
  });

  test('serpentea y migra con la profundidad', () {
    double centre(double a, double t) {
      var sum = 0.0, k = 0;
      for (var b = -8.0; b < 8; b += 0.05) {
        final p = at(a, gal.meanderAt(a) + b, t);
        if (can.distance(p.x, p.y, p.z) < 0) {
          sum += b;
          k++;
        }
      }
      return k == 0 ? double.nan : sum / k;
    }

    var lo = double.infinity, hi = -double.infinity, moved = 0.0, m = 0;
    for (var a = -30.0; a <= 30; a += 1) {
      final low = centre(a, can.floorAt(a) + 0.3);
      final top = centre(a, gal.floorAt(a) - 0.3);
      if (low.isNaN || top.isNaN) continue;
      lo = math.min(lo, low);
      hi = math.max(hi, low);
      moved += (top - low).abs();
      m++;
    }
    // Serpentea: el fondo va de lado a lado ≥ 2 u.
    expect(hi - lo, greaterThanOrEqualTo(2.0));
    // Migra: arriba y abajo no están uno sobre el otro.
    expect(moved / m, greaterThan(0.1));
  });

  test('es un SDF: |∇| entre 0,9 y 1,1 en el 99 % cerca de la pared', () {
    final r = math.Random(5);
    var ok = 0, cnt = 0;
    // Paso chico: con uno de 0,01 la diferencia cruza las aristas de
    // las uniones (nichos, tubo y cañón) y mide de menos.
    const e = 0.002;
    double d(Vector3 p) => key.distance(p.x, p.y, p.z);
    while (cnt < 12000) {
      final a = r.nextDouble() * 70 - 35;
      final p = at(a, gal.meanderAt(a) + r.nextDouble() * 10 - 5,
          can.floorAt(a) - 1 + r.nextDouble() * (-can.floorAt(a) + 2));
      final v = d(p);
      if (v.abs() > 3) continue;
      final g = Vector3(
            d(p + Vector3(e, 0, 0)) - d(p - Vector3(e, 0, 0)),
            d(p + Vector3(0, e, 0)) - d(p - Vector3(0, e, 0)),
            d(p + Vector3(0, 0, e)) - d(p - Vector3(0, 0, e)),
          ).length /
          (2 * e);
      if (g >= 0.9 && g <= 1.1) ok++;
      cnt++;
    }
    // ignore: avoid_print
    print('|∇| en rango: ${(100 * ok / cnt).toStringAsFixed(2)} %');
    expect(ok / cnt, greaterThanOrEqualTo(0.99));
  });

  test('costo por punto', () {
    final r = math.Random(9);
    final ps = [
      for (var i = 0; i < 20000; i++)
        at(r.nextDouble() * 70 - 35, r.nextDouble() * 8 - 4,
            -r.nextDouble() * 10),
    ];
    for (final p in ps.take(2000)) {
      key.distance(p.x, p.y, p.z);
    }
    final sw = Stopwatch()..start();
    var acc = 0.0;
    for (final p in ps) {
      acc += key.distance(p.x, p.y, p.z);
    }
    final us = sw.elapsedMicroseconds / ps.length;
    // ignore: avoid_print
    print('cerradura: ${us.toStringAsFixed(2)} µs por punto ($acc)');
    expect(us, lessThan(6));
  });
}
