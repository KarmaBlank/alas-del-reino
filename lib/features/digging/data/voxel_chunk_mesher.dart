import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/biome.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../domain/dig_materials.dart';
import '../domain/voxel_grid.dart';

/// Lo natural de un trozo de voxels y su anillo (`picar.md` §5): para cada
/// una de las 18 × 18 columnas (el trozo de 16 × 16 más una de cada
/// lado), la capa de arriba, el bioma, el color del bioma y si es agua.
/// Sale de la semilla (igual en todas las PCs). Dart puro: se arma en un
/// isolate.
class ChunkNature {
  ChunkNature({
    required this.chunk,
    required this.tops,
    required this.biomes,
    required this.colors,
    required this.wet,
  });

  static const side = VoxelGrid.chunk + 2;

  final int chunk;
  final Int32List tops;
  final Uint8List biomes;
  final Float32List colors;
  final Uint8List wet;

  /// Índice de la columna (di, dj) con −1..16.
  static int index(int di, int dj) => (dj + 1) * side + di + 1;

  int topAt(int di, int dj) => tops[index(di, dj)];
  Biome biomeAt(int di, int dj) => Biome.values[biomes[index(di, dj)]];
  bool wetAt(int di, int dj) => wet[index(di, dj)] == 1;
  LinearColor colorAt(int di, int dj) {
    final k = index(di, dj) * 3;
    return LinearColor(colors[k], colors[k + 1], colors[k + 2]);
  }

  /// La columna (di, dj) del trozo.
  int column(int di, int dj) => VoxelGrid.columnKey(
      VoxelGrid.faceOfChunk(chunk),
      (VoxelGrid.ciOf(chunk) * VoxelGrid.chunk + di)
          .clamp(0, VoxelGrid.cells - 1),
      (VoxelGrid.cjOf(chunk) * VoxelGrid.chunk + dj)
          .clamp(0, VoxelGrid.cells - 1));

  /// Material natural del cubito en la capa [l] de la columna (di, dj).
  DigMaterial naturalAt(int di, int dj, int l) {
    final top = topAt(di, dj);
    if (l > top) return DigMaterial.air;
    return DigRules.natural(biomeAt(di, dj), top - l);
  }

  /// Lee lo natural con [sampler] (en un isolate: ~324 muestras).
  static ChunkNature sample(TerrainSampler sampler, int chunk) {
    const n = side * side;
    final tops = Int32List(n), wet = Uint8List(n);
    final biomes = Uint8List(n);
    final colors = Float32List(n * 3);
    final face = VoxelGrid.faceOfChunk(chunk);
    final i0 = VoxelGrid.ciOf(chunk) * VoxelGrid.chunk;
    final j0 = VoxelGrid.cjOf(chunk) * VoxelGrid.chunk;
    final radius = sampler.config.radius;
    final top = sampler.config.maxElevation;
    for (var dj = -1; dj <= VoxelGrid.chunk; dj++) {
      for (var di = -1; di <= VoxelGrid.chunk; di++) {
        final d = VoxelGrid.direction(
            face,
            VoxelGrid.edge(i0 + di) + VoxelGrid.cellSize / 2,
            VoxelGrid.edge(j0 + dj) + VoxelGrid.cellSize / 2);
        final s = sampler.sample(d.x, d.y, d.z);
        final k = index(di, dj);
        final ground = radius + math.max(s.elevation, 0.0) * top;
        tops[k] = VoxelGrid.naturalTop(radius, ground);
        biomes[k] = s.biome.index;
        colors
          ..[k * 3] = s.color.r
          ..[k * 3 + 1] = s.color.g
          ..[k * 3 + 2] = s.color.b;
        final lake = sampler.lakeLevel(d.x, d.y, d.z);
        wet[k] = s.elevation <= 0.0005 ||
                (lake != null && s.elevation * top < lake)
            ? 1
            : 0;
      }
    }
    return ChunkNature(
        chunk: chunk, tops: tops, biomes: biomes, colors: colors, wet: wet);
  }
}

