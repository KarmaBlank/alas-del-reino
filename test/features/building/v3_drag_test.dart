import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_drag.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/build_support.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/pillar_depth.dart';
import 'package:flutter_test/flutter_test.dart';

const c = BuildGrid.cell, l = BuildGrid.level;

Placement at(String type, double x, double z, int level, [double yaw = 0]) {
  final d = Pieces.of(type)!;
  return (
    x: x,
    z: z,
    h: level * l,
    yaw: yaw,
    level: level,
    slot: BuildGrid.slotOf(d, x, z, yaw, level),
    free: false,
  );
}

(double, double, double) towards(
    (double, double, double) from, (double, double, double) to) {
  final x = to.$1 - from.$1, y = to.$2 - from.$2, z = to.$3 - from.$3;
  final n = math.sqrt(x * x + y * y + z * z);
  return (x / n, y / n, z / n);
}

/// Arrastra de [a] a [b] y da los lugares por los que pasa.
List<Placement> drag(String type, Placement p, (double, double, double) eye,
    (double, double, double) a, (double, double, double) b) {
  final d = BuildDrag.start(Pieces.of(type)!, p, eye, towards(eye, a))!;
  final out = <Placement>[];
  for (var k = 0; k < 100; k++) {
    final n = d.next(eye, towards(eye, b));
    if (n == null) break;
    out.add(n);
    d.advance(n);
  }
  return out;
}

PieceRecord rec(int id, String type, Placement p, {int mask = 0}) =>
    PieceRecord(id: id, base: 1, type: type, x: p.x, z: p.z, h: p.h,
        yaw: p.yaw, author: '', born: 0, mask: mask);

