/// Familias y especies del Códice (`criaturas.md` §2–3). La lista fija
/// ([classicSpecies]) es la del «modo clásico»; los planetas nuevos
/// generan la suya (`fauna_por_planeta.md` §6, [PlanetCodex]).
library;

import '../../villages/domain/legendaries.dart';
import 'codex_phase10.dart';
import 'planet_codex.dart';

/// Plano de cuerpo (`criaturas.md` §2.2): decide qué cadenas tiene el
/// esqueleto y cómo se mueve.
enum BodyPlan { bird, quadruped, biped, serpent, fish, manta, tentacled }

enum CreatureFamilyId {
  /// Aves míticas (Asia oriental). Usan el genoma de `mount/`.
  birds('Aves míticas', 'Asia oriental'),

  /// Zorros y espíritus del bosque (Japón).
  foxSpirits('Zorros y espíritus del bosque', 'Japón'),

  /// Mantas, guardianes y peces del arrecife (Polinesia).
  reef('Mantas, guardianes y peces del arrecife', 'Polinesia'),

  // ── Fase 10 (§16.1) ──
  frost('Lobos, renos y cabras de escarcha', 'Nórdica'),
  jade('Jaguares y serpientes de jade', 'Mesoamérica'),
  sun('Gatos, chacales y escarabajos del sol', 'Egipto'),
  bronze('Caballos alados, grifos y toros de bronce', 'Grecia'),
  moss('Ciervos de musgo, selkies y perros de colina', 'Celta'),
  andes('Llamas, vizcachas y osos de anteojos', 'Andina'),
  savanna('Tortugas, camaleones y antílopes', 'África occidental'),
  temple('Elefantes, tigres y nāgas', 'India'),
  river('Carpas-dragón, kappas y qilin', 'China y Japón'),
  winged('Leones y toros alados', 'Persia');

  const CreatureFamilyId(this.label, this.culture);
  final String label, culture;
}

enum CreatureElement { fire, wind, water, plant, earth, stone, light }

/// Temperamento (§5 del paraguas): cambia cómo reacciona y cómo se doma.
enum Temperament { shy, curious, territorial, sleepy }

enum ActiveTime { day, night, dusk, always }

/// Qué tipo de montura es (o ninguna): por dónde va en el suelo o el
/// agua. El aire de una montura de tierra va aparte, en [AirStyle]
/// (`criaturas.md` §20.2); [MountKind.air] es el ave del jugador.
enum MountKind { none, air, land, water, amphibious }

/// Cómo usa el aire una montura (`criaturas.md` §20.2): no lo usa, planea
/// (no despega del suelo, §20.4) o vuela con jinete (§20.3).
enum AirStyle { none, glide, fly }

/// La parte del cuerpo con que planea (`criaturas.md` §20.4): membrana
/// entre las patas (bosque), alas cortas (pradera, cumbres) o vela de
/// costillas (meseta seca). Las que vuelan usan sus alas ([SpeciesDef.wings]).
enum GlidePart { none, membrane, shortWings, ribSail }

/// Por dónde se monta una especie (`criaturas.md` §20.2): tierra, agua y
/// aire, en combinaciones de 1, 2 o 3. Sale de la especie (y la especie,
/// de la semilla): no se guarda.
class MountWays {
  const MountWays({
    this.ground = false,
    this.water = false,
    this.air = AirStyle.none,
  });

  final bool ground, water;
  final AirStyle air;

  /// Los medios de [s]: [SpeciesDef.mount] más su [SpeciesDef.airStyle].
  /// El ave del jugador vuela y se posa en el agua (`loop_criaturas.md`
  /// §4.4).
  factory MountWays.of(SpeciesDef s) => switch (s.mount) {
    MountKind.none => const MountWays(),
    MountKind.air => const MountWays(water: true, air: AirStyle.fly),
    MountKind.land => MountWays(ground: true, air: s.airStyle),
    MountKind.water => MountWays(water: true, air: s.airStyle),
    MountKind.amphibious => MountWays(
      ground: true,
      water: true,
      air: s.airStyle,
    ),
  };

  bool get any => ground || water || air != AirStyle.none;
  bool get flies => air == AirStyle.fly;
  bool get glides => air == AirStyle.glide;

