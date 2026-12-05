import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';


import '../../planet/domain/biome.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../sky/domain/cloud_field.dart';

/// La hierba de un parche como arreglos planos (`grass.md`), sin nada del
/// motor gráfico: se arma en un isolate y se prueba con tests normales.
class GrassMesh {
  const GrassMesh({
    required this.positions,
    required this.normals,
    required this.uvs,
    required this.colors,
    required this.indices,
    this.bounds,
  });

  /// Caja que la envuelve (min xyz, max xyz). La calcula el hilo que la
  /// arma: así el motor no recorre los vértices en el hilo principal.
  final Float32List? bounds;

  /// Calcula [bounds].
  static Float32List measure(Float32List positions) {
    final b = Float32List(6)
      ..fillRange(0, 3, double.infinity)
      ..fillRange(3, 6, double.negativeInfinity);
    for (var i = 0; i < positions.length; i += 3) {
      for (var k = 0; k < 3; k++) {
        final v = positions[i + k];
        if (v < b[k]) b[k] = v;
        if (v > b[3 + k]) b[3 + k] = v;
      }
    }
    return b;
  }

  /// 3 floats por vértice.
  final Float32List positions;

  /// 3 floats por vértice: el "arriba" del suelo (la hierba se ilumina
  /// como el prado, no como cada brizna).
  final Float32List normals;

  /// 2 floats por vértice: x = 0 en la base, 1 en la punta; y = rango de la
  /// mata (0..1), para que lejos desaparezcan de a poco y no en un corte.
  final Float32List uvs;

  /// 4 floats por vértice: rgb color lineal, a = alto de la brizna (lo
  /// usa el shader para aplastarla).
  final Float32List colors;

  final Uint32List indices;

  int get vertexCount => positions.length ~/ 3;
  bool get isEmpty => indices.isEmpty;
}

/// Matas por unidad² en un prado (en los húmedos, todas; en los secos,
/// la mitad).
const grassDensity = 92.0;

/// Las matas con rango menor a esto llegan lejos (la versión lejana solo
/// trae esas).
const grassFarRank = 0.2;

/// Esas matas son más anchas, IGUAL en la versión cercana y en la lejana:
/// si al cambiar de versión cambiaran de ancho, se vería el salto
/// ("popping").
const grassFarWidth = 1.5;

/// Arma la hierba de [key] sobre la MISMA rejilla de `res × res` que usa
/// el terreno ([buildTerrainPatch]): cada mata se apoya exactamente en el
/// triángulo que se dibuja, sin flotar ni hundirse.
///
/// Versión lejana: [maxRank] < 1 deja solo las matas de rango bajo (las
/// mismas que la versión cercana deja ver de lejos, así no saltan).
GrassMesh buildGrassPatch(
  TerrainSampler sampler,
  PatchKey key,
  int res, {
  double maxRank = 1,
}) =>
    buildGrassPatchParts(sampler, key, res, maxRank: maxRank, split: 1).first;

