import 'dart:typed_data';
import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/data/ocean_builder.dart';
import 'package:alas_del_reino/features/planet/data/terrain_patch_builder.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/sea_waves.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/world/data/planet_flight_world.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  test('agua más cercana del casquete (para apagar el reflejo)', () {
    // rendimiento.md §7.1: sin agua antes del horizonte no hay reflejo.
    final cap = buildOceanCap(radius: 12500, rings: 60, segments: 16);
    final n = cap.positions.length ~/ 3;
    final dry = Float32List(n);
    expect(nearestWaterArc(cap.positions, dry, 12500), double.infinity);
    // Agua solo en el anillo 40: su arco es la distancia.
    final wet = Float32List(n);
    for (var j = 0; j < 16; j++) {
      wet[40 * 16 + j] = 5;
    }
    final y = cap.positions[40 * 16 * 3 + 1];
    final arc = math.acos((y + 12500) / 12500) * 12500;
    expect(nearestWaterArc(cap.positions, wet, 12500), closeTo(arc, 0.5));
  });

  const config = PlanetConfig(seed: 42);
  final sampler = TerrainSampler(config);
  const res = 8;
  const surfaceVertices = (res + 1) * (res + 1);

  group('buildTerrainPatch', () {
    final key = const PatchKey(2, 3, 5, 1);
    final mesh = buildTerrainPatch(sampler, key, res);

    test('rejilla más falda', () {
      expect(mesh.vertexCount, surfaceVertices + 4 * res);
      expect(mesh.colors.length, mesh.vertexCount * 4);
      for (final i in mesh.indices) {
        expect(i, lessThan(mesh.vertexCount));
      }
    });

    test('los triángulos de la superficie miran hacia afuera', () {
      final p = mesh.positions;
      // Solo la superficie: la falda es de doble cara a propósito.
      for (var t = 0; t < res * res * 6; t += 3) {
        final a = mesh.indices[t] * 3;
        final b = mesh.indices[t + 1] * 3;
        final c = mesh.indices[t + 2] * 3;
        final e1 = Vector3(
          p[b] - p[a],
          p[b + 1] - p[a + 1],
          p[b + 2] - p[a + 2],
        );
        final e2 = Vector3(
          p[c] - p[a],
          p[c + 1] - p[a + 1],
          p[c + 2] - p[a + 2],
        );
        final center = Vector3(p[a], p[a + 1], p[a + 2]);
        expect(
          e1.cross(e2).dot(center),
          greaterThan(0),
          reason: 'tri ${t ~/ 3}',
        );
      }
    });

    test('las normales apuntan hacia afuera', () {
      final p = mesh.positions, n = mesh.normals;
      for (var v = 0; v < mesh.vertexCount; v++) {
        final dot =
            p[v * 3] * n[v * 3] +
            p[v * 3 + 1] * n[v * 3 + 1] +
            p[v * 3 + 2] * n[v * 3 + 2];
        expect(dot, greaterThan(0));
      }
    });

    test('dos parches vecinos comparten borde y normales (sin costuras)', () {
      final right = buildTerrainPatch(sampler, const PatchKey(2, 3, 6, 1), res);
      for (var j = 0; j <= res; j++) {
        final a = (j * (res + 1) + res) * 3; // borde derecho del primero
        final b = (j * (res + 1)) * 3; // borde izquierdo del segundo
        for (var c = 0; c < 3; c++) {
          expect(right.positions[b + c], closeTo(mesh.positions[a + c], 1e-3));
          expect(right.normals[b + c], closeTo(mesh.normals[a + c], 1e-3));
        }
      }
    });

    test('la misma semilla da el mismo parche; otra semilla, otro', () {
      final again = buildTerrainPatch(sampler, key, res);
      expect(again.positions, mesh.positions);
      final other = buildTerrainPatch(
        TerrainSampler(config.copyWith(seed: 7)),
        key,
        res,
      );
      expect(other.positions, isNot(mesh.positions));
    });
  });

  group('TerrainLod', () {
    final lod = TerrainLod(
      radius: config.radius,
      maxLevel: config.maxLevel,
      maxElevation: config.maxElevation,
    );

    // Área en coordenadas de cara: las hojas deben cubrir las 6 caras
    // exactamente una vez (sin huecos ni parches encimados).
    double coverage(Set<PatchKey> leaves) =>
        leaves.fold(0.0, (s, k) => s + k.size * k.size);

    test('juntar parches de a 4 da un cuarto de draws con el mismo detalle',
        () {
      // rendimiento.md §7: un nivel menos, la mitad de splitFactor y el
      // doble de resolución por parche.
      final merged = TerrainLod(
        radius: config.radius,
        maxLevel: config.maxLevel - 1,
        splitFactor: 1.1,
        maxElevation: config.maxElevation,
      );
      for (final alt in [2.0, 40.0, 150.0]) {
        final camera = Vector3(0.3, config.radius + alt, 0.2);
        final before = lod.leaves(camera);
        final after = merged.leaves(camera);
        expect(coverage(after), closeTo(6 * 4, 1e-9));
        expect(after.length, lessThan(before.length * 0.4),
            reason: 'altura $alt: ${before.length} → ${after.length}');
        // La zona con el detalle más fino mide lo mismo (64 parches finos
        // de antes = 16 juntados).
        double fineArea(Set<PatchKey> s, int level) => coverage(
            s.where((k) => k.level == level).toSet());
        expect(fineArea(after, config.maxLevel - 1),
            closeTo(fineArea(before, config.maxLevel), 1e-12));
      }
    });

    test('anillos de resolución: entero cerca, mitad y cuarto lejos '
        '(rendimiento.md §7.3)', () {
      const m = 3, full = 256;
      final merged = TerrainLod(
        radius: config.radius,
        maxLevel: config.maxLevel - m,
        splitFactor: 2.2 / (1 << m),
        maxElevation: config.maxElevation,
        merge: m,
      );
      final top = merged.maxLevel;
      expect(merged.resolution(top, full), full);
      expect(merged.resolution(top - 1, full), full);
      expect(merged.resolution(top - 2, full), full ~/ 2);
      expect(merged.resolution(top - 3, full), full ~/ 4);
      expect(merged.resolution(0, full), full ~/ 4);
      expect(merged.resolution(0, full, rings: false), full);
      for (final alt in [2.0, 40.0, 150.0]) {
        final camera = Vector3(0.3, 1, 0.2).normalized() *
            (config.radius + alt);
        final leaves = merged.leaves(camera);
        int verts(bool rings) => leaves.fold(0, (s, k) {
              final r = merged.resolution(k.level, full, rings: rings);
              return s + (r + 1) * (r + 1);
            });
        // Lo que queda bajo la cámara, entero.
        final below = leaves.firstWhere((k) =>
            k.level >= top - 1 &&
            k.centerDirection.distanceTo(camera.normalized()) <
                merged.worldSize(k.level) / config.radius);
        expect(merged.resolution(below.level, full), full);
        // Menos de la mitad de los vértices.
        expect(verts(true), lessThan(verts(false) * 0.5),
            reason: 'altura $alt: ${verts(false)} → ${verts(true)}');
      }
    });

    test('juntando 4² y 4³, bajo la cámara sigue el detalle más fino (§4.8)',
        () {
      // Con el corte medido al centro del parche grande, con 4³ la
      // cámara quedaba «lejos» aunque estuviera encima: parches de nivel
      // 1–2 con vértices cada ~38 u.
      for (final m in [2, 3]) {
        final merged = TerrainLod(
          radius: config.radius,
          maxLevel: config.maxLevel - m,
          splitFactor: 2.2 / (1 << m),
          maxElevation: config.maxElevation,
          merge: m,
        );
        for (final dir in [
          Vector3(0.3, 0.8, 0.5),
          Vector3(-0.7, 0.2, 0.68),
          Vector3(0.01, -0.99, 0.12),
        ]) {
          for (final alt in [2.0, 40.0]) {
            final camera = dir.normalized() * (config.radius + alt);
            final leaves = merged.leaves(camera);
            expect(coverage(leaves), closeTo(6 * 4, 1e-9));
            // El parche bajo la cámara: el de centro más cercano.
            final up = camera.normalized();
            final under = leaves.reduce((a, b) =>
                a.centerDirection.distanceTo(up) <
                        b.centerDirection.distanceTo(up)
                    ? a
                    : b);
            expect(under.level, config.maxLevel - m,
                reason: 'merge $m, $dir a $alt u: nivel ${under.level}');
          }
        }
      }
    });

    test('lo que queda tras el horizonte no se subdivide', () {
      final camera = Vector3(0, config.radius + 2, 0);
      final leaves = lod.leaves(camera);
      // Del otro lado del planeta todo es tosco.
      final farSide = leaves.where((k) => k.centerDirection.y < -0.2);
      expect(farSide.every((k) => k.level <= 1), isTrue);
    });

    test('desde lejos, pocos parches toscos', () {
      final leaves = lod.leaves(Vector3(0, 0, config.radius * 6));
      expect(leaves.length, lessThanOrEqualTo(30));
      expect(coverage(leaves), closeTo(6 * 4, 1e-9));
    });

    test('a ras del suelo, máximo detalle cerca y cobertura completa', () {
      final camera = Vector3(0.3, 0.8, 0.5).normalized() * (config.radius + 2);
      final leaves = lod.leaves(camera);
      expect(coverage(leaves), closeTo(6 * 4, 1e-9));
      expect(leaves.map((k) => k.level), contains(config.maxLevel));
      // Con el planeta de radio 12 500 (dos niveles más) salen ~405.
      expect(leaves.length, lessThan(450));

      // El parche bajo la cámara es de los más finos.
      final under = leaves.reduce(
        (a, b) =>
            a.centerDirection.distanceTo(camera.normalized()) <
                b.centerDirection.distanceTo(camera.normalized())
            ? a
            : b,
      );
      expect(under.level, config.maxLevel);
    });
  });

  group('TerrainSampler', () {
    test('hay mar y tierra, y la altura queda en rango', () {
      final biomes = <Biome>{};
      var land = 0, total = 0;
      for (var i = 0; i < 40; i++) {
        for (var j = 0; j < 40; j++) {
          final x = i / 20 - 1, y = j / 20 - 1;
          final z2 = 1 - x * x - y * y;
          if (z2 < 0) continue;
          for (final z in [math.sqrt(z2), -math.sqrt(z2)]) {
            final s = sampler.sample(x, y, z);
            expect(s.elevation, inInclusiveRange(-1, 1));
            biomes.add(s.biome);
            total++;
            if (s.elevation > 0) land++;
          }
        }
      }
      final landRatio = land / total;
      expect(landRatio, inExclusiveRange(0.2, 0.85));
      expect(
        biomes,
        containsAll([Biome.shallowSea, Biome.beach, Biome.meadow]),
      );
    });
  });

  group('Oleaje', () {
    // Recorre el planeta y separa el agua en mar abierto y lagos.
    final rng = math.Random(5);
    final sea = <Vector3>[], lakes = <Vector3>[];
    while (sea.length < 40 || lakes.length < 10) {
      final d = Vector3(
        rng.nextDouble() * 2 - 1,
        rng.nextDouble() * 2 - 1,
        rng.nextDouble() * 2 - 1,
      );
      if (d.length2 < 0.01 || d.length2 > 1) continue;
      d.normalize();
      final e = sampler.elevation(d.x, d.y, d.z);
      if (e > 0) continue;
      final s = sampler.swell(d.x, d.y, d.z);
      // Mar hondo: más de 8 unidades bajo el agua.
      if (e * config.maxElevation < -8 && sea.length < 40) sea.add(d);
      // Un lago es agua hundida en tierra firme: su forma grande es tierra.
      if (s == 0 && lakes.length < 10) lakes.add(d);
    }

    test('los lagos quedan quietos y el mar abierto se mueve', () {
      for (final d in sea) {
        expect(sampler.swell(d.x, d.y, d.z), 1, reason: 'mar hondo: oleaje');
      }
      expect(lakes, isNotEmpty);

      // La física coincide: sobre un lago el agua no sube ni baja; en el
      // mar abierto sí.
      final world = PlanetFlightWorld(sampler);
      double range(Vector3 d) {
        var lo = double.infinity, hi = -double.infinity;
        for (var t = 0.0; t < 20; t += 0.5) {
          world.time = t;
          final r = world.surfaceRadius(d);
          lo = math.min(lo, r);
          hi = math.max(hi, r);
        }
        return hi - lo;
      }

      for (final d in lakes) {
        expect(range(d), 0);
      }
      expect(sea.map(range).reduce(math.max), greaterThan(0.1));
    });

    test('sobre lo bajo las olas no tapan la playa (water.md §17)', () {
      expect(SeaWaves.shore(0), 0);
      expect(SeaWaves.shore(-1), 0);
      expect(SeaWaves.shore(3), 1);
      expect(SeaWaves.shore(1.5), closeTo(0.5, 1e-9));
      // En calma la ola apagada no pasa la mitad de la hondura (con
      // tormenta la recorta [SeaWaves.shoreCap]).
      final calm = SeaWaves.calm();
      for (var d = 0.0; d <= 3; d += 0.05) {
        expect(calm.maxHeight * SeaWaves.shore(d), lessThan(0.5 * d + 1e-9),
            reason: 'hondura $d');
      }
      // La física igual: agua de menos de 1,5 u en el mar abierto, en
      // calma y con tormenta, nunca sube más de media hondura.
      final world = PlanetFlightWorld(sampler);
      final r = config.radius;
      final rng = math.Random(9);
      var found = 0;
      for (var i = 0; i < 400000 && found < 30; i++) {
        final d = Vector3(rng.nextDouble() * 2 - 1, rng.nextDouble() * 2 - 1,
            rng.nextDouble() * 2 - 1);
        if (d.length2 < 0.01 || d.length2 > 1) continue;
        d.normalize();
        final depth = -sampler.elevation(d.x, d.y, d.z) * config.maxElevation;
        if (depth <= 0 || depth > 1.5) continue;
        if (sampler.swell(d.x, d.y, d.z) < 0.2) continue;
        found++;
        for (final s in [0.0, 1.0]) {
          world.waves.storm = s;
          for (var t = 0.0; t < 20; t += 0.5) {
            world.time = t;
            expect(world.surfaceRadius(d) - r, lessThan(0.5 * depth + 1e-6),
                reason: 'hondura $depth, tormenta $s');
          }
        }
      }
      world.waves.storm = 0;
      expect(found, greaterThan(0), reason: 'agua baja con oleaje');
    });

    test('el mar se dibuja de lejos a cerca (water.md §19)', () {
      const segments = 16;
      final m = buildOceanCap(radius: 1000, rings: 12, segments: segments);
      int ring(int tri) => m.indices[tri * 3] ~/ segments;
      final count = m.indices.length ~/ 3;
      for (var t = 1; t < count; t++) {
        expect(ring(t), lessThanOrEqualTo(ring(t - 1) + 1));
      }
      expect(ring(0), greaterThan(ring(count - 1)));
    });

    test('el casquete del mar calcula su oleaje rápido', () {
      final cap = buildOceanCap(radius: config.radius);
      final frame = Matrix4.identity()
        ..setTranslation(sea.first * config.radius);
      final watch = Stopwatch()..start();
      final swell = oceanSwell(sampler, cap.positions, frame.storage);
      watch.stop();
      expect(swell.length, cap.positions.length ~/ 3);
      expect(swell.every((v) => v >= 0 && v <= 1), isTrue);
      // Corre en otro hilo, pero debe alcanzar a seguir a la cámara.
      expect(watch.elapsedMilliseconds, lessThan(400));
      // ignore: avoid_print
      print('oleaje del casquete: ${watch.elapsedMilliseconds} ms');
    });
  });
}
