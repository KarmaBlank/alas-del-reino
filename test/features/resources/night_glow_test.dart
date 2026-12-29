import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/resources/data/cave_glow.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/surface_openings.dart';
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
        for (final n in field.buildNow(key, openings: const _None())) {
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
        final a = field.buildNow(key, openings: const _None()),
            b = other.buildNow(key, openings: const _None());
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
          expect(h, inInclusiveRange(0.0, FireflySwarm.high + 0.3));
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

  group('hongos de cueva (§21.4)', () {
    // Un túnel de 60 esferas a 6 u bajo el suelo, y una boca.
    final up = Vector3(0.3, 0.9, 0.2)..normalize();
    final side = up.cross(Vector3(1, 0, 0))..normalize();
    final tunnel = [
      for (var k = 0; k < 60; k++)
        DigOp.carve(up * 12494 + side * (k * 1.1), radius: 1.5),
    ];
    final mouth = {tunnel.first, tunnel[1]};

    test('en el piso de verdad, nunca en la boca ni flotando', () {
      final plants = CaveGlow.plants(tunnel, open: mouth);
      expect(plants, isNotEmpty);
      // Racimos de hongos y, desde `picar.md` §15.3, flores de cueva.
      final mushrooms = plants
          .where((n) => GlowSpecies.of(n.species) == GlowSpecies.caveMushroom);
      expect(mushrooms, isNotEmpty);
      expect(mushrooms.length, lessThan(tunnel.length * 0.5));
      for (final n in plants) {
        expect(GlowSpecies.of(n.species),
            anyOf(GlowSpecies.caveMushroom, GlowSpecies.caveFlower));
        expect(n.kind, NodeKind.glowPlant);
        // Sobre el borde de alguna esfera, no adentro de otra.
        var inside = 0, onEdge = 0;
        for (final o in tunnel) {
          final d = n.base.distanceTo(o.center);
          if (d < o.radius - 0.1) inside++;
          if ((d - o.radius).abs() < 0.1) onEdge++;
        }
        expect(inside, 0);
        expect(onEdge, greaterThan(0));
        for (final o in mouth) {
          expect(n.base.distanceTo(o.center), greaterThan(o.radius - 0.1));
        }
      }
      final ids = {for (final n in plants) n.id};
      expect(ids.length, plants.length, reason: 'ids únicos');
    });

    test('los mismos aunque cambie el orden', () {
      final a = CaveGlow.plants(tunnel, open: mouth);
      final b = CaveGlow.plants(tunnel.reversed.toList(), open: mouth);
      expect({for (final n in a) n.id}, {for (final n in b) n.id});
    });

    test('lo que se picó se lleva su piso', () {
      final before = CaveGlow.plants(tunnel, open: mouth);
      final n = before.first;
      final after = CaveGlow.plants(tunnel,
          open: mouth, carved: [DigOp.carve(n.base, radius: 0.6)]);
      expect(after.any((m) => m.id == n.id), isFalse);
    });

    test('brillan de día', () {
      const cave = {GlowSpecies.caveMushroom, GlowSpecies.caveFlower};
      for (final s in GlowSpecies.values) {
        expect(s.alwaysOn, cave.contains(s), reason: s.name);
      }
    });
  });
}

/// Sin cuevas: aquí se mira el reparto, no las bocas.
class _None implements SurfaceOpenings {
  const _None();
  @override
  bool anyNear(double x, double y, double z, double reach) => false;
  @override
  bool openAt(double x, double y, double z, double ground) => false;
}