  /// En palabras (§20.2): «tierra · vuela», «tierra y agua», «agua ·
  /// vuela»… Vacío si no se monta.
  String get label {
    // «agua y tierra», como siempre se dijo de las anfibias.
    final where = [if (water) 'agua', if (ground) 'tierra'];
    final base = where.isEmpty
        ? ''
        : where.length == 1
        ? where.first
        : '${where[0]} y ${where[1]}';
    final sky = switch (air) {
      AirStyle.none => '',
      AirStyle.glide => 'planea',
      AirStyle.fly => 'vuela',
    };
    if (sky.isEmpty) return base;
    if (base.isEmpty) return sky == 'vuela' ? 'aire' : sky;
    return '$base · $sky';
  }
}

enum GroupStyle { solitary, pair, pack, school }

/// [fan]: abanico de plumas (alto y corto en la gallina, largo en el
/// faisán).
enum TailTip { plain, lantern, tuft, fin, fan }

/// [flop]: caídas hacia adelante, sobre los ojos (cerdo).
enum EarStyle { none, pointed, round, droopy, flop }

/// Pelaje de los de pezuña (`fauna_por_planeta.md` §6): corto o lana (un
/// volumen redondo que cubre torso y cuello; cara y patas oscuras).
enum CoatStyle { short, wool }

/// Punta del hocico: lisa o disco chato (cerdo, jabalí).
enum SnoutTip { plain, disc }

/// El pie (`fauna_por_planeta.md` §6, F3a): almohadilla con dedos, o
/// pezuña con la pata de tres huesos (muslo, pierna con corvejón y caña).
/// [talon]: ave de corral (gallina, faisán): bípeda, pata de tres huesos
/// con la caña escamosa y cuatro dedos, pico y plumas.
enum FootStyle { paw, hoof, talon }

/// Patrón de la piel; los dos últimos son motivos de cultura (§2.4).
enum SkinPattern { gradient, stripes, spots, rings, shrineMarks, zigzagBands }

/// Dónde vive (§3.2 y §16.2: desde el bioma del planeta).
enum Habitat {
  forest,
  peaks,
  shallowSea,
  bay,

  /// Pradera verde.
  meadow,

  /// Pradera seca y meseta.
  dryland,

  /// Bosque frío, tundra y nieve.
  frost,

  /// Pantano y orillas de lago.
  wetland,

  /// Colinas, roca y acantilados.
  rocky,
}

/// Cuernos (§16.3).
enum HornStyle { none, nubs, curved, straight, antlers }

/// Melena alrededor del cuello o púas en el lomo (§16.3).
enum ManeStyle { none, mane, spikes }

/// Comidas (`loop_criaturas.md` §4.3). La favorita suma mucho al domar.
enum Food { berries, fruit, fish, seeds, kelp, mushrooms, honey }

/// Paleta de una especie: base, vientre, marcas, ojos y brillo (hex RGB).
class CreaturePalette {
  const CreaturePalette({
    required this.base,
    required this.belly,
    required this.marks,
    required this.eye,
    this.glow,
  });
  final int base, belly, marks, eye;
  final int? glow;
}

/// Una especie del Códice. Los rasgos son rangos o valores de la especie;
/// el individuo varía dentro de ellos (§2.1).
class SpeciesDef {
  const SpeciesDef({
    required this.number,
    required this.name,
    required this.family,
    required this.plan,
    required this.elements,
    this.implemented = true,
    this.mythIdea = '',
    this.minSize = 1,
    this.maxSize = 1,
    this.spineCount = 6,
    this.spineProfile = const [0.5, 0.8, 0.75, 0.4],
    this.bodyLength = 1.0,
    this.legLength = 0.5,
    this.legThickness = 0.08,
    this.tailCount = 1,
    this.tailSegments = 6,
    this.tailLength = 0.8,
    this.tailStiffness = 0.5,
    this.tailTip = TailTip.plain,
    this.neckLength = 0.25,
    this.snout = 0.3,
    this.ears = EarStyle.pointed,
    this.earSize = 1,
    this.whiskers = 0,
    this.finCount = 0,
    this.palette = const CreaturePalette(
      base: 0x888888,
      belly: 0xcccccc,
      marks: 0x444444,
      eye: 0x111111,
    ),
    this.rarePalette,
    this.pattern = SkinPattern.gradient,
    this.temperament = Temperament.curious,
    this.active = ActiveTime.day,
    this.group = GroupStyle.solitary,
    this.groupMin = 1,
    this.groupMax = 1,
    this.favorite = Food.berries,
    this.mount = MountKind.none,
    this.habitats = const [Habitat.forest],
    this.birdLineage,
    this.horns = HornStyle.none,
    this.mane = ManeStyle.none,
    this.shell = false,
    this.wings = false,
    this.airStyle = AirStyle.none,
    this.glidePart = GlidePart.none,
    this.bounds = false,
    this.adult,
    this.foot = FootStyle.paw,
    this.coat = CoatStyle.short,
    this.snoutTip = SnoutTip.plain,
    this.tusks = false,
    this.hump,
    this.comb = false,
  });

