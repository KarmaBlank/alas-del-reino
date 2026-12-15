import 'dart:io';

/// Dónde se guarda todo (`mundos.md` §3). Antes cada guardado armaba
/// `%APPDATA%\alas_del_reino` por su cuenta; ahora lo de la partida va a la
/// carpeta del mundo elegido y lo del jugador de la máquina (ajustes, coop,
/// notas de versión, la lista de mundos) a la raíz.
///
/// «Mi primer mundo» (la partida de antes de los mundos) usa la raíz tal
/// cual: no se mueve ni se copia nada. Los mundos nuevos van a
/// `partidas\<id>\`, con la misma forma por dentro.
abstract final class SavePaths {
  static String get _sep => Platform.pathSeparator;

  /// La carpeta del mundo dentro de `partidas\` (null: la raíz).
  static String? _world;

  /// `%APPDATA%\alas_del_reino` (null sin APPDATA). Se lee en cada uso:
  /// `--prueba` relanza con otro APPDATA.
  static String? get root {
    final base = Platform.environment['APPDATA'];
    if (base == null) return null;
    return '$base${_sep}alas_del_reino';
  }

  /// La carpeta de la partida de ahora.
  static String? get world {
    final r = root;
    if (r == null) return null;
    final w = _world;
    return w == null ? r : '$r${_sep}partidas$_sep$w';
  }

  /// El id de carpeta del mundo de ahora (null: la raíz).
  static String? get worldFolder => _world;

  /// Elige la carpeta del mundo (antes de cargar nada).
  static void useWorld(String? folder) =>
      _world = (folder == null || folder.isEmpty) ? null : folder;

  /// `world` + [name] (null sin APPDATA).
  static File? worldFile(String name) {
    final w = world;
    return w == null ? null : File('$w$_sep$name');
  }

  /// `root` + [name] (null sin APPDATA).
  static File? rootFile(String name) {
    final r = root;
    return r == null ? null : File('$r$_sep$name');
  }
}
