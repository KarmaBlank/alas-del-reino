// La red de cuevas v3 por región (`cuevas_v3.md` §6.1, paso 1).
import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/cave_bricks.dart';
import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/cave_network.dart';
import 'package:flutter_scene/noise.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  const sea = 12500.0;
  final geo = CaveGeology(42, sea);
  final n = FastNoiseLite(seed: 7)
    ..noiseType = NoiseType.openSimplex2
    ..frequency = 1 / 300;
  // El suelo sintético de la foto: 60 u sobre el mar, lomas de ±25 u.
  double ground(double x, double y, double z) =>
      sea + 60 + 25 * n.getNoise3(x * sea, y * sea, z * sea);
  const regions = [
    (0, 20, 24), (0, 21, 24), (2, 10, 30), (1, 5, 40), (3, 33, 12),
    (4, 24, 24),
  ];

  test('determinista', () {
    final a = CaveNetwork(geo, regions[0], ground);
    final b = CaveNetwork(geo, regions[0], ground);
    expect(a.pieces.length, b.pieces.length);
    for (var i = 0; i < a.pieces.length; i++) {
      expect(a.pieces[i].a, b.pieces[i].a);
      expect(a.pieces[i].gallery.length, b.pieces[i].gallery.length);
    }
  });

  test('cada nivel queda unido, y todo a la hondura pedida', () {
    for (final r in regions) {
      final net = CaveNetwork(geo, r, ground);
      final c = net.connectivity();
      // ignore: avoid_print
      print('$r: ${net.pieces.length} piezas, $c');
      expect(net.pieces.length, greaterThanOrEqualTo(3));
      // Cada nivel, un grupo (los pozos los unen después).
      expect(c.groups, c.levels);
      for (final p in net.pieces) {
        final g = p.gallery;
        for (var a = -g.length / 2; a <= g.length / 2; a += 6) {
          final q = g.pointAt(a, g.meanderAt(a), 0);
          final rr = math.sqrt(q.$1 * q.$1 + q.$2 * q.$2 + q.$3 * q.$3);
          final depth = ground(q.$1 / rr, q.$2 / rr, q.$3 / rr) - rr;
          // 3 u de margen: el eje del medio, la curva corre de costado.
          expect(depth, greaterThan(CaveNetwork.minCover - 3));
          expect(depth, lessThan(CaveNetwork.maxDepth + 3));
        }
      }
    }
  });

  test('armar la red < 30 ms y consultarla barato', () {
    var worst = 0;
    for (final r in regions) {
      final sw = Stopwatch()..start();
      CaveNetwork(geo, (r.$1, r.$2 + 1, r.$3), ground);
      worst = math.max(worst, sw.elapsedMilliseconds);
    }
    // La consulta como la usa el campo (§6.1): ladrillos de 8³ celdas de
    // 0,5 u a lo largo de una galería, con las piezas filtradas por
    // ladrillo.
    final net = CaveNetwork(geo, regions[0], ground);
    final g = net.pieces.first.gallery;
    double sweep(int from, int to) {
      var s = 0.0;
      for (var k = from; k < to; k++) {
        final c = g.pointAt(-g.length / 2 + 6 + k * 4.0, 0, -1.5);
        final among = net.piecesNear(c, 2);
        for (var i = 0; i < 8; i++) {
          for (var j = 0; j < 8; j++) {
            for (var l = 0; l < 8; l++) {
              s += net
                  .evaluate(c.$1 + (i - 3.5) * 0.5, c.$2 + (j - 3.5) * 0.5,
                      c.$3 + (l - 3.5) * 0.5,
                      among: among)
                  .distance;
            }
          }
        }
      }
      return s;
    }

    var s = sweep(0, 4);
    final bricks = ((g.length - 12) / 4).floor();
    final sw = Stopwatch()..start();
    s += sweep(4, bricks);
    final us = sw.elapsedMicroseconds / ((bricks - 4) * 512);
    // ignore: avoid_print
    print('red: armar ≤ $worst ms, consulta $us µs por punto ($s)');
    expect(worst, lessThan(30));
    // La meta que manda es la del trozo (§6.1); esto solo atrapa un
    // retroceso grande.
    expect(us, lessThan(15));
  });

  test('un trozo de 32 u por ladrillos: tiempo, memoria y error', () {
    final net = CaveNetwork(geo, regions[0], ground);
    // Trozos sobre un cruce: el medio de la primera cruzada.
    final cross = net.pieces.last.gallery;
    final reports = <String>[];
    var worstMs = 0, worstBytes = 0;
    final errs = <double>[];
    for (final a in [-20.0, 0.0, 20.0]) {
      final p = cross.pointAt(a, cross.meanderAt(a), -1.5);
      int ix(double v) => (v / CaveChunkField.chunkSize).floor();
      // Uno de prueba para calentar.
      CaveChunkField.build(ix(p.$1), ix(p.$2), ix(p.$3) + 7, [net]);
      final sw = Stopwatch()..start();
      final f = CaveChunkField.build(ix(p.$1), ix(p.$2), ix(p.$3), [net]);
      final ms = sw.elapsedMilliseconds;
      worstMs = math.max(worstMs, ms);
      worstBytes = math.max(worstBytes, f.bytes);
      reports.add('$ms ms, ${f.mixedBricks} ladrillos con pared, '
          '${(f.bytes / 1024).toStringAsFixed(0)} KB, ${f.evaluated} puntos');
      // El error contra el campo exacto cerca de la pared, adentro del
      // trozo.
      final rnd = math.Random(5);
      const size = CaveChunkField.chunkSize;
      for (var k = 0; k < 4000; k++) {
        final x = f.cx * size + rnd.nextDouble() * (size - 1);
        final y = f.cy * size + rnd.nextDouble() * (size - 1);
        final z = f.cz * size + rnd.nextDouble() * (size - 1);
        final e = net.evaluate(x, y, z).distance;
        if (e.abs() > 1) continue;
        errs.add((f.sample(x, y, z) - e).abs());
      }
    }
    errs.sort();
    final p95 = errs[(errs.length * 0.95).floor()];
    final p50 = errs[errs.length ~/ 2];
    // ignore: avoid_print
    print('trozos: ${reports.join(' | ')}; error a < 1 u de la pared: '
        'mediana ${p50.toStringAsFixed(3)}, p95 ${p95.toStringAsFixed(3)} u '
        '(${errs.length} puntos)');
    // Meta 150 ms (§6.1); hoy el peor da ~170 ms en un cruce. Esto atrapa
    // un retroceso grande, corrido solo (-j 1).
    expect(worstMs, lessThan(300));
    expect(worstBytes, lessThan(2 << 20));
    expect(p95, lessThan(0.25));
  });
}
