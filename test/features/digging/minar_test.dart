import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Minar con el pico (`picar.md` §2, §3.1): cada golpe saca una esfera
/// entera, así un pozo ahonda lo mismo a cualquier hondura hasta la roca
/// dura (12 u, el fondo de las cuevas) y un túnel avanza. Suelo plano cerca del polo de un
/// planeta de radio 12 500.
void main() {
  const radius = 12500.0;

  Vector3 point(double x, double z, double r) =>
      Vector3(x, radius, z).normalized() * r;

  double density(Vector3 p, List<DigOp> ops) =>
      DigOps.densityWith(radius, p.x, p.y, p.z, ops);

  var calls = 0;
  double surface(double x, double z, List<DigOp> ops) {
    final d = Vector3(x, radius, z).normalized();
    return DigOps.surfaceBelow(
      (r) {
        calls++;
        return DigOps.densityWith(radius, d.x * r, d.y * r, d.z * r, ops);
      },
      radius + 3.6,
      radius - DigOps.maxDepth - 0.6,
    )!;
  }

  test('un pozo ahonda parejo hasta la roca dura, justo a 80 u', () {
    final ops = <DigOp>[];
    final steps = <double>[];
    double? hard;
    for (var k = 0; k < 400; k++) {
      final s = surface(0, 0, ops);
      final center = point(0, 0, s - 0.08);
      final op = DigOps.carveAt(center, radius);
      if (op == null) {
        hard = radius - s;
        break;
      }
      ops.add(op);
      steps.add(s - surface(0, 0, ops));
    }
    expect(hard, isNotNull);
    expect(hard!, closeTo(DigOps.maxDepth, 0.02));
    // Todos los golpes enteros ahondan ~0,33 u (antes: de 0,18 a 0,05).
    for (final d in steps.take(steps.length - 1)) {
      expect(d, closeTo(0.08 + DigOps.carveRadius, 0.02));
    }
    // La roca dura bajó de 12 a 80 u con las cuevas v2 (`cuevas_v2.md` §2).
    expect(DigOps.maxDepth, closeTo(80, 1e-9));
    expect(steps.length, lessThanOrEqualTo(250));
    // El suelo del pozo hondo se encuentra sin marchar de a 0,05 u los
    // 80 u de aire (`surfaceBelow` baja según la distancia).
    calls = 0;
    expect(surface(0, 0, ops), closeTo(radius - DigOps.maxDepth, 0.02));
    expect(calls, lessThan(900));
  });

  test('la resta suave de antes se estancaba (por eso el golpe nuevo)', () {
    final ops = <DigOp>[];
    var last = 0.0;
    for (var k = 0; k < 12; k++) {
      final s = surface(0, 0, ops);
      ops.add(DigOp.dig(point(0, 0, s - 0.08)));
      last = s - surface(0, 0, ops);
    }
    expect(last, lessThan(0.08));
  });

  test('un túnel avanza ~0,33 u por golpe y queda con techo', () {
    final ops = <DigOp>[];
    // Pared vertical: se empieza dentro del suelo, a 0,7 u de hondo,
    // mirando en +x.
    const depth = 0.7;
    var front = 0.0;
    for (var k = 0; k < 8; k++) {
      final center = point(front + 0.08, 0, radius - depth);
      ops.add(DigOp.carve(center));
      // Hasta dónde hay aire en el eje.
      var x = front;
      while (density(point(x + 0.01, 0, radius - depth), ops) < 0) {
        x += 0.01;
      }
      front = x;
    }
    expect(front, greaterThan(2.4));
    final mid = point(front / 2, 0, radius - depth);
    expect(density(mid, ops), lessThan(0));
    expect(
      density(point(front / 2, 0, radius - depth + 0.4), ops),
      greaterThan(0),
    );
  });

  test('la pared del golpe no es la capa con pasto', () {
    final c = point(0, 0, radius - 0.08);
    final ops = [DigOp.carve(c)];
    // Un punto de la pared, cerca del borde de arriba.
    final wall = point(0.24, 0, radius - 0.02);
    final m = DigOps.materialWith(
      wall.x,
      wall.y,
      wall.z,
      radius,
      ops,
      (d) => DigRules.natural(_hills, d),
      DigMaterial.soil,
    );
    expect(m.m, isNot(DigMaterial.sod));
    expect(math.max(0, m.dug), 1);
  });

  test('carve se guarda y vuelve igual', () {
    final op = DigOp.carve(Vector3(1, 2, 3), radius: 0.2);
    expect(DigOp.fromList(op.toList()), op);
  });
}

const _hills = Biome.hills;
