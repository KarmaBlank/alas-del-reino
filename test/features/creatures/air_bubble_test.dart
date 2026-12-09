import 'dart:typed_data';

import 'package:alas_del_reino/features/creatures/domain/air_bubble.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Burbuja de aire al bucear montado (`criaturas.md` §18.6).
void main() {
  // Una columna de 3 eslabones a lo largo de x; el jinete encima.
  final pos = Float64List.fromList([0, 0, 0, 1, 0, 0, 2, 0, 0]);
  final radii = Float64List.fromList([0.3, 0.4, 0.2]);
  final rider = Vector3(1, 0.6, 0);

  test('envuelve toda la columna y al jinete, con holgura', () {
    final (c, r) = AirBubble.enclose(pos, radii, rider);
    for (var i = 0; i < 3; i++) {
      final p = Vector3(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]);
      expect(
        p.distanceTo(c) + radii[i],
        lessThanOrEqualTo(r - AirBubble.margin + 1e-9),
      );
    }
    expect(
      rider.distanceTo(c) + AirBubble.riderReach,
      lessThanOrEqualTo(r - AirBubble.margin + 1e-9),
    );
    // Ajustada: no mucho más grande que lo que envuelve (2,5 u de largo).
    expect(r, lessThan(2.0));
  });

  test('entra y sale con un fundido de 0,6 s', () {
    final b = AirBubble();
    final (c, r) = AirBubble.enclose(pos, radii, rider);
    expect(b.visible, isFalse);
    b.step(0.3, on: true, wantCenter: c, wantRadius: r);
    expect(b.fade, closeTo(0.5, 1e-9));
    // Aparece ya del tamaño justo.
    expect(b.radius, r);
    b.step(0.3, on: true, wantCenter: c, wantRadius: r);
    expect(b.fade, 1);
    b.step(0.3, on: false, wantCenter: c, wantRadius: r);
    expect(b.fade, closeTo(0.5, 1e-9));
    b.step(0.6, on: false, wantCenter: c, wantRadius: r);
    expect(b.visible, isFalse);
  });

  test('el radio se acomoda sin saltos', () {
    final b = AirBubble();
    b.step(1, on: true, wantCenter: Vector3.zero(), wantRadius: 2);
    b.step(1 / 60, on: true, wantCenter: Vector3.zero(), wantRadius: 3);
    expect(b.radius, greaterThan(2));
    expect(b.radius, lessThan(2.3));
    for (var i = 0; i < 60; i++) {
      b.step(1 / 60, on: true, wantCenter: Vector3.zero(), wantRadius: 3);
    }
    expect(b.radius, closeTo(3, 0.01));
  });
}
