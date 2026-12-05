import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/biome.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../domain/scenery_obstacles.dart';

/// Rocas y árboles de un parche del terreno (`scenery.md`), como arreglos
/// planos (para armarse en un isolate). Todo sale de la semilla: el mismo
/// árbol en el mismo lugar para todos.
class SceneryMesh {
  SceneryMesh(this.positions, this.normals, this.colors, this.indices,
      this.obstacles, this.leaves);

  final Float32List positions;
  final Float32List normals;

  /// rgba; a: 1 normal, 0,6 piedra, 0,3 corteza (el material les pinta
  /// vetas, grietas y relieve).
  final Float32List colors;
  final Uint32List indices;

  /// Formas sólidas para chocar ([Obstacle] empaquetados, de a
  /// [Obstacle.stride] números). Solo la versión cercana las trae.
  final Float32List obstacles;

  /// Hojas y ramas de pino: tarjetas para `foliage.fmat` (solo cerca).
  final LeafCards leaves;

  bool get isEmpty => indices.isEmpty && leaves.isEmpty;
  int get vertexCount => positions.length ~/ 3;
}

/// Tarjetas de follaje: cada una, 4 vértices con uv (0..1), la normal del
/// volumen de la copa y color (a = 1 hojas anchas, 0 rama de pino).
class LeafCards {
  LeafCards(this.positions, this.normals, this.uvs, this.colors, this.indices);
  final Float32List positions, normals, uvs, colors;
  final Uint32List indices;
  bool get isEmpty => indices.isEmpty;
  int get cardCount => indices.length ~/ 6;
}

/// Cuántos lugares se prueban por lado del parche.
const sceneryGrid = 24;

/// Probabilidad de árbol y de roca en cada lugar, por bioma.
const _trees = <Biome, double>{
  Biome.forest: 0.55,
  Biome.coldForest: 0.5,
  Biome.swamp: 0.12,
  Biome.hills: 0.05,
  Biome.meadow: 0.035,
  Biome.tundra: 0.02,
  Biome.dryGrass: 0.02,
};
/// Arbustos (solo de cerca): matas redondas de hojas verde lima.
const _bushes = <Biome, double>{
  Biome.forest: 0.1,
  Biome.swamp: 0.06,
  Biome.hills: 0.045,
  Biome.coldForest: 0.04,
  Biome.meadow: 0.03,
  Biome.dryGrass: 0.02,
  Biome.tundra: 0.02,
};
const _rocks = <Biome, double>{
  Biome.hills: 0.09,
  Biome.rock: 0.07,
  Biome.cliffs: 0.05,
  Biome.plateau: 0.05,
  Biome.tundra: 0.045,
  Biome.dryGrass: 0.035,
  Biome.meadow: 0.025,
  Biome.forest: 0.02,
  Biome.coldForest: 0.03,
  Biome.snow: 0.012,
};