void main() {
  test('un poste arrastrado hacia abajo baja en línea, tramo a tramo', () {
    const eye = (-2.0, 1.5, 0.3);
    final out = drag(Pieces.piloteTronco, at(Pieces.piloteTronco, 0, 0, 0),
        eye, (0, 0.3, 0), (0, 0.3 - 5 * l, 0));
    expect([for (final p in out) p.level], [-1, -2, -3, -4, -5]);
    expect(out.every((p) => p.x == 0 && p.z == 0), isTrue);
    expect({for (final p in out) p.slot}.length, 5);
  });

  test('bajando se corta en el tramo que ya toca el suelo', () {
    const eye = (-2.0, 1.5, 0.3);
    const type = Pieces.piloteTronco, ground = -2 * l - 0.6;
    final d = BuildDrag.start(
        Pieces.of(type)!, at(type, 0, 0, 0), eye, towards(eye, (0, 0.3, 0)))!;
    final feet = <double>[];
    while (true) {
      final n = d.next(eye, towards(eye, (0, 0.3 - 9 * l, 0)));
      if (n == null || d.buried(n, ground)) break;
      feet.add(n.h);
      d.advance(n);
    }
    expect(feet.length, 2);
    // El último se ajusta lo que le falta: no hace falta otro adentro.
    expect(PillarDepth.depthOf(PillarDepth.maskAt(type, feet.last - ground)),
        closeTo(0.6, 0.02));
  });

  test('un clic corto no pone de más', () {
    const eye = (-2.0, 1.5, 0.3);
    for (final t in [Pieces.piloteTronco, Pieces.suelo]) {
      final p = t == Pieces.suelo ? at(t, c / 2, c / 2, 0) : at(t, 0, 0, 0);
      expect(drag(t, p, eye, (0.1, 0, 0.1), (0.1, 0.05, 0.12)), isEmpty,
          reason: t);
    }
  });

  test('un piso sigue en su nivel y una pared en su plano', () {
    const eye = (0.35, 1.6, -2.0);
    final floor = drag(Pieces.suelo, at(Pieces.suelo, c / 2, c / 2, 0), eye,
        (c / 2, 0, c / 2), (c / 2 + 2 * c, 0, c / 2 + c));
    expect(floor.length, 3);
    expect(floor.every((p) => p.level == 0), isTrue);
    expect(floor.last.x, closeTo(c / 2 + 2 * c, 1e-9));
    expect(floor.last.z, closeTo(c / 2 + c, 1e-9));

    final wall = Pieces.all
        .firstWhere((d) =>
            d.category == PieceCategory.walls &&
            d.snap == Snap.edge &&
            (d.modelHeight / BaseRules.modelLevel - 1).abs() < 0.05)
        .id;
    for (final yaw in [0.0, math.pi]) {
      final w = drag(wall, at(wall, c / 2, 0, 0, yaw), eye, (c / 2, 0.3, 0),
          (c / 2 + 3 * c, 0.3 + l, 0));
      expect(w.length, 4, reason: 'giro $yaw');
      expect(w.last.level, 1);
      expect(w.last.x, closeTo(c / 2 + 3 * c, 1e-9));
      expect({for (final p in w) p.slot}.length, 4);
    }
  });

  test('las vallas, caminos, puertas y muebles no se arrastran', () {
    for (final d in Pieces.all) {
      if (d.category == PieceCategory.fences ||
          d.isPath ||
          d.category == PieceCategory.openings ||
          d.category == PieceCategory.furniture ||
          d.category == PieceCategory.energy ||
          d.category == PieceCategory.raft) {
        expect(BuildDrag.works(d), isFalse, reason: d.id);
      }
    }
  });

  test('un poste mide un piso: solo el último baja a tocar el suelo', () {
    const t = Pieces.pilarPiedra;
    expect(PillarDepth.depthOf(PillarDepth.maskAt(t, 0.4)), closeTo(0.4, 0.011));
    expect(PillarDepth.depthOf(PillarDepth.maskAt(t, l + 0.05)), 0);
    expect(PillarDepth.depthOf(PillarDepth.maskAt(t, 30)), 0);
    // El cimiento de celda sigue como antes.
    expect(PillarDepth.depthOf(PillarDepth.maskAt(Pieces.cimientoPiedra, 1.2)),
        closeTo(1.2, 0.011));
  });

  for (final t in [Pieces.pilarPiedra, Pieces.piloteTronco]) {
    test('acantilado: $t cuelga tramo a tramo hasta el fondo', () {
      const cliff = -12 * l + 0.2;
      double ground(double x, double z) => x < 0.1 ? 0 : cliff;
      final sup = BuildSupport([
        rec(1, Pieces.suelo, at(Pieces.suelo, -c / 2, c / 2, 0)),
        rec(2, Pieces.suelo, at(Pieces.suelo, c / 2, c / 2, 0)),
      ], ground);
      // En el aire, sin nada al lado, no se puede.
      final far = at(t, 5 * c, 5 * c, -1);
      expect(sup.candidate(rec(9, t, far, mask: PillarDepth.maskAt(t, 20))), 0);
      for (var k = 1; k <= 12; k++) {
        final p = at(t, c, 0, -k);
        final r = rec(10 + k, t, p,
            mask: PillarDepth.maskAt(t, p.h - cliff));
        expect(sup.candidate(r), greaterThan(BuildSupport.eps), reason: '$k');
        sup.add(r);
      }
      // El de abajo llegó al suelo: sostiene a todos.
      expect(sup.of(22), 1);
      expect(sup.of(11), greaterThan(0.7));
      // Quitar uno del medio no deja nada en el aire: arriba cuelga y
      // abajo está parado.
      expect(sup.orphansWithout(16), isEmpty);
    });
  }

  test('una copia conserva el largo de sus postes en un acantilado', () {
    final deck = at(Pieces.suelo, c / 2, c / 2, 1);
    final post = at(Pieces.pilarPiedra, 0, 0, 0);
    PlanPiece plan(String t, Placement p) =>
        (type: t, x: p.x, z: p.z, h: p.h, yaw: p.yaw);
    for (final was in [0.1, 1.2]) {
      final bp = Blueprint.fromPieces('t', 't', [
        (plan(Pieces.pilarPiedra, post), PillarDepth.maskFor(was)),
        (plan(Pieces.suelo, deck), 0),
      ])!;
      final s = PlanSeat.exact(bp, 0, 0, 0, 0, (x, z) => -20);
      expect(PillarDepth.depthOf(s.masks[0]!), closeTo(was, 0.011));
      expect(PlanSeat.holds(s, (x, z) => -20), isFalse);
      final near = PlanSeat.exact(bp, 0, 0, 0, 0, (x, z) => -0.5);
      expect(PillarDepth.depthOf(near.masks[0]!), closeTo(0.5, 0.011));
      expect(PlanSeat.holds(near, (x, z) => -0.5), isTrue);
    }
  });
}
