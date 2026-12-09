import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/obra_probe.dart';
import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La prueba de obra de `--prueba-obra` (`construccion.md` §7.2): la obra
/// asentada como en el juego (`PlanSeat`), en un suelo liso y en lomas
/// (donde queda al nivel de su punto alto y la pared y la cerca, sueltas,
/// por encima del terreno): todo «BIEN», ninguna «FALLA».
void main() {
  const r = 12500.0;
  for (final (name, sx, sz, bump) in [
    ('suelo liso', 0.0, 0.0, 0.0),
    ('loma que sube hacia la cerca', 0.12, 0.0, 0.0),
    ('loma que baja hacia la cerca', -0.12, 0.0, 0.0),
    ('loma que sube hacia el piso alto', 0.0, 0.12, 0.0),
    ('loma que baja hacia el piso alto', 0.0, -0.12, 0.0),
    ('loma en diagonal', 0.06, 0.06, 0.0),
    // Con baches (bajo las uniones de los tramos, el terreno más bajo).
    ('loma con baches', 0.1, 0.03, 0.08),
    ('llano con baches', 0.0, 0.0, 0.1),
  ]) {
    test('la obra de prueba en $name: sube, baja, no atraviesa ni se traba',
        () {
      final base = BuildBase(1, Vector3(0, r, 0), Vector3(0, 1, 0), '');
      final f = base.frame;
      double g(double x, double z) =>
          sx * x + sz * z + bump * math.sin(9 * x) * math.cos(7 * z);
      final seat = PlanSeat.seat(
          ObraProbe.blueprint, 0, -2 * ObraProbe.c, -1 * ObraProbe.c, g);
      expect(seat.why, isNull);
      final pieces = [
        for (final (i, p) in seat.pieces.indexed)
          PieceRecord(
              id: i + 1,
              base: 1,
              type: p.type,
              x: p.x,
              z: p.z,
              h: p.h,
              yaw: p.yaw,
              author: '',
              born: 0),
      ];
      final solids = SceneryObstacles();
      void door(bool open) => solids.put(
          'obra',
          PieceRecords.solids(base, pieces,
              open: {
                if (open)
                  for (final p in pieces)
                    if (p.def.use == PieceUse.door) p.id,
              },
              groundAt: g));
      door(false);
      final text = ObraProbe.report(base, pieces,
          ground: (d) {
            final l = f.toLocal(d * r);
            return f.toWorld(l.x, l.z, g(l.x, l.z)).length;
          },
          push: solids.push,
          setDoor: door);
      expect(text, startsWith('Prueba de obra:'));
      expect(text, isNot(contains('FALLA')), reason: text);
      expect(RegExp('BIEN').allMatches(text).length, greaterThan(30));
    });
  }
}
