import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'leaf_geometry.dart';
import 'mesh_arrays.dart';

/// Ángulo áureo (137,5°): el giro entre hojas sucesivas (filotaxis).
const goldenAngle = 2.399963229728653;

/// Dónde va una hoja: su base, el eje hacia la punta, hacia dónde mira la
/// cara de arriba y su largo (`scenery_v2.md` §26.2).
class LeafPlacement {
  LeafPlacement(this.base, this.axis, this.up, this.size);
  final Vector3 base, axis, up;
  final double size;
}

/// Agrega [leaf] (hoja de largo 1 sobre +x, cara arriba +y) a [b] en
/// [at]. [shade] puede cambiar la normal y el color de cada vértice
/// (la luz de racimo, §26.2).
void appendLeaf(MeshBuilder b, MeshArrays leaf, LeafPlacement at,
    {(Vector3, Vector3) Function(Vector3 p, Vector3 n, Vector3 c)? shade}) {
  final side = at.axis.cross(at.up)..normalize();
  final up = side.cross(at.axis)..normalize();
  final first = b.vertexCount;
  for (var i = 0; i < leaf.vertexCount; i++) {
    final q = leaf.position(i), m = leaf.normal(i);
    final p = at.base + (at.axis * q.x + up * q.y + side * q.z) * at.size;
    var n = (at.axis * m.x + up * m.y + side * m.z)..normalize();
    var c = Vector3(leaf.colors[i * 4], leaf.colors[i * 4 + 1], leaf.colors[i * 4 + 2]);
    if (shade != null) (n, c) = shade(p, n, c);
    b.vertex(p, n, c, leaf.colors[i * 4 + 3], u: leaf.uvs[i * 2], v: leaf.uvs[i * 2 + 1]);
  }
  for (var t = 0; t < leaf.indices.length; t += 3) {
    b.triangle(first + leaf.indices[t], first + leaf.indices[t + 1],
        first + leaf.indices[t + 2]);
  }
}

/// La cara de arriba de una hoja con eje [axis]: lo más hacia el cielo que
/// deja el eje (las hojas buscan la luz); si el eje es casi vertical,
/// [fallback].
Vector3 skyward(Vector3 axis, Vector3 fallback) {
  final up = Vector3(0, 1, 0) - axis * axis.y;
  if (up.length2 < 0.02) return fallback - axis * axis.dot(fallback);
  return up.normalized();
}

/// Ramita (§26.2): un tallo apenas curvo con [count] hojas alternas que
/// giran de a [divergence] (ángulo áureo) y salen a [elevation] del
/// tallo; el tamaño crece y achica a lo largo (más chicas en la base y
/// la punta), más una hoja terminal.
List<LeafPlacement> twigLeaves({
  required Vector3 start,
  required Vector3 dir,
  double length = 1,
  int count = 7,
  double leafSize = 0.42,
  double divergence = goldenAngle,
  double elevation = 0.85,
  double phase = 0,
}) {
  final d = dir.normalized();
  final e1 = skyward(d, Vector3(1, 0, 0));
  final e2 = d.cross(e1)..normalize();
  final out = <LeafPlacement>[];
  for (var i = 0; i < count; i++) {
    final s = 0.22 + 0.72 * i / math.max(count - 1, 1);
    final phi = phase + i * divergence;
    // Las hojas se abren casi en el plano (buscan la luz): lo vertical
    // del giro se achica.
    final radial = (e1 * math.cos(phi) + e2 * math.sin(phi))..y *= 0.35;
    radial.normalize();
    final axis = (d * math.cos(elevation) + radial * math.sin(elevation))..normalize();
    // Crece y achica a lo largo: sen(π·s).
    final size = leafSize * (0.45 + 0.55 * math.sin(math.pi * s));
    out.add(LeafPlacement(start + d * (length * s), axis, skyward(axis, radial), size));
  }
  // La hoja de la punta, siguiendo el tallo.
  out.add(LeafPlacement(start + d * length, d, skyward(d, e1), leafSize * 0.85));
  return out;
}

