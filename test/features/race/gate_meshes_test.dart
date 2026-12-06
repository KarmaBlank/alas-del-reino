import 'package:alas_del_reino/features/race/data/gate_meshes.dart';
import 'package:alas_del_reino/features/race/domain/race.dart';
import 'package:alas_del_reino/features/race/domain/terrain_course.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `carreras_tierra_agua.md` §7: mallas chicas, facetadas y bien armadas.
void main() {
  void expectSound(MeshArrays m) {
    for (var t = 0; t < m.triangleCount; t++) {
      final [a, b, c] = [for (var k = 0; k < 3; k++) m.indices[t * 3 + k]];
      final n = m.normal(a);
      expect(n.length, closeTo(1, 1e-4));
      final face = (m.position(b) - m.position(a)).cross(
        m.position(c) - m.position(a),
      );
      // El orden de los vértices y la normal dicen lo mismo.
      expect(face.dot(n), greaterThan(0));
    }
  }

  test('arco de piedra: ≤ 160 triángulos, deja pasar el aro', () {
    const lift = TerrainCourse.landGateHeight;
    final m = GateMeshes.arch(lift: lift);
    expect(m.triangleCount, lessThanOrEqualTo(160));
    expectSound(m);
    for (var i = 0; i < m.vertexCount; i++) {
      final p = m.position(i);
      if (p.x.abs() < RaceRing.radius - 0.9) {
        // Solo el dintel cruza el paso, y por encima del aro.
        expect(p.y, greaterThan(lift + RaceRing.radius));
      }
    }
  });

  test('boyas, poste, muelle y arena: chicos y bien armados', () {
    final buoys = GateMeshes.buoys();
    expect(buoys.triangleCount, lessThanOrEqualTo(120));
    expectSound(buoys);
    expectSound(GateMeshes.post());
    expectSound(GateMeshes.dock());
    final arena = GateMeshes.arena(radius: 14, banner: Vector3(0.8, 0.2, 0.2));
    expectSound(arena);
    expect(arena.triangleCount, lessThanOrEqualTo(400));
  });
}