/// Igual que [buildGrassPatch], pero partida en `split × split` pedazos
/// (por cuadrante de la rejilla): así se sube a la GPU de a un pedazo por
/// cuadro y ningún cuadro carga con un parche entero (`grass.md`).
List<GrassMesh> buildGrassPatchParts(
  TerrainSampler sampler,
  PatchKey key,
  int res, {
  double maxRank = 1,
  int split = 2,
}) {
  final radius = sampler.config.radius;
  final maxElevation = sampler.config.maxElevation;
  final step = key.size / res;
  final side = res + 1;

  // La rejilla del terreno: posición y muestra (bioma, color, humedad).
  final grid = List<Vector3>.filled(side * side, Vector3.zero());
  final samples = List<TerrainSample?>.filled(side * side, null);
  for (var j = 0; j <= res; j++) {
    for (var i = 0; i <= res; i++) {
      final d = key.direction(key.u0 + i * step, key.v0 + j * step);
      final s = sampler.sample(d.x, d.y, d.z);
      samples[j * side + i] = s;
      grid[j * side + i] = d * (radius + s.elevation * maxElevation);
    }
  }

  final width = grid[res].distanceTo(grid[0]);
  final height = grid[res * side].distanceTo(grid[0]);
  final count = (width * height * grassDensity).round();
  final rng = math.Random(_patchSeed(sampler.config.seed, key));

  // Arreglos tipados que crecen solos: con listas de `double` armar un
  // parche tardaba ~0,8 s y la hierba no alcanzaba a salir al volar.
  final parts = [for (var k = 0; k < split * split; k++) _Part()];

  for (var n = 0; n < count; n++) {
    // Siempre se sacan los mismos números aunque la mata no se ponga: así
    // cambiar el bioma de un punto no mueve todas las demás.
    final a = rng.nextDouble() * res, b = rng.nextDouble() * res;
    final yaw = rng.nextDouble() * 2 * math.pi;
    final rank = rng.nextDouble();
    final tall = rng.nextDouble();
    final keep = rng.nextDouble();
    final flowerRoll = rng.nextDouble();
    final flowerKind = rng.nextInt(4);
    if (rank > maxRank) continue;

    final i = math.min(a.floor(), res - 1), j = math.min(b.floor(), res - 1);
    final fa = a - i, fb = b - j;
    final part = parts[(j * split ~/ res) * split + i * split ~/ res];
    final s = samples[(j + (fb > 0.5 ? 1 : 0)) * side + i + (fa > 0.5 ? 1 : 0)]!;
    // Cuánta hierba y qué tan alta en cada bioma (nada en playa, roca,
    // nieve, mesetas ni bajo el agua).
    final grassy = grassiness[s.biome];
    if (grassy == null) continue;
    // Más tupida donde hay humedad.
    if (keep > grassy.density * (0.7 + 0.3 * s.moisture)) continue;

    // El punto sobre el triángulo de la rejilla (misma diagonal que el
    // terreno: de (i+1, j) a (i, j+1)).
    final p00 = grid[j * side + i], p10 = grid[j * side + i + 1];
    final p01 = grid[(j + 1) * side + i], p11 = grid[(j + 1) * side + i + 1];
    final Vector3 p;
    final Vector3 faceNormal;
    if (fa + fb <= 1) {
      p = p00 + (p10 - p00) * fa + (p01 - p00) * fb;
      faceNormal = (p10 - p00).cross(p01 - p00);
    } else {
      p = p11 + (p01 - p11) * (1 - fa) + (p10 - p11) * (1 - fb);
      faceNormal = (p01 - p11).cross(p10 - p11);
    }
    final up = p.normalized();
    // Nada en lo empinado (ahí ya se ve roca).
    if (faceNormal.normalized().dot(up).abs() < 0.82) continue;

    // Manchas de unos metros: zonas más altas y algo más secas (claras y
    // amarillentas), otras bajas y más verdes. Así el prado no es parejo.
    final clump = _clumps(p);
    final c = Vector3(s.color.r, s.color.g, s.color.b)..multiply(
        Vector3(1 + 0.12 * clump, 1 + 0.06 * clump, 1 - 0.1 * clump));
    // La base del mismo tono que el suelo (si no, se ven manchas oscuras);
    // la punta más clara y amarillenta (luz que la atraviesa).
    // Base algo más oscura (profundidad del manto) y punta clara
    // verde-amarilla, como un prado pintado.
    // Base más oscura y verde azulada; punta clara y cálida (amarillo
    // lima al sol, como el pasto pintado de la referencia).
    // Base oscura del tono del suelo (se pierde en él: no se nota de dónde
    // salen) y punta clara y dorada, como el prado al sol de la referencia.
    final baseColor = Vector3(c.x * 0.62, c.y * 0.72, c.z * 0.8);
    final tipColor = c * 1.0 + Vector3(0.46, 0.34, 0.02) * (0.65 + 0.35 * clump);

    // Dos tangentes del suelo.
    var t1 = up.cross(Vector3(0, 1, 0));
    if (t1.length2 < 1e-6) t1 = up.cross(Vector3(1, 0, 0));
    t1.normalize();
    final t2 = up.cross(t1);
    // "Peinada" por el viento (el mismo de las nubes): todas las briznas se
    // inclinan más o menos hacia el mismo lado, como una alfombra de pasto
    // largo; no matas en estrella.
    final wind = CloudField.wind - up * CloudField.wind.dot(up);
    final combed = wind.normalized();

    // Larga y con mucha variación: hasta ~0,5 u las más altas.
    final bladeHeight =
        (0.14 + 0.2 * tall * tall) * grassy.height * (1 + 0.3 * clump);
    // 4 briznas delgadas como pinceladas (pedido del dueño): un solo
    // triángulo cada una, en punta. Cada una nace en su propio punto
    // (desparramadas ~5 cm, no las 4 del mismo sitio: la base se veía
    // gorda) y todas inclinadas hacia el lado del viento, unas más que
    // otras (antes iban casi derechas).
    for (var k = 0; k < 4; k++) {
      final angle = yaw + k * 2 * math.pi / 4 + (_bladeRandom(n, k, 3) - 0.5);
      final radial = t1 * math.cos(angle) + t2 * math.sin(angle);
      final out = (radial * 0.45 + combed * 0.75)..normalize();
      final across = up.cross(out)..normalize();
      final h = bladeHeight * (0.55 + 0.9 * _bladeRandom(n, k, 1));
      final halfWidth = (0.0045 + 0.003 * _bladeRandom(n, k, 2)) *
          (rank < grassFarRank ? grassFarWidth : 1);
      final lean = h * (0.28 + 0.32 * _bladeRandom(n, k, 4));
      final base = p + radial * (0.012 + 0.04 * _bladeRandom(n, k, 5));
      final tip = base + up * (h * 0.94) + out * lean;
      final v0 = part.vertices;
      // Normal inclinada hacia donde se inclina la brizna: mechones de luz
      // y sombra (no un color parejo).
      final bendLow = (up + out * 0.4)..normalize();
      final bendHigh = (up + out * 0.7)..normalize();
      part.vertex(base - across * halfWidth, bendLow, 0, rank, baseColor, 0);
      part.vertex(base + across * halfWidth, bendLow, 0, rank, baseColor, 0);
      part.vertex(tip, bendHigh, 1, rank, tipColor, h);
      // Los dos lados como triángulos de frente (el material descarta las
      // caras traseras).
      part.idx
        ..add3(v0, v0 + 1, v0 + 2)
        ..add3(v0 + 1, v0, v0 + 2);
    }

    // Flores mezcladas, pocas (decisión del dueño). Chiquitas (radio 1 cm)
    // y en copa (pétalos levantados): planas y de 1,4 cm, con la cámara
    // baja se veían como rombos de color flotando en el pasto.
    if (flowerRoll < 0.05) {
      final petal = _flowerColors[flowerKind];
      final h = bladeHeight * 1.05;
      final center = p + up * h;
      final heart = flowerKind == 0 ? Vector3(0.95, 0.78, 0.2) : petal * 0.7;
      final v0 = part.vertices;
      part.vertex(center, up, 1, rank, heart, h);
      for (var k = 0; k < 5; k++) {
        final angle = yaw + k * 2 * math.pi / 5;
        final dir = t1 * math.cos(angle) + t2 * math.sin(angle);
        part.vertex(center + dir * 0.01 + up * 0.005, up, 1, rank, petal, h);
      }
      for (var k = 0; k < 5; k++) {
        final a = v0 + 1 + k, b = v0 + 1 + (k + 1) % 5;
        part.idx
          ..add3(v0, a, b)
          ..add3(v0, b, a);
      }
    }
  }

  return [for (final p in parts) p.done()];
}