/// Roseta (§26.2): verticilos de hojas desde un centro, cada anillo más
/// chico, más parado y girado por el ángulo áureo (alcachofa o
/// suculenta abierta).
List<LeafPlacement> rosetteLeaves({
  required Vector3 center,
  Vector3? up,
  List<int> rings = const [8, 6, 5],
  double leafSize = 0.5,
}) {
  final n = (up ?? Vector3(0, 1, 0)).normalized();
  final t0 = n.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 0, 1);
  final e1 = (t0 - n * n.dot(t0))..normalize();
  final e2 = n.cross(e1)..normalize();
  final out = <LeafPlacement>[];
  for (var j = 0; j < rings.length; j++) {
    final elev = 0.2 + 0.42 * j;
    final size = leafSize * (1 - 0.2 * j);
    for (var k = 0; k < rings[j]; k++) {
      final phi = j * goldenAngle + k * 2 * math.pi / rings[j];
      final radial = e1 * math.cos(phi) + e2 * math.sin(phi);
      final axis = (radial * math.cos(elev) + n * math.sin(elev))..normalize();
      out.add(LeafPlacement(center + radial * (0.02 + 0.03 * j) + n * (0.02 * j),
          axis, skyward(axis, n), size));
    }
  }
  return out;
}

/// Tallo: tubo de 3 lados en 2 tramos (12 triángulos), del grosor [r] en
/// la base a la mitad en la punta.
void appendStem(MeshBuilder b, Vector3 a, Vector3 z, double r, Vector3 color) {
  final d = (z - a)..normalize();
  final e1 = skyward(d, Vector3(1, 0, 0)).cross(d)..normalize();
  final e2 = d.cross(e1)..normalize();
  final rings = <List<int>>[];
  for (var s = 0; s <= 2; s++) {
    final c = a + (z - a) * (s / 2);
    final rr = r * (1 - 0.25 * s);
    rings.add([
      for (var k = 0; k < 3; k++)
        () {
          final ang = k * 2 * math.pi / 3;
          final o = e1 * math.cos(ang) + e2 * math.sin(ang);
          return b.vertex(c + o * rr, o, color, SurfaceMark.bark);
        }(),
    ]);
  }
  for (var s = 0; s < 2; s++) {
    for (var k = 0; k < 3; k++) {
      final k1 = (k + 1) % 3;
      b
        ..triangle(rings[s][k], rings[s][k1], rings[s + 1][k])
        ..triangle(rings[s][k1], rings[s + 1][k1], rings[s + 1][k]);
    }
  }
}

/// Un racimo fusionado en 3 detalles (§26.2).
class ClusterLods {
  ClusterLods(this.lod0, this.lod1, this.lod2, this.center, this.radii);
  final MeshArrays lod0, lod1, lod2;

  /// La envolvente (elipsoide) del racimo, para la luz y el casco.
  final Vector3 center, radii;
}

/// Topes de triángulos por detalle (§26.2).
const clusterBudget = [150, 60, 20];