/// Arma rocas y árboles del parche [key]. [far]: versión simple (pocos
/// triángulos, sin rocas chicas) para lo lejano.
SceneryMesh buildScenery(TerrainSampler sampler, PatchKey key, {bool far = false}) {
  final config = sampler.config;
  final rng = math.Random(_seedFor(config.seed, key));
  final b = _Builder()..solids = !far;
  final cell = key.size / sceneryGrid;

  for (var j = 0; j < sceneryGrid; j++) {
    for (var i = 0; i < sceneryGrid; i++) {
      // Siempre los mismos números por lugar, se ponga algo o no.
      final ju = rng.nextDouble(), jv = rng.nextDouble();
      final roll = rng.nextDouble();
      final size = rng.nextDouble();
      final yaw = rng.nextDouble() * 2 * math.pi;
      final kind = rng.nextDouble();
      final shapeSeed = rng.nextInt(1 << 30);

      final dir = key.direction(
        key.u0 + (i + ju) * cell,
        key.v0 + (j + jv) * cell,
      )..normalize();
      final s = sampler.sample(dir.x, dir.y, dir.z);
      if (s.elevation <= 0.004) continue; // agua y orilla
      final ground = config.radius + s.elevation * config.maxElevation;
      final p = dir * ground;

      // Arboledas: los árboles sueltos de los prados se juntan en grupos.
      final grove = 0.5 +
          0.5 *
              math.sin(p.x * 0.031 + p.z * 0.017) *
              math.sin(p.y * 0.023 - p.x * 0.011 + 1.3);
      final treeChance =
          (_trees[s.biome] ?? 0) *
          (s.biome == Biome.forest || s.biome == Biome.coldForest
              ? 1.0
              : 2.4 * grove * grove);
      final rockChance = _rocks[s.biome] ?? 0;

      if (roll < treeChance) {
        if (_slope(sampler, dir) > 0.55) continue;
        // Pinos en el frío y las alturas; frondosos en lo cálido.
        final pine = s.biome == Biome.coldForest ||
            s.biome == Biome.tundra ||
            s.biome == Biome.hills ||
            kind < 0.55;
        final scale = 0.8 + size * 1.0;
        if (pine) {
          _pine(b, p, dir, yaw, scale, s.color, shapeSeed, far: far);
        } else {
          _broadleaf(b, p, dir, yaw, scale, s.color, shapeSeed, far: far);
        }
      } else if (roll < treeChance + rockChance) {
        // La mayoría medianas; de vez en cuando una roca enorme.
        final big = size > 0.88;
        if (far && !big && size < 0.6) continue;
        final width = big ? 1.8 + (size - 0.88) * 14 : 0.35 + size * 1.2;
        _rock(b, p, dir, yaw, width, s.color, shapeSeed, far: far);
      } else if (!far &&
          roll < treeChance + rockChance +
              (_bushes[s.biome] ?? 0) * (0.5 + grove)) {
        _bush(b, p, dir, yaw, 0.6 + size * 0.7, shapeSeed);
      }
    }
  }
  return b.build();
}

/// Pendiente del terreno (1 = 45°) medida a 1,5 u.
double _slope(TerrainSampler sampler, Vector3 dir) {
  final r = sampler.config.radius, top = sampler.config.maxElevation;
  final t1 = _tangent(dir);
  final t2 = dir.cross(t1);
  const d = 1.5;
  double h(Vector3 x) {
    final n = x.normalized();
    return sampler.elevation(n.x, n.y, n.z) * top;
  }

  final c = dir * r;
  final dx = (h(c + t1 * d) - h(c - t1 * d)) / (2 * d);
  final dz = (h(c + t2 * d) - h(c - t2 * d)) / (2 * d);
  return math.sqrt(dx * dx + dz * dz);
}

Vector3 _tangent(Vector3 up) {
  final t = up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0));
  return t..normalize();
}

/// Marco local en [p]: x y z de lado, y hacia arriba del planeta.
class _Frame {
  _Frame(this.origin, Vector3 up, double yaw) : up = up.normalized() {
    final t1 = _tangent(this.up);
    final t2 = this.up.cross(t1);
    x = t1 * math.cos(yaw) + t2 * math.sin(yaw);
    // (x, arriba, z) de mano derecha: si no, la malla sale espejada y las
    // caras quedan mirando hacia adentro (se ve el interior).
    z = x.cross(this.up);
  }
  final Vector3 origin, up;
  late final Vector3 x, z;

  Vector3 at(double lx, double ly, double lz) =>
      origin + x * lx + up * ly + z * lz;
  Vector3 dir(double lx, double ly, double lz) =>
      (x * lx + up * ly + z * lz)..normalize();
}

// --- Pinos -----------------------------------------------------------