/// Los arreglos de un pedazo de parche.
class _Part {
  final pos = _Floats(), nor = _Floats(), uv = _Floats(), col = _Floats();
  final idx = _Ints();
  var vertices = 0;

  void vertex(Vector3 p, Vector3 up, double tip, double rank, Vector3 c,
      double h) {
    pos.add3(p.x, p.y, p.z);
    nor.add3(up.x, up.y, up.z);
    uv.add2(tip, rank);
    col.add4(c.x, c.y, c.z, h);
    vertices++;
  }

  GrassMesh done() => GrassMesh(
    positions: pos.done(),
    normals: nor.done(),
    uvs: uv.done(),
    colors: col.done(),
    indices: idx.done(),
  );
}

/// `Float32List` que crece al doble cuando se llena.
class _Floats {
  Float32List _data = Float32List(1 << 14);
  int _n = 0;

  void _room(int k) {
    if (_n + k <= _data.length) return;
    _data = Float32List(_data.length * 2)..setRange(0, _n, _data);
  }

  void add2(double a, double b) {
    _room(2);
    _data[_n++] = a;
    _data[_n++] = b;
  }

  void add3(double a, double b, double c) {
    _room(3);
    _data[_n++] = a;
    _data[_n++] = b;
    _data[_n++] = c;
  }

