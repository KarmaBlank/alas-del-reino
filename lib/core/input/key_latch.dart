import 'package:flutter/services.dart';

/// El teclado como estado, no como cola (`ui.md` §13.8; pedido del dueño,
/// 2026-12-17: con los FPS bajos quedaban teclas apretadas y se perdían
/// toques). Una sola instancia en el juego, la de [HeldKeys].
///
/// - Lo mantenido se lee cada cuadro del estado real
///   (`HardwareKeyboard.logicalKeysPressed`), sin las teclas viejas.
/// - Un toque corto, con la bajada y la subida en el mismo cuadro, queda
///   como «pulsado en este cuadro» ([tapped]) hasta [endFrame].
/// - Lo que se armó con eventos (C, H, V, E, F…) se marca con [hold]; si
///   la subida no llegó (otro foco), [lost] la devuelve para soltarla.
/// - Al perder el foco la ventana ([forgetAll]): Windows no manda el
///   «soltar» de lo que se suelta en otra ventana. Lo apretado pasa a
///   viejo y no cuenta hasta su próximo evento (soltar, apretar o
///   repetir); nada queda tocado ni mantenido.
///
/// Con [poll] (en Windows, `WinKeys`), las teclas de [polledKeys] se leen
/// del estado de ahora y no de los eventos, que con FPS bajos llegan
/// segundos tarde (`ui.md` §13.8.1). Sus toques salen de comparar una
/// lectura con la del cuadro anterior, y sus eventos atrasados no cuentan
/// como toques nuevos.
class KeyLatch {
  KeyLatch({
    Set<LogicalKeyboardKey> Function()? pressed,
    this.poll,
    this.polledKeys = const {},
  }) : _events =
            pressed ?? (() => HardwareKeyboard.instance.logicalKeysPressed);

  final Set<LogicalKeyboardKey> Function() _events;
  final Set<LogicalKeyboardKey> Function()? poll;
  final Set<LogicalKeyboardKey> polledKeys;
  Set<LogicalKeyboardKey>? _frame;
  Set<LogicalKeyboardKey> _lastPoll = const {};

  /// El estado real: lo leído de Windows (una vez por cuadro) más lo que
  /// solo llega por eventos.
  Set<LogicalKeyboardKey> _real() {
    final p = poll;
    if (p == null) return _events();
    final f = _frame ??= p();
    return {
      for (final k in _events()) if (!polledKeys.contains(k)) k,
      ...f,
    };
  }
  final _taps = <LogicalKeyboardKey>{};
  final _held = <LogicalKeyboardKey>{};
  final _stale = <LogicalKeyboardKey>{};

  /// Para `HardwareKeyboard.addHandler`: ve todas las teclas, tenga quien
  /// tenga el foco. Nunca se queda con el evento.
  bool onEvent(KeyEvent e) {
    _stale.remove(e.logicalKey);
    if (poll != null && polledKeys.contains(e.logicalKey)) return false;
    if (e is KeyDownEvent) _taps.add(e.logicalKey);
    return false;
  }

  /// Lo apretado de verdad, sin lo viejo (para moverse y construir).
  Set<LogicalKeyboardKey> get pressed {
    final keys = _real();
    return _stale.isEmpty ? keys : keys.difference(_stale);
  }

  /// Si [key] está apretada (y no es vieja).
  bool isPressed(LogicalKeyboardKey key) =>
      !_stale.contains(key) && _real().contains(key);

  /// Si [key] está apretada o se tocó desde el último [endFrame].
  bool down(LogicalKeyboardKey key) => _taps.contains(key) || isPressed(key);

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
    final out = [for (final k in _held) if (!isPressed(k)) k];
    _held.removeAll(out);
    return out;
  }

  /// Fin del cuadro: los toques ya se leyeron.
  void endFrame() {
    _taps.clear();
    _frame = null;
    final p = poll;
    if (p == null) return;
    // Lo que se apretó desde la lectura anterior cuenta como toque del
    // cuadro que viene.
    final now = p();
    for (final k in now) {
      if (!_lastPoll.contains(k)) _taps.add(k);
    }
    _lastPoll = now;
  }

  /// La ventana perdió el foco: lo apretado pasa a viejo y nada queda
  /// tocado ni mantenido. Devuelve lo mantenido, para soltarlo.
  List<LogicalKeyboardKey> forgetAll() {
    // Lo leído de Windows no necesita esto: GetAsyncKeyState ya sabe que
    // se soltó.
    _stale.addAll(poll == null
        ? _events()
        : _events().where((k) => !polledKeys.contains(k)));
    final out = _held.toList();
    _held.clear();
    _taps.clear();
    return out;
  }
}
