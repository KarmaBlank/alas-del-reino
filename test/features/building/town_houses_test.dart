import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_support.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/town_houses.dart';
import 'package:flutter_test/flutter_test.dart';

/// Las casas de `aldeas_y_liga.md` §17: se arman con las reglas del jugador.
void main() {
  double Function(double, double) slope(double s) =>
      (x, z) => (x + z) * s * 0.7;

  for (final b in TownHouses.all) {
    group(b.name, () {
      test('piezas del catálogo, dentro de la huella y del tope', () {
        expect(b.pieces.length, lessThanOrEqualTo(Blueprint.maxPieces));
        const e = 1e-6;
        for (final p in b.pieces) {
          expect(Pieces.of(p.type), isNotNull, reason: p.type);
          expect(p.x, inInclusiveRange(-e, b.width * BaseRules.cell + e));
          expect(p.z, inInclusiveRange(-e, b.depth * BaseRules.cell + e));
        }
      });

      test('ninguna pieza donde ya hay otra', () {
        final seen = <String, String>{};
        for (final p in b.pieces) {
          final d = Pieces.of(p.type)!;
          if (d.snap == Snap.free) continue;
          final beam = BuildSupport.beam(p.type) ||
              p.type == Pieces.vigaDiagonal ||
              p.type == Pieces.vigaDiagonal45;
          final key = '${d.snap} ${d.snap == Snap.cell ? d.layer : beam} '
              '${p.x.toStringAsFixed(2)} ${p.z.toStringAsFixed(2)} '
              '${p.h.toStringAsFixed(2)}';
          expect(seen[key], isNull, reason: '${p.type} en $key');
          seen[key] = p.type;
        }
      });

      test('se sostiene en plano y en ladera', () {
        for (final s in [0.0, 0.08, 0.15, 0.25]) {
          final seat = PlanSeat.seat(b, 0, 0, 0, slope(s));
          expect(seat.why, isNull, reason: 'pendiente $s');
          expect(PlanSeat.looseOf(seat, slope(s)), isEmpty,
              reason: 'pendiente $s');
        }
      });
    });
  }

  test('la puerta que da a un patio del plano también lleva escalones', () {
    for (final b in TownHouses.all.take(4)) {
      expect(PlanSeat.doorsOf(b.pieces, b.width, b.depth, 0, 0, 0), isNotEmpty,
          reason: b.name);
      final seat = PlanSeat.seat(b, 0, 0, 0, slope(0.15));
      // Las de tierra (la del sabio) llevan la escalera de madera.
      expect(seat.pieces.map((p) => p.type),
          contains(b.earthy ? PlanSeat.woodStep : PlanSeat.stoneStep),
          reason: b.name);
    }
  });
}
