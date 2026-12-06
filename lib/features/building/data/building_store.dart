import 'dart:convert';
import 'dart:io';

/// Guardado de la fase 9 (`construccion.md` §12), en
/// `%APPDATA%\alas_del_reino\`:
///
/// - `mundos/<semilla>/bases.json`: bases, piezas, cofres, macetas y la
///   lista de deshacer (lo escribe quien es anfitrión o juega solo);
/// - `jugador_construccion.json`: equipo del ave, alforjas y en qué base
///   está el establo de cada mundo.
///
/// Escritura atómica; si algo falla, sigue sin quejarse.
class BuildingStore {
  BuildingStore({Directory? root}) : _override = root;

  final Directory? _override;

  Directory? get _root {
    if (_override != null) return _override;
    final base = Platform.environment['APPDATA'];
    if (base == null) return null;
    return Directory('$base${Platform.pathSeparator}alas_del_reino');
  }

  File? _file(List<String> parts) {
    final r = _root;
    if (r == null) return null;
    return File([r.path, ...parts].join(Platform.pathSeparator));
  }

  Map<String, Object?>? _read(List<String> parts) {
    try {
      final f = _file(parts);
      if (f == null || !f.existsSync()) return null;
      final data = jsonDecode(f.readAsStringSync());
      return data is Map<String, Object?> ? data : null;
    } catch (_) {
      return null;
    }
  }

  void _write(List<String> parts, Map<String, Object?> data) {
    try {
      final f = _file(parts);
      if (f == null) return;
      f.parent.createSync(recursive: true);
      final tmp = File('${f.path}.tmp');
      tmp.writeAsStringSync(jsonEncode(data));
      if (f.existsSync()) f.deleteSync();
      tmp.renameSync(f.path);
    } catch (_) {}
  }

  Map<String, Object?>? loadWorld(int seed) =>
      _read(['mundos', '$seed', 'bases.json']);
  void saveWorld(int seed, Map<String, Object?> data) =>
      _write(['mundos', '$seed', 'bases.json'], data);

  Map<String, Object?>? loadPlayer() => _read(['jugador_construccion.json']);
  void savePlayer(Map<String, Object?> data) =>
      _write(['jugador_construccion.json'], {'version': 1, ...data});
}
