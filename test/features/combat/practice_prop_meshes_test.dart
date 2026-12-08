import 'package:alas_del_reino/features/combat/data/arrow_mesh.dart';
import 'package:alas_del_reino/features/combat/data/practice_prop_meshes.dart';
import 'package:alas_del_reino/features/mount/data/mesh_arrays.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Cuántas caras miran hacia adentro de [center] (con la luz y el recorte
/// de caras de atrás se verían negras o no se verían).
int inward(MeshArrays m, Vector3 Function(Vector3 p) center) {
  final p = m.positions, n = m.normals;
  var bad = 0;
  for (var k = 0; k < p.length; k += 9) {
    final c = Vector3((p[k] + p[k + 3] + p[k + 6]) / 3,
        (p[k + 1] + p[k + 4] + p[k + 7]) / 3, (p[k + 2] + p[k + 5] + p[k + 8]) / 3);
    final normal = Vector3(n[k], n[k + 1], n[k + 2]);
    if ((c - center(c)).dot(normal) < -1e-9) bad++;
  }
  return bad;
}

void main() {
  test('caja, cilindro y esfera con las caras hacia afuera (§2)', () {
    final box = MeshArrays();
    PracticePropMeshes.box(box, Vector3(1, 2, 3), Vector3(0.4, 0.2, 0.6),
        Vector3(1, 1, 1));
    expect(inward(box, (_) => Vector3(1, 2, 3)), 0);
    for (final axis in [Vector3(0, 1, 0), Vector3(0, 0, 1)]) {
      final cyl = MeshArrays();
      PracticePropMeshes.cylinder(
          cyl, Vector3.zero(), axis, 0.3, 0.1, 0.12, 8, Vector3(1, 1, 1));
      // Afuera del eje en los lados; las tapas, afuera del centro.
      expect(inward(cyl, (_) => Vector3.zero()), 0);
    }
    final ball = MeshArrays();
    PracticePropMeshes.ball(ball, Vector3(0, 1, 0), 0.1, Vector3(1, 1, 1));
    expect(inward(ball, (_) => Vector3(0, 1, 0)), 0);
  });

  test('cada pieza del claro es una sola malla con algo adentro', () {
    for (final m in [
      PracticePropMeshes.sack(sackAt: 0.36),
      PracticePropMeshes.sack(sackAt: 0.36, band: true, cross: false),
      PracticePropMeshes.arm(0.55),
      PracticePropMeshes.target(radius: 0.3, y: 0.4),
      PracticePropMeshes.rack(),
      PracticePropMeshes.bannerPole(3.2),
    ]) {
      expect(m.triangleCount, greaterThan(10));
    }
  });

  test('la flecha (§18.17): punta en el origen, hacia −Z, del largo justo',
      () {
    final m = ArrowMesh.build();
    final b = m.bounds;
    expect(b.max.z, closeTo(0, 1e-9));
    expect(b.min.z, closeTo(-ArrowMesh.length, 0.01));
    expect(b.max.x - b.min.x, lessThan(0.04));
    // El astil, hacia afuera de su eje.
    expect(inward(m, (p) => Vector3(0, 0, p.z)), lessThan(m.triangleCount ~/ 2));
    final small = ArrowMesh.build(scale: 0.45).bounds;
    expect(small.min.z, closeTo(-ArrowMesh.length * 0.45, 0.01));
  });
}
