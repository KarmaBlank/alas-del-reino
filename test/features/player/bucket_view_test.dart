import 'dart:math' as math;

import 'package:alas_del_reino/features/player/domain/hang_pose.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:alas_del_reino/features/resources/data/resource_meshes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.28: el balde en la vista, colgado del asa, medido en
/// la pantalla (1456 × 819, campo vertical de 50°).
void main() {
  const w = 1456.0, h = 819.0;
  final f = (h / 2) / math.tan(25 * math.pi / 180);
  Vector2 screen(Vector3 p) =>
      Vector2(w / 2 + f * p.x / p.z, h / 2 - f * p.y / p.z);

  /// El punto [p] de la malla del balde en los ejes de la cámara.
  Vector3 inView(({Vector3 at, Quaternion arm, Quaternion item}) c, Vector3 p) {
    final s = HandView.viewItemScale;
    final local = Vector3(p.x * s.x, p.y * s.y, p.z * s.z)
      ..scale(TravelerBody.scale);
    final inArm = c.item.asRotationMatrix().transformed(local)
      ..scale(HandView.handScale);
    return c.at + c.arm.asRotationMatrix().transformed(inArm);
  }

  // Arriba del mundo en la cámara mirando [pitch] rad hacia abajo.
  Vector3 upAt(double pitch) => Vector3(0, math.cos(pitch), -math.sin(pitch));

  const rim = ResourceMeshes.bucketRim;
  final points = [
    Vector3.zero(), // el puño, en el asa
    Vector3(0, -rim, 0), // la boca
    Vector3(0, -0.065, 0), // el fondo
    Vector3(0.02, -0.065, 0),
    Vector3(-0.02, -0.065, 0),
  ];

  test('mirando al frente: el balde entero a la vista, abajo a la derecha',
      () {
    final c = HandView.carryPlace(upAt(0), 0);
    for (final p in points) {
      final s = screen(inView(c, p));
      expect(s.x, inInclusiveRange(w * 0.55, w), reason: '$p → $s');
      expect(s.y, inInclusiveRange(h * 0.45, h), reason: '$p → $s');
    }
  });

  test('la boca arriba en el mundo mire adonde mire', () {
    for (final pitch in [0.0, 0.6, 1.1, -0.6]) {
      final up = upAt(pitch);
      final c = HandView.carryPlace(up, 0);
      final mouth = c.arm.asRotationMatrix().transformed(
          c.item.asRotationMatrix().transformed(Vector3(0, 1, 0)));
      expect(mouth.dot(up), greaterThan(0.999), reason: 'pitch $pitch');
    }
  });

  test('al echar, la boca va al frente de la cámara', () {
    final up = upAt(0);
    final c = HandView.carryPlace(up, HangPose.pourAngle);
    final mouth = c.arm.asRotationMatrix().transformed(
        c.item.asRotationMatrix().transformed(Vector3(0, 1, 0)));
    expect(mouth.z, greaterThan(0.9));
  });

  test('mirando al suelo (63°) el fondo queda delante, no detrás del ojo',
      () {
    final c = HandView.carryPlace(upAt(1.1), 0);
    for (final p in points) {
      expect(inView(c, p).z, greaterThan(0.1), reason: '$p');
    }
  });
}
