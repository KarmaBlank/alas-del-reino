import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/obra_probe.dart';
import 'package:alas_del_reino/features/building/data/piece_meshes.dart';
import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/data/wall_hole_meshes.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/build_support.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/walk_surfaces.dart';
import 'package:alas_del_reino/features/building/domain/wall_holes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Etapa 2b del kit (`construccion_v3.md` §2.1, §2.2): esquinas de techo,
/// vigas diagonales, marcos como piezas y troncos, sillar y adobe.
void main() {
  const c = BaseRules.cell, l = BaseRules.wallHeight;
  var next = 1;
  PieceRecord rec(String type, double x, double z, double h,
          [double yaw = 0]) =>
      PieceRecord(id: next++, base: 1, type: type, x: x, z: z, h: h,
          yaw: yaw, author: '', born: 0);

  const kit = [
    ...['esquina_ext_tablas', 'esquina_ext_tejas', 'esquina_int_tablas'],
    ...['esquina_int_tejas', 'esquina_ext45_tablas', 'esquina_ext45_tejas'],
    ...['esquina_int45_tablas', 'esquina_int45_tejas'],
    Pieces.vigaDiagonal,
    Pieces.vigaDiagonal45,
    Pieces.paredTroncos,
    Pieces.mediaParedTroncos,
    Pieces.hastialTroncos,
    Pieces.posteTroncos,
    Pieces.vigaTroncos,
    Pieces.hastialSillar,
    Pieces.mediaParedAdobe,
    Pieces.hastialAdobe,
    Pieces.marcoPuertaPiedra,
    Pieces.marcoPuertaLadrillo,
    Pieces.marcoPuertaAdobe,
    Pieces.marcoPuertaSillar,
    Pieces.marcoPuertaTroncos,
    Pieces.marcoVentanaPiedra,
    Pieces.marcoVentanaLadrillo,
    Pieces.marcoVentanaAdobe,
    Pieces.marcoVentanaSillar,
    Pieces.marcoVentanaTroncos,
  ];

  test('cada pieza nueva está en el catálogo y tiene malla', () {
    for (final id in kit) {
      final d = Pieces.of(id);
      expect(d, isNotNull, reason: id);
      final m = PieceMeshes.model(id);
      expect(m.indices.length ~/ 3, greaterThan(10), reason: id);
      for (final v in m.positions) {
        expect(v.isFinite, isTrue, reason: id);
      }
    }
    expect(Pieces.roofCorners.length, 8);
    expect(Pieces.frames.length, 10);
  });

  group('esquinas de techo', () {
    WalkPiece walk(String id, [double yaw = 0]) => (
          id: 1,
          x: 0.5 * c,
          z: 0.5 * c,
          h: 0,
          yaw: yaw,
          shape: Pieces.of(id)!.walk,
        );

    test('la exterior empalma con los faldones de sus dos lados', () {
      for (final (corner, slope) in [
        (Pieces.esquinaExtTejas, Pieces.techoTejas),
        (Pieces.esquinaExt45Tejas, Pieces.faldon45Tejas),
      ]) {
        final p = walk(corner);
        final f = walk(slope);
        // El borde +x: ahí sigue un faldón que sube en z.
        for (final dz in [-0.3, 0.0, 0.3]) {
          final x = c - 1e-6, z = 0.5 * c + dz;
          expect(WalkSurfaces.topOf(p, x, z),
              closeTo(WalkSurfaces.topOf(f, x, z)!, 1e-9),
              reason: '$corner en +x');
        }
        // El borde +z, con el faldón girado (sube en x).
        final g = (
          id: 2,
          x: 0.5 * c,
          z: 0.5 * c,
          h: 0.0,
          yaw: -math.pi / 2,
          shape: f.shape,
        );
        for (final dx in [-0.3, 0.0, 0.3]) {
          final x = 0.5 * c + dx, z = c - 1e-6;
          expect(WalkSurfaces.topOf(p, x, z),
              closeTo(WalkSurfaces.topOf(g, x, z)!, 1e-6),
              reason: '$corner en +z');
        }
        // El alero: la esquina −x −z es lo más bajo; +x +z, lo más alto.
        final low = WalkSurfaces.topOf(p, 0.01, 0.01)!;
        final high = WalkSurfaces.topOf(p, c - 0.01, c - 0.01)!;
        expect(high, greaterThan(low));
      }
    });

    test('la interior baja solo en su esquina', () {
      final p = walk(Pieces.esquinaIntTejas);
      final corner = WalkSurfaces.topOf(p, 0.01, 0.01)!;
      final sideX = WalkSurfaces.topOf(p, c - 0.01, 0.01)!;
      final sideZ = WalkSurfaces.topOf(p, 0.01, c - 0.01)!;
      expect(sideX, greaterThan(corner + 0.2));
      expect(sideZ, closeTo(sideX, 1e-9));
      // Más alta que la exterior en el medio (una limahoya, no una lima).
      final out = walk(Pieces.esquinaExtTejas);
      expect(WalkSurfaces.topOf(p, 0.6 * c, 0.3 * c)!,
          greaterThan(WalkSurfaces.topOf(out, 0.6 * c, 0.3 * c)!));
    });

    test('van en la capa de techo y se apoyan en la pared como un faldón', () {
      final wall = rec(Pieces.pared, 0.5 * c, 0, 0);
      final corner = rec(Pieces.esquinaExtTejas, 0.5 * c, 0.5 * c, 0);
      final s = BuildSupport([wall, corner], (_, _) => 0);
      expect(s.supported(corner.id), isTrue);
      expect(Pieces.of(Pieces.esquinaInt45Tablas)!.layer, CellLayer.roof);
    });
  });

  test('la viga diagonal va sobre la pared, un nivel arriba', () {
    final wall = rec(Pieces.pared, c, 0.5 * c, 0, math.pi / 2);
    final rafter = rec(Pieces.vigaDiagonal, c, 0.5 * c, l, math.pi / 2);
    expect(rafter.slot, isNot(wall.slot));
    final s = BuildSupport([wall, rafter], (_, _) => 0);
    expect(s.supported(rafter.id), isTrue);
    // No choca con el viajero: va arriba, bajo el techo.
    expect(Pieces.of(Pieces.vigaDiagonal45)!.solid, isFalse);
  });

  group('marcos', () {
    test('el hueco vale en su pared y la puerta abre como la de madera', () {
      for (final e in Pieces.frames.entries) {
        final mask = e.value.door
            ? WallHoleMeshes.doorMask
            : WallHoleMeshes.windowMask;
        expect(WallHoles.why(e.value.wall, mask), isNull, reason: e.key);
        final d = Pieces.of(e.key)!;
        expect(d.category, PieceCategory.openings);
        if (e.value.door) {
          expect(d.use, PieceUse.door, reason: e.key);
          expect(PieceRecords.leafIds, contains(e.key));
        } else {
          expect(d.cost['vidrio'], 1, reason: e.key);
        }
      }
      // La ventana lleva vidrio en su hueco.
      expect(WallHoles.glass(WallHoleMeshes.windowMask),
          WallHoles.holes(WallHoleMeshes.windowMask));
    });

    test('el marco de puerta deja pasar abierto y tapa cerrado', () {
      final b = BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), 'A');
      final door = rec(Pieces.marcoPuertaPiedra, 0.5 * c, 0, 0);
      final shut = PieceRecords.solids(b, [door]);
      final open = PieceRecords.solids(b, [door], open: {door.id});
      expect(shut.length, greaterThan(open.length));
    });
  });

  test('troncos, sillar y adobe: muros que se abren y apoyos', () {
    for (final id in [
      Pieces.paredTroncos,
      Pieces.mediaParedTroncos,
      Pieces.mediaParedAdobe,
    ]) {
      expect(WallHoles.canHole(id), isTrue, reason: id);
    }
    expect(WallHoles.rowsOf(Pieces.mediaParedTroncos), 2);
    // La viga de tronco sostiene un piso como la de madera.
    final post = rec(Pieces.posteTroncos, 0, 0, 0);
    final post2 = rec(Pieces.posteTroncos, c, 0, 0);
    final beam = rec(Pieces.vigaTroncos, 0.5 * c, 0, l);
    final s = BuildSupport([post, post2, beam], (_, _) => 0);
    expect(s.supported(beam.id), isTrue);
  });

  test('la cabaña de la prueba (v3_kit) se asienta entera, sin choques', () {
    for (final ground in [
      (double x, double z) => 0.0,
      (double x, double z) => -x * 0.08 + z * 0.05,
    ]) {
      final seat = PlanSeat.seat(ObraProbe.kitCabin, 0, 0, 0, ground);
      expect(seat.why, isNull);
      expect(PlanSeat.looseOf(seat, ground), isEmpty);
      var id = 0;
      final slots = {
        for (final p in seat.pieces)
          PieceRecord(id: id++, base: 1, type: p.type, x: p.x, z: p.z,
                  h: p.h, yaw: p.yaw, author: '', born: 0)
              .slot,
      };
      expect(slots.length, seat.pieces.length);
    }
  });
}
