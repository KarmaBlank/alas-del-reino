import 'package:alas_del_reino/features/flight/domain/stick.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('la zona muerta quita la deriva y no salta', () {
    expect(stickDeadzone(0.1, 0.1), (0.0, 0.0));
    final (x, y) = stickDeadzone(0.2, 0);
    expect(x, closeTo(0.0244, 0.001));
    expect(y, 0);
    final (fx, _) = stickDeadzone(1, 0);
    expect(fx, closeTo(1, 1e-9));
    // En diagonal a fondo no pasa de 1.
    final (dx, dy) = stickDeadzone(1, 1);
    expect(dx * dx + dy * dy, closeTo(1, 1e-9));
  });
}