/// Pino: tronco con corteza, un cuerpo interior oscuro (para que no se vea
/// a través) y **ramas**: 8 pisos de 5–7 ramas que caen un poco, cada una
/// una tarjeta con tallo y agujas dibujados (`foliage.fmat`), cruzada con
/// otra para que tenga volumen desde cualquier lado. Lejos: un cono.
void _pine(_Builder b, Vector3 p, Vector3 up, double yaw, double s,
    LinearColor ground, int seed, {required bool far}) {
  final f = _Frame(p, up, yaw);
  final rng = math.Random(seed);
  final hue = rng.nextDouble();
  // Verde pino oscuro y azulado; puntas algo más claras.
  final dark = Vector3(0.018 + 0.01 * hue, 0.075 + 0.02 * hue, 0.045);
  final light = Vector3(0.07 + 0.04 * hue, 0.2, 0.075);
  final tall = (2.8 + rng.nextDouble() * 1.0) * s;
  final width = (0.75 + rng.nextDouble() * 0.15) * s;
  if (far) {
    _tier(b, f, 0.15 * tall, 0.85 * tall, width * 0.95, 6, dark, light,
        tall, 0);
    return;
  }
  // El tronco acaba dentro de la copa: si llega a la punta, asoma entre
  // las ramas de arriba (se veía un palo café saliendo del pino).
  _cylinder(b, f, -0.2 * s, 0.72 * tall, 0.085 * s, 6,
      Vector3(0.24, 0.15, 0.09), alpha: 0.3);
  b
    ..capsule(f, -0.2 * s, 0.3 * tall, 0.12 * s)
    ..capsule(f, 0.2 * tall, 0.85 * tall, width * 0.45);
  // Cuerpo interior oscuro (lo que se ve entre las ramas).
  for (var k = 0; k < 3; k++) {
    final t = k / 2;
    _tier(b, f, (0.12 + 0.3 * t) * tall, (0.48 - 0.05 * t) * tall,
        width * (0.78 - 0.4 * t), 10, dark * 0.65, dark * 1.15, tall, k * 1.7);
  }
  // Las ramas.
  Vector3 volume(Vector3 v) {
    final rel = v - f.origin;
    final radial = rel - f.up * rel.dot(f.up);
    final along = radial.length2 < 1e-8 ? f.x : radial.normalized();
    return (along + f.up * 0.45)..normalize();
  }

  const tiers = 8;
  for (var t = 0; t < tiers; t++) {
    final tt = t / (tiers - 1);
    final y = (0.14 + 0.78 * tt) * tall;
    final count = t < tiers - 2 ? 7 : 5;
    for (var k = 0; k < count; k++) {
      final a = k * 2 * math.pi / count + t * 0.9 + rng.nextDouble() * 0.4;
      final out = f.dir(math.cos(a), 0, math.sin(a));
      final length = width * (1.15 - 0.85 * tt) * (0.85 + 0.3 * rng.nextDouble());
      final droop = 0.2 + 0.3 * rng.nextDouble() + 0.2 * (1 - tt);
      final along = (out * math.cos(droop) - f.up * math.sin(droop))
        ..normalize();
      final across = f.up.cross(along)..normalize();
      final across2 = along.cross(across)..normalize();
      final start = f.at(0, y, 0) + out * (0.04 * s);
      final color = _mix(dark, light,
          (0.3 + 0.5 * tt + 0.2 * rng.nextDouble()).clamp(0.0, 1.0));
      b
        ..card(start, along, across, length, length * 0.85, color, 0, volume)
        ..card(start, along, across2, length, length * 0.5, color * 0.9, 0,
            volume);
    }
  }
  // La punta: dos ramitas paradas, cruzadas.
  final top = f.at(0, 0.9 * tall, 0);
  final tipColor = light * 1.1;
  b
    ..card(top, f.up, f.x, 0.2 * tall, 0.12 * tall, tipColor, 0, volume)
    ..card(top, f.up, f.z, 0.2 * tall, 0.12 * tall, tipColor, 0, volume);
}

