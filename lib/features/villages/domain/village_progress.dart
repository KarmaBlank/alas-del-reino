/// Estado de un encargo (`aldeas_y_liga.md` §7).
enum QuestStatus { offered, accepted, done }

/// Lo que un jugador hizo en aldeas y liga, por planeta (§12). JSON plano
/// para guardarlo y mandarlo por la sala del coop. Todo lo demás (aldeas,
/// gente, ofertas) sale de la semilla.
class VillageProgress {
  VillageProgress();

  /// Insignias (slot del maestro), consejo vencido (slot) y liga.
  final Set<int> badges = {};
  final Set<int> council = {};
  bool leagueWon = false;

  /// Amistad por aldeano (0–100).
  final Map<String, int> friendship = {};

  /// Día del mundo en que se habló por última vez con cada aldeano.
  final Map<String, int> talkedDay = {};

  /// Encargos aceptados o hechos, por id.
  final Map<String, QuestStatus> quests = {};

  /// Usos de cada oferta de trueque: id → (día, usos ese día).
  final Map<String, (int, int)> trades = {};

  /// Piezas, recetas y melodías aprendidas (ids).
  final Set<String> learned = {};

  /// Entrenadores vencidos: id → día del mundo (se pueden volver a retar
  /// al otro día).
  final Map<String, int> trainersBeaten = {};

  /// Legendarios vistos y vencidos (número del Códice).
  final Set<int> legendSeen = {};
  final Set<int> legendDefeated = {};

  /// Arenas (id de la aldea) → último día del mundo en que se le ganó a
  /// su guardián (`carreras_tierra_agua.md` §6).
  final Map<String, int> arenaDay = {};

  /// Asentamientos donde ya llegaste (id de la aldea, §14.5).
  final Set<int> visited = {};

  /// Estelas leídas (`estela:<aldea>:<k>`, §14.3).
  final Set<String> lore = {};

  /// Aldeanos cuya misión para mudarse aceptaste (id, §15.2).
  final Set<String> recruitMissions = {};

  int friendOf(String villager) => friendship[villager] ?? 0;

  void addFriend(String villager, int amount) {
    friendship[villager] = (friendOf(villager) + amount).clamp(0, 100);
  }

  Map<String, Object?> toJson() => {
    'insignias': badges.toList()..sort(),
    'consejo': council.toList()..sort(),
    'liga': leagueWon,
    'amistad': friendship,
    'charla': talkedDay,
    'encargos': {for (final e in quests.entries) e.key: e.value.name},
    'trueque': {
      for (final e in trades.entries) e.key: [e.value.$1, e.value.$2],
    },
    'aprendido': learned.toList()..sort(),
    'entrenadores': trainersBeaten,
    'vistos': legendSeen.toList()..sort(),
    'vencidos': legendDefeated.toList()..sort(),
    'arenas': arenaDay,
    'visitados': visited.toList()..sort(),
    'cronica': lore.toList()..sort(),
    'reclutas': recruitMissions.toList()..sort(),
  };

  factory VillageProgress.fromJson(Map<String, Object?> j) {
    final p = VillageProgress();
    Iterable<int> ints(Object? v) =>
        (v is List ? v : const []).whereType<num>().map((n) => n.toInt());
    Map<String, int> intMap(Object? v) => {
      if (v is Map)
        for (final e in v.entries)
          if (e.value is num) '${e.key}': (e.value as num).toInt(),
    };
    p.badges.addAll(ints(j['insignias']));
    p.council.addAll(ints(j['consejo']));
    p.leagueWon = j['liga'] == true;
    p.friendship.addAll(intMap(j['amistad']));
    p.talkedDay.addAll(intMap(j['charla']));
    final q = j['encargos'];
    if (q is Map) {
      for (final e in q.entries) {
        final s = QuestStatus.values.where((v) => v.name == e.value);
        if (s.isNotEmpty) p.quests['${e.key}'] = s.first;
      }
    }
    final t = j['trueque'];
    if (t is Map) {
      for (final e in t.entries) {
        final v = e.value;
        if (v is List && v.length == 2 && v[0] is num && v[1] is num) {
          p.trades['${e.key}'] = ((v[0] as num).toInt(), (v[1] as num).toInt());
        }
      }
    }
    p.learned.addAll([
      for (final x in (j['aprendido'] as List? ?? const [])) '$x',
    ]);
    p.trainersBeaten.addAll(intMap(j['entrenadores']));
    p.legendSeen.addAll(ints(j['vistos']));
    p.legendDefeated.addAll(ints(j['vencidos']));
    p.arenaDay.addAll(intMap(j['arenas']));
    p.visited.addAll(ints(j['visitados']));
    p.recruitMissions.addAll([
      for (final x in (j['reclutas'] as List? ?? const [])) '$x',
    ]);
    p.lore.addAll([for (final x in (j['cronica'] as List? ?? const [])) '$x']);
    return p;
  }
}
