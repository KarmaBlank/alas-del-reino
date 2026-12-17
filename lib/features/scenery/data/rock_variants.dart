import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'mesh_arrays.dart';

/// Piedras de la escenografía v2 (`scenery_v2.md` §2–§4 y §20): unas
/// pocas **variantes** hechas una vez desde una semilla; cada piedra del
/// mundo es una instancia de una de ellas (giro, inclinación, escala,
/// tono).
///
/// §20 (pedido del dueño): piedra **low-poly tallada**, pocas caras
/// grandes y planas, como talladas a cincel. Cada variante es un bloque
/// al que se le cortan las esquinas con planos (un poliedro convexo): así
/// cada cara es plana de verdad y el sombreado por bandas (cel) la pinta
/// de un solo tono.
///
/// Cada variante mide 1 de radio de lado (x, z) y su alto propio en y;
/// la instancia la escala por el ancho. El origen queda en el suelo: la
/// base se hunde para que se asiente y no flote.

/// Cuántas variantes hay y cuáles son de cada tipo. Cuatro: cada variante
/// es un dibujo más por cuadro y por pase (`scenery_v2.md` §13); la
/// variedad la dan el giro, la inclinación, la escala y el tono.
const rockVariantCount = 4;

/// Redondeadas chicas y medianas.
const roundRockVariants = [0, 1];

/// Peñones (más cortes, más altos).
const boulderVariants = [2];

/// Losas (anchas y bajas, de cara de arriba casi plana).
const slabVariants = [3];

/// Malla de una piedra (la misma forma que árboles y arbustos).
typedef RockMesh = MeshArrays;

/// Una variante: [lod0] (de cerca) y [lod1] (de lejos); [height] es su
/// alto sobre el suelo (para la colisión).
///
/// §20: con pocas caras grandes, la piedra ya es barata (≤ 80
/// triángulos): los dos niveles son la **misma malla**, así el fundido
/// entre ellos no cambia nada a la vista.
class RockVariant {
  RockVariant(this.lod0, this.lod1, this.height);
  final RockMesh lod0, lod1;
  final double height;
}

/// Las [rockVariantCount] variantes de la semilla [seed].
List<RockVariant> buildRockVariants(int seed) => [
  for (var v = 0; v < rockVariantCount; v++) _variant(seed, v),
];

RockVariant _variant(int seed, int index) {
  final shape = _shapeFor(seed, index);
  final mesh = shape.mesh;
  return RockVariant(mesh, mesh, shape.top);
}

/// Alto sobre el suelo de la variante [index] (sin armar su malla): para
/// la colisión, que se arma parche por parche.
double rockVariantHeight(int seed, int index) => _shapeFor(seed, index).top;

/// Lo más bajo de la variante [index] (ancho 1; negativo: bajo el suelo).
/// Con lo que baja el suelo en la huella dice cuánto más hundirla
/// (`addRock`, §2 de scenery_v2.md).
double rockVariantBottom(int seed, int index) => _bottoms.putIfAbsent(
    seed * 16 + index,
    () => _shapeFor(seed, index)
        .faces
        .expand((f) => f)
        .map((p) => p.y)
        .reduce(math.min));

final _bottoms = <int, double>{};

/// Las caras del poliedro de la variante [index] (ancho 1) y su alto
/// propio (para el oscurecido de la base): lo que pica el pico
/// (`RockBreaker`, `recursos.md` §5.12).
({List<List<Vector3>> faces, double height}) rockVariantSolid(
    int seed, int index) {
  final s = _shapeFor(seed, index);
  return (faces: s.faces, height: s.height);
}

/// Los planos de cada variante (nx, ny, nz, d por cara, normal hacia
/// afuera; ancho 1): su sólido exacto para chocar (`RockHull`, §20.6).
List<Float32List> buildRockHulls(int seed) => [
  for (var v = 0; v < rockVariantCount; v++)
    Float32List.fromList([
      for (final f in _shapeFor(seed, v).faces)
        ...() {
          final n = _normal(f);
          final c = f.fold(Vector3.zero(), (a, p) => a + p) / f.length.toDouble();
          return [n.x, n.y, n.z, n.dot(c)];
        }(),
    ]),
];

/// Las caras de cada variante (para dibujar el choque con `--choques`).
List<List<List<Vector3>>> buildRockHullFaces(int seed) => [
  for (var v = 0; v < rockVariantCount; v++)
    [for (final f in _shapeFor(seed, v).faces) [for (final p in f) p.clone()]],
];

final Map<int, _RockShape> _shapes = {};

_RockShape _shapeFor(int seed, int index) =>
    _shapes.putIfAbsent(seed * 16 + index, () => _RockShape.carve(seed, index));

