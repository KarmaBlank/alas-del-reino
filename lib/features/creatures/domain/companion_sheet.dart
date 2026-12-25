import '../../combat/domain/elements.dart';
import '../../combat/domain/mount_moves.dart';
import '../../combat/domain/techniques.dart';
import 'companion.dart';
import 'companion_boosts.dart';
import 'creature_family.dart';
import 'gear.dart';
import 'creature_upgrades.dart';
import 'trust.dart';

/// Cuándo se usa una habilidad (`criaturas.md` §17.8).
enum AbilityUse {
  /// A pie: ella la usa sola (`combate.md` §7.2).
  onFoot,

  /// Montado, clic izquierdo (`combate.md` §9).
  mountedPrimary,

  /// Montado, clic derecho.
  mountedSecondary,

  /// Montado, Q: la cargada.
  mountedCharged,

  /// A pie, Q: la que tú le mandas soltar (`combate.md` §7.3).
  release,
}

/// Una técnica de la compañera, explicada para el menú.
class AbilityInfo {
  const AbilityInfo({
    required this.id,
    required this.name,
    required this.element,
    required this.kind,
    required this.learnedAt,
    required this.uses,
    required this.what,
    required this.helps,
    required this.strongAgainst,
  });

  final String id;
  final String name;
  final CreatureElement element;
  final TechniqueKind kind;

  /// Nivel en que se aprende.
  final int learnedAt;

  /// Cuándo se usa (vacío: la sabe pero no la lleva a mano).
  final Set<AbilityUse> uses;

  /// Qué hace.
  final String what;

  /// Para qué te sirve o te ayuda.
  final String helps;

  /// Elementos contra los que pega más fuerte (×1,5).
  final List<CreatureElement> strongAgainst;

  /// Texto corto de cada uso, para el menú.
  static String useLabel(AbilityUse u) => switch (u) {
    AbilityUse.onFoot => 'A pie: la usa sola',
    AbilityUse.mountedPrimary => 'Montado: clic izquierdo',
    AbilityUse.mountedSecondary => 'Montado: clic derecho',
    AbilityUse.mountedCharged => 'Montado: Q (cargada)',
    AbilityUse.release => 'A pie: Q, tú la sueltas',
  };
}

/// Lo que hace fuera de pelea (§17.8). [ready] falso: «pronto».
class FieldAbility {
  const FieldAbility(this.name, this.what, {this.ready = true});
  final String name;
  final String what;
  final bool ready;
}

/// Una casilla de equipo, para el menú.
class SlotView {
  const SlotView({
    required this.slot,
    required this.label,
    required this.usable,
    required this.worn,
    required this.options,
    this.index = 0,
  });
  final GearSlot slot;

  /// Cuál de los dos amuletos.
  final int index;
  final String label;

  /// La silla no sirve en una que no se monta.
  final bool usable;

  /// Lo puesto (null: nada).
  final GearPiece? worn;

  /// Lo que se le puede poner en esta casilla.
  final List<GearPiece> options;
}

/// Una mejora, para el menú.
class UpgradeView {
  const UpgradeView({
    required this.stat,
    required this.label,
    required this.describe,
    required this.rank,
    required this.cap,
    required this.canRaise,
  });
  final CreatureStat stat;
  final String label, describe;

  /// Rango actual (0–5) y hasta dónde deja el vínculo.
  final int rank, cap;
  final bool canRaise;

  /// Lo que suma ahora (p. ej. 0,10 = +10 %).
  double get bonus => rank * CreatureUpgrades.perRank;
  static const maxRank = CreatureUpgrades.maxRank;
}

/// Lo de la doma v2 que el menú de criaturas lee de una compañera
/// (`criaturas.md` §17.9): progreso, vínculo, equipo, mejoras y
/// habilidades. Una foto: se arma de nuevo al cambiar algo.
class CompanionSheet {
  CompanionSheet._(this.companion);

  /// La ficha de [c].
  factory CompanionSheet.of(Companion c) => CompanionSheet._(c);

