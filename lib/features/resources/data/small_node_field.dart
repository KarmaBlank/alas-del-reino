import 'dart:async';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../../core/workers/worker_pool.dart';
import '../../digging/data/cave_surface_openings.dart';
import '../../planet/domain/biome.dart';
import '../../planet/domain/surface_openings.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../domain/night_glow.dart';
import '../domain/resource_nodes.dart';

/// Ramas sueltas, guijarros y matas de pasto alto (`recursos.md` §2):
/// repartidos por semilla en una rejilla propia sobre el planeta (cubo
/// equiangular, celdas de ~3,2 u), igual en todas las PCs.
///
/// Se arman por trozos de 16 × 16 celdas en un isolate; [near] solo
/// devuelve lo ya armado (lo que falta se pide y llega en un cuadro o dos).
class SmallNodeField implements ResourceNodeSource {
  SmallNodeField(this.sampler)
      : _cells = _cellsFor(sampler.config.radius);

  final TerrainSampler sampler;
  final int _cells;

  static const cellSize = 3.2;
  static const chunk = 16;

  /// Marca de "capa" de los ids de esta rejilla (la escenografía usa
  /// niveles de parche < 31).
  static const level = 31;

  final Map<int, List<ResourceNode>> _chunks = {};
  final Set<int> _pending = {};

  /// Sube cuando llega un trozo nuevo (para rearmar lo que se dibuja).
  int revision = 0;

  static int _cellsFor(double radius) =>
      ((math.pi / 2 * radius) / cellSize).round();

  @override
  Iterable<ResourceNode> near(Vector3 p, double radius) sync* {
    final r2 = radius * radius;
    for (final key in _chunkKeysAround(p, radius)) {
      final list = _chunks[key];
      if (list == null) {
        _request(key);
        continue;
      }
      for (final n in list) {
        if (n.base.distanceToSquared(p) <= r2) yield n;
      }
    }
  }

  /// Olvida los trozos lejos de [p] (memoria).
  void forgetFar(Vector3 p, double keep) {
    final keepKeys = _chunkKeysAround(p, keep).toSet();
    _chunks.removeWhere((k, _) => !keepKeys.contains(k));
  }

  /// Los trozos de la rejilla alrededor de [p] (otras capas que usan la
  /// misma rejilla, como los nenúfares de `water.md` §13).
  Iterable<int> chunkKeysAround(Vector3 p, double radius) =>
      _chunkKeysAround(p, radius);

  /// Celdas por lado de cada cara del cubo.
  int get cells => _cells;

  /// Cara y coordenadas (−1..1) de la dirección [d], y al revés.
  static (int, double, double) faceOf(Vector3 d) => _toFace(d);
  static Vector3 facePoint(int face, double u, double v) =>
      _fromFace(face, u, v);

  Iterable<int> _chunkKeysAround(Vector3 p, double radius) sync* {
    final dir = p.normalized();
    final (face, u, v) = _toFace(dir);
    final n = _cells;
    final ci = ((u + 1) / 2 * n).floor(), cj = ((v + 1) / 2 * n).floor();
    final reach = (radius / cellSize).ceil() + 1;
    final nChunks = (n / chunk).ceil();
    final i0 = ((ci - reach) / chunk).floor(), i1 = ((ci + reach) / chunk).floor();
    final j0 = ((cj - reach) / chunk).floor(), j1 = ((cj + reach) / chunk).floor();
    for (var j = j0; j <= j1; j++) {
      for (var i = i0; i <= i1; i++) {
        // En el borde de una cara no se cruza a la otra (se pierde una
        // franja angosta, sin importancia).
        if (i < 0 || j < 0 || i >= nChunks || j >= nChunks) continue;
        yield (face << 24) | (i << 12) | j;
      }
    }
  }

  void _request(int key) {
    if (_pending.contains(key)) return;
    _pending.add(key);
    final job = (sampler: sampler, key: key, cells: _cells);
    unawaited(WorkerPool.shared.run(_buildChunkJob, job).then((list) {
      _pending.remove(key);
      _chunks[key] = list;
      revision++;
    }, onError: (_) => _pending.remove(key)));
  }

