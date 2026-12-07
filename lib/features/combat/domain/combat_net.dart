import 'dart:convert';
import 'dart:typed_data';

import '../../creatures/domain/creature_state_codec.dart';
import 'action_fight.dart';
import 'fight_zone.dart';
import 'melee.dart';
import 'mount_moves.dart';

/// Mensajes de la sala para criaturas y peleas (`combate.md` §10). Viajan
/// por `sendGame` como mapas; aquí se arman y se leen (Dart puro).
abstract final class CombatNet {
  // ── Peleas (`combate.md` §11; la cuenta la lleva el anfitrión) ──

  /// Zona abierta con su pelea y qué criatura es cada salvaje.
  static Map<String, Object?> zone(
    FightZone z,
    ActionFight f,
    Map<String, String> wildKeys,
  ) => {'k': 'f6zona', 'z': z.toJson(), 'b': f.toJson(), 'wk': wildKeys};

  /// Estado de la pelea con los eventos nuevos (a 10 Hz).
  static Map<String, Object?> battle(ActionFight f, List<FightEvent> events) => {
    'k': 'f6bat',
    'b': f.toJson(),
    'ev': [for (final e in events) e.toJson()],
  };

  static Map<String, Object?> end(int zoneId, FightResult r) => {
    'k': 'f6fin',
    'z': zoneId,
    'r': r.index,
  };

  /// Un golpe tuyo (arma o flecha) a una salvaje: tu PC lo resolvió.
  static Map<String, Object?> damage(int zoneId, String wild, PlayerHit h) => {
    'k': 'f6dano',
    'z': zoneId,
    'w': wild,
    'h': h.toJson(),
  };

  /// Cómo te fue contra el golpe de [wild] (parry, bloqueo, golpe).
  static Map<String, Object?> guard(int zoneId, String wild, GuardResult r) => {
    'k': 'f6golpe',
    'z': zoneId,
    'w': wild,
    'r': r.index,
  };

  /// El golpe de [wild] alcanzó a tu montura (no esquivó).
  static Map<String, Object?> mountHit(int zoneId, String wild, double weight) => {
    'k': 'f6mont',
    'z': zoneId,
    'w': wild,
    'p': weight,
  };

  /// Q: sueltas la habilidad de tu criatura contra [wild].
  static Map<String, Object?> ability(int zoneId, String? wild) => {
    'k': 'f6hab',
    'z': zoneId,
    'w': ?wild,
  };

  /// Un hechizo de apoyo (`combate.md` §17.6): curar y el aura los
  /// aplica cada PC a su jugador si está cerca de [at]; sanar y vigor
  /// los aplica el anfitrión a la criatura de quien lo lanzó.
  static Map<String, Object?> spell(
    String id,
    List<double> at,
    double charge, {
    int? zoneId,
  }) => {'k': 'f6hech', 's': id, 'p': at, 'c': charge, 'z': ?zoneId};

  /// Montado: la montura hace [move] contra [targets].
  static Map<String, Object?> mountMove(
    int zoneId,
    MountMove move,
    List<String> targets,
  ) => {'k': 'f6mov', 'z': zoneId, 'm': move.index, 't': targets};

  /// V en la pelea: tu criatura nueva (null: ninguna).
  static Map<String, Object?> swap(
    int zoneId,
    Map<String, Object?>? creature, {
    bool mounted = false,
  }) => {'k': 'f6cria', 'z': zoneId, 'c': creature, 'm': mounted};

  /// Entras (con tu criatura, si la traes) o sales.
  static Map<String, Object?> enter(
    int zoneId,
    Map<String, Object?>? creature, {
    bool mounted = false,
  }) => {'k': 'f6entra', 'z': zoneId, 'c': creature, 'm': mounted};
  static Map<String, Object?> leave(int zoneId) => {'k': 'f6sale', 'z': zoneId};

  /// Abres una pelea: tu golpe conectó ([hit] o [move]) o el tajo de la
  /// salvaje te conectó ([ambush]).
  static Map<String, Object?> challenge(
    String wildKey,
    Map<String, Object?>? creature, {
    required bool ambush,
    bool mounted = false,
    bool air = false,
    PlayerHit? hit,
    MountMove? move,
    List<String> targets = const [],
  }) => {
    'k': 'f6reto',
    'w': wildKey,
    'c': creature,
    'm': mounted,
    'em': ambush,
    'ai': air,
    if (hit != null) 'h': hit.toJson(),
    if (move != null) 'mv': move.index,
    if (targets.isNotEmpty) 'mt': targets,
  };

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
