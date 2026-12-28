import 'dart:math' as math;
import 'dart:typed_data';

import '../../scenery/data/mesh_arrays.dart';
import '../domain/pieces.dart';
import '../domain/pillar_depth.dart';
import '../domain/wall_joints.dart';
import 'piece_meshes.dart';
import 'wall_hole_meshes.dart';

/// Una pieza que entra en la malla unida de su obra
/// (`construccion_v3.md` §10): su tipo, su máscara (huecos o lo que baja
/// un pilar), su matriz en el marco de la obra (16 números por columnas) y
/// el tinte que se hornea en el color.
class FusePart {
  FusePart(this.type, this.mask, this.matrix,
      {this.tint = 1, this.joints = 0, this.covered = false});

  final String type;
  final int mask;

  /// Las uniones con paredes apiladas (`WallJoints`, §2.4 de v3): otra
  /// malla, sin la viga o la solera que se juntan.
  final int joints;
  final Float32List matrix;
  final double tint;

  /// Con musgo (`PieceDef.stone`): va en la malla de piedra, que lleva el
  /// musgo de instancia.
  bool get stone => !covered && (Pieces.of(type)?.stone ?? false);

  /// Bajo techo: sin musgo (el piso de una casa salía verde).
  final bool covered;
}

/// Un trozo de malla unida: piedra (lleva el musgo de instancia) o no.
typedef FusedChunk = ({MeshArrays mesh, bool stone});

/// Las mallas unidas de una obra: de cerca (completas, con sombra) y de
/// lejos (las simples), partidas en piedra (con musgo) y lo demás, y en
/// trozos de a lo más [ObraMeshes.chunkVertices] vértices: cada trozo se
/// sube a la placa en su propio cuadro (corrida 16: subir 190 piezas de
/// una vez daba un cuadro de 160 ms).
class FusedObra {
  FusedObra(this.near, this.far);

  final List<FusedChunk> near, far;

  MeshArrays? _first(List<FusedChunk> l, bool stone) {
    for (final c in l) {
      if (c.stone == stone) return c.mesh;
    }
    return null;
  }

  /// El primer trozo de cada grupo (para las pruebas).
  MeshArrays? get stoneNear => _first(near, true);
  MeshArrays? get plainNear => _first(near, false);
  MeshArrays? get stoneFar => _first(far, true);
  MeshArrays? get plainFar => _first(far, false);

  int get triangles => near.fold(0, (n, c) => n + c.mesh.triangleCount);
}

/// Une las piezas de una obra en pocas mallas (`construccion_v3.md` §10):
/// antes cada tipo de pieza era un dibujo por pase en todo el mundo y cada
/// profundidad de pilar otro; con el kit y muchas obras eso bajaba de 60
/// FPS (corrida 15). Dart puro: corre en un isolate.
abstract final class ObraMeshes {
  /// Vértices por trozo, como mucho (una pieza no se parte).
  static const chunkVertices = 24000;

  static FusedObra fuse(List<FusePart> parts) {
    final cache = <(String, int, bool, int), MeshArrays>{};
    MeshArrays meshOf(FusePart p, {required bool near}) {
      final variant = PieceMasks.variant(p.type, p.mask);
      final joints = WallJoints.trimmed.contains(p.type) ? p.joints : 0;
      final own = variant || joints != 0;
      final key = (p.type, variant ? p.mask : 0, near || own, joints);
      return cache[key] ??= own
          ? WallHoleMeshes.build(p.type, variant ? p.mask : 0,
              joints: joints)
          : near
              ? PieceMeshes.build(p.type)
              : PieceMeshes.lod(p.type);
    }

    List<FusedChunk> group(bool near) {
      final out = <FusedChunk>[];
      for (final stone in [true, false]) {
        var chunk = <(FusePart, MeshArrays)>[];
        var n = 0;
        for (final p in parts) {
          if (p.stone != stone) continue;
          final m = meshOf(p, near: near);
          if (n > 0 && n + m.vertexCount > chunkVertices) {
            out.add((mesh: join(chunk), stone: stone));
            chunk = [];
            n = 0;
          }
          chunk.add((p, m));
          n += m.vertexCount;
        }
        if (chunk.isNotEmpty) out.add((mesh: join(chunk), stone: stone));
      }
      return out;
    }

    return FusedObra(group(true), group(false));
  }