/// Un piso de ramas: cono con la falda caída (el borde queda más abajo
/// que un anillo intermedio) y el borde algo ondulado.
void _tier(_Builder b, _Frame f, double base, double height, double radius,
    int sides, Vector3 dark, Vector3 light, double tall, double phase) {
  Vector3 normal(double x, double y, double z) {
    // Del eje hacia afuera y hacia arriba: volumen suave.
    final n = f.dir(x, 0.35 + 0.5 * (y / tall), z);
    return n;
  }

  Vector3 shade(double y, double out) {
    final t = (y / tall).clamp(0.0, 1.0);
    // Más claro arriba y en el borde de cada piso (luz en las puntas).
    return _mix(dark, light, (0.15 + 0.55 * t + 0.3 * out).clamp(0.0, 1.0));
  }

  final apexY = base + height;
  final apex = b.vertex(f.at(0, apexY, 0), f.up, shade(apexY, 0.5));
  final mid = <int>[], rim = <int>[];
  for (var k = 0; k < sides; k++) {
    final a = k * 2 * math.pi / sides;
    final cx = math.cos(a), cz = math.sin(a);
    final wobble = 1.0 + 0.12 * math.sin(a * 3 + phase);
    // Borde en puntas (ramas): una sí, una no, más corta y más alta.
    final tipK = k.isEven;
    final full = radius * wobble;
    final r = full * (tipK ? 1.0 : 0.8);
    final my = base + height * 0.3;
    mid.add(b.vertex(f.at(cx * full * 0.6, my, cz * full * 0.6),
        normal(cx, my, cz), shade(my, 0.6)));
    final ry = base - height * (tipK ? 0.1 : -0.04) * wobble;
    rim.add(b.vertex(f.at(cx * r, ry, cz * r), normal(cx, ry, cz),
        shade(ry, tipK ? 1.0 : 0.3)));
  }
  for (var k = 0; k < sides; k++) {
    final k1 = (k + 1) % sides;
    b
      ..triangle(mid[k1], mid[k], apex)
      ..triangle(rim[k], mid[k], mid[k1])
      ..triangle(rim[k], mid[k1], rim[k1]);
  }
  // Por debajo, un disco oscuro (mirando hacia abajo) para que no se vea
  // hueco desde abajo. Vértices propios: su normal es hacia abajo.
  final down = f.dir(0, -1, 0);
  final under = b.vertex(f.at(0, base - height * 0.14, 0), down, dark * 0.7);
  final ring = [
    for (final i in rim) b.vertexAt(i, normal: down, color: dark * 0.8),
  ];
  for (var k = 0; k < sides; k++) {
    b.triangle(ring[k], ring[(k + 1) % sides], under);
  }
}

void _cylinder(_Builder b, _Frame f, double base, double height,
    double radius, int sides, Vector3 color, {double alpha = 1}) {
  final low = <int>[], high = <int>[];
  for (var k = 0; k < sides; k++) {
    final a = k * 2 * math.pi / sides;
    final cx = math.cos(a), cz = math.sin(a);
    final n = f.dir(cx, 0, cz);
    low.add(b.vertex(f.at(cx * radius, base, cz * radius), n, color * 0.7,
        alpha: alpha));
    high.add(b.vertex(f.at(cx * radius * 0.7, base + height, cz * radius * 0.7),
        n, color, alpha: alpha));
  }
  for (var k = 0; k < sides; k++) {
    final k1 = (k + 1) % sides;
    b
      ..triangle(low[k1], low[k], high[k1])
      ..triangle(high[k1], low[k], high[k]);
  }
}

// --- Árboles frondosos y arbustos ------------------------------------

// Verde lima pintado (como los arbustos de la referencia), más oscuro abajo.
Vector3 _leafDark(double hue) => Vector3(0.07 + 0.03 * hue, 0.22, 0.035);
Vector3 _leafLight(double hue) => Vector3(0.28 + 0.08 * hue, 0.55, 0.07);

