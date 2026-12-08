import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/mount_pickup.dart';
import 'package:flutter_test/flutter_test.dart';

/// `combate.md` §17.10.5: la compañera llamada con X llega a montarte.
void main() {
  test('el costado al que corre queda dentro del alcance de montar', () {
    for (final size in [0.4, 0.8, 1.0, 1.5, 2.0, 3.0]) {
      // El centro del cuerpo va a ~1 × tamaño del suelo (el lomo).
      final d = math.sqrt(
        math.pow(MountPickup.gap(size), 2) + math.pow(size * 1.0, 2),
      );
      expect(d, lessThan(MountPickup.reach(size) * 0.8), reason: '$size');
    }
  });

  test('el puesto de seguir quedaba fuera (por qué no llegaba)', () {
    // Detrás y al costado: (1,5 + 1,2 × tamaño) × √1,25, más el lomo.
    final size = 1.0;
    final follow = (1.5 + 1.2 * size) * math.sqrt(1.25);
    final d = math.sqrt(follow * follow + size * size);
    expect(d, greaterThan(MountPickup.reach(size)));
  });

  test('corre a tope lejos y frena al llegar sin quedarse quieta', () {
    expect(MountPickup.pace(20), 1.0);
    expect(MountPickup.pace(0.5), inInclusiveRange(0.25, 0.3));
    expect(MountPickup.pace(0), greaterThan(0));
  });
}