  /// Una aldea lejana en pocas mallas (`rendimiento.md` §10.8): los trozos
  /// de lejos de cada casa, llevados por su matriz [toTown] (casa → aldea,
  /// 16 números por columnas). La UV de lejos no se usa en las casas: su x
  /// guarda la altura sobre el pie de la casa, que el shader oscurece.
  static List<FusedChunk> joinTown(
      List<({List<FusedChunk> far, Float32List toTown})> houses) {
    final out = <FusedChunk>[];
    for (final stone in [true, false]) {
      var chunk = <(FusePart, MeshArrays)>[];
      var n = 0;
      void close() {
        if (chunk.isEmpty) return;
        final mesh = join(chunk);
        var v = 0;
        for (final (_, m) in chunk) {
          for (var k = 0; k < m.vertexCount; k++, v++) {
            mesh.uvs[v * 2] = math.max(0.0, m.positions[k * 3 + 1]);
          }
        }
        out.add((mesh: mesh, stone: stone));
        chunk = [];
        n = 0;
      }

      for (final h in houses) {
        for (final c in h.far) {
          if (c.stone != stone) continue;
          if (n + c.mesh.vertexCount > chunkVertices) close();
          chunk.add((FusePart('', 0, h.toTown), c.mesh));
          n += c.mesh.vertexCount;
        }
      }
      close();
    }
    return out;
  }

  /// Junta las mallas [parts], cada una llevada por la matriz de su
  /// pieza y con su tinte horneado en el color.
  static MeshArrays join(List<(FusePart, MeshArrays)> parts) {
    var nv = 0, ni = 0;
    for (final (_, m) in parts) {
      nv += m.vertexCount;
      ni += m.indices.length;
    }
    final pos = Float32List(nv * 3), nor = Float32List(nv * 3);
    final col = Float32List(nv * 4), uv = Float32List(nv * 2);
    final idx = Uint32List(ni);
    var v = 0, i = 0;
    for (final (p, m) in parts) {
      final a = p.matrix;
      final count = m.vertexCount;
      for (var k = 0; k < count; k++) {
        final x = m.positions[k * 3],
            y = m.positions[k * 3 + 1],
            z = m.positions[k * 3 + 2];
        final o = (v + k) * 3;
        pos[o] = a[0] * x + a[4] * y + a[8] * z + a[12];
        pos[o + 1] = a[1] * x + a[5] * y + a[9] * z + a[13];
        pos[o + 2] = a[2] * x + a[6] * y + a[10] * z + a[14];
        final nx = m.normals[k * 3],
            ny = m.normals[k * 3 + 1],
            nz = m.normals[k * 3 + 2];
        final tx = a[0] * nx + a[4] * ny + a[8] * nz,
            ty = a[1] * nx + a[5] * ny + a[9] * nz,
            tz = a[2] * nx + a[6] * ny + a[10] * nz;
        final len = math.sqrt(tx * tx + ty * ty + tz * tz);
        final inv = len > 1e-9 ? 1 / len : 0.0;
        nor[o] = tx * inv;
        nor[o + 1] = ty * inv;
        nor[o + 2] = tz * inv;
        final c = (v + k) * 4;
        col[c] = m.colors[k * 4] * p.tint;
        col[c + 1] = m.colors[k * 4 + 1] * p.tint;
        col[c + 2] = m.colors[k * 4 + 2] * p.tint;
        col[c + 3] = m.colors[k * 4 + 3];
        uv[(v + k) * 2] = m.uvs[k * 2];
        uv[(v + k) * 2 + 1] = m.uvs[k * 2 + 1];
      }
      for (var k = 0; k < m.indices.length; k++) {
        idx[i + k] = m.indices[k] + v;
      }
      v += count;
      i += m.indices.length;
    }
    return MeshArrays(pos, nor, col, uv, idx);
  }
}
