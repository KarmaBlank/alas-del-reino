import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/core/workers/worker_pool.dart';
import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/digging/presentation/dig_controller.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Lo picado sin agujeros (`picar.md` §5.1): los trozos re-mallados de un
/// hoyo, juntos, no dejan rendijas por donde se vea el parche hundido.
void main() {
  final base = DigBase.of(const PlanetConfig(seed: 42));
  final ops = DigOps(base.planetRadius);
  const face = 2, c0 = 3000 * VoxelGrid.chunk;

  // Un hoyo de [n] golpes en la columna (i, j).
  List<DigOp> hole(int i, int j, int n) {
    final dir = VoxelGrid.columnDirection(VoxelGrid.columnKey(face, i, j));
    final f = VoxelGrid.faceUv(dir);
    final c = dir * base.radiusAt(f.face, f.u, f.v);
    return [
      for (var k = 0; k < n; k++) DigOp.dig(c - c.normalized() * (0.3 * k)),
    ];
  }

  // Los trozos que el controlador re-malla para [list].
  Set<int> chunksFor(List<DigOp> list) {
    final set = <int>{for (final o in list) ...ops.shownFor(o)};
    DigController.fillCorners(set);
    return set;
  }

  int sidesIn(Set<int> set, int k) {
    final a = VoxelGrid.ciOf(k), b = VoxelGrid.cjOf(k);
    bool has(int x, int y) => set.contains(VoxelGrid.chunkKey(face, x, y));
    return (has(a - 1, b) ? DigSides.lowI : 0) |
        (has(a + 1, b) ? DigSides.highI : 0) |
        (has(a, b - 1) ? DigSides.lowJ : 0) |
        (has(a, b + 1) ? DigSides.highJ : 0);
  }

  (double, double) colOf(Vector3 p) {
    final f = VoxelGrid.faceUv(p.normalized());
    return ((f.u + 1) / VoxelGrid.cellSize, (f.v + 1) / VoxelGrid.cellSize);
  }

  // Aristas sueltas fuera del borde con el parche y rayos desde arriba
  // que bajan 6 u sin tocar la malla.
  ({int holes, int rays, int misses}) measure(Set<int> set, List<DigOp> list) {
    final ids = <String, int>{};
    final pts = <Vector3>[];
    int weld(Vector3 p) => ids.putIfAbsent(
        '${(p.x * 2e4).round()},${(p.y * 2e4).round()},${(p.z * 2e4).round()}',
        () {
      pts.add(p);
      return pts.length - 1;
    });
    final edges = <(int, int), int>{};
    final tris = <(Vector3, Vector3, Vector3)>[];
    for (final ch in set) {
      final m = buildDigChunk(base, ch, list, sidesIn(set, ch));
      Vector3 at(int v) =>
          m.origin +
          Vector3(m.positions[v * 3], m.positions[v * 3 + 1],
              m.positions[v * 3 + 2]);
      for (var t = 0; t < m.indices.length; t += 3) {
        final v = [for (var q = 0; q < 3; q++) weld(at(m.indices[t + q]))];
        if (v[0] == v[1] || v[1] == v[2] || v[0] == v[2]) continue;
        tris.add((pts[v[0]], pts[v[1]], pts[v[2]]));
        for (var q = 0; q < 3; q++) {
          final a = v[q], b = v[(q + 1) % 3];
          final e = a < b ? (a, b) : (b, a);
          edges[e] = (edges[e] ?? 0) + 1;
        }
      }
    }
    bool inSet(double i, double j) => set.contains(VoxelGrid.chunkKey(
        face, i.floor() ~/ VoxelGrid.chunk, j.floor() ~/ VoxelGrid.chunk));
    // En la línea del borde del conjunto y en el suelo natural: ahí la
    // malla toca el parche.
    bool onBorder(Vector3 p) {
      final f = VoxelGrid.faceUv(p.normalized());
      final h = p.length - base.radiusAt(f.face, f.u, f.v);
      // Lo de abajo de la falda (`cuevas_v2.md` §13.12) cuelga justo en la
      // línea del borde.
      final hem = (h + digHemDepth(1)).abs() < 3e-3;
      if (h.abs() > 3e-3 && !hem) return false;
      final w = hem ? 0.02 : 0.5;
      final (i, j) = colOf(p);
      for (final di in [-w, 0.0, w]) {
        for (final dj in [-w, 0.0, w]) {
          if (!inSet(i + di, j + dj)) return true;
        }
      }
      return false;
    }

    var holes = 0;
    for (final e in edges.entries) {
      if (e.value != 1) continue;
      if (onBorder(pts[e.key.$1]) && onBorder(pts[e.key.$2])) continue;
      holes++;
    }
    // Rayos radiales desde 3 u sobre el suelo.
    final grid = <int, List<int>>{};
    for (var t = 0; t < tris.length; t++) {
      final (a, b, c) = tris[t];
      final ca = colOf(a), cb = colOf(b), cc = colOf(c);
      final i0 = math.min(ca.$1, math.min(cb.$1, cc.$1)).floor();
      final i1 = math.max(ca.$1, math.max(cb.$1, cc.$1)).floor();
      final j0 = math.min(ca.$2, math.min(cb.$2, cc.$2)).floor();
      final j1 = math.max(ca.$2, math.max(cb.$2, cc.$2)).floor();
      for (var i = i0; i <= i1; i++) {
        for (var j = j0; j <= j1; j++) {
          (grid[i * 200000 + j] ??= []).add(t);
        }
      }
    }
    bool hits(Vector3 o, Vector3 d, (Vector3, Vector3, Vector3) tri) {
      final (a, b, c) = tri;
      final e1 = b - a, e2 = c - a;
      final h = d.cross(e2);
      final det = e1.dot(h);
      if (det.abs() < 1e-12) return false;
      final s0 = o - a;
      final u = s0.dot(h) / det;
      if (u < -1e-6 || u > 1 + 1e-6) return false;
      final q = s0.cross(e1);
      final v = d.dot(q) / det;
      if (v < -1e-6 || u + v > 1 + 1e-6) return false;
      final t = e2.dot(q) / det;
      return t > 0 && t < 6;
    }

    var rays = 0, misses = 0;
    for (final ch in set) {
      final ci = VoxelGrid.ciOf(ch) * VoxelGrid.chunk;
      final cj = VoxelGrid.cjOf(ch) * VoxelGrid.chunk;
      for (var a = 0.02; a < VoxelGrid.chunk; a += 0.083) {
        for (var b = 0.02; b < VoxelGrid.chunk; b += 0.083) {
          final u = VoxelGrid.edge(0) + (ci + a) * VoxelGrid.cellSize;
          final v = VoxelGrid.edge(0) + (cj + b) * VoxelGrid.cellSize;
          final dir = VoxelGrid.direction(face, u, v);
          final o = dir * (base.radiusAt(face, u, v) + 3);
          rays++;
          final near = <int>{
            for (final ei in [-0.01, 0.01])
              for (final ej in [-0.01, 0.01])
                ...?grid[(ci + a + ei).floor() * 200000 +
                    (cj + b + ej).floor()],
          };
          if (!near.any((t) => hits(o, -dir, tris[t]))) misses++;
        }
      }
    }
    return (holes: holes, rays: rays, misses: misses);
  }

  test('las esquinas en L se completan con su diagonal', () {
    int k(int a, int b) => VoxelGrid.chunkKey(face, a, b);
    // # #
    // # .   ← la diagonal falta
    final l = {k(10, 10), k(11, 10), k(10, 11)};
    expect(DigController.fillCorners(l), isTrue);
    expect(l, contains(k(11, 11)));
    expect(DigController.fillCorners(l), isFalse, reason: 'ya está lleno');
    // Dos trozos que se tocan solo por la esquina no piden relleno.
    final diag = {k(20, 20), k(21, 21)};
    expect(DigController.fillCorners(diag), isFalse);
  });

  test('las esquinas de otro hilo son las mismas', () async {
    final rnd = math.Random(5);
    final some = {
      for (var i = 0; i < 500; i++)
        VoxelGrid.chunkKey(face, 40 + rnd.nextInt(30), 40 + rnd.nextInt(30)),
    };
    final want = {...some};
    DigController.fillCorners(want);
    final extra = await WorkerPool.shared
        .run(DigController.cornersFor, Int64List.fromList(some.toList()));
    expect(extra, isNotEmpty);
    expect(some.intersection(extra.toSet()), isEmpty);
    expect({...some, ...extra}, want);
  });

  test('un bloque de trozos que nadie quiere se suelta entero', () {
    int k(int a, int b) => VoxelGrid.chunkKey(face, a, b);
    // Un bloque de 2 × 2: cada uno es la diagonal de los otros tres. Antes
    // se sostenía solo y se juntaban al volar (6,5 GB a los 30 min).
    final block = [k(30, 30), k(31, 30), k(30, 31), k(31, 31)];
    expect(DigController.keepChunks({}, block, (_) => false), isEmpty);
    // Si la distancia retiene tres en L, la diagonal se queda con ellos.
    final held = {k(30, 30), k(31, 30), k(30, 31)};
    expect(DigController.keepChunks({}, block, held.contains),
        {...held, k(31, 31)});
    // Lo deseado más un trozo lejos que todavía se retiene.
    expect(DigController.keepChunks({k(1, 1)}, [k(1, 1), k(9, 9)], (_) => true),
        {k(1, 1), k(9, 9)});
  });

  for (final (name, i, j) in [
    ('en el medio de un trozo', c0 + 8, c0 + 8),
    ('junto al borde de un trozo', c0 + 16, c0 + 8),
    ('en la esquina de cuatro trozos', c0 + 16, c0 + 16),
  ]) {
    test('un hoyo $name no deja agujeros', () {
      final list = hole(i, j, 6);
      final set = chunksFor(list);
      final r = measure(set, list);
      // ignore: avoid_print
      print('$name: ${set.length} trozos, ${r.holes} aristas sueltas '
          'adentro, ${r.misses} de ${r.rays} rayos sin malla');
      expect(r.holes, 0);
      expect(r.misses, 0);
    });
  }

  test('las esquinas en L: lo mismo que mirar todos hasta que no cambie', () {
    final rnd = math.Random(5);
    const last = VoxelGrid.chunks - 1;
    var filled = 0;
    for (var round = 0; round < 200; round++) {
      final count = 20 + rnd.nextInt(80);
      final base = round.isEven ? 0 : last - 14;
      final set = {
        for (var i = 0; i < count; i++)
          VoxelGrid.chunkKey(
              rnd.nextInt(2), base + rnd.nextInt(15), base + rnd.nextInt(15)),
      };
      final want = {...set};
      bool has(int f, int x, int y) =>
          x >= 0 &&
          y >= 0 &&
          x <= last &&
          y <= last &&
          want.contains(VoxelGrid.chunkKey(f, x, y));
      for (var grew = true; grew;) {
        grew = false;
        for (var f = 0; f < 2; f++) {
          for (var x = base; x < base + 15; x++) {
            for (var y = base; y < base + 15; y++) {
              if (has(f, x, y)) continue;
              for (final (a, b) in const [(1, 1), (1, -1), (-1, 1), (-1, -1)]) {
                if (has(f, x + a, y + b) && has(f, x, y + b) && has(f, x + a, y)) {
                  grew = want.add(VoxelGrid.chunkKey(f, x, y)) || grew;
                }
              }
            }
          }
        }
      }
      final grown = {...set};
      expect(DigController.fillCorners(grown), want.length > set.length);
      expect(grown, want);
      filled += want.length - set.length;
    }
    expect(filled, greaterThan(500));
  });
}
