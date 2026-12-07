import 'dart:convert';
import 'dart:io';

import '../../../core/session/test_mode.dart';

/// Guardado de la fase 3 (`recursos.md` §10.3), en
/// `%APPDATA%\alas_del_reino\`:
///
/// - `jugador.json`: inventario, recetas conocidas, casilla elegida.
/// - `mundos/<semilla>/cambios.json`: los cambios del mundo (los escribe
///   quien es anfitrión o juega solo).
/// - `mundos/<semilla>/reaparicion.json`: tus puntos de reaparición.
///
/// Escritura atómica (archivo temporal y renombrar). Si algo falla, sigue
/// sin quejarse: el juego no se cae por no poder guardar.
class CampStore {
  CampStore({Directory? root}) : _override = root;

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
    // `--prueba` no guarda nada de aquí (jugador, mundo, granja, voxels,
    // agua, fauna): la partida de siempre queda igual (`guia.md` §6).
    if (TestMode.on) return;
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

  /// Un archivo cualquiera bajo la carpeta del juego (lo usa la fase 8:
  /// `comidas.json` y `mundos/<semilla>/fauna.json`).
  Map<String, Object?>? readJson(List<String> parts) => _read(parts);
  void writeJson(List<String> parts, Map<String, Object?> data) =>
      _write(parts, data);

  Map<String, Object?>? loadPlayer() => _read(['jugador.json']);
  void savePlayer(Map<String, Object?> data) =>
      _write(['jugador.json'], {'version': 1, ...data});

  Map<String, Object?>? loadWorld(int seed) =>
      _read(['mundos', '$seed', 'cambios.json']);
  void saveWorld(int seed, Map<String, Object?> data) =>
      _write(['mundos', '$seed', 'cambios.json'], data);

  Object? loadRespawn(int seed) =>
      _read(['mundos', '$seed', 'reaparicion.json'])?['puntos'];
  void saveRespawn(int seed, Object data) => _write(
      ['mundos', '$seed', 'reaparicion.json'], {'version': 1, 'puntos': data});
}
