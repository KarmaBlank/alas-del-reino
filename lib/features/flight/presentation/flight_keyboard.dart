import 'package:flutter/services.dart';

import '../domain/flight_input.dart';
import '../../../core/input/held_keys.dart';

/// Traduce el teclado a [FlightInput].
///
/// A/D o ←/→ girar · W/S o ↑/↓ adelante/atrás (suelo) o subir/bajar (aire)
/// Espacio saltar/aletear · Shift correr/impulso.
abstract final class FlightKeyboard {
  static FlightInput read() {
    // Apretada o tocada en este cuadro, sin las viejas (`HeldKeys`).
    bool any(List<LogicalKeyboardKey> k) => k.any(HeldKeys.down);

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
