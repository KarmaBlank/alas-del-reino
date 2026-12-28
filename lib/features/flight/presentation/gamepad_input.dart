import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:gamepads/gamepads.dart';

import '../domain/flight_input.dart';
import '../domain/stick.dart';

/// Un botón del control que hace algo al apretarlo (no mientras se
/// mantiene): montar, poderes, carrera, menú.
enum PadAction {
  interact, power, slap, race, newRace, menu, dodge,
  // Recursos e inventario (`recursos.md` §8.3).
  up, down, left, right, confirm, cancel,
}

/// Lee el control (Xbox, PlayStation y otros, paquete `gamepads`) y lo
/// junta con el teclado (`flight.md`, control):
///
/// - Stick izquierdo: girar y subir/bajar (caminar en el suelo).
/// - Stick derecho: la cámara.
/// - A: aletear/saltar · B o gatillo derecho: impulso.
/// - X: montar, bajarse o llamar al ave · Y: poder · LB: aletazo.
/// - LT: esquivar (`loop_criaturas.md` §14).
/// - View/Back: carrera (en el podio, revancha) · RB: carrera nueva ·
///   Start/Menú: el panel (como Esc).
///
/// Si el control no está o el complemento falla, no hace nada: el
/// teclado sigue igual.
class GamepadInput {
  GamepadInput({required this.onAction}) {
    try {
      _events = Gamepads.normalizedEvents.listen(_onEvent, onError: (_) {});
      _connections = Gamepads.connectionEvents.listen((e) {
        connected.value =
            e.type == GamepadConnectionEventType.connected ? e.name : null;
        if (connected.value == null) _clear();
      }, onError: (_) {});
      unawaited(Gamepads.list().then((pads) {
        if (pads.isNotEmpty) connected.value = pads.first.name;
      }).catchError((_) {}));
    } catch (_) {
      // Sin complemento (pruebas) o sin soporte: solo teclado.
    }
  }

  final void Function(PadAction action) onAction;

  /// Nombre del control conectado, o null.
  final ValueNotifier<String?> connected = ValueNotifier(null);

  StreamSubscription<Object?>? _events, _connections;
  final Map<GamepadAxis, double> _axes = {};
  final Set<GamepadButton> _held = {};

  /// Radianes por segundo a fondo, convertidos a "píxeles de mouse" con la
  /// sensibilidad actual (así el ajuste de Esc vale para los dos).
  static const lookSpeed = 2.6;

  static const _press = {
    GamepadButton.x: PadAction.interact,
    GamepadButton.y: PadAction.power,
    GamepadButton.leftBumper: PadAction.slap,
    GamepadButton.back: PadAction.race,
    GamepadButton.rightBumper: PadAction.newRace,
    GamepadButton.start: PadAction.menu,
    GamepadButton.leftTrigger: PadAction.dodge,
    GamepadButton.dpadUp: PadAction.up,
    GamepadButton.dpadDown: PadAction.down,
    GamepadButton.dpadLeft: PadAction.left,
    GamepadButton.dpadRight: PadAction.right,
    GamepadButton.a: PadAction.confirm,
    GamepadButton.b: PadAction.cancel,
  };

  /// Si el botón [b] está apretado (mantener X, gatillo derecho para usar
  /// la herramienta: `recursos.md` §8.3).
  bool isHeld(GamepadButton b) => _held.contains(b);

  /// X apretada (mantener para arrancar o desarmar).
  bool get interactHeld => _held.contains(GamepadButton.x);

  /// El gatillo derecho a fondo (analógico o digital).
  bool get rightTriggerHeld =>
      _held.contains(GamepadButton.rightTrigger) ||
      _axis(GamepadAxis.rightTrigger) > 0.5;

  void _onEvent(NormalizedGamepadEvent e) {
    final axis = e.axis;
    if (axis != null) {
      _axes[axis] = e.value;
      return;
    }
    final button = e.button;
    if (button == null) return;
    final down = e.value > 0.5;
    final was = _held.contains(button);
    if (down) {
      _held.add(button);
    } else {
      _held.remove(button);
    }
    final action = _press[button];
    if (action != null && down && !was) onAction(action);
  }

  void _clear() {
    _axes.clear();
    _held.clear();
  }

  double _axis(GamepadAxis a) => _axes[a] ?? 0;

  /// LB mantenido: el gancho (`santuarios_y_mazmorras.md` §3.2).
  bool get hook => _held.contains(GamepadButton.leftBumper);

  /// La entrada del teclado más la del control.
  FlightInput merge(FlightInput keys) {
    if (_axes.isEmpty && _held.isEmpty) return keys;
    final (x, y) = stickDeadzone(
        _axis(GamepadAxis.leftStickX), _axis(GamepadAxis.leftStickY));
    return FlightInput(
      turn: (keys.turn + x).clamp(-1.0, 1.0),
      pitch: (keys.pitch + y).clamp(-1.0, 1.0),
      action: keys.action || _held.contains(GamepadButton.a),
      boost: keys.boost ||
          _held.contains(GamepadButton.b) ||
          _held.contains(GamepadButton.rightTrigger) ||
          _axis(GamepadAxis.rightTrigger) > 0.3,
      walk: keys.walk,
      interact: keys.interact,
    );
  }

  /// Cuánto mover la cámara este cuadro, en píxeles de mouse (dx, dy; y
  /// hacia abajo como el mouse).
  (double, double) look(double dt, double sensitivity) {
    final (x, y) = stickDeadzone(
        _axis(GamepadAxis.rightStickX), _axis(GamepadAxis.rightStickY));
    if (x == 0 && y == 0) return (0, 0);
    final px = lookSpeed * dt / sensitivity;
    // Stick arriba = mirar arriba (como mouse hacia arriba).
    return (x * px, -y * px);
  }

  void dispose() {
    unawaited(_events?.cancel());
    unawaited(_connections?.cancel());
  }
}
