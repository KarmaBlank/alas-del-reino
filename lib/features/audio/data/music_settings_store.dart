import 'dart:convert';
import 'dart:io';

/// Los volúmenes de la música y del ambiente entre partidas (`audio.md`
/// §8.4, §9.2), en el mismo
/// `%APPDATA%\alas_del_reino\ajustes.json` de la cámara, con su propia
/// clave. Si no se puede leer o escribir, sigue con el de siempre.
abstract final class MusicSettingsStore {
  static const _key = 'volumen_musica';
  static const _ambientKey = 'volumen_ambiente';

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

  /// 0..1, o null si nunca se cambió.
  static double? loadVolume() => (_read()[_key] as num?)?.toDouble();

  static void saveVolume(double value) => _save(_key, value);

  /// Volumen del ambiente: 0..1, o null si nunca se cambió.
  static double? loadAmbientVolume() =>
      (_read()[_ambientKey] as num?)?.toDouble();

  static void saveAmbientVolume(double value) => _save(_ambientKey, value);

  static void _save(String key, double value) {
    try {
      final f = _file;
      if (f == null) return;
      final data = _read()..[key] = value;
      f.parent.createSync(recursive: true);
      f.writeAsStringSync(jsonEncode(data));
    } catch (_) {}
  }
}
