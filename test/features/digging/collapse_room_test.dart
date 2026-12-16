import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/collapse_room.dart';
import 'package:alas_del_reino/features/digging/domain/phreatic_gallery.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `cuevas_v3.md` §4.4, etapa 4: la sala de colapso.
void main() {
  const sea = 12500.0;
  final geo = CaveGeology(42, sea);
  final o = (Vector3(1, 0.12, -0.3)..normalize()) * (sea - 25);
  final gal = PhreaticGallery(geo, o.x, o.y, o.z);
  final sw0 = Stopwatch()..start();
  final room = CollapseRoom(gal);
  final cave = CollapseCave(gal, room);
  final buildUs = sw0.elapsedMicroseconds;

  Vector3 at(double a, double b, double t) {
    final p = gal.pointAt(a, b, t);
    return Vector3(p.$1, p.$2, p.$3);
  }

  test('está en un cruce de diaclasas, con planta de paralelogramo', () {
    // Las dos normales de planta: la del tubo y la de otra familia, a ≥ 25°.
    final cos = (room.n1.$1 * room.n2.$1 + room.n1.$2 * room.n2.$2).abs();
    expect(cos, lessThan(math.cos(25 * math.pi / 180)));
    final p = gal.onCurve(room.along, 0, -0.1).p;
    final f = geo.fractureAt(p.$1, p.$2, p.$3);
    expect(f.family, isNot(0));
    expect(f.distance, lessThan(0.6));
    // ignore: avoid_print
    print('sala a ${room.along.toStringAsFixed(1)} u, ${room.steps.length} '
        'escalones, techos ${room.steps.map((s) => s.roof.toStringAsFixed(1)).toList()} u, '
        '${room.blocks.length} bloques, armar $buildUs µs');
  });

  test('techo escalonado en bordes de estrato, y alto', () {
    for (var k = 0; k < room.steps.length; k++) {
      final s = room.steps[k];
      // Cada techo es el borde inferior de un estrato (plano).
      expect(s.roof + gal.ceiling,
          closeTo(geo.layerBottom(gal.ceilingLayer + 1 + k), 1e-9));
      if (k > 0) {
        expect(s.roof, greaterThan(room.steps[k - 1].roof));
        expect(s.hi1 - s.lo1, lessThan(room.steps[k - 1].hi1 - room.steps[k - 1].lo1));
      }
    }
    // En el medio del escalón alto, subiendo desde el cono: el aire llega
    // hasta su techo (sin facetas: ± 0,05; con facetas suaves, −0,5 y, si
    // ahí se desprendió un bloque junto a la diaclasa, hasta +0,9).
    final top = room.steps.last;
    final det = room.n1.$1 * room.n2.$2 - room.n1.$2 * room.n2.$1;
    final s1 = 0.5 * (top.lo1 + top.hi1), s2 = 0.5 * (top.lo2 + top.hi2);
    final a = (s1 * room.n2.$2 - s2 * room.n1.$2) / det;
    final b = (room.n1.$1 * s2 - room.n2.$1 * s1) / det;
    double roofOf(double Function(Vector3) d) {
      var t = top.roof - 2;
      while (d(at(a, b, t)) < 0) {
        t += 0.02;
      }
      return t;
    }

    expect(roofOf((p) => cave.evaluateBase(p.x, p.y, p.z).distance),
        closeTo(top.roof, 0.05));
    expect(roofOf((p) => cave.distance(p.x, p.y, p.z)) - top.roof,
        inInclusiveRange(-0.5, 0.9));
    // Mucho más alta que el tubo.
    expect(top.roof - room.floor, greaterThan(6));
  });

  test('bloques de colapso: 1–5 u, apoyados y medio hundidos en el cono', () {
    expect(room.blocks.length, greaterThanOrEqualTo(8));
    var big = 0;
    for (final b in room.blocks) {
      final (hx, hy, hz) = b.half;
      expect(hx, inInclusiveRange(CollapseRoom.blockMin, CollapseRoom.blockMax));
      expect(hy, lessThanOrEqualTo(hx));
      if (hx >= 1.0) big++;
      // El centro sobre el cono y el bloque tocándolo: entre el 20 y el 60 %
      // del alto queda hundido.
      final l = gal.local(b.c.$1, b.c.$2, b.c.$3);
      final r = math.sqrt(math.pow(l.a - room.coneCenter.$1, 2) +
          math.pow(l.b - room.coneCenter.$2, 2));
      final above = l.t - room.floorAt(r.toDouble());
      expect(above / hy, inInclusiveRange(0.2 * 2 - 1, 0.95));
    }
    // Hay bloques grandes (≥ 2 u de lado), no solo grava.
    expect(big, greaterThanOrEqualTo(2));
  });

  test('no hay roca suelta en el aire: toda la roca de la caja de la sala '
      'toca el borde de la caja', () {
    // Rejilla de 0,25 u en el marco local (a, b, t) sobre la caja de la
    // sala; relleno por inundación de la roca desde el borde de la caja.
    final s = room.steps.first;
    final span = room.reach + 1;
    const h = 0.25;
    final na = (2 * span / h).ceil(), nb = na;
    final t0 = room.floor - 1.5, t1 = room.steps.last.roof + 1.5;
    final nt = ((t1 - t0) / h).ceil();
    final rock = List<bool>.filled(na * nb * nt, false);
    int idx(int i, int j, int k) => (k * nb + j) * na + i;
    for (var k = 0; k < nt; k++) {
      for (var j = 0; j < nb; j++) {
        for (var i = 0; i < na; i++) {
          final p = gal.pointAt(room.center.$1 - span + i * h,
              room.center.$2 - span + j * h, t0 + k * h);
          rock[idx(i, j, k)] = cave.distance(p.$1, p.$2, p.$3) > 0;
        }
      }
    }
    final seen = List<bool>.filled(rock.length, false);
    final stack = <int>[];
    for (var k = 0; k < nt; k++) {
      for (var j = 0; j < nb; j++) {
        for (var i = 0; i < na; i++) {
          final edge = i == 0 || j == 0 || k == 0 ||
              i == na - 1 || j == nb - 1 || k == nt - 1;
          final q = idx(i, j, k);
          if (edge && rock[q] && !seen[q]) {
            seen[q] = true;
            stack.add(q);
          }
        }
      }
    }
    while (stack.isNotEmpty) {
      final q = stack.removeLast();
      final i = q % na, j = (q ~/ na) % nb, k = q ~/ (na * nb);
      // 26 vecinos: una astilla unida por una arista (más fina que la
      // rejilla) sigue pegada, y surface nets la une por un vértice.
      for (var n = 0; n < 27; n++) {
        final di = n % 3 - 1, dj = (n ~/ 3) % 3 - 1, dk = n ~/ 9 - 1;
        if (n == 13) continue;
        final ii = i + di, jj = j + dj, kk = k + dk;
        if (ii < 0 || jj < 0 || kk < 0 || ii >= na || jj >= nb || kk >= nt) {
          continue;
        }
        final r = idx(ii, jj, kk);
        if (rock[r] && !seen[r]) {
          seen[r] = true;
          stack.add(r);
        }
      }
    }
    var loose = 0;
    for (var q = 0; q < rock.length; q++) {
      if (rock[q] && !seen[q]) loose++;
    }
    // ignore: avoid_print
    print('roca suelta: $loose celdas de ${h * h * h} u³ (caja $na×$nb×$nt, '
        'planta ${(s.hi1 - s.lo1).toStringAsFixed(1)} u)');
    expect(loose, 0);
  }, timeout: const Timeout(Duration(minutes: 3)));

  test('es un SDF: |∇| entre 0,9 y 1,1 en el 99 % cerca de la pared', () {
    final r = math.Random(7);
    var ok = 0, cnt = 0;
    const e = 0.002;
    double d(Vector3 p) => cave.distance(p.x, p.y, p.z);
    final s = room.steps.first;
    final span = (s.hi1 - s.lo1 + s.hi2 - s.lo2) / 2 + 4;
    while (cnt < 12000) {
      final p = at(room.center.$1 + (r.nextDouble() - 0.5) * 2 * span,
          room.center.$2 + (r.nextDouble() - 0.5) * 2 * span,
          room.floor - 1 + r.nextDouble() * (room.steps.last.roof - room.floor + 2));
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
    final s = room.steps.first;
    final span = (s.hi1 - s.lo1 + s.hi2 - s.lo2) / 2 + 4;
    final ps = [
      for (var i = 0; i < 20000; i++)
        at(room.center.$1 + (r.nextDouble() - 0.5) * 2 * span,
            room.center.$2 + (r.nextDouble() - 0.5) * 2 * span,
            room.floor + r.nextDouble() * (room.steps.last.roof - room.floor)),
    ];
    for (final p in ps.take(2000)) {
      cave.distance(p.x, p.y, p.z);
    }
    final sw = Stopwatch()..start();
    var acc = 0.0;
    for (final p in ps) {
      acc += cave.distance(p.x, p.y, p.z);
    }
    final us = sw.elapsedMicroseconds / ps.length;
    // ignore: avoid_print
    print('sala: ${us.toStringAsFixed(2)} µs por punto ($acc)');
    expect(us, lessThan(8));
  });
}
