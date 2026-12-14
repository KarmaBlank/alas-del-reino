import 'dart:math' as math;

import 'body_fit.dart';
import 'creature_family.dart';

/// Mezcla de enteros de 32 bits, igual en cualquier máquina (no depende de
/// `hashCode`). Base de todas las semillas de criaturas (§2.1, §5.1).
int mixSeed(int a, [int b = 0, int c = 0, int d = 0]) {
  var h = 0x9e3779b9;
  for (final v in [a, b, c, d]) {
    h ^= v & 0xffffffff;
    h = (h * 0x85ebca6b) & 0xffffffff;
    h ^= h >> 13;
    h = (h * 0xc2b2ae35) & 0xffffffff;
    h ^= h >> 16;
  }
  return h;
}

/// Probabilidad de la variante rara de color (§2.1).
const rareChance = 1 / 256;

/// Un individuo (`criaturas.md` §2.1): su especie más una semilla. Todo lo
/// demás sale de ahí, igual en cualquier máquina. Se guarda en 6 bytes
/// (número del Códice y semilla), nunca la malla.
class CreatureGenome {
  CreatureGenome._({
    required this.species,
    required this.seed,
    required this.size,
    required this.lengthScale,
    required this.girthScale,
    required this.legScale,
    required this.tailScale,
    required this.hueShift,
    required this.patternPhase,
    required this.temperament,
    required this.rare,
    required this.statPotentials,
    required this.growth,
    required this.rareOdds,
    this.coat = false,
  });

  /// [growth] (0,4–1): tamaño de cría (§16.5); [rareOdds], la
  /// probabilidad de la variante rara (las crías la sacan más seguido).
  factory CreatureGenome(
    SpeciesDef species,
    int seed, {
    double growth = 1,
    double rareOdds = rareChance,
    bool coat = false,
  }) {
    final r = math.Random(mixSeed(species.number, seed, 0x5eed));
    double vary(double amount) => 1 + (r.nextDouble() * 2 - 1) * amount;
    final size =
        (species.minSize + (species.maxSize - species.minSize) * r.nextDouble()) *
        growth;
    // 70 % el temperamento típico de la especie; si no, otro al azar.
    final typical = r.nextDouble() < 0.7;
    final other = Temperament.values[r.nextInt(Temperament.values.length)];
    final rare = r.nextDouble() < rareOdds;
    final stats = [for (var i = 0; i < 4; i++) 1 + r.nextInt(5)];
    return CreatureGenome._(
      species: species,
      seed: seed,
      size: size,
      lengthScale: vary(0.08),
      girthScale: vary(0.08),
      legScale: vary(0.06),
      tailScale: vary(0.08),
      hueShift: (r.nextDouble() * 2 - 1) * 0.03,
      patternPhase: r.nextDouble(),
      temperament: typical ? species.temperament : other,
      rare: rare,
      statPotentials: species.rideable ? stats : const [],
      growth: growth,
      rareOdds: rareOdds,
      coat: coat,
    );
  }

  final SpeciesDef species;
  final int seed;

  /// Tamaño (u) dentro del rango de la especie.
  final double size;

  /// Variación chica del individuo (±8 %): nunca cambia la silueta grande.
  final double lengthScale, girthScale, legScale, tailScale;

  /// Corrimiento de tono (vueltas, ±0,03).
  final double hueShift;

  /// Dónde caen las manchas y franjas (0–1).
  final double patternPhase;

  final Temperament temperament;
  final bool rare;

  /// Luce el pelaje raro sin serlo (premio del Códice, `codice_v2.md`
  /// §2). No cambia [rare] (el Códice y el coop siguen viendo la de
  /// verdad).
  final bool coat;

  /// Cuánto creció (0,4–1; 1 = adulta). [size] ya lo incluye.
  final double growth;

  /// Con qué probabilidad salió rara (para rearmarla igual).
  final double rareOdds;

  /// Qué tan cría es (1 recién nacida, 0 adulta).
  double get youth => ((1 - growth) / 0.6).clamp(0.0, 1.0);

  /// La cría tiene la cabeza y los ojos más grandes (§16.5): +30 % la
  /// cabeza y +20 % los ojos al nacer, nada de adulta.
  double get headScale => 1 + 0.3 * youth;
  double get eyeScale => 1 + 0.2 * youth;

