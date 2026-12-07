import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../digging/domain/voxel_grid.dart';
import '../domain/liquid_sim.dart';

/// La malla del agua de un trozo (`water.md` §12.6), relativa a [origin].
/// [feet]: los pies de las cascadas (donde salpica).
class LiquidMesh {
  LiquidMesh(this.origin, this.positions, this.normals, this.colors,
      this.indices, this.feet);
  final Vector3 origin;
  final Float32List positions, normals, colors;
  final Uint32List indices;
  final List<Vector3> feet;
  bool get isEmpty => indices.isEmpty;
}

/// Tipo de cara en el alfa del color (lo lee `liquid.fmat`).
abstract final class LiquidFace {
  static const top = 1.0, side = 0.5, fall = 0.0;
}

/// Arma la malla del agua del trozo [chunk]: tapa a la altura del nivel
/// de cada celda (sin tapa si hay agua encima), costados donde la vecina
/// tiene menos agua y no es sólida, y cortinas en las celdas que caen (la
/// cascada). El color lleva la corriente en el mundo (rgb = v / tope ×
/// ½ + ½) y el tipo de cara en el alfa.
LiquidMesh buildLiquidMesh(int chunk, LiquidSim sim, double radius) {
  final pos = <double>[], nor = <double>[], col = <double>[];
  final idx = <int>[];
  final feet = <Vector3>[];
  const h = VoxelGrid.layer;
  final cells = sim.cellsIn(chunk).toList();
  if (cells.isEmpty) {
    return LiquidMesh(Vector3.zero(), Float32List(0), Float32List(0),
        Float32List(0), Uint32List(0), feet);
  }
  final c0 = VoxelGrid.columnOf(cells.first);
  final origin = VoxelGrid.columnDirection(c0) *
      VoxelGrid.layerBottom(radius, VoxelGrid.layerOf(cells.first));

  final a = Vector3.zero(), b = Vector3.zero(), c = Vector3.zero(),
      d = Vector3.zero();

  void quad(Vector3 n, Vector3 flow, double kind) {
    final base = pos.length ~/ 3;
    for (final p in [a, b, c, d]) {
      pos.addAll([p.x - origin.x, p.y - origin.y, p.z - origin.z]);
      nor.addAll([n.x, n.y, n.z]);
      col.addAll([
        0.5 + 0.5 * flow.x,
        0.5 + 0.5 * flow.y,
        0.5 + 0.5 * flow.z,
        kind,
      ]);
    }
    idx.addAll([base, base + 1, base + 2, base, base + 2, base + 3]);
  }

  double heightOf(int cell) {
    final up = LiquidSim.above(cell);
    if (up != null && sim.storedAt(up) > 0) return h;
    if (sim.isSource(cell)) return h;
    final l = sim.levelAt(cell);
    if (l == 0) return 0;
    return (l / LiquidSim.full * h).clamp(0.012, h);
  }

  for (final cell in cells) {
    final column = VoxelGrid.columnOf(cell);
    final face = VoxelGrid.faceOfColumn(column);
    final i = VoxelGrid.iOf(column), j = VoxelGrid.jOf(column);
    final l = VoxelGrid.layerOf(cell);
    final u0 = VoxelGrid.edge(i), u1 = VoxelGrid.edge(i + 1);
    final v0 = VoxelGrid.edge(j), v1 = VoxelGrid.edge(j + 1);
    final d00 = VoxelGrid.direction(face, u0, v0);
    final d10 = VoxelGrid.direction(face, u1, v0);
    final d11 = VoxelGrid.direction(face, u1, v1);
    final d01 = VoxelGrid.direction(face, u0, v1);
    final up = VoxelGrid.columnDirection(column);
    final bottom = VoxelGrid.layerBottom(radius, l);
    final fall = sim.falling(cell);
    final flow = fall
        ? -up
        : sim.currentOf(cell, radius) / LiquidSim.maxCurrent;
    final top = fall ? h : heightOf(cell);
    if (fall) {
      // El pie de la cascada: abajo hay agua quieta o suelo.
      final below = LiquidSim.below(cell);
      if (below != null && feet.length < 8) {
        final under = LiquidSim.below(below);
        final landing = sim.storedAt(below) > 0 &&
            !sim.falling(below) &&
            (under == null || sim.storedAt(under) == 0);
        if (landing || sim.terrain.solid(below)) {
          feet.add(up * bottom);
        }
      }
    }
    // Tapa.
    final upCell = LiquidSim.above(cell);
    final covered = upCell != null && sim.storedAt(upCell) > 0;
    if (!covered && !fall) {
      final r = bottom + top;
      a.setFrom(d00 * r);
      b.setFrom(d10 * r);
      c.setFrom(d11 * r);
      d.setFrom(d01 * r);
      quad(up, flow, LiquidFace.top);
    }
    // Costados: −i, +i, −j, +j.
    for (var k = 0; k < 4; k++) {
      final n = LiquidSim.sideOf(cell, k);
      if (n == null || sim.terrain.solid(n)) continue;
      final nh = sim.falling(n) ? 0.0 : heightOf(n);
      if (nh >= top - 1e-4) continue;
      final (Vector3 p, Vector3 q) = switch (k) {
        0 => (d00, d01),
        1 => (d10, d11),
        2 => (d00, d10),
        _ => (d01, d11),
      };
      final lo = bottom + nh, hi = bottom + top;
      a.setFrom(p * lo);
      b.setFrom(q * lo);
      c.setFrom(q * hi);
      d.setFrom(p * hi);
      final out = switch (k) {
        0 => d00 - d10,
        1 => d10 - d00,
        2 => d00 - d01,
        _ => d01 - d00,
      }
        ..normalize();
      quad(out, flow, fall ? LiquidFace.fall : LiquidFace.side);
    }
  }
  return LiquidMesh(
    origin,
    Float32List.fromList(pos),
    Float32List.fromList(nor),
    Float32List.fromList(col),
    Uint32List.fromList(idx),
    feet,
  );
}
