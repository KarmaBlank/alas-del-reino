import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:flutter_test/flutter_test.dart';

/// Etapa 5b (`construccion_v3.md` §9): un mundo con bloques de antes de v3
/// los devuelve en un cofre; el cimiento de bloques de una casa queda como
/// cimiento de pieza.
void main() {
  const c = BaseRules.cell, l = BuildGrid.level;
  var id = 2;
  Map<String, Object?> piece(String type, double x, double z, double h) => {
        'i': id++,
        'b': 1,
        'o': type,
        'x': x,
        'z': z,
        'h': h,
        'g': 0.0,
        'j': '1',
        't': 0.0,
      };

  Map<String, Object?> v2() {
    id = 2;
    return {
      'v': 2,
      'seq': 3,
      'next': 50,
      'bases': [
        {
          'b': 1,
          'c': [0.0, 12500.0, 0.0],
          'u': [0.0, 1.0, 0.0],
          'nombre': 'Vieja',
        },
      ],
      'piezas': [
        // Una casa de un piso en el nivel 1 sobre dos bloques de piedra
        // apilados, y un bloque de sillar suelto al lado.
        piece(Pieces.suelo, 0.5 * c, 0.5 * c, l),
        piece(Pieces.pared, 0.5 * c, 0, l),
        piece(Pieces.bloquePiedra, 0.5 * c, 0.5 * c, 0),
        piece(Pieces.bloquePiedra, 0.5 * c, 0.5 * c, -l),
        piece(Pieces.bloqueSillar, 3.5 * c, 0.5 * c, 0),
      ],
      'deshacer': [],
    };
  }

  test('los bloques vuelven en un cofre; el cimiento queda de pieza', () {
    final s = BuildState()..loadJson(v2());
    expect(s.pieces.values.where((p) =>
        Pieces.of(p.type)!.category == PieceCategory.blocks), isEmpty);
    // El suelo y la pared siguen, con su id y lugar.
    expect(s.pieces[2]?.type, Pieces.suelo);
    expect(s.pieces[3]?.type, Pieces.pared);
    // Bajo el suelo, un cimiento en el lugar del bloque de arriba.
    final feet = s.pieces.values
        .where((p) => p.type == Pieces.cimientoPiedra)
        .toList();
    expect(feet, hasLength(1));
    expect(feet.single.h, closeTo(0, 1e-9));
    expect(feet.single.x, closeTo(0.5 * c, 1e-9));
    // El cofre de devolución con lo que costaron los 3 bloques.
    final chests = s.pieces.values.where((p) => p.type == Pieces.cofre);
    expect(chests, hasLength(1));
    final inv = s.chests[chests.single.id]!;
    final stone = Pieces.of(Pieces.bloquePiedra)!.cost;
    final ashlar = Pieces.of(Pieces.bloqueSillar)!.cost;
    for (final k in {...stone.keys, ...ashlar.keys}) {
      expect(inv.count(k), 2 * (stone[k] ?? 0) + (ashlar[k] ?? 0), reason: k);
    }
    // Se guarda como v3 y al volver a cargar no cambia nada.
    final j = s.toJson();
    expect(j['v'], 3);
    final again = BuildState()..loadJson(j);
    expect(again.pieces.length, s.pieces.length);
    expect(again.pieces.values.where((p) => p.type == Pieces.cofre),
        hasLength(1));
  });

  test('un guardado v2 no se vuelve a escalar', () {
    final s = BuildState()..loadJson(v2());
    expect(s.pieces[3]!.h, closeTo(l, 1e-9));
  });
}
