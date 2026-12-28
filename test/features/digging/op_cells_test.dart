import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/op_cells.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `rendimiento.md` §10.8: preguntar por la celda propia da lo mismo, bit a
/// bit, que revisar todas las operaciones del trozo.
void main() {
  const radius = 12500.0;

  DigOp op(math.Random r, Vector3 c, double base) {
    double j(double a) => (r.nextDouble() * 2 - 1) * a;
    final p = c + Vector3(j(5), j(5), j(5));
    return switch (r.nextInt(6)) {
      0 => DigOp.add(p, DigMaterial.values[1 + r.nextInt(3)]),
      1 => DigOp.flat(p, base + j(1)),
      2 => DigOp.flat(p, base + j(1), fill: false),
      3 => DigOp.dig(p),
      _ => DigOp.carve(p),
    };
  }

  test('misma densidad y mismo material en 60 000 puntos', () {
    final caves = CaveField.of(7, radius);
    var zeros = 0, asked = 0;
    for (var seed = 0; seed < 12; seed++) {
      final r = math.Random(seed);
      double j(double a) => (r.nextDouble() * 2 - 1) * a;
      final dir = Vector3(j(1), j(1), j(1) + 0.01)..normalize();
      final base = radius + 30, c = dir * base;
      final ops = [for (var i = 0; i < 20 + 40 * seed; i++) op(r, c, base)];
      final cells = OpCells(ops);
      for (var i = 0; i < 5000; i++) {
        final p = c + Vector3(j(7), j(7), j(7));
        final own = cells.at(p.x, p.y, p.z);
        asked++;
        if (own.isEmpty) zeros++;
        expect(
          DigOps.densityWith(base, p.x, p.y, p.z, own, caves: caves),
          DigOps.densityWith(base, p.x, p.y, p.z, ops, caves: caves),
        );
        ({DigMaterial m, bool added, double dug}) mat(List<DigOp> l) =>
            DigOps.materialWith(p.x, p.y, p.z, base, l,
                (d) => d < 2 ? DigMaterial.soil : DigMaterial.stone,
                DigMaterial.soil);
        expect(mat(own), mat(ops));
      }
    }
    // ignore: avoid_print
    print('celdas en cero: ${100 * zeros ~/ asked} %');
  });

  test('un golpe cambia solo los trozos que toca', () {
    final ops = DigOps(radius);
    final a = Vector3(1, 0.1, 0.2)..normalize();
    final b = Vector3(0.1, 1, 0.2)..normalize();
    ops.push(DigOp.carve(a * radius));
    final v = ops.version;
    expect(ops.changedSince(v), isEmpty);
    ops.push(DigOp.carve(b * radius));
    final changed = ops.changedSince(v)!;
    expect(changed, contains(VoxelGrid.chunkOfColumn(VoxelGrid.columnAt(b))));
    expect(changed,
        isNot(contains(VoxelGrid.chunkOfColumn(VoxelGrid.columnAt(a)))));
    ops.clear();
    expect(ops.changedSince(v), isNull);
  });

  test('pendientes y confirmadas: ningún trozo queda con datos viejos', () {
    final r = math.Random(3);
    final ops = DigOps(radius);
    final kept = <int, List<DigOp>>{};
    final chunks = <int>{};
    var seen = ops.version, n = 0;
    for (var i = 0; i < 400; i++) {
      final d = Vector3(1, r.nextDouble() * 0.004, r.nextDouble() * 0.004)
        ..normalize();
      final o = DigOp.carve(d * radius);
      chunks.addAll(ops.touched(o));
      switch (r.nextInt(4)) {
        case 0:
          ops.pushPending('p$i', o);
        case 1 when ops.pendingCount > 0:
          ops.confirm(n++, o, id: 'p${i - 1}');
        case 2:
          ops.confirm(n++, o);
        default:
          ops.push(o);
          n = ops.length;
      }
      n = ops.length;
      final changed = ops.changedSince(seen);
      seen = ops.version;
      changed == null ? kept.clear() : changed.forEach(kept.remove);
      for (final k in chunks) {
        expect(kept[k] ??= ops.opsFor(k), ops.opsFor(k));
      }
    }
  });
}
