import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La cuarta resolución de las bocas y barrancos lejanos
/// (`cuevas_v2.md` §13.10).
void main() {
  const config = PlanetConfig(seed: 42);
  final base = DigBase.of(config);
  final sea = config.radius;
  final field = CaveField(42, sea);
  double ground(Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    return base.radiusAt(f.face, f.u, f.v);
  }

  // Tierra alta (como en cuevas_v2_test).
  late final Vector3 up;
  {
    Vector3? found;
    for (var a = 20; a < 40 && found == null; a++) {
      final u = -1 + (a + 0.5) * 2 / 48, v = -1 + 25.5 * 2 / 48;
      if (base.radiusAt(0, u, v) > sea + 20) {
        found = VoxelGrid.direction(0, u, v);
      }
    }
    up = found!;
  }
  final e1 = up.cross(Vector3(0, 0, 1)).normalized();

  List<Vector3> points(DigChunkMesh m) => [
        for (var v = 0; v < m.positions.length ~/ 3; v++)
          Vector3(m.positions[v * 3], m.positions[v * 3 + 1],
                  m.positions[v * 3 + 2]) +
              m.origin,
      ];

  test('cuarta resolución: ~4 veces menos triángulos que la media, '
      'y la misma forma', () {
    var half = 0, quarter = 0;
    for (var a = -8; a <= 8; a += 2) {
      final dir = (up * sea + e1 * (a * 3.0)).normalized();
      final f = VoxelGrid.faceUv(dir);
      final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
      final g = ground(dir);
      for (final s in sectionsBetween(sea, g - 70, g - 16)) {
        final key = VoxelGrid.sectionKey(k, s);
        final m2 = buildDigSection(base, field, key, const [], 15, stride: 2);
        final m4 = buildDigSection(base, field, key, const [], 15, stride: 4);
        half += m2.triangleCount;
        quarter += m4.triangleCount;
        for (final p in points(m4).take(400)) {
          final gp = ground(p.normalized());
          expect(field.density(p.x, p.y, p.z, gp).abs(), lessThan(1.4));
        }
      }
    }
    expect(half, greaterThan(300));
    expect(quarter / half, inInclusiveRange(0.12, 0.4));
  });

  test('entre media y cuarta, el faldón de la cuarta tapa la rendija', () {
    var checked = 0;
    for (var a = -20; a <= 20 && checked < 20; a += 2) {
      final dir = (up * sea + e1 * (a * 3.0)).normalized();
      final f = VoxelGrid.faceUv(dir);
      final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
      final g = ground(dir);
      final list = sectionsBetween(sea, g - 70, g - 16).toList();
      for (var i = 0; i + 1 < list.length && checked < 20; i++) {
        final low = buildDigSection(
            base, field, VoxelGrid.sectionKey(k, list[i]), const [], 15,
            stride: 2);
        final high = buildDigSection(
            base, field, VoxelGrid.sectionKey(k, list[i + 1]), const [], 15,
            stride: 4, skirt: DigSides.low);
        if (low.isEmpty || high.isEmpty) continue;
        if ((low.touches & DigSides.high) == 0) continue;
        final top =
            sea + (list[i + 1] * VoxelGrid.sectionLayers) * VoxelGrid.layer;
        final hp = points(high);
        for (final p in points(low)) {
          if ((p.length - top).abs() > 0.35) continue;
          var best = double.infinity;
          for (final c in hp) {
            best = math.min(best, c.distanceTo(p));
          }
          expect(best, lessThan(0.9));
          checked++;
        }
      }
    }
    expect(checked, greaterThan(5));
  });
}
