import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'cluster_geometry.dart';
import 'leaf_atlas.dart';
import 'leaf_geometry.dart';
import 'mesh_arrays.dart';

/// Atlas del arbusto de rosetas (`vegetacion_matematica.md` §3.14): las
/// casillas de mata son rosetas de hojas en punta.
final rosetteClumpAtlas = buildClumpAtlas(LeafKind.pointed, rosettes: true);

/// Arbusto de rosetas (`vegetacion_matematica.md` §3.14, etapa 2): una
/// cúpula de matas-roseta que miran a la cámara (§3.10), con un núcleo
/// oscuro que tapa el hueco del medio.
///
/// - Las matas van en una espiral de Fibonacci sobre la cúpula
///   (`center`, `radii`), a 0,82 de su radio, sin las de abajo (y < −0,3):
///   [count] en el LOD0 de ancho [width].
/// - Color: del verde hondo abajo al lima arriba y del lado del sol; la
///   oclusión baja hacia la base (0,55 → 1).
/// - LOD1: [count1] matas de ancho [width1], 14 % más claras (como el
///   roble, §3.13: el paso no se nota).
({MeshArrays lod0, MeshArrays lod1}) buildRosetteBush(int seed,
    {required double height, int count = 34, int count1 = 12,
    double? width, double? width1}) {
  final center = Vector3(0, 0.46 * height, 0);
  final radii = Vector3(0.5 * height, 0.48 * height, 0.5 * height);
  final w0 = width ?? 0.46 * height, w1 = width1 ?? 0.76 * height;
  MeshArrays lod(int n, double w, double tint, int salt) {
    final rng = math.Random(seed * 7919 + salt);
    final b = MeshBuilder();
    _core(b, center, radii * 0.72, Vector3(0.05, 0.2, 0.09) * tint);
    final turn = rng.nextDouble() * 2 * math.pi;
    final dirs = [
      for (final d in fibonacciSphere((n * 1.45).round()))
        if (d.y > -0.3) d,
    ];
    final sun = Vector3(-0.45, 0.8, 0.4)..normalize();
    final faces = <(int, int, int)>[];
    for (final d0 in dirs.take(n)) {
      final d = (Matrix3.rotationY(turn) * d0)..normalize();
      final at = center +
          Vector3(d.x * radii.x, d.y * radii.y, d.z * radii.z) *
              (0.82 + 0.08 * rng.nextDouble());
      final h = ((at.y - (center.y - radii.y)) / (2 * radii.y)).clamp(0.0, 1.0);
      final lit = (d.dot(sun) * 0.5 + 0.5).clamp(0.0, 1.0);
      final warm = (0.55 * h + 0.45 * lit).clamp(0.0, 1.0);
      final low = Vector3(0.5, 0.7, 0.58), high = Vector3(1.15, 1.18, 0.9);
      final ao = 0.55 + 0.45 * h;
      final c = (low + (high - low) * warm) * (ao * tint);
      final variant = rng.nextInt(rosetteClumpAtlas.variants);
      final roll = (rng.nextDouble() * 2 - 1) * billboardRollMax;
      final ww = w * (0.85 + 0.3 * rng.nextDouble());
      final n0 = d.normalized();
      final ids = [
        for (final uv in rosetteClumpAtlas.outlines[variant])
          b.vertex(at, n0, c * (0.9 + 0.2 * (0.5 - uv.y)), SurfaceMark.cardLeaves,
              u: packBillboardUv(rosetteClumpAtlas.atlasUv(variant, uv), ww, roll).x,
              v: packBillboardUv(rosetteClumpAtlas.atlasUv(variant, uv), ww, roll).y),
      ];
      for (var j = 1; j + 1 < ids.length; j++) {
        b.triangle(ids[0], ids[j], ids[j + 1]);
        faces.add((ids[0], ids[j + 1], ids[j]));
      }
    }
    // La cara de atrás (el material recorta las de atrás), como el roble.
    for (final (i0, i1, i2) in faces) {
      b.triangle(i0, i1, i2);
    }
    return b.build();
  }

  return (lod0: lod(count, w0, 1, 1), lod1: lod(count1, w1, 1.14, 2));
}

/// Núcleo: un octaedro achatado y oscuro (8 triángulos) bajo las matas.
void _core(MeshBuilder b, Vector3 c, Vector3 r, Vector3 color) {
  final axes = [
    Vector3(1, 0, 0), Vector3(-1, 0, 0), Vector3(0, 1, 0),
    Vector3(0, -0.6, 0), Vector3(0, 0, 1), Vector3(0, 0, -1),
  ];
  final ids = [
    for (final a in axes)
      b.vertex(c + Vector3(a.x * r.x, a.y * r.y, a.z * r.z), a.normalized(),
          color, SurfaceMark.plain),
  ];
  const faces = [
    [0, 2, 4], [4, 2, 1], [1, 2, 5], [5, 2, 0],
    [4, 3, 0], [1, 3, 4], [5, 3, 1], [0, 3, 5],
  ];
  for (final f in faces) {
    b.triangle(ids[f[0]], ids[f[1]], ids[f[2]]);
  }
}