/// Un racimo de hoja ancha (§26.2): una bola de hojas que salen del
/// centro como una alcachofa abierta, en direcciones de filotaxis sobre
/// la esfera (espiral de Fibonacci, sin la parte de abajo), fusionada en
/// una sola malla y optimizada:
///
/// 1. Se descartan las hojas que no se ven desde afuera (rayos desde cada
///    hoja hacia 48 direcciones de Fibonacci; si todos chocan, no se ve).
/// 2. Un casco elipsoidal chico y bajo tapa el hueco del centro.
/// 3. Se quedan las hojas más expuestas hasta el tope de triángulos.
///
/// Luz de racimo: la normal de cada vértice es 65 % la de la envolvente y
/// 35 % la de la hoja; la oclusión (color) sale de la profundidad en la
/// envolvente y de la altura. El racimo mide ~1 de radio.
ClusterLods buildCluster(LeafKind kind, int seed, {int candidates = 26, Vector3? color}) {
  final rng = math.Random(seed);
  final base = color ?? Vector3(0.26, 0.56, 0.2);
  final leaf = LeafParams.of(kind);
  final all = <LeafPlacement>[];
  final turn = rng.nextDouble() * 2 * math.pi;
  for (var i = 0; i < candidates; i++) {
    // Espiral de Fibonacci de y = 1 a y = −0,45 (abajo queda abierto).
    final y = 1 - (i + 0.5) / candidates * 1.45;
    final r = math.sqrt(math.max(0, 1 - y * y));
    final phi = turn + i * goldenAngle + (rng.nextDouble() - 0.5) * 0.3;
    final dir = Vector3(r * math.cos(phi), y, r * math.sin(phi));
    // Como escamas (alcachofa): la cara mira afuera y la punta cae por
    // el meridiano; cada hoja tapa la base de la de abajo.
    final down = Vector3(0, -1, 0) - dir * (-dir.y);
    final tdown = down.length2 > 1e-6 ? down.normalized() : Vector3(1, 0, 0);
    final axis = (dir * 0.62 + tdown * 0.78)..normalize();
    final up = (dir - axis * axis.dot(dir))..normalize();
    final size = 0.72 * (0.85 + 0.3 * rng.nextDouble());
    all.add(LeafPlacement(dir * 0.5, axis, up, size));
  }
  final center = Vector3(0, 0.1, 0);
  final radii = Vector3(0.95, 0.85, 0.95);
  Vector3 envNormal(Vector3 p) {
    final q = p - center;
    return Vector3(q.x / (radii.x * radii.x), q.y / (radii.y * radii.y),
        q.z / (radii.z * radii.z))
      ..normalize();
  }

  (Vector3, Vector3) shade(Vector3 p, Vector3 n, Vector3 c) {
    final env = envNormal(p);
    final nn = (env * 0.65 + n * 0.35)..normalize();
    final q = p - center;
    final depth = math.sqrt(math.pow(q.x / radii.x, 2) +
            math.pow(q.y / radii.y, 2) +
            math.pow(q.z / radii.z, 2))
        .clamp(0.0, 1.0);
    // Oscuro adentro y abajo, claro arriba y afuera.
    final ao = (0.58 + 0.42 * depth) * (0.8 + 0.2 * (env.y * 0.5 + 0.5));
    return (nn, c * ao);
  }

  // Visibilidad: rayos desde cada hoja hacia afuera.
  final full = buildLeaf(leaf, petiole: 0, color: base);
  final tris = <List<Vector3>>[];
  final owner = <int>[];
  for (var li = 0; li < all.length; li++) {
    final tb = MeshBuilder();
    appendLeaf(tb, full, all[li]);
    final m = tb.build();
    for (var t = 0; t < m.indices.length; t += 3) {
      tris.add([
        m.position(m.indices[t]),
        m.position(m.indices[t + 1]),
        m.position(m.indices[t + 2]),
      ]);
      owner.add(li);
    }
  }
  final dirs = fibonacciSphere(48);
  final exposure = List<double>.filled(all.length, 0);
  for (var li = 0; li < all.length; li++) {
    final p = all[li];
    final samples = [p.base + p.axis * (p.size * 0.5), p.base + p.axis * (p.size * 0.85)];
    var free = 0;
    for (final s in samples) {
      for (final d in dirs) {
        var hit = false;
        for (var t = 0; t < tris.length && !hit; t++) {
          if (owner[t] == li) continue;
          hit = rayHitsTriangle(s, d, tris[t][0], tris[t][1], tris[t][2]);
        }
        if (!hit) free++;
      }
    }
    exposure[li] = free / (samples.length * dirs.length);
  }
  final order = [for (var i = 0; i < all.length; i++) i]
    ..sort((a, b) => exposure[b].compareTo(exposure[a]));
  final visible = [for (final i in order) if (exposure[i] > 0.02) i];

  MeshArrays lod(int budget, MeshArrays leafMesh, int shellSegs, int shellRings,
      {double grow = 1, int? maxLeaves, double shell = 0.5}) {
    final b = MeshBuilder();
    // El casco crece en cada LOD: con menos hojas, él lleva la masa (la
    // silueta de lejos tiene que ser la misma que la del LOD0).
    appendShell(b, center, radii * shell, shellSegs, shellRings, base * 0.8);
    // Las hojas elegidas, repartidas: del orden de exposición, saltando
    // las que caen muy cerca de una ya puesta (silueta pareja).
    final picked = <int>[];
    var used = b.triangleCount;
    for (final pass in [0.55, 0.0]) {
      for (final i in visible) {
        if (picked.contains(i)) continue;
        if (maxLeaves != null && picked.length >= maxLeaves) break;
        if (used + leafMesh.triangleCount > budget) break;
        if (picked.any((k) => all[k].axis.dot(all[i].axis) > math.cos(pass))) continue;
        picked.add(i);
        used += leafMesh.triangleCount;
      }
    }
    for (final i in picked) {
      final p = all[i];
      appendLeaf(b, leafMesh, LeafPlacement(p.base, p.axis, p.up, p.size * grow),
          shade: shade);
    }
    return b.build();
  }

  // Hojas de racimo anchas y gruesas (la referencia): más anchas que la
  // hoja suelta.
  final wide = kind == LeafKind.oak ? 1.25 : 1.6;
  // En un racimo nadie mira una hoja sola: mejor muchas hojas simples
  // que pocas con lóbulos. Con 3 puntos por lado la hoja sigue redonda
  // (con menos sale un rombo). LOD0: ~15 hojas de 8 triángulos.
  final l0 = buildLeaf(leaf.detail(plain: true, samples: 3, widthScale: wide),
      petiole: 0, color: base, rib: const [0, 0.5, 1]);
  // LOD1: menos y más grandes, de 6 triángulos (de lejos).
  final l1 = buildLeaf(leaf.detail(plain: true, samples: 2, widthScale: wide),
      petiole: 0, color: base, rib: const [0, 0.5, 1]);
  return ClusterLods(
    lod(clusterBudget[0], l0, 6, 2),
    lod(clusterBudget[1], l1, 6, 2, grow: 1.2, shell: 0.7),
    // LOD2: solo el casco, redondo (2 anillos de 4: 16 triángulos). Con
    // un anillo es una bipirámide (rombo) y con hojas se pasa de 20.
    lod(clusterBudget[2], l1, 4, 2, maxLeaves: 0, shell: 0.9),
    center,
    radii,
  );
}