  /// Se monta si la especie se monta y ya es adulta (§16.5).
  bool get rideable => species.rideable && growth >= 1;

  /// Potencial (1–5) de rapidez, aguante, apetito y brío (§4.6 del
  /// paraguas). Vacío si no se monta.
  final List<int> statPotentials;

  CreaturePalette get palette {
    if (!rare && !coat) return species.palette;
    return species.rarePalette ?? _derivedRare(species.palette);
  }

  /// Variante rara sin paleta propia (§16.4): la base y las marcas se
  /// cambian por tonos claros y brillantes (un «albino dorado»).
  static CreaturePalette _derivedRare(CreaturePalette p) {
    int lift(int hex, double k, int towards) {
      int ch(int s) => (hex >> s) & 255;
      int to(int s) => (towards >> s) & 255;
      int mix(int s) => (ch(s) + (to(s) - ch(s)) * k).round().clamp(0, 255);
      return (mix(16) << 16) | (mix(8) << 8) | mix(0);
    }

    return CreaturePalette(
      base: lift(p.base, 0.7, 0xf4ecd8),
      belly: lift(p.belly, 0.5, 0xffffff),
      marks: lift(p.marks, 0.75, 0xe8b040),
      eye: p.eye,
      glow: p.glow ?? 0xffe08a,
    );
  }

  /// Largo de la columna (u), de la nariz a la base de la cola.
  double get spineLength =>
      size *
      species.bodyLength *
      lengthScale *
      // Los de pezuña: la columna lleva cuello y cabeza, y el torso tiene
      // que ser tan largo como alta la cruz (`fauna_por_planeta.md` §6).
      (species.foot == FootStyle.hoof ? hoofLength : 1);

  /// Cuánto más larga la columna de los de pezuña.
  static const hoofLength = 1.35;

  /// Largo total de una pata (muslo + pierna), ya con las proporciones
  /// creíbles (§19.2).
  double get legLength => _rawLegLength * fit.legFactor;

  double get _rawLegLength => size * species.legLength * legScale;

  /// Radio de la pata (u), el de la malla del muslo y la canilla: sostiene
  /// el peso del torso (§19.2).
  double get legRadius => fit.legRadius;

  /// Proporciones creíbles (§19.2): cuánto se alargan las patas, se afina
  /// el torso y engordan las patas.
  late final BodyFit fit = BodyFit.of(
    species,
    radii: _rawSpineRadii(),
    spineLength: spineLength,
    legLength: _rawLegLength,
  );

  double get tailLength => size * species.tailLength * tailScale;

  /// Radio de cada eslabón de la columna, interpolando el perfil (§2.3),
  /// con el torso que las patas aguantan (§19.2).
  List<double> spineRadii() {
    final k = fit.girthFactor;
    return [for (final r in _rawSpineRadii()) r * k];
  }

  List<double> _rawSpineRadii() {
    final raw = _profileRadii();
    if (species.foot != FootStyle.hoof || raw.length < 3) return raw;
    // Los de pezuña: grupa llena, casi tan alta como el pecho; la cola
    // nace de ella, no del torso que se afina (`fauna_por_planeta.md` §6).
    var big = 0.0;
    for (final r in raw) {
      big = math.max(big, r);
    }
    final half = raw.length ~/ 2;
    return [
      for (var i = 0; i < raw.length; i++)
        i < half ? raw[i] : math.max(raw[i], big * hoofRump),
    ];
  }

  /// La grupa de los de pezuña, en radios del pecho.
  static const hoofRump = 0.85;

  List<double> _profileRadii() {
    final n = species.spineCount;
    final p = species.spineProfile;
    return [
      for (var i = 0; i < n; i++)
        () {
          final t = n == 1 ? 0.0 : i / (n - 1) * (p.length - 1);
          final k = t.floor().clamp(0, p.length - 2);
          final f = t - k;
          return (p[k] * (1 - f) + p[k + 1] * f) * size * girthScale * 0.5;
        }(),
    ];
  }

  /// Bytes que identifican al individuo: número del Códice y semilla.
  @override
  bool operator ==(Object other) =>
      other is CreatureGenome &&
      other.species.number == species.number &&
      other.seed == seed;

  @override
  int get hashCode => Object.hash(species.number, seed);
}
