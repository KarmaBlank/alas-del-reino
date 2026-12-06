import 'dart:math' as math;

import 'package:alas_del_reino/features/camp/data/ground_decal_mesh.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  test('la caída es suave y llega a 0 en el borde, sin escalón', () {
    expect(GroundDecalMesh.falloff(0), 1);
    expect(GroundDecalMesh.falloff(1), 0);
    expect(GroundDecalMesh.falloff(1.2), 0);
    var prev = 1.0;
    for (var i = 1; i <= 20; i++) {
      final v = GroundDecalMesh.falloff(i / 20);
      expect(v, lessThanOrEqualTo(prev));
      // Sin saltos grandes entre muestras vecinas.
      expect(prev - v, lessThan(0.2));
      prev = v;
    }
  });

  test('cada vértice queda pegado al suelo aunque haya lomas', () {
    const base = 100.0;
    // Un suelo con lomas: el radio cambia con la dirección.
    double surface(Vector3 d) => base + 0.3 * math.sin(d.x * 40) + 0.2 * d.z;
    final center = Vector3(0, base, 0);
    final m = GroundDecalMesh.build(
      center: center,
      up: Vector3(0, 1, 0),
      major: Vector3(1, 0, 0),
      rMajor: 1.4,
      rMinor: 1.4,
      surface: surface,
      lift: 0.02,
    );
    for (var i = 0; i < m.pos.length; i += 3) {
      final p = Vector3(m.pos[i], m.pos[i + 1], m.pos[i + 2]) + center;
      final want = surface(p.normalized()) + 0.02;
      expect(p.length, closeTo(want, 1e-4)); // vector_math va en float32
    }
    // Centro opaco, borde transparente.
    expect(m.col[3], 1);
    expect(m.col.last, 0);
  });

  test('elipse: el eje mayor va hacia donde se pide', () {
    final center = Vector3(0, 50, 0);
    final m = GroundDecalMesh.build(
      center: center,
      up: Vector3(0, 1, 0),
      major: Vector3(0, 0, 1),
      rMajor: 0.3,
      rMinor: 0.1,
      surface: (_) => 50,
      rings: 2,
      segments: 4,
    );
    var maxZ = 0.0, maxX = 0.0;
    for (var i = 0; i < m.pos.length; i += 3) {
      maxX = math.max(maxX, m.pos[i].abs());
      maxZ = math.max(maxZ, m.pos[i + 2].abs());
    }
    expect(maxZ, closeTo(0.3, 0.01));
    expect(maxX, closeTo(0.1, 0.01));
  });
}