  /// Número fijo del Códice (#001–#151).
  final int number;
  final String name;
  final CreatureFamilyId family;
  final BodyPlan plan;
  final List<CreatureElement> elements;

  /// Falso: reservada para la fase 10 (en el Códice sale «???»).
  final bool implemented;
  final String mythIdea;

  /// Tamaño (u): largo del lomo, del pecho a la cadera.
  final double minSize, maxSize;

  /// Eslabones de la columna (cabeza incluida) y su perfil de radios
  /// (cuello, pecho, cadera, base de la cola), relativos al tamaño.
  final int spineCount;
  final List<double> spineProfile;

  /// Largo de la columna relativo al tamaño.
  final double bodyLength;

  /// Patas: largo total (muslo + pierna) y grosor, relativos al tamaño.
  final double legLength, legThickness;

  /// Colas: cuántas, eslabones, largo relativo, rigidez (0 suelta, 1 tiesa).
  final int tailCount, tailSegments;
  final double tailLength, tailStiffness;
  final TailTip tailTip;

  final double neckLength, snout;
  final EarStyle ears;

  /// × del largo de las orejas (las del desierto, grandes:
  /// `fauna_por_planeta.md` §6).
  final double earSize;
  final int whiskers, finCount;

  final CreaturePalette palette;

  /// Variante rara (1 de cada 256, §2.1).
  final CreaturePalette? rarePalette;
  final SkinPattern pattern;

  final Temperament temperament;
  final ActiveTime active;
  final GroupStyle group;
  final int groupMin, groupMax;
  final Food favorite;
  final MountKind mount;
  final List<Habitat> habitats;

  /// Para las aves: índice del linaje en `BirdLineage` (usa ese genoma).
  final int? birdLineage;

  /// Silueta (§16.3): cuernos, melena o púas, caparazón y alas de plumas.
  final HornStyle horns;
  final ManeStyle mane;
  final bool shell, wings;

  /// El aire de una montura de tierra o agua (`criaturas.md` §20).
  final AirStyle airStyle;

  /// Con qué planea (§20.4).
  final GlidePart glidePart;

  /// Por dónde se monta (§20.2).
  /// Vuela con jinete (`criaturas.md` §20.3): tiene alas de volador de
  /// tres tramos (§17.13.1, portadas de 61528a68).
  bool get fliesMounted =>
      mount == MountKind.land && airStyle == AirStyle.fly;

  MountWays get ways => MountWays.of(this);

  /// Anda a saltos: traseras juntas y delanteras juntas (§16.3).
  final bool bounds;

  /// La etapa siguiente en el Códice (la cría crece hacia ella, §16.5).
  final int? adult;

  /// Almohadilla o pezuña (con caña y corvejón).
  final FootStyle foot;
  final CoatStyle coat;
  final SnoutTip snoutTip;

  /// Colmillos que salen de la boca hacia arriba (jabalí).
  final bool tusks;

  /// Giba en la cruz (0–1); null: sale de la pesadez (`BodyFit`).
  final double? hump;

  /// Cresta y barbilla rojas (gallina).
  final bool comb;

  bool get rideable => mount != MountKind.none;
  bool get aquatic =>
      plan == BodyPlan.fish ||
      plan == BodyPlan.manta ||
      plan == BodyPlan.serpent && habitats.contains(Habitat.bay);

  /// Cuántas patas tiene el plano.
  int get legCount => switch (plan) {
    BodyPlan.quadruped => 4,
    BodyPlan.biped || BodyPlan.bird => 2,
    _ => 0,
  };
}

