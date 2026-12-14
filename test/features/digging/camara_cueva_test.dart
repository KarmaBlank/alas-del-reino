import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/digging/presentation/dig_controller.dart';
import 'package:alas_del_reino/features/flight/domain/camera_clearance.dart';
import 'package:alas_del_reino/features/flight/presentation/follow_camera.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La cámara de 3.ª persona en las cuevas (`cuevas_v2.md` §7; pedido del
/// dueño: «la cámara no tiene que traspasar paredes; en un túnel podías ver
/// a través del techo»). Con la densidad completa de la física, el brazo
/// jinete → cámara se acorta antes de la roca y nunca la cruza.
void main() {
  const config = PlanetConfig(seed: 42);
  final base = DigBase.of(config);
  final sea = config.radius;
  final field = CaveField(42, sea);
  double ground(Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    return base.radiusAt(f.face, f.u, f.v);
  }

  double density(Vector3 p) {
    final g = ground(p.normalized());
    return DigOps.densityWith(g, p.x, p.y, p.z, const [], caves: field);
  }

  // Lo mismo que [DigController.cameraSolidAt].
  bool solid(Vector3 p) => density(p) > -DigController.cameraClearance;

  // Puntos de aire de cueva: angostos (túneles de ~3 u) y de techo bajo.
  final rnd = math.Random(7);
  final narrow = <Vector3>[], low = <Vector3>[];
  for (var n = 0; n < 40000 && (narrow.length < 40 || low.length < 40); n++) {
    final d = Vector3(rnd.nextDouble() - 0.5, rnd.nextDouble() - 0.5,
            rnd.nextDouble() - 0.5)
        .normalized();
    final g = ground(d);
    if (g < sea + 5) continue;
    final p = d * (g - 20 - 30 * rnd.nextDouble());
    if (density(p) > -0.6) continue;
    final up = p.normalized();
    double free(Vector3 dir) {
      var t = 0.0;
      while (t < 12 && density(p + dir * t) < 0) {
        t += 0.1;
      }
      return t;
    }

    final (e1, e2) = _axes(up);
    final ceiling = free(up);
    final across = free(e1) + free(-e1);
    final across2 = free(e2) + free(-e2);
    if (math.min(across, across2) <= 3.2 && ceiling < 4) {
      narrow.add(p);
    } else if (ceiling < 2.2) {
      low.add(p);
    }
  }

  void check(List<Vector3> pivots) {
    var pulled = 0;
    for (final pivot in pivots) {
      final up = pivot.normalized();
      final (e1, e2) = _axes(up);
      for (var k = 0; k < 8; k++) {
        final a = k * math.pi / 4;
        final back = e1 * math.cos(a) + e2 * math.sin(a);
        // Detrás y un poco arriba, y mirando hacia arriba (la cámara baja).
        for (final rise in [0.6, 1.8, -1.0]) {
          final eye = pivot + back * 4.5 + up * rise;
          final f = CameraClearance.reachFine(pivot, eye, solid,
              maxStep: FollowCamera.buriedStep);
          if (f < 1) pulled++;
          final shown = pivot + (eye - pivot) * f;
          final arm = shown - pivot;
          final len = arm.length;
          for (var t = 0.0; t <= len; t += 0.05) {
            final q = pivot + arm * (len == 0 ? 0 : t / len);
            expect(density(q), lessThanOrEqualTo(0),
                reason: 'el brazo cruza roca a ${t.toStringAsFixed(2)} u');
          }
          expect(density(shown), lessThan(0));
        }
      }
    }
    // Las paredes de verdad la frenan.
    expect(pulled, greaterThan(pivots.length * 4));
  }

  test('en un túnel angosto (~3 u) el brazo nunca cruza la roca', () {
    expect(narrow.length, greaterThan(10));
    check(narrow);
  });

  test('en una caverna de techo bajo el brazo nunca cruza la roca', () {
    expect(low.length, greaterThan(10));
    check(low);
  });

  test('el ojo queda a ~0,35 u de la roca (el plano cercano no la corta)',
      () {
    for (final pivot in [...narrow, ...low]) {
      final up = pivot.normalized();
      final eye = pivot + up * 6;
      final f = CameraClearance.reachFine(pivot, eye, solid,
          maxStep: FollowCamera.buriedStep);
      final shown = pivot + (eye - pivot) * f;
      // Al menos lo libre de la cámara, salvo que el viajero mismo esté
      // más pegado al techo (entonces el ojo no pasa del pivote).
      if (f > 0) expect(density(shown), lessThan(-0.15));
    }
  });
}

(Vector3, Vector3) _axes(Vector3 up) {
  final ref = up.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 1, 0);
  final e1 = up.cross(ref)..normalize();
  final e2 = up.cross(e1)..normalize();
  return (e1, e2);
}
