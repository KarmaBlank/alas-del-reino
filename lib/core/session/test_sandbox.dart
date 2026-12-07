import 'dart:io';

/// `--prueba` con un guardado aparte y desechable (`guia.md` §6).
///
/// Todos los guardados del juego viven bajo `%APPDATA%\alas_del_reino\`
/// y cada sistema arma su ruta con la variable `APPDATA`. Para que nada
/// de una partida de prueba (jugador, bases y piezas, cofres, granja,
/// agua, criaturas…) toque el guardado real, el juego se vuelve a lanzar
/// a sí mismo con `APPDATA` apuntando a una carpeta de prueba **nueva**
/// (se borra en cada arranque) y este proceso se cierra antes de abrir
/// la ventana. Solo se copian los ajustes (calidad, ave, cámara, música).
abstract final class TestSandbox {
  /// Marca del proceso ya aislado (evita relanzar sin fin).
  static const flag = 'WORLDLOOM_PRUEBA';

  /// La carpeta que hace de `APPDATA` en la prueba: junto a la real, una
  /// por jugador (`--jugador N`, para dos copias en esta PC).
  static String rootFor(String appData, List<String> args) {
    final i = args.indexOf('--jugador');
    final n = i >= 0 && i + 1 < args.length ? int.tryParse(args[i + 1]) : null;
    final suffix = n == null || n == 1 ? '' : '_$n';
    return '$appData${Platform.pathSeparator}alas_del_reino_prueba$suffix';
  }

  /// Los archivos del guardado real que pasan a la prueba (solo ajustes).
  static const copied = ['ajustes.json'];

  /// Si este proceso ya corre aislado.
  static bool get isolated => Platform.environment[flag] == '1';

  /// Relanza el juego aislado. true: lanzó la copia y este proceso debe
  /// cerrarse. false: ya está aislado o no se pudo (sigue aquí; los
  /// guardados de la fase 3, criaturas, combate y guía igual se frenan
  /// con `TestMode`).
  static Future<bool> relaunch(List<String> args) async {
    if (isolated || !Platform.isWindows) return false;
    final real = Platform.environment['APPDATA'];
    if (real == null) return false;
    final sep = Platform.pathSeparator;
    try {
      final root = Directory(rootFor(real, args));
      if (root.existsSync()) root.deleteSync(recursive: true);
      final game = Directory('${root.path}${sep}alas_del_reino')
        ..createSync(recursive: true);
      for (final name in copied) {
        final f = File('$real${sep}alas_del_reino$sep$name');
        if (f.existsSync()) f.copySync('${game.path}$sep$name');
      }
      await Process.start(
        Platform.resolvedExecutable,
        args,
        environment: {'APPDATA': root.path, flag: '1'},
        mode: ProcessStartMode.detached,
      );
      return true;
    } catch (_) {
      return false;
    }
  }
}
