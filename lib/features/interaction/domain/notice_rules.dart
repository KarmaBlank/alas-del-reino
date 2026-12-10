/// Solo avisos que sirven (`ui.md` R11, §12). Dart puro.
abstract final class NoticeRules {
  /// Un aviso de arriba igual no vuelve hasta esto después de la última
  /// vez que se pidió (s).
  static const repeatWindow = 6.0;

  /// Lo más larga que puede ser una tecla: lo mismo que `parseKeyHints`
  /// (`ui_components.dart`), para que lo que pinta como tecla y lo que
  /// cuenta como acción no se separen.
  static const maxKeyLength = 14;

  static final RegExp _sep = RegExp(r'\s+·\s+');

  /// Si [part] es una acción con su tecla, escrita como en los specs:
  /// la tecla, **dos espacios** y la acción (`'Clic  Talar'`, `'Mantén E
  /// Arrancar'`, `'H  Enlazar'`, `'RT  Golpe'`). Sin los dos espacios es
  /// texto suelto (un estado, un nombre).
  static bool isAction(String part) {
    final p = part.trimLeft();
    final i = p.indexOf('  ');
    if (i <= 0 || i > maxKeyLength) return false;
    return p.substring(i).trim().isNotEmpty;
  }

  /// Lo que va bajo la mira: de `'A  ·  B'` quedan solo las partes que
  /// son una acción con su tecla; sin ninguna, nada (null).
  static String? prompt(String? text) {
    if (text == null) return null;
    final kept = [
      for (final p in text.trim().split(_sep))
        if (isAction(p)) p.trim(),
    ];
    return kept.isEmpty ? null : kept.join('  ·  ');
  }
}

/// La cuenta de los avisos de arriba (`ui.md` §12, punto 4): el mismo
/// texto no sale otra vez hasta [window] s después del último intento,
/// así que hacer clic en lo mismo una y otra vez no lo repite.
class NoticeLog {
  NoticeLog({this.window = NoticeRules.repeatWindow});

  final double window;
  final Map<String, double> _last = {};

  /// Si [text] puede salir ahora ([now] en s). Siempre anota el intento.
  bool admit(String text, double now) {
    final prev = _last[text];
    _last[text] = now;
    if (_last.length > 64) {
      _last.removeWhere((_, t) => now - t > window);
    }
    return prev == null || now - prev > window;
  }

  void clear() => _last.clear();
}
