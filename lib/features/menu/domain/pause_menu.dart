/// El menú de pausa (`docs/specs/ui.md` §13): lo que abre Esc jugando.
/// Dart puro: qué hay en cada pantalla, cómo se navega con teclado y
/// cuándo se detiene el mundo. La vista solo lo dibuja.
library;

/// Las entradas de la pantalla principal, en orden.
enum PauseEntry {
  resume('Continuar'),
  map('Mapa'),
  inventory('Inventario'),
  codex('Códice'),
  options('Opciones'),
  friends('Jugar con amigos'),
  saveQuit('Guardar y salir');

  const PauseEntry(this.label);
  final String label;
}

/// Las pestañas de Opciones, en orden.
enum OptionsTab {
  graphics('Gráficos'),
  sound('Sonido'),
  controls('Controles'),
  accessibility('Accesibilidad'),
  language('Idioma');

  const OptionsTab(this.label);
  final String label;
}

enum PauseScreen { main, options }

/// Estado del menú. `open` en falso: no se dibuja ni se queda con teclas.
class PauseMenu {
  bool open = false;
  PauseScreen screen = PauseScreen.main;

  /// La entrada marcada en la principal (flechas y Enter).
  int selected = 0;
  OptionsTab tab = OptionsTab.graphics;

  /// En solo el mundo se detiene con el menú abierto; en una sala del
  /// coop sigue (los demás juegan, §13.1).
  static bool pausesWorld({required bool open, required bool inRoom}) =>
      open && !inRoom;

  PauseEntry get current => PauseEntry.values[selected];

  void show() {
    open = true;
    screen = PauseScreen.main;
    selected = 0;
  }

  void close() {
    open = false;
    screen = PauseScreen.main;
  }

  /// Esc: desde Opciones vuelve a la principal; desde la principal
  /// cierra (= Continuar); cerrado, abre.
  void escape() {
    if (!open) {
      show();
    } else if (screen == PauseScreen.options) {
      screen = PauseScreen.main;
      selected = PauseEntry.options.index;
    } else {
      close();
    }
  }

  /// ↑ / ↓ en la principal (da la vuelta); ← / → cambian de pestaña en
  /// Opciones.
  void move(int delta) {
    if (screen == PauseScreen.main) {
      final n = PauseEntry.values.length;
      selected = (selected + delta) % n;
      if (selected < 0) selected += n;
    } else {
      final n = OptionsTab.values.length;
      tab = OptionsTab.values[((tab.index + delta) % n + n) % n];
    }
  }

  /// Elegir una entrada (clic o Enter). Devuelve lo que la página debe
  /// hacer afuera del menú, o null si el menú lo resolvió solo (abrir
  /// Opciones). Toda entrada que sale al juego cierra el menú.
  PauseEntry? choose(PauseEntry e) {
    selected = e.index;
    if (e == PauseEntry.options) {
      screen = PauseScreen.options;
      return null;
    }
    // «Guardar y salir» deja el menú abierto hasta que el juego cierra.
    if (e != PauseEntry.saveQuit) close();
    return e;
  }
}
