import 'package:alas_del_reino/core/input/held_keys.dart';
import 'package:alas_del_reino/features/menu/presentation/window_focus.dart';
import 'package:flutter/services.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';

/// La ventana sin foco (`ui.md` §13.8): se suelta lo mantenido, las teclas
/// colgadas no cuentan y al volver no hay salto de tiempo.
void main() {
  testWidgets('al perder el foco las teclas apretadas dejan de contar',
      (tester) async {
    var lost = 0;
    final w = WindowFocus(onLost: () => lost++)..start();
    addTearDown(w.dispose);
    const key = LogicalKeyboardKey.keyW;

    await simulateKeyDownEvent(key);
    expect(HeldKeys.pressed, contains(key));

    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.inactive);
    expect(w.focused.value, isFalse);
    expect(lost, 1);
    // Windows no manda el «soltar» si se suelta en otra ventana: la tecla
    // sigue en el teclado de Flutter, pero el juego no la ve.
    expect(HardwareKeyboard.instance.logicalKeysPressed, contains(key));
    expect(HeldKeys.pressed, isNot(contains(key)));
    expect(HeldKeys.isPressed(key), isFalse);

    // Al volver: hasta su próximo evento sigue sin contar.
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.resumed);
    expect(w.focused.value, isTrue);
    expect(HeldKeys.pressed, isNot(contains(key)));
    // Si de verdad se mantiene, la repetición la vuelve a contar.
    await simulateKeyRepeatEvent(key);
    expect(HeldKeys.pressed, contains(key));
    await simulateKeyUpEvent(key);
    expect(HeldKeys.pressed, isNot(contains(key)));
  });

  testWidgets('al volver, el primer paso es de un cuadro', (tester) async {
    final w = WindowFocus(onLost: () {})..start();
    addTearDown(w.dispose);
    expect(w.step(0.5), 0.5);
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.inactive);
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.resumed);
    expect(w.step(0.5), closeTo(WindowFocus.resumeStep, 1e-9));
    expect(w.step(0.02), 0.02);
  });
}
