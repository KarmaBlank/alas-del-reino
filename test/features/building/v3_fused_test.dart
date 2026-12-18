import 'dart:typed_data';

import 'package:alas_del_reino/features/building/data/obra_fuse_worker.dart';
import 'package:alas_del_reino/features/building/data/obra_mesh.dart';
import 'package:alas_del_reino/features/building/data/piece_meshes.dart';
import 'package:alas_del_reino/features/building/data/wall_hole_meshes.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/pillar_depth.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las obras unidas (`construccion_v3.md` §10): las piezas quietas de una
/// obra van en pocas mallas (piedra y lo demás, de cerca y de lejos).
void main() {
  Float32List at(double x, double h, double z, {double yaw = 0}) {
    final m = Matrix4.identity()
      ..setTranslationRaw(x, h, z)
      ..rotateY(-yaw);
    return Float32List.fromList(m.storage);
  }

  test('une por grupo, lleva cada pieza a su lugar y hornea el tinte', () {
    final wall = PieceMeshes.build(Pieces.pared);
    final stone = PieceMeshes.build(Pieces.paredPiedra);
    final depth = PillarDepth.maskFor(0.5);
    final post = WallHoleMeshes.build(Pieces.pilarPiedra, depth);
    final f = ObraMeshes.fuse([
      FusePart(Pieces.pared, 0, at(0, 0, 0), tint: 0.5),
      FusePart(Pieces.pared, 0, at(3, 0.735, 0)),
      FusePart(Pieces.paredPiedra, 0, at(0, 0, 2)),
      FusePart(Pieces.pilarPiedra, depth, at(1, 0, 1)),
    ]);
    // El pilar no lleva musgo (`PieceDef.stone`): va con lo demás.
    expect(f.plainNear!.vertexCount, 2 * wall.vertexCount + post.vertexCount);
    expect(f.plainNear!.triangleCount,
        2 * wall.triangleCount + post.triangleCount);
    expect(f.stoneNear!.vertexCount, stone.vertexCount);
    // Lejos: la simple, menos el pilar (su variante, que llega al suelo).
    expect(f.plainFar!.vertexCount,
        2 * PieceMeshes.lod(Pieces.pared).vertexCount + post.vertexCount);
    expect(f.stoneFar!.vertexCount,
        PieceMeshes.lod(Pieces.paredPiedra).vertexCount);
    // La segunda pared, corrida 3 u y un nivel arriba.
    final n = wall.vertexCount;
    final p = f.plainNear!.positions;
    expect(p[n * 3], closeTo(wall.positions[0] + 3, 1e-5));
    expect(p[n * 3 + 1], closeTo(wall.positions[1] + 0.735, 1e-5));
    // El tinte de la primera, en el color; el alfa (la marca) queda.
    expect(f.plainNear!.colors[0], closeTo(wall.colors[0] * 0.5, 1e-6));
    expect(f.plainNear!.colors[3], wall.colors[3]);
    // Los índices de la segunda corren detrás de los de la primera.
    expect(f.plainNear!.indices[wall.indices.length], wall.indices[0] + n);
  });

  test('sin piedra no hay malla de piedra', () {
    final f = ObraMeshes.fuse([FusePart(Pieces.suelo, 0, at(0, 0, 0))]);
    expect(f.stoneNear, isNull);
    expect(f.plainNear, isNotNull);
  });

  test('en trozos de a lo más chunkVertices, sin partir piezas', () {
    final wall = PieceMeshes.build(Pieces.paredLadrillo);
    final n = 3 * ObraMeshes.chunkVertices ~/ wall.vertexCount;
    final f = ObraMeshes.fuse([
      for (var k = 0; k < n; k++)
        FusePart(Pieces.paredLadrillo, 0, at(k * 0.7, 0, 0)),
    ]);
    expect(f.near.length, greaterThanOrEqualTo(3));
    var total = 0;
    for (final c in f.near) {
      expect(c.mesh.vertexCount, lessThanOrEqualTo(ObraMeshes.chunkVertices));
      expect(c.mesh.vertexCount % wall.vertexCount, 0);
      total += c.mesh.vertexCount;
    }
    expect(total, n * wall.vertexCount);
  });

  test('el empaque transferible devuelve lo mismo y su caja lo encierra',
      () {
    final f = ObraMeshes.fuse([
      FusePart(Pieces.pared, 0, at(0, 0, 0)),
      FusePart(Pieces.paredPiedra, 0, at(2, 0.735, 1)),
    ]);
    final p = PackedObra.of(f);
    expect(p.near.length, f.near.length);
    for (var k = 0; k < f.near.length; k++) {
      final m = f.near[k].mesh, c = p.near[k];
      expect(c.stone, f.near[k].stone);
      final a = c.open();
      expect(a.positions, m.positions);
      expect(a.normals, m.normals);
      expect(a.colors, m.colors);
      expect(a.uvs, m.uvs);
      expect(a.indices, m.indices);
      for (var i = 0; i < m.vertexCount; i++) {
        for (var j = 0; j < 3; j++) {
          final v = m.positions[i * 3 + j];
          expect(v, inInclusiveRange(c.bounds[j], c.bounds[3 + j]));
        }
      }
    }
  });

  test('el hilo fijo hornea varias obras seguidas', () async {
    final w = ObraFuseWorker.instance;
    final r = await Future.wait([
      for (var k = 0; k < 3; k++)
        w.fuse([FusePart(Pieces.pared, 0, at(k * 1.0, 0, 0))]),
    ]);
    final one = PieceMeshes.build(Pieces.pared).vertexCount;
    for (final o in r) {
      expect(o.near.single.vertexCount, one);
      expect(o.far, isNotEmpty);
    }
  });
}
