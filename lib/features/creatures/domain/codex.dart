import 'codex_research.dart';
import 'creature_family.dart';
import 'mount_class.dart';
import 'tame_diet.dart';

/// Nivel de una entrada del Códice (§8.1). Nunca baja.
enum CodexLevel { unknown, seen, known, bonded }

/// Lo que un jugador sabe de una especie.
class CodexEntryProgress {
  CodexEntryProgress({
    this.level = CodexLevel.unknown,
    this.firstSeenAt,
    this.firstSeenDay = 0,
    this.favoriteKnown = false,
    this.rareSeen = false,
    this.bondedCount = 0,
    this.tasks = 0,
  });

  CodexLevel level;

  /// Dónde la vio por primera vez (x, y, z) y en qué día del mundo.
  List<double>? firstSeenAt;
  int firstSeenDay;
  bool favoriteKnown, rareSeen;
  int bondedCount;

  /// Las tareas de investigación hechas, un bit por [CodexTask]
  /// (`codice_v2.md` §1).
  int tasks;

  bool done(CodexTask t) => tasks & (1 << t.index) != 0;

  Map<String, Object?> toJson() => {
    'l': level.index,
    if (firstSeenAt != null) 'at': firstSeenAt,
    'd': firstSeenDay,
    'f': favoriteKnown,
    'r': rareSeen,
    'b': bondedCount,
    if (tasks != 0) 't': tasks,
  };

  factory CodexEntryProgress.fromJson(Map<String, Object?> j) =>
      CodexEntryProgress(
        level: CodexLevel.values[(j['l'] as num?)?.toInt() ?? 0],
        firstSeenAt: (j['at'] as List?)
            ?.map((e) => (e as num).toDouble())
            .toList(),
        firstSeenDay: (j['d'] as num?)?.toInt() ?? 0,
        favoriteKnown: j['f'] == true,
        rareSeen: j['r'] == true,
        bondedCount: (j['b'] as num?)?.toInt() ?? 0,
        tasks: (j['t'] as num?)?.toInt() ?? 0,
      );
}

/// El Códice de un jugador (`criaturas.md` §8). Se guarda en su PC.
class Codex {
  Codex();

  static const total = 151;
  static const milestones = [10, 25, 50, 100, 151];

  /// Distancia para marcarla «vista» y para «conocida» (§8.1).
  static const seenRadius = 60.0;
  static const knownRadius = 8.0;

  final Map<int, CodexEntryProgress> _entries = {};

  /// Ya vio el aviso de cómo se doma (§17.10.1): sale una vez.
  bool tameIntroSeen = false;

  CodexEntryProgress entry(int number) =>
      _entries[number] ?? CodexEntryProgress();

  CodexLevel levelOf(int number) =>
      _entries[number]?.level ?? CodexLevel.unknown;

  int countAtLeast(CodexLevel level) =>
      _entries.values.where((e) => e.level.index >= level.index).length;

  int get bondedSpecies => countAtLeast(CodexLevel.bonded);

  /// La vio (en su pantalla o cerca de un amigo, a < 60 u, 1 s).
  bool markSeen(
    int number, {
    List<double>? at,
    int day = 0,
    bool rare = false,
  }) {
    final e = _entries.putIfAbsent(number, CodexEntryProgress.new);
    if (rare) e.rareSeen = true;
    if (e.level.index >= CodexLevel.seen.index) return false;
    e
      ..level = CodexLevel.seen
      ..firstSeenAt = at
      ..firstSeenDay = day;
    return true;
  }

  /// Se acercó a < 8 u, la vio comer o peleó con ella. Conocerla ya dice
  /// su comida favorita (§17.10.4).
  bool markKnown(int number, {bool sawEating = false}) {
    markSeen(number);
    final e = _entries[number]!;
    e.favoriteKnown = true;
    if (e.level.index >= CodexLevel.known.index) return false;
    e.level = CodexLevel.known;
    return true;
  }

  /// La domó. Devuelve el hito alcanzado (10, 25, …) o null.
  int? markBonded(int number) {
    markKnown(number);
    final e = _entries[number]!;
    e.bondedCount++;
    if (e.level == CodexLevel.bonded) return null;
    e.level = CodexLevel.bonded;
    final n = bondedSpecies;
    return milestones.contains(n) ? n : null;
  }

  // ── Investigación (`codice_v2.md` §1–§2) ───────────────────────────

  /// Los hitos de investigación ya cobrados (sus puntos).
  final Set<int> claimed = {};

  /// Puntos de investigación: una por tarea hecha.
  int get points {
    var n = 0;
    for (final e in _entries.entries) {
      final s = speciesByNumber(e.key);
      if (s == null) continue;
      for (final t in CodexResearch.tasksOf(s)) {
        if (e.value.done(t)) n++;
      }
    }
    return n;
  }

  /// Todas sus tareas hechas.
  bool studied(int number) {
    final s = speciesByNumber(number);
    final e = _entries[number];
    if (s == null || e == null) return false;
    final ts = CodexResearch.tasksOf(s);
    return ts.isNotEmpty && ts.every(e.done);
  }

  int get studiedCount => _entries.keys.where(studied).length;

