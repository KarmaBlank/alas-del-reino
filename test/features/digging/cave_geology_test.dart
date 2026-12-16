import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `cuevas_v3.md` §3: estratos y fracturas desde la semilla.
void main() {
  final sea = const PlanetConfig(seed: 42).radius;
  final geo = CaveGeology(42, sea);

  /// Puntos de prueba repartidos por la cara 0, a 10–60 u del mar.
  List<Vector3> points(int n) {
    final r = math.Random(7);
    return [
      for (var i = 0; i < n; i++)
        VoxelGrid.direction(0, r.nextDouble() * 1.8 - 0.9,
                r.nextDouble() * 1.8 - 0.9) *
            (sea + 10 + 50 * r.nextDouble()),
    ];
  }

  test('es determinista por semilla', () {
    final again = CaveGeology(42, sea);
    final other = CaveGeology(43, sea);
    var differ = 0;
    for (final p in points(200)) {
      final a = geo.stratumAt(p.x, p.y, p.z), b = again.stratumAt(p.x, p.y, p.z);
      expect(a.layer, b.layer);
      expect(geo.fractureAt(p.x, p.y, p.z).distance,
          again.fractureAt(p.x, p.y, p.z).distance);
      if (other.stratumAt(p.x, p.y, p.z).layer != a.layer) differ++;
    }
    expect(differ, greaterThan(150));
  });

  test('los estratos miden de 2 a 6 u y alternan duros y blandos', () {
    var hard = 0, n = 0;
    for (final p in points(2000)) {
      final s = geo.stratumAt(p.x, p.y, p.z);
      expect(s.thickness, inInclusiveRange(2.0, 6.0));
      expect(s.along, inInclusiveRange(0.0, 1.0));
      if (s.hard) hard++;
      n++;
    }
    expect(hard / n, inInclusiveRange(0.35, 0.65));
  });

  test('la inclinación de los estratos queda en 0–12°', () {
    // |∇h| = 1/cos(inclinación): el gradiente completo, en 3D.
    var most = 0.0, sum = 0.0, n = 0;
    for (final p in points(3000)) {
      // Paso de 2 u: la escala del pliegue (el ruido tiene saltos ínfimos
      // que con pasos chicos dan picos falsos).
      const e = 2.0;
      double d(Vector3 a) =>
          geo.strataHeight(p.x + a.x * e, p.y + a.y * e, p.z + a.z * e) -
          geo.strataHeight(p.x - a.x * e, p.y - a.y * e, p.z - a.z * e);
      final gx = d(Vector3(1, 0, 0)), gy = d(Vector3(0, 1, 0)),
          gz = d(Vector3(0, 0, 1));
      final grad = math.sqrt(gx * gx + gy * gy + gz * gz) / (2 * e);
      final g = math.sqrt(math.max(0.0, grad * grad - 1));
      final deg = math.atan(g) * 180 / math.pi;
      most = math.max(most, deg);
      sum += deg;
      n++;
    }
    // ignore: avoid_print
    print("inclinación: máx ${most.toStringAsFixed(1)}°, media ${(sum / n).toStringAsFixed(1)}°");
    expect(most, lessThanOrEqualTo(CaveGeology.maxDip));
    expect(sum / n, greaterThan(1.5)); // no todo plano
  });

  test('hay 2–3 familias de fracturas verticales a 8–30 u', () {
    expect(geo.families.length, inInclusiveRange(2, 3));
    for (final f in geo.families) {
      expect(f.spacing, inInclusiveRange(8.0, 30.0));
    }
    // Verticales: subir 20 u casi no corre la distancia al plano.
    var worst = 0.0;
    for (final p in points(500)) {
      final a = geo.fractureAt(p.x, p.y, p.z);
      final q = p.normalized() * (p.length + 20);
      final b = geo.fractureAt(q.x, q.y, q.z);
      if (a.family == b.family) {
        worst = math.max(worst, (a.distance - b.distance).abs());
      }
    }
    expect(worst, lessThan(1.0));
    // Cortadas: no cruzan todo (no una cuadrícula), pero hay en casi todas
    // partes a menos de una separación.
    var none = 0, near = 0;
    for (final p in points(3000)) {
      final d = geo.fractureAt(p.x, p.y, p.z).distance;
      if (d >= CaveGeology.noFracture) none++;
      if (d < 1) near++;
    }
    expect(none / 3000, lessThan(0.1));
    expect(near / 3000, inInclusiveRange(0.03, 0.3));
  });

  test('una familia manda y las otras son ralas, en tramos', () {
    final near = List.filled(geo.families.length, 0);
    for (final p in points(6000)) {
      final f = geo.fractureAt(p.x, p.y, p.z);
      if (f.distance < 1) near[f.family]++;
    }
    for (var i = 1; i < near.length; i++) {
      expect(near[0], greaterThan(near[i] * 2));
    }
    expect(geo.families.first.spacing,
        lessThanOrEqualTo(CaveGeology.mainMaxSpacing));
  });

  // Corre ~1,3 µs solo; el umbral deja margen para la carga de correr
  // toda la carpeta en paralelo.
  test('es barato: menos de 3 µs por consulta', () {
    final ps = points(20000);
    for (final p in ps.take(2000)) {
      geo.stratumAt(p.x, p.y, p.z);
      geo.fractureAt(p.x, p.y, p.z);
    }
    final sw = Stopwatch()..start();
    var acc = 0.0;
    for (final p in ps) {
      acc += geo.stratumAt(p.x, p.y, p.z).along;
      acc += geo.fractureAt(p.x, p.y, p.z).distance;
    }
    final us = sw.elapsedMicroseconds / ps.length;
    // ignore: avoid_print
    print('geología: ${us.toStringAsFixed(2)} µs por punto (estrato + fractura) $acc');
    expect(us, lessThan(3.0));
  });
}
