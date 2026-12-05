import 'package:alas_del_reino/features/sky/domain/day_cycle.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  const cycle = DayCycle();
  final place = cycle.sunDirection(1000);

  test('al mediodía local el sol pasa justo arriba', () {
    expect(cycle.localHour(place, 1000), closeTo(12, 1e-6));
    expect(cycle.sunDirection(1000).dot(place), closeTo(1, 1e-6));
  });

  test('pedir una hora da esa hora, moviendo el reloj lo mínimo', () {
    for (final h in [0.0, 6.5, 17.3, 23.9]) {
      final t = cycle.secondsForLocalHour(place, 1000, h);
      expect(cycle.localHour(place, t), closeTo(h, 1e-6));
      expect((t - 1000).abs(), lessThanOrEqualTo(cycle.dayLength / 2 + 1e-6));
    }
  });

  test('a las 18 el sol está en el horizonte', () {
    final t = cycle.secondsForLocalHour(place, 1000, 18);
    expect(cycle.sunDirection(t).dot(place), closeTo(0, 1e-6));
  });
}