  /// Arma un trozo ya (pruebas), con las bocas de [openings].
  List<ResourceNode> buildNow(int key, {SurfaceOpenings? openings}) =>
      _buildChunk((sampler: sampler, key: key, cells: _cells), openings);

  static int chunkKeyAt(Vector3 p, double radius) {
    final n = _cellsFor(radius);
    final (face, u, v) = _toFace(p.normalized());
    final i = ((u + 1) / 2 * n).floor() ~/ chunk;
    final j = ((v + 1) / 2 * n).floor() ~/ chunk;
    return (face << 24) | (i << 12) | j;
  }
}

// ── Cubo equiangular ─────────────────────────────────────────────────

const _axes = [
  // (eje mayor, eje u, eje v) por cara: +X -X +Y -Y +Z -Z.
  (0, 1, 2), (0, 2, 1), (1, 2, 0), (1, 0, 2), (2, 0, 1), (2, 1, 0),
];

(int, double, double) _toFace(Vector3 d) {
  final ax = d.x.abs(), ay = d.y.abs(), az = d.z.abs();
  final int face;
  if (ax >= ay && ax >= az) {
    face = d.x > 0 ? 0 : 1;
  } else if (ay >= az) {
    face = d.y > 0 ? 2 : 3;
  } else {
    face = d.z > 0 ? 4 : 5;
  }
  final (m, a, b) = _axes[face];
  final c = [d.x, d.y, d.z];
  final big = c[m].abs();
  return (
    face,
    math.atan(c[a] / big) * 4 / math.pi,
    math.atan(c[b] / big) * 4 / math.pi,
  );
}

Vector3 _fromFace(int face, double u, double v) {
  final (m, a, b) = _axes[face];
  final c = [0.0, 0.0, 0.0];
  c[m] = face.isEven ? 1.0 : -1.0;
  c[a] = math.tan(u * math.pi / 4);
  c[b] = math.tan(v * math.pi / 4);
  return Vector3(c[0], c[1], c[2])..normalize();
}

// ── Reparto (isolate) ────────────────────────────────────────────────

/// Probabilidades por celda: (pasto alto, guijarro, rama).
const _odds = <Biome, (double, double, double)>{
  Biome.beach: (0.0, 0.12, 0.0),
  // 2026-12-07: más matas, guijarros y ramas (`recursos.md` §2.1).
  Biome.meadow: (0.4, 0.05, 0.05),
  Biome.dryGrass: (0.5, 0.07, 0.0),
  Biome.forest: (0.1, 0.06, 0.38),
  Biome.coldForest: (0.06, 0.08, 0.38),
  Biome.tundra: (0.0, 0.1, 0.0),
  Biome.swamp: (0.25, 0.03, 0.12),
  Biome.plateau: (0.16, 0.1, 0.03),
  Biome.hills: (0.1, 0.18, 0.05),
  Biome.rock: (0.0, 0.15, 0.0),
  Biome.cliffs: (0.0, 0.1, 0.0),
  Biome.snow: (0.0, 0.04, 0.0),
};

typedef _ChunkJob = ({TerrainSampler sampler, int key, int cells});

List<ResourceNode> _buildChunkJob(_ChunkJob job) => _buildChunk(job);

/// Media huella (u) de lo chico del suelo, con margen para el borde
/// redondeado de la roca.
const _footprint = 0.4;

