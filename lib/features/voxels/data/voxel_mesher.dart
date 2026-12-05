import 'dart:typed_data';

import '../domain/voxel_material.dart';
import '../domain/voxel_world.dart';

/// Una malla como arreglos planos (se arma en un isolate).
class VoxelMesh {
  const VoxelMesh({
    required this.positions,
    required this.normals,
    required this.uvs,
    required this.colors,
    required this.indices,
  });

  final Float32List positions;
  final Float32List normals;

  /// x: material (para el shader); y: sin uso.
  final Float32List uvs;
  final Float32List colors;
  final Uint32List indices;

  int get quadCount => indices.length ~/ 6;
}

class _Arrays {
  final pos = <double>[], nor = <double>[], uv = <double>[], col = <double>[];
  final idx = <int>[];

  void quad(List<double> a, List<double> b, List<double> c, List<double> d,
      List<double> n, List<double> rgb, double materialId, double alpha) {
    // Que el frente mire hacia la normal (antihorario visto desde afuera).
    final e1 = [b[0] - a[0], b[1] - a[1], b[2] - a[2]];
    final e2 = [c[0] - a[0], c[1] - a[1], c[2] - a[2]];
    final cross = [
      e1[1] * e2[2] - e1[2] * e2[1],
      e1[2] * e2[0] - e1[0] * e2[2],
      e1[0] * e2[1] - e1[1] * e2[0],
    ];
    final flip = cross[0] * n[0] + cross[1] * n[1] + cross[2] * n[2] < 0;
    final v0 = pos.length ~/ 3;
    for (final p in [a, b, c, d]) {
      pos.addAll(p);
      nor.addAll(n);
      uv..add(materialId)..add(0);
      col..addAll(rgb)..add(alpha);
    }
    if (flip) {
      idx.addAll([v0, v0 + 2, v0 + 1, v0, v0 + 3, v0 + 2]);
    } else {
      idx.addAll([v0, v0 + 1, v0 + 2, v0, v0 + 2, v0 + 3]);
    }
  }

  VoxelMesh? build() => idx.isEmpty
      ? null
      : VoxelMesh(
          positions: Float32List.fromList(pos),
          normals: Float32List.fromList(nor),
          uvs: Float32List.fromList(uv),
          colors: Float32List.fromList(col),
          indices: Uint32List.fromList(idx),
        );
}

const _p = chunkSize + 2;
int _at(int x, int y, int z) => ((x + 1) * _p + (y + 1)) * _p + (z + 1);

/// Malla de un trozo a partir de su copia con borde (34³, ver
/// [VoxelWorld.padded]). [origin]: esquina del trozo en voxels.
///
/// Sólidos: mallado *greedy* (une caras vecinas del mismo material en un
/// solo rectángulo); cada cubito se distingue después en el shader.
/// Agua: superficie a la altura de su llenado.
({VoxelMesh? solid, VoxelMesh? water}) meshChunk(
  Uint8List materials,
  Uint8List water,
  (int, int, int) origin,
) {
  final solid = _Arrays();
  final mask = Int32List(chunkSize * chunkSize);
  const s = voxelSize;
  final ox = origin.$1, oy = origin.$2, oz = origin.$3;

  for (var d = 0; d < 3; d++) {
    final u = (d + 1) % 3, v = (d + 2) % 3;
    for (final dir in const [1, -1]) {
      final n = [0.0, 0.0, 0.0]..[d] = dir.toDouble();
      final q = [0, 0, 0]..[d] = dir;
      final p = [0, 0, 0];
      for (var i = 0; i < chunkSize; i++) {
        p[d] = i;
        var k = 0;
        for (var b = 0; b < chunkSize; b++) {
          p[v] = b;
          for (var a = 0; a < chunkSize; a++, k++) {
            p[u] = a;
            final m = materials[_at(p[0], p[1], p[2])];
            final o = materials[_at(p[0] + q[0], p[1] + q[1], p[2] + q[2])];
            mask[k] = (m != 0 && o == 0) ? m : 0;
          }
        }
        // Rectángulos.
        k = 0;
        for (var b = 0; b < chunkSize; b++) {
          for (var a = 0; a < chunkSize;) {
            final m = mask[k];
            if (m == 0) {
              a++;
              k++;
              continue;
            }
            var w = 1;
            while (a + w < chunkSize && mask[k + w] == m) {
              w++;
            }
            var h = 1;
            grow:
            while (b + h < chunkSize) {
              for (var t = 0; t < w; t++) {
                if (mask[k + t + h * chunkSize] != m) break grow;
              }
              h++;
            }
            for (var hh = 0; hh < h; hh++) {
              for (var t = 0; t < w; t++) {
                mask[k + t + hh * chunkSize] = 0;
              }
            }
            final plane = i + (dir > 0 ? 1 : 0);
            List<double> corner(int ca, int cb) {
              final c = [0.0, 0.0, 0.0];
              c[d] = plane.toDouble();
              c[u] = ca.toDouble();
              c[v] = cb.toDouble();
              return [(ox + c[0]) * s, (oy + c[1]) * s, (oz + c[2]) * s];
            }

            solid.quad(
              corner(a, b),
              corner(a + w, b),
              corner(a + w, b + h),
              corner(a, b + h),
              n,
              VoxelMaterial.palette[m],
              m.toDouble(),
              1,
            );
            a += w;
            k += w;
          }
        }
      }
    }
  }

  return (solid: solid.build(), water: _water(materials, water, origin));
}

