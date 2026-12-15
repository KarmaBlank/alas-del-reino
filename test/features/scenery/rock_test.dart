import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/scenery/data/rock_instances.dart';
import 'package:alas_del_reino/features/scenery/data/rock_variants.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_placement.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_records.dart';
import 'package:alas_del_reino/features/scenery/domain/rock_hull.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_fade.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Piedras de la escenografía v2 (`docs/specs/scenery_v2.md`).
void main() {
  const config = PlanetConfig(seed: 42);
  final variants = buildRockVariants(config.seed);

  group('variantes', () {
    test('hay 4 y la misma semilla da las mismas', () {
      expect(variants, hasLength(rockVariantCount));
      final again = buildRockVariants(config.seed);
      for (var v = 0; v < rockVariantCount; v++) {
        expect(again[v].lod0.positions, variants[v].lod0.positions);
      }
      final other = buildRockVariants(7);
      expect(other[0].lod0.positions, isNot(variants[0].lod0.positions));
    });

    test('redonda con facetas (§24.4): ≤ 220 triángulos', () {
      for (final v in variants) {
        expect(v.lod0.triangleCount, inInclusiveRange(40, 220));
        // Los dos niveles son la misma malla (el fundido no cambia nada).
        expect(identical(v.lod1, v.lod0), isTrue);
      }
    });

    // Aristas por posición (cada cara trae sus propios vértices).
    String key(Vector3 a, Vector3 b) {
      String k(Vector3 p) => '${(p.x * 1e4).round()},'
          '${(p.y * 1e4).round()},${(p.z * 1e4).round()}';
      final ka = k(a), kb = k(b);
      return ka.compareTo(kb) < 0 ? '$ka|$kb' : '$kb|$ka';
    }

    test('mallas cerradas: cada arista la comparten dos caras', () {
      for (final v in variants) {
        final m = v.lod0;
        Vector3 at(int i) => Vector3(m.positions[i * 3],
            m.positions[i * 3 + 1], m.positions[i * 3 + 2]);
        // Por cara (abanico): sus aristas de borde.
        final edges = <String, int>{};
        for (var t = 0; t < m.indices.length; t += 3) {
          for (var e = 0; e < 3; e++) {
            final k = key(at(m.indices[t + e]), at(m.indices[t + (e + 1) % 3]));
            edges[k] = (edges[k] ?? 0) + 1;
          }
        }
        // En una malla cerrada de triángulos cada arista sale 2 veces
        // (las diagonales del abanico, dentro de la cara, también).
        expect(edges.values.every((n) => n == 2), isTrue);
      }
    });

    test('las caras miran hacia afuera y son planas (facetas netas)', () {
      for (final v in variants) {
        final m = v.lod0;
        Vector3 at(int i) => Vector3(m.positions[i * 3],
            m.positions[i * 3 + 1], m.positions[i * 3 + 2]);
        Vector3 normal(int i) => Vector3(m.normals[i * 3],
            m.normals[i * 3 + 1], m.normals[i * 3 + 2]);
        // Centro del sólido: dentro de un convexo, toda cara le da la
        // espalda.
        final c = Vector3.zero();
        for (var i = 0; i < m.vertexCount; i++) {
          c.add(at(i));
        }
        c.scale(1 / m.vertexCount);
        for (var t = 0; t < m.indices.length; t += 3) {
          final a = m.indices[t], b = m.indices[t + 1], cc = m.indices[t + 2];
          final fn = (at(b) - at(a)).cross(at(cc) - at(a));
          expect(fn.dot(normal(a)), greaterThan(0));
          expect(normal(a).dot(at(a) - c), greaterThan(0));
          // §24.4: bordes suaves. La normal de cada vértice se abre hacia
          // la redondez, pero sigue cerca de la de su cara (la faceta se
          // ve): menos de ~50°.
          final face = fn.normalized();
          for (final i in [a, b, cc]) {
            expect(normal(i).dot(face), greaterThan(0.64));
          }
        }
      }
    });

    test('se asienta: la base bajo el suelo y la cima a su alto', () {
      for (var v = 0; v < rockVariantCount; v++) {
        final p = variants[v].lod0.positions;
        var lo = double.infinity, hi = -double.infinity;
        for (var i = 1; i < p.length; i += 3) {
          lo = math.min(lo, p[i]);
          hi = math.max(hi, p[i]);
        }
        expect(lo, lessThan(0));
        expect(hi, greaterThan(0));
        final h = rockVariantHeight(config.seed, v);
        expect(h, closeTo(variants[v].height, 1e-9));
        expect(hi, lessThan(h * 1.15));
        expect(hi, greaterThan(h * 0.6));
      }
    });

    test('las losas son más bajas que las redondeadas', () {
      double tall(int v) => variants[v].height;
      final slabs = slabVariants.map(tall).reduce(math.max);
      final round = roundRockVariants.map(tall).reduce(math.min);
      expect(slabs, lessThan(round));
    });
  });

  group('fundido (§4)', () {
    double cov(int lod, double d, {double age = 1e9, bool big = false}) =>
        SceneryFade.rockCoverage(
          lod: lod,
          distance: d,
          outStart: big
              ? SceneryFade.bigRockOutStart
              : SceneryFade.smallRockOutStart,
          outEnd:
              big ? SceneryFade.bigRockOutEnd : SceneryFade.smallRockOutEnd,
          age: age,
        );

    test('entre LOD0 y LOD1 nunca hay hueco ni doble', () {
      for (var d = 0.0; d <= 60; d += 0.25) {
        final c0 = cov(0, d), c1 = cov(1, d);
        expect(SceneryFade.visible(c0) + SceneryFade.visible(c1),
            closeTo(1, 1e-9), reason: 'a $d u');
        // Patrones complementarios: uno positivo y el otro negativo.
        if (c0 > 0 && c0 < 1) expect(c1, lessThan(0));
      }
    });

    test('cerca, solo el detalle; pasada la banda, solo el simple', () {
      expect(cov(0, 10), 1);
      expect(SceneryFade.visible(cov(1, 10)), 0);
      expect(cov(0, 40), 0);
      expect(cov(1, 40), 1);
    });

    test('las chicas se van antes que los peñones, de a poco', () {
      expect(cov(1, 110), closeTo(0.5, 1e-9));
      expect(cov(1, 130), 0);
      expect(cov(1, 130, big: true), 1);
      expect(cov(1, 520, big: true), closeTo(0.5, 1e-9));
      expect(cov(1, 600, big: true), 0);
    });

    test('lo que aparece entra con fundido', () {
      expect(cov(1, 50, age: 0), 0);
      expect(cov(1, 50, age: 0.25), closeTo(0.5, 1e-9));
      expect(cov(1, 50, age: 0.5), 1);
    });
  });

  group('reparto', () {
    final sampler = TerrainSampler(config);
    final level = config.maxLevel - 2;

    PatchKey find(bool Function(Biome) wanted) {
      final rng = math.Random(3);
      final n = 1 << level;
      while (true) {
        final k =
            PatchKey(rng.nextInt(6), level, rng.nextInt(n), rng.nextInt(n));
        final d = k.centerDirection;
        if (wanted(sampler.sample(d.x, d.y, d.z).biome)) return k;
      }
    }

    test('las colinas tienen piedras; cerca y lejos, las mismas', () {
      final k = find((b) => b == Biome.hills);
      final near = placeScenery(sampler, k, near: true);
      final far = placeScenery(sampler, k, near: false);
      expect(near.rockCount, greaterThan(5));
      expect(far.rocks, near.rocks);
      expect(placeScenery(sampler, k, near: true).rocks, near.rocks);
    });

    test('cada piedra: matriz sin espejar, sobre la tierra, datos válidos',
        () {
      final k = find((b) => b == Biome.hills);
      final r = placeScenery(sampler, k, near: false).rocks;
      for (var off = 0; off < r.length; off += recordStride) {
        final m = Matrix4.fromList(r.sublist(off, off + 16));
        expect(m.determinant(), greaterThan(0));
        final origin = Vector3(r[off + 12], r[off + 13], r[off + 14]);
        expect(origin.length, greaterThan(config.radius));
        final v = prototypeOf(r, off);
        expect(v, inInclusiveRange(0, rockVariantCount - 1));
        // Fundido de salida en orden; musgo entre 0 y 1, o la marca del
        // pasto encima (1 + k, `scenery_v2.md` §20.7).
        expect(r[off + 18], greaterThan(r[off + 17]));
        final moss = r[off + 23];
        if (moss > 1.1) {
          expect(moss, closeTo(grassCapAmount, 1e-6));
        } else {
          expect(moss, inInclusiveRange(0, 1.1));
        }
        // Los peñones (anchos) llegan más lejos.
        final width = Vector3(r[off], r[off + 1], r[off + 2]).length;
        expect(
          r[off + 18],
          width >= SceneryFade.bigRockWidth
              ? SceneryFade.bigRockOutEnd
              : SceneryFade.smallRockOutEnd,
        );
      }
    });

    // §20.6: el choque es el poliedro exacto de la malla (antes un
    // elipsoide que en la base de las losas dejaba ~0,6 u afuera).
    test('el choque cubre toda la malla y nada más', () {
      final k = find((b) => b == Biome.hills);
      final patch = placeScenery(sampler, k, near: true);
      final hulls = buildRockHulls(config.seed);
      final solids = <Obstacle>[];
      final o = patch.obstacles;
      for (var i = 0; i + Obstacle.stride <= o.length; i += Obstacle.stride) {
        final ob = Obstacle(Vector3(o[i], o[i + 1], o[i + 2]),
            Vector3(o[i + 3], o[i + 4], o[i + 5]), o[i + 6],
            halfLength: o[i + 7], squash: o[i + 8]);
        if (ob.isRock) solids.add(ob);
      }
      expect(solids, hasLength(patch.rockCount));
      final r = patch.rocks;
      for (var n = 0; n < solids.length; n++) {
        final off = n * recordStride;
        final ob = solids[n];
        final v = prototypeOf(r, off);
        expect(RockHull.variantOf(ob.squash), v);
        final m = Matrix4.fromList(r.sublist(off, off + 16));
        final pos = variants[v].lod0.positions;
        final nor = variants[v].lod0.normals;
        final width = Vector3(r[off], r[off + 1], r[off + 2]).length;
        for (var q = 0; q < pos.length; q += 3) {
          final local = Vector3(pos[q], pos[q + 1], pos[q + 2]);
          final world = m.transformed3(local);
          // Cada vértice (cada punta de una losa larga) está dentro.
          expect(ob.push(world, 0.01, hulls), isNotNull,
              reason: 'vértice $q de la piedra $n (variante $v)');
          // Un poco afuera del centro de su cara, ya no toca.
          if (q % 9 == 0) {
            final face = Vector3(nor[q], nor[q + 1], nor[q + 2]);
            final out = m.transformed3(local) +
                (m.getRotation().transformed(face)..normalize()) *
                    (0.03 * width + 0.02);
            final p = ob.push(out, 0.01, hulls);
            if (p != null) expect(p.length, lessThan(0.03 * width + 0.02));
          }
        }
        // Una esfera dentro sale del todo con su empuje.
        final inside = m.transformed3(Vector3(0, 0.1, 0));
        final push = ob.push(inside, 0.15, hulls)!;
        final again = ob.push(inside + push * 1.001, 0.15, hulls);
        expect(again == null || again.length < 1e-3, isTrue);
      }
    });

    test('una losa enorme e inclinada (la de la captura) también', () {
      final hulls = buildRockHulls(config.seed);
      final up = Vector3(0.3, 1, -0.2)..normalize();
      for (var v = 0; v < rockVariantCount; v++) {
        const width = 3.5, yaw = 2.3;
        final ob = Obstacle.rock(Vector3(5, 2, 1), up, width, v, yaw);
        final x = RockHull.sideAxis(up, yaw);
        final z = x.cross(up);
        final pos = variants[v].lod0.positions;
        var far = 0.0;
        for (var q = 0; q < pos.length; q += 3) {
          final w = Vector3(5, 2, 1) +
              (x * pos[q] + up * pos[q + 1] + z * pos[q + 2]) * width;
          expect(ob.push(w, 0.01, hulls), isNotNull);
          far = math.max(far, w.distanceTo(Vector3(5, 2, 1)));
        }
        // Lo descarta rápido solo más allá de su punta más lejana.
        expect(far, lessThan(width * (1 + RockHull.reachBeyondWidth)));
      }
    });

    test('nada bajo el agua', () {
      final k = find((b) => b == Biome.deepSea);
      expect(placeScenery(sampler, k, near: true).rockCount, 0);
    });
  });
}
