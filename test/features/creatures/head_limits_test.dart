import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

double _angle(Vector3 a, Vector3 b) =>
    math.acos(a.normalized().dot(b.normalized()).clamp(-1.0, 1.0));

Vector3 _flat(Vector3 v) => Vector3(v.x, 0, v.z);

/// Giros con tope por articulación (`criaturas.md` §19.3): 40 s de giros
/// bruscos y una mirada que da vueltas por detrás, en seco las de patas y
/// en agua honda las nadadoras.
void main() {
  final all = [
    for (final s in codexSpecies)
      if (s.implemented && s.plan != BodyPlan.bird) s,
  ];
  var worstLegged = 0.0;

  test('la cabeza no pasa el tope contra el cuello ni la cadera', () {
    for (final s in all) {
      final g = CreatureGenome(s, 3);
      final legged = s.legCount > 0;
      final ground = LocalGround(
        waterHeight: s.aquatic && !legged ? 4 * g.size + 1 : 0,
      );
      final b = CreatureBody(g, position: Vector3.zero(), ground: ground);
      final head = b.joints.indexWhere((j) => j.kind == JointKind.head);
      final n = b.spine.count;
      final rnd = math.Random(7);
      var yaw = 0.0, worstNeck = 0.0, worstHips = 0.0, worstLink = 0.0;
      for (var i = 0; i < 60 * 40; i++) {
        if (i % 30 == 0) yaw += (rnd.nextDouble() * 2 - 1) * math.pi;
        final speed = (i ~/ 240).isEven ? 3.0 * g.size : 0.6;
        b.desiredVelocity.setValues(
          math.sin(yaw) * speed,
          0,
          math.cos(yaw) * speed,
        );
        b.lookTarget =
            b.headPosition +
            Vector3(math.sin(yaw + 2.5), 0.3, math.cos(yaw + 2.5)) * 5;
        b.step(1 / 60);
        final p = b.spine.pos;
        Vector3 pt(int k) => Vector3(p[k * 3], p[k * 3 + 1], p[k * 3 + 2]);
        final o = head * 12;
        final look = Vector3(
          b.frames[o + 9],
          b.frames[o + 10],
          b.frames[o + 11],
        );
        final neckHead = Vector3(b.frames[o], b.frames[o + 1], b.frames[o + 2]);
        worstNeck = math.max(worstNeck, _angle(look, neckHead - pt(1)));
        if (legged && n >= 3) {
          final hips = _flat(pt(n - 2) - pt(n - 1)), f = _flat(look);
          if (hips.length2 > 1e-8 && f.length2 > 1e-8) {
            worstHips = math.max(worstHips, _angle(f, hips));
          }
        }
        for (var k = 1; k + 1 < n; k++) {
          final u = pt(k) - pt(k + 1), v = pt(k - 1) - pt(k);
          final fu = _flat(u), fv = _flat(v);
          // Solo el doblez de lado: un tramo casi vertical (el cuello
          // gacha para pastar) no cuenta como giro.
          if (fu.length2 < 0.25 * u.length2 || fv.length2 < 0.25 * v.length2) {
            continue;
          }
          worstLink = math.max(
            worstLink,
            math.min(_angle(fu, fv), _angle(u, v)),
          );
        }
      }
      final neckMax = b.headToNeck;
      expect(
        worstNeck,
        lessThanOrEqualTo(neckMax + 5 * math.pi / 180),
        reason:
            '${s.name}: cabeza/cuello ${(worstNeck * 180 / math.pi).round()}°',
      );
      if (legged) {
        worstLegged = math.max(worstLegged, worstHips);
        expect(
          worstHips,
          lessThanOrEqualTo(CreatureBody.headToHips + 2 * math.pi / 180),
          reason:
              '${s.name}: cabeza/cadera ${(worstHips * 180 / math.pi).round()}°',
        );
      }
      final link = b.spine.maxBend;
      expect(
        worstLink,
        lessThanOrEqualTo(link * 1.2 + 2 * math.pi / 180),
        reason:
            '${s.name}: eslabón ${(worstLink * 180 / math.pi).round()}° '
            '(tope ${(link * 180 / math.pi).round()}°)',
      );
    }
    // ignore: avoid_print
    print(
      'Giro máximo de la cabeza contra la cadera (con patas): '
      '${(worstLegged * 180 / math.pi).toStringAsFixed(1)}°',
    );
  });

  test('con muchos eslabones dobla menos cada uno', () {
    expect(
      CreatureBody.linkBend(9, CreatureBody.legBodyBend, 0.45),
      lessThan(CreatureBody.linkBend(6, CreatureBody.legBodyBend, 0.45)),
    );
    expect(CreatureBody.linkBend(4, math.pi, 0.45), 0.45);
  });
}
