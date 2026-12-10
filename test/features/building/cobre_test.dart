import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/piece_meshes.dart';
import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las piezas de cobre (`construccion.md` §5.4): el farol alumbra como el
/// de madera y la veleta apunta de donde viene el viento.
void main() {
  test('el farol y la veleta de cobre: costo, uso y malla', () {
    final farol = Pieces.of(Pieces.farolCobre)!;
    expect(farol.cost, {'lingote_cobre': 1, 'vidrio': 1, 'resina': 1});
    expect(farol.use, PieceUse.lantern);
    expect(farol.category, PieceCategory.furniture);
    final veleta = Pieces.of(Pieces.veletaCobre)!;
    expect(veleta.cost, {'lingote_cobre': 2, 'palo': 2});
    expect(veleta.category, PieceCategory.furniture);
    for (final p in [farol, veleta]) {
      expect(p.solid, isFalse);
      for (final id in p.cost.keys) {
        expect(Items.isKnown(id), isTrue, reason: id);
      }
      expect(PieceMeshes.build(p.id).indices, isNotEmpty);
    }
    // La flecha va aparte, como la hoja de una puerta.
    expect(PieceRecords.leafIds, contains(Pieces.veletaCobre));
    expect(PieceMeshes.doorLeaf(Pieces.veletaCobre).indices, isNotEmpty);
    final protos = {
      for (final id in PieceRecords.leafIds) PieceRecords.leafPrototype(id),
    };
    expect(protos.length, PieceRecords.leafIds.length);
  });

  test('la punta de la flecha mira de donde viene el viento', () {
    final up = Vector3(4000, 11000, 5000).normalized();
    final b = BuildBase(1, up * 12500.0, up, 'Robledal');
    for (final yaw in [0.0, 1.0, 2.5]) {
      final p = PieceRecord(id: 7, base: 1, type: Pieces.veletaCobre, x: 1.4,
          z: -2.1, h: 0, yaw: yaw, author: '1', born: 0, free: true);
      for (final k in [0, 1, 2, 3]) {
        // Un viento en el plano de la base.
        final a = k * math.pi / 2 + 0.3;
        final wind = b.frame.east * math.cos(a) + b.frame.north * math.sin(a);
        final angle = PieceRecords.vaneAngle(b, p, wind);
        final m = PieceRecords.matrix(b, p)
          ..multiply(PieceMeshes.vanePose(angle));
        final tip = (m.transformed3(Vector3(1, PieceMeshes.vaneHeight, 0)) -
                m.transformed3(Vector3(0, PieceMeshes.vaneHeight, 0)))
            .normalized();
        expect(tip.dot(-wind), closeTo(1, 1e-3), reason: 'yaw $yaw, $k');
      }
    }
  });
}
