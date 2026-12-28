import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_horizon.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `rendimiento.md` §10.11: lo que el horizonte da por tapado, un rayo fino
/// también lo ve tapado, desde cualquier ojo aceptado.
void main() {
  const config = PlanetConfig(seed: 7);
  final sampler = TerrainSampler(config);
  double ground(double x, double y, double z) =>
      config.radius + sampler.elevation(x, y, z) * config.maxElevation;

  bool rayBlocked(Vector3 eye, Vector3 p) {
    final len = eye.distanceTo(p);
    final n = math.max(40, len ~/ 1.5);
    for (var i = 1; i < n; i++) {
      final at = eye + (p - eye) * (i / n);
      final r = at.length;
      if (ground(at.x / r, at.y / r, at.z / r) > r) return true;
    }
    return false;
  }

  Vector3 near(math.Random r, Vector3 up, double from, double to) {
    final side = (Vector3(r.nextDouble() - .5, r.nextDouble() - .5,
        r.nextDouble() - .5)..normalize()).cross(up)
      ..normalize();
    final o = (from + (to - from) * r.nextDouble()) / config.radius;
    return up * math.cos(o) + side * math.sin(o);
  }

  test('nada visible se da por tapado', () {
    final r = math.Random(7);
    var hidden = 0, asked = 0, wrong = 0;
    for (var place = 0; place < 24; place++) {
      Vector3 up;
      do {
        up = Vector3(r.nextDouble() - .5, r.nextDouble() - .5,
            r.nextDouble() - .5)..normalize();
      } while (sampler.elevation(up.x, up.y, up.z) < 0.01);
      final eye = up * (ground(up.x, up.y, up.z) + 1 + r.nextDouble() * 12);
      final slack = 0.6 + r.nextDouble() * 5;
      final h = TerrainHorizon.build(
          eye: eye, slack: slack, radius: config.radius, ground: ground);
      for (var i = 0; i < 160; i++) {
        final d = near(r, up, 20, 1500);
        final half = 0.5 + r.nextDouble() * 6;
        final at = d * (ground(d.x, d.y, d.z) + half);
        asked++;
        if (!h.hides(at.x - half, at.y - half, at.z - half, at.x + half,
            at.y + half, at.z + half)) {
          continue;
        }
        hidden++;
        // Desde un ojo corrido, hacia las esquinas y el medio de la caja.
        for (var k = 0; k < 9; k++) {
          final off = (Vector3(r.nextDouble() - .5, r.nextDouble() - .5,
              r.nextDouble() - .5)..normalize()) * (slack * r.nextDouble());
          final p = k == 8
              ? at
              : at +
                  Vector3(k & 1 == 0 ? -half : half, k & 2 == 0 ? -half : half,
                      k & 4 == 0 ? -half : half);
          final from = eye + off;
          final fr = from.length;
          if (ground(from.x / fr, from.y / fr, from.z / fr) > fr) continue;
          if (!rayBlocked(from, p)) wrong++;
        }
      }
    }
    // ignore: avoid_print
    print('tapadas $hidden de $asked, mal $wrong');
    expect(wrong, 0);
    expect(hidden, greaterThan(asked ~/ 10));
  });

  test('el margen cubre lo que el terreno dibujado baja de la fórmula', () {
    const lod = TerrainLod(
        radius: 12500, maxLevel: 7, splitFactor: 2.2 / 8,
        maxElevation: 200, merge: 3);
    final r = math.Random(5);
    var worst = 0.0;
    for (var place = 0; place < 60; place++) {
      final up = Vector3(r.nextDouble() - .5, r.nextDouble() - .5,
          r.nextDouble() - .5)..normalize();
      final eye = up * (ground(up.x, up.y, up.z).clamp(12500, 13000) + 1.6);
      final leaves = lod.leaves(eye, detail: 2.2);
      for (var i = 0; i < 1500; i++) {
        final s = 8 * math.pow(60, r.nextDouble()).toDouble();
        final d = near(r, up, s, s);
        // Lo que usa el horizonte: lo más bajo entre direcciones vecinas.
        final turn = 2 * math.pi / TerrainHorizon.bins;
        var used = ground(d.x, d.y, d.z);
        for (final t in [-turn, turn]) {
          final q = Quaternion.axisAngle(up, t).rotated(d);
          used = math.min(used, ground(q.x, q.y, q.z));
        }
        final f = VoxelGrid.faceUv(d);
        late PatchKey k;
        for (var l = 0; l <= 7; l++) {
          final n = 1 << l;
          k = PatchKey(f.face, l, ((f.u + 1) / 2 * n).floor().clamp(0, n - 1),
              ((f.v + 1) / 2 * n).floor().clamp(0, n - 1));
          if (leaves.contains(k)) break;
        }
        final w = k.size / lod.resolution(k.level, 256);
        final fi = (f.u - k.u0) / w, fj = (f.v - k.v0) / w;
        final a = fi.floor(), b = fj.floor(), x = fi - a, y = fj - b;
        double h(int p, int q) {
          final v = k.direction(k.u0 + (a + p) * w, k.v0 + (b + q) * w);
          return ground(v.x, v.y, v.z);
        }

        // El más bajo de los dos cortes posibles de la celda.
        final h00 = h(0, 0), h10 = h(1, 0), h01 = h(0, 1), h11 = h(1, 1);
        final one = x > y
            ? h00 + x * (h10 - h00) + y * (h11 - h10)
            : h00 + y * (h01 - h00) + x * (h11 - h01);
        final two = x + y < 1
            ? h00 + x * (h10 - h00) + y * (h01 - h00)
            : h11 + (1 - x) * (h01 - h11) + (1 - y) * (h10 - h11);
        final low = used - math.min(one, two);
        worst = math.max(worst, low / TerrainHorizon.margin(s));
      }
    }
    // ignore: avoid_print
    print('usa ${(worst * 100).round()} % del margen');
    expect(worst, lessThan(1));
  });

  test('lo cavado no tapa y lo cercano siempre se dibuja', () {
    // Un muro redondo de 40 u de alto a 60–80 u.
    const flat = 12500.0;
    final eye = Vector3(0, flat + 2, 0);
    double wall(double x, double y, double z) {
      final s = math.acos(y.clamp(-1, 1)) * flat;
      return s > 55 && s < 85 ? flat + 40 : flat;
    }

    TerrainHorizon of([Float64List? holes]) => TerrainHorizon.build(
        eye: eye, slack: 3, radius: flat, ground: wall, holes: holes);
    bool hides(TerrainHorizon h, double x, [double r = 2]) =>
        h.hides(x - r, flat - r, -r, x + r, flat + r, r);
    final h = of();
    expect(hides(h, 200), isTrue);
    expect(hides(h, -200), isTrue);
    expect(hides(h, 30), isFalse);
    expect(h.hides(-300, flat - 2, -300, 300, flat + 2, 300), isFalse);
    final cut = of(Float64List.fromList(
        [for (var x = 50.0; x < 90; x += 2) ...[x, flat, 0.0]]));
    expect(hides(cut, 200), isFalse);
    expect(hides(cut, -200), isTrue);
  });

  test('cuánto cuesta', () {
    final up = Vector3(0.3, 0.5, 0.8)..normalize();
    final eye = up * (ground(up.x, up.y, up.z) + 2);
    late TerrainHorizon h;
    final w = Stopwatch()..start();
    for (var i = 0; i < 10; i++) {
      h = TerrainHorizon.build(
          eye: eye, slack: 4, radius: config.radius, ground: ground);
    }
    final build = w.elapsedMicroseconds / 10000;
    w.reset();
    var n = 0;
    for (var i = 0; i < 200000; i++) {
      final x = eye.x + 200 + i % 300;
      if (h.hides(x, eye.y, eye.z, x + 4, eye.y + 4, eye.z + 4)) n++;
    }
    // ignore: avoid_print
    print('armar $build ms · preguntar '
        '${(w.elapsedMicroseconds / 200000).toStringAsFixed(3)} µs ($n)');
  });
}
