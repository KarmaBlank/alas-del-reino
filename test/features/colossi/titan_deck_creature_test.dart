import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/domain/colossus_collider.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_pathfinder.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_walker.dart';
import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0;

/// Criaturas paradas en el lomo de un titán que camina y dobla
/// (`colosales.md` §12.6.4; pedido del dueño, 2026-12-13: «las criaturas
/// y el ave, al subirse a un titán, tiemblan o resbalan mucho»). Como
/// `CreatureController._decksMoved`: cada paso del titán la criatura va
/// con el movimiento del lomo en su punto ([ColossusCollider.deckMotion]).
/// Antes recibía el paso del viajero (y solo si él iba encima).
void main() {
  final kinds = codexSpecies
      .where(
        (s) =>
            s.implemented &&
            s.plan != BodyPlan.bird &&
            !s.aquatic &&
            s.plan != BodyPlan.fish &&
            s.plan != BodyPlan.manta,
      )
      .take(3)
      .toList();

  /// Cuánto resbala (u, en el marco del lomo) en [seconds] s quieta a
  /// 0,6 del radio. [rule]: 'nueva' (su punto), 'vieja' (el paso del
  /// viajero, parado en el centro) o 'nada' (sin viajero encima).
  ({double slide, double turned, double jerk}) stand(
    SpeciesDef s,
    String rule, {
    double seconds = 120,
  }) {
    final kind = ColossusKind.tortuga;
    final from = Vector3(0, 1, 0);
    final a = 1500 / _r;
    final mid = Vector3(math.sin(a), math.cos(a), 0);
    // Dobla 70° en el medio: ahí se nota el giro del lomo.
    final end =
        (mid +
                (Vector3(math.cos(a), -math.sin(a), 0) * math.cos(1.22) +
                        Vector3(0, 0, 1) * math.sin(1.22)) *
                    (1500 / _r))
            .normalized();
    final w = ColossusWalker(
      ColossusRoute([from, mid, end], _r),
      (_) => _r,
      scale: kind.scale,
    );
    final col = ColossusCollider(kind);
    // Hasta cerca de la vuelta.
    while (w.center.normalized().angleTo(mid) * _r > 60) {
      w.update(1 / 30);
    }
    col.update(w);
    final sc = kind.scale;
    Vector3 deckAt(Vector3 p) {
      final pose = col.pose!;
      final l = pose.toLocal(p);
      final h = col.deckHeight(l.x, l.z) ?? 0;
      return pose.toWorld(Vector3(l.x, h, l.z));
    }

    final lx = kind.shellW * sc * 0.6 * 0.6, lz = kind.shellL * sc * 0.6 * 0.8;
    final start = deckAt(col.pose!.toWorld(Vector3(lx, 0, lz)));
    final g = CreatureGenome(s, 7);
    final body = CreatureBody(
      g,
      position: start,
      ground: LocalGround.fit(start, deckAt, up: col.pose!.up),
    )..footQuery = deckAt;
    body.groundSource = (p, reach) =>
        LocalGround.fit(p, deckAt, up: col.pose!.up, reach: reach);
    // El viajero, en el centro del lomo.
    var me = deckAt(col.pose!.toWorld(Vector3(0, 0, 0)));
    const dt = 1 / 30;
    final local = <Vector3>[];
    final heading0 = w.forward.clone();
    for (var i = 0; i < seconds / dt; i++) {
      final before = col.pose!;
      if (rule != 'quieto') {
        w.update(dt);
        col.update(w);
      }
      switch (rule) {
        case 'nueva':
          final m = col.deckMotion(body.center, before, above: g.size * 2 + 1);
          if (m != null) {
            body.carryEach((p) => col.deckMotion(p, before, above: 1e9) ?? m);
          }
        case 'vieja':
          final step = col.carry(me, before) - me;
          me += step;
          body.carry(step);
      }
      body.step(dt);
      if (body.speed < 0.2) body.settleFeet();
      if (i * dt > 2) local.add(col.pose!.toLocal(body.center));
    }
    final jerks = [
      for (var i = 2; i < local.length; i++)
        (local[i] - local[i - 1] * 2 + local[i - 2]).length,
    ];
    return (
      slide: local.last.distanceTo(local.first),
      turned: heading0.angleTo(w.forward) * 180 / math.pi,
      jerk: jerks.reduce(math.max),
    );
  }

  for (final s in kinds) {
    test('${s.name}: firme en el lomo mientras el titán dobla', () {
      final now = stand(s, 'nueva');
      final old = stand(s, 'vieja');
      final none = stand(s, 'nada');
      final still = stand(s, 'quieto');
      // ignore: avoid_print
      print(
        '${s.name}: giró ${now.turned.toStringAsFixed(0)}°; resbala '
        'nueva ${(now.slide * 1000).toStringAsFixed(1)} mm, '
        'vieja ${old.slide.toStringAsFixed(2)} u, '
        'sin viajero ${none.slide.toStringAsFixed(0)} u, '
        'titán quieto ${(still.slide * 1000).toStringAsFixed(1)} mm; '
        'temblor nueva ${(now.jerk * 1000).toStringAsFixed(2)} mm, '
        'vieja ${(old.jerk * 1000).toStringAsFixed(2)} mm',
      );
      expect(now.turned, greaterThan(20), reason: 'la prueba no dobla');
      // Lo que se mueve la criatura sobre el lomo, quieta: < 25 cm en
      // 118 s (~1 mm/s: se reacomoda en sus patas mientras el lomo se
      // mece; antes resbalaba ~125 u y, sin el viajero encima, se quedaba
      // atrás cientos de u).
      expect(now.slide, lessThan(0.25));
      expect(old.slide, greaterThan(now.slide * 10));
      expect(now.jerk, lessThan(0.01));
    });
  }
}
