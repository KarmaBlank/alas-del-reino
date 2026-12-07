import 'dart:convert';
import 'dart:io';

import '../domain/equipment.dart';

/// Lo que el combate guarda entre partidas (`combate.md` §12).
class CombatSave {
  CombatSave({Equipment? equipment, Map<int, double>? hp, this.bird})
    : equipment = equipment ?? Equipment(),
      hp = hp ?? {};

  final Equipment equipment;

  /// Aguante de las criaturas del jugador fuera de pelea (por semilla).
  final Map<int, double> hp;

  /// Estado del ave (`mount.md` §16): null en partidas viejas.
  String? bird;

  static const version = 2;

  Map<String, Object?> toJson() => {
    'v': version,
    'equipo': equipment.toJson(),
    'ave': ?bird,
    'hp': {for (final e in hp.entries) '${e.key}': e.value},
  };

  factory CombatSave.fromJson(Map<String, Object?> j) {
    final eq = j['equipo'];
    final hp = <int, double>{};
    final raw = j['hp'];
    if (raw is Map) {
      for (final e in raw.entries) {
        final k = int.tryParse('${e.key}');
        final v = e.value;
        if (k != null && v is num) hp[k] = v.toDouble();
      }
    }
    return CombatSave(
      equipment: eq is Map
          ? Equipment.fromJson(eq.cast<String, Object?>())
          : Equipment(),
      hp: hp,
      bird: j['ave'] as String?,
    );
  }
}

/// Guarda [CombatSave] en `%APPDATA%\alas_del_reino\combate.json`. Si
/// falla, sigue sin quejarse.
class CombatStore {
  File? get _file {
    final base = Platform.environment['APPDATA'];
    if (base == null) return null;
    final sep = Platform.pathSeparator;
    return File('$base${sep}alas_del_reino${sep}combate.json');
  }

  /// Null si no había archivo (partida vieja o nueva).
  Future<CombatSave?> load() async {
    try {
      final f = _file;
      if (f == null || !await f.exists()) return null;
      final data = jsonDecode(await f.readAsString());
      return data is Map
          ? CombatSave.fromJson(data.cast<String, Object?>())
          : null;
    } catch (_) {
      return null;
    }
  }

  Future<void> save(CombatSave s) async {
    try {
      final f = _file;
      if (f == null) return;
      await f.parent.create(recursive: true);
      await f.writeAsString(jsonEncode(s.toJson()));
    } catch (_) {}
  }
}
