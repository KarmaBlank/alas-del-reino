import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:vector_math/vector_math.dart';

import 'package:alas_del_reino/features/building/data/obra_probe.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/build_support.dart';
import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/pillar_depth.dart';
import 'package:alas_del_reino/features/building/data/wall_hole_meshes.dart';
import 'package:alas_del_reino/features/building/domain/walk_surfaces.dart';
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

    test('el bug del dueño: un bloque de piedra sobre un piso de madera '
        'elevado se apoya en el piso y no baja al suelo', () {
      // Piso de madera a un nivel (0,735 u) sobre dos paredes; encima, en
      // su misma celda, el bloque de piedra (de v2) y una pared de piedra.
      final walls = [
        edgeX(Pieces.pared, 0, 0, 0),
        edgeX(Pieces.pared, 0, 1, 0),
      ];
      final floor = cell(Pieces.suelo, 0, 0, 1);
      final block = cell(Pieces.bloquePiedra, 0, 0, 1);
      final stoneWall = edgeZ(Pieces.paredPiedra, 1, 0, 1);
      final s = BuildSupport([...walls, floor, block, stoneWall], flat);
      for (final p in [floor, block, stoneWall]) {
        // Su pie es el del piso: 0,735 u sobre el terreno, no 0.
        expect(p.h, closeTo(l, 1e-9));
        expect(p.level, 1);
        expect(s.supported(p.id), isTrue, reason: p.type);
      }
      // También se apoya directo en el tope de las paredes, así que quitar
      // el piso no lo deja suelto.
      final lone = BuildSupport([...walls, block], flat);
      expect(lone.supported(block.id), isTrue);
      expect(s.orphansWithout(floor.id), isEmpty);
      // En un balcón (piso que sale de otro apoyado en un poste), el
      // bloque depende de los pisos: quitar el que toca el poste lo deja
      // sin apoyo, en vez de estirarlo hasta el suelo.
      final post = vertex(Pieces.poste, 4, 4, 0);
      final fa = cell(Pieces.suelo, 4, 4, 1);
      final fb = cell(Pieces.suelo, 5, 4, 1);
      final b2 = cell(Pieces.bloquePiedra, 5, 4, 1);
      final t = BuildSupport([post, fa, fb, b2], flat);
      expect(t.supported(b2.id), isTrue);
      expect(t.orphansWithout(fa.id), containsAll([fb.id, b2.id]));
      // Y sin paredes ni piso, el bloque elevado no tiene apoyo: no se
      // estira hasta el suelo.
      expect(BuildSupport([block], flat).supported(block.id), isFalse);
    });

    test('incremental: poner y quitar da lo mismo que recalcular todo', () {
      final rnd = math.Random(7);
      final pool = <PieceRecord>[
        for (var i = 0; i < 4; i++)
          for (var j = 0; j < 4; j++) ...[
            edgeX(Pieces.pared, i, j, 0),
            edgeZ(Pieces.pared, i, j, 0),
            cell(Pieces.suelo, i, j, 1),
            edgeX(Pieces.paredPiedra, i, j, 1),
            cell(Pieces.sueloPiedra, i, j, 2),
            vertex(Pieces.poste, i, j, 1),
          ],
      ];
      final live = <PieceRecord>[];
      final inc = BuildSupport(const [], flat);
      for (var step = 0; step < 300; step++) {
        if (live.isNotEmpty && rnd.nextDouble() < 0.4) {
          final p = live.removeAt(rnd.nextInt(live.length));
          inc.remove(p.id);
        } else {
          final p = pool[rnd.nextInt(pool.length)];
          if (live.contains(p)) continue;
          live.add(p);
          inc.add(p);
        }
        final full = BuildSupport(live, flat);
        for (final p in live) {
          expect(inc.of(p.id), closeTo(full.of(p.id), 1e-9),
              reason: 'paso $step, ${p.type}');
        }
      }
    });

    test('un cambio en una obra de 2 000 piezas cuesta < 2 ms', () {
      final ps = <PieceRecord>[];
      for (var i = 0; i < 20; i++) {
        for (var j = 0; j < 10; j++) {
          for (var k = 0; k < 5; k++) {
            ps.add(edgeX(Pieces.pared, i, j, k));
            ps.add(cell(Pieces.suelo, i, j, k + 1));
          }
        }
      }
      final s = BuildSupport(ps, flat);
      final top = cell(Pieces.suelo, 5, 5, 6);
      final wall = ps.firstWhere((p) => p.type == Pieces.pared &&
          p.level == 2 && p.x > 3 && p.z > 3);
      // Calentar (JIT).
      for (var k = 0; k < 20; k++) {
        s.add(top);
        s.remove(top.id);
        s.orphansWithout(wall.id);
      }
      final w = Stopwatch()..start();
      const n = 50;
      for (var k = 0; k < n; k++) {
        s.add(top);
        s.remove(top.id);
        s.orphansWithout(wall.id);
        s.remove(wall.id);
        s.add(wall);
      }
      w.stop();
      final perChange = w.elapsedMicroseconds / (n * 5) / 1000;
      // ignore: avoid_print
      print('apoyo: ${perChange.toStringAsFixed(3)} ms por cambio');
      expect(perChange, lessThan(2));
      expect(ps.every((p) => s.supported(p.id)), isTrue);
    });

    test('el techo apoya en el tope de las paredes de su nivel', () {
      // El faldón de la celda (0, 0), nivel 0, se dibuja sobre el tope de
      // las paredes del nivel 0: sube sin perder.
      final wall = edgeX(Pieces.pared, 0, 0, 0);
      final roof = cell(Pieces.techo, 0, 0, 0);
      final s = BuildSupport([wall, roof], flat);
      expect(s.of(roof.id), closeTo(1 - BuildSupport.upLoss, 1e-9));
      // Sin pared, el techo en el aire no tiene apoyo.
      expect(BuildSupport([roof], (x, z) => -3).supported(roof.id), isFalse);
      // El hastial ofrece su tope como una pared.
      final gable = edgeX(Pieces.hastial, 0, 0, 0);
      final g = BuildSupport([gable, roof], flat);
      expect(g.of(roof.id), closeTo(1 - BuildSupport.upLoss, 1e-9));
    });

    test('ámbar al borde del voladizo', () {
      // Madera: 0,98 / 0,65 / 0,31 → solo la 3.ª va ámbar.
      expect(BuildState.weakSupport(Pieces.suelo, 0.98), isFalse);
      expect(BuildState.weakSupport(Pieces.suelo, 0.98 - 1 / 3), isFalse);
      expect(BuildState.weakSupport(Pieces.suelo, 0.98 - 2 / 3), isTrue);
      // Lo firme (en el suelo, sobre una pared) no; sin apoyo tampoco.
      expect(BuildState.weakSupport(Pieces.paredPiedra, 1), isFalse);
      expect(BuildState.weakSupport(Pieces.sueloPiedra, 0.98), isFalse);
      expect(BuildState.weakSupport(Pieces.suelo, 0), isFalse);
      // Techo (voladizo 2): el 2.º faldón de costado va ámbar.
      expect(BuildState.weakSupport(Pieces.techo, 0.98 - 1 / 2), isTrue);
    });

    test('casa de fondo 3 con techo de 45° y cumbrera: todo apoyado', () {
      // Paredes de 3 × 3 celdas, hastiales de 45° en los costados del
      // piso de arriba, faldones de 45° en j = 0 y j = 2 (enfrentados) y
      // la cumbrera en j = 1.
      final ps = <PieceRecord>[
        for (var i = 0; i < 3; i++) ...[
          edgeX(Pieces.pared, i, 0, 0),
          edgeX(Pieces.pared, i, 3, 0),
        ],
        for (var j = 0; j < 3; j++) ...[
          edgeZ(Pieces.pared, 0, j, 0),
          edgeZ(Pieces.pared, 3, j, 0),
          edgeZ(Pieces.hastial45, 0, j, 1),
          edgeZ(Pieces.hastial45, 3, j, 1),
        ],
        for (var i = 0; i < 3; i++) ...[
          cell(Pieces.faldon45Tejas, i, 0, 0),
          rec(Pieces.faldon45Tejas, (i + 0.5) * c, 2.5 * c, 0, math.pi),
          cell(Pieces.cumbrera45Tejas, i, 1, 0),
        ],
      ];
      final s = BuildSupport(ps, flat);
      expect(ps.where((p) => !s.supported(p.id)).map((p) => p.type),
          isEmpty);
    });

    test('las piezas de la etapa 2 existen y se pisa el faldón de 45°', () {
      for (final id in [
        ...Pieces.steepRoofs,
        Pieces.cumbreraTablas,
        Pieces.cumbreraTejas,
        Pieces.cumbrera45Tablas,
        Pieces.cumbrera45Tejas,
        Pieces.hastial45,
        Pieces.hastial45Ladrillo,
      ]) {
        expect(Pieces.of(id), isNotNull, reason: id);
      }
      const a = (id: 1, x: 0.35, z: 0.35, h: 0.0, yaw: 0.0,
          shape: WalkShape.roof45);
      const b = (id: 2, x: 0.35, z: 0.35, h: 0.0, yaw: 0.0,
          shape: WalkShape.roof);
      // En el caballete (+z), el de 45° sube el doble que el de 26°.
      final steep = WalkSurfaces.topOf(a, 0.35, 0.69)!;
      final low = WalkSurfaces.topOf(b, 0.35, 0.69)!;
      expect(steep - l, closeTo(0.47 * 1.75 + 0.01 * 1.75, 0.03));
      expect(steep - l, greaterThan(1.8 * (low - l)));
    });

    test('pared diagonal: va de esquina a esquina y apoya en ellas', () {
      final d = Pieces.of(Pieces.paredDiagonal)!;
      final aim = (x: 0.3, h: 0.0, z: 0.3, nx: 0.0, ny: 1.0, nz: 0.0,
          ground: true);
      final a = BuildGrid.place(d, aim, 0, grid: true, groundAt: flat);
      expect(a.yaw, closeTo(math.pi / 4, 1e-9));
      expect(a.x, closeTo(0.5 * c, 1e-9));
      final b = BuildGrid.place(d, aim, math.pi / 2, grid: true,
          groundAt: flat);
      expect(b.yaw, closeTo(3 * math.pi / 4, 1e-9));
      expect(a.slot, b.slot); // una por celda y nivel
      // En el aire, sobre los postes de sus dos esquinas: con apoyo; con
      // postes en las otras dos esquinas, sin.
      double deep(double x, double z) => -5;
      final up = rec(Pieces.paredDiagonal, 0.5 * c, 0.5 * c, l, math.pi / 4);
      final posts = [
        for (final (i, j) in [(0, 0), (1, 1)])
          rec(Pieces.poste, i * c, j * c, 0, 0),
      ];
      final grounded = BuildSupport(
          posts, (x, z) => x < 0.01 && z < 0.01 ? 0 : -5);
      expect(grounded.candidate(up), greaterThan(0));
      final other = [
        for (final (i, j) in [(1, 0), (0, 1)])
          rec(Pieces.poste, i * c, j * c, 0, 0),
      ];
      expect(BuildSupport(other, flat).candidate(up), 0);
      expect(BuildSupport(posts, deep).candidate(up), 0);
      // Choca a lo largo de la diagonal: 2 cápsulas (como una pared).
      final base = BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), 'A');
      final solids = PieceRecords.solids(base, [up]);
      expect(solids.length, 2 * Obstacle.stride);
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

    test('las obras de la foto de v3: pilares en la ladera y el balcón', () {
      List<PieceRecord> recs(Iterable<PlanPiece> ps, double h0) {
        var id = 1;
        return [
          for (final p in ps)
            PieceRecord(id: id++, base: 1, type: p.type, x: p.x, z: p.z,
                h: p.h + h0, yaw: p.yaw, author: 'a', born: 0),
        ];
      }

      // Ladera: baja 0,4 u por celda hacia +x; la casa se asienta arriba.
      double slope(double x, double z) => -0.4 * x / c;
      final house = recs(ObraProbe.pillarHouse.placed(0, 0, 0, 0), 0);
      final s = BuildSupport(house, slope);
      expect(house.where((p) => !s.supported(p.id)), isEmpty);

      final steep = recs(ObraProbe.steepHouse.placed(0, 0, 0, 0), 0);
      final st = BuildSupport(steep, flat);
      expect(steep.where((p) => !st.supported(p.id)).map((p) => p.type),
          isEmpty);
      // Nada comparte lugar (la grilla lo impediría al construir).
      final slots = [for (final p in steep) p.slot].whereType<String>();
      expect(slots.toSet().length, slots.length);

      // En la ladera, el asiento de los planos v3 no dice «muy
      // desnivelado» (sin piso a ras no hay cimiento: decide el apoyo).
      for (final bp in [ObraProbe.pillarHouse, ObraProbe.balcony]) {
        final seat = PlanSeat.seat(bp, 0, 0, 0, slope);
        expect(seat.why, isNull, reason: bp.id);
        final placed = recs(seat.pieces, 0);
        final ss = BuildSupport(placed, slope);
        expect(placed.where((p) => !ss.supported(p.id)).map((p) => p.type),
            isEmpty, reason: bp.id);
      }

      final deck = recs(ObraProbe.balcony.placed(0, 0, 0, 0), 0);
      final t = BuildSupport(deck, flat);
      expect(deck.where((p) => !t.supported(p.id)), isEmpty);
      // La 4.ª celda hacia afuera (j = 4) no tiene apoyo.
      expect(t.candidate(cell(Pieces.suelo, 1, 4, 1)), lessThanOrEqualTo(0));
    });

    test('el pilar es una pieza que baja justo hasta el terreno', () {
      // Ladera: el asiento pone a cada pilar lo que le falta hasta el
      // suelo; la máscara lo guarda y la malla llega ahí, con su basa.
      double slope(double x, double z) => -0.4 * x / c;
      final seat = PlanSeat.seat(ObraProbe.pillarHouse, 0, 0, 0, slope);
      var n = 0;
      for (final (i, p) in seat.pieces.indexed) {
        if (p.type != Pieces.pilarPiedra) continue;
        n++;
        final m = seat.masks[i]!;
        expect(PieceMasks.valid(p.type, m), isTrue);
        expect(PillarDepth.depthOf(m),
            closeTo(p.h - slope(p.x, p.z), PillarDepth.step / 2 + 1e-9));
        final mesh = WallHoleMeshes.build(p.type, m);
        var low = double.infinity;
        for (var k = 1; k < mesh.positions.length; k += 3) {
          low = math.min(low, mesh.positions[k]);
        }
        // La basa, un poco hundida bajo el terreno (y no más de 0,1).
        expect(-low - PillarDepth.depthOf(m), inInclusiveRange(0.0, 0.1));
      }
      expect(n, 16);
      // Las vigas no pisan el borde de una pared.
      final slots = [
        for (final p in seat.pieces) rec(p.type, p.x, p.z, p.h, p.yaw).slot,
      ].whereType<String>();
      expect(slots.toSet().length, slots.length);
      // Solo el pilar lleva esa máscara; una pared no la acepta como hueco
      // fuera de regla, y la de antes (0) baja lo máximo.
      expect(PieceMasks.variant(Pieces.pilarPiedra, 0), isFalse);
      expect(PillarDepth.depthOf(0), PillarDepth.max);
      expect(PillarDepth.maskFor(99), PillarDepth.maskFor(PillarDepth.max));
      // El anfitrión guarda la máscara del pilar al construirlo.
      final host = BuildState();
      final authority = BuildAuthority(host, campfireAt: (_) => null);
      final at = Vector3(4000, 11000, 5000).normalized() * 12500.0;
      final out = authority.handle({
        'k': 'construir',
        'fb': {'c': buildVecJson(at), 'u': buildVecJson(at.normalized())},
        'o': Pieces.pilarPiedra,
        'x': c,
        'z': c,
        'h': 0.0,
        'g': 0.0,
        'm': PillarDepth.maskFor(0.5),
        'inv': Pieces.of(Pieces.pilarPiedra)!.cost,
        'cofres': const <String, Object>{},
        'j': '1',
      }, 100);
      for (final e in out) {
        host.apply(e, me: '1');
      }
      final pillar = host.pieces.values.single;
      expect(PillarDepth.depthOf(pillar.mask), closeTo(0.5, 0.011));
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
