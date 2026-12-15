import 'package:flutter/services.dart';

/// Las teclas apretadas sin las que quedaron colgadas al perder el foco
/// (`WindowFocus`, `ui.md` §13.8): cuentan de nuevo con su próximo evento (soltar,
/// apretar o repetir).
abstract final class HeldKeys {
  static final Set<LogicalKeyboardKey> _stale = {};
  static bool _started = false;

  /// Lo que se lee para moverse y construir.
  static Set<LogicalKeyboardKey> get pressed {
    final keys = HardwareKeyboard.instance.logicalKeysPressed;
    return _stale.isEmpty ? keys : keys.difference(_stale);
  }

  static bool isPressed(LogicalKeyboardKey k) =>
      !_stale.contains(k) &&
      HardwareKeyboard.instance.isLogicalKeyPressed(k);

  static void start() {
    if (_started) return;
    _started = true;
    HardwareKeyboard.instance.addHandler(_onKey);
  }

  static void forgetAll() =>
      _stale.addAll(HardwareKeyboard.instance.logicalKeysPressed);

  static bool _onKey(KeyEvent e) {
    _stale.remove(e.logicalKey);
    return false;
  }
}
