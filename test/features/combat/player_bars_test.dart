import 'package:alas_del_reino/core/ui/hud_icon_image.dart';
import 'package:alas_del_reino/features/combat/presentation/combat_hud.dart';
import 'package:material_ui/material_ui.dart';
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

  testWidgets('fuera de pelea, gastar estamina la muestra (§4.1.1)', (t) async {
    final bars = ValueNotifier(const PlayerBars());
    await t.pumpWidget(MaterialApp(home: PlayerBarsView(bars: bars)));
    await t.pump(const Duration(milliseconds: 500));
    double alpha(int row) {
      final p = t.widget<CustomPaint>(find.descendant(
        of: find.byType(PlayerBarsView),
        matching: find.byType(CustomPaint),
      )).painter! as dynamic;
      return ((p.rows as List)[row].$1 as BarAnim).alpha;
    }
    expect(alpha(1), lessThan(0.01));
    for (var i = 0; i < 10; i++) {
      bars.value = PlayerBars(stamina: 0.95 - 0.02 * i);
      await t.pump(const Duration(milliseconds: 100));
    }
    expect(alpha(1), greaterThan(0.9));
    // Van juntas (2026-12-18): la vida llena sale con la estamina…
    expect(alpha(0), greaterThan(0.9), reason: 'se ven las tres juntas');
    // …y quietas un rato se difuminan todas, aunque no estén llenas.
    for (var i = 0; i < 30; i++) {
      await t.pump(const Duration(milliseconds: 100));
    }
    expect(alpha(0), lessThan(0.05));
    expect(alpha(1), lessThan(0.05));
  });

  testWidgets('cada barra lleva su ícono (iconografia.md §4.1)', (t) async {
    final bars = ValueNotifier(const PlayerBars());
    await t.pumpWidget(MaterialApp(home: PlayerBarsView(bars: bars)));
    final p = t.widget<CustomPaint>(find.descendant(
      of: find.byType(PlayerBarsView),
      matching: find.byType(CustomPaint),
    )).painter! as dynamic;
    final icons = [for (final r in p.rows as List) r.$4];
    expect(icons, [HudIcon.vida, HudIcon.estamina, HudIcon.mana]);
  });
}
