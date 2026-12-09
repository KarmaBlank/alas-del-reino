import 'package:alas_del_reino/features/building/data/obra_probe.dart';
import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La prueba de obra de `--prueba-obra` (`construccion.md` §7.2) en un
/// suelo liso: todo «BIEN», ninguna «FALLA».
void main() {
  const r = 12500.0;
  test('la obra de prueba: sube, baja, no atraviesa ni se traba', () {
    final base = BuildBase(1, Vector3(0, r, 0), Vector3(0, 1, 0), '');
    final pieces = [
      for (final (i, p) in ObraProbe.blueprint.pieces.indexed)
        PieceRecord(
            id: i + 1,
            base: 1,
            type: p.type,
            x: p.x - 2 * ObraProbe.c,
            z: p.z - 1 * ObraProbe.c,
            h: p.h,
            yaw: p.yaw,
            author: '',
            born: 0),
    ];
    final solids = SceneryObstacles()
      ..put('obra', PieceRecords.solids(base, pieces));
    final text = ObraProbe.report(base, pieces,
        ground: (_) => r, push: solids.push);
    // ignore: avoid_print
    print(text);
    expect(text, startsWith('Prueba de obra:'));
    expect(text, isNot(contains('FALLA')));
    expect(RegExp('BIEN').allMatches(text).length, greaterThan(20));
  });
}
