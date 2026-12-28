import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/obra_fuse_worker.dart';
import 'package:alas_del_reino/features/building/data/obra_mesh.dart';
import 'package:alas_del_reino/features/building/data/piece_meshes.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/villages/data/folk_records.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `rendimiento.md` §10.8: la aldea lejana en una malla pinta lo mismo que
/// sus casas de a una.
void main() {
  Matrix4 frame(double lat, double lon) {
    final up = Vector3(math.cos(lat) * math.cos(lon), math.sin(lat),
        math.cos(lat) * math.sin(lon));
    final east = Vector3(0, 1, 0).cross(up)..normalize();
    final north = east.cross(up);
    final at = up * 12500;
    return Matrix4(east.x, east.y, east.z, 0, up.x, up.y, up.z, 0, north.x,
        north.y, north.z, 0, at.x, at.y, at.z, 1);
  }

  List<FusePart> house(int i) => [
        for (final (k, t) in [
          Pieces.pared, Pieces.paredPiedra, Pieces.techoTejas, Pieces.suelo, //
        ].indexed)
          FusePart(
              t,
              0,
              (Matrix4.identity()
                    ..setTranslationRaw(k * 1.0, k * 0.3 - 0.2, i * 0.5))
                  .storage,
              tint: 0.94 + i * 0.03),
      ];

  test('cada vértice cae donde lo pone su casa y lleva su altura', () {
    final frames = [for (var i = 0; i < 4; i++) frame(0.4 + i * 0.002, i * 0.003)];
    final far = [for (var i = 0; i < 4; i++) ObraMeshes.fuse(house(i)).far];
    final town = ObraMeshes.joinTown([
      for (var i = 0; i < 4; i++)
        (far: far[i], toTown: houseToTown(frames[0], frames[i])),
    ]);
    for (final stone in [true, false]) {
      final one = [for (final c in town) if (c.stone == stone) c.mesh].single;
      var v = 0, n = 0, wrong = 0;
      var off = 0.0, turned = 0.0;
      for (var i = 0; i < 4; i++) {
        for (final c in far[i].where((c) => c.stone == stone)) {
          final m = c.mesh;
          for (var k = 0; k < m.vertexCount; k++, v++) {
            Vector3 at(Matrix4 f, List<double> p, int j) =>
                f.transformed3(Vector3(p[j * 3], p[j * 3 + 1], p[j * 3 + 2]));
            off = math.max(off, at(frames[0], one.positions, v)
                .distanceTo(at(frames[i], m.positions, k)));
            Vector3 dir(Matrix4 f, List<double> p, int j) =>
                f.getRotation() * Vector3(p[j * 3], p[j * 3 + 1], p[j * 3 + 2]);
            turned = math.max(turned, dir(frames[0], one.normals, v)
                .distanceTo(dir(frames[i], m.normals, k)));
            if (one.uvs[v * 2] != math.max(0, m.positions[k * 3 + 1])) wrong++;
            for (var a = 0; a < 4; a++) {
              if (one.colors[v * 4 + a] != m.colors[k * 4 + a]) wrong++;
            }
          }
          n += m.indices.length;
        }
      }
      expect(off, lessThan(0.005));
      expect(turned, lessThan(1e-4));
      expect(wrong, 0);
      expect(one.vertexCount, v);
      expect(one.indices.length, n);
    }
  });

  test('ninguna pieza simple usa la UV (marca de hoja)', () {
    for (final p in Pieces.all) {
      final m = PieceMeshes.lod(p.id);
      expect([for (var k = 3; k < m.colors.length; k += 4) m.colors[k]]
          .any((a) => a > 0.8 && a < 0.97), isFalse, reason: p.id);
    }
  });

  test('el hilo guarda las casas y trae la aldea', () async {
    final w = ObraFuseWorker.instance;
    final frames = [frame(0.4, 0), frame(0.402, 0.003)];
    for (var i = 0; i < 2; i++) {
      await w.fuse(house(i), house: (9, i));
    }
    final town = await w.fuseTown(9, {
      for (var i = 0; i < 2; i++) i: houseToTown(frames[0], frames[i]),
    });
    expect(town.near, isEmpty);
    expect(town.far.length, 2);
    w.forgetTown(9);
    // Sin sus casas no hay aldea: avisa y el hilo sigue.
    await expectLater(w.fuseTown(9, {}), throwsStateError);
  });
}
