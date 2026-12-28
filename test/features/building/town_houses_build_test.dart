import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/piece_meshes.dart';
import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/town_houses.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El jugador puede construir entera cada casa de `aldeas_y_liga.md` §17:
/// pieza por pieza, de abajo hacia arriba, ninguna se rechaza.
void main() {
  test('el adobe llega de borde a borde, y ningún hastial cuelga postes', () {
    final m = PieceMeshes.build(Pieces.paredAdobe).positions;
    var lo = 0.0, hi = 0.0;
    for (var i = 0; i < m.length; i += 3) {
      lo = math.min(lo, m[i]);
      hi = math.max(hi, m[i]);
    }
    expect(lo, lessThanOrEqualTo(-0.3499));
    expect(hi, greaterThanOrEqualTo(0.3499));
    for (final t in [
      Pieces.hastial45,
      Pieces.hastialCumbrera45,
      Pieces.paredDiagonal,
    ]) {
      final p = PieceMeshes.build(t).positions;
      for (var i = 1; i < p.length; i += 3) {
        expect(p[i], greaterThan(-0.05), reason: t);
      }
    }
  });

  test('por debajo de una viga o un hastial alto se pasa', () {
    final b = BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), 'x',
        east: Vector3(1, 0, 0));
    for (final t in [
      Pieces.hastial45,
      Pieces.hastial45Ladrillo,
      Pieces.hastialCumbrera45,
      Pieces.vigaTroncos,
      Pieces.vigaMadera,
      Pieces.vigaDiagonal45,
    ]) {
      final s = PieceRecords.solids(b, [
        PieceRecord(id: 1, base: 1, type: t, x: 0.35, z: 0, h: 0.735, yaw: 0,
            author: '', born: 0),
      ], groundAt: (x, z) => 0);
      for (var i = 0; i < s.length; i += Obstacle.stride) {
        expect(s[i + 1] - 12500, greaterThan(0.5), reason: t);
      }
    }
  });

  for (final b in TownHouses.all) {
    for (final s in [0.0, 0.15]) {
      test('${b.name}: se construye entera en pendiente $s', () {
        final st = BuildState();
        final base = BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), 'x',
            east: Vector3(1, 0, 0));
        st.bases[1] = base;
        // Con la esquina en la grilla, como la pone el martillo.
        final w = b.width ~/ 2 * BaseRules.cell,
            d = b.depth ~/ 2 * BaseRules.cell;
        final seat = PlanSeat.seat(b, 0, -w, -d, (x, z) => (x + z) * s * 0.7);
        final order = seat.pieces.toList()..sort((a, c) => a.h.compareTo(c.h));
        final bad = <String>[];
        var id = 1;
        for (final p in order) {
          final why = st.placementProblem(1, p.type, p.x, p.z, p.yaw, h: p.h);
          if (why != null) {
            bad.add('${p.type} (${((p.x + w) / BaseRules.cell).toStringAsFixed(1)}, '
                '${((p.z + d) / BaseRules.cell).toStringAsFixed(1)}, h ${(p.h / 0.735).toStringAsFixed(2)}): $why');
            continue;
          }
          st.pieces[id] = PieceRecord(id: id, base: 1, type: p.type, x: p.x,
              z: p.z, h: p.h, yaw: p.yaw, author: '', born: 0);
          id++;
        }
        expect(bad, isEmpty, reason: bad.join('\n'));
        expect(Pieces.all, isNotEmpty);
      });
    }
  }
}
