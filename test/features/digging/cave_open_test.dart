import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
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
            final got = field.openAt(d.x, d.y, d.z, g);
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
      field.openAt(pts[k].x, pts[k].y, pts[k].z, gs[k]);
    }
    var best = double.infinity;
    var opened = 0;
    for (var rep = 0; rep < 3; rep++) {
      opened = 0;
      final sw = Stopwatch()..start();
      for (var k = 0; k < pts.length; k++) {
        if (field.openAt(pts[k].x, pts[k].y, pts[k].z, gs[k])) opened++;
      }
      best = math.min(best, sw.elapsedMicroseconds / pts.length);
    }
    // ignore: avoid_print
    print('openAt: ${best.toStringAsFixed(2)} µs por consulta '
        '($opened abiertos de ${pts.length})');
    expect(best, lessThan(2));
  });
}
