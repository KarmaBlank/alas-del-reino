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
///   (`center`, `radii`), a 0,82–0,90 de su radio, sin las de abajo
///   (y < −0,3; en el LOD1, < −0,12): [count] chicas en el LOD0 de ancho
///   [width], las de abajo hasta 30 % más chicas.
/// - Color: del verde hondo abajo al lima pálido arriba (suavizado de la
///   altura y un cuarto de sol); la oclusión baja hacia la base (0,6 → 1).
/// - LOD1: [count1] matas de ancho [width1], 14 % más claras (como el
///   roble, §3.13: el paso no se nota).
({MeshArrays lod0, MeshArrays lod1}) buildRosetteBush(int seed,
    {required double height, int count = 56, int count1 = 18,
    double? width, double? width1, ClumpAtlas? atlas, Vector3? low,
    Vector3? high, Vector3? core, bool grounded = false}) {
  // Por defecto, las rosetas de §3.14; la mata WW (§3.15) pasa las matas
  // del roble y sus colores.
  final clumps = atlas ?? rosetteClumpAtlas;
  final center = Vector3(0, 0.46 * height, 0);
  final radii = Vector3(0.5 * height, 0.48 * height, 0.5 * height);
  final w0 = width ?? 0.34 * height, w1 = width1 ?? 0.58 * height;
  MeshArrays lod(int n, double w, double tint, int salt, double floor) {
    final rng = math.Random(seed * 7919 + salt);
    final b = MeshBuilder();
    // [grounded] (la cúpula WW): el núcleo baja hasta la base (centro a
    // 0,22·H; su punta de abajo, a −0,6 del radio, queda a ~0,01·H), sin
    // el hueco oscuro que dejaba flotando la mata (el dueño, 2026-12-17;
    // antes la punta quedaba a 0,15·H).
    final coreCenter = grounded ? Vector3(0, 0.22 * height, 0) : center;
    _core(b, coreCenter, radii * 0.72, (core ?? Vector3(0.16, 0.36, 0.17)) * tint);
    final turn = rng.nextDouble() * 2 * math.pi;
    // Tantos puntos de la espiral como para que [n] queden sobre [floor].
    final total = grounded ? (n * 2 / (1 - floor)).ceil() : (n * 1.45).round();
    final dirs = [
      for (final d in fibonacciSphere(total))
        if (d.y > floor) d,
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
      // Contraste vertical de la referencia: abajo verde hondo, arriba
      // lima pálido casi amarillo en las puntas.
      final hs = h * h * (3 - 2 * h);
      final warm = (0.85 * hs + 0.25 * lit - 0.08).clamp(0.0, 1.0);
      // El lima pálido lo pone el atlas (el shader lo eleva al cuadrado:
      // multiplicar un rojo casi nulo no lo aclara); el vértice solo
      // oscurece la base hacia el verde hondo.
      final lo = low ?? Vector3(0.3, 0.52, 0.36),
          hi = high ?? Vector3(1.25, 1.2, 0.95);
      final ao = 0.6 + 0.4 * h;
      final c = (lo + (hi - lo) * warm) * (ao * tint);
      final variant = rng.nextInt(clumps.variants);
      final roll = (rng.nextDouble() * 2 - 1) * billboardRollMax;
      // Las de abajo, más chicas: la base se lee redonda, sin punta.
      final ww = w * (0.85 + 0.3 * rng.nextDouble()) * (0.7 + 0.3 * h);
      final n0 = d.normalized();
      final ids = [
        for (final uv in clumps.outlines[variant])
          b.vertex(at, n0, c * (0.9 + 0.2 * (0.5 - uv.y)), SurfaceMark.cardLeaves,
              u: packBillboardUv(clumps.atlasUv(variant, uv), ww, roll).x,
              v: packBillboardUv(clumps.atlasUv(variant, uv), ww, roll).y),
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

  // [grounded]: las matas bajan hasta −0,7 de la cúpula (la de más abajo,
  // a ~0,18·H con su medio ancho): la masa llega al suelo.
  return (
    lod0: lod(count, w0, 1, 1, grounded ? -0.7 : -0.3),
    lod1: lod(count1, w1, 1.14, 2, grounded ? -0.55 : -0.12),
  );
}

/// La fruta de la mata de bayas sobre la cúpula de [buildRosetteBush] con
/// el mismo [height] (§3.15 de vegetacion_matematica.md, `recursos.md`
/// §5.7.1): 6–8 racimos de 3 bayas chicas, rojas o moradas, asomados
/// entre las matas (a 0,97 del radio, donde terminan), de la mitad de
/// arriba y los costados. Cada baya es un octaedro de 8 triángulos, oscuro
/// abajo y con la punta de arriba clara (un brillo, no un cuadrado plano).
MeshArrays buildDomeBerries(int seed, {required double height}) {
  final rng = math.Random(seed * 31 + 7);
  final center = Vector3(0, 0.46 * height, 0);
  final radii = Vector3(0.5 * height, 0.48 * height, 0.5 * height);
  final b = MeshBuilder();
  final red = rng.nextBool();
  final color = red ? Vector3(0.5, 0.03, 0.06) : Vector3(0.22, 0.05, 0.34);
  final shine = red ? Vector3(0.95, 0.35, 0.3) : Vector3(0.6, 0.4, 0.8);
  final r = 0.022 * height;
  final dirs = fibonacciSphere(30)
    ..removeWhere((d) => d.y < -0.1);
  dirs.shuffle(rng);
  final n = 6 + rng.nextInt(3);
  const axes = [
    (1.0, 0.0, 0.0), (-1.0, 0.0, 0.0), (0.0, 1.0, 0.0),
    (0.0, -1.0, 0.0), (0.0, 0.0, 1.0), (0.0, 0.0, -1.0),
  ];
  const faces = [
    [0, 2, 4], [4, 2, 1], [1, 2, 5], [5, 2, 0],
    [4, 3, 0], [1, 3, 4], [5, 3, 1], [0, 3, 5],
  ];
  for (final d in dirs.take(n)) {
    final hub = center +
        Vector3(d.x * radii.x, d.y * radii.y, d.z * radii.z) *
            (0.97 + 0.03 * rng.nextDouble());
    // Un racimo: 3 bayas en triángulo sobre la superficie.
    final t1 = d.cross(Vector3(0, 1, 0.01)).normalized();
    final t2 = d.cross(t1).normalized();
    final tint = 0.85 + 0.3 * rng.nextDouble();
    for (var k = 0; k < 3; k++) {
      final a = 2 * math.pi * k / 3 + rng.nextDouble() * 0.6;
      final at = hub + (t1 * math.cos(a) + t2 * math.sin(a)) * (r * 1.25);
      final ids = [
        for (final (x, y, z) in axes)
          b.vertex(at + Vector3(x, y, z) * r, Vector3(x, y, z),
              (y > 0 ? shine : color) * tint, SurfaceMark.plain),
      ];
      for (final f in faces) {
        b.triangle(ids[f[0]], ids[f[1]], ids[f[2]]);
      }
    }
  }
  return b.build();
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
