import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Aplanar al nivel en una ladera (`picar.md` §1.1), en un planeta de
/// juguete: el suelo natural sube en x con [slope] (en local, y arriba,
/// cerca del polo de un planeta de radio 12 500).
void main() {
  const radius = 12500.0;
  // Suelo natural: radio en función de (x, z) cerca de (0, R, 0).
  double baseAt(Vector3 d, double slope) {
    final x = d.x / d.y * radius;
    return radius + x * math.tan(slope);
  }

  Vector3 point(double x, double z, double r) =>
      Vector3(x, radius, z).normalized() * r;

  double density(Vector3 p, double slope, List<DigOp> ops) =>
      DigOps.densityWith(baseAt(p.normalized(), slope), p.x, p.y, p.z, ops);

  double surface(double x, double z, double slope, List<DigOp> ops) {
    final d = Vector3(x, radius, z).normalized();
    final b = baseAt(d, slope);
    return DigOps.surfaceBelow(
        (r) => DigOps.densityWith(b, d.x * r, d.y * r, d.z * r, ops),
        b + 3.6,
        b - 3)!;
  }

  /// Nivela 4 × 4 u al nivel del centro como un jugador: tajos en una
  /// rejilla de 0,7 u sobre la superficie que se ve, primero lo alto
  /// (corta) y después lo bajo (rellena), pasadas hasta que queda plano.
  ({int taps, double cut, double fill, double dev}) level(double slope) {
    final ops = <DigOp>[];
    final plane = surface(0, 0, slope, ops);
    var taps = 0;
    var cut = 0.0, fill = 0.0;
    var dev = 0.0;
    for (var pass = 0; pass < 4; pass++) {
      final spots = <(double, double)>[
        for (var i = -3; i <= 3; i++)
          for (var j = -3; j <= 3; j++) (i * 0.7, j * 0.7),
      ]..sort((a, b) => b.$1.compareTo(a.$1));
      for (final (x, z) in spots) {
        final s = surface(x, z, slope, ops);
        if ((s - plane).abs() < 0.02) continue;
        final op = DigOp.flat(point(x, z, s), plane);
        final e = DigOps.exchange(op, (p) => density(p, slope, ops),
            (_) => DigMaterial.soil);
        cut += e.cut;
        fill += e.fill;
        ops.add(op);
        taps++;
      }
      dev = 0;
      for (var i = -8; i <= 8; i++) {
        for (var j = -8; j <= 8; j++) {
          final d = (surface(i * 0.25, j * 0.25, slope, ops) - plane).abs();
          dev = math.max(dev, d);
        }
      }
      if (dev < 0.03) break;
    }
    return (taps: taps, cut: cut, fill: fill, dev: dev);
  }

  test('una loma de 15° queda plana en 4 × 4 u y corta ≈ lo que rellena',
      () {
    final r = level(15 * math.pi / 180);
    // ignore: avoid_print
    print('15°: ${r.taps} tajos, corta ${r.cut.toStringAsFixed(2)} u³, '
        'rellena ${r.fill.toStringAsFixed(2)} u³, desnivel '
        '${r.dev.toStringAsFixed(3)} u');
    expect(r.dev, lessThan(0.05));
    expect(r.taps, lessThan(120));
    expect((r.cut - r.fill).abs(), lessThan(0.35 * r.cut));
  });

  test('solo cortar no sube el suelo', () {
    const slope = 0.25;
    final c = point(0, 0, baseAt(Vector3(0, 1, 0), slope));
    final op = DigOp.flat(c, c.length - 0.2, fill: false);
    expect(op.kind, DigOpKind.flatCut);
    final e = DigOps.exchange(
        op, (p) => density(p, slope, const []), (_) => DigMaterial.soil);
    expect(e.fill, 0);
    expect(e.cut, greaterThan(0));
    // El código se guarda y vuelve.
    expect(DigOp.fromList(op.toList()), op);
  });

  test('lo aplanado de una loma es tierra, y picar hondo vuelve a la piedra',
      () {
    const top = BiomePalette.hills;
    final flatTop = DigRules.flatTop(Biome.hills, top);
    expect(flatTop, DigMaterial.soil);
    DigMaterial nat(int d) => DigRules.layer(Biome.hills, top, d);
    const base = radius;
    // Aplanado 0,4 u más abajo del suelo natural.
    final op = DigOp.flat(Vector3(0, base, 0), base - 0.4);
    final just = DigOps.materialWith(
        0, base - 0.45, 0, base, [op], nat, flatTop);
    expect(just.m, DigMaterial.soil);
    final deep = DigOps.materialWith(
        0, base - 0.9, 0, base, [op], nat, flatTop);
    expect(deep.m, DigMaterial.stone);
    // Sin operaciones: pasto arriba, 2 de tierra, piedra.
    expect(nat(0), DigMaterial.sod);
    expect(nat(2), DigMaterial.soil);
    expect(nat(3), DigMaterial.stone);
  });

  test('la piedra del pico es la de la roca del terreno, no casi blanca', () {
    final (r, g, b) =
        DigRules.color(DigMaterial.stone, BiomePalette.hills);
    expect(math.max(r, math.max(g, b)), lessThan(0.25));
  });

  test('un pedazo suelto chico lejos del borde no se emite', () {
    // Dos pedazos: uno grande que toca el borde (celda 0) y un triángulo
    // suelto en el medio.
    const nc = 17;
    final cells = <int>[];
    final idx = <int>[];
    // Grande: una tira de 30 triángulos desde la celda 0.
    for (var k = 0; k < 32; k++) {
      cells.addAll([k % 16, 5]);
    }
    for (var k = 0; k < 30; k++) {
      idx.addAll([k, k + 1, k + 2]);
    }
    // Suelto: 3 vértices en la celda (8, 8).
    for (var k = 0; k < 3; k++) {
      cells.addAll([8, 8]);
    }
    idx.addAll([32, 33, 34]);
    dropLooseTriangles(idx, 35, cells, nc);
    expect(idx.length, 90);
    expect(idx.contains(33), isFalse);
  });
}
