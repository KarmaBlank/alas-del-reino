import 'dart:convert';
import 'dart:io';

import '../../../core/session/test_mode.dart';
import '../../mount/domain/ride.dart';
import '../domain/equipment.dart';

/// Lo que el combate guarda entre partidas (`combate.md` §12).
class CombatSave {
  CombatSave({
    Equipment? equipment,
    Map<int, double>? hp,
    this.bird,
    this.mana,
    this.spell,
    this.aura = 0,
    this.auraTime = 0,
  })
    : equipment = equipment ?? Equipment(),
      hp = hp ?? {};

  final Equipment equipment;

  /// Aguante de las criaturas del jugador fuera de pelea (por semilla).
  final Map<int, double> hp;

  /// Estado del ave (`mount.md` §16): null en partidas viejas.
  String? bird;

  /// Maná y hechizo elegido (`combate.md` §17.5); el Aura escudo que
  /// queda (lo que absorbe y cuánto dura, §17.6).
  double? mana;
  String? spell;
  double aura, auraTime;

  static const version = 2;

  /// El estado del ave guardado. Sin dato: una partida vieja ([oldGame])
  /// conserva su ave; una nueva la encuentra salvaje (`combate.md` §12).
  BirdStatus birdStatus({required bool oldGame}) => switch (bird) {
    'domada' => BirdStatus.tame,
    'descansa' => BirdStatus.resting,
    'salvaje' => BirdStatus.wild,
    _ => oldGame ? BirdStatus.tame : BirdStatus.wild,
  };

  static String birdName(BirdStatus s) => switch (s) {
    BirdStatus.tame => 'domada',
    BirdStatus.resting => 'descansa',
    BirdStatus.wild => 'salvaje',
  };

  Map<String, Object?> toJson() => {
    'v': version,
    'equipo': equipment.toJson(),
    'ave': ?bird,
    'hp': {for (final e in hp.entries) '${e.key}': e.value},
    'mana': ?mana,
    'hechizo': ?spell,
    if (auraTime > 0) 'aura': [aura, auraTime],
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
      mana: (j['mana'] as num?)?.toDouble(),
      spell: j['hechizo'] as String?,
      aura: ((j['aura'] as List?)?.first as num?)?.toDouble() ?? 0,
      auraTime: ((j['aura'] as List?)?.last as num?)?.toDouble() ?? 0,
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

  /// Ya hay una partida de antes de v2 (`criaturas.json` o
  /// `jugador.json`).
  Future<bool> oldGame() async {
    try {
      final base = Platform.environment['APPDATA'];
      if (base == null) return false;
      final sep = Platform.pathSeparator;
      final dir = '$base${sep}alas_del_reino$sep';
      return await File('${dir}criaturas.json').exists() ||
          await File('${dir}jugador.json').exists();
    } catch (_) {
      return false;
    }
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
    if (TestMode.on) return; // `--prueba` no guarda (`guia.md` §6).
    try {
      final f = _file;
      if (f == null) return;
      await f.parent.create(recursive: true);
      await f.writeAsString(jsonEncode(s.toJson()));
    } catch (_) {}
  }
}
