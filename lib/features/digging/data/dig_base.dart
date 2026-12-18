import '../../planet/domain/biome.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../domain/dig_lattice.dart';
import '../domain/dig_materials.dart';
import '../domain/voxel_grid.dart';

/// Un vértice de la retícula del parche fino: radio del suelo, color,
/// bioma y si es agua (mar o lago).
class LatticeVertex {
  const LatticeVertex(this.radius, this.color, this.biome, this.wet);
  final double radius;
  final LinearColor color;
  final Biome biome;
  final bool wet;
}

/// El suelo natural del picado (`picar.md` §2): la superficie del parche
/// fino, leída de la semilla vértice a vértice (con caché). Igual en el
/// hilo principal y en los isolates (mismo cálculo, mismos números).
class DigBase {
  DigBase(this.sampler)
      : lattice = DigLattice(
            maxLevel: sampler.config.maxLevel,
            patchResolution: sampler.config.patchResolution);

  factory DigBase.of(PlanetConfig config) => DigBase(TerrainSampler(config));

  /// El de [config] guardado en este isolate (el último): los hilos fijos
  /// del picado ([DigWorkers]) no lo rehacen en cada trabajo.
  static DigBase shared(PlanetConfig config) {
    final b = _shared;
    final c = b?.sampler.config;
    if (b != null &&
        c!.seed == config.seed &&
        c.radius == config.radius &&
        c.maxElevation == config.maxElevation &&
        c.patchResolution == config.patchResolution &&
        c.maxLevel == config.maxLevel &&
        (c.atlas == null) == (config.atlas == null)) {
      return b;
    }
    return _shared = DigBase.of(config);
  }

  static DigBase? _shared;

  final TerrainSampler sampler;
  final DigLattice lattice;
  final Map<int, LatticeVertex> _cache = {};

  double get planetRadius => sampler.config.radius;

  /// El vértice (a, b) de la cara [face].
  LatticeVertex vertex(int face, int a, int b) {
    final key = (face << 34) | (a << 17) | b;
    final hit = _cache[key];
    if (hit != null) return hit;
    if (_cache.length > 20000) _cache.clear();
    final d = VoxelGrid.direction(face, lattice.uOf(a), lattice.uOf(b));
    final s = sampler.sample(d.x, d.y, d.z);
    final top = sampler.config.maxElevation;
    // Como `buildTerrainPatch`: el radio sale de la elevación tal cual.
    final r = sampler.config.radius + s.elevation * top;
    final lake = sampler.lakeLevel(d.x, d.y, d.z);
    final wet =
        s.elevation <= 0.0005 || (lake != null && s.elevation * top < lake);
    return _cache[key] = LatticeVertex(r, s.color, s.biome, wet);
  }

  /// El suelo natural en (u, v) de la cara [face]: radio, color, bioma (el
  /// del vértice más cercano) y agua.
  ({double radius, LinearColor color, Biome biome, bool wet}) at(
      int face, double u, double v) {
    final (a, s) = lattice.locate(u);
    final (b, t) = lattice.locate(v);
    final v00 = vertex(face, a, b), v10 = vertex(face, a + 1, b);
    final v01 = vertex(face, a, b + 1), v11 = vertex(face, a + 1, b + 1);
    final (w00, w10, w01, w11) = DigLattice.weights(s, t);
    final r = DigLattice.interp(
        v00.radius, v10.radius, v01.radius, v11.radius, s, t);
    LinearColor mix() => LinearColor(
          v00.color.r * w00 + v10.color.r * w10 + v01.color.r * w01 + v11.color.r * w11,
          v00.color.g * w00 + v10.color.g * w10 + v01.color.g * w01 + v11.color.g * w11,
          v00.color.b * w00 + v10.color.b * w10 + v01.color.b * w01 + v11.color.b * w11,
        );
    final near = s < 0.5
        ? (t < 0.5 ? v00 : v01)
        : (t < 0.5 ? v10 : v11);
    return (
      radius: r,
      color: mix(),
      biome: near.biome,
      wet: v00.wet || v10.wet || v01.wet || v11.wet,
    );
  }

  /// Solo el radio del suelo natural en (u, v).
  double radiusAt(int face, double u, double v) {
    final (a, s) = lattice.locate(u);
    final (b, t) = lattice.locate(v);
    return DigLattice.interp(
        vertex(face, a, b).radius,
        vertex(face, a + 1, b).radius,
        vertex(face, a, b + 1).radius,
        vertex(face, a + 1, b + 1).radius,
        s,
        t);
  }

  /// El material natural a [depth] capas bajo la superficie en (u, v).
  DigMaterial naturalAt(int face, double u, double v, int depth) {
    final g = at(face, u, v);
    return DigRules.layer(g.biome, g.color, depth);
  }
}
