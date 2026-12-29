import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El suelo cambia por zonas (`rendimiento.md` §10.15).
void main() {
  const r = 12500.0;
  const lod = TerrainLod(
      radius: r, maxLevel: 7, splitFactor: 2.2 / 8, maxElevation: 300, merge: 3);

  // Cubre todo una sola vez: las áreas suman las 6 caras y nadie está bajo
  // otro.
  void covers(Set<PatchKey> s) {
    var area = 0.0;
    for (final k in s) {
      area += math.pow(4, -k.level);
      for (var p = k.parent; p != null; p = p.parent) {
        expect(s.contains(p), isFalse, reason: '$k bajo $p');
      }
    }
    expect(area, closeTo(6, 1e-9));
  }

  test('nunca hay huecos ni encimados, falte lo que falte', () {
    final rnd = math.Random(3);
    Vector3 at() => Vector3(rnd.nextDouble() - 0.5, rnd.nextDouble() - 0.5,
        rnd.nextDouble() - 0.5)
      ..normalize()
      ..scale(r + 20);
    var shown = lod.leaves(at());
    for (var i = 0; i < 60; i++) {
      final wanted = lod.leaves(at());
      final ready = {
        ...shown,
        for (final k in wanted)
          if (rnd.nextInt(4) > 0) k,
      };
      final next = readyCover(wanted, shown, ready.contains);
      covers(next);
      expect(next.difference(ready), isEmpty);
      expect(readyCover(wanted, next, wanted.contains), wanted);
      shown = next;
    }
  });

  test('corriendo tras un salto, el suelo fino llega aunque siempre falte '
      'algo', () {
    var shown = lod.leaves(Vector3(0, r + 2, 0));
    final cache = {...shown};
    final start = Vector3(1, 0.3, 0.2).normalized();
    final side = start.cross(Vector3(0, 1, 0))..normalize();
    var steps = 0;
    while (steps < 200) {
      // 8 u/s, una vuelta cada 0,3 s.
      final cam = (start * r + side * (steps * 2.4)).normalized() * (r + 2);
      final wanted = lod.leaves(cam);
      final here = wanted.reduce((a, b) =>
          a.centerDirection.dot(cam) > b.centerDirection.dot(cam) ? a : b);
      final missing = wanted.difference(cache).toList()
        ..sort((a, b) => b.centerDirection
            .dot(cam)
            .compareTo(a.centerDirection.dot(cam)));
      cache.addAll(missing.take(6));
      shown = readyCover(wanted, shown, cache.contains);
      covers(shown);
      if (shown.contains(here)) break;
      steps++;
    }
    // ignore: avoid_print
    print('suelo fino tras $steps vueltas');
    expect(steps, lessThan(20));
  });
}
