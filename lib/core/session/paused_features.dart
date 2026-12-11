/// Lo que el dueño dejó **en pausa** (2026-12-11): se esconde del juego
/// sin borrar el código ni cambiar el mundo de la semilla (los sitios
/// siguen en el atlas y las aldeas igual). `--con-carreras` y
/// `--con-liga` lo vuelven a mostrar para probar.
abstract final class Paused {
  /// Las carreras: pistas de tierra y agua con su altar, los arcos de
  /// vuelo, la carrera de vuelo con C y las arenas de duelo
  /// (`carreras_tierra_agua.md`, `aldeas_y_liga.md` §arenas).
  static bool races = true;

  /// La liga: los 8 maestros, el consejo y el campeón
  /// (`aldeas_y_liga.md`).
  static bool league = true;

  /// «Minar» de las ayudantes (`granja.md` §9.1): nada de mineros
  /// contratados; la minería es simple y la haces tú con el pico, y las
  /// ayudantes solo viven y trabajan en la base. `FarmJob.mine` y sus
  /// viajes siguen en el código, solo no se ofrecen.
  static bool helperMining = true;
}
