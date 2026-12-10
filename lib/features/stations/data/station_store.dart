import 'dart:convert';
import 'dart:io';

/// Guardado de las colas (`estaciones.md` §5), en
/// `%APPDATA%\alas_del_reino\mundos\<semilla>\estaciones.json`, junto a
/// `bases.json`. Lo escribe quien es anfitrión o juega solo. Escritura
/// atómica; si algo falla, sigue sin quejarse.
class StationStore {
  StationStore({Directory? root}) : _override = root;

  final Directory? _override;

  File? _file(int seed) {
    final base = _override?.path ??
        switch (Platform.environment['APPDATA']) {
          final a? => '$a${Platform.pathSeparator}alas_del_reino',
          null => null,
        };
    if (base == null) return null;
    return File(
        [base, 'mundos', '$seed', 'estaciones.json'].join(Platform.pathSeparator));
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
