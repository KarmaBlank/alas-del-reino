import 'dart:convert';
import 'dart:io';

import '../../../core/session/test_mode.dart';
import '../domain/guide.dart';

/// Guarda el avance de la guía en `%APPDATA%\alas_del_reino\guia.json`
/// (`guia.md` §3). Si falla, sigue sin quejarse.
class GuideStore {
  static File? get _file {
    final base = Platform.environment['APPDATA'];
    if (base == null) return null;
    final sep = Platform.pathSeparator;
    return File('$base${sep}alas_del_reino${sep}guia.json');
  }

  static Guide load() {
    try {
      final f = _file;
      if (f == null || !f.existsSync()) return Guide();
      final data = jsonDecode(f.readAsStringSync());
      return data is Map<String, Object?> ? Guide.fromJson(data) : Guide();
    } catch (_) {
      return Guide();
    }
  }

  static void save(Guide g) {
    // `--prueba` no toca el avance de la guía de siempre.
    if (TestMode.on) return;
    try {
      final f = _file;
      if (f == null) return;
      f.parent.createSync(recursive: true);
      f.writeAsStringSync(jsonEncode(g.toJson()));
    } catch (_) {}
  }
}
