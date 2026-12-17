import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/cave_surface.dart';
import 'package:alas_del_reino/features/digging/domain/dig_caves.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/cave_world_v3.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `CaveField.openAt` (`cuevas_v3.md` §5.2): dónde una boca abrió la
/// superficie, para no dejar vegetación flotando sobre el hoyo.
void main() {
  const config = PlanetConfig(seed: 42);
  final sea = config.radius;
  final base = DigBase.of(config);
  double ground(double x, double y, double z) {
    final uv = VoxelGrid.faceUv(Vector3(x, y, z).normalized());
    final g = base.at(uv.face, uv.u, uv.v);
    return g.wet ? sea : g.radius;
  }

  final world = CaveWorldV3(CaveGeology(42, sea), ground);
  final field = CaveField(42, sea)..v3 = world;
  double groundDir(Vector3 d) => ground(d.x, d.y, d.z);
  final surface = CaveSurface(42, field, groundDir);

  // Las 6 regiones: las primeras con boca de una vuelta por las caras.
  final regions = <(int, int, int)>[];
  for (var t = 0; regions.length < 6 && t < 300; t++) {
    final r = (t % 6, 4 + (t * 7) % 40, 4 + (t * 13) % 40);
    if (world.network(r.$1, r.$2, r.$3).mouths.isNotEmpty) regions.add(r);
  }

  test('acierta sobre las bocas de 6 regiones y nunca lejos de ellas', () {
    expect(regions, hasLength(6));
    var mouths = 0, holes = 0, agree = 0, all = 0, farOpen = 0;
    for (final r in regions) {
      final net = world.network(r.$1, r.$2, r.$3);
      for (final m in net.mouths) {
        mouths++;
        final up = Vector3(m.$1, m.$2, m.$3).normalized();
        final ref = up.z.abs() < 0.9 ? Vector3(0, 0, 1) : Vector3(1, 0, 0);
        final e1 = up.cross(ref)..normalize();
        final e2 = up.cross(e1);
        var open = 0;
        // Una rejilla de 0,5 u en 50 × 50 u alrededor del sitio.
        for (var i = -50; i <= 50; i++) {
          for (var j = -50; j <= 50; j++) {
            final d = (up * sea + e1 * (i * 0.5) + e2 * (j * 0.5))
                .normalized();
            final g = ground(d.x, d.y, d.z);
            final got = surface.openAt(d.x, d.y, d.z, g);
            // Lo exacto: el campo de la red sin muestrear, a las mismas
            // honduras.
            var truth = false;
            for (final s in CaveField.openDepths) {
              final p = d * (g - s);
              if (net.evaluate(p.x, p.y, p.z).distance < 0) truth = true;
            }
            final far = math.sqrt((i * i + j * j) * 0.25) >
                CaveWorldV3.mouthRadius + 1;
            if (got) open++;
            if (far) {
              if (got) farOpen++;
              continue;
            }
            all++;
            if (got == truth) agree++;
          }
        }
        if (open > 0) holes++;
      }
    }
    // ignore: avoid_print
    print('$mouths bocas en ${regions.length} regiones: $holes con hoyo; '
        'coincide con el campo exacto en ${(100 * agree / all).toStringAsFixed(2)} % '
        'de $all puntos; abiertos lejos de las bocas: $farOpen');
    expect(holes, mouths);
    expect(agree / all, greaterThan(0.98));
    expect(farOpen, 0);
  });

  test('cuesta < 2 µs por consulta lejos de las bocas', () {
    // Lo común: pasto y árboles lejos de toda boca. Con la red de la
    // región ya armada (eso es una vez por isolate y región).
    final r = regions.first;
    final c = VoxelGrid.direction(r.$1, -1 + (r.$2 + 0.5) * 2 / 48,
        -1 + (r.$3 + 0.5) * 2 / 48);
    final up = c.normalized();
    final ref = up.z.abs() < 0.9 ? Vector3(0, 0, 1) : Vector3(1, 0, 0);
    final e1 = up.cross(ref)..normalize();
    final e2 = up.cross(e1);
    final rnd = math.Random(3);
    final pts = [
      for (var k = 0; k < 20000; k++)
        (up * sea +
                e1 * ((rnd.nextDouble() - 0.5) * 300) +
                e2 * ((rnd.nextDouble() - 0.5) * 300))
            .normalized(),
    ];
    final gs = [for (final d in pts) ground(d.x, d.y, d.z)];
    for (var k = 0; k < pts.length; k++) {
      surface.openAt(pts[k].x, pts[k].y, pts[k].z, gs[k]);
    }
    var best = double.infinity;
    var opened = 0;
    for (var rep = 0; rep < 3; rep++) {
      opened = 0;
      final sw = Stopwatch()..start();
      for (var k = 0; k < pts.length; k++) {
        if (surface.openAt(pts[k].x, pts[k].y, pts[k].z, gs[k])) opened++;
      }
      best = math.min(best, sw.elapsedMicroseconds / pts.length);
    }
    // ignore: avoid_print
    print('openAt: ${best.toStringAsFixed(2)} µs por consulta '
        '($opened abiertos de ${pts.length})');
    expect(best, lessThan(2));
  });

  test('acierta sobre los barrancos de las cuevas de picar (§16)', () {
    // Los barrancos de las primeras 6 regiones que tienen uno.
    var ravines = 0, holes = 0, agree = 0, all = 0, farOpen = 0;
    var missedNear = 0, nearFar = 0;
    var builtMs = 0;
    for (var t = 0; ravines < 6 && t < 400; t++) {
      final r = (t % 6, 3 + (t * 11) % 42, 3 + (t * 5) % 42);
      final cave = DigCaves.caveOf(42, r, groundDir, sea, field: field);
      if (cave == null || cave.ravines.isEmpty) continue;
      final rv = cave.ravines.first;
      ravines++;
      final sw = Stopwatch()..start();
      // Lo de verdad: todas las operaciones de la región, sin índice.
      bool truth(Vector3 d, double g) {
        for (final s in CaveField.openDepths) {
          final p = d * (g - s);
          if (DigOps.densityWith(g, p.x, p.y, p.z, cave.ops, caves: field) <
              0) {
            return true;
          }
        }
        return false;
      }

      var open = 0;
      // A lo largo del barranco, de lado a lado (±12 u), cada 1 u.
      final a = rv.from, b = rv.to;
      final len = a.distanceTo(b);
      for (var u = 0.0; u <= len; u += 1) {
        final c = a + (b - a) * (u / len);
        final up = c.normalized();
        final side = up.cross(b - a)..normalize();
        for (var w = -12.0; w <= 12; w += 1) {
          final d = (c + side * w).normalized();
          final g = groundDir(d);
          final got = surface.openAt(d.x, d.y, d.z, g);
          // anyNear nunca descarta un punto abierto.
          final p = d * g;
          if (got && !surface.anyNear(p.x, p.y, p.z, 0)) missedNear++;
          if (u == 0) builtMs = math.max(builtMs, sw.elapsedMilliseconds);
          if (got) open++;
          all++;
          if (got == truth(d, g)) agree++;
        }
      }
      if (open > 0) holes++;
      // Lejos del barranco (60 u de costado) y de toda boca: cerrado.
      final mid = (a + b) * 0.5;
      final side = mid.normalized().cross(b - a)..normalize();
      for (final k in [-1.0, 1.0]) {
        final d = (mid + side * (60 * k)).normalized();
        final g = groundDir(d);
        if (surface.openAt(d.x, d.y, d.z, g) && !truth(d, g)) farOpen++;
        final p = d * g;
        if (surface.anyNear(p.x, p.y, p.z, 2)) nearFar++;
      }
    }
    // ignore: avoid_print
    print('$ravines barrancos: $holes con hoyo; coincide con el mallador en '
        '${(100 * agree / all).toStringAsFixed(2)} % de $all puntos; '
        'abiertos de más lejos: $farOpen; armar el índice ≤ $builtMs ms '
        '(${surface.opCount} operaciones, ${surface.cellCount} celdas)');
    expect(ravines, 6);
    expect(holes, ravines);
    expect(agree / all, greaterThan(0.99));
    expect(farOpen, 0);
    // anyNear: nunca un falso no; lejos (60 u), casi siempre no.
    // En caliente: 20 000 puntos en un cuadro de 200 u (índice armado).
    final pts = [
      for (var k = 0; k < 20000; k++)
        (Vector3(1, 0.3 + 0.016 * (k % 141) / 141, 0.3 + 0.016 * (k ~/ 141) / 141)
                .normalized() *
            sea),
    ];
    for (final p in pts) {
      surface.anyNear(p.x, p.y, p.z, 2);
    }
    var t0 = 0;
    final sw2 = Stopwatch()..start();
    for (final p in pts) {
      if (surface.anyNear(p.x, p.y, p.z, 2)) t0++;
    }
    // ignore: avoid_print
    print('anyNear: falsos no $missedNear; a 60 u de un barranco, cerca '
        '$nearFar de 12; ${(sw2.elapsedMicroseconds / 20000).toStringAsFixed(2)} µs '
        'por consulta ($t0 cerca de 20000)');
    expect(missedNear, 0);
  });
}