const _fireFox = CreaturePalette(
  base: 0xd9712c,
  belly: 0xf4e2c4,
  marks: 0xc0281e,
  eye: 0xf6d24a,
  glow: 0x7fd6ff,
);
const _whiteFox = CreaturePalette(
  base: 0xeeeae2,
  belly: 0xffffff,
  marks: 0xd02a24,
  eye: 0xe9a93a,
  glow: 0xffd57a,
);

/// Las especies del Códice: las de la fase 5 (`implemented`) y las
/// reservadas (§3.1). Ordenadas por número.
/// El Códice del planeta cargado: el fijo en modo clásico o el generado
/// por la semilla (`fauna_por_planeta.md` §6).
List<SpeciesDef> get codexSpecies => PlanetCodex.active.species;

/// El Códice fijo de siempre (#001–#143): el del «modo clásico».
final List<SpeciesDef> classicSpecies = [
  // ── Familia 1: Aves míticas (#001–#011) ─────────────────────────────
  SpeciesDef(
    number: 1,
    name: 'Pichón de brasa',
    mythIdea: 'cría del fénix',
    family: CreatureFamilyId.birds,
    plan: BodyPlan.bird,
    elements: [CreatureElement.fire],
    minSize: 0.5,
    maxSize: 0.6,
    mount: MountKind.air,
    habitats: [Habitat.peaks],
    favorite: Food.fruit,
    birdLineage: 0,
  ),
  SpeciesDef(
    number: 2,
    name: 'Fénix de cintas',
    mythIdea: 'Fenghuang / Hō-ō',
    family: CreatureFamilyId.birds,
    plan: BodyPlan.bird,
    elements: [CreatureElement.fire],
    minSize: 0.65,
    maxSize: 1.15,
    mount: MountKind.air,
    habitats: [Habitat.peaks],
    favorite: Food.fruit,
    temperament: Temperament.shy,
    birdLineage: 0,
  ),
  SpeciesDef(
    number: 3,
    name: 'Pichón de corona',
    mythIdea: 'cría de garuda',
    family: CreatureFamilyId.birds,
    plan: BodyPlan.bird,
    elements: [CreatureElement.wind],
    minSize: 0.5,
    maxSize: 0.6,
    mount: MountKind.air,
    habitats: [Habitat.peaks],
    favorite: Food.fish,
    birdLineage: 1,
  ),
  SpeciesDef(
    number: 4,
    name: 'Garuda',
    mythIdea: 'rey de las aves',
    family: CreatureFamilyId.birds,
    plan: BodyPlan.bird,
    elements: [CreatureElement.wind],
    minSize: 0.65,
    maxSize: 1.15,
    mount: MountKind.air,
    habitats: [Habitat.peaks],
    favorite: Food.fish,
    temperament: Temperament.territorial,
    birdLineage: 1,
  ),
  SpeciesDef(
    number: 5,
    name: 'Hamsa',
    family: CreatureFamilyId.birds,
    plan: BodyPlan.bird,
    elements: [CreatureElement.water],
    implemented: false,
    mount: MountKind.air,
    birdLineage: 2,
  ),
  SpeciesDef(
    number: 6,
    name: 'Adarna',
    family: CreatureFamilyId.birds,
    plan: BodyPlan.bird,
    elements: [CreatureElement.light],
    implemented: false,
    mount: MountKind.air,
    birdLineage: 3,
  ),
  for (final n in [7, 8, 9, 10, 11])
    SpeciesDef(
      number: n,
      name: '???',
      family: CreatureFamilyId.birds,
      plan: BodyPlan.bird,
      elements: [CreatureElement.wind],
      implemented: false,
    ),

  // ── Familia 2: Zorros y espíritus del bosque (#012–#022) ─────────────
  SpeciesDef(
    number: 12,
    name: 'Brote',
    mythIdea: 'espíritu de árbol (kodama)',
    family: CreatureFamilyId.foxSpirits,
    plan: BodyPlan.biped,
    elements: [CreatureElement.plant],
    minSize: 0.13,
    maxSize: 0.17,
    spineCount: 3,
    spineProfile: [0.9, 0.55, 0.5, 0.3],
    bodyLength: 0.8,
    legLength: 0.45,
    legThickness: 0.12,
    tailCount: 0,
    neckLength: 0.05,
    snout: 0.0,
    ears: EarStyle.none,
    palette: CreaturePalette(
      base: 0xd8e4c4,
      belly: 0xeef3e2,
      marks: 0x2b3324,
      eye: 0x1a1f18,
      glow: 0xc7ff9a,
    ),
    rarePalette: CreaturePalette(
      base: 0xf0d2e6,
      belly: 0xfff0fa,
      marks: 0x3a2434,
      eye: 0x1a1018,
      glow: 0xffb3e8,
    ),
    temperament: Temperament.shy,
    active: ActiveTime.dusk,
    group: GroupStyle.pack,
    groupMin: 3,
    groupMax: 6,
    favorite: Food.mushrooms,
  ),
  SpeciesDef(
    number: 13,
    name: 'Colafarol',
    mythIdea: 'zorro joven de una cola con fuego frío',
    family: CreatureFamilyId.foxSpirits,
    plan: BodyPlan.quadruped,
    elements: [CreatureElement.fire],
    minSize: 0.32,
    maxSize: 0.38,
    spineCount: 6,
    spineProfile: [0.32, 0.42, 0.36, 0.2],
    legLength: 0.75,
    legThickness: 0.09,
    tailCount: 1,
    tailSegments: 7,
    tailLength: 1.2,
    tailStiffness: 0.35,
    tailTip: TailTip.lantern,
    neckLength: 0.35,
    snout: 0.5,
    whiskers: 2,
    palette: _fireFox,
    rarePalette: _whiteFox,
    pattern: SkinPattern.shrineMarks,
    temperament: Temperament.curious,
    active: ActiveTime.night,
    favorite: Food.berries,
  ),
  SpeciesDef(
    number: 14,
    name: 'Trifarol',
    mythIdea: 'zorro de tres colas',
    family: CreatureFamilyId.foxSpirits,
    plan: BodyPlan.quadruped,
    elements: [CreatureElement.fire],
    minSize: 0.65,
    maxSize: 0.75,
    spineCount: 7,
    spineProfile: [0.3, 0.4, 0.34, 0.2],
    legLength: 0.78,
    legThickness: 0.08,
    tailCount: 3,
    tailSegments: 8,
    tailLength: 1.3,
    tailStiffness: 0.4,
    tailTip: TailTip.lantern,
    neckLength: 0.38,
    snout: 0.55,
    whiskers: 2,
    palette: _fireFox,
    rarePalette: _whiteFox,
    pattern: SkinPattern.shrineMarks,
    temperament: Temperament.shy,
    active: ActiveTime.night,
    group: GroupStyle.pair,
    groupMin: 1,
    groupMax: 2,
    favorite: Food.berries,
  ),
  SpeciesDef(
    number: 15,
    name: 'Nuevefaroles',
    mythIdea: 'zorro sabio de nueve colas',
    family: CreatureFamilyId.foxSpirits,
    plan: BodyPlan.quadruped,
    elements: [CreatureElement.fire, CreatureElement.light],
    minSize: 1.2,
    maxSize: 1.4,
    spineCount: 8,
    spineProfile: [0.28, 0.4, 0.34, 0.22],
    legLength: 0.8,
    legThickness: 0.08,
    tailCount: 9,
    tailSegments: 5,
    tailLength: 1.25,
    tailStiffness: 0.45,
    tailTip: TailTip.lantern,
    neckLength: 0.4,
    snout: 0.55,
    whiskers: 4,
    palette: _whiteFox,
    rarePalette: CreaturePalette(
      base: 0x2c2a3a,
      belly: 0x4a4660,
      marks: 0xb48cff,
      eye: 0xd8c8ff,
      glow: 0xb48cff,
    ),
    pattern: SkinPattern.shrineMarks,
    temperament: Temperament.territorial,
    active: ActiveTime.night,
    favorite: Food.honey,
    mount: MountKind.land,
  ),
  SpeciesDef(
    number: 16,
    name: 'Tamborín',
    mythIdea: 'tanuki barrigón que tamborilea',
    family: CreatureFamilyId.foxSpirits,
    plan: BodyPlan.quadruped,
    elements: [CreatureElement.earth],
    minSize: 0.45,
    maxSize: 0.55,
    spineCount: 5,
    spineProfile: [0.42, 0.7, 0.62, 0.3],
    legLength: 0.45,
    legThickness: 0.12,
    tailCount: 1,
    tailSegments: 5,
    tailLength: 0.6,
    tailStiffness: 0.6,
    tailTip: TailTip.tuft,
    neckLength: 0.2,
    snout: 0.3,
    ears: EarStyle.round,
    palette: CreaturePalette(
      base: 0x7a5a3a,
      belly: 0xd8c09a,
      marks: 0x2a1e14,
      eye: 0x140e0a,
    ),
    rarePalette: CreaturePalette(
      base: 0xb8b0a0,
      belly: 0xf0ead8,
      marks: 0x4a4038,
      eye: 0x140e0a,
    ),
    pattern: SkinPattern.rings,
    temperament: Temperament.sleepy,
    active: ActiveTime.dusk,
    favorite: Food.fruit,
  ),
  SpeciesDef(
    number: 17,
    name: 'Guardasantuario',
    mythIdea: 'perro-león guardián de los templos (komainu)',
    family: CreatureFamilyId.foxSpirits,
    plan: BodyPlan.quadruped,
    elements: [CreatureElement.stone],
    minSize: 1.3,
    maxSize: 1.5,
    spineCount: 6,
    spineProfile: [0.45, 0.6, 0.48, 0.28],
    legLength: 0.7,
    legThickness: 0.14,
    tailCount: 1,
    tailSegments: 5,
    tailLength: 0.7,
    tailStiffness: 0.75,
    tailTip: TailTip.tuft,
    neckLength: 0.22,
    snout: 0.28,
    ears: EarStyle.droopy,
    palette: CreaturePalette(
      base: 0x9a968c,
      belly: 0xc8c2b4,
      marks: 0x3f6a52,
      eye: 0xe8b84a,
    ),
    rarePalette: CreaturePalette(
      base: 0xc89a3a,
      belly: 0xe8cc80,
      marks: 0x7a2a1a,
      eye: 0x1a1a1a,
    ),
    pattern: SkinPattern.spots,
    temperament: Temperament.territorial,
    favorite: Food.seeds,
    mount: MountKind.land,
  ),
  // #018–#022: fase 10 (`codex_phase10.dart`).
  ...foxSpiritsRest,

  // ── Familia 3: Mantas, guardianes y peces del arrecife (#023–#033) ───
  SpeciesDef(
    number: 23,
    name: 'Chispa de arrecife',
    mythIdea: 'peces que van en cardumen',
    family: CreatureFamilyId.reef,
    plan: BodyPlan.fish,
    elements: [CreatureElement.water],
    minSize: 0.11,
    maxSize: 0.14,
    spineCount: 6,
    spineProfile: [0.35, 0.45, 0.3, 0.12],
    tailCount: 0,
    finCount: 2,
    snout: 0.15,
    ears: EarStyle.none,
    palette: CreaturePalette(
      base: 0x2a9ad8,
      belly: 0xe8f4ff,
      marks: 0xf6c23a,
      eye: 0x101010,
    ),
    rarePalette: CreaturePalette(
      base: 0xe85a8a,
      belly: 0xfff0f4,
      marks: 0xffffff,
      eye: 0x101010,
    ),
    pattern: SkinPattern.stripes,
    temperament: Temperament.shy,
    active: ActiveTime.always,
    group: GroupStyle.school,
    groupMin: 10,
    groupMax: 20,
    favorite: Food.kelp,
    habitats: [Habitat.shallowSea],
  ),
  SpeciesDef(
    number: 24,
    name: 'Raya de marea',
    mythIdea: 'manta joven',
    family: CreatureFamilyId.reef,
    plan: BodyPlan.manta,
    elements: [CreatureElement.water],
    minSize: 0.75,
    maxSize: 0.85,
    spineCount: 4,
    spineProfile: [0.3, 0.35, 0.25, 0.1],
    tailCount: 1,
    tailSegments: 6,
    tailLength: 1.0,
    tailStiffness: 0.2,
    ears: EarStyle.none,
    palette: CreaturePalette(
      base: 0x2a3a5a,
      belly: 0xf2f4f6,
      marks: 0x6ad0e0,
      eye: 0x0a0a0a,
    ),
    pattern: SkinPattern.zigzagBands,
    temperament: Temperament.curious,
    active: ActiveTime.always,
    group: GroupStyle.pair,
    groupMin: 1,
    groupMax: 3,
    favorite: Food.kelp,
    habitats: [Habitat.shallowSea],
  ),
  SpeciesDef(
    number: 25,
    name: 'Manta del velo',
    mythIdea: 'manta grande que lleva a los navegantes',
    family: CreatureFamilyId.reef,
    plan: BodyPlan.manta,
    elements: [CreatureElement.water, CreatureElement.wind],
    minSize: 2.2,
    maxSize: 2.6,
    spineCount: 4,
    spineProfile: [0.3, 0.35, 0.25, 0.1],
    tailCount: 1,
    tailSegments: 8,
    tailLength: 1.1,
    tailStiffness: 0.2,
    ears: EarStyle.none,
    palette: CreaturePalette(
      base: 0x1c2638,
      belly: 0xf2f4f6,
      marks: 0x7ae0d0,
      eye: 0x0a0a0a,
      glow: 0x7ae0d0,
    ),
    rarePalette: CreaturePalette(
      base: 0xe8e8ee,
      belly: 0xffffff,
      marks: 0x3a6ad8,
      eye: 0x0a0a0a,
      glow: 0x8ab0ff,
    ),
    pattern: SkinPattern.zigzagBands,
    temperament: Temperament.curious,
    active: ActiveTime.always,
    favorite: Food.fish,
    mount: MountKind.water,
    habitats: [Habitat.shallowSea],
  ),
  SpeciesDef(
    number: 26,
    name: 'Honu anciana',
    mythIdea: 'tortuga sabia que guía a los navegantes',
    family: CreatureFamilyId.reef,
    plan: BodyPlan.quadruped,
    elements: [CreatureElement.water, CreatureElement.earth],
    minSize: 1.1,
    maxSize: 1.3,
    spineCount: 5,
    spineProfile: [0.22, 0.62, 0.58, 0.15],
    bodyLength: 0.9,
    legLength: 0.35,
    legThickness: 0.16,
    tailCount: 1,
    tailSegments: 3,
    tailLength: 0.25,
    tailStiffness: 0.8,
    neckLength: 0.35,
    snout: 0.2,
    ears: EarStyle.none,
    palette: CreaturePalette(
      base: 0x4f6a3a,
      belly: 0xd8c890,
      marks: 0xa8783a,
      eye: 0x101010,
    ),
    pattern: SkinPattern.zigzagBands,
    temperament: Temperament.sleepy,
    active: ActiveTime.always,
    favorite: Food.kelp,
    mount: MountKind.amphibious,
    habitats: [Habitat.shallowSea],
  ),
  SpeciesDef(
    number: 27,
    name: 'Guardián de la bahía',
    mythIdea: 'guardián de agua (taniwha)',
    family: CreatureFamilyId.reef,
    plan: BodyPlan.serpent,
    elements: [CreatureElement.water],
    minSize: 3.2,
    maxSize: 3.8,
    spineCount: 18,
    spineProfile: [0.09, 0.1, 0.08, 0.03],
    bodyLength: 2.2,
    tailCount: 0,
    finCount: 6,
    neckLength: 0.1,
    snout: 0.6,
    ears: EarStyle.none,
    whiskers: 2,
    palette: CreaturePalette(
      base: 0x1f5a5a,
      belly: 0xc8e0c8,
      marks: 0xe8d8a0,
      eye: 0xff9a3a,
      glow: 0x9affe0,
    ),
    rarePalette: CreaturePalette(
      base: 0x5a1f2a,
      belly: 0xe8c8c0,
      marks: 0xf0c060,
      eye: 0x9affe0,
      glow: 0xffb070,
    ),
    pattern: SkinPattern.zigzagBands,
    temperament: Temperament.territorial,
    active: ActiveTime.always,
    favorite: Food.fish,
    mount: MountKind.water,
    habitats: [Habitat.bay],
  ),
  // #028–#033 y las familias 4–13: fase 10 (`codex_phase10.dart`).
  ...reefRest,
  ...phase10Families,
];

/// La especie con ese número (o null si no está en la lista todavía).
SpeciesDef? speciesByNumber(int number) {
  for (final s in codexSpecies) {
    if (s.number == number) return s;
  }
  // Los legendarios (#144–#151): fase 11 o los del planeta.
  for (final l in legends) {
    if (l.number == number) return l.species;
  }
  return null;
}
