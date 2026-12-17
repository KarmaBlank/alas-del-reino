import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/piece_meshes.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:flutter_test/flutter_test.dart';

/// `construccion.md` §14 («cada pieza tiene triángulos y entra en su
/// celda») y §15 (piezas con el estilo del mundo).
void main() {
  test('cada pieza: triángulos, normales hacia afuera y en su lugar', () {
    const c = BaseRules.cell;
    for (final def in Pieces.all) {
      final m = PieceMeshes.build(def.id);
      final tris = m.indices.length ~/ 3;
      // ignore: avoid_print
      print('${def.id}: $tris triángulos');
      expect(tris, greaterThan(10), reason: def.id);
      expect(tris, lessThanOrEqualTo(1500), reason: def.id);
      var minX = double.infinity, maxX = -double.infinity;
      var minZ = double.infinity, maxZ = -double.infinity;
      var maxY = -double.infinity;
      for (var i = 0; i < m.positions.length ~/ 3; i++) {
        final p = m.position(i);
        minX = math.min(minX, p.x);
        maxX = math.max(maxX, p.x);
        minZ = math.min(minZ, p.z);
        maxZ = math.max(maxZ, p.z);
        maxY = math.max(maxY, p.y);
        expect(m.normal(i).length, closeTo(1, 1e-3), reason: def.id);
      }
      // Bordes y celdas: no se salen de su celda (más el alero del techo
      // y la mitad de un poste en las puntas).
      if (def.snap == Snap.edge || def.snap == Snap.cell) {
        // Medidas de modelo agrandadas con la pieza (§3.1).
        final slack = 0.1 * def.scale;
        // La pared diagonal (v3) va a lo largo de x de esquina a esquina:
        // mide la diagonal de la celda y se gira 45° al ponerla.
        final half = def.layer == CellLayer.diagonal && def.snap == Snap.cell
            ? c / 2 * math.sqrt2
            : c / 2;
        expect(minX, greaterThanOrEqualTo(-half - slack), reason: def.id);
        expect(maxX, lessThanOrEqualTo(half + slack), reason: def.id);
        // La hoja de la puerta queda entreabierta hacia adentro (0,14 de
        // modelo; la redonda, de radio 0,16, hasta 0,17).
        final depth = def.snap == Snap.edge ? 0.18 * def.scale : c / 2 + slack;
        expect(minZ, greaterThanOrEqualTo(-depth), reason: def.id);
        expect(maxZ, lessThanOrEqualTo(depth), reason: def.id);
      }
      if (def.id == Pieces.hastial) {
        // Sube hasta debajo del caballete de la paja.
        expect(maxY, greaterThan(BaseRules.wallHeight + 0.2 * def.scale));
        expect(maxY, lessThan(BaseRules.wallHeight + 0.3 * def.scale));
      }
    }
  });

  test('LOD lejano: ≤ 12 triángulos, normales de 1 (construccion.md §13)',
      () {
    for (final def in Pieces.all) {
      final m = PieceMeshes.lod(def.id);
      expect(m.triangleCount, inInclusiveRange(8, 12), reason: def.id);
      for (var i = 0; i < m.vertexCount; i++) {
        expect(m.normal(i).length, closeTo(1, 1e-3), reason: def.id);
      }
    }
  });

  test('las piezas de borde se dan vuelta con R, en el mismo lugar', () {
    final wall = Pieces.of(Pieces.puerta)!;
    final a = GridSnap.snap(wall, 0.41, 0.2, 0);
    final b = GridSnap.snap(wall, 0.41, 0.2, wall.yawStep);
    final back = GridSnap.snap(wall, 0.41, 0.2, 2 * wall.yawStep);
    expect(b.slot, a.slot);
    expect(b.x, a.x);
    expect(b.z, a.z);
    expect((b.yaw - a.yaw).abs(), closeTo(math.pi, 1e-9));
    expect(back.yaw, closeTo(a.yaw, 1e-9));
    // Lo guardado vuelve igual: el giro ya encajado da el mismo encaje.
    expect(GridSnap.snap(wall, b.x, b.z, b.yaw).yaw, closeTo(b.yaw, 1e-9));
    expect(GridSnap.snap(wall, a.x, a.z, a.yaw).yaw, closeTo(a.yaw, 1e-9));
  });

  test('el hastial queda bajo el faldón del techo que cierra', () {
    // Marco plano: este = x, arriba = y, norte = este × arriba = z. Una
    // pieza con giro g lleva su x local a dir(g) y su z local a
    // dir(g) × arriba (`piece_records.dart`).
    const c = BaseRules.cell, h = BaseRules.wallHeight;
    // Techo en la celda (0, 0), giro 0: sube hacia el norte (z = c).
    final roof = PieceMeshes.build(Pieces.techo);
    // La cara de arriba del faldón es una recta de la punta del alero al
    // caballete (la viga del caballete sobresale 0,035 u).
    var zMin = double.infinity, yMax = -double.infinity;
    for (var i = 0; i < roof.positions.length ~/ 3; i++) {
      zMin = math.min(zMin, roof.position(i).z);
      yMax = math.max(yMax, roof.position(i).y);
    }
    var yEave = -double.infinity;
    for (var i = 0; i < roof.positions.length ~/ 3; i++) {
      final p = roof.position(i);
      if (p.z < zMin + 0.025) yEave = math.max(yEave, p.y);
    }
    final yRidge = yMax - 0.035;
    double roofTop(double worldZ) {
      final z = worldZ - c / 2;
      final t = ((z - zMin) / (c / 2 - zMin)).clamp(0.0, 1.0);
      return yEave + (yRidge - yEave) * t;
    }

    // Hastial en el borde oeste de esa celda (x = 0), giro 90°: su x
    // local va al norte.
    final gable = PieceMeshes.build(Pieces.hastial);
    var checked = 0;
    for (var i = 0; i < gable.positions.length ~/ 3; i++) {
      final p = gable.position(i);
      if (p.y < h + 0.02) continue;
      final worldZ = c / 2 + p.x;
      if (worldZ < 0 || worldZ > c) continue;
      expect(
        p.y,
        lessThanOrEqualTo(roofTop(worldZ) + 0.01),
        reason: 'vértice $i a z $worldZ',
      );
      checked++;
    }
    expect(checked, greaterThan(10));
  });
}