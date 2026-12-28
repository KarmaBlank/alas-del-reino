import 'dart:convert';
import 'dart:io';

import '../../../core/save/save_paths.dart';

/// Las mazmorras que resolvió este jugador en cada planeta
/// (`mazmorras.md` §4), en `mazmorras.json` del mundo. Si no se puede leer
/// o escribir, sigue sin quejarse.
class DungeonStore {
  DungeonStore({File? file}) : _override = file;

  final File? _override;

  File? get _file => _override ?? SavePaths.worldFile('mazmorras.json');

  Map<String, Object?> _all() {
    try {
      final f = _file;
      if (f == null || !f.existsSync()) return {};
      final d = jsonDecode(f.readAsStringSync());
      return d is Map<String, Object?> ? d : {};
    } catch (_) {
      return {};
    }
  }

  Set<int> load(int seed) {
    final l = _all()['$seed'];
    return l is List
        ? {
            for (final x in l)
              if (x is num) x.toInt(),
          }
        : {};
  }

  void save(int seed, Set<int> cleared) {
    try {
      final f = _file;
      if (f == null) return;
      final all = _all()..['$seed'] = (cleared.toList()..sort());
      f.parent.createSync(recursive: true);
      f.writeAsStringSync(jsonEncode(all));
    } catch (_) {}
  }
}
