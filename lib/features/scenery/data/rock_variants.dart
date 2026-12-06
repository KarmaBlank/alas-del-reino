import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// Piedras de la escenografía v2 (`scenery_v2.md` §2–§4): unas pocas
/// **variantes** hechas una vez desde una semilla; cada piedra del mundo
/// es una instancia de una de ellas (giro, inclinación, escala, tono).
///
/// Cada variante mide 1 de radio de lado (x, z) y su alto propio en y;
/// la instancia la escala por el ancho. El origen queda en el suelo: la
/// base se hunde un poco para que se asiente y no flote.

/// Cuántas variantes hay y cuáles son de cada tipo.
const rockVariantCount = 8;

/// Redondeadas chicas y medianas (detalle normal).
const roundRockVariants = [0, 1, 2, 3];

/// Peñones (más detalle).
const boulderVariants = [4, 5];

/// Losas en estratos (anchas y bajas).
const slabVariants = [6, 7];

/// Una malla en arreglos planos (posición, normal, color rgba, índices).
class RockMesh {
  RockMesh(this.positions, this.normals, this.colors, this.indices);
  final Float32List positions, normals, colors;
  final Uint32List indices;
  int get vertexCount => positions.length ~/ 3;
  int get triangleCount => indices.length ~/ 3;
}

/// Una variante: [lod0] (de cerca) y [lod1] (simple, de lejos), con la
/// misma forma; [height] es su alto sobre el suelo (para la colisión).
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
  final fine =
      slabVariants.contains(index) || boulderVariants.contains(index) ? 3 : 2;
  return RockVariant(
    shape.mesh(_icospheres[fine]),
    shape.mesh(_icospheres[1]),
    shape.top,
  );
}

/// Alto sobre el suelo de la variante [index] (sin armar su malla): para
/// la colisión, que se arma parche por parche.
double rockVariantHeight(int seed, int index) => _shapeFor(seed, index).top;

_RockShape _shapeFor(int seed, int index) {
  final rng = math.Random(seed * 7919 + index * 104729 + 17);
  final slab = slabVariants.contains(index);
  final boulder = boulderVariants.contains(index);
  return _RockShape(
    rng,
    // Alto de la piedra respecto de su ancho.
    height: slab
        ? 0.3 + rng.nextDouble() * 0.15
        : 0.5 + rng.nextDouble() * 0.3,
    strata: slab ? 0.7 : (boulder ? 0.45 : 0.3),
    lumps: slab ? 0.1 : 0.18,
  );
}

/// La forma de una variante: una función de la dirección (de la esfera)
/// al punto de la piedra. LOD0 y LOD1 la muestrean con más o menos
/// vértices, así su silueta coincide y el fundido no salta.
class _RockShape {
  _RockShape(
    math.Random rng, {
    required this.height,
    required this.strata,
    required this.lumps,
  }) : _axes = [
         for (var k = 0; k < 4; k++)
           Vector3(
             rng.nextDouble() - 0.5,
             rng.nextDouble() - 0.5,
             rng.nextDouble() - 0.5,
           ).normalized(),
       ],
       _phases = [for (var k = 0; k < 4; k++) rng.nextDouble() * 6.3],
       _depth = 0.7 + rng.nextDouble() * 0.3,
       _flatTop = 0.62 + rng.nextDouble() * 0.2,
       _strataNormal = Vector3(
         (rng.nextDouble() - 0.5) * 0.5,
         1,
         (rng.nextDouble() - 0.5) * 0.5,
       ).normalized(),
       _layers = 3 + rng.nextInt(3);

  final double height, strata, lumps;
  final List<Vector3> _axes;
  final List<double> _phases;
  final double _depth, _flatTop;
  final Vector3 _strataNormal;
  final int _layers;

  /// Hasta dónde sube la piedra sobre el suelo.
  double get top => height * (_flatTop * 1.05 + 0.2) - _sink;

  /// Cuánto se hunde la base.
  double get _sink => height * 0.35;

  Vector3 point(Vector3 v) {
    var bump = 1.0;
    for (var k = 0; k < 4; k++) {
      bump += lumps * math.sin(v.dot(_axes[k]) * (2.5 + 1.3 * k) + _phases[k]) /
          (k + 1);
    }
    var p = Vector3(v.x * bump, v.y * height * bump, v.z * _depth * bump);
    // Estratos: escalones suaves a lo largo de un plano algo inclinado.
    final s = p.dot(_strataNormal) * _layers / height;
    final step = s.floorToDouble();
    final f = s - step;
    final terraced = step + _smooth(0.25, 0.75, f);
    p += _strataNormal * ((terraced - s) * height / _layers * strata);
    // Cara de arriba recortada casi plana (losa, no huevo).
    final cut = height * _flatTop;
    if (p.y > cut) p.y = cut + (p.y - cut) * 0.15;
    // Centro algo arriba del suelo; la base, hundida.
    p.y += height * 0.2 - _sink;
    return p;
  }

