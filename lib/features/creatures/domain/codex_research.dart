import 'codex.dart';
import 'creature_family.dart';
import 'eggs.dart';
import 'planet_codex.dart';

/// Las tareas cortas de cada especie (`codice_v2.md` §1). El índice es
/// el bit que se guarda: no reordenar.
enum CodexTask { sight, favorite, bond, ride, egg, fight }

/// Cómo hay que verla para la tarea 1 (§1).
enum SightKind { habitat, night, dusk }

/// Los premios de los hitos de investigación (§2). Ninguno supone que
/// el jugador tiene ave (dueño, 2026-12-14): antes los de 5 y 80 eran
/// plumas para el ave.
enum ResearchReward {
  copperPick,
  amuletRecipes,
  rareCoat,
  ironFarmTools,
  legendHint,
}

typedef ResearchMilestone = ({int points, ResearchReward reward});

/// Tareas, puntos e hitos del Códice v2 (`codice_v2.md` §1–§2). Lógica
/// pura: las tareas salen de la especie, nunca del azar.
abstract final class CodexResearch {
  static const maxTasks = 5;

  /// Hitos por puntos de investigación, en orden (§2).
  static const List<ResearchMilestone> milestones = [
    (points: 5, reward: ResearchReward.copperPick),
    (points: 20, reward: ResearchReward.amuletRecipes),
    (points: 45, reward: ResearchReward.rareCoat),
    (points: 80, reward: ResearchReward.ironFarmTools),
    (points: 130, reward: ResearchReward.legendHint),
  ];

  static Set<int> _eggLine = const {};
  static int _codexGen = -1;

  /// Los cachés valen para el Códice activo (§6: cambia por planeta).
  static void _fresh() {
    if (_codexGen == PlanetCodex.generation) return;
    _codexGen = PlanetCodex.generation;
    _cache.clear();
    _eggLine = {
      for (final s in EggNests.hatchable) s.number,
      for (final s in codexSpecies)
        if (s.adult != null) s.number,
    };
  }

  /// Si la especie tiene huevo o etapa de cría (tarea 5).
  static bool hasEggOrYoung(SpeciesDef s) {
    _fresh();
    return _eggLine.contains(s.number);
  }

  static final Map<int, List<CodexTask>> _cache = {};

  /// Las tareas de [s] en el orden de §1, de 3 a 5. Vacío para los
  /// legendarios y lo que todavía no existe en el juego.
  static List<CodexTask> tasksOf(SpeciesDef s) {
    _fresh();
    return _cache[s.number] ??= _build(s);
  }

  static List<CodexTask> _build(SpeciesDef s) {
    if (!s.implemented || s.number > codexSpecies.length) return const [];
    return [
      CodexTask.sight,
      CodexTask.favorite,
      CodexTask.bond,
      if (s.rideable) CodexTask.ride,
      if (hasEggOrYoung(s)) CodexTask.egg,
      CodexTask.fight,
    ].take(maxTasks).toList(growable: false);
  }

  static SightKind sightOf(SpeciesDef s) => switch (s.active) {
    ActiveTime.night => SightKind.night,
    ActiveTime.dusk => SightKind.dusk,
    _ => SightKind.habitat,
  };

  /// Si verla ahora cumple la tarea 1: en uno de sus hábitats, o con la
  /// luz que le toca ([nightness]: 0 día, 1 noche).
  static bool sightCounts(
    SpeciesDef s, {
    required Habitat? habitat,
    required double nightness,
  }) => switch (sightOf(s)) {
    SightKind.night => nightness >= 0.5,
    SightKind.dusk => nightness >= 0.2 && nightness <= 0.8,
    SightKind.habitat => habitat != null && s.habitats.contains(habitat),
  };

  /// La tarea en palabras del jugador («Darle bayas»).
  static String label(SpeciesDef s, CodexTask t) => switch (t) {
    CodexTask.sight => switch (sightOf(s)) {
      SightKind.night => 'Verla de noche',
      SightKind.dusk => 'Verla al atardecer',
      SightKind.habitat =>
        s.habitats.isEmpty
            ? 'Verla en su hogar'
            : 'Verla en ${Codex.habitatLabel(s.habitats.first)}',
    },
    CodexTask.favorite => 'Darle ${Codex.foodLabel(s.favorite)}',
    CodexTask.bond => 'Vincularla',
    CodexTask.ride => 'Montarla',
    CodexTask.egg => 'Ver un huevo o una cría',
    CodexTask.fight => 'Ganar una pelea con ella a tu lado',
  };

  /// Lo que se dice al cumplirla («le diste su favorita»).
  static String doneLine(SpeciesDef s, CodexTask t) => switch (t) {
    CodexTask.sight => switch (sightOf(s)) {
      SightKind.night => 'la viste de noche',
      SightKind.dusk => 'la viste al atardecer',
      SightKind.habitat => 'la viste en su hábitat',
    },
    CodexTask.favorite => 'le diste su favorita',
    CodexTask.bond => 'se vinculó contigo',
    CodexTask.ride => 'la montaste',
    CodexTask.egg => 'viste su huevo o su cría',
    CodexTask.fight => 'ganaron una pelea juntas',
  };

  /// Lo que da un hito, en una línea.
  static String rewardLabel(ResearchReward r) => switch (r) {
    ResearchReward.copperPick => 'Un pico de cobre: ya pica hierro',
    ResearchReward.amuletRecipes => 'Recetas de los amuletos de montura',
    ResearchReward.rareCoat =>
      'Pelaje raro: T en «Tus criaturas» lo pone y lo quita',
    ResearchReward.ironFarmTools => 'Azada y regadera de hierro',
    ResearchReward.legendHint =>
      'Pista de los legendarios: el Diario dice dónde viven',
  };

  /// El próximo hito sin cobrar (null: todos cobrados).
  static ResearchMilestone? next(Set<int> claimed) {
    for (final m in milestones) {
      if (!claimed.contains(m.points)) return m;
    }
    return null;
  }

  /// Las tareas posibles en todo el Códice (para el Diario).
  static int get totalTasks =>
      codexSpecies.fold(0, (n, s) => n + tasksOf(s).length);
}

/// Lo que pasó al cumplir una tarea.
typedef TaskDone = ({
  SpeciesDef species,
  CodexTask task,
  bool studied,
  List<ResearchMilestone> milestones,
});
