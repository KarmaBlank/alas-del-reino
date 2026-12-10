import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/resources/data/small_node_field.dart';
import 'package:alas_del_reino/features/vegetation/data/lily_pad_field.dart';
import 'package:alas_del_reino/features/vegetation/data/lily_pad_mesh.dart';
import 'package:alas_del_reino/features/vegetation/domain/lily_pads.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Nenúfares (`water.md` §13).
void main() {
  group('reparto', () {
    final sampler = TerrainSampler(const PlanetConfig(seed: 42));
    final field = LilyPadField(SmallNodeField(sampler));
    final keys = [
      for (var face = 0; face < 6; face++)
        for (var i = 0; i < 12; i++)
          (face << 24) | ((5 + i * 13) << 12) | (8 + i * 11),
    ];
    final built = {for (final k in keys) k: field.buildNow(k)};

    test('solo en agua quieta y baja', () {
      var count = 0;
      for (final pads in built.values) {
        for (final p in pads) {
          count++;
          final d = p.dir;
          final r = sampler.config.radius, top = sampler.config.maxElevation;
          final e = sampler.elevation(d.x, d.y, d.z);
          final depth = e <= 0
              ? -e * top
              : (sampler.lakeLevel(d.x, d.y, d.z) ?? -1) - e * top;
          expect(depth, greaterThan(0.04), reason: 'en el agua');
          expect(depth, lessThanOrEqualTo(LilyRules.maxDepth + 1e-9));
          if (e <= 0) {
            expect(p.level, r);
          }
          expect(p.radius,
              inInclusiveRange(LilyRules.minRadius, LilyRules.maxRadius));
        }
      }
      expect(count, greaterThan(0), reason: 'debe haber alguno');
    });

    test('los mismos en cualquier PC', () {
      final other = LilyPadField(
          SmallNodeField(TerrainSampler(const PlanetConfig(seed: 42))));
      for (final k in keys.take(20)) {
        expect([for (final p in other.buildNow(k)) (p.id, p.flower, p.yaw)],
            [for (final p in built[k]!) (p.id, p.flower, p.yaw)]);
      }
    });

    test('alguno con flor, la mayoría sin', () {
      final all = built.values.expand((l) => l).toList();
      final flowers = all.where((p) => p.flower).length;
      expect(flowers, greaterThan(0));
      expect(flowers / all.length, lessThan(0.4));
    });
  });

  group('empuje', () {
    test('se aparta de quien pasa y vuelve a su sitio', () {
      final push = LilyPush();
      final away = Vector3(0.1, 0, 0);
      for (var i = 0; i < 30; i++) {
        push.advance(1 / 60, away);
      }
      expect(push.offset.x, greaterThan(0.05), reason: 'se corre afuera');
      expect(push.offset.length, lessThanOrEqualTo(LilyPush.maxOffset));
      for (var i = 0; i < 60 * 12; i++) {
        push.advance(1 / 60, null);
      }
      expect(push.offset.length, lessThan(0.02), reason: 'vuelve');
    });

    test('lejos no se mueve', () {
      final push = LilyPush();
      push.advance(1, Vector3(3, 0, 0));
      expect(push.resting, isTrue);
    });

    test('igual a 30 y a 60 cuadros', () {
      final a = LilyPush(), b = LilyPush();
      for (var i = 0; i < 60; i++) {
        a.advance(1 / 60, Vector3(0.2, 0, 0.1));
      }
      for (var i = 0; i < 30; i++) {
        b.advance(1 / 30, Vector3(0.2, 0, 0.1));
      }
      expect(a.offset.distanceTo(b.offset), lessThan(1e-9));
    });
  });

  test('mallas chicas y planas', () {
    final pad = LilyPadMesh.pad(), flower = LilyPadMesh.flower();
    expect(pad.maxY, lessThan(0.1));
    expect(pad.triangleCount, lessThanOrEqualTo(80));
    expect(flower.triangleCount, lessThanOrEqualTo(60));
  });
}
