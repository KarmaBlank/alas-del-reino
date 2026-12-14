import 'package:vector_math/vector_math.dart';

import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/planet_codex.dart';

/// Ciclo de la luna: 8 días del mundo, llena el día 4 de cada ciclo
/// (`aldeas_y_liga.md` §9.1).
class Moon {
  static const cycle = 8, fullDay = 4;
  static bool isFull(int day) => day % cycle == fullDay;

  /// Días hasta la próxima luna llena (0 si es hoy).
  static int daysToFull(int day) => (fullDay - day % cycle + cycle) % cycle;
}

/// Qué hace falta para que aparezca (§9).
enum LegendCondition {
  fullMoon,
  melody,
  cloudyNight,
  leagueWon,
  companion,
  codex,
}

/// Lo que mira una condición. Lo arma el controlador cada segundo.
class LegendContext {
  const LegendContext({
    required this.day,
    required this.hour,
    this.cloudCover = 0,
    this.leagueWon = false,
    this.learned = const {},
    this.companionFamily,
    this.bondedSpecies = 0,
  });

  final int day;

  /// Hora local en su hogar (0–24).
  final double hour;

  /// Cobertura de nubes sobre su hogar (0–1).
  final double cloudCover;
  final bool leagueWon;
  final Set<String> learned;

  /// Familia (`CreatureFamilyId.name`) de la compañera que está afuera.
  final String? companionFamily;
  final int bondedSpecies;

  bool get night => hour >= 20 || hour < 5;
  bool get dusk => hour >= 17.5 && hour < 20;
  bool get noon => hour >= 11 && hour < 14;
  bool get daytime => hour >= 7 && hour < 18;
}

/// Un legendario: su especie (con cuerpo procedural de la fase 5) y su
/// condición.
class Legend {
  const Legend(this.species, this.condition, {this.bondedNeeded = 50});
  final SpeciesDef species;
  final LegendCondition condition;

  /// Para [LegendCondition.codex].
  final int bondedNeeded;

  int get number => species.number;

  /// Id de su melodía (la enseña un sabio, §7).
  String get melody => 'melodia_${species.number}';

  bool met(LegendContext c) => switch (condition) {
    LegendCondition.fullMoon => c.night && Moon.isFull(c.day),
    LegendCondition.melody => c.dusk && c.learned.contains(melody),
    LegendCondition.cloudyNight => c.night && c.cloudCover >= 0.5,
    LegendCondition.leagueWon => c.noon && c.leagueWon,
    LegendCondition.companion =>
      c.daytime && c.companionFamily == species.family.name,
    LegendCondition.codex => c.bondedSpecies >= bondedNeeded,
  };

  /// La pista del Códice cuando ya lo viste.
  String get clue => switch (condition) {
    LegendCondition.fullMoon => 'Sale en las noches de luna llena.',
    LegendCondition.melody => 'Responde a una melodía al atardecer.',
    LegendCondition.cloudyNight => 'Se deja ver en noches muy nubladas.',
    LegendCondition.leagueWon => 'Solo baja ante quien ganó la liga.',
    LegendCondition.companion =>
      'Se acerca de día a quien anda con una de los suyos.',
    LegendCondition.codex =>
      'Busca a quien se vinculó con $bondedNeeded especies.',
  };
}

/// Dónde vive cada uno (lo coloca `VillagePlanner`).
class LegendHome {
  const LegendHome(
    this.number,
    this.x,
    this.y,
    this.z,
    this.height, {
    this.teacherVillage,
  });
  final int number;
  final double x, y, z, height;

  /// La aldea cuyo sabio enseña su melodía (o null).
  final int? teacherVillage;

  Vector3 get direction => Vector3(x, y, z);
}

const _glowGold = 0xffe6a0, _glowJade = 0x9affc0, _glowSky = 0xa0d8ff;

/// Los 8 legendarios (#144–#151, `loop_criaturas.md` §7.5). Nombres e
/// ideas inventados, inspirados en mitos.
/// Los del planeta cargado (`fauna_por_planeta.md` §6): los fijos en
/// modo clásico o los 8 generados por la semilla.
List<Legend> get legends => PlanetCodex.active.legends;