  final Companion companion;

  SpeciesDef get species => companion.species;
  String get name => companion.name;
  String get speciesName => species.name;
  int get number => species.number;
  List<CreatureElement> get elements => species.elements;
  List<String> get elementLabels => [
    for (final e in elements) Elements.label(e),
  ];

  /// 'cría', 'joven' o 'adulta'.
  String get stage => companion.stage;
  bool get rideable => species.rideable;

  /// Qué hace, en una línea (`loop_criaturas.md` §5.1): las que se montan
  /// te llevan; las demás te acompañan, pelean a tu lado y ayudan.
  String get role => rideable
      ? 'Se monta: te lleva y pelea contigo montada'
      : 'Te acompaña: te sigue, pelea a tu lado y ayuda con su habilidad';

  /// Potenciales de montura en estrellas 1–5 (vacío si no se monta).
  List<int> get stars => companion.genome.statPotentials;

  // ── Progreso (§17.5) ──

  int get level => companion.level;
  static const maxLevel = Companion.maxLevel;
  int get xp => companion.xp;
  int get xpToNext => companion.xpToNext;

  /// 0–1 hacia el nivel siguiente (1 en el máximo).
  double get levelProgress =>
      xpToNext == 0 ? 1 : (xp / xpToNext).clamp(0.0, 1.0);

  /// Lo que aprenderá y en qué nivel.
  List<({int level, String name})> get nextTechniques {
    final now = {for (final t in Techniques.known(elements, level)) t.id};
    return [
      for (final t in Techniques.known(elements, maxLevel))
        if (!now.contains(t.id)) (level: t.level, name: t.name),
    ];
  }

  // ── Vínculo (§17.4) ──

  double get bond => companion.bond;
  int get hearts => companion.hearts;
  static const maxHearts = Hearts.max;
  double get heartProgress => Hearts.progress(bond);

  /// Los corazones en texto: `♥♥♥♡♡`.
  String get heartsLabel => companion.heartsLabel;

  // ── Equipo (§17.7) ──

  List<SlotView> get slots {
    final body = GearBody.of(species);
    SlotView view(GearSlot s, [int i = 0]) => SlotView(
      slot: s,
      index: i,
      label: s == GearSlot.amulet
          ? '${GearItems.label(s)} ${i + 1}'
          : GearItems.label(s),
      usable: s != GearSlot.saddle || species.rideable,
      worn: GearItems.byId(companion.gear.worn(s, i)),
      options: GearItems.options(s, body),
    );
    return [
      view(GearSlot.saddle),
      view(GearSlot.bags),
      for (var i = 0; i < Gear.amuletSlots; i++) view(GearSlot.amulet, i),
    ];
  }

  // ── Mejoras (§17.6) ──

  int get points => companion.upgradePoints;

  List<UpgradeView> get upgrades => [
    for (final s in CreatureStat.values)
      UpgradeView(
        stat: s,
        label: CreatureUpgrades.label(s),
        describe: CreatureUpgrades.describe(s),
        rank: companion.upgrades.rank(s),
        cap: CreatureUpgrades.capFor(bond),
        canRaise: companion.upgrades.canRaise(s, level, bond),
      ),
  ];

  /// Lo que suman mejoras y equipo.
  CompanionBoosts get boosts => CompanionBoosts.of(companion);

  // ── Habilidades (§17.8) ──

