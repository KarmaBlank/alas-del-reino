import 'dart:convert';
import 'dart:typed_data';

import '../../creatures/domain/creature_state_codec.dart';
import 'fight_zone.dart';
import 'phase_battle.dart';

/// Mensajes de la sala para criaturas y peleas (`combate.md` §10). Viajan
/// por `sendGame` como mapas; aquí se arman y se leen (Dart puro).
abstract final class CombatNet {
  // ── Peleas (fase 6, manda el anfitrión) ──

  /// Zona abierta con su batalla y qué criatura es cada salvaje.
  static Map<String, Object?> zone(
    FightZone z,
    PhaseBattle b,
    Map<String, String> wildKeys,
  ) => {'k': 'f6zona', 'z': z.toJson(), 'b': b.toJson(), 'wk': wildKeys};

  /// Estado de la batalla con los eventos nuevos.
  static Map<String, Object?> battle(
    PhaseBattle b,
    List<BattleEvent> events, {
    double turnLeft = 30,
    String? threatPlayer,
    double threatLeft = 0,
  }) => {
    'k': 'f6bat',
    'b': b.toJson(),
    'ev': [for (final e in events) e.toJson()],
    'tl': turnLeft,
    'tp': ?threatPlayer,
    if (threatPlayer != null) 'tt': threatLeft,
  };

  static Map<String, Object?> end(int zoneId, BattleResult r) => {
    'k': 'f6fin',
    'z': zoneId,
    'r': r.index,
  };

  /// Un invitado manda un comando.
  static Map<String, Object?> command(int zoneId, BattleCommand c) => {
    'k': 'f6cmd',
    'z': zoneId,
    'c': c.toJson(),
  };

  /// Un invitado entra (con su criatura) o sale.
  static Map<String, Object?> enter(
    int zoneId,
    Map<String, Object?> creature,
  ) => {'k': 'f6entra', 'z': zoneId, 'c': creature};
  static Map<String, Object?> leave(int zoneId) => {'k': 'f6sale', 'z': zoneId};

  /// La PC del jugador dice si la marca le pegó.
  static Map<String, Object?> hitReport(int zoneId, {required bool hit}) => {
    'k': 'f6golpe',
    'z': zoneId,
    'h': hit,
  };

  /// Un invitado desafía a una salvaje (el anfitrión decide).
  static Map<String, Object?> challenge(
    String wildKey,
    Map<String, Object?> creature, {
    required bool ambush,
    bool air = false,
  }) => {'k': 'f6reto', 'w': wildKey, 'c': creature, 'em': ambush, 'ai': air};

  // ── Criaturas (fase 7) ──

  /// Salvajes del anfitrión: estados de 16 bytes en base64, con su clave,
  /// especie y semilla (así el invitado arma el mismo cuerpo). Las
  /// posiciones van relativas a [origin] (el jugador del anfitrión).
  static Map<String, Object?> wilds(
    List<double> origin,
    List<WildEntry> list,
  ) => {
    'k': 'f7salv',
    'o': origin,
    's': [
      for (final w in list)
        [w.key, w.species, w.seed, base64Encode(w.state.encode())],
    ],
  };

  static (List<double>, List<WildEntry>) readWilds(Map<String, Object?> d) => (
    [
      for (final v in (d['o'] as List? ?? const [0, 0, 0]))
        (v as num).toDouble(),
    ],
    [
      for (final e in (d['s'] as List? ?? const []))
        (
          key: (e as List)[0] as String,
          species: (e[1] as num).toInt(),
          seed: (e[2] as num).toInt(),
          state: WildCreatureState.decode(
            Uint8List.fromList(base64Decode(e[3] as String)),
          ),
        ),
    ],
  );

  /// La compañera de un jugador (12 bytes en base64).
  static Map<String, Object?> companion(CompanionSnapshot c) => {
    'k': 'f7comp',
    'c': base64Encode(c.encode()),
  };

  static CompanionSnapshot readCompanion(Map<String, Object?> d) =>
      CompanionSnapshot.decode(
        Uint8List.fromList(base64Decode(d['c']! as String)),
      );
}
