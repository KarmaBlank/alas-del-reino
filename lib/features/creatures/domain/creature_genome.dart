import 'dart:math' as math;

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
  });

  factory CreatureGenome(SpeciesDef species, int seed) {
    final r = math.Random(mixSeed(species.number, seed, 0x5eed));
    double vary(double amount) => 1 + (r.nextDouble() * 2 - 1) * amount;
    final size =
        species.minSize + (species.maxSize - species.minSize) * r.nextDouble();
    // 70 % el temperamento típico de la especie; si no, otro al azar.
    final typical = r.nextDouble() < 0.7;
    final other = Temperament.values[r.nextInt(Temperament.values.length)];
    final rare = r.nextDouble() < rareChance;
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

  /// Potencial (1–5) de rapidez, aguante, apetito y brío (§4.6 del
  /// paraguas). Vacío si no se monta.
  final List<int> statPotentials;

  CreaturePalette get palette =>
      rare && species.rarePalette != null ? species.rarePalette! : species.palette;

  /// Largo de la columna (u), de la nariz a la base de la cola.
  double get spineLength => size * species.bodyLength * lengthScale;

  /// Largo total de una pata (muslo + pierna).
  double get legLength => size * species.legLength * legScale;

  double get tailLength => size * species.tailLength * tailScale;

  /// Radio de cada eslabón de la columna, interpolando el perfil (§2.3).
  List<double> spineRadii() {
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
