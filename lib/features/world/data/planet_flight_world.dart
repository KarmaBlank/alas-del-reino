import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_world.dart';
import '../../flight/domain/thermal_field.dart';
import '../../planet/domain/sea_waves.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../scenery/domain/scenery_obstacles.dart';

/// Adaptador: responde a las preguntas del vuelo usando el terreno del
/// planeta y sus corrientes de aire.
class PlanetFlightWorld implements FlightWorld {
  PlanetFlightWorld(this.sampler, {SeaWaves? waves})
    : waves = waves ?? SeaWaves.calm(),
      thermals = ThermalField.generate(
        seed: sampler.config.seed,
        elevationAt: (d) => sampler.elevation(d.x, d.y, d.z),
        surfaceRadius: (d) => sampler.surfaceRadius(d.x, d.y, d.z),
      );

  final TerrainSampler sampler;

  /// Rocas y árboles cercanos (los llena la escenografía al cargarlos).
  final SceneryObstacles obstacles = SceneryObstacles();
  final ThermalField thermals;

  /// La marejada del mar; [time] avanza con el juego para que el agua (y
  /// lo que flota en ella) suba y baje con las olas.
  final SeaWaves waves;
  double time = 0;

  @override
  double get seaRadius => sampler.config.radius;

  /// El suelo, o la superficie del agua con sus olas. Las olas solo
  /// llegan al mar abierto: un lago queda quieto (ver
  /// [TerrainSampler.swell]); el dibujo del agua usa el mismo valor.
  @override
  double surfaceRadius(Vector3 d) {
    final e = sampler.elevation(d.x, d.y, d.z);
    final r = sampler.config.radius;
    if (e > 0) {
      final h = e * sampler.config.maxElevation;
      // Lago de montaña (`worldgen.md` §13.3): el agua está a su nivel.
      final lake = sampler.lakeLevel(d.x, d.y, d.z);
      if (lake != null && h < lake) return r + lake;
      return r + h;
    }
    final swell = sampler.swell(d.x, d.y, d.z);
    if (swell <= 0) return r;
    return r + waves.height(d * r, time) * swell;
  }

  @override
  double floorRadius(Vector3 d) =>
      sampler.config.radius +
      sampler.elevation(d.x, d.y, d.z) * sampler.config.maxElevation;

  @override
  bool isWater(Vector3 d) {
    final e = sampler.elevation(d.x, d.y, d.z);
    if (e <= 0) return true;
    final lake = sampler.lakeLevel(d.x, d.y, d.z);
    return lake != null && e * sampler.config.maxElevation < lake;
  }

  @override
  double updraft(Vector3 position) => thermals.lift(position);

  @override
  Vector3? obstaclePush(Vector3 position, double radius) =>
      obstacles.push(position, radius);
}