/// La malla de un trozo de voxels, relativa a [origin] (para no perder
/// precisión a radio 12 500).
class ChunkMesh {
  ChunkMesh(this.origin, this.positions, this.normals, this.colors,
      this.indices);
  final Vector3 origin;
  final Float32List positions, normals, colors;
  final Uint32List indices;
  int get faceCount => indices.length ~/ 6;
}

/// Arma la malla del trozo: un cubito por celda sólida y solo las caras
/// que dan al aire (las de abajo del todo no). Cada cara con su normal
/// (facetado) y el color de su material, un poco más oscuro en los
/// costados y abajo. [edit] da el material cambiado de un cubito (null:
/// el natural). ~1–3 ms por trozo: se puede rehacer en el hilo principal
/// tras cada golpe.
ChunkMesh buildChunkMesh(
    ChunkNature n, double radius, DigMaterial? Function(int cell) edit) {
  const c = VoxelGrid.chunk;
  final face = VoxelGrid.faceOfChunk(n.chunk);
  final i0 = VoxelGrid.ciOf(n.chunk) * c, j0 = VoxelGrid.cjOf(n.chunk) * c;

  // Capas: del fondo que se puede picar a lo más alto puesto.
  var lo = 1 << 30, hi = -(1 << 30);
  for (final t in n.tops) {
    lo = math.min(lo, t);
    hi = math.max(hi, t);
  }
  lo -= VoxelGrid.maxDepth + 1;
  hi += 1;
  final cols = <int>[
    for (var dj = -1; dj <= c; dj++)
      for (var di = -1; di <= c; di++) n.column(di, dj),
  ];
  // Lo puesto más arriba sube el techo.
  for (final col in cols) {
    for (var l = hi; l < hi + 64; l++) {
      if (edit(VoxelGrid.cellKey(col, l)) case final m?
          when m != DigMaterial.air) {
        hi = math.max(hi, l + 1);
      }
    }
  }

  DigMaterial at(int di, int dj, int l) {
    if (l < lo) return DigMaterial.stone;
    final col = cols[(dj + 1) * ChunkNature.side + di + 1];
    return edit(VoxelGrid.cellKey(col, l)) ?? n.naturalAt(di, dj, l);
  }

  // Esquinas de las columnas (17 × 17 direcciones).
  final corners = List<Vector3>.generate((c + 1) * (c + 1), (k) {
    final a = k % (c + 1), b = k ~/ (c + 1);
    return VoxelGrid.direction(
        face, VoxelGrid.edge(i0 + a), VoxelGrid.edge(j0 + b));
  });
  final center = VoxelGrid.direction(face, VoxelGrid.edge(i0 + c ~/ 2),
      VoxelGrid.edge(j0 + c ~/ 2));
  final origin = center * (radius + (n.topAt(c ~/ 2, c ~/ 2)) * VoxelGrid.layer);

  final pos = <double>[], nor = <double>[], col = <double>[];
  final idx = <int>[];
  final pa = Vector3.zero(), pb = Vector3.zero(), pc = Vector3.zero(),
      pd = Vector3.zero(), e1 = Vector3.zero(), e2 = Vector3.zero(),
      fn = Vector3.zero(), out = Vector3.zero();

  void corner(Vector3 into, int a, int b, int l) {
    into
      ..setFrom(corners[b * (c + 1) + a])
      ..scale(radius + l * VoxelGrid.layer)
      ..sub(origin);
  }

  void quad(double shade, (double, double, double) rgb) {
    e1
      ..setFrom(pb)
      ..sub(pa);
    e2
      ..setFrom(pd)
      ..sub(pa);
    e1.crossInto(e2, fn);
    if (fn.length2 < 1e-20) return;
    fn.normalize();
    final flip = fn.dot(out) < 0;
    if (flip) fn.negate();
    final base = pos.length ~/ 3;
    for (final p in [pa, pb, pc, pd]) {
      pos.addAll([p.x, p.y, p.z]);
      nor.addAll([fn.x, fn.y, fn.z]);
      col.addAll([rgb.$1 * shade, rgb.$2 * shade, rgb.$3 * shade, 1]);
    }
    if (flip) {
      idx.addAll([base, base + 2, base + 1, base, base + 3, base + 2]);
    } else {
      idx.addAll([base, base + 1, base + 2, base, base + 2, base + 3]);
    }
  }

  for (var dj = 0; dj < c; dj++) {
    for (var di = 0; di < c; di++) {
      final top = n.colorAt(di, dj);
      final up = corners[dj * (c + 1) + di];
      for (var l = lo; l <= hi; l++) {
        final m = at(di, dj, l);
        if (m == DigMaterial.air) continue;
        // Un pelito de variación por cubito (que se lean los cubitos).
        final h = ((di * 73856093) ^ (dj * 19349663) ^ (l * 83492791)) & 255;
        final jitter = 0.94 + 0.12 * h / 255;
        final rgb = DigRules.color(m, top);
        // Arriba.
        if (at(di, dj, l + 1) == DigMaterial.air) {
          corner(pa, di, dj, l + 1);
          corner(pb, di + 1, dj, l + 1);
          corner(pc, di + 1, dj + 1, l + 1);
          corner(pd, di, dj + 1, l + 1);
          out.setFrom(up);
          quad(jitter, rgb);
        }
        // Abajo.
        if (l > lo && at(di, dj, l - 1) == DigMaterial.air) {
          corner(pa, di, dj, l);
          corner(pb, di + 1, dj, l);
          corner(pc, di + 1, dj + 1, l);
          corner(pd, di, dj + 1, l);
          out
            ..setFrom(up)
            ..negate();
          quad(0.6 * jitter, rgb);
        }
        // Costados: −i, +i, −j, +j.
        for (final (si, sj) in const [(-1, 0), (1, 0), (0, -1), (0, 1)]) {
          if (at(di + si, dj + sj, l) != DigMaterial.air) continue;
          final a0 = si == 1 ? di + 1 : di, b0 = sj == 1 ? dj + 1 : dj;
          final a1 = si == 0 ? di + 1 : a0, b1 = sj == 0 ? dj + 1 : b0;
          corner(pa, a0, b0, l);
          corner(pb, a1, b1, l);
          corner(pc, a1, b1, l + 1);
          corner(pd, a0, b0, l + 1);
          // Afuera: a lo largo de la cara, hacia la columna vecina.
          if (si != 0) {
            out
              ..setFrom(corners[dj * (c + 1) + di + 1])
              ..sub(corners[dj * (c + 1) + di])
              ..scale(si.toDouble());
          } else {
            out
              ..setFrom(corners[(dj + 1) * (c + 1) + di])
              ..sub(corners[dj * (c + 1) + di])
              ..scale(sj.toDouble());
          }
          quad((si != 0 ? 0.82 : 0.74) * jitter, rgb);
        }
      }
    }
  }
  return ChunkMesh(
    origin,
    Float32List.fromList(pos),
    Float32List.fromList(nor),
    Float32List.fromList(col),
    Uint32List.fromList(idx),
  );
}

/// La capa sólida más alta de la columna (di, dj) del trozo, o null si
/// está todo picado (para la física: el suelo).
int? topSolid(
    ChunkNature n, int di, int dj, DigMaterial? Function(int cell) edit) {
  final col = n.column(di, dj);
  var top = n.topAt(di, dj);
  // Lo puesto encima.
  for (var l = top + 1; l < top + 64; l++) {
    if (edit(VoxelGrid.cellKey(col, l)) case final m?
        when m != DigMaterial.air) {
      top = l;
    }
  }
  for (var l = top; l >= top - VoxelGrid.maxDepth - 64; l--) {
    final m = edit(VoxelGrid.cellKey(col, l)) ?? n.naturalAt(di, dj, l);
    if (m != DigMaterial.air) return l;
  }
  return null;
}