VoxelMesh? _water(Uint8List materials, Uint8List water, (int, int, int) origin) {
  final out = _Arrays();
  const s = voxelSize;
  final ox = origin.$1, oy = origin.$2, oz = origin.$3;
  const rgb = [0.1, 0.32, 0.38];
  const up = [0.0, 1.0, 0.0];
  bool solidAt(int x, int y, int z) =>
      VoxelMaterial.solid(materials[_at(x, y, z)]);

  // Arriba: superficie libre (sin agua encima). Llenas e iguales se unen.
  final mask = Int32List(chunkSize * chunkSize);
  for (var y = 0; y < chunkSize; y++) {
    var any = false;
    for (var x = 0; x < chunkSize; x++) {
      for (var z = 0; z < chunkSize; z++) {
        final w = water[_at(x, y, z)];
        final k = x * chunkSize + z;
        if (w > 0 && !solidAt(x, y, z) && water[_at(x, y + 1, z)] == 0 &&
            !solidAt(x, y + 1, z)) {
          mask[k] = w;
          any = true;
        } else {
          mask[k] = 0;
        }
      }
    }
    if (!any) continue;
    for (var x = 0; x < chunkSize; x++) {
      for (var z = 0; z < chunkSize;) {
        final k = x * chunkSize + z;
        final w = mask[k];
        if (w == 0) {
          z++;
          continue;
        }
        var len = 1;
        while (z + len < chunkSize && mask[k + len] == w) {
          len++;
        }
        var wide = 1;
        grow:
        while (x + wide < chunkSize) {
          for (var t = 0; t < len; t++) {
            if (mask[k + t + wide * chunkSize] != w) break grow;
          }
          wide++;
        }
        for (var a = 0; a < wide; a++) {
          for (var t = 0; t < len; t++) {
            mask[k + t + a * chunkSize] = 0;
          }
        }
        final h = (oy + y + w / 255) * s;
        final x0 = (ox + x) * s, x1 = (ox + x + wide) * s;
        final z0 = (oz + z) * s, z1 = (oz + z + len) * s;
        out.quad([x0, h, z0], [x1, h, z0], [x1, h, z1], [x0, h, z1], up, rgb,
            0, w / 255);
        z += len;
      }
    }
  }

  // Lados: donde el agua es más alta que la celda vecina (cae o corre).
  const sides = [(1, 0), (-1, 0), (0, 1), (0, -1)];
  for (var x = 0; x < chunkSize; x++) {
    for (var y = 0; y < chunkSize; y++) {
      for (var z = 0; z < chunkSize; z++) {
        final w = water[_at(x, y, z)];
        if (w == 0 || solidAt(x, y, z)) continue;
        final full = water[_at(x, y + 1, z)] > 0;
        final top = full ? 1.0 : w / 255;
        for (final (dx, dz) in sides) {
          if (solidAt(x + dx, y, z + dz)) continue;
          final nw = water[_at(x + dx, y, z + dz)];
          final nFull = nw > 0 && water[_at(x + dx, y + 1, z + dz)] > 0;
          final bottom = nFull ? 1.0 : nw / 255;
          if (bottom >= top - 0.02) continue;
          final px = dx > 0 ? x + 1 : (dx < 0 ? x : null);
          final pz = dz > 0 ? z + 1 : (dz < 0 ? z : null);
          final y0 = (oy + y + bottom) * s, y1 = (oy + y + top) * s;
          final n = [dx.toDouble(), 0.0, dz.toDouble()];
          if (px != null) {
            final fx = (ox + px) * s;
            out.quad([fx, y0, (oz + z) * s], [fx, y0, (oz + z + 1) * s],
                [fx, y1, (oz + z + 1) * s], [fx, y1, (oz + z) * s], n, rgb, 0,
                top);
          } else {
            final fz = (oz + pz!) * s;
            out.quad([(ox + x) * s, y0, fz], [(ox + x + 1) * s, y0, fz],
                [(ox + x + 1) * s, y1, fz], [(ox + x) * s, y1, fz], n, rgb, 0,
                top);
          }
        }
      }
    }
  }
  return out.build();
}
