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
    final floor = floorAt(d, p.length);
    // El lomo de un titán o un pedestal (§7.1.1): cuenta como suelo para
    // la que ya está encima (hasta [raisedReach] u abajo de su punto); la
    // que va por el terreno debajo de un titán del cielo no sube a él.
    final w = world;
    if (w is PlanetFlightWorld) {
      final top = w.raised(d);
      if (top != null && top > floor && top <= p.length + raisedReach) {
        return d * top;
      }
    }
    return d * floor;
  }

  /// El suelo en [d] para lo que está a [height] del centro: el primero
  /// bajo esa altura ([PlanetFlightWorld.floorRadiusFor], como los
  /// cerebros de los animales). Antes era [FlightWorld.floorRadius], que
  /// en lo picado y en las cuevas mira los pies del viajero: lejos de él
  /// daba la superficie de arriba, y la criatura que caía a una cueva se
  /// iba 14 u para arriba, rebotaba y cruzaba paredes (2026-12-16). Si su
  /// sección aún no tiene malla (NaN), el de antes.
  double floorAt(Vector3 d, double height) {
    final w = world;
    if (w is PlanetFlightWorld) {
      final f = w.floorRadiusFor(d, height);
      if (!f.isNaN) return f;
    }
    return world.floorRadius(d);
  }

  /// Hasta cuánto por encima de su punto un piso alzado cuenta como suelo
  /// (u): un escalón del lomo, no el titán que pasa por arriba.
  static const raisedReach = 1.5;

  /// El suelo local con curvatura (`criaturas.md` §4.7.1): seis
  /// consultas a [groundPoint] alrededor de [p], a [reach] u.
  @override
  LocalGround localGround(Vector3 p, {double reach = 0.6}) {
    final d = p.normalized();
    final water = world.isWater(d)
        ? (world.surfaceRadius(d) - world.floorRadius(d)).clamp(0.0, 1e4)
        : 0.0;
    return LocalGround.fit(
      p,
      groundPoint,
      up: d,
      reach: reach,
      waterHeight: water.toDouble(),
    );
  }

  /// El hábitat por dirección (a ~3 u): el repoblado pregunta lo mismo
  /// cada 2 s por cada casilla cercana y costaba 15–31 ms en un cuadro
  /// (medido con la foto de la cueva, `picar.md` §5).
  final Map<(int, int, int), Habitat?> _habitats = {};

  @override
  Habitat? habitatAt(Vector3 p) {
    final d = p.normalized();
    final key = (
      (d.x * 4096).round(),
      (d.y * 4096).round(),
      (d.z * 4096).round(),
    );
    if (_habitats.containsKey(key)) return _habitats[key];
    if (_habitats.length > 20000) _habitats.clear();
    return _habitats[key] = _habitatNow(d);
  }

  Habitat? _habitatNow(Vector3 d) {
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
