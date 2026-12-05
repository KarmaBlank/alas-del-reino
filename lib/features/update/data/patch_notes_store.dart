import 'dart:convert';
import 'dart:io';

/// La última versión de las notas del parche que el jugador ya vio
/// (`distribution.md` §6), en `%APPDATA%\alas_del_reino\notas.json`. No se
/// borra al actualizar ni al desinstalar.
class PatchNotesStore {
  PatchNotesStore({File? file}) : _fileOverride = file;

  final File? _fileOverride;

  File? get _file {
    if (_fileOverride != null) return _fileOverride;
    final base = Platform.environment['APPDATA'];
    if (base == null) return null;
    final sep = Platform.pathSeparator;
    return File('$base${sep}alas_del_reino${sep}notas.json');
  }

  /// `''` si nunca abrió las notas.
  String loadSeen() {
    try {
      final f = _file;
      if (f == null || !f.existsSync()) return '';
      final data = jsonDecode(f.readAsStringSync());
      final v = data is Map ? data['vistas'] : null;
      return v is String ? v : '';
    } catch (_) {
      return '';
    }
  }

  void saveSeen(String version) {
    try {
      final f = _file;
      if (f == null) return;
      f.parent.createSync(recursive: true);
      f.writeAsStringSync(jsonEncode({'vistas': version}));
    } catch (_) {}
  }
}
