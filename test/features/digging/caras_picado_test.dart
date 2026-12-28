import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/digging/presentation/dig_controller.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Los hoyos del pico se ven enteros (`picar.md` §5.2): el motor no dibuja
/// los triángulos que ve de espaldas, así que desde los ojos del viajero
/// todo rayo que entra al hoyo tiene que dar en una cara **de frente**.
void main() {
  for (final seed in [42, 43, 44]) {
    test('hoyos picados en ángulo, semilla $seed: nada se ve a través', () {
      final base = DigBase.of(PlanetConfig(seed: seed));
      final rnd = math.Random(seed);
      var holes = 0, rays = 0, misses = 0, reversed = 0;
      while (holes < 40) {
        final dir = VoxelGrid.columnDirection(VoxelGrid.columnKey(
            rnd.nextInt(6),
            20000 + rnd.nextInt(90000),
            20000 + rnd.nextInt(90000)));
        final f = VoxelGrid.faceUv(dir);
        final ground = base.radiusAt(f.face, f.u, f.v);
        if (ground < base.planetRadius + 1) continue;
        final e1 = dir.cross(Vector3(0.3, 0.9, 0.1))..normalize();
        final e2 = dir.cross(e1)..normalize();
        final az = rnd.nextDouble() * 2 * math.pi;
        final eye = dir * (ground + 1.2) +
            (e1 * math.cos(az) + e2 * math.sin(az)) *
                (0.4 + rnd.nextDouble());
        // En una ladera el ojo puede quedar dentro de la loma.
        final g = VoxelGrid.faceUv(eye.normalized());
        if (eye.length < base.radiusAt(g.face, g.u, g.v) + 0.3) continue;
        final spread = 0.1 + rnd.nextDouble() * 0.7;
        Vector3 aim(double wide) =>
            dir * (ground - 0.3) +
            (e1 * (rnd.nextDouble() - .5) + e2 * (rnd.nextDouble() - .5)) *
                (2 * wide);

        // Los golpes, cada uno donde da la mirada (0,08 u adentro).
        final ops = DigOps(base.planetRadius);
        double density(Vector3 p) {
          final g = VoxelGrid.faceUv(p.normalized());
          final r = p.length;
          return DigOps.applyAll(base.radiusAt(g.face, g.u, g.v) - r, p.x, p.y,
              p.z, r, ops.placed.toList());
        }

        final blows = 1 + rnd.nextInt(14);
        for (var b = 0; b < blows; b++) {
          final look = (aim(spread) - eye)..normalize();
          for (var s = 0.0; s < 4; s += 0.03) {
            final p = eye + look * s;
            if (density(p) <= 0) continue;
            ops.push(DigOp.carve(p + look * 0.08));
            break;
          }
        }
        if (ops.length == 0) continue;
        holes++;

        final set = <int>{for (final o in ops.placed) ...ops.shownFor(o)};
        DigController.fillCorners(set);
        final tris = <(Vector3, Vector3, Vector3)>[];
        final edges = <(String, String), int>{};
        final mid = <(String, String), Vector3>{};
        for (final ch in set) {
          final m = buildDigChunk(base, ch, ops.opsFor(ch), _sides(set, ch));
          Vector3 at(int v) => Vector3(m.positions[v * 3],
              m.positions[v * 3 + 1], m.positions[v * 3 + 2]);
          // Relativo al ojo: en 32 bits, a radio 12 500 se pierde medio
          // milímetro.
          final o = m.origin - eye;
          for (var t = 0; t < m.indices.length; t += 3) {
            final v = [for (var q = 0; q < 3; q++) o + at(m.indices[t + q])];
            tris.add((v[0], v[1], v[2]));
            final id = [
              for (final p in v)
                '${(p.x * 2e3).round()},${(p.y * 2e3).round()},${(p.z * 2e3).round()}',
            ];
            if (id.toSet().length < 3) continue;
            for (var q = 0; q < 3; q++) {
              final a = id[q], b = id[(q + 1) % 3];
              final up = a.compareTo(b) < 0;
              final e = up ? (a, b) : (b, a);
              edges[e] = (edges[e] ?? 0) + (up ? 1 : -1);
              mid[e] = eye + (v[q] + v[(q + 1) % 3]) * 0.5;
            }
          }
        }
        // Lejos de la fila del borde (esa se voltea a propósito para mirar
        // al aire), cada arista va una vez en cada sentido.
        for (final e in edges.entries) {
          if (e.value != 0 && !_nearBorder(set, mid[e.key]!)) reversed++;
        }

        for (var k = 0; k < 300; k++) {
          final look = (aim(spread + 0.3) - eye)..normalize();
          // Solo los que dan en la roca de lo re-mallado: afuera está el
          // terreno de alturas.
          Vector3? rock;
          for (var s = 0.0; s < 4 && rock == null; s += 0.05) {
            if (density(eye + look * s) > 0) rock = eye + look * s;
          }
          if (rock == null || _nearBorder(set, rock)) continue;
          rays++;
          if (!tris.any((t) => _frontHit(look, t))) misses++;
        }
      }
      // ignore: avoid_print
      print('semilla $seed: $holes hoyos, $reversed aristas al revés, '
          '$misses de $rays rayos sin cara de frente');
      expect(misses, 0);
      expect(reversed, 0);
    });
  }
}

int _sides(Set<int> set, int k) {
  final f = VoxelGrid.faceOfChunk(k);
  final a = VoxelGrid.ciOf(k), b = VoxelGrid.cjOf(k);
  bool has(int x, int y) => set.contains(VoxelGrid.chunkKey(f, x, y));
  return (has(a - 1, b) ? DigSides.lowI : 0) |
      (has(a + 1, b) ? DigSides.highI : 0) |
      (has(a, b - 1) ? DigSides.lowJ : 0) |
      (has(a, b + 1) ? DigSides.highJ : 0);
}

/// Si [p] está a menos de una columna y media del borde de [set].
bool _nearBorder(Set<int> set, Vector3 p) {
  final f = VoxelGrid.faceUv(p.normalized());
  final i = (f.u + 1) / VoxelGrid.cellSize, j = (f.v + 1) / VoxelGrid.cellSize;
  for (final di in const [-1.5, 0.0, 1.5]) {
    for (final dj in const [-1.5, 0.0, 1.5]) {
      if (!set.contains(VoxelGrid.chunkKey(
          f.face,
          (i + di).floor() ~/ VoxelGrid.chunk,
          (j + dj).floor() ~/ VoxelGrid.chunk))) {
        return true;
      }
    }
  }
  return false;
}

/// Si el rayo [d] desde el origen da en [tri] por su cara de frente.
bool _frontHit(Vector3 d, (Vector3, Vector3, Vector3) tri) {
  final (a, b, c) = tri;
  final e1 = b - a, e2 = c - a;
  if (e1.cross(e2).dot(d) >= 0) return false;
  final h = d.cross(e2);
  final det = e1.dot(h);
  if (det.abs() < 1e-12) return false;
  final s = -a;
  final u = s.dot(h) / det;
  if (u < -1e-4 || u > 1 + 1e-4) return false;
  final q = s.cross(e1);
  final v = d.dot(q) / det;
  if (v < -1e-4 || u + v > 1 + 1e-4) return false;
  return e2.dot(q) / det > 0;
}
