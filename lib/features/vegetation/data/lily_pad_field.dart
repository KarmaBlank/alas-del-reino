import 'dart:async';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/terrain_sampler.dart';
import '../../resources/data/small_node_field.dart';
import '../../resources/domain/resource_nodes.dart';
import '../domain/lily_pads.dart';
import '../../../core/workers/worker_pool.dart';

/// Dónde flotan los nenúfares (`water.md` §13.1): en la misma rejilla de
/// lo chico del suelo (`SmallNodeField`, celdas de ~3,2 u), en las celdas
/// de agua quieta y baja; por semilla, iguales en todas las PCs. Se
/// arman por trozos en un isolate; [near] solo da lo ya armado.
class LilyPadField {
  LilyPadField(this.grid);

  /// La rejilla (y su muestreador) de lo chico del suelo.
  final SmallNodeField grid;

  /// Capa propia de los ids (la de lo chico es 31; esta, 30).
  static const level = 30;

  final Map<int, List<LilyPad>> _chunks = {};
  final Set<int> _pending = {};

  /// Sube cuando llega un trozo nuevo.
  int revision = 0;

  Iterable<LilyPad> near(Vector3 p, double radius) sync* {
    final r = grid.sampler.config.radius;
    final r2 = radius * radius;
    for (final key in grid.chunkKeysAround(p, radius)) {
      final list = _chunks[key];
      if (list == null) {
        _request(key);
        continue;
      }
      for (final pad in list) {
        if ((pad.dir * r).distanceToSquared(p) <= r2) yield pad;
      }
    }
  }

  void forgetFar(Vector3 p, double keep) {
    final keepKeys = grid.chunkKeysAround(p, keep).toSet();
    _chunks.removeWhere((k, _) => !keepKeys.contains(k));
  }

  void _request(int key) {
    if (_pending.contains(key)) return;
    _pending.add(key);
    final job = (sampler: grid.sampler, key: key, cells: grid.cells);
    unawaited(WorkerPool.shared.run(_buildLilies, job).then((list) {
      _pending.remove(key);
      _chunks[key] = list;
      revision++;
    }, onError: (_) => _pending.remove(key)));
  }

  /// Arma un trozo ya (pruebas).
  List<LilyPad> buildNow(int key) =>
      _buildLilies((sampler: grid.sampler, key: key, cells: grid.cells));
}

/// Hondura y nivel del agua quieta en [d], o null si ahí no hay agua.
(double depth, double level, double swell)? _water(TerrainSampler s, Vector3 d) {
  final r = s.config.radius, top = s.config.maxElevation;
  final e = s.elevation(d.x, d.y, d.z);
  if (e <= 0) return (-e * top, r, s.swell(d.x, d.y, d.z));
  // Lago de montaña (`worldgen.md` §13.3): agua a su nivel, sin oleaje.
  final lake = s.lakeLevel(d.x, d.y, d.z);
  final h = e * top;
  if (lake != null && h < lake) return (lake - h, r + lake, 0);
  return null;
}

List<LilyPad> _buildLilies(({TerrainSampler sampler, int key, int cells}) job) {
  final s = job.sampler;
  final face = job.key >> 24;
  final ci = (job.key >> 12) & 0xFFF, cj = job.key & 0xFFF;
  final n = job.cells;
  final r = s.config.radius;
  final out = <LilyPad>[];
  const chunk = SmallNodeField.chunk;
  for (var dj = 0; dj < chunk; dj++) {
    for (var di = 0; di < chunk; di++) {
      final i = ci * chunk + di, j = cj * chunk + dj;
      if (i >= n || j >= n) continue;
      final id0 = NodeIds.pack(face, LilyPadField.level, i, j, 0, 0);
      final rng = math.Random(id0 ^ (s.config.seed * 0x5DEECE66));
      if (rng.nextDouble() >= LilyRules.cellOdds) continue;
      final u = (i + rng.nextDouble()) / n * 2 - 1;
      final v = (j + rng.nextDouble()) / n * 2 - 1;
      final center = SmallNodeField.facePoint(face, u, v);
      final w = _water(s, center);
      if (w == null || !LilyRules.fits(w.$1, w.$3)) continue;
      // Ejes del plano del agua en el centro del grupo.
      final helper = center.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
      final e1 = center.cross(helper)..normalize();
      final e2 = center.cross(e1)..normalize();
      final count = LilyRules.minPads +
          rng.nextInt(LilyRules.maxPads - LilyRules.minPads + 1);
      for (var k = 0; k < count; k++) {
        final a = rng.nextDouble() * 2 * math.pi;
        final d = LilyRules.spread * math.sqrt(rng.nextDouble());
        final size = LilyRules.minRadius +
            (LilyRules.maxRadius - LilyRules.minRadius) * rng.nextDouble();
        final yaw = rng.nextDouble() * 2 * math.pi;
        final flower = rng.nextDouble() < LilyRules.flowerOdds;
        final p = (center * r +
                e1 * (math.cos(a) * d) +
                e2 * (math.sin(a) * d))
            .normalized();
        // Cada hoja, en agua de verdad (al borde del grupo puede ser
        // orilla).
        final pw = _water(s, p);
        if (pw == null || pw.$1 < 0.05 || pw.$1 > LilyRules.maxDepth) continue;
        out.add(LilyPad(NodeIds.pack(face, LilyPadField.level, i, j, k, 1),
            p, pw.$2, size, yaw, flower));
      }
    }
  }
  return out;
}
