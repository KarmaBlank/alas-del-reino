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
      expect(a.pieces[i].gallery?.length, b.pieces[i].gallery?.length);
    }
  });

  test('cada nivel queda unido, y todo a la hondura pedida', () {
    var joinedAll = 0;
    for (final r in regions) {
      final net = CaveNetwork(geo, r, ground);
      final c = net.connectivity();
      // ignore: avoid_print
      print('$r: ${net.pieces.length} piezas, $c');
      expect(net.pieces.length, greaterThanOrEqualTo(3));
      // Cada nivel queda unido, y los pozos unen niveles.
      expect(c.groups, lessThanOrEqualTo(c.levels));
      joinedAll += c.groups == 1 ? 1 : 0;
      for (final p in net.pieces) {
        final g = p.gallery;
        if (g == null) continue;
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
    // ignore: avoid_print
    print('regiones todas unidas por pozos: $joinedAll de ${regions.length}');
    expect(joinedAll, greaterThanOrEqualTo(regions.length ~/ 2));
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
    final g = net.pieces.first.gallery!;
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
    final cross =
        net.pieces.lastWhere((p) => p.gallery != null).gallery!;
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
    // La física siempre tiene dato y nunca se equivoca de lado.
    {
      final p = cross.pointAt(0, cross.meanderAt(0), -1.5);
      int ix(double v) => (v / CaveChunkField.chunkSize).floor();
      final f = CaveChunkField.build(ix(p.$1), ix(p.$2), ix(p.$3), [net]);
      final rnd = math.Random(9);
      const size = CaveChunkField.chunkSize;
      var wrong = 0;
      for (var k = 0; k < 3000; k++) {
        final x = f.cx * size + rnd.nextDouble() * (size - 1);
        final y = f.cy * size + rnd.nextDouble() * (size - 1);
        final z = f.cz * size + rnd.nextDouble() * (size - 1);
        final d = f.distanceAt(x, y, z);
        expect(d.isFinite, isTrue);
        final e = net.evaluate(x, y, z).distance;
        // Del mismo lado, y sin pasarse más que el error de interpolar
        // en la banda (afuera es una cota segura).
        if (e.abs() > 0.3 &&
            (d.sign != e.sign || d.abs() > e.abs() + 0.45)) {
          wrong++;
        }
      }
      expect(wrong, 0);
    }
    errs.sort();
    final p95 = errs[(errs.length * 0.95).floor()];
    final p50 = errs[errs.length ~/ 2];
    // ignore: avoid_print
    print('trozos: ${reports.join(' | ')}; error a < 1 u de la pared: '
        'mediana ${p50.toStringAsFixed(3)}, p95 ${p95.toStringAsFixed(3)} u '
        '(${errs.length} puntos)');
    // Meta 150 ms (§6.1); hoy el peor da ~145 ms en un cruce. Esto atrapa
    // un retroceso grande, corrido solo (-j 1).
    expect(worstMs, lessThan(300));
    expect(worstBytes, lessThan(2 << 20));
    expect(p95, lessThan(0.25));
  });

  test('los nodos guardados quedan del lado bueno', () {
    // Cada nodo de varios trozos contra el campo exacto: el signo siempre
    // (lo que ve el mallado) y, cerca de la pared, sin pasarse más que el
    // error de interpolar. Atrapó las burbujas del labio de la cerradura
    // y las cotas sin el margen de las facetas (§6.1).
    var wrong = 0, over = 0, total = 0;
    for (final r in [(0, 20, 24), (1, 5, 40)]) {
      final net = CaveNetwork(geo, r, ground);
      for (final p in net.pieces.where((p) => p.gallery != null).take(3)) {
        for (final a in [-15.0, 15.0]) {
          final q = p.gallery!.pointAt(a, p.gallery!.meanderAt(a), -1.5);
          const size = CaveChunkField.chunkSize, cell = CaveChunkField.cell;
          int ix(double v) => (v / size).floor();
          final f = CaveChunkField.build(ix(q.$1), ix(q.$2), ix(q.$3), [net]);
          for (var i = 0; i < 64; i++) {
            for (var j = 0; j < 64; j++) {
              for (var l = 0; l < 64; l++) {
                final e = net
                    .evaluate(f.cx * size + i * cell, f.cy * size + j * cell,
                        f.cz * size + l * cell)
                    .distance;
                if (e.abs() > 2.5) continue;
                total++;
                final d = f.node(i, j, l);
                if (e.abs() > 0.05 && d.sign != e.sign) wrong++;
                if (e.abs() < 1 && d.abs() > e.abs() + 0.6) over++;
              }
            }
          }
        }
      }
    }
    // ignore: avoid_print
    print('nodos: $total, del lado malo $wrong, pasados $over');
    expect(wrong, 0);
    expect(over, 0);
  });

  test('pozos: sin roca suelta y SDF', () {
    var shafts = 0;
    for (final r in regions.take(3)) {
      final net = CaveNetwork(geo, r, ground);
      for (final sp in net.pieces.where((p) => p.kind == CavePieceKind.shaft)) {
        shafts++;
        final up = sp.up;
        final ref = up.$2.abs() < 0.9 ? (0.0, 1.0, 0.0) : (1.0, 0.0, 0.0);
        var e1 = (
          up.$2 * ref.$3 - up.$3 * ref.$2,
          up.$3 * ref.$1 - up.$1 * ref.$3,
          up.$1 * ref.$2 - up.$2 * ref.$1,
        );
        final l = math.sqrt(e1.$1 * e1.$1 + e1.$2 * e1.$2 + e1.$3 * e1.$3);
        e1 = (e1.$1 / l, e1.$2 / l, e1.$3 / l);
        final e2 = (
          up.$2 * e1.$3 - up.$3 * e1.$2,
          up.$3 * e1.$1 - up.$1 * e1.$3,
          up.$1 * e1.$2 - up.$2 * e1.$1,
        );
        final o = sp.a;
        final rise = math.sqrt(math.pow(sp.b.$1 - o.$1, 2) +
            math.pow(sp.b.$2 - o.$2, 2) +
            math.pow(sp.b.$3 - o.$3, 2));
        (double, double, double) at(double u, double v, double h) => (
              o.$1 + e1.$1 * u + e2.$1 * v + up.$1 * h,
              o.$2 + e1.$2 * u + e2.$2 * v + up.$2 * h,
              o.$3 + e1.$3 * u + e2.$3 * v + up.$3 * h,
            );
        // Sin roca suelta: caja de ±6 u y de 7 u bajo el fondo (bajo el
        // piso de la galería de abajo: si no, sus bloques caídos parecen
        // sueltos) a 2 u sobre el tope, 26 vecinos.
        const h = 0.25, half = 6.0;
        final nu = (2 * half / h).round(), nh = ((rise + 9) / h).round();
        final rock = List<bool>.filled(nu * nu * nh, false);
        int idx(int i, int j, int k) => (k * nu + j) * nu + i;
        for (var k = 0; k < nh; k++) {
          for (var j = 0; j < nu; j++) {
            for (var i = 0; i < nu; i++) {
              final p = at(-half + i * h, -half + j * h, -7 + k * h);
              rock[idx(i, j, k)] = net.evaluate(p.$1, p.$2, p.$3).distance > 0;
            }
          }
        }
        final seen = List<bool>.filled(rock.length, false);
        final stack = <int>[];
        for (var q = 0; q < rock.length; q++) {
          final i = q % nu, j = (q ~/ nu) % nu, k = q ~/ (nu * nu);
          final edge = i == 0 || j == 0 || k == 0 ||
              i == nu - 1 || j == nu - 1 || k == nh - 1;
          if (edge && rock[q]) {
            seen[q] = true;
            stack.add(q);
          }
        }
        while (stack.isNotEmpty) {
          final q = stack.removeLast();
          final i = q % nu, j = (q ~/ nu) % nu, k = q ~/ (nu * nu);
          for (var c = 0; c < 27; c++) {
            final ii = i + c % 3 - 1, jj = j + (c ~/ 3) % 3 - 1;
            final kk = k + c ~/ 9 - 1;
            if (ii < 0 || jj < 0 || kk < 0 || ii >= nu || jj >= nu ||
                kk >= nh) {
              continue;
            }
            final w = idx(ii, jj, kk);
            if (rock[w] && !seen[w]) {
              seen[w] = true;
              stack.add(w);
            }
          }
        }
        var loose = 0;
        for (var q = 0; q < rock.length; q++) {
          if (rock[q] && !seen[q]) loose++;
        }
        // |∇| cerca de la pared del pozo.
        final rnd = math.Random(shafts);
        var near = 0, ok = 0;
        const fe = 0.002;
        while (near < 3000) {
          final p = at((rnd.nextDouble() - 0.5) * 8,
              (rnd.nextDouble() - 0.5) * 8, rnd.nextDouble() * rise);
          double f(double x, double y, double z) =>
              net.evaluate(x, y, z).distance;
          if (f(p.$1, p.$2, p.$3).abs() > 3) continue;
          near++;
          final gx = f(p.$1 + fe, p.$2, p.$3) - f(p.$1 - fe, p.$2, p.$3);
          final gy = f(p.$1, p.$2 + fe, p.$3) - f(p.$1, p.$2 - fe, p.$3);
          final gz = f(p.$1, p.$2, p.$3 + fe) - f(p.$1, p.$2, p.$3 - fe);
          final g = math.sqrt(gx * gx + gy * gy + gz * gz) / (2 * fe);
          if (g >= 0.9 && g <= 1.1) ok++;
        }
        // ignore: avoid_print
        print('pozo $r: ${rise.toStringAsFixed(1)} u de alto, roca suelta '
            '$loose, |∇| en rango ${(100 * ok / near).toStringAsFixed(2)} %');
        expect(loose, 0);
        expect(ok / near, greaterThan(0.99));
      }
    }
    expect(shafts, greaterThan(0));
  }, timeout: const Timeout(Duration(minutes: 5)));
}
