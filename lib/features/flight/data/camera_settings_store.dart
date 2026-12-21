import 'dart:convert';
import 'dart:io';

/// Guarda los ajustes de la cámara entre partidas (`camera.md` §6), en
/// `%APPDATA%\alas_del_reino\ajustes.json`. Si no se puede leer o
/// escribir, sigue con los valores por defecto sin quejarse.
class CameraSettingsStore {
  static File? get _file {
    final base = Platform.environment['APPDATA'];
    if (base == null) return null;
    return File('$base${Platform.pathSeparator}alas_del_reino'
        '${Platform.pathSeparator}ajustes.json');
  }

  static Map<String, Object?> _read() {
    try {
      final f = _file;
      if (f == null || !f.existsSync()) return {};
      final data = jsonDecode(f.readAsStringSync());
      return data is Map<String, Object?> ? data : {};
    } catch (_) {
      return {};
    }
  }

  static void _write(String key, Object? value) {
    try {
      final f = _file;
      if (f == null) return;
      final data = _read()..[key] = value;
      f.parent.createSync(recursive: true);
      f.writeAsStringSync(jsonEncode(data));
    } catch (_) {}
  }

  static double? loadSensitivity() =>
      (_read()['sensibilidad_camara'] as num?)?.toDouble();

  static void saveSensitivity(double value) =>
      _write('sensibilidad_camara', value);

  /// Campo de visión en primera persona (grados).
  static double? loadFirstPersonFov() =>
      (_read()['fov_primera_persona'] as num?)?.toDouble();

  static void saveFirstPersonFov(double value) =>
      _write('fov_primera_persona', value);

  /// Calidad gráfica (`render_quality.md`): `auto`, `high`, `medium`, `low`.
  static String? loadQuality() => _read()['calidad'] as String?;

  static void saveQuality(String value) => _write('calidad', value);

  /// Tope de FPS (`render_quality.md` §4): 30, 60 o null (sin tope).
  static double? loadFpsLimit() =>
      (_read()['limite_fps'] as num?)?.toDouble();

  static void saveFpsLimit(double? value) => _write('limite_fps', value);

  /// Distancia de dibujado (`rendimiento.md` §9.7): `short`, `medium`,
  /// `long`.
  static String? loadDrawDistance() => _read()['distancia_dibujo'] as String?;

  static void saveDrawDistance(String value) =>
      _write('distancia_dibujo', value);

  /// El ave que elegiste (semilla del genoma, `mount.md` §14.7).
  static int? loadBird() => (_read()['ave'] as num?)?.toInt();

  static void saveBird(int seed) => _write('ave', seed);

  /// Controles (`flight.md`): invertir el vuelo, invertir el mouse y
  /// manejar el ave con la cámara.
  static bool loadFlag(String key) => _read()[key] == true;

  static void saveFlag(String key, bool value) => _write(key, value);

  /// Un número suelto de Opciones (p. ej. `tamano_interfaz`, `ui.md`
  /// §13.3).
  static double? loadNumber(String key) =>
      (_read()[key] as num?)?.toDouble();

  static void saveNumber(String key, double value) => _write(key, value);

  /// Pantalla: `ventana`, `completa` o `maximizada` (`ui.md` §13.3).
  static String? loadDisplay() => _read()['pantalla'] as String?;

  static void saveDisplay(String key) => _write('pantalla', key);
}
