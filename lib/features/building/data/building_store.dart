import 'dart:convert';
import 'dart:io';
import '../../../core/save/save_paths.dart';
import '../domain/build_state.dart';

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
    final base = SavePaths.world;
    if (base == null) return null;
    return Directory(base);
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

  /// El mundo guardado. Si es de antes de v3 (`construccion_v3.md` §9:
  /// la migración devuelve los bloques y cambia cimientos), primero lo
  /// copia a `bases.json.pre_v3.bak` junto al original, una sola vez.
  Map<String, Object?>? loadWorld(int seed) {
    final parts = ['mundos', '$seed', 'bases.json'];
    final d = _read(parts);
    if (d != null && needsBackup(d)) backupPreV3(seed);
    return d;
  }

  /// Si [d] se migra al cargarlo (formato de antes de v3).
  static bool needsBackup(Map<String, Object?> d) {
    final v = d['v'];
    return (v is num ? v.toInt() : 0) < BuildState.formatVersion;
  }

  /// Copia `bases.json` a `bases.json.pre_v3.bak` (sin pisar una copia
  /// que ya esté). Devuelve el archivo de respaldo, o null si no se pudo.
  File? backupPreV3(int seed) {
    try {
      final f = _file(['mundos', '$seed', 'bases.json']);
      if (f == null || !f.existsSync()) return null;
      final bak = File('${f.path}.pre_v3.bak');
      if (!bak.existsSync()) f.copySync(bak.path);
      return bak;
    } catch (_) {
      return null;
    }
  }

  void saveWorld(int seed, Map<String, Object?> data) =>
      _write(['mundos', '$seed', 'bases.json'], data);

  Map<String, Object?>? loadPlayer() => _read(['jugador_construccion.json']);
  void savePlayer(Map<String, Object?> data) =>
      _write(['jugador_construccion.json'], {'version': 1, ...data});
}