/// Árbol de copa redonda: tronco y **ramas** de corteza que suben hacia
/// 13–16 racimos de hojas (cada uno, 3 tarjetas cruzadas con hojas
/// dibujadas), alrededor de un núcleo oscuro. Lejos: una bola.
void _broadleaf(_Builder b, Vector3 p, Vector3 up, double yaw, double s,
    LinearColor ground, int seed, {required bool far}) {
  final f = _Frame(p, up, yaw);
  final rng = math.Random(seed);
  final hue = rng.nextDouble();
  final dark = _leafDark(hue), light = _leafLight(hue);
  final crownR = (1.0 + rng.nextDouble() * 0.35) * s;
  final crownY = (1.85 + rng.nextDouble() * 0.4) * s;
  final center = Vector3(0, crownY, 0);
  if (far) {
    _foliage(b, f, center, crownR * 0.95, center, crownR, dark, light,
        rng.nextInt(1 << 30), 1);
    return;
  }
  final bark = Vector3(0.24, 0.16, 0.1);
  _cylinder(b, f, -0.2 * s, crownY * 0.85, 0.12 * s, 6, bark, alpha: 0.3);
  b
    ..capsule(f, -0.2 * s, crownY, 0.15 * s)
    ..ellipsoid(f, crownY + 0.1 * crownR, crownR * 0.9, crownR * 0.8);
  _crown(b, f, center, crownR, dark, light, rng,
      clusters: 13 + rng.nextInt(4), branches: true, s: s);
}

/// Arbusto: una copa chica pegada al suelo, sin tronco.
void _bush(_Builder b, Vector3 p, Vector3 up, double yaw, double s,
    int seed) {
  final f = _Frame(p, up, yaw);
  final rng = math.Random(seed);
  final hue = rng.nextDouble();
  final r = (0.45 + rng.nextDouble() * 0.25) * s;
  _crown(b, f, Vector3(0, r * 0.55, 0), r, _leafDark(hue) * 1.1,
      _leafLight(hue), rng, clusters: 7 + rng.nextInt(3), branches: false,
      s: s * 0.5);
}

/// Copa: núcleo oscuro, ramas (si [branches]) y racimos de hojas.
void _crown(_Builder b, _Frame f, Vector3 center, double crownR,
    Vector3 dark, Vector3 light, math.Random rng,
    {required int clusters, required bool branches, required double s}) {
  final worldCenter = f.at(center.x, center.y, center.z);
  // Núcleo: lo que se ve entre los racimos (sombra dentro de la copa).
  // Grande (dos tercios de la copa): así la silueta es una masa llena y las
  // tarjetas de hojas solo la visten por fuera, sin hojas sueltas
  // flotando alrededor.
  _foliage(b, f, center, crownR * 0.66, center, crownR, dark * 0.8,
      dark * 1.3, rng.nextInt(1 << 30), 1);
  Vector3 volume(Vector3 v) {
    final n = (v - worldCenter)..normalize();
    return (n + f.up * 0.25)..normalize();
  }

  for (var k = 0; k < clusters; k++) {
    // Repartidos por la copa, más arriba que abajo.
    final a = k * 2.39996 + rng.nextDouble() * 0.6;
    final elev = -0.35 + 1.15 * rng.nextDouble();
    final dirLocal = Vector3(math.cos(a) * math.cos(elev), math.sin(elev),
        math.sin(a) * math.cos(elev));
    final c = center + dirLocal * (crownR * (0.6 + 0.18 * rng.nextDouble()));
    final rc = crownR * (0.4 + 0.1 * rng.nextDouble());
    final pos = f.at(c.x, c.y, c.z);
    if (branches && k.isEven) {
      // Una rama desde el tronco hasta el racimo (uno sí, uno no).
      final from = f.at(0, center.y - crownR * (0.4 + 0.3 * rng.nextDouble()), 0);
      _limb(b, from, pos, 0.06 * s, 0.025 * s, Vector3(0.24, 0.16, 0.1));
    }
    final h = ((c.y - center.y) / crownR).clamp(-1.0, 1.0);
    final color = _mix(dark, light, _smooth(-1.3, 0.9, h)) *
        (0.9 + 0.2 * rng.nextDouble());
    // 3 tarjetas cruzadas, giradas al azar.
    final axis = Vector3(rng.nextDouble() - 0.5, rng.nextDouble() - 0.5,
        rng.nextDouble() - 0.5)
      ..normalize();
    final t1 = _tangent(axis);
    final t2 = axis.cross(t1)..normalize();
    for (final (u, v) in [(t1, t2), (t2, axis), (axis, t1)]) {
      b.card(pos - u * rc, u, v, rc * 2, rc * 2, color, 1, volume);
    }
  }
}

