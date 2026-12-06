import 'dart:convert';
import 'dart:io';

import '../domain/village_progress.dart';

/// Progreso en aldeas y liga, por planeta (`aldeas_y_liga.md` §12), en
/// `%APPDATA%\alas_del_reino\aldeas.json`: `{"<semilla>": {...}}`. Si no
/// se puede leer o escribir, sigue sin quejarse.
class VillageStore {
  VillageStore({File? file}) : _override = file;

  final File? _override;

  File? get _file {
    if (_override != null) return _override;
    final base = Platform.environment['APPDATA'];
    if (base == null) return null;
    return File('$base${Platform.pathSeparator}alas_del_reino'
        '${Platform.pathSeparator}aldeas.json');
  }

  Map<String, Object?> _readAll() {
    try {
      final f = _file;
      if (f == null || !f.existsSync()) return {};
      final data = jsonDecode(f.readAsStringSync());
      return data is Map<String, Object?> ? data : {};
    } catch (_) {
      return {};
    }
  }

  VillageProgress load(int seed) {
    try {
      final m = _readAll()['$seed'];
      if (m is! Map) return VillageProgress();
      return VillageProgress.fromJson(m.cast<String, Object?>());
    } catch (_) {
      return VillageProgress();
    }
  }

  void save(int seed, VillageProgress p) {
    try {
      final f = _file;
      if (f == null) return;
      final all = _readAll()..['$seed'] = p.toJson();
      f.parent.createSync(recursive: true);
      f.writeAsStringSync(jsonEncode(all));
    } catch (_) {
      // Sin disco: se pierde al cerrar, nada más.
    }
  }
}
