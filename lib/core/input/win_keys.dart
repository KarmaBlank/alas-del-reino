import 'dart:ffi';
import 'dart:io';

import 'package:flutter/services.dart';

/// El teclado leído directo de Windows (`ui.md` §13.8.1; pedido del dueño,
/// 2026-12-18: con los FPS bajos las teclas llegaban 3–4 s tarde).
///
/// En Windows, Flutter pasa los eventos de teclado de a uno: manda uno al
/// framework y espera su respuesta antes de mandar el siguiente. Si el
/// hilo de la UI va lento, la repetición automática de una tecla
/// mantenida llena esa cola más rápido de lo que se vacía, y
/// `HardwareKeyboard.logicalKeysPressed` queda segundos atrasado (por
/// eso el mouse, que se lee directo, sí respondía). Aquí las teclas del
/// juego se leen con `GetAsyncKeyState`: el estado de ahora, sin cola.
/// Solo cuentan con la ventana del juego al frente.
class WinKeys {
  WinKeys._(this._keyState, this._foreground, this._windowPid,
      this._currentPid, this._pid);

  /// null fuera de Windows o si no cargan las DLL.
  static WinKeys? tryLoad() {
    // En `flutter test` el teclado real no es el del test: solo eventos.
    if (!Platform.isWindows ||
        Platform.environment.containsKey('FLUTTER_TEST')) {
      return null;
    }
    try {
      final user = DynamicLibrary.open('user32.dll');
      final kernel = DynamicLibrary.open('kernel32.dll');
      final alloc = kernel.lookupFunction<
          Pointer<Uint32> Function(Uint32, IntPtr),
          Pointer<Uint32> Function(int, int)>('GlobalAlloc');
      return WinKeys._(
        user.lookupFunction<Int16 Function(Int32), int Function(int)>(
            'GetAsyncKeyState'),
        user.lookupFunction<IntPtr Function(), int Function()>(
            'GetForegroundWindow'),
        user.lookupFunction<Uint32 Function(IntPtr, Pointer<Uint32>),
            int Function(int, Pointer<Uint32>)>('GetWindowThreadProcessId'),
        kernel.lookupFunction<Uint32 Function(), int Function()>(
            'GetCurrentProcessId')(),
        alloc(0 /* GMEM_FIXED */, 8),
      );
    } catch (_) {
      return null;
    }
  }

  final int Function(int) _keyState;
  final int Function() _foreground;
  final int Function(int, Pointer<Uint32>) _windowPid;
  final int _currentPid;
  final Pointer<Uint32> _pid;

  /// Las teclas que se leen de Windows; el resto sigue por Flutter.
  static final Map<LogicalKeyboardKey, int> table = {
    for (var i = 0; i < 26; i++)
      LogicalKeyboardKey(LogicalKeyboardKey.keyA.keyId + i): 0x41 + i,
    for (var i = 0; i < 10; i++)
      LogicalKeyboardKey(LogicalKeyboardKey.digit0.keyId + i): 0x30 + i,
    LogicalKeyboardKey.space: 0x20,
    for (var i = 0; i < 12; i++)
      LogicalKeyboardKey(LogicalKeyboardKey.f1.keyId + i): 0x70 + i,
    LogicalKeyboardKey.shiftLeft: 0xA0,
    LogicalKeyboardKey.shiftRight: 0xA1,
    LogicalKeyboardKey.controlLeft: 0xA2,
    LogicalKeyboardKey.controlRight: 0xA3,
    LogicalKeyboardKey.altLeft: 0xA4,
    LogicalKeyboardKey.altRight: 0xA5,
    LogicalKeyboardKey.arrowLeft: 0x25,
    LogicalKeyboardKey.arrowUp: 0x26,
    LogicalKeyboardKey.arrowRight: 0x27,
    LogicalKeyboardKey.arrowDown: 0x28,
    LogicalKeyboardKey.tab: 0x09,
    LogicalKeyboardKey.enter: 0x0D,
    LogicalKeyboardKey.escape: 0x1B,
    LogicalKeyboardKey.backspace: 0x08,
  };

  bool _ownWindow() {
    final hwnd = _foreground();
    if (hwnd == 0) return false;
    _windowPid(hwnd, _pid);
    return _pid.value == _currentPid;
  }

  /// Lo apretado ahora de [table] (vacío si la ventana no está al frente).
  Set<LogicalKeyboardKey> poll() {
    if (!_ownWindow()) return const {};
    return {
      for (final e in table.entries)
        if ((_keyState(e.value) & 0x8000) != 0) e.key,
    };
  }
}
