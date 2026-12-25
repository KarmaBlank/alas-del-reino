import '../../villages/domain/legendaries.dart';
import 'creature_family.dart';
import 'planet_species.dart';

/// Quién vuela y quién planea en el Códice de un planeta
/// (`criaturas.md` §20.5–20.6). Dart puro.
///
/// Se aplica **después** de generar cada especie y sin tiradas nuevas: los
/// nombres, colores, tamaños y números no cambian (las partidas guardadas
/// siguen igual). Solo agrega el medio de aire y la parte del cuerpo con
/// [PlanetSpecies.copy].
abstract final class PlanetFlight {
  /// Lo que gana cada bioma, en orden, entre sus monturas sin alas (la más
  /// chica primero): (aire, parte, si le salen alas).
  static const quotas = <Habitat, List<(AirStyle, GlidePart, bool)>>{
    Habitat.meadow: [(AirStyle.glide, GlidePart.shortWings, true)],
    Habitat.forest: [
      (AirStyle.glide, GlidePart.membrane, false),
      (AirStyle.glide, GlidePart.membrane, false),
    ],
    Habitat.dryland: [(AirStyle.glide, GlidePart.ribSail, false)],
    Habitat.peaks: [(AirStyle.glide, GlidePart.shortWings, true)],
    Habitat.rocky: [(AirStyle.fly, GlidePart.none, true)],
  };

  /// Las monturas que ya nacen con alas (reino aire): en las cumbres
  /// vuelan; en el bosque y la pradera (el 12 % al azar), planean.
  static (AirStyle, GlidePart) _winged(Habitat b) => b == Habitat.peaks
      ? (AirStyle.fly, GlidePart.none)
      : (AirStyle.glide, GlidePart.shortWings);

  /// Las 143 comunes, con su aire. [niches] y [species] van en el mismo
  /// orden (el de `PlanetCodex.niches`).
  static List<SpeciesDef> assign(List<Niche> niches, List<SpeciesDef> species) {
    final out = List<SpeciesDef>.of(species);
    final byBiome = <Habitat, List<int>>{};
    for (var i = 0; i < species.length && i < niches.length; i++) {
      final n = niches[i];
      if (n.role != NicheRole.mount || !species[i].rideable) continue;
      if (species[i].mount != MountKind.land) continue;
      if (species[i].wings) {
        final (air, part) = _winged(n.biome);
        out[i] = PlanetSpecies.copy(species[i], airStyle: air, glidePart: part);
        continue;
      }
      (byBiome[n.biome] ??= []).add(i);
    }
    for (final MapEntry(key: b, value: quota) in quotas.entries) {
      final list = byBiome[b] ?? const <int>[];
      final order = [...list]
        ..sort((x, y) {
          final c = species[x].maxSize.compareTo(species[y].maxSize);
          return c != 0 ? c : species[x].number.compareTo(species[y].number);
        });
      for (var k = 0; k < quota.length && k < order.length; k++) {
        final (air, part, wings) = quota[k];
        final i = order[k];
        out[i] = PlanetSpecies.copy(
          species[i],
          wings: wings || species[i].wings,
          airStyle: air,
          glidePart: part,
        );
      }
    }
    return out;
  }

  /// Las legendarias (§20.5): vuelan la de cumbres (#145) y la de
  /// roquedal (#151); planea la de bosque (#144). [legends] en el orden
  /// de `PlanetCodex` (bosque, cumbres, tundra, meseta, pradera, bahía,
  /// pantano, roquedal).
  static List<Legend> assignLegends(List<Legend> legends) => [
    for (var i = 0; i < legends.length; i++)
      switch (i) {
        0 => _legend(legends[i], AirStyle.glide, GlidePart.membrane, false),
        1 || 7 => _legend(legends[i], AirStyle.fly, GlidePart.none, true),
        _ => legends[i],
      },
  ];

  static Legend _legend(Legend l, AirStyle air, GlidePart part, bool wings) =>
      Legend(
        PlanetSpecies.copy(
          l.species,
          wings: wings || l.species.wings,
          airStyle: air,
          glidePart: part,
        ),
        l.condition,
        bondedNeeded: l.bondedNeeded,
      );
}
