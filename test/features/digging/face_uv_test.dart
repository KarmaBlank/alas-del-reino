import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La cuenta de antes, con vectores (`rendimiento.md` §10.13): la de ahora
/// tiene que dar exactamente lo mismo, bit a bit.
({int face, double u, double v}) _reference(Vector3 d) {
  final ax = d.x.abs(), ay = d.y.abs(), az = d.z.abs();
  final face = ax >= ay && ax >= az
      ? (d.x > 0 ? 0 : 1)
      : ay >= az
          ? (d.y > 0 ? 2 : 3)
          : (d.z > 0 ? 4 : 5);
  final f = cubeFaces[face];
  final dn = d.dot(f.n);
  var u = (d.dot(f.a) / dn).clamp(-1.0, 1.0);
  var v = (d.dot(f.b) / dn).clamp(-1.0, 1.0);
  const h = 1e-6;
  for (var k = 0; k < 4; k++) {
    final p = VoxelGrid.direction(face, u, v);
    final eu = p.dot(f.a) - d.dot(f.a), ev = p.dot(f.b) - d.dot(f.b);
    if (eu.abs() < 1e-12 && ev.abs() < 1e-12) break;
    final pu = VoxelGrid.direction(face, u + h, v);
    final pv = VoxelGrid.direction(face, u, v + h);
    final a11 = (pu.dot(f.a) - p.dot(f.a)) / h;
    final a21 = (pu.dot(f.b) - p.dot(f.b)) / h;
    final a12 = (pv.dot(f.a) - p.dot(f.a)) / h;
    final a22 = (pv.dot(f.b) - p.dot(f.b)) / h;
    final det = a11 * a22 - a12 * a21;
    if (det.abs() < 1e-15) break;
    u -= (eu * a22 - ev * a12) / det;
    v -= (ev * a11 - eu * a21) / det;
    u = u.clamp(-1.0, 1.0);
    v = v.clamp(-1.0, 1.0);
  }
  return (face: face, u: u, v: v);
}

void main() {
  test('faceUv sin vectores da exactamente lo mismo', () {
    final r = math.Random(4);
    for (var i = 0; i < 60000; i++) {
      final d = Vector3(
          r.nextDouble() - .5, r.nextDouble() - .5, r.nextDouble() - .5)
        ..normalize();
      expect(VoxelGrid.faceUv(d), _reference(d));
    }
  });
}