/// Casco: elipsoide bajo de [segs] lados y [rings] anillos (con tapas):
/// `2·segs·rings` triángulos. Normales de elipsoide.
void appendShell(MeshBuilder b, Vector3 c, Vector3 r, int segs, int rings, Vector3 color) {
  Vector3 normalOf(Vector3 q) =>
      Vector3(q.x / (r.x * r.x), q.y / (r.y * r.y), q.z / (r.z * r.z))..normalize();
  // Claro arriba y oscuro abajo, como el follaje que tapa.
  int put(Vector3 q) => b.vertex(c + q, normalOf(q),
      color * (0.6 + 0.45 * (q.y / r.y * 0.5 + 0.5)), SurfaceMark.leaves);
  final top = put(Vector3(0, r.y, 0));
  final bottom = put(Vector3(0, -r.y, 0));
  final ringIds = <List<int>>[];
  for (var j = 0; j < rings; j++) {
    final lat = math.pi / 2 - math.pi * (j + 1) / (rings + 1);
    ringIds.add([
      for (var k = 0; k < segs; k++)
        put(Vector3(r.x * math.cos(lat) * math.cos(k * 2 * math.pi / segs + j * 0.5),
            r.y * math.sin(lat),
            r.z * math.cos(lat) * math.sin(k * 2 * math.pi / segs + j * 0.5))),
    ]);
  }
  for (var k = 0; k < segs; k++) {
    final k1 = (k + 1) % segs;
    b.triangle(top, ringIds[0][k1], ringIds[0][k]);
    b.triangle(bottom, ringIds[rings - 1][k], ringIds[rings - 1][k1]);
    for (var j = 0; j + 1 < rings; j++) {
      b
        ..triangle(ringIds[j][k], ringIds[j][k1], ringIds[j + 1][k])
        ..triangle(ringIds[j][k1], ringIds[j + 1][k1], ringIds[j + 1][k]);
    }
  }
}

/// [n] direcciones repartidas parejo en la esfera (espiral de Fibonacci).
List<Vector3> fibonacciSphere(int n) => [
      for (var i = 0; i < n; i++)
        () {
          final y = 1 - 2 * (i + 0.5) / n;
          final r = math.sqrt(1 - y * y);
          final phi = i * goldenAngle;
          return Vector3(r * math.cos(phi), y, r * math.sin(phi));
        }(),
    ];

/// Rayo desde [o] en la dirección [d] contra el triángulo (a, b, c)
/// (Möller–Trumbore), adelante del origen.
bool rayHitsTriangle(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c) {
  final e1 = b - a, e2 = c - a;
  final p = d.cross(e2);
  final det = e1.dot(p);
  if (det.abs() < 1e-12) return false;
  final inv = 1 / det;
  final s = o - a;
  final u = s.dot(p) * inv;
  if (u < 0 || u > 1) return false;
  final q = s.cross(e1);
  final v = d.dot(q) * inv;
  if (v < 0 || u + v > 1) return false;
  return e2.dot(q) * inv > 1e-4;
}
