import 'dart:math' as math;

import 'package:alas_del_reino/features/fishing/domain/fishing_line.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

// El sedal como cuerda (pesca_y_cocina.md §4.2.14).
void main() {
  // Un planeta grande: el agua a radio 100, la punta 1,2 u arriba y el
  // corcho a 4 u, en el agua.
  final up = Vector3(0, 1, 0);
  final tip = Vector3(0, 101.2, 0);
  final bobber = Vector3(4, 100, 0)..normalize()..scale(100);

  FishingLine settle(double taut, {double secs = 3}) {
    final l = FishingLine()..reset(tip, bobber);
    for (var t = 0.0; t < secs; t += 1 / 60) {
      l.update(1 / 60, tip, bobber, up, (d) => 100, taut, t);
    }
    return l;
  }

  test('floja cuelga con su curva', () {
    final l = settle(0);
    expect(l.sagBelow(up), greaterThan(0.15));
  });

  test('tensa queda casi recta', () {
    final loose = settle(0).sagBelow(up);
    final tight = settle(1).sagBelow(up);
    expect(tight, lessThan(0.02));
    expect(tight, lessThan(loose * 0.15));
  });

  test('a media tensión cuelga menos que floja', () {
    expect(settle(0.6).sagBelow(up), lessThan(settle(0).sagBelow(up)));
  });

  test('no se hunde: flota sobre el agua', () {
    final l = settle(0);
    for (final p in l.points) {
      expect(p.length, greaterThanOrEqualTo(100 - 1e-3));
    }
  });

  test('flota sobre las olas: sigue la superficie, no un radio fijo', () {
    double wavy(Vector3 d) => 100 + 0.05 * math.sin(d.x * 300);
    final l = FishingLine()..reset(tip, bobber);
    for (var t = 0.0; t < 3; t += 1 / 60) {
      l.update(1 / 60, tip, bobber, up, wavy, 0, t);
    }
    for (var i = 1; i < l.points.length - 1; i++) {
      final p = l.points[i];
      // El suelo se alisa un poco (facetas de la orilla): ± 1 cm.
      expect(p.length, greaterThanOrEqualTo(wavy(p.normalized()) - 0.01));
    }
  });

  test('los extremos siguen a la punta y al corcho', () {
    final l = settle(0.3);
    expect(l.points.first.distanceTo(tip), lessThan(1e-4));
    expect(l.points.last.distanceTo(bobber), lessThan(1e-4));
  });

  test('vibra solo cerca del tope, y no en los extremos', () {
    final l = settle(0.5);
    expect(l.humAt(12), 0);
    final t = settle(1);
    var most = 0.0;
    for (var c = 0.0; c < 0.2; c += 0.003) {
      t.update(0, tip, bobber, up, (d) => 100, 1, c);
      most = most > t.humAt(12).abs() ? most : t.humAt(12).abs();
    }
    expect(most, greaterThan(FishingLine.humAmp * 0.5));
    expect(t.humAt(0), 0);
    expect(t.humAt(24).abs(), lessThan(1e-9));
  });

  test('suave: sin puntas filosas aunque la punta se mueva', () {
    final l = FishingLine()..reset(tip, bobber);
    for (var t = 0.0; t < 4; t += 1 / 60) {
      final from = Vector3(
          0.3 * math.sin(t * 5), 101.2 + 0.05 * math.sin(t * 11), 0.4 * math.cos(t * 3));
      l.update(1 / 60, from, bobber, up, (d) => 100, 0, t);
    }
    var worst = 0.0;
    for (var i = 1; i < l.points.length - 1; i++) {
      final a = (l.points[i] - l.points[i - 1]).normalized();
      final b = (l.points[i + 1] - l.points[i]).normalized();
      worst = math.max(worst, math.acos(a.dot(b).clamp(-1.0, 1.0)));
    }
    expect(worst, lessThan(0.6), reason: 'quiebre más filoso $worst rad');
  });

  test('la física va a paso fijo: igual con 30 o 144 cuadros por segundo', () {
    FishingLine run(double fps) {
      final l = FishingLine()..reset(tip, bobber);
      for (var t = 0.0; t < 2; t += 1 / fps) {
        l.update(1 / fps, tip, bobber, up, (d) => 100, 0, t);
      }
      return l;
    }

    expect((run(30).sagBelow(up) - run(144).sagBelow(up)).abs(),
        lessThan(0.03));
  });
}
