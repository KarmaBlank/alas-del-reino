import 'package:flutter/foundation.dart';

import '../domain/pause_menu.dart';

/// El menú de pausa para la vista: [PauseMenu] y avisa cada cambio.
class PauseMenuController extends ChangeNotifier {
  final PauseMenu state = PauseMenu();

  bool get open => state.open;

  void escape() => _do(state.escape);
  void close() => _do(state.close);
  void move(int delta) => _do(() => state.move(delta));
  void pickTab(OptionsTab t) => _do(() => state.tab = t);
  void back() => _do(() {
    if (state.screen == PauseScreen.options) state.escape();
  });

  /// Elige y avisa; devuelve lo que la página debe hacer (o null).
  PauseEntry? choose(PauseEntry e) {
    final r = state.choose(e);
    notifyListeners();
    return r;
  }

  void _do(VoidCallback f) {
    f();
    notifyListeners();
  }
}
