import 'dart:convert';
import 'dart:io';

/// Lo que juntó cada jugador, por planeta (`coop_loop.md` §2), en
/// `%APPDATA%\alas_del_reino\progreso.json`:
/// `{"<semilla>": {"plumas": [..], "santuarios": [..], "premio": n}}`.
/// Si no se puede leer o escribir, sigue sin quejarse.
class ProgressStore {
  ProgressStore({File? file}) : _override = file;

  final File? _override;

  File? get _file {
    if (_override != null) return _override;
    final base = Platform.environment['APPDATA'];
    if (base == null) return null;
    return File('$base${Platform.pathSeparator}alas_del_reino'
        '${Platform.pathSeparator}progreso.json');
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

  /// El progreso del planeta [seed].
  PlanetProgress load(int seed) {
    final m = _readAll()['$seed'];
    if (m is! Map) return PlanetProgress();
    Set<int> ints(Object? v) =>
        v is List ? {for (final x in v) if (x is num) x.toInt()} : <int>{};
    return PlanetProgress(
      feathers: ints(m['plumas']),
      shrines: ints(m['santuarios']),
      bonus: (m['premio'] as num?)?.toInt() ?? 0,
    );
  }

  void save(int seed, PlanetProgress p) {
    try {
      final f = _file;
      if (f == null) return;
      final all = _readAll()
        ..['$seed'] = {
          'plumas': p.feathers.toList()..sort(),
          'santuarios': p.shrines.toList()..sort(),
          'premio': p.bonus,
        };
      f.parent.createSync(recursive: true);
      f.writeAsStringSync(jsonEncode(all));
    } catch (_) {}
  }
}

class PlanetProgress {
  PlanetProgress({Set<int>? feathers, Set<int>? shrines, this.bonus = 0})
      : feathers = feathers ?? {},
        shrines = shrines ?? {};

  /// Las plumas tomadas (por su número).
  final Set<int> feathers;

  /// Los santuarios despiertos.
  final Set<int> shrines;

  /// Plumas de premio (al despertar santuarios).
  int bonus;

  int get total => feathers.length + bonus;
}
