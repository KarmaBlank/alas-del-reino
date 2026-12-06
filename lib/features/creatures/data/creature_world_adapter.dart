import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_world.dart';
import '../../planet/domain/biome.dart';
import '../../villages/domain/culture.dart';
import '../../world/data/planet_flight_world.dart';
import '../domain/body/verlet_chain.dart';
import '../domain/creature_family.dart';
import '../domain/creature_world.dart';

/// Adaptador (`criaturas.md` §4.7): responde a las criaturas con las
/// mismas preguntas que ya hace el vuelo (`FlightWorld`). En el planeta,
/// [habitatAt] sale del bioma y [cultureAt] de la cultura del continente
/// (§16.1–§16.2); si no, decide por altura.
class FlightCreatureWorld implements CreatureWorld {
  FlightCreatureWorld(this.world);

  final FlightWorld world;

  /// Bioma y cultura ya preguntados, por punto (las ranuras de aparición
  /// caen siempre en los mismos puntos dentro de un ciclo).
  final Map<int, (Biome, CultureId)> _cache = {};

  (Biome, CultureId)? _region(Vector3 d) {
    final w = world;
    if (w is! PlanetFlightWorld) return null;
    final key = Object.hash(
      (d.x * 4096).round(),
      (d.y * 4096).round(),
      (d.z * 4096).round(),
    );
    final hit = _cache[key];
    if (hit != null) return hit;
    if (_cache.length > 6000) _cache.clear();
    final s = w.sampler;
    final biome = s.sample(d.x, d.y, d.z).biome;
    final c = s.plates.continentAt(d.x, d.y, d.z);
    final r = (biome, Culture.forContinent(c, s.config.seed));
    _cache[key] = r;
    return r;
  }

  /// La cultura del continente en [p] (null fuera del planeta).
  CultureId? cultureAt(Vector3 p) => _region(p.normalized())?.$2;

  /// Hondura máxima del mar con arrecife (u) y de una bahía.
  static const reefDepth = 25.0;
  static const bayDepth = 6.0;

  /// Altura sobre el mar desde la que empiezan los picos (u).
  static const peaksAbove = 140.0;

  @override
  Vector3 groundPoint(Vector3 p) {
    final d = p.normalized();
    return d * world.floorRadius(d);
  }

  @override
  LocalGround localGround(Vector3 p) {
    final d = p.normalized();
    final c = d * world.floorRadius(d);
    // Normal por diferencias, con dos puntos a 0,6 u.
    var t = d.cross(Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = d.cross(Vector3(1, 0, 0));
    t.normalize();
    final b = d.cross(t)..normalize();
    Vector3 at(Vector3 off) {
      final q = (c + off).normalized();
      return q * world.floorRadius(q);
    }

    final pa = at(t * 0.6), pb = at(b * 0.6);
    var n = (pa - c).cross(pb - c);
    if (n.dot(d) < 0) n = -n;
    if (n.length2 < 1e-12) n = d.clone();
    n.normalize();
    // Si la pendiente es muy fuerte, se mezcla con la radial: el plano
    // local nunca deja a una criatura parada de costado.
    if (n.dot(d) < 0.5) n = (n + d)..normalize();
    final water = world.isWater(d)
        ? (world.surfaceRadius(d) - world.floorRadius(d)).clamp(0.0, 1e4)
        : 0.0;
    return LocalGround(point: c, normal: n, waterHeight: water.toDouble());
  }

  @override
  Habitat? habitatAt(Vector3 p) {
    final d = p.normalized();
    final floor = world.floorRadius(d);
    final sea = world.seaRadius;
    if (world.isWater(d)) {
      final depth = sea - floor;
      if (depth <= bayDepth) return Habitat.bay;
      if (depth <= reefDepth) return Habitat.shallowSea;
      return null;
    }
    final h = floor - sea;
    if (h > peaksAbove) return Habitat.peaks;
    if (h <= 1.5) return null;
    final region = _region(d);
    if (region == null) return Habitat.forest;
    return switch (region.$1) {
      Biome.forest => Habitat.forest,
      Biome.meadow => Habitat.meadow,
      Biome.dryGrass || Biome.plateau => Habitat.dryland,
      Biome.coldForest || Biome.tundra || Biome.snow => Habitat.frost,
      Biome.swamp => Habitat.wetland,
      Biome.hills || Biome.rock || Biome.cliffs => Habitat.rocky,
      // Playa y orillas de lago: humedal.
      _ => Habitat.wetland,
    };
  }
}
