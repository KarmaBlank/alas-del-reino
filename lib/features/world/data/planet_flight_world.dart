import 'dart:math' as math;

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

  /// Suelo que camina (el lomo de un colosal, `colosales.md` §9.1): el
  /// radio de su superficie en esa dirección, o null. Lo pone el
  /// controlador de colosales solo mientras el viajero va encima.
  double? Function(Vector3 unitDirection)? deck;

  /// Pisos firmes chicos (el pedestal de un santuario, `coop_loop.md`
  /// §4.2): cada uno da el radio de su piso en una dirección, o null fuera
  /// de él. Cada controlador pone el suyo solo mientras el viajero va
  /// encima (así, de costado no te sube de golpe).
  final Map<Object, double? Function(Vector3 unitDirection)> floors = {};

  /// Suelo de voxels picados o puestos (`picar.md` §5): el radio de la
  /// tapa de la columna en esa dirección, o null donde el terreno es el
  /// natural. Lo pone el controlador del picado.
  double? Function(Vector3 unitDirection)? voxelGround;

  /// Agua de celdas (`water.md` §12.5): el radio de su superficie en esa
  /// dirección si es honda para nadar, o null. Lo pone el controlador del
  /// agua líquida.
  double? Function(Vector3 unitDirection)? liquidSurface;

  /// Lo que se pisa encima del terreno en [d] (el lomo de un titán, el
  /// pedestal de un santuario), o null: para las criaturas, que caminan
  /// sobre el piso de verdad (`criaturas.md` §7.1.1).
  double? raised(Vector3 d) => _raised(d);

  /// Lo más alto de [deck] y [floors] en [d], o null.
  double? _raised(Vector3 d) {
    var top = deck?.call(d);
    for (final f in floors.values) {
      final h = f(d);
      if (h != null && (top == null || h > top)) top = h;
    }
    return top;
  }

  @override
  double get seaRadius => sampler.config.radius;

  /// El suelo, o la superficie del agua con sus olas. Las olas solo
  /// llegan al mar abierto: un lago queda quieto (ver
  /// [TerrainSampler.swell]); el dibujo del agua usa el mismo valor.
  @override
  double surfaceRadius(Vector3 d) {
    final top = _raised(d);
    if (top != null) return math.max(top, _ground(d));
    return _ground(d);
  }

  double _ground(Vector3 d) {
    final g = _natural(d);
    final w = liquidSurface?.call(d);
    return w != null && w > g ? w : g;
  }

  double _natural(Vector3 d) {
    if (voxelGround?.call(d) case final v?) return v;
    final e = sampler.elevation(d.x, d.y, d.z);
    final r = sampler.config.radius;
    if (e > 0) {
      final h = e * sampler.config.maxElevation;
      // Lago de montaña (`worldgen.md` §13.3): el agua está a su nivel.
      final lake = sampler.lakeLevel(d.x, d.y, d.z);
      if (lake != null && h < lake) return r + lake;
      return r + h;
    }
    // Lo que toca el agua la hace ondular (`water.md` §11): lo que flota
    // se mece al pasar el anillo.
    final ripple = waves.ripples.active.isEmpty
        ? 0.0
        : waves.ripples.height(d * r, time);
    final swell = sampler.swell(d.x, d.y, d.z);
    if (swell <= 0) return r + ripple;
    return r + waves.height(d * r, time) * swell + ripple;
  }

  @override
  double floorRadius(Vector3 d) =>
      voxelGround?.call(d) ??
      sampler.config.radius +
          sampler.elevation(d.x, d.y, d.z) * sampler.config.maxElevation;

  @override
  bool isWater(Vector3 d) {
    if (_raised(d) case final top? when top > _ground(d)) return false;
    if (liquidSurface?.call(d) != null) return true;
    final e = sampler.elevation(d.x, d.y, d.z);
    if (e <= 0) return true;
    final lake = sampler.lakeLevel(d.x, d.y, d.z);
    return lake != null && e * sampler.config.maxElevation < lake;
  }

  @override
  double updraft(Vector3 position) => thermals.lift(position);

  /// Lo que se mueve y también ataja el cuerpo: los troncos caídos y la
  /// leña (`recursos.md` §5.15). Lo pone el campamento.
  Vector3? Function(Vector3 position, double radius)? movablePush;

  @override
  Vector3? obstaclePush(Vector3 position, double radius) {
    final fixed = obstacles.push(position, radius);
    final moving = movablePush?.call(position, radius);
    if (moving == null) return fixed;
    return fixed == null ? moving : fixed + moving;
  }
}
