import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/pillar_depth.dart';
import 'package:flutter_test/flutter_test.dart';

/// Etapa 5 (`construccion_v3.md` §8): en una loma alta el asiento pone
/// pilares con vigas en vez de un cimiento-pedestal, y la entrada baja
/// en escalinata de sillar hasta el suelo.
void main() {
  const c = BaseRules.cell, l = BuildGrid.level;

  // Dos piezas de grilla en la misma casilla chocan (los muebles no
  // tienen casilla).
  void noClash(List<PlanPiece> pieces) {
    var id = 0;
    final all = [
      for (final p in pieces)
        PieceRecord(id: id++, base: 1, type: p.type, x: p.x, z: p.z, h: p.h,
                yaw: p.yaw, author: '', born: 0)
            .slot,
    ].whereType<String>().toList();
    expect(all.toSet().length, all.length);
  }

  final cabin = Blueprints.of('cabana')!;

  test('loma suave: cimiento de celda, sin pilares', () {
    double g(double x, double z) => -x / c * 0.12;
    final s = PlanSeat.seat(cabin, 0, 0, 0, g);
    expect(s.why, isNull);
    expect(s.pieces.where((p) => p.type == Pieces.cimientoPiedra), isNotEmpty);
    expect(s.pieces.skip(s.pieces.length - s.foundations)
        .where((p) => p.type == Pieces.pilarPiedra), isEmpty);
  });

  test('loma alta: pilares con vigas hasta el terreno, todo apoyado', () {
    for (final g in [
      (double x, double z) => -x / c * 0.35,
      (double x, double z) => -x / c * 0.3 - z / c * 0.2,
    ]) {
      final s = PlanSeat.seat(cabin, 0, 0, 0, g);
      expect(s.why, isNull);
      final added = s.pieces.skip(s.pieces.length - s.foundations).toList();
      expect(added.where((p) => p.type == Pieces.cimientoPiedra), isEmpty);
      final posts = [
        for (final (k, p) in s.pieces.indexed)
          if (p.type == Pieces.pilarPiedra) (k, p),
      ];
      // Un pilar en cada esquina de cada celda con piso a ras.
      final at = {
        for (final (_, p) in posts)
          '${(p.x / c).round()}:${(p.z / c).round()}',
      };
      expect(at.length, posts.length);
      for (final p in s.pieces.where((p) =>
          p.type == Pieces.suelo && (p.h - s.level * l).abs() < 1e-6)) {
        for (final (dx, dz) in [(-1, -1), (1, -1), (-1, 1), (1, 1)]) {
          final key = '${((p.x + dx * c / 2) / c).round()}:'
              '${((p.z + dz * c / 2) / c).round()}';
          expect(at, contains(key));
        }
      }
      for (final (k, p) in posts) {
        expect(p.h, closeTo((s.level - 1) * l, 1e-9));
        // Llega justo al terreno.
        expect(PillarDepth.depthOf(s.masks[k]!),
            closeTo(math.max(0.0, p.h - g(p.x, p.z)), 0.011));
      }
      expect(added.where((p) => p.type == Pieces.vigaMadera), isNotEmpty);
      // Nada en el mismo lugar y nada en el aire.
      noClash(s.pieces);
      expect(PlanSeat.looseOf(s, g), isEmpty);
      // La copia no lleva ni pilares ni vigas del asiento.
      final copy = Blueprint.fromPieces(
          'c', 'Copia', [for (final p in s.pieces) (p, 0)])!;
      expect(copy.pieces.length, cabin.pieces.length,
          reason: [
            for (final p in copy.pieces) '${p.type}@${p.h.toStringAsFixed(2)}'
          ].join(' '));
      // Pegada en un llano: cimiento a ras, ni pilares ni vigas.
      final flat = PlanSeat.seat(copy, 0, 0, 0, (x, z) => 0);
      expect(flat.pieces.where((p) => p.type == Pieces.pilarPiedra), isEmpty);
    }
  });

  test('la escalinata baja hacia afuera hasta el suelo', () {
    // Afuera del frente (z < 0) el suelo cae un escalón de 1,3 u y sigue
    // bajando: más de un tramo.
    double g(double x, double z) => z < 0 ? -1.3 + z / c * 0.3 : 0;
    final s = PlanSeat.seat(cabin, 0, 0, 0, g);
    expect(s.why, isNull);
    final steps = s.pieces
        .where((p) => p.type == PlanSeat.stoneStep)
        .toList()
      ..sort((a, b) => b.h.compareTo(a.h));
    expect(steps.length, greaterThan(1));
    for (var k = 0; k < steps.length; k++) {
      // Cada tramo un nivel más abajo y una celda más afuera.
      expect(steps[k].h, closeTo((s.level - 1 - k) * l, 1e-9));
      if (k > 0) {
        expect(steps[k].z, closeTo(steps[k - 1].z - c, 1e-9));
        expect(steps[k].x, closeTo(steps[0].x, 1e-9));
      }
    }
    // El último queda a menos de medio nivel del suelo (o lleva cimiento).
    final last = steps.last;
    final under = last.h - g(last.x, last.z);
    final foot = s.pieces.any((p) =>
        p.type == Pieces.cimientoPiedra &&
        (p.x - last.x).abs() < 1e-6 &&
        (p.z - last.z).abs() < 1e-6);
    expect(under <= l / 2 || foot, isTrue);
    noClash(s.pieces);
  });
}
