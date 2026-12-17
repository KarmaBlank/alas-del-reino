import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/obra_probe.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/build_support.dart';
import 'package:alas_del_reino/features/guide/data/practice_site.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/worlds/domain/world_list.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Los planos de `--prueba-obra` en el terreno de verdad
/// (`construccion_v3.md` §11): alrededor del punto de inicio de la
/// semilla del primer mundo (42, la del juego del dueño) y de la 7,
/// mirando a 8 rumbos, la obra de prueba delante y los de v3 a 13 u. Como
/// el martillo (`buildPlanAhead(search: true)`): en algún rumbo el asiento
/// no avisa nada y el apoyo del plano no deja piezas en el aire. (En la
/// 2024 el inicio es tan empinado que la obra de v2 no cabe en ningún
/// rumbo: la prueba lo dice en `prueba_obra.txt` y no arma.)
void main() {
  final plans = [
    (ObraProbe.blueprint, 0.0),
    (ObraProbe.pillarHouse, 13.0),
    (ObraProbe.balcony, 13.0),
    (ObraProbe.steepHouse, 13.0),
    (ObraProbe.holedWalls, 13.0),
  ];
  for (final seed in [WorldList.firstSeed, 7]) {
    test('semilla $seed: los planos de la prueba se arman en el terreno', () {
      final s = TerrainSampler(PlanetConfig(seed: seed));
      final start = PracticeSite.startOf(s);
      double surface(Vector3 d) => s.surfaceRadius(d.x, d.y, d.z);
      // Lo que hace `buildPlanAhead(search: true)`: el rumbo de la vista
      // y, si no se puede, los otros 7 de a 45°.
      String? tryPlan(Blueprint bp, Vector3 me, Vector3 look) {
        String? first;
        final meDir = me.normalized();
        final f0 = BaseFrame(meDir * surface(meDir), meDir);
        final side = meDir.cross(look)..normalize();
        for (var h = 0; h < 8; h++) {
          final ang = h * math.pi / 4;
          final ahead = look * math.cos(ang) + side * math.sin(ang);
          const cell = BaseRules.cell;
          final (w, d) = bp.sizeTurned(0);
          final (cx, cz) = PlanAnchor.center(
              w, d, 0, 0, ahead.dot(f0.east), ahead.dot(f0.north));
          final dir = f0.toWorld(cx, cz).normalized();
          final frame = BaseFrame(dir * surface(dir), dir);
          double groundAt(double x, double z) {
            final dd = frame.toWorld(x, z).normalized();
            return frame.toLocal(dd * surface(dd)).h;
          }

          final ox = -(w ~/ 2) * cell, oz = -(d ~/ 2) * cell;
          final seat = PlanSeat.seat(bp, 0, ox, oz, groundAt);
          if (seat.why != null) {
            first ??= seat.why;
            continue;
          }
          var id = 0;
          final recs = [
            for (final p in seat.pieces)
              PieceRecord(id: id++, base: 1, type: p.type, x: p.x, z: p.z,
                  h: p.h, yaw: p.yaw, author: '', born: 0),
          ];
          final sup =
              BuildSupport(recs, PlanSeat.seatGround(groundAt, seat.level));
          final loose = recs.where((r) => !sup.supported(r.id)).length;
          if (loose == 0) return null;
          first ??= '$loose sin apoyo';
        }
        return first;
      }

      final problems = <String>[];
      final here = BaseFrame(start, start.normalized());
      for (var k = 0; k < 8; k++) {
        final a = k * math.pi / 4;
        final look = here.east * math.cos(a) + here.north * math.sin(a);
        for (final (bp, away) in plans) {
          final me = here.toWorld(look.dot(here.east) * away,
              look.dot(here.north) * away);
          final why = tryPlan(bp, me, look);
          if (why != null) problems.add('${bp.id} mirando a ${k * 45}°: $why');
        }
      }
      expect(problems, isEmpty);
    });
  }
}