/// Un poliedro convexo: caras planas (polígonos antihorarios vistos desde
/// afuera).
class _RockShape {
  _RockShape(this.faces, this.height, {Vector3? center, Vector3? axes})
      : center = center ?? Vector3.zero(),
        axes = axes ?? Vector3(1, 1, 1);

  /// El elipsoide del que se talló (§24.4): la normal suave de los bordes.
  final Vector3 center, axes;

  /// Talla la variante [index]: un bloque de 2 × alto × 2·fondo, hundido,
  /// al que se le cortan esquinas y aristas con planos al azar.
  factory _RockShape.carve(int seed, int index) {
    final rng = math.Random(seed * 7919 + index * 104729 + 17);
    final slab = slabVariants.contains(index);
    final boulder = boulderVariants.contains(index);
    // §24.4: redondas y medio enterradas (la referencia). Un elipsoide de
    // semiejes (1, hy, depth) con el centro casi a ras del suelo, tallado
    // con planos tangentes: sale redonda con facetas, sin aristas de
    // bloque. Sigue siendo un poliedro convexo (choque y pico exactos).
    final hy = slab
        ? 0.3 + rng.nextDouble() * 0.08
        : (boulder ? 0.72 : 0.55) + rng.nextDouble() * 0.15;
    final depth = slab ? 0.8 + rng.nextDouble() * 0.15 : 0.75 + rng.nextDouble() * 0.2;
    // Asoma ~55 % del alto del elipsoide.
    final center = Vector3(0, hy * 0.1, 0);
    final axes = Vector3(1, hy, depth);
    final height = hy * 1.1;
    var faces = _box(center, axes);
    // Direcciones repartidas (espiral de Fibonacci), más densas arriba:
    // abajo casi no se ve (está enterrado).
    final count = slab ? 26 : (boulder ? 34 : 30);
    final turn = rng.nextDouble() * 2 * math.pi;
    for (var k = 0; k < count; k++) {
      // y de 1 a −0,45: la mitad de arriba lleva casi todos los cortes.
      final y = 1 - 1.45 * (k + 0.5) / count;
      final ring = math.sqrt(math.max(0, 1 - y * y));
      final a = turn + k * 2.39996 + (rng.nextDouble() - 0.5) * 0.35;
      final d = Vector3(ring * math.cos(a), y, ring * math.sin(a));
      // La normal del elipsoide en la dirección d: el plano tangente ahí.
      final q = Vector3(d.x * axes.x, d.y * axes.y, d.z * axes.z);
      final n = Vector3(q.x / (axes.x * axes.x), q.y / (axes.y * axes.y),
          q.z / (axes.z * axes.z))
        ..normalize();
      final reach = math.sqrt(math.pow(n.x * axes.x, 2) +
          math.pow(n.y * axes.y, 2) +
          math.pow(n.z * axes.z, 2));
      faces = _clip(faces, n,
          n.dot(center) + reach * (0.97 + 0.03 * rng.nextDouble()));
    }
    return _RockShape(faces, height, center: center, axes: axes);
  }

  final List<List<Vector3>> faces;
  final double height;

  /// Hasta dónde sube la piedra sobre el suelo.
  double get top {
    var hi = 0.0;
    for (final f in faces) {
      for (final p in f) {
        hi = math.max(hi, p.y);
      }
    }
    return hi;
  }

  /// La malla: cada cara con sus propios vértices y su normal (facetas
  /// netas), en abanico. Color: oscurece hacia la base (se asienta) y
  /// cada cara un pelín distinta (piedra pintada, no plástico).
  RockMesh get mesh {
    final pos = <double>[], nor = <double>[], col = <double>[];
    final idx = <int>[];
    var face = 0;
    for (final f in faces) {
      final n = _normal(f);
      final shade = 0.94 + 0.12 * _hash(face++);
      final base = pos.length ~/ 3;
      for (final p in f) {
        pos.addAll([p.x, p.y, p.z]);
        // §24.4: bordes suaves: 55 % la cara, 45 % el elipsoide. Las
        // facetas se ven; las aristas no cortan.
        final e = Vector3((p.x - center.x) / (axes.x * axes.x),
            (p.y - center.y) / (axes.y * axes.y),
            (p.z - center.z) / (axes.z * axes.z));
        final soft = e.length2 > 1e-12
            ? (n * 0.55 + e.normalized() * 0.45).normalized()
            : n;
        nor.addAll([soft.x, soft.y, soft.z]);
        // Más oscura abajo (donde toca el suelo), sin llegar al negro.
        final ao = 0.72 + 0.28 * _smooth(-0.1 * height, 0.45 * height, p.y);
        final c = shade * ao;
        // Marca de piedra para el material (alfa 0,6).
        col.addAll([c, c, c, 0.6]);
      }
      for (var i = 1; i + 1 < f.length; i++) {
        idx.addAll([base, base + i, base + i + 1]);
      }
    }
    return RockMesh(
      Float32List.fromList(pos),
      Float32List.fromList(nor),
      Float32List.fromList(col),
      Float32List(pos.length ~/ 3 * 2),
      Uint32List.fromList(idx),
    );
  }
}