/// Una rama: cilindro de 5 lados de [a] a [c] que se afina.
void _limb(_Builder b, Vector3 a, Vector3 c, double r0, double r1,
    Vector3 color) {
  final axis = (c - a)..normalize();
  final t1 = _tangent(axis);
  // Igual que el marco local: (t1, eje, t1 × eje) de mano derecha.
  final t2 = t1.cross(axis)..normalize();
  const sides = 5;
  final low = <int>[], high = <int>[];
  for (var k = 0; k < sides; k++) {
    final ang = k * 2 * math.pi / sides;
    final n = t1 * math.cos(ang) + t2 * math.sin(ang);
    low.add(b.vertex(a + n * r0, n, color * 0.75, alpha: 0.3));
    high.add(b.vertex(c + n * r1, n, color, alpha: 0.3));
  }
  for (var k = 0; k < sides; k++) {
    final k1 = (k + 1) % sides;
    b
      ..triangle(low[k1], low[k], high[k1])
      ..triangle(high[k1], low[k], high[k]);
  }
}

/// Un racimo de hojas: bola abultada con normales que salen de [center]
/// (la copa entera) y color de oscuro (abajo) a claro (arriba).
void _foliage(_Builder b, _Frame f, Vector3 c, double radius, Vector3 center,
    double crownR, Vector3 dark, Vector3 light, int seed, int subdivisions) {
  final sphere = _spheres[subdivisions];
  final rng = math.Random(seed);
  final phase = rng.nextDouble() * 6.3;
  final first = b.vertexCount;
  for (final v in sphere.vertices) {
    final bump = 1.0 + 0.14 * math.sin(v.x * 3.1 + v.z * 2.3 + phase) +
        0.08 * math.sin(v.y * 4.7 - phase);
    final local = c + Vector3(v.x, v.y * 0.85, v.z) * (radius * bump);
    final fromCenter = (local - center)..normalize();
    final n = (fromCenter * 0.75 + v * 0.25)..normalize();
    final h = ((local.y - center.y) / crownR).clamp(-1.0, 1.0);
    final col = _mix(dark, light, _smooth(-0.9, 0.9, h));
    b.vertex(f.at(local.x, local.y, local.z), f.dir(n.x, n.y, n.z), col);
  }
  for (final t in sphere.triangles) {
    b.triangle(first + t[0], first + t[1], first + t[2]);
  }
}

// --- Rocas -----------------------------------------------------------

/// Roca en losa (como la referencia): ancha y baja, algo inclinada, con la
/// cara de arriba casi plana; gris azulado con poco musgo. Las vetas,
/// grietas y el relieve los pinta el material (alfa 0,6 = piedra).
void _rock(_Builder b, Vector3 p, Vector3 up, double yaw, double width,
    LinearColor ground, int seed, {required bool far}) {
  final rng = math.Random(seed);
  final level = _Frame(p, up, yaw);
  final tilt = (rng.nextDouble() - 0.5) * 0.6;
  final f = _Frame(p, (level.up * math.cos(tilt) + level.x * math.sin(tilt)),
      yaw);
  final tone = 0.85 + rng.nextDouble() * 0.3;
  final stone = Vector3(0.25, 0.28, 0.32) * tone;
  final moss = Vector3(0.2, 0.36, 0.08);
  final height = width * (0.36 + rng.nextDouble() * 0.24);
  b.ellipsoid(f, height * 0.2, width * 0.95, height * 0.9);
  _blob(b, f, 0, height * 0.2, 0, width, height, stone, moss, seed,
      far ? 1 : (width > 1.4 ? 3 : 2), 0.2,
      mossOnTop: true, flatTop: 0.62 + 0.2 * rng.nextDouble(), alpha: 0.6);
}