  RockMesh mesh(_Icosphere sphere) {
    final n = sphere.vertices.length;
    final pos = Float32List(n * 3);
    final nor = Float32List(n * 3);
    final col = Float32List(n * 4);
    final pts = [for (final v in sphere.vertices) point(v)];
    final acc = List.generate(n, (_) => Vector3.zero());
    for (final t in sphere.triangles) {
      final a = pts[t[0]], b = pts[t[1]], c = pts[t[2]];
      // Normal de la cara por su área (sentido antihorario hacia afuera).
      final fn = (b - a).cross(c - a);
      for (final i in t) {
        acc[i] += fn;
      }
    }
    for (var i = 0; i < n; i++) {
      final p = pts[i];
      final nn = acc[i].length2 > 0 ? acc[i].normalized() : Vector3(0, 1, 0);
      pos
        ..[i * 3] = p.x
        ..[i * 3 + 1] = p.y
        ..[i * 3 + 2] = p.z;
      nor
        ..[i * 3] = nn.x
        ..[i * 3 + 1] = nn.y
        ..[i * 3 + 2] = nn.z;
      // Más oscura abajo (donde toca el suelo): se asienta y no flota.
      final v = sphere.vertices[i];
      final ao = 0.45 + 0.55 * _smooth(-0.5, 0.45, v.y);
      col
        ..[i * 4] = ao
        ..[i * 4 + 1] = ao
        ..[i * 4 + 2] = ao
        // Marca de piedra para el material (vetas, grietas, relieve).
        ..[i * 4 + 3] = 0.6;
    }
    final idx = Uint32List(sphere.triangles.length * 3);
    var k = 0;
    for (final t in sphere.triangles) {
      idx[k++] = t[0];
      idx[k++] = t[1];
      idx[k++] = t[2];
    }
    return RockMesh(pos, nor, col, idx);
  }
}

double _smooth(double e0, double e1, double x) {
  final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
  return t * t * (3 - 2 * t);
}

typedef _Icosphere = ({List<Vector3> vertices, List<List<int>> triangles});

/// Icosaedro subdividido 0 a 3 veces (20, 80, 320 y 1 280 caras).
final List<_Icosphere> _icospheres = [for (var s = 0; s < 4; s++) _icosphere(s)];

_Icosphere _icosphere(int subdivisions) {
  final t = (1 + math.sqrt(5)) / 2;
  final verts = <Vector3>[
    Vector3(-1, t, 0), Vector3(1, t, 0), Vector3(-1, -t, 0), Vector3(1, -t, 0),
    Vector3(0, -1, t), Vector3(0, 1, t), Vector3(0, -1, -t), Vector3(0, 1, -t),
    Vector3(t, 0, -1), Vector3(t, 0, 1), Vector3(-t, 0, -1), Vector3(-t, 0, 1),
  ].map((v) => v.normalized()).toList();
  var tris = <List<int>>[
    [0, 11, 5], [0, 5, 1], [0, 1, 7], [0, 7, 10], [0, 10, 11],
    [1, 5, 9], [5, 11, 4], [11, 10, 2], [10, 7, 6], [7, 1, 8],
    [3, 9, 4], [3, 4, 2], [3, 2, 6], [3, 6, 8], [3, 8, 9],
    [4, 9, 5], [2, 4, 11], [6, 2, 10], [8, 6, 7], [9, 8, 1],
  ];
  for (var s = 0; s < subdivisions; s++) {
    final mid = <int, int>{};
    int middle(int a, int b) {
      final key = a < b ? a * 100000 + b : b * 100000 + a;
      return mid.putIfAbsent(key, () {
        verts.add((verts[a] + verts[b]).normalized());
        return verts.length - 1;
      });
    }

    tris = [
      for (final f in tris)
        ...() {
          final ab = middle(f[0], f[1]);
          final bc = middle(f[1], f[2]);
          final ca = middle(f[2], f[0]);
          return [
            [f[0], ab, ca],
            [f[1], bc, ab],
            [f[2], ca, bc],
            [ab, bc, ca],
          ];
        }(),
    ];
  }
  return (vertices: verts, triangles: tris);
}
