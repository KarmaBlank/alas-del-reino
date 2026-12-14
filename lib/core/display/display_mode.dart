/// Cómo se muestra el juego (`ui.md` §13.3, Ajustes ▸ Pantalla). Dart
/// puro: el nombre guardado, el texto del menú y las reglas de arranque y
/// de Alt+Enter.
enum DisplayMode {
  window('ventana', 'Ventana'),
  fullscreen('completa', 'Pantalla completa'),
  maximized('maximizada', 'Ventana maximizada');

  const DisplayMode(this.key, this.label);

  /// Lo que se guarda en `ajustes.json` y se manda al runner.
  final String key;

  /// Lo que dice el menú.
  final String label;

  static DisplayMode? parse(String? key) {
    for (final m in values) {
      if (m.key == key) return m;
    }
    return null;
  }

  /// Con qué arranca: lo guardado; la primera vez, pantalla completa.
  /// `--prueba` y los modos de foto ([test]) siempre en ventana: van al
  /// monitor 2 y no deben tapar nada.
  static DisplayMode initial({String? saved, required bool test}) {
    if (test) return DisplayMode.window;
    return parse(saved) ?? DisplayMode.fullscreen;
  }

  /// Alt+Enter: entra a pantalla completa o vuelve a [lastWindowed] (la
  /// ventana o la ventana maximizada de antes).
  DisplayMode toggled(DisplayMode lastWindowed) =>
      this == DisplayMode.fullscreen
      ? (lastWindowed == DisplayMode.fullscreen
            ? DisplayMode.window
            : lastWindowed)
      : DisplayMode.fullscreen;
}
