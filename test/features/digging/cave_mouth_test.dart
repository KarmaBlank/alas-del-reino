import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/cave_mouth.dart';
import 'package:alas_del_reino/features/digging/domain/collapse_room.dart';
import 'package:alas_del_reino/features/digging/domain/phreatic_gallery.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `cuevas_v3.md` §5, etapa 5: las tres bocas.
void main() {
  const sea = 12500.0;
  final geo = CaveGeology(42, sea);
  final o = (Vector3(1, 0.12, -0.3)..normalize()) * (sea - 25);
  final gal = PhreaticGallery(geo, o.x, o.y, o.z);
  final sw = Stopwatch()..start();
  final ledge = CaveMouth.ledge(gal);
  final ledgeUs = sw.elapsedMicroseconds;
  sw.reset();
  final crack = CaveMouth.crack(gal);
  final crackUs = sw.elapsedMicroseconds;
  sw.reset();
  final sink = CaveMouth.sinkhole(gal, CollapseRoom(gal));
  final sinkUs = sw.elapsedMicroseconds;

  Vector3 v3((double, double, double) p) => Vector3(p.$1, p.$2, p.$3);

  /// Un punto en el marco de la boca: [u] afuera, [v] de costado, [h]
  /// arriba desde el techo en el eje.
  Vector3 at(CaveMouth m, double u, double v, double h) {
    final out = v3(m.out), up = v3(m.up);
    return v3(m.origin) + out * u + up.cross(out) * v + up * h;
  }

  /// Las cajas de cada boca: (u, v, h) mín y máx.
  final boxes = {
    MouthKind.ledge: (
      lo: Vector3(-12, -12, ledge.valley - 1.5),
      hi: Vector3(14, 12, ledge.plateau + 1.5)
    ),
    MouthKind.crack: (
      lo: Vector3(-8, -8, crack.exitFloor - 2),
      hi: Vector3(crack.gap + 6, 8, crack.slotTop + 4)
    ),
    MouthKind.sinkhole: (
      lo: Vector3(-12, -12, sink.exitFloor - 1.5),
      hi: Vector3(12, 12, sink.room!.steps.last.roof + sink.cover + 2)
    ),
  };
  final mouths = [ledge, crack, sink];

  test('elige la boca según dónde corta', () {
    expect(CaveMouth.choose(slopeDeg: 5, onFracture: false, overRoom: true),
        MouthKind.sinkhole);
    expect(CaveMouth.choose(slopeDeg: 50, onFracture: true, overRoom: false),
        MouthKind.ledge);
    expect(CaveMouth.choose(slopeDeg: 25, onFracture: true, overRoom: false),
        MouthKind.crack);
    expect(CaveMouth.choose(slopeDeg: 25, onFracture: false, overRoom: false),
        MouthKind.ledge);
    // ignore: avoid_print
    print('armar: cornisa $ledgeUs µs, grieta $crackUs µs, dolina $sinkUs µs');
  });

  test('cornisa: el estrato duro sobresale 1–3 u; boca ancha y baja', () {
    final m = ledge;
    expect(m.faceAngle, greaterThanOrEqualTo(CaveMouth.cliffMin));
    double edge(double v, double h) {
      // Desde adentro de la roca hacia afuera, hasta el aire (sin facetas).
      var u = -6.0;
      while (u < 20) {
        final p = at(m, u, v, h);
        if (m.evaluateBase(p.x, p.y, p.z).distance < 0) return u;
        u += 0.02;
      }
      return u;
    }

    // Fuera de la boca: la cornisa contra la cara justo encima (corregida
    // por la inclinación de la cara entre las dos alturas).
    final v = m.mouthHalf + 4;
    final hl = 0.5 * m.ledgeThickness, ha = m.ledgeThickness + 0.3;
    final slant = (ha - hl) / math.tan(m.faceAngle * math.pi / 180);
    final out = edge(v, hl) - edge(v, ha) - slant;
    // La boca: ancho a media altura sobre alto en el eje, al ras de la cara.
    final hm = 0.5 * m.exitFloor;
    final u0 = edge(0, hm) - 0.3;
    var w = 0.0;
    for (var s = -12.0; s < 12; s += 0.05) {
      final p = at(m, u0, s, hm);
      if (m.evaluateBase(p.x, p.y, p.z).distance < 0) w += 0.05;
    }
    var hgt = 0.0;
    for (var h = m.exitFloor - 2; h < m.ledgeThickness; h += 0.05) {
      final p = at(m, u0, 0, h);
      if (m.evaluateBase(p.x, p.y, p.z).distance < 0) hgt += 0.05;
    }
    // ignore: avoid_print
    print('cornisa: cara ${m.faceAngle.toStringAsFixed(0)}°, sobresale '
        '${out.toStringAsFixed(2)} u, boca ${w.toStringAsFixed(1)} × '
        '${hgt.toStringAsFixed(1)} u (${(w / hgt).toStringAsFixed(2)}), '
        '${m.talus.length} bloques en el talud');
    expect(out, inInclusiveRange(0.8, 3.3));
    expect(w / hgt, inInclusiveRange(2, 4.2));
    expect(m.talus.length, greaterThanOrEqualTo(5));
  });

  test('cornisa: el talud llega cerca del labio (da subida)', () {
    final m = ledge;
    // Bajando desde 1 u afuera del labio: el primer piso.
    final u = m.talusTop / -math.tan(m.faceAngle * math.pi / 180) + 1;
    var h = m.exitFloor + 1;
    while (h > m.valley - 1) {
      final p = at(m, u, 0, h);
      if (m.distance(p.x, p.y, p.z) > 0) break;
      h -= 0.02;
    }
    // ignore: avoid_print
    print('talud a ${(m.exitFloor - h).toStringAsFixed(2)} u bajo el labio '
        '(valle a ${(m.exitFloor - m.valley).toStringAsFixed(2)} u)');
    expect(m.exitFloor - h, lessThan(1.6));
  });

  test('grieta: ranura de 0,8–2 u que se cierra arriba y saca el tubo', () {
    final m = crack;
    // A lo largo de la ranura al piso + 0,4: aire desde adentro del tubo
    // hasta afuera de la ladera (con facetas).
    final h = m.exitFloor + 0.4;
    var blocked = 0;
    for (var u = -3.0; u < m.gap + 2; u += 0.1) {
      // El medio de la ranura a esa distancia: barrer de costado.
      var found = false;
      for (var s = -2.0; s <= 2.0 && !found; s += 0.05) {
        final p = at(m, u, s, h);
        if (m.distance(p.x, p.y, p.z) < 0) found = true;
      }
      if (!found) blocked++;
    }
    // El ancho al piso, en la mitad del tramo de roca (sin facetas).
    var w = 0.0;
    for (var s = -3.0; s < 3; s += 0.01) {
      final p = at(m, 0.5 * m.gap, s, h);
      if (m.evaluateBase(p.x, p.y, p.z).distance < 0) w += 0.01;
    }
    // Arriba de la ranura, recién pasado el corte (bajo la ladera): roca.
    var above = 0.0;
    for (var s = -3.0; s < 3; s += 0.01) {
      final p = at(m, 0.5, s, m.slotTop + 0.2);
      if (m.evaluateBase(p.x, p.y, p.z).distance < 0) above += 0.01;
    }
    // ignore: avoid_print
    print('grieta: ${w.toStringAsFixed(2)} u al piso, cierra a '
        '${(m.slotTop - m.exitFloor).toStringAsFixed(1)} u, ladera '
        '${m.slopeAngle.toStringAsFixed(0)}°, ${m.gap.toStringAsFixed(1)} u de '
        'roca, tramos tapados $blocked');
    expect(blocked, 0);
    // El ancho medido es en el marco de la boca (la traza gira hasta 13°).
    expect(w, inInclusiveRange(CaveMouth.minSlot * 0.95, CaveMouth.maxSlot * 1.1));
    expect(above, 0);
  });

  test('dolina: pozo abierto al cielo hasta la sala, de borde quebrado', () {
    final m = sink, r = m.room!;
    final top = r.steps.last;
    final c = r.coneCenter;
    // Del cielo a la sala (el techo del escalón alto): aire todo el camino
    // (con facetas). Más abajo están el cono y sus bloques.
    var t = top.roof + m.cover + 1.5;
    var solid = 0;
    while (t > top.roof - 0.5) {
      final p = gal.pointAt(c.$1, c.$2, t);
      if (m.distance(p.$1, p.$2, p.$3) > 0) solid++;
      t -= 0.05;
    }
    // Paredes casi verticales: la planta de cada estrato a ≤ 0,7 u de la
    // del escalón alto; borde quebrado: no todas iguales.
    final offs = <double>{};
    for (final p in m.pit) {
      for (final d in [p.lo1 - top.lo1, top.hi1 - p.hi1, p.lo2 - top.lo2, top.hi2 - p.hi2]) {
        expect(d, inInclusiveRange(-0.41, 0.71));
        offs.add((d * 10).roundToDouble());
      }
    }
    // ignore: avoid_print
    print('dolina: ${m.pit.length} estratos, ${m.cover.toStringAsFixed(1)} u '
        'de techo, celdas tapadas $solid');
    expect(m.pit.length, greaterThanOrEqualTo(2));
    expect(offs.length, greaterThan(3));
    expect(solid, 0);
  });

  for (final m in mouths) {
    test('${m.kind.name}: sin roca suelta en el aire', () {
      final b = boxes[m.kind]!;
      const h = 0.25;
      final n = ((b.hi - b.lo) / h)..floor();
      final nu = n.x.toInt(), nv = n.y.toInt(), nh = n.z.toInt();
      final rock = List<bool>.filled(nu * nv * nh, false);
      int idx(int i, int j, int k) => (k * nv + j) * nu + i;
      for (var k = 0; k < nh; k++) {
        for (var j = 0; j < nv; j++) {
          for (var i = 0; i < nu; i++) {
            final p = at(m, b.lo.x + i * h, b.lo.y + j * h, b.lo.z + k * h);
            rock[idx(i, j, k)] = m.distance(p.x, p.y, p.z) > 0;
          }
        }
      }
      final seen = List<bool>.filled(rock.length, false);
      final stack = <int>[];
      for (var k = 0; k < nh; k++) {
        for (var j = 0; j < nv; j++) {
          for (var i = 0; i < nu; i++) {
            final edge = i == 0 || j == 0 || k == 0 ||
                i == nu - 1 || j == nv - 1 || k == nh - 1;
            final q = idx(i, j, k);
            if (edge && rock[q]) {
              seen[q] = true;
              stack.add(q);
            }
          }
        }
      }
      while (stack.isNotEmpty) {
        final q = stack.removeLast();
        final i = q % nu, j = (q ~/ nu) % nv, k = q ~/ (nu * nv);
        // 26 vecinos (como en el test de la sala).
        for (var c = 0; c < 27; c++) {
          final ii = i + c % 3 - 1, jj = j + (c ~/ 3) % 3 - 1, kk = k + c ~/ 9 - 1;
          if (ii < 0 || jj < 0 || kk < 0 || ii >= nu || jj >= nv || kk >= nh) {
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
      print('${m.kind.name}: roca suelta $loose celdas (caja $nu×$nv×$nh)');
      expect(loose, 0);
    }, timeout: const Timeout(Duration(minutes: 3)));

    test('${m.kind.name}: es un SDF (|∇| entre 0,9 y 1,1 en el 99 %) y barato',
        () {
      final b = boxes[m.kind]!;
      final r = math.Random(7);
      var ok = 0, cnt = 0;
      const e = 0.002;
      double d(Vector3 p) => m.distance(p.x, p.y, p.z);
      final ps = <Vector3>[];
      while (cnt < 12000) {
        final p = at(m, b.lo.x + r.nextDouble() * (b.hi.x - b.lo.x),
            b.lo.y + r.nextDouble() * (b.hi.y - b.lo.y),
            b.lo.z + r.nextDouble() * (b.hi.z - b.lo.z));
        ps.add(p);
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
      final sw = Stopwatch()..start();
      var acc = 0.0;
      for (final p in ps) {
        acc += d(p + Vector3(0.013, 0, 0));
      }
      final us = sw.elapsedMicroseconds / ps.length;
      // ignore: avoid_print
      print('${m.kind.name}: |∇| en rango ${(100 * ok / cnt).toStringAsFixed(2)} %, '
          '${us.toStringAsFixed(2)} µs por punto ($acc)');
      expect(ok / cnt, greaterThanOrEqualTo(0.99));
      expect(us, lessThan(10));
    });
  }
}
