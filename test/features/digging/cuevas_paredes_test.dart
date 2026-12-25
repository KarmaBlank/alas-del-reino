import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/cave_v3_switch.dart';
import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/cavern_decor.dart';
import 'package:alas_del_reino/features/digging/domain/dig_caves.dart';
import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/guide/data/practice_site.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las cuevas en las paredes empinadas (`cuevas_v2.md` §13.11).
void main() {
  test('una pared pelada en la zona nevada es piedra; la nevada, nieve', () {
    const rock = LinearColor(0.20, 0.17, 0.14);
    const white = LinearColor(0.9, 0.92, 0.95);
    expect(DigRules.layer(Biome.snow, rock, 0), DigMaterial.stone);
    expect(DigRules.layer(Biome.snow, white, 0), DigMaterial.snow);
    expect(DigRules.layer(Biome.snow, white, 2), DigMaterial.stone);
  });

  for (final seed in [42, 7]) {
    final config = PlanetConfig(seed: seed);
    final base = DigBase.of(config);
    final sea = config.radius;
    double ground(Vector3 d) {
      final f = VoxelGrid.faceUv(d);
      final g = base.at(f.face, f.u, f.v);
      return g.wet ? sea : g.radius;
    }

    final start = PracticeSite.startOf(TerrainSampler(config));
    final regions = <(int, int, int)>{
      for (var r = 0.0; r <= 3000; r += 150) ...DigCaves.regionsNear(start, r),
    };

    test('semilla $seed: ningún barranco cava en una pared', () {
      var ravines = 0, carved = 0;
      for (final r in regions) {
        // Sin el campo, solo quedan las esferas de los barrancos.
        final b = DigCaves.bigOf(seed, r, ground, sea);
        ravines += b.ravines.length;
        for (final o in b.ops) {
          if (o.kind != DigOpKind.carve) continue;
          final up = o.center.normalized();
          final g = ground(up);
          // Las de arriba, que son las que abren el suelo.
          if (g - o.center.length > 1) continue;
          carved++;
          final (e1, e2) = CavernDecor.axes(up);
          var steep = 0.0;
          for (final d in [e1, -e1, e2, -e2]) {
            final q = (up * g + d * 3.0).normalized();
            steep = math.max(steep, (ground(q) - g).abs() / 3);
          }
          // La generación mira a lo largo y de costado; aquí, en otros
          // ejes: √2 de margen.
          expect(steep, lessThan(DigCaves.ravineSlopeTo * math.sqrt2 + 0.1));
        }
      }
      expect(ravines, greaterThan(3));
      expect(carved, greaterThan(100));
    });

    test('semilla $seed: todas las regiones se arman, con o sin barranco', () {
      final field = caveFieldOf(config, base);
      for (var t = 0; t < 250; t++) {
        final r = (t % 6, 2 + (t * 11) % 44, 2 + (t * 5) % 44);
        final big = DigCaves.bigOf(seed, r, ground, sea, field: field);
        // Sin barranco ni boca no quedan huecos sueltos.
        if (big.ravines.isEmpty && big.openings.isEmpty) {
          expect(big.ops, isEmpty, reason: '$r');
        }
        DigCaves.caveOf(seed, r, ground, sea, field: field);
      }
    });

    test('semilla $seed: los túneles van por dentro de las paredes', () {
      final field = caveFieldOf(config, base);
      var tunnels = 0, out = 0;
      // La montaña donde se vio la raja (2026-12-25), con 2,5 km alrededor.
      final c = Vector3(12314.959, -1372.336, -1750.234).normalized() * sea;
      final near = {
        for (var r = 0.0; r <= 2500; r += 150) ...DigCaves.regionsNear(c, r),
      };
      for (final r in near) {
        final net = DigCaves.networkOf(seed, r, ground, sea, field: field);
        if (net == null) continue;
        // Las bocas, los pozos y los enlaces sí salen o van justos.
        final skip = [
          ...net.entrances,
          ...net.links,
          for (final s in net.shafts) ...[s.top, s.foot],
        ];
        for (final o in net.ops) {
          if (o.kind != DigOpKind.carve || o.radius > 2.2) continue;
          final p = o.center, up = p.normalized();
          if (skip.any((s) => (s - up * s.dot(up)).length < 8)) continue;
          tunnels++;
          final (a, b) = CavernDecor.axes(up);
          for (var k = 0; k < 8; k++) {
            final t = k * math.pi / 4;
            final side = a * math.cos(t) + b * math.sin(t);
            if (ground((p + side * o.radius).normalized()) < p.length) {
              out++;
              break;
            }
          }
        }
      }
      expect(tunnels, greaterThan(1000));
      expect(out / tunnels, lessThan(0.01));
    });

    test('semilla $seed: una boca no raja la pared de arriba abajo', () {
      final field = caveFieldOf(config, base);
      final raw = CaveField(seed, sea);
      var walls = 0;
      for (final r in regions) {
        for (final m in DigCaves.bigOf(
          seed,
          r,
          ground,
          sea,
          field: field,
        ).openings) {
          final up = m.normalized();
          final g0 = base
              .at(
                VoxelGrid.faceUv(up).face,
                VoxelGrid.faceUv(up).u,
                VoxelGrid.faceUv(up).v,
              )
              .radius;
          final (e1, e2) = CavernDecor.axes(up);
          for (var x = -4.0; x <= 4; x += 2) {
            for (var y = -4.0; y <= 4; y += 2) {
              final q = (m + e1 * x + e2 * y).normalized();
              final g = ground(q);
              final p = q * g;
              final t = field.topAt(p.x, p.y, p.z, g);
              if ((g - g0).abs() >= CaveField.entranceBandOut) {
                if (raw.topAt(p.x, p.y, p.z, g) < CaveField.top - 1) walls++;
                expect(t, closeTo(CaveField.top, 1e-6));
              } else if ((g - g0).abs() <= CaveField.entranceBand) {
                expect(t, closeTo(raw.topAt(p.x, p.y, p.z, g), 1e-6));
              }
            }
          }
        }
      }
      expect(walls, greaterThan(0), reason: 'no pasó por ninguna pared');
    });
  }
}
