import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/creatures/domain/follow_post.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_pickup.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §7.2.1: «que se acerque, pero no tan cerca».
void main() {
  final up = Vector3(0, 1, 0);
  final me = Vector3(0, 100, 0);
  final still = Vector3.zero();

  Vector3? goal(Vector3 center, {Vector3? velocity, double? gap}) =>
      FollowPost.goal(
        me: me,
        up: up,
        velocity: velocity ?? still,
        center: center,
        gap: gap ?? (center - me).length - 0.5,
        dist: FollowPost.distance(1, 1),
      );

  test('su puesto deja el borde de su cuerpo a ≥ 0,8 u (~2,7 m)', () {
    for (final size in [0.4, 1.0, 2.0, 3.0]) {
      for (final half in [0.3, 1.0, 2.5]) {
        final d = FollowPost.distance(size, half);
        expect(d - half, greaterThanOrEqualTo(FollowPost.minGap - 1e-9));
      }
    }
  });

  test('quieto: no te rodea aunque gires (se queda donde está)', () {
    // Delante de ti a 3 u: antes daba la vuelta para quedar detrás.
    expect(goal(me + Vector3(3, 0, 0)), isNull);
    expect(goal(me + Vector3(0, 0, -3)), isNull);
  });

  test('quieto y lejos: viene derecho y para en su lado, no a tu lado', () {
    final from = me + Vector3(20, 0, 5);
    final g = goal(from)!;
    final dist = FollowPost.distance(1, 1);
    expect(g.distanceTo(me), closeTo(dist, 1e-5));
    // En la misma dirección desde ti que donde estaba.
    final a = (g - me)..normalize();
    final b = (from - me)..normalize();
    expect(a.dot(b), closeTo(1, 1e-5));
  });

  test('quieto y tú te le acercas (a montarla): no se aparta', () {
    expect(goal(me + Vector3(1, 0, 0), gap: 0.2), isNull);
  });

  test('caminando: detrás de hacia donde vas, del costado en que está', () {
    final v = Vector3(0, 0, 3); // hacia +z
    final dist = FollowPost.distance(1, 1);
    for (final sx in [-1.0, 1.0]) {
      final g = goal(me + Vector3(sx * 4, 0, 0), velocity: v)!;
      final rel = g - me;
      expect(rel.z, closeTo(-dist, 1e-5), reason: 'detrás');
      expect(rel.x.sign, sx, reason: 'no cruza por delante');
      expect(rel.length, greaterThan(dist));
    }
  });

  test('el borde más cercano del cuerpo, en planta (lomo alto)', () {
    final pos = <double>[0, 102, 3, 0, 102, 2, 0, 102, 1];
    final (i, gap) = MountPickup.nearestLink(
      Float64List.fromList(pos),
      Float64List.fromList([0.4, 0.5, 0.3]),
      me,
    );
    expect(i, 2);
    expect(gap, closeTo(0.7, 1e-6));
    expect(gap, lessThan(math.sqrt(1 + 4) - 0.3));
  });
}