/// Una bola deformada (octaedro subdividido). [top] tiñe lo que mira
/// hacia arriba (luz pintada en copas, musgo en rocas).
void _blob(_Builder b, _Frame f, double cx, double cy, double cz,
    double radius, double height, Vector3 color, Vector3 top, int seed,
    int subdivisions, double lumpiness,
    {bool mossOnTop = false, double flatTop = 1, double alpha = 1}) {
  final sphere = _spheres[subdivisions];
  final rng = math.Random(seed);
  final axes = [
    for (var k = 0; k < 3; k++)
      Vector3(rng.nextDouble() - 0.5, rng.nextDouble() - 0.5,
              rng.nextDouble() - 0.5)
          .normalized(),
  ];
  final phases = [for (var k = 0; k < 3; k++) rng.nextDouble() * 6.3];
  final first = b.vertexCount;
  for (final v in sphere.vertices) {
    var bump = 1.0;
    for (var k = 0; k < 3; k++) {
      bump += lumpiness * math.sin(v.dot(axes[k]) * (2.5 + k) + phases[k]) /
          (k + 1);
    }
    final lx = v.x * radius * bump, lz = v.z * radius * bump;
    // Cara de arriba recortada: losa, no bola.
    final ly = math.min(v.y * height * bump, height * flatTop);
    final up = v.y;
    var c = mossOnTop
        ? _mix(color, top, _smooth(0.6, 0.95, up) * 0.5)
        : _mix(color, top, _smooth(-0.2, 1.0, up));
    // Más oscuro abajo (donde toca el suelo): asienta la roca y no flota.
    if (mossOnTop) c = c * (0.45 + 0.55 * _smooth(-0.5, 0.45, up));
    // En la cara recortada, la normal mira hacia arriba.
    final cutTop = v.y * height * bump > height * flatTop;
    b.vertex(f.at(cx + lx, cy + ly, cz + lz),
        cutTop
            ? f.dir(v.x * 0.25 / radius, 1 / height, v.z * 0.25 / radius)
            : f.dir(v.x / radius, v.y / height, v.z / radius),
        c, alpha: alpha);
  }
  for (final t in sphere.triangles) {
    b.triangle(first + t[0], first + t[1], first + t[2]);
  }
}

Vector3 _mix(Vector3 a, Vector3 b, double t) => a + (b - a) * t;
double _smooth(double e0, double e1, double x) {
  final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
  return t * t * (3 - 2 * t);
}

/// Octaedro subdividido 0 a 3 veces (esferas de 8, 32, 128 y 512 caras).
final List<({List<Vector3> vertices, List<List<int>> triangles})> _spheres = [
  for (var s = 0; s < 4; s++) _octasphere(s),
];

({List<Vector3> vertices, List<List<int>> triangles}) _octasphere(int subs) {
  final v = <Vector3>[
    Vector3(1, 0, 0), Vector3(-1, 0, 0), Vector3(0, 1, 0),
    Vector3(0, -1, 0), Vector3(0, 0, 1), Vector3(0, 0, -1),
  ];
  var tris = <List<int>>[
    [2, 4, 0], [2, 1, 4], [2, 5, 1], [2, 0, 5],
    [3, 0, 4], [3, 4, 1], [3, 1, 5], [3, 5, 0],
  ];
  for (var s = 0; s < subs; s++) {
    final mid = <int, int>{};
    int half(int a, int c) {
      final k = a < c ? a * 100000 + c : c * 100000 + a;
      return mid.putIfAbsent(k, () {
        v.add((v[a] + v[c])..normalize());
        return v.length - 1;
      });
    }

    tris = [
      for (final t in tris) ...() {
        final ab = half(t[0], t[1]), bc = half(t[1], t[2]),
            ca = half(t[2], t[0]);
        return [
          [t[0], ab, ca], [ab, t[1], bc], [ca, bc, t[2]], [ab, bc, ca],
        ];
      }(),
    ];
  }
  return (vertices: v, triangles: tris);
}