/// Los 8 fijos del modo clásico.
final List<Legend> classicLegends = [
  const Legend(
    SpeciesDef(
      number: 144,
      name: 'Ciervo del Albor',
      mythIdea: 'ciervo blanco que trae la primera luz',
      family: CreatureFamilyId.foxSpirits,
      plan: BodyPlan.quadruped,
      elements: [CreatureElement.light, CreatureElement.plant],
      minSize: 2.8,
      maxSize: 3.0,
      spineCount: 6,
      spineProfile: [0.28, 0.5, 0.45, 0.2],
      legLength: 0.75,
      legThickness: 0.07,
      tailSegments: 4,
      tailLength: 0.3,
      tailStiffness: 0.7,
      neckLength: 0.45,
      snout: 0.35,
      ears: EarStyle.pointed,
      palette: CreaturePalette(
        base: 0xf2eee4,
        belly: 0xffffff,
        marks: 0xd8b860,
        eye: 0x2a2014,
        glow: _glowGold,
      ),
      pattern: SkinPattern.shrineMarks,
      temperament: Temperament.shy,
      active: ActiveTime.night,
    ),
    LegendCondition.fullMoon,
  ),
  const Legend(
    SpeciesDef(
      number: 145,
      name: 'Lobo de las Cumbres',
      mythIdea: 'lobo de viento que corre sobre la nieve',
      family: CreatureFamilyId.foxSpirits,
      plan: BodyPlan.quadruped,
      elements: [CreatureElement.wind, CreatureElement.stone],
      minSize: 3.0,
      maxSize: 3.2,
      spineCount: 6,
      spineProfile: [0.4, 0.62, 0.5, 0.3],
      legLength: 0.6,
      legThickness: 0.1,
      tailSegments: 7,
      tailLength: 0.9,
      tailStiffness: 0.4,
      tailTip: TailTip.tuft,
      neckLength: 0.25,
      snout: 0.45,
      ears: EarStyle.pointed,
      palette: CreaturePalette(
        base: 0x9aa8b8,
        belly: 0xeef2f6,
        marks: 0x3a4a6a,
        eye: 0x9ad8ff,
        glow: _glowSky,
      ),
      pattern: SkinPattern.stripes,
      temperament: Temperament.territorial,
      active: ActiveTime.night,
    ),
    LegendCondition.fullMoon,
  ),
  const Legend(
    SpeciesDef(
      number: 146,
      name: 'León de Arena',
      mythIdea: 'león guardián de las puertas del desierto',
      family: CreatureFamilyId.foxSpirits,
      plan: BodyPlan.quadruped,
      elements: [CreatureElement.earth, CreatureElement.fire],
      minSize: 3.2,
      maxSize: 3.4,
      spineCount: 6,
      spineProfile: [0.55, 0.7, 0.55, 0.3],
      legLength: 0.55,
      legThickness: 0.13,
      tailSegments: 6,
      tailLength: 0.8,
      tailTip: TailTip.tuft,
      neckLength: 0.2,
      snout: 0.3,
      ears: EarStyle.round,
      palette: CreaturePalette(
        base: 0xd8a860,
        belly: 0xf0dcb0,
        marks: 0x8a4a1a,
        eye: 0xffc040,
        glow: _glowGold,
      ),
      pattern: SkinPattern.rings,
      temperament: Temperament.territorial,
      active: ActiveTime.dusk,
    ),
    LegendCondition.melody,
  ),
  const Legend(
    SpeciesDef(
      number: 147,
      name: 'Serpiente de Jade',
      mythIdea: 'serpiente que duerme bajo las ruinas y canta',
      family: CreatureFamilyId.reef,
      plan: BodyPlan.serpent,
      elements: [CreatureElement.plant, CreatureElement.light],
      minSize: 5.2,
      maxSize: 5.6,
      spineCount: 18,
      spineProfile: [0.09, 0.11, 0.09, 0.03],
      bodyLength: 2.2,
      tailCount: 0,
      finCount: 4,
      neckLength: 0.1,
      snout: 0.5,
      ears: EarStyle.none,
      whiskers: 2,
      palette: CreaturePalette(
        base: 0x2a8a5a,
        belly: 0xd8f0c8,
        marks: 0xe8d890,
        eye: 0xfff0a0,
        glow: _glowJade,
      ),
      pattern: SkinPattern.zigzagBands,
      temperament: Temperament.sleepy,
      active: ActiveTime.dusk,
    ),
    LegendCondition.melody,
  ),
  const Legend(
    SpeciesDef(
      number: 148,
      name: 'Manta de Tormenta',
      mythIdea: 'manta inmensa que nada entre las nubes bajas',
      family: CreatureFamilyId.reef,
      plan: BodyPlan.manta,
      elements: [CreatureElement.water, CreatureElement.wind],
      minSize: 5.6,
      maxSize: 6.0,
      spineCount: 4,
      spineProfile: [0.3, 0.35, 0.25, 0.1],
      tailCount: 1,
      tailSegments: 9,
      tailLength: 1.3,
      tailStiffness: 0.2,
      ears: EarStyle.none,
      palette: CreaturePalette(
        base: 0x2a3448,
        belly: 0xdce4ee,
        marks: 0xa0d8ff,
        eye: 0x0a0a0a,
        glow: _glowSky,
      ),
      pattern: SkinPattern.zigzagBands,
      temperament: Temperament.curious,
      active: ActiveTime.night,
    ),
    LegendCondition.cloudyNight,
  ),
  const Legend(
    SpeciesDef(
      number: 149,
      name: 'Toro de Bronce',
      mythIdea: 'toro de metal que guarda el estadio de los campeones',
      family: CreatureFamilyId.foxSpirits,
      plan: BodyPlan.quadruped,
      elements: [CreatureElement.stone, CreatureElement.fire],
      minSize: 3.4,
      maxSize: 3.6,
      spineCount: 6,
      spineProfile: [0.6, 0.8, 0.65, 0.3],
      legLength: 0.5,
      legThickness: 0.15,
      tailSegments: 5,
      tailLength: 0.5,
      tailStiffness: 0.6,
      tailTip: TailTip.tuft,
      neckLength: 0.15,
      snout: 0.35,
      ears: EarStyle.droopy,
      palette: CreaturePalette(
        base: 0xa8703a,
        belly: 0xd8a060,
        marks: 0x4a2a14,
        eye: 0xff8030,
        glow: 0xffb060,
      ),
      pattern: SkinPattern.shrineMarks,
      temperament: Temperament.territorial,
    ),
    LegendCondition.leagueWon,
  ),
  const Legend(
    SpeciesDef(
      number: 150,
      name: 'Zorra de los Nueve Cielos',
      mythIdea: 'zorra de nueve colas que guía a los suyos',
      family: CreatureFamilyId.foxSpirits,
      plan: BodyPlan.quadruped,
      elements: [CreatureElement.fire, CreatureElement.light],
      minSize: 2.6,
      maxSize: 2.8,
      spineCount: 6,
      spineProfile: [0.32, 0.5, 0.45, 0.25],
      legLength: 0.5,
      legThickness: 0.08,
      tailCount: 9,
      tailSegments: 6,
      tailLength: 1.1,
      tailStiffness: 0.35,
      tailTip: TailTip.lantern,
      neckLength: 0.25,
      snout: 0.45,
      ears: EarStyle.pointed,
      palette: CreaturePalette(
        base: 0xf0e0c8,
        belly: 0xffffff,
        marks: 0xe8603a,
        eye: 0xffd040,
        glow: 0xffa050,
      ),
      pattern: SkinPattern.shrineMarks,
      temperament: Temperament.curious,
    ),
    LegendCondition.companion,
  ),
  const Legend(
    SpeciesDef(
      number: 151,
      name: 'Serpiente del Mundo',
      mythIdea: 'serpiente que rodea el mar y guarda el último secreto',
      family: CreatureFamilyId.reef,
      plan: BodyPlan.serpent,
      elements: [CreatureElement.water, CreatureElement.earth],
      minSize: 5.8,
      maxSize: 6.0,
      spineCount: 20,
      spineProfile: [0.1, 0.12, 0.1, 0.04],
      bodyLength: 2.4,
      tailCount: 0,
      finCount: 6,
      neckLength: 0.1,
      snout: 0.6,
      ears: EarStyle.none,
      whiskers: 2,
      palette: CreaturePalette(
        base: 0x1a3a5a,
        belly: 0xc8d8e8,
        marks: 0xf0d890,
        eye: 0xffffff,
        glow: _glowGold,
      ),
      pattern: SkinPattern.rings,
      temperament: Temperament.sleepy,
      active: ActiveTime.always,
    ),
    LegendCondition.codex,
  ),
];

Legend? legendByNumber(int n) {
  for (final l in legends) {
    if (l.number == n) return l;
  }
  return null;
}
