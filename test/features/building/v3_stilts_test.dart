import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_support.dart';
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

  test('loma alta: cimiento del lado alto, pocos pilares del bajo', () {
    for (final g in [
      (double x, double z) => -x / c * 0.35,
      (double x, double z) => -x / c * 0.3 - z / c * 0.2,
    ]) {
      final s = PlanSeat.seat(cabin, 0, 0, 0, g);
      expect(s.why, isNull);
      final floor = s.level * l;
      final floors = [
        for (final p in s.pieces)
          if (p.type == Pieces.suelo && (p.h - floor).abs() < 1e-6) p,
      ];
      final posts = [
        for (final (k, p) in s.pieces.indexed)
          if (PlanSeat.stiltTypes.contains(p.type)) (k, p),
      ];
      final feet = s.pieces.where((p) => p.type == Pieces.cimientoPiedra);
      // Por celda: las dos cosas, y menos pilares que esquinas de celda.
      expect(posts, isNotEmpty);
      expect(feet, isNotEmpty);
      expect(posts.length, lessThan(floors.length * 2));
      for (final (k, p) in posts) {
        expect(p.h, closeTo((s.level - 1) * l, 1e-9));
        // Llega justo al terreno.
        expect(PillarDepth.depthOf(s.masks[k]!),
            closeTo(math.max(0.0, p.h - g(p.x, p.z)), 0.011));
      }
      // Ningún cimiento asoma más del corte.
      for (final f in feet) {
        final lo = [
          for (final (dx, dz) in [(0.0, 0.0), (-1.0, -1.0), (1.0, -1.0),
            (-1.0, 1.0), (1.0, 1.0)])
            g(f.x + dx * c / 2, f.z + dz * c / 2),
        ].reduce(math.min);
        // (los de la escalinata van bajo un tramo, más abajo)
        if ((f.h - (s.level - 1) * l).abs() > 1e-6) continue;
        expect(floor - lo, lessThanOrEqualTo(PlanSeat.tallFooting + 1e-6));
      }
      expect(s.pieces.where((p) => BuildSupport.beam(p.type)), isNotEmpty);
      // Nada en el mismo lugar y nada en el aire.
      noClash(s.pieces);
      expect(PlanSeat.looseOf(s, g), isEmpty);
      // La copia no lleva ni cimientos, ni pilares ni vigas del asiento.
      final copy = Blueprint.fromPieces(
          'c', 'Copia', [for (final p in s.pieces) (p, 0)])!;
      expect(copy.pieces.length, cabin.pieces.length);
      // Pegada en un llano: ni pilares.
      final flat = PlanSeat.seat(copy, 0, 0, 0, (x, z) => 0);
      expect(flat.pieces.where((p) => PlanSeat.stiltTypes.contains(p.type)),
          isEmpty);
    }
  });

  test('casa de madera: pilotes y vigas de tronco; de piedra: pilares', () {
    double g(double x, double z) => -x / c * 0.4;
    final wood = PlanSeat.seat(cabin, 0, 0, 0, g);
    expect(wood.pieces.where((p) => p.type == Pieces.piloteTronco),
        isNotEmpty);
    expect(wood.pieces.where((p) => p.type == Pieces.pilarPiedra), isEmpty);
    expect(wood.pieces.where((p) => p.type == Pieces.vigaTroncos), isNotEmpty);
    final stone = Blueprint('p', 'P', cabin.width, cabin.depth, [
      for (final p in cabin.pieces)
        (
          type: p.type == Pieces.paredTroncos ? Pieces.paredPiedra : p.type,
          x: p.x,
          z: p.z,
          h: p.h,
          yaw: p.yaw,
        ),
    ]);
    final st = PlanSeat.seat(stone, 0, 0, 0, g);
    expect(st.pieces.where((p) => p.type == Pieces.pilarPiedra), isNotEmpty);
    expect(st.pieces.where((p) => p.type == Pieces.piloteTronco), isEmpty);
    expect(PlanSeat.looseOf(st, g), isEmpty);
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

  test('los 6 planos, en una ladera de 15°: todo apoyado (§8)', () {
    final k = math.tan(15 * math.pi / 180);
    for (final bp in Blueprints.all) {
      var seated = 0;
      for (final (sx, sz) in [(k, 0.0), (0.0, k), (-k, 0.0), (0.0, -k)]) {
        double g(double x, double z) => sx * x + sz * z;
        final s = PlanSeat.seat(bp, 0, 0, 0, g);
        if (s.why != null) continue;
        seated++;
        expect(PlanSeat.looseOf(s, g).map((p) => p.type), isEmpty,
            reason: '${bp.id} ($sx, $sz)');
        noClash(s.pieces);
        // Ningún bloque: el kit (etapa 5b).
        expect(s.pieces.where((p) => Pieces.of(p.type)!.layer ==
            CellLayer.block && p.type != Pieces.cimientoPiedra), isEmpty,
            reason: bp.id);
      }
      expect(seated, greaterThan(0), reason: '${bp.id}: muy desnivelado');
    }
  });
}
