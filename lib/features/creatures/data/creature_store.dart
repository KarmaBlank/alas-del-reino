import 'dart:convert';
import 'dart:io';

import '../domain/codex.dart';
import '../domain/companion.dart';
import '../domain/planet_codex.dart';

/// Partida de criaturas del jugador (`criaturas.md` §9.3), por planeta,
/// en `%APPDATA%\alas_del_reino\criaturas.json`:
/// `{"<semilla>": {"codice": {...}, "grupo": {...}, "domadas": [ids]}}`,
/// más `"huevos"` con los huevos (`criaturas.md` §16.5) y `"modo"`:
/// `"planeta"` si su Códice es el generado (`fauna_por_planeta.md` §6).
/// Una partida sin `"modo"` es de antes: sigue en modo clásico.
/// Si no se puede leer o escribir, sigue sin quejarse.
class CreatureStore {
  CreatureStore({File? file}) : _override = file;

  final File? _override;

  File? get _file {
    if (_override != null) return _override;
    final base = Platform.environment['APPDATA'];
    if (base == null) return null;
    return File('$base${Platform.pathSeparator}alas_del_reino'
        '${Platform.pathSeparator}criaturas.json');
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

  /// El modo del Códice de [seed]: clásico si la partida ya existía sin
  /// modo; generado si es nueva o ya lo era.
  CodexMode modeOf(int seed) {
    final m = _readAll()['$seed'];
    if (m is! Map) return CodexMode.planet;
    return m['modo'] == 'planeta' ? CodexMode.planet : CodexMode.classic;
  }

  (Codex, CompanionParty, Set<String>) load(int seed) {
    try {
      final m = _readAll()['$seed'];
      if (m is! Map) return (Codex(), CompanionParty(), <String>{});
      final codex = m['codice'] is Map
          ? Codex.fromJson((m['codice'] as Map).cast<String, Object?>())
          : Codex();
      final party = m['grupo'] is Map
          ? CompanionParty.fromJson((m['grupo'] as Map).cast<String, Object?>())
          : CompanionParty();
      final tamed = {
        for (final x in (m['domadas'] as List? ?? const [])) '$x',
      };
      return (codex, party, tamed);
    } catch (_) {
      return (Codex(), CompanionParty(), <String>{});
    }
  }

  /// Los huevos guardados de [seed] (`EggState.toJson`), o null.
  Map<String, Object?>? loadEggs(int seed) {
    try {
      final m = _readAll()['$seed'];
      if (m is! Map || m['huevos'] is! Map) return null;
      return (m['huevos'] as Map).cast<String, Object?>();
    } catch (_) {
      return null;
    }
  }

  void save(
    int seed,
    Codex codex,
    CompanionParty party,
    Set<String> tamed, {
    Map<String, Object?>? eggs,
  }) {
    try {
      final f = _file;
      if (f == null) return;
      final all = _readAll()
        ..['$seed'] = {
          'codice': codex.toJson(),
          'grupo': party.toJson(),
          'domadas': tamed.toList()..sort(),
          'huevos': ?eggs,
          'modo': PlanetCodex.active.isClassic ? 'clasico' : 'planeta',
        };
      f.parent.createSync(recursive: true);
      f.writeAsStringSync(jsonEncode(all));
    } catch (_) {}
  }
}