  /// Cumple la tarea [t] de la especie [number]. Null si no la tiene o ya
  /// estaba hecha. Vincularla también la marca vista.
  TaskDone? completeTask(int number, CodexTask t) {
    final s = speciesByNumber(number);
    if (s == null || !CodexResearch.tasksOf(s).contains(t)) return null;
    final e = _entries.putIfAbsent(number, CodexEntryProgress.new);
    if (e.done(t)) return null;
    e.tasks |= 1 << t.index;
    if (e.level == CodexLevel.unknown) e.level = CodexLevel.seen;
    return (
      species: s,
      task: t,
      studied: studied(number),
      milestones: claimDue(),
    );
  }

  /// Partida de antes de las tareas: lo vinculado ya cumple «vincularla»
  /// (`codice_v2.md` §5). No cobra hitos ([claimDue] los cobra).
  void backfill() {
    for (final e in _entries.entries) {
      final s = speciesByNumber(e.key);
      if (s == null || e.value.level != CodexLevel.bonded) continue;
      if (CodexResearch.tasksOf(s).contains(CodexTask.bond)) {
        e.value.tasks |= 1 << CodexTask.bond.index;
      }
    }
  }

  /// Cobra los hitos que ya alcanzó y no cobró, en orden (también al
  /// cargar una partida de antes).
  List<ResearchMilestone> claimDue() {
    final p = points;
    final out = <ResearchMilestone>[];
    for (final m in CodexResearch.milestones) {
      if (p >= m.points && claimed.add(m.points)) out.add(m);
    }
    return out;
  }

  bool hasReward(ResearchReward r) => CodexResearch.milestones.any(
    (m) => m.reward == r && claimed.contains(m.points),
  );

  /// Qué se muestra de una entrada (§8.2): «???» si está reservada.
  static String displayName(SpeciesDef s, CodexLevel level) =>
      !s.implemented || level == CodexLevel.unknown ? '???' : s.name;

  /// La pista de la ficha (`criaturas.md` §8.2.1): las montables dicen,
  /// aunque no las hayas visto, qué montura son y dónde viven; las de
  /// agua y las anfibias, además, con qué se doman. Así el Códice da un
  /// camino claro a la montura acuática. Las reservadas no dicen nada.
  static List<String> hints(SpeciesDef s) {
    if (!s.implemented || !s.rideable) return const [];
    final kind = 'Se monta: ${s.ways.label}';
    final where = s.habitats.map(habitatLabel).join(', ');
    return [
      where.isEmpty ? kind : '$kind · vive en $where',
      if (s.mount == MountKind.water || s.mount == MountKind.amphibious)
        s.favorite == Food.fish
            ? 'Se doma con peces (pesca con caña)'
            : 'Le gusta lo que da el agua; acepta peces o bayas (más lento)',
    ];
  }

  /// Si se monta, en una línea con forma y texto (§19.4, §20.2):
  /// «✓ Se monta: tierra · planea» o «No se monta».
  static String rideLabel(SpeciesDef s) =>
      s.rideable ? '✓ Se monta: ${s.ways.label}' : 'No se monta';

  /// Qué pide para dejarse montar (`progreso_doma.md` §1), o null.
  static String? needsLabel(SpeciesDef s) {
    final c = MountClass.of(s);
    if (c == null) return null;
    final reins = Reins.needed(s);
    final needs = [
      if (reins > 0) Reins.nameOf(reins),
      ?TameDiet.mealFor(s),
    ];
    return needs.isEmpty ? c.label : '${c.label}: pide ${needs.join(' y ')}';
  }

  /// La comida, en palabras del jugador (§17.10.4).
  static String foodLabel(Food f) => switch (f) {
    Food.berries => 'bayas',
    Food.fruit => 'fruta',
    Food.fish => 'peces',
    Food.seeds => 'semillas',
    Food.kelp => 'algas',
    Food.mushrooms => 'hongos',
    Food.honey => 'miel',
  };

  /// Dónde vive, en palabras del jugador (§16.2).
  static String habitatLabel(Habitat h) => switch (h) {
    Habitat.forest => 'bosques',
    Habitat.peaks => 'picos',
    Habitat.shallowSea => 'mar poco hondo de la costa',
    Habitat.bay => 'bahías',
    Habitat.meadow => 'praderas',
    Habitat.dryland => 'tierra seca',
    Habitat.frost => 'tierras frías',
    Habitat.wetland => 'pantanos y orillas',
    Habitat.rocky => 'rocas y colinas',
  };

  Map<String, Object?> toJson() => {
    'v': 1,
    if (tameIntroSeen) 'i': true,
    if (claimed.isNotEmpty) 'h': (claimed.toList()..sort()),
    'e': {for (final e in _entries.entries) '${e.key}': e.value.toJson()},
  };

  factory Codex.fromJson(Map<String, Object?> j) {
    final c = Codex()..tameIntroSeen = j['i'] == true;
    for (final h in (j['h'] as List?) ?? const []) {
      c.claimed.add((h as num).toInt());
    }
    final m = (j['e'] as Map?) ?? const {};
    for (final e in m.entries) {
      c._entries[int.parse(e.key as String)] = CodexEntryProgress.fromJson(
        (e.value as Map).cast<String, Object?>(),
      );
    }
    return c;
  }
}
