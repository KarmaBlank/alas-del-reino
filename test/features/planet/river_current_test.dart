import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/river_current.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  test('flow: a lo largo del cauce, hacia el mar y quieto en la orilla', () {
    final up = Vector3(0, 1, 0);
    // La rareza sube hacia +X: el cauce va en Z. El mar queda hacia +Z
    // (ahí baja la continentalidad).
    final gw = Vector3(1, 0, 0), gc = Vector3(0, 0, -1);
    final v = RiverCurrent.flow(up, gw, gc, 0);
    expect(v.z, closeTo(RiverCurrent.speed, 1e-5));
    expect(v.x.abs() + v.y.abs(), lessThan(1e-5));
    // Con el mar del otro lado, al revés.
    expect(RiverCurrent.flow(up, gw, -gc, 0).z, lessThan(0));
    // En la orilla, quieto.
    expect(RiverCurrent.flow(up, gw, gc, 1).length, lessThan(1e-5));
    expect(RiverCurrent.flow(up, gw, gc, 0.6).length,
        inExclusiveRange(0, RiverCurrent.speed));
  });

  test('los ríos de la semilla corren por su cauce y el mar no tiene corriente',
      () {
    const config = PlanetConfig(seed: 42);
    final sampler = TerrainSampler(config);
    final river = RiverCurrent(sampler);
    final r = config.radius;
    final rng = math.Random(7);
    var found = 0, stayed = 0, steps = 0, sea = 0;
    for (var k = 0; k < 40000 && found < 6; k++) {
      final d = Vector3(rng.nextDouble() * 2 - 1, rng.nextDouble() * 2 - 1,
              rng.nextDouble() * 2 - 1)
        ..normalize();
      final c = sampler.climate(d.x, d.y, d.z, shapeOnly: true);
      if (c.continentalness < -0.3 && sea < 3) {
        // Mar abierto: nada.
        expect(river.at(d * r).length, 0);
        sea++;
        continue;
      }
      if (c.weirdness.abs() > 0.03) continue;
      if (sampler.groundHeight(d.x, d.y, d.z) > -1.0) continue;
      final v = river.at(d * r);
      if (v.length == 0) continue;
      found++;
      expect(v.dot(d).abs(), lessThan(1e-4)); // tangente
      expect(v.length, lessThanOrEqualTo(RiverCurrent.speed + 1e-5));
      // Seguir la corriente 30 u (de a 2 u): casi siempre sigue en el agua.
      final p = d * r;
      for (var s = 0; s < 15; s++) {
        final w = river.at(p);
        if (w.length == 0) break;
        p.add(w.normalized() * 2.0);
        p.scale(r / p.length);
        final q = p.normalized();
        steps++;
        if (sampler.groundHeight(q.x, q.y, q.z) < 0) stayed++;
      }
    }
    expect(found, greaterThan(0), reason: 'no encontré ríos en la semilla');
    expect(sea, greaterThan(0));
    expect(stayed / steps, greaterThan(0.8));
  });
}
