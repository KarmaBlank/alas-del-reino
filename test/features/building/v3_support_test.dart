import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/build_support.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:flutter_test/flutter_test.dart';

// Apoyo entre piezas (`construccion_v3.md` §4).
void main() {
  const c = BaseRules.cell, l = BaseRules.wallHeight;
  var next = 1;

  PieceRecord rec(String type, double x, double z, double h, double yaw) =>
      PieceRecord(
        id: next++,
        base: 1,
        type: type,
        x: x,
        z: z,
        h: h,
        yaw: yaw,
        author: 'a',
        born: 0,
      );

  /// Pieza de celda (i, j) del nivel [lvl].
  PieceRecord cell(String type, int i, int j, int lvl) =>
      rec(type, (i + 0.5) * c, (j + 0.5) * c, lvl * l, 0);

  /// Borde horizontal (corre en x) en z = j·c, de x = i·c a (i + 1)·c.
  PieceRecord edgeX(String type, int i, int j, int lvl) =>
      rec(type, (i + 0.5) * c, j * c, lvl * l, 0);

  /// Borde vertical (corre en z) en x = i·c.
  PieceRecord edgeZ(String type, int i, int j, int lvl) =>
      rec(type, i * c, (j + 0.5) * c, lvl * l, math.pi / 2);

  PieceRecord vertex(String type, int i, int j, int lvl) =>
      rec(type, i * c, j * c, lvl * l, 0);

  double flat(double x, double z) => 0;

  group('apoyo', () {
    test('una pared en el suelo y otra encima tienen apoyo', () {
      final a = edgeX(Pieces.pared, 0, 0, 0);
      final b = edgeX(Pieces.pared, 0, 0, 1);
      final s = BuildSupport([a, b], flat);
      expect(s.of(a.id), 1);
      expect(s.of(b.id), closeTo(1 - BuildSupport.upLoss, 1e-9));
    });

    test('un balcón de madera sale 3 celdas de su pared; uno de piedra, 1',
        () {
      final wall = edgeX(Pieces.pared, 0, 0, 0);
      final wood = [for (var j = 0; j < 4; j++) cell(Pieces.suelo, 0, j, 1)];
      final s = BuildSupport([wall, ...wood], flat);
      expect(s.supported(wood[0].id), isTrue);
      expect(s.supported(wood[1].id), isTrue);
      expect(s.supported(wood[2].id), isTrue);
      expect(s.supported(wood[3].id), isFalse);

      final stone = [
        for (var j = 0; j < 2; j++) cell(Pieces.sueloPiedra, 0, j, 1),
      ];
      final t = BuildSupport([wall, ...stone], flat);
      expect(t.supported(stone[0].id), isTrue);
      expect(t.supported(stone[1].id), isFalse);
    });

    test('nada flota: una pieza en el aire no tiene apoyo', () {
      final s = BuildSupport(const [], flat);
      expect(s.candidate(cell(Pieces.suelo, 3, 3, 2)), 0);
      expect(s.candidate(edgeX(Pieces.pared, 3, 3, 2)), 0);
      // En el suelo, sí.
      expect(s.candidate(cell(Pieces.suelo, 3, 3, 0)), 1);
    });

    test('el pilar se hunde hasta 2 niveles; la pared no', () {
      // Ladera: el terreno 1,2 u bajo el pie.
      double low(double x, double z) => -1.2;
      final s = BuildSupport(const [], low);
      expect(s.candidate(vertex(Pieces.pilarPiedra, 0, 0, 0)), 1);
      expect(s.candidate(edgeX(Pieces.zocaloPiedra, 0, 0, 0)), 1);
      expect(s.candidate(edgeX(Pieces.pared, 0, 0, 0)), 0);
      // Más de 2 niveles: tampoco el pilar.
      double cliff(double x, double z) => -2.5;
      expect(
        BuildSupport(const [], cliff)
            .candidate(vertex(Pieces.pilarPiedra, 0, 0, 0)),
        0,
      );
    });

    test('una casa en la ladera sobre pilares: el piso apoya en ellos', () {
      double low(double x, double z) => -1.0;
      final pillars = [
        for (final (i, j) in [(0, 0), (1, 0), (0, 1), (1, 1)])
          vertex(Pieces.pilarPiedra, i, j, 0),
      ];
      final floor = cell(Pieces.suelo, 0, 0, 1);
      final wall = edgeX(Pieces.pared, 0, 0, 1);
      final s = BuildSupport([...pillars, floor, wall], low);
      expect(s.of(floor.id), closeTo(1 - BuildSupport.upLoss, 1e-9));
      expect(s.supported(wall.id), isTrue);
    });

    test('la viga sobre postes sostiene un piso sin perder', () {
      final posts = [
        vertex(Pieces.poste, 0, 0, 0),
        vertex(Pieces.poste, 1, 0, 0),
      ];
      final beam = edgeX(Pieces.vigaMadera, 0, 0, 1);
      final s = BuildSupport([...posts, beam], flat);
      expect(s.supported(beam.id), isTrue);
      expect(s.of(beam.id), closeTo(1 - BuildSupport.upLoss, 1e-9));
      // Al lado de los postes, el piso solo toca la viga: sube sin perder
      // de costado.
      final floor = cell(Pieces.suelo, 0, 0, 1);
      final alone = BuildSupport([beam], (x, z) => -5)
        ..stability[beam.id] = 1;
      expect(alone.candidate(floor), closeTo(1 - BuildSupport.upLoss, 1e-9));
      expect(s.candidate(floor), greaterThan(0.9));
    });

    test('quitar lo que sostiene dice qué se cae', () {
      final wall = edgeX(Pieces.pared, 0, 0, 0);
      final f0 = cell(Pieces.suelo, 0, 0, 1);
      final f1 = cell(Pieces.suelo, 0, 1, 1);
      final side = edgeZ(Pieces.pared, 0, 0, 1);
      final s = BuildSupport([wall, f0, f1, side], flat);
      expect(s.orphansWithout(wall.id), unorderedEquals([f0.id, f1.id, side.id]));
      expect(s.orphansWithout(f1.id), isEmpty);
    });

    test('el bug del cubo estirado: lo de encima apoya en el piso, sin '
        'tocar el terreno', () {
      // Un piso de madera sobre una pared, y encima una pared de piedra:
      // se apoya en el piso (su pie es el del piso), no baja al terreno.
      final wall = edgeX(Pieces.pared, 0, 0, 0);
      final floor = cell(Pieces.suelo, 0, 0, 1);
      final stone = edgeX(Pieces.paredPiedra, 0, 1, 1);
      final s = BuildSupport([wall, floor, stone], flat);
      expect(s.supported(stone.id), isTrue);
      expect(stone.h, l);
    });

    test('los muebles y caminos no entran en el apoyo', () {
      final chest = rec(Pieces.cofre, 0.3, 0.3, 5, 0);
      final s = BuildSupport([chest], flat);
      expect(s.of(chest.id), 1);
      expect(s.candidate(chest), 1);
    });

    test('los planos del juego, en un llano, quedan apoyados', () {
      for (final b in Blueprints.all) {
        var id = 1;
        final ps = [
          for (final p in b.placed(0, 0, 0, 0))
            PieceRecord(id: id++, base: 1, type: p.type, x: p.x, z: p.z,
                h: p.h, yaw: p.yaw, author: 'a', born: 0),
        ];
        final s = BuildSupport(ps, flat);
        final loose = [
          for (final p in ps)
            if (!s.supported(p.id)) '${p.type}@${p.h.toStringAsFixed(2)}',
        ];
        expect(loose, isEmpty, reason: b.id);
      }
    });

    test('2 000 piezas se calculan rápido', () {
      final ps = <PieceRecord>[];
      // Cinco pisos: paredes y encima su suelo.
      for (var i = 0; i < 20; i++) {
        for (var j = 0; j < 10; j++) {
          for (var k = 0; k < 5; k++) {
            ps.add(edgeX(Pieces.pared, i, j, k));
            ps.add(cell(Pieces.suelo, i, j, k + 1));
          }
        }
      }
      final w = Stopwatch()..start();
      final s = BuildSupport(ps, flat);
      w.stop();
      expect(s.stability.length, 2000);
      expect(ps.every((p) => s.supported(p.id)), isTrue);
      // Holgado para la máquina de pruebas (en el juego: < 2 ms, §4).
      expect(w.elapsedMilliseconds, lessThan(200));
    });
  });
}