  void add4(double a, double b, double c, double d) {
    _room(4);
    _data[_n++] = a;
    _data[_n++] = b;
    _data[_n++] = c;
    _data[_n++] = d;
  }

  Float32List done() => Float32List.sublistView(_data, 0, _n);
}

/// `Uint32List` que crece al doble cuando se llena.
class _Ints {
  Uint32List _data = Uint32List(1 << 14);
  int _n = 0;

  void add3(int a, int b, int c) {
    if (_n + 3 > _data.length) {
      _data = Uint32List(_data.length * 2)..setRange(0, _n, _data);
    }
    _data[_n++] = a;
    _data[_n++] = b;
    _data[_n++] = c;
  }

  Uint32List done() => Uint32List.sublistView(_data, 0, _n);
}

/// Densidad (0..1) y alto relativo de la hierba por bioma (también la usa
/// la hierba v2, `grass_tile_data.dart`).
const grassiness = <Biome, ({double density, double height})>{
  Biome.meadow: (density: 1.0, height: 1.0),
  Biome.dryGrass: (density: 0.8, height: 0.9),
  Biome.swamp: (density: 0.7, height: 1.1),
  Biome.tundra: (density: 0.85, height: 0.75),
  Biome.hills: (density: 0.5, height: 0.7),
  Biome.forest: (density: 0.3, height: 0.8),
  Biome.coldForest: (density: 0.25, height: 0.7),
};

/// Blanco, amarillo, rosa y lila (colores lineales).
final _flowerColors = [
  Vector3(0.85, 0.85, 0.8),
  Vector3(0.9, 0.7, 0.1),
  Vector3(0.85, 0.3, 0.45),
  Vector3(0.5, 0.35, 0.85),
];

/// Semilla estable de un parche (no se usa `Object.hash`: no garantiza el
/// mismo valor entre ejecuciones, y aquí todos deben ver la misma hierba).
int _patchSeed(int seed, PatchKey k) =>
    (seed * 73856093 ^
        k.face * 19349663 ^
        k.level * 83492791 ^
        k.x * 2654435761 ^
        k.y * 40503) &
    0x7fffffff;

/// −1..1, suave, con manchas de 2–6 u (determinista: solo depende del
/// lugar).
double _clumps(Vector3 p) {
  final a = math.sin(p.x * 0.9 + p.z * 0.4) * math.sin(p.y * 0.7 - p.z * 1.1);
  final b = math.sin(p.x * 0.31 - p.y * 0.47 + 1.7) *
      math.sin(p.z * 0.37 + p.y * 0.23);
  return (0.6 * a + 0.6 * b).clamp(-1.0, 1.0);
}

/// 0..1 fijo para la brizna [k] de la mata [n] ([salt] separa alto,
/// grosor, etc.). Un hash y no el `Random` del parche, para no mover los
/// números de las demás matas.
double _bladeRandom(int n, int k, int salt) {
  var h = (n * 73856093) ^ (k * 19349663) ^ (salt * 83492791);
  h = (h ^ (h >> 13)) * 0x5bd1e995 & 0x7fffffff;
  h ^= h >> 15;
  return (h & 0xffff) / 0xffff;
}
