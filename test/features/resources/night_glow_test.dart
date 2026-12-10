import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/resources/data/glow_meshes.dart';
import 'package:alas_del_reino/features/resources/data/small_node_field.dart';
import 'package:alas_del_reino/features/resources/domain/night_glow.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Plantas que brillan y luciérnagas (`scenery_v2.md` §21).
void main() {
  group('brillo con la noche', () {
    test('nada de día, pleno de noche, sube sin saltos', () {
      expect(GlowPlants.strength(0), 0);
      expect(GlowPlants.strength(0.1), 0);
      expect(GlowPlants.strength(1), closeTo(1, 1e-9));
      var last = 0.0;
      for (var i = 0; i <= 100; i++) {
        final k = GlowPlants.strength(i / 100);
        expect(k, greaterThanOrEqualTo(last));
        expect(k - last, lessThan(0.05), reason: 'fundido, no de golpe');
        last = k;
      }
    });

    test('el pulso no apaga ni enciende de más', () {
      for (final s in GlowSpecies.values) {
        for (var t = 0.0; t < 30; t += 0.37) {
          final p = GlowPlants.pulse(s, t);
          expect(p, inInclusiveRange(0.85, 1.0));
        }
      }
    });
  });

  test('cada especie tiene tallo y parte que brilla', () {
    for (final s in GlowSpecies.values) {
      final m = GlowMeshes.of(s);
      expect(m.body.triangleCount, greaterThan(0), reason: s.name);
      expect(m.glow.triangleCount, greaterThan(0), reason: s.name);
      expect(m.body.maxY, lessThan(0.4), reason: '${s.name}: planta chica');
    }
  });

  group('reparto por semilla', () {
    final sampler = TerrainSampler(const PlanetConfig(seed: 42));
    final field = SmallNodeField(sampler);
    final keys = [
      for (var face = 0; face < 6; face++)
        for (var i = 0; i < 6; i++) (face << 24) | ((10 + i * 9) << 12) | (12 + i * 7),
    ];

    test('solo en bosque, pantano u orilla, y la especie del lugar', () {
      var count = 0;
      for (final key in keys) {
        for (final n in field.buildNow(key)) {
          if (n.kind != NodeKind.glowPlant) continue;
          count++;
          final d = n.base.normalized();
          final t = sampler.sample(d.x, d.y, d.z);
          final shore = t.elevation <= 0.004;
          if (shore) {
            expect(GlowSpecies.of(n.species), GlowSpecies.flower);
          } else {
            expect(GlowPlants.odds.keys, contains(t.biome));
            if (t.biome == Biome.coldForest) {
              expect(GlowSpecies.of(n.species), GlowSpecies.fern);
            }
          }
        }
      }
      expect(count, greaterThan(0), reason: 'debe haber alguna');
    });

    test('las mismas en cualquier PC (misma semilla, mismo id)', () {
      final other = SmallNodeField(TerrainSampler(const PlanetConfig(seed: 42)));
      for (final key in keys.take(12)) {
        final a = field.buildNow(key), b = other.buildNow(key);
        expect([for (final n in a) (n.id, n.kind, n.species)],
            [for (final n in b) (n.id, n.kind, n.species)]);
      }
    });
  });

  group('luciérnagas', () {
    FireflySwarm swarm([int seed = 3]) =>
        FireflySwarm(Vector3(0, 100, 0), Vector3(0, 1, 0), seed);

    test('vagan cerca de su lugar, a poca altura', () {
      final s = swarm();
      final far = Vector3(50, 100, 50);
      for (var i = 0; i < 60 * 30; i++) {
        s.advance(1 / 60, far);
        for (final f in s.flies) {
          final d = f.position - s.anchor;
          final h = d.y;
          expect(h, inInclusiveRange(0.0, 1.0));
          expect(Vector2(d.x, d.z).length, lessThan(FireflySwarm.radius + 0.6));
        }
      }
    });

    test('se prenden y se apagan', () {
      final s = swarm();
      final f = s.flies.first;
      var lo = 1.0, hi = 0.0;
      for (var i = 0; i < 60 * 8; i++) {
        s.advance(1 / 60, Vector3(50, 100, 50));
        final b = s.brightness(f);
        if (b < lo) lo = b;
        if (b > hi) hi = b;
      }
      expect(lo, lessThan(0.15));
      expect(hi, greaterThan(0.9));
    });

    test('se apartan del viajero', () {
      final s = swarm();
      final me = s.flies.first.position.clone();
      for (var i = 0; i < 60; i++) {
        s.advance(1 / 60, me);
      }
      for (final f in s.flies) {
        expect(f.position.distanceTo(me), greaterThan(FireflySwarm.shy * 0.6));
      }
    });

    test('igual con la misma semilla, a cualquier ritmo de cuadros', () {
      final a = swarm(), b = swarm();
      final me = Vector3(50, 100, 50);
      for (var i = 0; i < 120; i++) {
        a.advance(1 / 60, me);
      }
      for (var i = 0; i < 60; i++) {
        b.advance(1 / 30, me);
      }
      for (var k = 0; k < a.flies.length; k++) {
        expect(a.flies[k].position.distanceTo(b.flies[k].position), lessThan(1e-9));
      }
    });
  });
}
