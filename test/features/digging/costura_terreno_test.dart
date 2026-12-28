import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/data/terrain_patch_builder.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/presentation/planet_renderer.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El borde entre los trozos de voxels y el terreno de alturas, mirado de
/// costado (`cuevas_v2.md` §13.12): por la rendija no se ve por debajo del
/// suelo.
void main() {
  const config = PlanetConfig(seed: 42);
  final sampler = TerrainSampler(config);
  final base = DigBase.of(config);
  const cell = VoxelGrid.cellSize;

  (double, double) colOf(Vector3 p) {
    final f = VoxelGrid.faceUv(p.normalized());
    return ((f.u + 1) / cell / 2, (f.v + 1) / cell / 2);
  }

  double under(Vector3 p) {
    final f = VoxelGrid.faceUv(p.normalized());
    return base.radiusAt(f.face, f.u, f.v) - p.length;
  }

  // Un bloque de 3 × 3 trozos sin picar, con un desnivel entre [lo] y [hi].
  int site(double lo, double hi) {
    final rnd = math.Random(42);
    for (var n = 0; n < 20000; n++) {
      final k = VoxelGrid.chunkKey(rnd.nextInt(6),
          8 + rnd.nextInt(VoxelGrid.chunks - 16),
          8 + rnd.nextInt(VoxelGrid.chunks - 16));
      final r = digRangeOf(base, k, const []);
      final drop = r.hi - r.lo - 0.9;
      if (r.lo > config.radius + 1 && drop > lo && drop < hi) return k;
    }
    throw StateError('sin sitio');
  }

  /// Rayos inclinados que cruzan el borde y no tocan nada.
  ({int rays, int holes}) measure(int mid, int stride, int level) {
    final face = VoxelGrid.faceOfChunk(mid);
    final a0 = VoxelGrid.ciOf(mid), b0 = VoxelGrid.cjOf(mid);
    final set = {
      for (var a = -1; a <= 1; a++)
        for (var b = -1; b <= 1; b++) VoxelGrid.chunkKey(face, a0 + a, b0 + b),
    };
    final tris = <(Vector3, Vector3, Vector3)>[];
    final grid = <int, List<int>>{};
    final ci = a0 * 8 + 4, cj = b0 * 8 + 4;
    void add(Vector3 a, Vector3 b, Vector3 c) {
      final p = [colOf(a), colOf(b), colOf(c)];
      final i0 = p.map((q) => q.$1).reduce(math.min).floor();
      final i1 = p.map((q) => q.$1).reduce(math.max).floor();
      final j0 = p.map((q) => q.$2).reduce(math.min).floor();
      final j1 = p.map((q) => q.$2).reduce(math.max).floor();
      if (i1 < ci - 30 || i0 > ci + 30 || j1 < cj - 30 || j0 > cj + 30) return;
      tris.add((a, b, c));
      for (var i = math.max(i0, ci - 30); i <= math.min(i1, ci + 30); i++) {
        for (var j = math.max(j0, cj - 30); j <= math.min(j1, cj + 30); j++) {
          (grid[i * 200000 + j] ??= []).add(tris.length - 1);
        }
      }
    }

    for (final k in set) {
      final a = VoxelGrid.ciOf(k), b = VoxelGrid.cjOf(k);
      bool has(int x, int y) => set.contains(VoxelGrid.chunkKey(face, x, y));
      final sides = (has(a - 1, b) ? DigSides.lowI : 0) |
          (has(a + 1, b) ? DigSides.highI : 0) |
          (has(a, b - 1) ? DigSides.lowJ : 0) |
          (has(a, b + 1) ? DigSides.highJ : 0);
      final r = digRangeOf(base, k, const []);
      for (final s in sectionsBetween(config.radius, r.lo, r.hi)) {
        final m = buildDigSection(
            base, null, VoxelGrid.sectionKey(k, s), const [], sides,
            stride: stride);
        Vector3 at(int v) =>
            m.origin +
            Vector3(m.positions[v * 3], m.positions[v * 3 + 1],
                m.positions[v * 3 + 2]);
        for (var t = 0; t < m.indices.length; t += 3) {
          add(at(m.indices[t]), at(m.indices[t + 1]), at(m.indices[t + 2]));
        }
      }
    }
    final n = 1 << level;
    final uc = -1 + (a0 * 16 + 8) * cell, vc = -1 + (b0 * 16 + 8) * cell;
    final key = PatchKey(face, level, ((uc + 1) / 2 * n).floor(),
        ((vc + 1) / 2 * n).floor());
    final m = buildTerrainPatch(sampler, key, 256, sinkChunks: set);
    Vector3 at(int v) => Vector3(
        m.positions[v * 3], m.positions[v * 3 + 1], m.positions[v * 3 + 2]);
    for (var t = 0; t < m.indices.length; t += 3) {
      add(at(m.indices[t]), at(m.indices[t + 1]), at(m.indices[t + 2]));
    }

    // La distancia a la cara de frente más cercana (las de espaldas no se
    // dibujan).
    double? cast(Vector3 o, Vector3 dir, double len) {
      final seen = <int>{};
      double? best;
      for (var s = 0.0; s <= len; s += 0.03) {
        final c = colOf(o + dir * s);
        for (final t in grid[c.$1.floor() * 200000 + c.$2.floor()] ??
            const <int>[]) {
          if (!seen.add(t)) continue;
          final (p, q, r) = tris[t];
          final e1 = q - p, e2 = r - p, h = dir.cross(e2), det = e1.dot(h);
          if (det < 1e-12) continue;
          final w = o - p, u = w.dot(h) / det;
          if (u < -1e-3 || u > 1.001) continue;
          final x = w.cross(e1), v = dir.dot(x) / det;
          if (v < -1e-3 || u + v > 1.001) continue;
          final d = e2.dot(x) / det;
          if (d > 0.001 && d < (best ?? len)) best = d;
        }
      }
      return best;
    }

    var rays = 0, holes = 0;
    for (var i = -25.03; i < 25.1; i += 1.07) {
      for (var j = -25.03; j < 25.1; j += 1.07) {
        if (math.max(i.abs(), j.abs()) < 22.5) continue;
        final u = uc + i * cell, v = vc + j * cell;
        if (u <= key.u0 || v <= key.v0 ||
            u >= key.u0 + key.size || v >= key.v0 + key.size) {
          continue;
        }
        final d = VoxelGrid.direction(face, u, v);
        final p = d * base.radiusAt(face, u, v);
        final e1 = d.cross(Vector3(.3, .5, .81)).normalized();
        final e2 = d.cross(e1);
        for (var az = 0; az < 8; az++) {
          for (final el in [0.15, 0.45]) {
            final h = e1 * math.cos(az * math.pi / 4) +
                e2 * math.sin(az * math.pi / 4);
            final dir = (h * math.cos(el) - d * math.sin(el)).normalized();
            final eye = p - dir * 1.5;
            // El ojo, por encima de lo dibujado; el final, bajo el suelo.
            final down = cast(eye + d * 3, -d, 7);
            if (down == null || down < 3.05) continue;
            if (under(p + dir * 2.5) < 0.35) continue;
            rays++;
            if (cast(eye, dir, 4) != null) continue;
            // De 0,05 u o más: los rayos de al lado tampoco tocan nada (una
            // grieta más fina, en la cuarta resolución, es menos de un
            // píxel).
            final wide = [e1, -e1, e2, -e2, d, -d]
                .where((q) => cast(eye + q * 0.025, dir, 4) == null)
                .length;
            if (wide >= 2) holes++;
          }
        }
      }
    }
    return (rays: rays, holes: holes);
  }

  test('la malla de un trozo soltado espera a que su suelo se cierre', () {
    const patch = PatchKey(2, 7, 40, 40), other = PatchKey(2, 7, 90, 90);
    final d = patch.centerDirection;
    final f = VoxelGrid.faceUv(d);
    final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
    bool done(List<PatchKey> dirty, List<PatchKey> job) =>
        TerrainRenderer.sinkDone(k, dirty: dirty, job: job);
    expect(done([patch], []), isFalse, reason: 'espera a rehacerse');
    expect(done([], [patch]), isFalse, reason: 'se está armando');
    expect(done([other], [other]), isTrue, reason: 'son de otro lugar');
    expect(done([], []), isTrue);
  });

  for (final (name, lo, hi) in [('llano', 0.2, 0.8), ('ladera', 1.8, 4.0)]) {
    test('por el borde no se ve por debajo del suelo: $name', () {
      final k = site(lo, hi);
      for (final (stride, level) in [(1, 7), (2, 7), (4, 6)]) {
        final r = measure(k, stride, level);
        // ignore: avoid_print
        print('$name, resolución $stride, parche $level: '
            '${r.holes} de ${r.rays} rayos por la rendija');
        expect(r.rays, greaterThan(500));
        expect(r.holes, 0);
      }
    });
  }
}
