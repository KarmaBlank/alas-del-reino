import 'dart:math' as math;

import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:alas_del_reino/features/resources/domain/chop_aim.dart';
import 'package:alas_del_reino/features/resources/domain/chop_swing.dart';
import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/tool_blade.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El hacha que ves es la que pega (`recursos.md` §5.18): con el blanco
/// donde el aviso lo ofrece, el filo dibujado llega a la corteza.
void main() {
  final up = Vector3(0, 1, 0);
  // Los pies en el origen.
  const eyeY = 0.12, chestY = 0.12;
  Vector3 eye() => Vector3(0, eyeY + TravelerBody.eyeAboveCenter(), 0);
  Vector3 chest() => Vector3(0, chestY + TravelerBody.chestAboveCenter, 0);

  /// El punto del eje frente al filo en el último contacto.
  Vector3? touched;

  /// A cuánto de la corteza queda el filo al tocar (u); null si no toca.
  double? strike(Vector3 a, Vector3 b, double radius, Vector3 aim,
      {double fov = 100, double turn = 0, bool down = false}) {
    final bark = ChopAim.bark(a, b, radius, aim, eye());
    final s = ChopAim.step(eye(), bark, up);
    if (s == null) return null;
    final flat = Vector3(bark.x, 0, bark.z)..normalize();
    final e = eye() + flat * s;
    Matrix3 frame(Vector3 look) {
      final f = look.normalized();
      final u = (up - f * up.dot(f))..normalize();
      return Matrix3.columns(u.cross(f)..normalize(), u, f);
    }

    var look = aim - eye();
    final cam = frame(look);
    final k = HandView.viewStretch(fov * math.pi / 180);
    final v = bark - e;
    final at = cam.transposed().transformed(v);
    final p = ChopPose();
    ChopSwing.pose(ChopSwing.impactAt, false, p);
    final (n0, n1) = HandView.axeEdge(p, overhead: down);
    final mid = (n0 + n1)..scale(0.5);
    final shift = Vector3(at.x / k - mid.x, at.y / k - mid.y, at.z - mid.z);
    look = Matrix4.rotationY(turn).transformed3(look);
    final seen = frame(look);
    for (var i = 0; i <= 240; i++) {
      final t = ChopSwing.cutFrom +
          (ChopSwing.cutTo - ChopSwing.cutFrom) * i / 240;
      ChopSwing.pose(t, false, p);
      final (c, d) =
          HandView.axeEdge(p, shift: shift, stretch: k, overhead: down);
      final (x, y, _) = ChopBlade.closestSegments(
          seen.transformed(c) + e, seen.transformed(d) + e, a, b);
      final gap = x.distanceTo(y) - radius;
      if (gap <= 0.02) {
        touched = y;
        return gap;
      }
    }
    return null;
  }

  test('árbol en pie: donde el aviso lo ofrece, el filo llega', () {
    for (final r in [0.05, 0.1, 0.22]) {
      for (var side = 0.2; side <= ChopTuning.treeReach; side += 0.1) {
        for (final h in [0.05, 0.2, 0.35, 0.5]) {
          for (final fov in [65.0, 100.0]) {
            final z = side + r;
            final gap = strike(Vector3(0, 0, z), Vector3(0, 3, z), r,
                Vector3(0, h, z),
                fov: fov);
            expect(gap, isNotNull, reason: 'r $r a $side alto $h fov $fov');
            expect(gap!.abs(), lessThanOrEqualTo(0.02));
          }
        }
      }
    }
  });

  test('tronco caído y tocón: donde el aviso los ofrece, el filo llega', () {
    for (final r in [0.05, 0.12, 0.2]) {
      for (var z = 0.25 + r; z < 0.9; z += 0.05) {
        for (final turn in [0.0, 0.8, math.pi / 2]) {
          final c = Vector3(0, r, z);
          // De corrido, el extremo no pasa por encima del viajero.
          final half = Vector3(math.cos(turn), 0, math.sin(turn)) *
              (turn == 0 ? 0.6 : 0.15);
          if (chest().distanceTo(c) - r > TravelerBody.reach) continue;
          expect(strike(c - half, c + half, r, c, down: true), isNotNull,
              reason: 'tronco r $r a $z giro $turn');
          // Atravesado: donde apuntas, no en la otra punta.
          if (turn == 0) expect(touched!.x.abs(), lessThan(0.12));
        }
        final top = Vector3(0, 0.2, z);
        if (chest().distanceTo(top) - r > TravelerBody.reach) continue;
        expect(strike(Vector3(0, 0, z), top, r, Vector3(0, 0.1, z)), isNotNull,
            reason: 'tocón r $r a $z');
      }
    }
  });

  test('lejos no llega, y girando de golpe pasa de largo', () {
    final far = Vector3(0, 0, 1.6);
    expect(strike(far, far + up * 3.0, 0.1, far + up * 0.3), isNull);
    final near = Vector3(0, 0, 0.6);
    expect(strike(near, near + up * 3.0, 0.1, near + up * 0.3), isNotNull);
    expect(strike(near, near + up * 3.0, 0.1, near + up * 0.3, turn: 1.4),
        isNull);
  });

  test('al tocar, el filo queda clavado y después rebota', () {
    final p = ChopPose();
    const at = 0.31;
    final sweep = ChopSwing.sweepAt(at);
    for (final t in [at, at + 0.02, at + ChopSwing.stuck]) {
      ChopSwing.pose(t, true, p, hitAt: at);
      expect(p.sweep, closeTo(sweep, 1e-9));
    }
    ChopSwing.pose(at + 0.15, true, p, hitAt: at);
    expect((p.sweep - sweep).abs(), greaterThan(0.01));
  });
}