  /// Las técnicas que lleva, con cuándo se usa cada una.
  List<AbilityInfo> get abilities {
    final loadout = Techniques.loadout(elements, level);
    final basic = MountMoves.techniqueFor(MountMove.basic, loadout);
    final second = MountMoves.techniqueFor(MountMove.second, loadout);
    final charged = MountMoves.techniqueFor(MountMove.charged, loadout);
    final strongest = MountMoves.strongest(loadout);
    return [
      for (final t in loadout)
        AbilityInfo(
          id: t.id,
          name: t.name,
          element: t.element,
          kind: t.kind,
          learnedAt: t.level,
          uses: {
            if (t == basic || t == second) AbilityUse.onFoot,
            if (t == strongest) AbilityUse.release,
            if (rideable && t == basic) AbilityUse.mountedPrimary,
            if (rideable && t == second) AbilityUse.mountedSecondary,
            if (rideable && t == charged) AbilityUse.mountedCharged,
          },
          what: _what(t),
          helps: _helps(t.kind),
          strongAgainst: [
            for (final e in CreatureElement.values)
              if (Elements.weakTo[e]!.contains(t.element)) e,
          ],
        ),
    ];
  }

  static String _what(Technique t) {
    final el = Elements.label(t.element).toLowerCase();
    return switch (t.kind) {
      TechniqueKind.basic => 'Golpe corto y rápido de $el al frente.',
      TechniqueKind.strike => 'Lanza $el contra una salvaje, hasta 12 u.',
      TechniqueKind.area =>
        'Golpea con $el a todas las salvajes a 3 u a su alrededor.',
      TechniqueKind.charge =>
        'Embiste 6 u con $el y arrolla lo que toca; las tambalea 1,5 s.',
      TechniqueKind.atPlayer => 'Solo la usan las salvajes.',
    };
  }

  static String _helps(TechniqueKind k) => switch (k) {
    TechniqueKind.basic =>
      'Daño parejo y seguido mientras tú peleas; carga su habilidad.',
    TechniqueKind.strike =>
      'Para pegarle a la que está lejos o a la que tú golpeaste.',
    TechniqueKind.area => 'Cuando te rodean varias a la vez.',
    TechniqueKind.charge =>
      'Suéltala sobre una que tambaleaste: la quiebra y hace ×1,5.',
    TechniqueKind.atPlayer => '',
  };

  /// Lo que hace fuera de pelea: llevarte (si se monta) y la de su
  /// elemento.
  List<FieldAbility> get fieldAbilities => [
    ?switch (species.airStyle) {
      AirStyle.fly when species.mount != MountKind.air => const FieldAbility(
        'Vuela con jinete',
        'Despega con un salto y Espacio; aletea para subir.',
      ),
      AirStyle.glide => const FieldAbility(
        'Planea con jinete',
        'Salta desde lo alto y planea; sube en las corrientes y con Shift.',
      ),
      _ => null,
    },
    ?switch (species.mount) {
      MountKind.land => const FieldAbility(
        'Se monta: tierra',
        'Te lleva corriendo y saltando.',
      ),
      MountKind.water => const FieldAbility(
        'Se monta: agua',
        'Te lleva nadando y buceando; respiras montado.',
      ),
      MountKind.air => const FieldAbility(
        'Se monta: aire',
        'Te lleva volando.',
      ),
      MountKind.amphibious => const FieldAbility(
        'Se monta: agua y tierra',
        'Te lleva por tierra y por agua, despacio.',
      ),
      MountKind.none => null,
    },
    switch (elements.first) {
      CreatureElement.fire => const FieldAbility(
        'Calor',
        'Enciende la fogata y te abriga de noche.',
        ready: false,
      ),
      CreatureElement.light => const FieldAbility(
        'Luz',
        'Alumbra a su alrededor de noche y en las cuevas.',
        ready: false,
      ),
      CreatureElement.stone || CreatureElement.earth => const FieldAbility(
        'Rompe rocas',
        'Parte piedras grandes y saca piedra y mineral.',
        ready: false,
      ),
      CreatureElement.plant => const FieldAbility(
        'Buscadora',
        'Encuentra bayas y hierbas cerca.',
        ready: false,
      ),
      CreatureElement.water => const FieldAbility(
        'Agua',
        'Apaga fuegos y riega lo que siembras.',
        ready: false,
      ),
      CreatureElement.wind => const FieldAbility(
        'Viento',
        'Te empuja para planear más lejos.',
        ready: false,
      ),
    },
  ];
}
