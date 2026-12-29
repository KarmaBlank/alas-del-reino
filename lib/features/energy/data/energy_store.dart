import 'dart:convert';
import 'dart:io';

import '../../../core/save/save_paths.dart';

/// Los hilos de cada mundo (`energia_y_maquinas.md` §9), en
/// `mundos\<semilla>\energia.json`. Escritura atómica; si algo falla,
/// sigue sin quejarse.
class EnergyStore {
  EnergyStore({Directory? root, this.name = 'energia.json'})
      : _override = root;

  /// El archivo dentro de la carpeta del mundo.
  final String name;

  final Directory? _override;

  File? _file(int seed) {
    final base = _override?.path ?? SavePaths.world;
    if (base == null) return null;
    return File([base, 'mundos', '$seed', name]
        .join(Platform.pathSeparator));
  }

  Map<String, Object?>? load(int seed) {
    try {
      final f = _file(seed);
      if (f == null || !f.existsSync()) return null;
      final d = jsonDecode(f.readAsStringSync());
      return d is Map<String, Object?> ? d : null;
    } catch (_) {
      return null;
    }
  }

  int _turn = 0;

  /// Guarda sin frenar el cuadro (el disco tardaba hasta 7 ms). Si mientras
  /// tanto entra otro guardado, este se descarta.
  Future<void> saveLater(int seed, Map<String, Object?> data) async {
    final turn = ++_turn;
    try {
      final f = _file(seed);
      if (f == null) return;
      final text = jsonEncode(data);
      await f.parent.create(recursive: true);
      final tmp = await File('${f.path}.$turn.tmp').writeAsString(text);
      if (turn != _turn) {
        await tmp.delete();
        return;
      }
      tmp.renameSync(f.path);
    } catch (_) {}
  }

  /// Guarda ya (al salir o cambiar de mundo).
  void save(int seed, Map<String, Object?> data) {
    _turn++;
    try {
      final f = _file(seed);
      if (f == null) return;
      f.parent.createSync(recursive: true);
      final tmp = File('${f.path}.tmp')..writeAsStringSync(jsonEncode(data));
      if (f.existsSync()) f.deleteSync();
      tmp.renameSync(f.path);
    } catch (_) {}
  }
}
