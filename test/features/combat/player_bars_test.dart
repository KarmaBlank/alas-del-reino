import 'package:alas_del_reino/features/combat/presentation/combat_hud.dart';
import 'package:flutter_test/flutter_test.dart';

/// `combate.md` §4.1.1: barras grandes con el trozo blanco que se queda.
void main() {
  void run(BarAnim b, double s, double target, {bool inFight = true}) {
    for (var i = 0; i < (s * 60).round(); i++) {
      b.step(1 / 60, target, inFight: inFight);
    }
  }

  test('lo gastado queda blanco 0,4 s y luego baja', () {
    final b = BarAnim();
    run(b, 1, 1);
    run(b, 0.3, 0.5);
    expect(b.fill, closeTo(0.5, 0.01));
    expect(b.ghost, 1);
    run(b, 0.3, 0.5);
    expect(b.ghost, lessThan(1));
    expect(b.ghost, greaterThan(0.5));
    run(b, 1, 0.5);
    expect(b.ghost, closeTo(0.5, 1e-3));
  });

  test('en pelea siempre a la vista; fuera, se va 1,5 s después de llenarse', () {
    final b = BarAnim();
    run(b, 3, 1);
    expect(b.alpha, greaterThan(0.99));
    run(b, 1, 1, inFight: false);
    expect(b.alpha, greaterThan(0.9));
    run(b, 1.5, 1, inFight: false);
    expect(b.alpha, lessThan(0.05));
    run(b, 0.6, 0.7, inFight: false);
    expect(b.alpha, greaterThan(0.95));
  });
}
