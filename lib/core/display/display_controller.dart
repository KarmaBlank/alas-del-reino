import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';

import 'display_mode.dart';

/// Pantalla completa, ventana o ventana maximizada (`ui.md` §13.3). Pide
/// el modo al runner de Windows por el canal `worldloom/pantalla` (estilo
/// WS_POPUP sobre el monitor de la ventana, `windows/runner`), lo guarda
/// y atiende Alt+Enter en todo el juego. F11 no: es de `--prueba`.
class DisplayController {
  DisplayController({this.load, this.save, MethodChannel? channel})
    : _channel = channel ?? const MethodChannel('worldloom/pantalla');

  /// El de todo el juego (lo arma `main.dart`).
  static DisplayController? live;

  /// Leer y guardar el modo (`ajustes.json`). Sin ellos, no se guarda.
  final String? Function()? load;
  final void Function(String key)? save;

  final MethodChannel _channel;

  /// El modo de ahora.
  final ValueNotifier<DisplayMode> mode = ValueNotifier(DisplayMode.window);

  /// La ventana (normal o maximizada) a la que vuelve Alt+Enter.
  DisplayMode _lastWindowed = DisplayMode.window;

  bool _test = false;

  /// Arranca con lo guardado (la primera vez, pantalla completa; en
  /// [test], ventana) y escucha Alt+Enter.
  void start({required bool test}) {
    _test = test;
    final first = DisplayMode.initial(saved: load?.call(), test: test);
    _apply(first);
    HardwareKeyboard.instance.addHandler(handleKey);
  }

  void stop() => HardwareKeyboard.instance.removeHandler(handleKey);

  /// Cambiar el modo (Ajustes ▸ Pantalla). Se recuerda entre partidas,
  /// salvo en `--prueba` y los modos de foto.
  void set(DisplayMode m) {
    _apply(m);
    if (!_test) save?.call(m.key);
  }

  /// Alt+Enter.
  void toggle() => set(mode.value.toggled(_lastWindowed));

  /// Alt+Enter (sin repetir al mantener). true: lo tomó.
  bool handleKey(KeyEvent e) {
    if (e is! KeyDownEvent) return false;
    if (e.logicalKey != LogicalKeyboardKey.enter &&
        e.logicalKey != LogicalKeyboardKey.numpadEnter) {
      return false;
    }
    if (!HardwareKeyboard.instance.isAltPressed) return false;
    toggle();
    return true;
  }

  void _apply(DisplayMode m) {
    if (m != DisplayMode.fullscreen) _lastWindowed = m;
    mode.value = m;
    // Fuera de Windows (o en los tests) no hay runner que escuche.
    _channel.invokeMethod<void>('modo', m.key).catchError((Object _) {});
  }
}
