import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/cavern_decor.dart';
import 'package:alas_del_reino/features/digging/domain/dig_caves.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La malla de una caverna de verdad (`picar.md` §5, §15.3): vista desde
/// adentro, cerrada y sin caras colgando en el aire. Antes `touched()`
/// contaba columnas de 0,30 u (miden 0,11–0,19) y dejaba trozos de la sala
/// sin vecino: sus bordes se pegaban al suelo y bajaban como cortinas
/// oscuras por el medio de la sala.
void main() {
  test('el ancho de columna local nunca pasa el de verdad', () {
    const r = 12500.0;
    for (var i = 0; i <= 20; i++) {
      for (var j = 0; j <= 20; j++) {
        final u = -1 + i * 0.0999, v = -1 + j * 0.0999;
        final c = VoxelGrid.columnAt(VoxelGrid.direction(0, u, v));
        final w = VoxelGrid.localColumnWidth(c, r);
        expect(w, inInclusiveRange(0.1, 0.2));
      }
    }
  });

  test('una caverna real se malla cerrada, sin caras en el aire', () {
    const config = PlanetConfig(seed: 42);
    final base = DigBase.of(config);
    final sea = config.radius;
    double ground(Vector3 d) {
      final f = VoxelGrid.faceUv(d);
      final g = base.at(f.face, f.u, f.v);
      return g.wet ? sea : g.radius;
    }

    DigCave? cave;
    DigOp? hall;
    search:
    for (var a = 10; a < 40; a++) {
      for (var b = 30; b < 40; b++) {
        final c = DigCaves.caveOf(42, (0, a, b), ground, sea);
        for (final op in c?.ops ?? const <DigOp>[]) {
          if (op.radius > 3.3 && CavernDecor.of(op).pool != null) {
            cave = c;
            hall = op;
            break search;
          }
        }
      }
    }
    expect(hall, isNotNull);
    final o = DigOps(sea)..setNatural(cave!.ops, open: cave.open);
    // Los trozos que se mallan cerca de la sala (como `DigController`).
    final want = <int>{
      for (final op in cave.ops)
        if (op.center.distanceTo(hall!.center) < 25) ...o.touched(op),
    };
    int sides(int k) {
      final face = VoxelGrid.faceOfChunk(k);
      final a = VoxelGrid.ciOf(k), b = VoxelGrid.cjOf(k);
      bool has(int aa, int bb) =>
          want.contains(VoxelGrid.chunkKey(face, aa, bb));
      return (has(a - 1, b) ? DigSides.lowI : 0) |
          (has(a + 1, b) ? DigSides.highI : 0) |
          (has(a, b - 1) ? DigSides.lowJ : 0) |
          (has(a, b + 1) ? DigSides.highJ : 0);
    }

    // Los triángulos cerca de la sala, relativos a su centro.
    final c0 = hall!.center;
    final tris = <(Vector3, Vector3, Vector3)>[];
    for (final k in want) {
      final m = buildDigChunk(base, k, o.opsFor(k), sides(k), cave: true);
      Vector3 p(int i) =>
          m.origin +
          Vector3(m.positions[i * 3], m.positions[i * 3 + 1],
              m.positions[i * 3 + 2]) -
          c0;
      for (var t = 0; t < m.indices.length; t += 3) {
        final a = p(m.indices[t]);
        if (a.length > hall.radius + 6) continue;
        tris.add((a, p(m.indices[t + 1]), p(m.indices[t + 2])));
      }
    }
    double dens(Vector3 q) {
      final w = c0 + q;
      final f = VoxelGrid.faceUv(w.normalized());
      final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
      return DigOps.densityWith(
          base.radiusAt(f.face, f.u, f.v), w.x, w.y, w.z, o.opsFor(k));
    }

    double? hit(Vector3 from, Vector3 d) {
      double? best;
      for (final (a, b, c) in tris) {
        final e1 = b - a, e2 = c - a;
        final pv = d.cross(e2);
        final det = e1.dot(pv);
        if (det.abs() < 1e-12) continue;
        final inv = 1 / det;
        final tv = from - a;
        final u = tv.dot(pv) * inv;
        if (u < 0 || u > 1) continue;
        final qv = tv.cross(e1);
        final v = d.dot(qv) * inv;
        if (v < 0 || u + v > 1) continue;
        final s = e2.dot(qv) * inv;
        if (s > 1e-4 && (best == null || s < best)) best = s;
      }
      return best;
    }

    final up = c0.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    for (final from in [
      Vector3.zero(),
      -e1 * (hall.radius * 0.55),
      e2 * (hall.radius * 0.55) - up * (hall.radius * 0.3),
    ]) {
      var bad = 0;
      for (var i = 0; i < 16; i++) {
        for (var j = -3; j <= 3; j++) {
          final az = i * math.pi / 8, el = j * math.pi / 8;
          final d = (e1 * (math.cos(el) * math.cos(az)) +
              e2 * (math.cos(el) * math.sin(az)) +
              up * math.sin(el))
            ..normalize();
          double? solid;
          for (var t = 0.0; t < 2.2 * hall.radius; t += 0.03) {
            if (dens(from + d * t) > 0) {
              solid = t;
              break;
            }
          }
          if (solid == null) continue; // sale por el túnel
          final h = hit(from, d);
          // Ni hueco (no choca) ni cara en el aire (choca antes).
          if (h == null || h < solid - 0.3) bad++;
        }
      }
      expect(bad, 0, reason: 'desde $from');
    }
  });
}
