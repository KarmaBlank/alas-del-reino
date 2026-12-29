import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/scenery/data/rock_variants.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `rendimiento.md` §10.13: preguntar por casillas empuja exactamente lo
/// mismo que revisar todas las formas.
void main() {
  test('por casillas da lo mismo que revisarlas todas', () {
    final r = math.Random(3);
    double span(double a) => (r.nextDouble() - 0.5) * 2 * a;
    var hits = 0;
    for (var world = 0; world < 12; world++) {
      final up =
          (Vector3(span(1), span(1), span(1))..normalize());
      final center = up * 12500;
      final o = SceneryObstacles()..rockHulls = buildRockHulls(42);
      for (var patch = 0; patch < 3; patch++) {
        final out = <double>[];
        for (var i = 0; i < 160; i++) {
          final at = center + Vector3(span(22), span(22), span(22));
          final lean = (up + Vector3(span(.5), span(.5), span(.5)))
            ..normalize();
          switch (r.nextInt(4)) {
            case 0:
              Obstacle.rock(at, lean, 0.3 + r.nextDouble() * 3, r.nextInt(3),
                      r.nextDouble() * 6)
                  .writeTo(out);
            case 1: // Copa achatada o estirada.
              Obstacle(at, lean, 0.5 + r.nextDouble() * 2,
                      squash: 0.4 + r.nextDouble())
                  .writeTo(out);
            case 2: // Una viga acostada.
              Obstacle(at, Vector3(span(1), span(1), span(1))..normalize(), 0.1,
                      halfLength: r.nextDouble() * 5)
                  .writeTo(out);
            default:
              Obstacle(at, lean, 0.05 + r.nextDouble() * 0.4,
                      halfLength: r.nextDouble() * 3)
                  .writeTo(out);
          }
        }
        o.put(patch, Float32List.fromList(out));
      }
      for (var q = 0; q < 1500; q++) {
        final p = center + Vector3(span(25), span(25), span(25));
        final radius = [0.01, 0.1, 0.45, 1.2, 1.3, 2.0][r.nextInt(6)];
        o.useGrid = false;
        final a = o.push(p, radius);
        o.useGrid = true;
        final b = o.push(p, radius);
        expect(b?.storage, a?.storage, reason: 'mundo $world, $p r=$radius');
        if (a != null) hits++;
      }
    }
    expect(hits, greaterThan(1000));
  });

  test('cuánto cuesta en un bosque', () {
    final r = math.Random(5);
    final o = SceneryObstacles();
    final out = <double>[];
    for (var i = 0; i < 900; i++) {
      Obstacle(
              Vector3((r.nextDouble() - .5) * 120, 12500,
                  (r.nextDouble() - .5) * 120),
              Vector3(0, 1, 0),
              0.2,
              halfLength: 1.5)
          .writeTo(out);
    }
    o.put('bosque', Float32List.fromList(out));
    double us(bool grid) {
      o.useGrid = grid;
      final sw = Stopwatch()..start();
      for (var i = 0; i < 20000; i++) {
        o.push(Vector3((i % 100) - 50, 12500, (i ~/ 100 % 100) - 50), 0.1);
      }
      return sw.elapsedMicroseconds / 20000;
    }

    us(false);
    us(true);
    final all = us(false), cells = us(true);
    // ignore: avoid_print
    print('todas ${all.toStringAsFixed(2)} µs, por casillas '
        '${cells.toStringAsFixed(2)} µs');
    expect(cells, lessThan(all / 3));
  });
}