int _seedFor(int seed, PatchKey k) =>
    (seed * 73856093) ^
    (k.face * 19349663) ^
    (k.level * 83492791) ^
    (k.x * 2654435761) ^
    (k.y * 40503);

class _Builder {
  final _pos = <double>[], _nor = <double>[], _col = <double>[];
  final _idx = <int>[];

  int get vertexCount => _pos.length ~/ 3;

  int vertex(Vector3 p, Vector3 n, Vector3 c, {double alpha = 1}) {
    _pos.addAll([p.x, p.y, p.z]);
    _nor.addAll([n.x, n.y, n.z]);
    _col.addAll([c.x, c.y, c.z, alpha]);
    return vertexCount - 1;
  }

  final _lp = <double>[], _ln = <double>[], _luv = <double>[], _lc = <double>[];
  final _li = <int>[];

  /// Una tarjeta de follaje que sale de [start] hacia [along] ([length]) y
  /// de ancho [width] hacia [across] (centrada). [kind]: 1 hojas, 0 pino.
  /// [volume] da la normal de cada vértice (la del volumen de la copa).
  void card(Vector3 start, Vector3 along, Vector3 across, double length,
      double width, Vector3 color, double kind,
      Vector3 Function(Vector3) volume) {
    final first = _lp.length ~/ 3;
    final half = across * (width / 2);
    final end = start + along * length;
    for (final (p, u, v) in [
      (start - half, 0.0, 0.0),
      (end - half, 1.0, 0.0),
      (end + half, 1.0, 1.0),
      (start + half, 0.0, 1.0),
    ]) {
      final n = volume(p);
      _lp.addAll([p.x, p.y, p.z]);
      _ln.addAll([n.x, n.y, n.z]);
      _luv.addAll([u, v]);
      _lc.addAll([color.x, color.y, color.z, kind]);
    }
    _li.addAll([first, first + 1, first + 2, first, first + 2, first + 3]);
  }

  void triangle(int a, int b, int c) => _idx.addAll([a, b, c]);

  /// Copia el vértice [i] (misma posición) con otra normal y color.
  int vertexAt(int i, {required Vector3 normal, required Vector3 color}) =>
      vertex(Vector3(_pos[i * 3], _pos[i * 3 + 1], _pos[i * 3 + 2]), normal,
          color);

  final _solid = <double>[];
  bool solids = true;

  /// Una forma sólida a lo largo del "arriba" de [f], de [y0] a [y1].
  void capsule(_Frame f, double y0, double y1, double radius) {
    if (!solids) return;
    Obstacle(f.at(0, (y0 + y1) / 2, 0), f.up, radius,
        halfLength: math.max(0, (y1 - y0) / 2 - radius)).writeTo(_solid);
  }

  void ellipsoid(_Frame f, double y, double radius, double height) {
    if (!solids) return;
    Obstacle(f.at(0, y, 0), f.up, radius, squash: height / radius)
        .writeTo(_solid);
  }

  SceneryMesh build() => SceneryMesh(
    Float32List.fromList(_pos),
    Float32List.fromList(_nor),
    Float32List.fromList(_col),
    Uint32List.fromList(_idx),
    Float32List.fromList(_solid),
    LeafCards(
      Float32List.fromList(_lp),
      Float32List.fromList(_ln),
      Float32List.fromList(_luv),
      Float32List.fromList(_lc),
      Uint32List.fromList(_li),
    ),
  );
}
