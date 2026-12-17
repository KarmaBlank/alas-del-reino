import 'package:flutter/services.dart';

/// El teclado como estado, no como cola (pedido del dueño, 2026-12-17:
/// con los FPS bajos quedaban teclas apretadas y se perdían toques).
///
/// - Lo mantenido se lee cada cuadro del estado real
///   (`HardwareKeyboard.logicalKeysPressed`).
/// - Un toque corto, con la bajada y la subida en el mismo cuadro, queda
///   como «pulsado en este cuadro» ([tapped]) hasta [endFrame].
/// - Lo que se armó con eventos (C, H, V, E, F…) se marca con [hold]; si
///   la subida no llegó (otro foco, la ventana perdió el foco), [lost] la
///   devuelve para soltarla.
class KeyLatch {
  KeyLatch({Set<LogicalKeyboardKey> Function()? pressed})
      : _pressed =
            pressed ?? (() => HardwareKeyboard.instance.logicalKeysPressed);

  final Set<LogicalKeyboardKey> Function() _pressed;
  final _taps = <LogicalKeyboardKey>{};
  final _held = <LogicalKeyboardKey>{};

  /// Para `HardwareKeyboard.addHandler`: ve todas las teclas, tenga quien
  /// tenga el foco. Nunca se queda con el evento.
  bool onEvent(KeyEvent e) {
    if (e is KeyDownEvent) _taps.add(e.logicalKey);
    return false;
  }

  /// Si [key] está apretada o se tocó desde el último [endFrame].
  bool down(LogicalKeyboardKey key) =>
      _taps.contains(key) || _pressed().contains(key);

  /// Si [key] se tocó desde el último [endFrame] (aunque ya se soltó).
  bool tapped(LogicalKeyboardKey key) => _taps.contains(key);

  /// Lo que el juego tomó como mantenido con un evento de bajada.
  void hold(LogicalKeyboardKey key) => _held.add(key);

  /// La subida llegó por su evento.
  void release(LogicalKeyboardKey key) => _held.remove(key);

  /// Las mantenidas cuya subida se perdió: ya no están apretadas de
  /// verdad. Se sacan de la lista (se sueltan una vez).
  List<LogicalKeyboardKey> lost() {
    if (_held.isEmpty) return const [];
    final p = _pressed();
    final out = [for (final k in _held) if (!p.contains(k)) k];
    _held.removeAll(out);
    return out;
  }

  /// Fin del cuadro: los toques ya se leyeron.
  void endFrame() => _taps.clear();

  /// La ventana perdió el foco: nada queda apretado ni tocado. Devuelve
  /// lo mantenido, para soltarlo.
  List<LogicalKeyboardKey> clear() {
    final out = _held.toList();
    _held.clear();
    _taps.clear();
    return out;
  }
}
