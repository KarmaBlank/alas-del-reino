import 'duel.dart';
import 'village_progress.dart';

/// Un rival de la liga (`aldeas_y_liga.md` §8): maestro, consejero o
/// campeón.
class LeagueMember {
  const LeagueMember({
    required this.slot,
    required this.kind,
    required this.name,
    required this.villageId,
    required this.element,
    required this.level,
    required this.team,
    this.villagerId,
  });

  /// 0–7 maestros, 0–3 consejo, 0 campeón.
  final int slot;
  final DuelKind kind;
  final String name;

  /// La aldea del maestro (o la ciudad, para el consejo y el campeón).
  final int villageId;

  /// El aldeano que lo encarna (los maestros), o null.
  final String? villagerId;

  /// Elemento (nombre de `CreatureElement`) o «arrecife».
  final String element;
  final int level;
  final List<DuelCreature> team;

  String get id => switch (kind) {
    DuelKind.master => 'maestro:$slot',
    DuelKind.council => 'consejo:$slot',
    _ => 'campeon',
  };

  String get title => switch (kind) {
    DuelKind.master => 'Maestro $name ($elementLabel)',
    DuelKind.council => 'Consejo: $name ($elementLabel)',
    _ => 'Campeón $name',
  };

  String get elementLabel => elementLabels[element] ?? element;

  static const elementLabels = {
    'fire': 'fuego',
    'wind': 'viento',
    'water': 'agua',
    'plant': 'planta',
    'earth': 'tierra',
    'stone': 'piedra',
    'light': 'luz',
    'arrecife': 'arrecife',
  };
}

/// La liga del mundo: 8 maestros en cualquier orden, el consejo de 4 y el
/// campeón en la ciudad.
class League {
  const League({
    required this.masters,
    required this.council,
    required this.champion,
    required this.cityId,
  });

  final List<LeagueMember> masters;
  final List<LeagueMember> council;
  final LeagueMember champion;
  final int cityId;

  static const badgesNeeded = 8;

  LeagueMember? member(String id) {
    for (final m in [...masters, ...council, champion]) {
      if (m.id == id) return m;
    }
    return null;
  }

  /// Si [p] puede retar a [m] ahora (y si no, por qué).
  String? blocked(LeagueMember m, VillageProgress p) {
    switch (m.kind) {
      case DuelKind.master:
        return p.badges.contains(m.slot) ? 'Ya tienes su insignia' : null;
      case DuelKind.council:
        if (p.badges.length < badgesNeeded) {
          return 'El consejo pide las $badgesNeeded insignias '
              '(tienes ${p.badges.length})';
        }
        return p.council.contains(m.slot) ? 'Ya lo venciste' : null;
      default:
        if (p.council.length < council.length) {
          return 'Primero vence al consejo '
              '(${p.council.length}/${council.length})';
        }
        return p.leagueWon ? 'Ya eres campeón' : null;
    }
  }

  /// Anota una victoria contra [m].
  void win(LeagueMember m, VillageProgress p) {
    if (blocked(m, p) != null) return;
    switch (m.kind) {
      case DuelKind.master:
        p.badges.add(m.slot);
      case DuelKind.council:
        p.council.add(m.slot);
      default:
        p.leagueWon = true;
        p.learned.add('pieza_estandarte_de_campeon');
    }
  }
}