/// Las seis caras de una caja (antihorarias vistas desde afuera).
List<List<Vector3>> _box(Vector3 c, Vector3 h) {
  Vector3 p(double x, double y, double z) =>
      Vector3(c.x + x * h.x, c.y + y * h.y, c.z + z * h.z);
  return [
    [p(1, -1, -1), p(1, 1, -1), p(1, 1, 1), p(1, -1, 1)],
    [p(-1, -1, -1), p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1)],
    [p(-1, 1, -1), p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1)],
    [p(-1, -1, -1), p(1, -1, -1), p(1, -1, 1), p(-1, -1, 1)],
    [p(-1, -1, 1), p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1)],
    [p(-1, -1, -1), p(-1, 1, -1), p(1, 1, -1), p(1, -1, -1)],
  ];
}

/// Corta el poliedro convexo [faces] con el plano `n·p = d` y se queda con
/// lo de abajo (`n·p ≤ d`); tapa el corte con una cara nueva.
List<List<Vector3>> _clip(List<List<Vector3>> faces, Vector3 n, double d) {
  const eps = 1e-7;
  final out = <List<Vector3>>[];
  final cap = <Vector3>[];
  for (final f in faces) {
    final kept = <Vector3>[];
    for (var i = 0; i < f.length; i++) {
      final a = f[i], b = f[(i + 1) % f.length];
      final da = n.dot(a) - d, db = n.dot(b) - d;
      if (da <= eps) kept.add(a);
      if (da.abs() <= eps) cap.add(a);
      if ((da < -eps && db > eps) || (da > eps && db < -eps)) {
        final q = a + (b - a) * (da / (da - db));
        kept.add(q);
        cap.add(q);
      }
    }
    final clean = _dedupe(kept);
    if (clean.length >= 3 && _normal(clean).length2 > 0) out.add(clean);
  }
  final ring = _dedupeAll(cap);
  if (ring.length >= 3) {
    final c = ring.fold(Vector3.zero(), (s, p) => s + p) / ring.length.toDouble();
    var u = n.cross(Vector3(0, 1, 0));
    if (u.length2 < 1e-6) u = n.cross(Vector3(1, 0, 0));
    u.normalize();
    final v = n.cross(u);
    // Antihorario visto desde afuera (desde +n): ángulo creciente en la
    // base (u, v) con u × v = n.
    double angle(Vector3 p) => math.atan2((p - c).dot(v), (p - c).dot(u));
    ring.sort((a, b) => angle(a).compareTo(angle(b)));
    out.add(ring);
  }
  return out;
}

/// Sin puntos repetidos seguidos (ni el último igual al primero).
List<Vector3> _dedupe(List<Vector3> pts) {
  final out = <Vector3>[];
  for (final p in pts) {
    if (out.isEmpty || out.last.distanceToSquared(p) > 1e-10) out.add(p);
  }
  while (out.length > 1 && out.first.distanceToSquared(out.last) <= 1e-10) {
    out.removeLast();
  }
  return out;
}

/// Sin puntos repetidos en ninguna parte.
List<Vector3> _dedupeAll(List<Vector3> pts) {
  final out = <Vector3>[];
  for (final p in pts) {
    if (out.every((q) => q.distanceToSquared(p) > 1e-10)) out.add(p);
  }
  return out;
}

/// Normal de un polígono plano (Newell), unitaria; cero si está vacío.
Vector3 _normal(List<Vector3> f) {
  final n = Vector3.zero();
  for (var i = 0; i < f.length; i++) {
    final a = f[i], b = f[(i + 1) % f.length];
    n.x += (a.y - b.y) * (a.z + b.z);
    n.y += (a.z - b.z) * (a.x + b.x);
    n.z += (a.x - b.x) * (a.y + b.y);
  }
  return n.length2 > 1e-14 ? n.normalized() : Vector3.zero();
}

double _hash(int i) {
  final x = math.sin(i * 12.9898 + 4.1414) * 43758.5453;
  return x - x.floorToDouble();
}

double _smooth(double e0, double e1, double x) {
  final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
  return t * t * (3 - 2 * t);
}
