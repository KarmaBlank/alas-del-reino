import 'dart:math' as math;

import 'package:alas_del_reino/features/resources/domain/drop_fall.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El botín cae, rebota y se apoya (`recursos.md` §6.1).
void main() {
  const r = 100.0;
  double flat(Vector3 d) => r;
  // Una loma: el suelo sube hacia +x.
  double slope(Vector3 d) => r + 2 * d.x;

  ({DropFall f, double t, int bounces}) run(DropFall f,
      double Function(Vector3) floor) {
    var t = 0.0, bounces = 0;
    while (!f.asleep && t < 20) {
      f.step(1 / 120, floor);
      if (f.bouncedNow) bounces++;
      t += 1 / 120;
    }
    return (f: f, t: t, bounces: bounces);
  }

  test('soltado sale hacia arriba, cae, rebota y se apoya en el suelo', () {
    final at = Vector3(0, r + 0.2, 0);
    final f = DropFall.thrown(at, 7);
    var top = 0.0;
    var t = 0.0;
    while (!f.asleep && t < 20) {
      f.step(1 / 120, flat);
      top = math.max(top, f.position.length - r);
      t += 1 / 120;
    }
    expect(top, greaterThan(0.25)); // sube un poco
    expect(f.asleep, isTrue);
    expect(t, lessThan(4));
    // Apoyado: ni flota ni se hunde.
    expect(f.position.length - r, closeTo(DropFall.radius, 1e-4));
    // No se va lejos.
    expect(f.position.distanceTo(at), lessThan(1.5));
  });

  test('lo que estaba en el aire cae hasta el suelo', () {
    final out = run(DropFall.resting(Vector3(0, r + 1.5, 0)), flat);
    expect(out.f.asleep, isTrue);
    expect(out.f.position.length - r, closeTo(DropFall.radius, 1e-4));
    expect(out.bounces, greaterThanOrEqualTo(1));
  });

  test('lo enterrado sube a la superficie', () {
    final out = run(DropFall.resting(Vector3(0, r - 0.3, 0)), flat);
    expect(out.f.position.length - r, closeTo(DropFall.radius, 1e-4));
  });

  test('en una loma se apoya sobre la loma', () {
    final out = run(DropFall.thrown(Vector3(0, r + 0.1, 0), 3), slope);
    final d = out.f.position.normalized();
    expect(out.f.asleep, isTrue);
    expect(out.f.position.length - slope(d), closeTo(DropFall.radius, 1e-4));
  });

  test('el mismo id cae igual en todas las PCs', () {
    final a = run(DropFall.thrown(Vector3(0, r, 0), 11), flat).f.position;
    final b = run(DropFall.thrown(Vector3(0, r, 0), 11), flat).f.position;
    expect(a, b);
  });
}
