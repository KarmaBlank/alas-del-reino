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

  static double? loadSensitivity() {
    try {
      final f = _file;
      if (f == null || !f.existsSync()) return null;
      final data = jsonDecode(f.readAsStringSync()) as Map<String, Object?>;
      return (data['sensibilidad_camara'] as num?)?.toDouble();
    } catch (_) {
      return null;
    }
  }

  static void saveSensitivity(double value) {
    try {
      final f = _file;
      if (f == null) return;
      f.parent.createSync(recursive: true);
      f.writeAsStringSync(jsonEncode({'sensibilidad_camara': value}));
    } catch (_) {}
  }
}
