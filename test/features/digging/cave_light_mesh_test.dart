import 'package:alas_del_reino/features/digging/data/cave_light.dart';
import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La luz horneada en las mallas de cueva (`cuevas_v2.md` §13.2).
void main() {
  const config = PlanetConfig(seed: 42);
  final base = DigBase.of(config);
  final sea = config.radius;
  final field = CaveField(42, sea);
  final up = Vector3(1, 0.1, 0.05).normalized();
  final f = VoxelGrid.faceUv(up);
  final keys = <int>[];
  for (var a = 0; a < 3; a++) {
    final k = VoxelGrid.chunkAtUv(f.face, f.u + a * 0.0004, f.v);
    final g = base.radiusAt(f.face, f.u, f.v);
    for (var depth = 16.0; depth < 60; depth += 9.6) {
      keys.add(VoxelGrid.sectionKey(
          k, VoxelGrid.sectionOfLayer(VoxelGrid.layerAt(sea, g - depth))));
    }
  }

  test('la densidad guardada por trabajo no cambia la luz ni los puntos', () {
    final alone = [
      for (final k in keys) buildDigSection(base, field, k, const [], 15),
    ];
    final shared = withLightCells(() => [
          for (final k in keys) buildDigSection(base, field, k, const [], 15),
        ]);
    for (var i = 0; i < keys.length; i++) {
      expect(shared[i].uvs, alone[i].uvs);
      expect(shared[i].spots, alone[i].spots);
    }
  });

  test('la roca de cueva lleva luz en uv.x (cielo, bloque, AO)', () {
    var rock = 0, lit = 0;
    for (final k in keys) {
      final m = buildDigSection(base, field, k, const [], 15);
      for (var v = 0; v < m.colors.length ~/ 4; v++) {
        if (m.colors[v * 4 + 3] >= 0.8) continue;
        rock++;
        expect(m.uvs[v * 2 + 1], 0, reason: 'sin alfombra de copas');
        final (s, b, ao) = CaveLight.decode(m.uvs[v * 2]);
        expect(s, inInclusiveRange(0, CaveLight.full));
        expect(b, inInclusiveRange(0, CaveLight.full));
        expect(ao, inInclusiveRange(0.0, 1.0));
        if (s > 0 || b > 0) lit++;
      }
    }
    expect(rock, greaterThan(0));
    // Algo de luz llega (hongos o cielo), pero no a todo.
    expect(lit, greaterThan(0));
    expect(lit, lessThan(rock));
  });
}
