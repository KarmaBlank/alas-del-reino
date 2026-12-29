import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/build_support.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/pillar_depth.dart';
import 'package:alas_del_reino/features/building/domain/wall_holes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Modo construcción (`construccion_v3.md` §7): la selección, los planos
/// copiados con sus huecos y la obra entera por apoyo.
void main() {
  const c = BuildGrid.cell, l = BuildGrid.level;
  final door = WallHoles.bit(0, 1) |
      WallHoles.bit(0, 2) |
      WallHoles.bit(1, 1) |
      WallHoles.bit(1, 2) |
      WallHoles.bit(2, 1) |
      WallHoles.bit(2, 2);
  final glassWindow = (WallHoles.bit(2, 1) | WallHoles.bit(2, 2)) * 0x10001;

  PlanPiece pp(String t, double x, double z, double h, [double yaw = 0]) =>
      (type: t, x: x, z: z, h: h, yaw: yaw);

  group('planos con huecos', () {
    test('fromPieces: relativo a la celda y nivel más bajos, con máscaras', () {
      final bp = Blueprint.fromPieces('c', 'Copia', [
        (pp(Pieces.suelo, 3.5 * c, 2.5 * c, l), 0),
        (pp(Pieces.paredPiedra, 3.5 * c, 3 * c, l), door),
        (pp(Pieces.pared, 4 * c, 2.5 * c, l, 1.5707963), glassWindow),
      ])!;
      expect(bp.width, 1);
      expect(bp.depth, 1);
      expect(bp.pieces.first.x, closeTo(0.5 * c, 1e-9));
      expect(bp.pieces.first.h, closeTo(0, 1e-9));
      expect(bp.masks, {1: door, 2: glassWindow});
    });

    test('el plano guarda los huecos (v 3) y los lee; uno de v2 sin ellos', () {
      final bp = Blueprint('p', 'P', 1, 1, [
        pp(Pieces.paredPiedra, 0.5 * c, 0, 0),
        pp(Pieces.suelo, 0.5 * c, 0.5 * c, 0),
      ], masks: {0: door});
      final j = bp.toJson();
      expect(j['v'], 3);
      final back = Blueprint.fromJson(j)!;
      expect(back.masks, {0: door});
      // Una máscara que no vale (fila entera) no se lee.
      final bad = Blueprint.fromJson({
        ...j,
        'p': [
          [Pieces.paredPiedra, 0.5 * c, 0, 0, 0, 0xF],
        ],
      })!;
      expect(bad.masks, isEmpty);
    });

    test('capture (Ctrl+C por esquinas) se lleva los huecos', () {
      final bp = Blueprint.capture('x', 'X', [
        pp(Pieces.paredPiedra, 0.5 * c, 0, 0),
        pp(Pieces.suelo, 5.5 * c, 0.5 * c, 0),
        pp(Pieces.pared, 1.5 * c, 0, 0),
      ], i0: 0, j0: 0, i1: 1, j1: 0, lo: 0, hi: 0, masks: [door, 0, glassWindow])!;
      expect(bp.pieces.length, 2);
      expect(bp.masks, {0: door, 1: glassWindow});
    });

    test('el andamio guarda los huecos y la pared se construye con ellos', () {
      final host = BuildState();
      final auth = BuildAuthority(host);
      final at = Vector3(4000, 11000, 5000).normalized() * 12500.0;
      final plan = Blueprint('p', 'P', 1, 1, [
        pp(Pieces.suelo, 0.5 * c, 0.5 * c, 0),
        pp(Pieces.paredPiedra, 0.5 * c, 0, 0),
      ], masks: {1: door});
      void run(Map<String, Object?> req) {
        for (final ch in auth.handle({...req, 'j': '1'}, 100)) {
          host.apply(ch, me: '1');
        }
      }

      run({
        'k': 'proyectar',
        'fb': {'c': buildVecJson(at), 'u': buildVecJson(at.normalized())},
        'nombre': 'P',
        'p': [
          for (final (i, p) in plan.pieces.indexed)
            Scaffold.row(p, plan.masks[i] ?? 0),
        ],
      });
      final sc = host.scaffolds.values.single;
      expect(sc.masks, {1: door});
      // Se guarda y se lee con la máscara.
      expect(Scaffold.fromJson(sc.toJson())!.masks, {1: door});
      final cost = <String, int>{};
      for (final p in sc.pending.values) {
        for (final e in Pieces.of(p.type)!.cost.entries) {
          cost[e.key] = (cost[e.key] ?? 0) + e.value;
        }
      }
      run({
        'k': 'construir_todo',
        'i': sc.id,
        'x': sc.pending.keys.toList(),
        'inv': cost,
        'cofres': const <String, Object>{},
      });
      final wall =
          host.pieces.values.firstWhere((p) => p.type == Pieces.paredPiedra);
      expect(wall.mask, door);
      final floor = host.pieces.values.firstWhere((p) => p.type == Pieces.suelo);
      expect(floor.mask, 0);
    });
  });

  test('la caja arrastrada elige lo que cae dentro, todos los niveles', () {
    final st = BuildState();
    var id = 0;
    void put(String t, double x, double z, double h) {
      final p = PieceRecord(id: ++id, base: 1, type: t, x: x, z: z, h: h,
          yaw: 0, author: '', born: 0);
      st.pieces[p.id] = p;
    }

    put(Pieces.suelo, 0.5 * c, 0.5 * c, 0);
    put(Pieces.suelo, 0.5 * c, 0.5 * c, l);
    put(Pieces.pared, 0.5 * c, 0, 0);
    put(Pieces.suelo, 3.5 * c, 0.5 * c, 0);
    expect(st.piecesInBox(1, 0, 0, c, c), {1, 2, 3});
    expect(st.piecesInBox(1, 4 * c, c, 0, 0), {1, 2, 3, 4});
    expect(st.piecesInBox(2, 0, 0, c, c), isEmpty);
  });

  test('doble clic: la obra entera son las piezas unidas por apoyo', () {
    var id = 0;
    PieceRecord rec(String t, double x, double z, double h, [double yaw = 0]) =>
        PieceRecord(id: id++, base: 1, type: t, x: x, z: z, h: h, yaw: yaw,
            author: '', born: 0);
    final house = [
      rec(Pieces.suelo, 0.5 * c, 0.5 * c, 0),
      rec(Pieces.pared, 0.5 * c, 0, 0),
      rec(Pieces.pared, 0.5 * c, 0, l),
    ];
    // Otra, lejos: no entra.
    final shed = [rec(Pieces.suelo, 6.5 * c, 6.5 * c, 0)];
    final s = BuildSupport([...house, ...shed], (_, _) => 0);
    expect(s.connected(house.last.id), {for (final p in house) p.id});
    expect(s.connected(shed.single.id), {shed.single.id});
  });
  test('doble clic: los cimientos que se tocan no unen dos obras', () {
    var id = 0;
    PieceRecord rec(String t, double x, double z, double h, [double yaw = 0]) =>
        PieceRecord(id: id++, base: 1, type: t, x: x, z: z, h: h, yaw: yaw,
            author: '', born: 0);
    // La casa A en la celda (1, 0) sobre su bloque; la B al lado, un nivel
    // más abajo, sobre el suyo. Solo se tocan los bloques y el bloque de A
    // con el piso de B (antes el doble clic se traía las dos).
    final a = [
      rec(Pieces.bloquePiedra, 1.5 * c, 0.5 * c, -l),
      rec(Pieces.suelo, 1.5 * c, 0.5 * c, 0),
      rec(Pieces.pared, c, 0.5 * c, 0, math.pi / 2),
    ];
    final b = [
      rec(Pieces.bloquePiedra, 2.5 * c, 0.5 * c, -2 * l),
      rec(Pieces.suelo, 2.5 * c, 0.5 * c, -l),
      rec(Pieces.pared, 3 * c, 0.5 * c, -l, math.pi / 2),
    ];
    final s = BuildSupport([...a, ...b], (_, _) => -2 * l);
    expect(s.connected(a[2].id), {for (final p in a) p.id});
    expect(s.connected(b[2].id), {for (final p in b) p.id});
    // Del bloque: la obra que está parada encima.
    expect(s.connected(a[0].id), {for (final p in a) p.id});
    // Una pila de bloques bajo un piso es de esa obra.
    final pile = [
      rec(Pieces.bloquePiedra, 6.5 * c, 6.5 * c, -2 * l),
      rec(Pieces.bloquePiedra, 6.5 * c, 6.5 * c, -l),
      rec(Pieces.suelo, 6.5 * c, 6.5 * c, 0),
    ];
    final s2 = BuildSupport(pile, (_, _) => -2 * l);
    expect(s2.connected(pile.last.id), {for (final p in pile) p.id});
    // Sin rellenos, igual que antes: las piezas que se tocan son una.
    expect(BuildSupport.isFill(Pieces.bloqueTierra), isTrue);
    expect(BuildSupport.isFill(Pieces.suelo), isFalse);
  });
  // Un piso de 3 × 3 en el aire sobre pilotes en las esquinas.
  final onPosts = <PlanPiece>[
    for (var i = 0; i < 3; i++)
      for (var j = 0; j < 3; j++)
        pp(Pieces.suelo, (i + 0.5) * c, (j + 0.5) * c, l),
    for (final i in [0, 3])
      for (final j in [0, 3]) pp(Pieces.piloteTronco, i * c, j * c, 0),
  ];

  // Igual hasta la décima de milímetro (el redondeo de la suma).
  (String, int, int, int) near(PlanPiece p) => (
        p.type,
        (p.x * 1e4).round(),
        (p.z * 1e4).round(),
        (p.h * 1e4).round()
      );

  test('pegar no agrega nada: el piso sobre postes queda igual', () {
    final sel = Blueprint.fromPieces(
        'c', 'Copia', [for (final p in onPosts) (p, 0)])!;
    final box = Blueprint.capture('k', 'K', onPosts,
        i0: 0, j0: 0, i1: 2, j1: 2, lo: 0, hi: l)!;
    // También guardado y vuelto a leer.
    for (final copy in [sel, box, Blueprint.fromJson(sel.toJson())!]) {
      expect(copy.exact, isTrue);
      for (final g in [
        (double x, double z) => 0.0,
        (double x, double z) => 0.3,
        (double x, double z) => 0.3 - x * 0.15,
      ]) {
        final level = PlanSeat.exactLevel(copy, 0, 0, 0, g);
        expect(level, 0, reason: 'la misma altura que el original');
        final s = PlanSeat.exact(copy, 0, 0, 0, level, g);
        expect(s.why, isNull);
        expect(s.foundations, 0);
        expect(s.pieces.map(near), onPosts.map(near));
            
        expect(PlanSeat.holds(s, g), isTrue);
        for (final (k, p) in s.pieces.indexed) {
          if (!PillarDepth.applies(p.type)) continue;
          expect(PillarDepth.depthOf(s.masks[k]!),
              closeTo(math.max(0.0, p.h - g(p.x, p.z)), 0.011));
        }
      }
    }
  });

  test('basta con apoyarse en algo: el suelo u otra pieza', () {
    double g(double x, double z) => 0;
    final slab = Blueprint.fromPieces('s', 'S', [
      (pp(Pieces.suelo, 0.5 * c, 0.5 * c, 0), 0),
      (pp(Pieces.suelo, 9.5 * c, 0.5 * c, 0), 0),
    ])!;
    // En el aire no; con una sola punta en una loma, sí.
    final up = PlanSeat.exact(slab, 0, 0, 0, 3, g);
    expect(PlanSeat.holds(up, g), isFalse);
    expect(PlanSeat.holds(up, (x, z) => x < c ? 3 * l : 0), isTrue);
    // Encima de una pared que ya está.
    final wall = [
      for (var k = 0; k < 3; k++)
        PieceRecord(id: k + 1, base: 1, type: Pieces.pared, x: 0.5 * c, z: 0,
            h: k * l, yaw: 0, author: '', born: 0),
    ];
    expect(PlanSeat.holds(up, g, existing: wall), isTrue);
  });

  test('postes apilados: solo el de abajo baja hasta el suelo', () {
    final two = Blueprint.fromPieces('s', 'S', [
      (pp(Pieces.piloteTronco, 0, 0, 0), 0),
      (pp(Pieces.piloteTronco, 0, 0, l), 0),
    ])!;
    final s = PlanSeat.exact(two, 0, 0, 0, 0, (x, z) => -0.5);
    expect(PillarDepth.depthOf(s.masks[0]!), closeTo(0.5, 0.011));
    expect(PillarDepth.depthOf(s.masks[1]!), 0);
  });

  test('la copia proyectada se construye de una, entera', () {
    final host = BuildState();
    final auth = BuildAuthority(host);
    final at = Vector3(4000, 11000, 5000).normalized() * 12500.0;
    final copy = Blueprint.fromPieces(
        'c', 'Copia', [for (final p in onPosts) (p, 0)])!;
    final s = PlanSeat.exact(copy, 0, 0, 0, 0, (x, z) => -0.4);
    void run(Map<String, Object?> req) {
      for (final ch in auth.handle({...req, 'j': '1'}, 100)) {
        host.apply(ch, me: '1');
      }
    }

    run({
      'k': 'proyectar',
      'fb': {'c': buildVecJson(at), 'u': buildVecJson(at.normalized())},
      'nombre': 'Copia',
      'p': [
        for (final (i, p) in s.pieces.indexed)
          Scaffold.row(p, s.masks[i] ?? 0),
      ],
    });
    final sc = host.scaffolds.values.single;
    run({
      'k': 'construir_todo',
      'i': sc.id,
      'x': sc.pending.keys.toList(),
      'inv': Blueprint.costOf(sc.pending.values),
      'cofres': const <String, Object>{},
    });
    expect(
        [for (final p in host.pieces.values) p.type]..sort(),
        [for (final p in onPosts) p.type]..sort());
  });
}
