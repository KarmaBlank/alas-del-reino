import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/building/data/fuse_swap.dart';
import 'package:alas_del_reino/features/building/data/obra_mesh.dart';
import 'package:alas_del_reino/features/building/data/piece_meshes.dart';
import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/data/wall_hole_meshes.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/wall_holes.dart';
import 'package:alas_del_reino/features/building/domain/wall_joints.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Paredes apiladas, sin faldón y el hueco sin parpadeo
/// (`construccion_v3.md` §2.4 y §5).
void main() {
  const lv = BuildGrid.level;
  var nextId = 1;
  PieceRecord pc(String t, double x, double z,
          {double h = 0, double yaw = 0}) =>
      PieceRecord(
        id: nextId++,
        base: 1,
        type: t,
        x: x,
        z: z,
        h: h,
        yaw: yaw,
        author: '',
        born: 0,
      );

  double minY(MeshArrays m) {
    var y = double.infinity;
    for (var i = 1; i < m.positions.length; i += 3) {
      y = math.min(y, m.positions[i]);
    }
    return y;
  }

  group('uniones', () {
    test('una pared sobre otra: la de abajo sin viga, la de arriba sin '
        'solera; las puntas, con su marco', () {
      final a = pc(Pieces.pared, 0, 0);
      final b = pc(Pieces.pared, 0, 0, h: lv);
      final c = pc(Pieces.pared, 0, 0, h: 2 * lv, yaw: math.pi);
      final j = WallJoints.of([a, b, c]);
      expect(j[a.id], WallJoints.above);
      expect(j[b.id], WallJoints.above | WallJoints.below);
      // Girada 180° es el mismo borde.
      expect(j[c.id], WallJoints.below);
    });

    test('al lado, más arriba o en otro borde no es unión', () {
      final a = pc(Pieces.pared, 0, 0);
      final side = pc(Pieces.pared, 0.7, 0, h: lv);
      final cross = pc(Pieces.pared, 0, 0, h: lv, yaw: math.pi / 2);
      final high = pc(Pieces.pared, 0, 0, h: 2 * lv);
      final fence = pc(Pieces.cerca, 0, 0, h: lv);
      expect(WallJoints.of([a, side, cross, high, fence]), isEmpty);
    });

    test('cuenta cualquier pared encima (piedra, ventana); la media pared '
        'mide medio nivel', () {
      final a = pc(Pieces.pared, 0, 0);
      final stone = pc(Pieces.paredPiedra, 0, 0, h: lv);
      final half = pc(Pieces.mediaPared, 1.4, 0);
      final onHalf = pc(Pieces.ventana, 1.4, 0, h: lv / 2);
      final j = WallJoints.of([a, stone, half, onHalf]);
      expect(j[a.id], WallJoints.above);
      // La de piedra no tiene marco: no está en la lista.
      expect(j.containsKey(stone.id), isFalse);
      expect(j[half.id], WallJoints.above);
      expect(j[onHalf.id], WallJoints.below);
    });

    test('la malla de la pared apilada pierde la viga y la solera', () {
      int n(int joints) =>
          PieceMeshes.model(Pieces.pared, joints: joints).vertexCount;
      final solo = n(0);
      final up = n(WallJoints.above), down = n(WallJoints.below);
      final mid = n(WallJoints.above | WallJoints.below);
      // Cada caja (viga o solera) son sus vértices menos.
      expect(up, lessThan(solo));
      expect(down, lessThan(solo));
      expect(mid, solo - (solo - up) - (solo - down));
      // La de arriba no tiene nada más alto que sus tablas y postes, ni la
      // de abajo nada bajo su pie.
      expect(minY(PieceMeshes.model(Pieces.pared, joints: WallJoints.below)),
          greaterThan(-0.005));
    });

    test('la malla unida usa la pared con su unión (y con huecos también)',
        () {
      Float32List at(double h) => Float32List.fromList(
          (Matrix4.identity()..setTranslationRaw(0, h, 0)).storage);
      final plain = ObraMeshes.fuse([FusePart(Pieces.pared, 0, at(0))]);
      final joined = ObraMeshes.fuse([
        FusePart(Pieces.pared, 0, at(0), joints: WallJoints.above),
      ]);
      final want = WallHoleMeshes.build(Pieces.pared, 0,
          joints: WallJoints.above);
      expect(joined.plainNear!.vertexCount, want.vertexCount);
      expect(joined.plainNear!.vertexCount,
          isNot(plain.plainNear!.vertexCount));
      // De lejos también la suya (como una variante de hueco).
      expect(joined.plainFar!.vertexCount, want.vertexCount);
      final hole = WallHoles.bit(1, 1);
      final holed = ObraMeshes.fuse([
        FusePart(Pieces.pared, hole, at(0), joints: WallJoints.below),
      ]);
      expect(holed.plainNear!.vertexCount,
          WallHoleMeshes.build(Pieces.pared, hole, joints: WallJoints.below)
              .vertexCount);
      // Una pieza sin marco ignora la unión.
      final stone = ObraMeshes.fuse([
        FusePart(Pieces.paredPiedra, 0, at(0), joints: WallJoints.above),
      ]);
      expect(stone.stoneNear!.vertexCount,
          PieceMeshes.build(Pieces.paredPiedra).vertexCount);
    });
  });

  group('sin faldón', () {
    test('ninguna pared, ventana ni puerta baja de su pie', () {
      final ids = {
        ...WallHoles.holeable,
        ...Pieces.frames.keys,
        Pieces.ventana,
        Pieces.puerta,
        Pieces.hastial,
        Pieces.hastialLadrillo,
        Pieces.hastialTroncos,
        Pieces.hastialSillar,
        Pieces.hastialAdobe,
        Pieces.ventanaSillar,
        Pieces.ventanaLadrillo,
        Pieces.ventanaRedonda,
        Pieces.puertaRedonda,
        Pieces.arco,
      };
      for (final id in ids) {
        // Antes −0,15 (el faldón); los troncos redondos asoman 6 mm.
        expect(minY(PieceMeshes.model(id)), greaterThan(-0.02),
            reason: id);
      }
      // Los pisos sí conservan el suyo (no es este pedido).
      expect(minY(PieceMeshes.model(Pieces.suelo)), lessThan(-0.1));
    });

    test('casa de dos pisos sin entrepiso: la pared sobre la puerta no tapa '
        'el vano hasta el suelo', () {
      final base = BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), '');
      final f = base.frame;
      final door = pc(Pieces.puerta, 0, 0);
      final pieces = [
        door,
        pc(Pieces.pared, 0, 0, h: lv),
        pc(Pieces.pared, 0.7, 0),
        pc(Pieces.pared, 0.7, 0, h: lv),
        pc(Pieces.pared, -0.7, 0),
        pc(Pieces.pared, -0.7, 0, h: lv),
      ];
      final solids = SceneryObstacles()
        ..put(
            'obra',
            PieceRecords.solids(base, pieces,
                open: {door.id}, groundAt: (x, z) => 0));
      // En medio del vano, a la altura del pecho y a la de las rodillas.
      for (final y in [0.2, 0.5]) {
        expect(solids.push(f.toWorld(0, 0, y), 0.08), isNull,
            reason: 'a $y u');
      }
      // La pared alta sigue chocando donde está.
      expect(solids.push(f.toWorld(0, 0, lv + 0.4), 0.08), isNotNull);
    });
  });

  group('hueco sin parpadeo', () {
    test('la versión de antes queda en la malla unida hasta que llega la '
        'nueva', () {
      expect(FuseSwap.of(baked: true, older: false, bakeable: true),
          FuseShow.fused);
      // X: otra máscara, la de antes en la malla unida: nada suelto.
      expect(FuseSwap.of(baked: false, older: true, bakeable: true),
          FuseShow.waitFused);
      // Recién puesta (nunca horneada): suelta.
      expect(FuseSwap.of(baked: false, older: false, bakeable: true),
          FuseShow.loose);
      // Elegida, animada o yéndose: suelta aunque esté horneada.
      expect(FuseSwap.of(baked: true, older: false, bakeable: false),
          FuseShow.loose);
      expect(FuseSwap.of(baked: false, older: true, bakeable: false),
          FuseShow.loose);
    });
  });
}
