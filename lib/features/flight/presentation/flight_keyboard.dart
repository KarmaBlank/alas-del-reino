import 'package:flutter/services.dart';

import '../domain/flight_input.dart';
import 'key_latch.dart';

/// Traduce el teclado a [FlightInput].
///
/// A/D o ←/→ girar · W/S o ↑/↓ adelante/atrás (suelo) o subir/bajar (aire)
/// Espacio saltar/aletear · Shift correr/impulso.
abstract final class FlightKeyboard {
  /// El estado del teclado con los toques cortos del cuadro ([KeyLatch]).
  static final latch = KeyLatch();
  static bool _installed = false;

  /// Una vez: escucha las bajadas, para que un toque de un cuadro cuente.
  static void install() {
    if (_installed) return;
    _installed = true;
    HardwareKeyboard.instance.addHandler(latch.onEvent);
  }

  static FlightInput read() {
    bool any(List<LogicalKeyboardKey> k) => k.any(latch.down);

    double axis(List<LogicalKeyboardKey> neg, List<LogicalKeyboardKey> pos) =>
        (any(pos) ? 1.0 : 0.0) - (any(neg) ? 1.0 : 0.0);

    return FlightInput(
      turn: axis(
        [LogicalKeyboardKey.keyA, LogicalKeyboardKey.arrowLeft],
        [LogicalKeyboardKey.keyD, LogicalKeyboardKey.arrowRight],
      ),
      pitch: axis(
        [LogicalKeyboardKey.keyS, LogicalKeyboardKey.arrowDown],
        [LogicalKeyboardKey.keyW, LogicalKeyboardKey.arrowUp],
      ),
      action: any([LogicalKeyboardKey.space]),
      boost: any([LogicalKeyboardKey.shiftLeft, LogicalKeyboardKey.shiftRight]),
    );
  }
}
