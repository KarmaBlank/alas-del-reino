import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/phreatic_gallery.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `cuevas_v3.md` §4 y §7, etapa 2: la galería freática.
void main() {
  final sea = const PlanetConfig(seed: 42).radius;
  final geo = CaveGeology(42, sea);
  final o = VoxelGrid.direction(0, 0.12, -0.3) * (sea - 25);
  final gal = PhreaticGallery(geo, o.x, o.y, o.z);

  Vector3 world(double x, double y, double up) {
    final e1 = Vector3(gal.e1.$1, gal.e1.$2, gal.e1.$3);
    final e2 = Vector3(gal.e2.$1, gal.e2.$2, gal.e2.$3);
    final u = Vector3(gal.up.$1, gal.up.$2, gal.up.$3);
    return o + e1 * x + e2 * y + u * up;
  }

  /// Cuánto subir desde el eje (a la altura del origen) hasta el techo.
  double toCeiling(double ax, double ay) {
    final p = world(ax, ay, 0);
    return gal.ceiling - geo.strataHeight(p.x, p.y, p.z);
  }

  /// Puntos al azar dentro de 6 u del eje.
  List<Vector3> near(int n) {
    final r = math.Random(3);
    final out = <Vector3>[];
    while (out.length < n) {
      final i = r.nextInt(gal.axis.length);
      final (ax, ay) = gal.axis[i];
      final p = world(ax + r.nextDouble() * 12 - 6, ay + r.nextDouble() * 12 - 6,
          toCeiling(ax, ay) + r.nextDouble() * 10 - 7);
      out.add(p);
    }
    return out;
  }

  test('el techo es el plano del estrato duro, sobre uno blando', () {
    expect(geo.isHard(gal.ceilingLayer), isTrue);
    expect(geo.isHard(gal.ceilingLayer - 1), isFalse);
    // Sobre el eje, subiendo desde el aire: la pared está donde la altura
    // estratigráfica llega al techo (± 0,05 u).
    var worst = 0.0;
    for (final (ax, ay) in gal.axis.skip(2).take(gal.axis.length - 4)) {
      final top = toCeiling(ax, ay);
      var up = top - 0.3;
      var p = world(ax, ay, up);
      // Bajar hasta el aire.
      while (gal.distance(p.x, p.y, p.z) > 0 && up > top - 6) {
        up -= 0.1;
        p = world(ax, ay, up);
      }
      if (up <= top - 6) continue;
      while (gal.distance(p.x, p.y, p.z) < 0) {
        up += 0.02;
        p = world(ax, ay, up);
      }
      worst = math.max(
          worst, (geo.strataHeight(p.x, p.y, p.z) - gal.ceiling).abs());
    }
    expect(worst, lessThan(0.05));
  });

  test('la sección es ancha y baja: 3–6 u de ancho, 0,4–0,7 de alto', () {
    expect(gal.ratio, inInclusiveRange(0.4, 0.7));
    for (var v = 0.0; v < gal.length; v += 2) {
      expect(gal.widthAt(v), inInclusiveRange(3.0, 6.0));
    }
    // Hay aire de verdad a lo largo de todo el eje.
    var air = 0;
    for (final (ax, ay) in gal.axis) {
      final top = toCeiling(ax, ay);
      for (var up = top - 6; up < top + 1; up += 0.1) {
        final p = world(ax, ay, up);
        if (gal.distance(p.x, p.y, p.z) < -0.3) {
          air++;
          break;
        }
      }
    }
    expect(air, gal.axis.length);
  });

  test('el piso es sedimento plano y hay bloques caídos', () {
    // Bajando por el eje desde el medio del aire, el piso aparece a la
    // misma altura estratigráfica bajo el techo (−0,75 H, ± 0,05 u) y es
    // sedimento (salvo donde hay un bloque).
    var flat = 0, n = 0;
    for (final (ax, ay) in gal.axis.skip(2).take(gal.axis.length - 4)) {
      final top = toCeiling(ax, ay);
      var up = top - 0.5;
      var p = world(ax, ay, up);
      while (gal.distance(p.x, p.y, p.z) < 0 && up > top - 12) {
        up -= 0.01;
        p = world(ax, ay, up);
      }
      if (gal.surfaceAt(p.x, p.y, p.z) != GallerySurface.sediment) continue;
      n++;
      final v = gal.length / 2 +
          (ax * gal.dir.$1 + ay * gal.dir.$2);
      final want = -PhreaticGallery.floorDepth * gal.ratio * gal.widthAt(v);
      final got = geo.strataHeight(p.x, p.y, p.z) - gal.ceiling;
      if ((got - want).abs() < 0.05) flat++;
    }
    expect(n, greaterThan(gal.axis.length ~/ 2));
    expect(flat / n, greaterThan(0.97));
    expect(gal.blocks, isNotEmpty);
    for (final b in gal.blocks) {
      expect(b.half.$1, inInclusiveRange(PhreaticGallery.blockMin, PhreaticGallery.blockMax));
    }
  });

  test('las paredes van en escalón: las láminas blandas se retraen', () {
    // El retroceso a lo largo de la altura: hay repisas (cambios de
    // ≥ 0,15 u entre láminas) y la pendiente nunca pasa de 0,33.
    var steps = 0, worst = 0.0;
    double? prev;
    for (var h = gal.ceiling - 6; h < gal.ceiling; h += 0.01) {
      final r = gal.recessAt(h);
      if (prev != null) worst = math.max(worst, (r - prev).abs() / 0.01);
      prev = r;
    }
    for (var h = gal.ceiling - 12; h < gal.ceiling; h += 0.6) {
      if ((gal.recessAt(h + 0.6) - gal.recessAt(h)).abs() >= 0.15) steps++;
    }
    expect(worst, lessThanOrEqualTo(PhreaticGallery.recessSlope + 1e-6));
    expect(steps, greaterThanOrEqualTo(3));
  });

  test('es un SDF: |∇| entre 0,9 y 1,1 en el 99 % cerca de la pared', () {
    var ok = 0, n = 0;
    const e = 0.01;
    for (final p in near(20000)) {
      final d = gal.distance(p.x, p.y, p.z);
      if (d.abs() > 3) continue;
      final gx = gal.distance(p.x + e, p.y, p.z) - gal.distance(p.x - e, p.y, p.z);
      final gy = gal.distance(p.x, p.y + e, p.z) - gal.distance(p.x, p.y - e, p.z);
      final gz = gal.distance(p.x, p.y, p.z + e) - gal.distance(p.x, p.y, p.z - e);
      final g = math.sqrt(gx * gx + gy * gy + gz * gz) / (2 * e);
      if (g >= 0.9 && g <= 1.1) ok++;
      n++;
    }
    // ignore: avoid_print
    print('|∇| en rango: ${(100 * ok / n).toStringAsFixed(2)} % de $n');
    expect(ok / n, greaterThanOrEqualTo(0.99));
  });

  test('costo por punto', () {
    final ps = near(20000);
    for (final p in ps.take(2000)) {
      gal.distance(p.x, p.y, p.z);
    }
    final sw = Stopwatch()..start();
    var acc = 0.0;
    for (final p in ps) {
      acc += gal.distance(p.x, p.y, p.z);
    }
    final us = sw.elapsedMicroseconds / ps.length;
    // ignore: avoid_print
    print('galería: ${us.toStringAsFixed(2)} µs por punto ($acc)');
    expect(us, lessThan(5));
  });
}
