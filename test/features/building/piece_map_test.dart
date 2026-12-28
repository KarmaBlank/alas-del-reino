import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:flutter_test/flutter_test.dart';

// La lista de piezas por obra y sus marcas (`rendimiento.md` §10.12).
void main() {
  const types = [
    Pieces.pared, Pieces.suelo, Pieces.cofre, Pieces.pared, 'horno', 'lenera',
  ];
  PieceRecord rec(int id, int base, String type, math.Random r) => PieceRecord(
      id: id, base: base, type: type, x: r.nextDouble() * 30,
      z: r.nextDouble() * 30, h: 0, yaw: 0, author: '', born: 0);

  test('da lo mismo que recorrer todas, tras 3000 cambios al azar', () {
    final r = math.Random(7), s = BuildState();
    for (var k = 0; k < 3000; k++) {
      final id = 1 + r.nextInt(400), roll = r.nextInt(100);
      if (roll < 65) {
        final base = s.pieces[id]?.base ?? 1 + r.nextInt(4);
        s.pieces[id] = rec(id, base, types[r.nextInt(types.length)], r);
      } else if (roll < 99) {
        s.pieces.remove(id);
      } else if (k % 7 == 0) {
        s.pieces.clear();
      }
      if (k % 10 != 0) continue;
      for (var b = 1; b <= 4; b++) {
        final all = [for (final p in s.pieces.values) if (p.base == b) p];
        expect(s.piecesOf(b).toList(), all);
        expect(s.countOf(b), all.length);
        expect(s.pieces.usable(b),
            [for (final p in all) if (p.def.use != PieceUse.none) p]);
        for (final u in [PieceUse.chest, PieceUse.kiln, PieceUse.stable]) {
          final want = [for (final p in all) if (p.def.use == u) p]
            ..sort((a, b) => a.id.compareTo(b.id));
          expect(s.pieces.withUse(b, u), want);
          expect(s.hasUse(b, u), want.isNotEmpty);
        }
        expect(
            s.extentOf(b),
            all.fold<double>(0,
                (m, p) => math.max(m, math.sqrt(p.x * p.x + p.z * p.z))));
      }
    }
  });

  test('solo cambia la marca de la obra tocada', () {
    final r = math.Random(1), s = BuildState();
    s.pieces[1] = rec(1, 1, Pieces.pared, r);
    s.pieces[2] = rec(2, 2, Pieces.pared, r);
    final one = s.solidRevOf(1), two = s.solidRevOf(2), all = s.layoutRev;
    s.pieces.remove(1);
    expect(s.solidRevOf(1), isNot(one));
    expect(s.solidRevOf(2), two);
    expect(s.layoutRev, greaterThan(all));
  });

  test('un cofre que recibe algo no toca lo construido; una puerta sí', () {
    final s = BuildState();
    s.apply({'k': 'fundada', 'b': 1, 'c': [0.0, 100.0, 0.0],
      'u': [0.0, 1.0, 0.0], 's': 1});
    void put(int id, String type, double x) => s.apply({'k': 'construida',
      'i': id, 'b': 1, 'o': type, 'x': x, 'z': 0.0, 'h': 0.0, 'g': 0.0,
      'l': true, 's': id});
    final door = Pieces.all.firstWhere((d) => d.use == PieceUse.door).id;
    put(10, Pieces.cofre, 0);
    put(11, door, 3);
    final layout = s.layoutRev, solid = s.solidRevOf(1), told = s.revision;
    final piece = s.pieces.revOf(1);
    s.apply({'k': 'ayuda', 'b': 1, 'c': 10, 'o': {'madera': 3}, 's': 12});
    expect(s.chests[10]!.count('madera'), 3);
    expect(s.revision, greaterThan(told));
    expect(s.layoutRev, layout);
    expect(s.solidRevOf(1), solid);
    s.apply({'k': 'puerta', 'p': 11, 'a': true, 's': 13});
    expect(s.solidRevOf(1), greaterThan(solid));
    expect(s.pieces.revOf(1), piece);
  });
}
