import 'package:flutter/services.dart';

import 'key_latch.dart';
import 'win_keys.dart';

/// El estado del teclado del juego (`ui.md` §13.8): la única [KeyLatch].
/// Lo mantenido sin las teclas que quedaron colgadas al perder el foco
/// (`WindowFocus`), los toques de un cuadro y lo armado con eventos.
abstract final class HeldKeys {
  static final latch = _make();

  static KeyLatch _make() {
    final win = WinKeys.tryLoad();
    if (win == null) return KeyLatch();
    return KeyLatch(poll: win.poll, polledKeys: WinKeys.table.keys.toSet());
  }
  static bool _started = false;

  /// Lo que se lee para moverse y construir.
  static Set<LogicalKeyboardKey> get pressed => latch.pressed;

  static bool isPressed(LogicalKeyboardKey k) => latch.isPressed(k);

  /// Apretada o tocada en este cuadro (un toque corto no se pierde).
  static bool down(LogicalKeyboardKey k) => latch.down(k);

  /// Una vez: escucha todos los eventos, tenga quien tenga el foco.
  static void start() {
    if (_started) return;
    _started = true;
    HardwareKeyboard.instance.addHandler(latch.onEvent);
  }

  /// Al perder el foco; devuelve lo mantenido, para soltarlo.
  static List<LogicalKeyboardKey> forgetAll() => latch.forgetAll();
}