/// Si algo puesto en [base] quedaría sobre el hueco de una cueva: el
/// centro y 8 puntos de su huella (`recursos.md` §2).
bool _overOpening(SurfaceOpenings open, TerrainSampler s, Vector3 base) {
  if (!open.anyNear(base.x, base.y, base.z, _footprint)) return false;
  final up = base.normalized();
  final x = up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))
    ..normalize();
  final z = up.cross(x);
  for (var k = 0; k <= 8; k++) {
    final a = k * math.pi / 4;
    final d = k == 8
        ? up
        : (base + (x * math.cos(a) + z * math.sin(a)) * _footprint)
      ..normalize();
    final g = s.config.radius +
        s.sample(d.x, d.y, d.z).elevation * s.config.maxElevation;
    if (open.openAt(d.x, d.y, d.z, g)) return true;
  }
  return false;
}

List<ResourceNode> _buildChunk(_ChunkJob job, [SurfaceOpenings? openings]) {
  // Nada sobre las bocas de las cuevas, como la escenografía y el pasto
  // (el dueño vio matas colgando del borde, 2026-12-28).
  final open = openings ?? caveOpeningsOf(job.sampler.config);
  final s = job.sampler;
  final face = job.key >> 24;
  final ci = (job.key >> 12) & 0xFFF, cj = job.key & 0xFFF;
  final n = job.cells;
  final r = s.config.radius, top = s.config.maxElevation;
  final out = <ResourceNode>[];
  for (var dj = 0; dj < SmallNodeField.chunk; dj++) {
    for (var di = 0; di < SmallNodeField.chunk; di++) {
      final i = ci * SmallNodeField.chunk + di;
      final j = cj * SmallNodeField.chunk + dj;
      if (i >= n || j >= n) continue;
      final id0 = NodeIds.pack(face, SmallNodeField.level, i, j, 0, 0);
      final rng = math.Random(id0 ^ (s.config.seed * 0x2545F491));
      final ju = rng.nextDouble(), jv = rng.nextDouble();
      final roll = rng.nextDouble();
      final size = rng.nextDouble();
      final u = (i + ju) / n * 2 - 1, v = (j + jv) / n * 2 - 1;
      final dir = _fromFace(face, u, v);
      final t = s.sample(dir.x, dir.y, dir.z);
      if (t.elevation <= 0.0005) continue;
      final shore = t.elevation <= 0.004;
      var (grass, pebble, branch) = _odds[t.biome] ?? (0.0, 0.0, 0.0);
      if (shore) (grass, pebble, branch) = (0.0, 0.15, 0.0);
      final NodeKind kind;
      if (roll < grass) {
        kind = NodeKind.tallGrass;
      } else if (roll < grass + pebble) {
        kind = NodeKind.pebble;
      } else if (roll < grass + pebble + branch) {
        kind = NodeKind.branch;
      } else {
        // Plantas que brillan (`scenery_v2.md` §21.1): en lo que queda de
        // la celda, con una tirada propia (las de antes no cambian).
        final glow = rng.nextDouble(), pick = rng.nextDouble();
        final odds = shore ? GlowPlants.shoreOdds : (GlowPlants.odds[t.biome] ?? 0.0);
        if (glow >= odds) continue;
        final g = GlowPlants.speciesFor(t.biome, pick, shore: shore);
        if (_overOpening(open, s, dir * (r + t.elevation * top))) continue;
        out.add(ResourceNode(
          id: NodeIds.pack(face, SmallNodeField.level, i, j, 0, NodeKind.glowPlant.index),
          kind: NodeKind.glowPlant,
          base: dir * (r + t.elevation * top),
          up: dir,
          species: g.index,
          height: 0.2,
          scale: 0.8 + size * 0.5,
        ));
        continue;
      }
      final base = dir * (r + t.elevation * top);
      if (_overOpening(open, s, base)) continue;
      out.add(ResourceNode(
        id: NodeIds.pack(face, SmallNodeField.level, i, j, 0, kind.index),
        kind: kind,
        base: base,
        up: dir,
        species: (size * 1000).floor(),
        height: switch (kind) {
          NodeKind.tallGrass => 0.34, // ResourceMeshes.tallGrassTop
          NodeKind.pebble => 0.04 + size * 0.03,
          _ => 0.02,
        },
        scale: 0.8 + size * 0.5,
      ));
    }
  }
  return out;
}
