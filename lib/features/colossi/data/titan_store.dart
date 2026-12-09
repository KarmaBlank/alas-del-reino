import 'dart:convert';
import 'dart:io';

/// Guardado de los titanes (`colosales.md` §11.5):
/// `%APPDATA%\alas_del_reino\mundos\<semilla>\titanes.json` (lo escribe
/// quien juega solo o es anfitrión). Escritura atómica; si algo falla,
/// sigue sin quejarse.
class TitanStore {
  TitanStore({Directory? root}) : _override = root;

  final Directory? _override;

  File? _file(int seed) {
    final base =
        _override?.path ??
        (Platform.environment['APPDATA'] == null
            ? null
            : '${Platform.environment['APPDATA']}${Platform.pathSeparator}'
                  'alas_del_reino');
    if (base == null) return null;
    final s = Platform.pathSeparator;
    return File('$base${s}mundos$s$seed${s}titanes.json');
  }

  Map<String, Object?>? load(int seed) {
    try {
      final f = _file(seed);
      if (f == null || !f.existsSync()) return null;
      final data = jsonDecode(f.readAsStringSync());
      return data is Map<String, Object?> ? data : null;
    } catch (_) {
      return null;
    }
  }

  void save(int seed, Map<String, Object?> data) {
    try {
      final f = _file(seed);
      if (f == null) return;
      f.parent.createSync(recursive: true);
      final tmp = File('${f.path}.tmp');
      tmp.writeAsStringSync(jsonEncode(data));
      if (f.existsSync()) f.deleteSync();
      tmp.renameSync(f.path);
    } catch (_) {}
  }
}
