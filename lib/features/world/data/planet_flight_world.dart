import 'dart:math' as math;
import 'dart:typed_data';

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

  /// Lo que solo chocan las criaturas (`criaturas.md` §4.7.5): pisos altos
  /// y techos de la obra (el jinete los pisa). Lo pone la obra.
  final SceneryObstacles creatureObstacles = SceneryObstacles();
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

  /// Como [voxelGround] pero para quien tiene los pies a `feet` (los
  /// animales, `fauna_por_planeta.md` §8.1): mira su propia sección, no
  /// la del viajero. NaN: ahí no hay malla todavía.
  double? Function(Vector3 unitDirection, double feet)? voxelGroundFor;

  /// Si el viajero va por una cueva o un túnel debajo del lecho en esa
  /// dirección (`water.md` §22): el agua de arriba no es suya. Sin esto,
  /// al pasar bajo un lago el juego lo creía nadando y lo subía de golpe a
  /// la superficie. Lo pone el controlador del picado.
  bool Function(Vector3 unitDirection)? underBed;

  /// Las paredes de lo picado (`picar.md` §6): cuánto mover una esfera
  /// para sacarla de la roca de un túnel, o null. Lo pone el controlador
  /// del picado. Sin esto un túnel no tenía paredes: el viajero subía
  /// por la curva del piso hasta salir del túnel.
  Vector3? Function(Vector3 position, double radius)? voxelPush;

  /// Agua de celdas (`water.md` §12.5): el radio de su superficie en esa
  /// dirección si es honda para nadar, o null. Lo pone el controlador del
  /// agua líquida.
  double? Function(Vector3 unitDirection)? liquidSurface;

  /// Cuerpos grandes que la cámara no atraviesa (`colosales.md` §9.1):
  /// cada uno dice si un punto queda adentro. Los pone el controlador de
  /// colosales mientras el titán está cerca (vayas encima o no).
  final Map<Object, bool Function(Vector3 p)> cameraSolids = {};

  /// Si [p] queda dentro de alguno de [cameraSolids].
  bool cameraSolid(Vector3 p) {
    for (final f in cameraSolids.values) {
      if (f(p)) return true;
    }
    return false;
  }

  /// Los lomos de los titanes cercanos (`colosales.md` §12.6.4), estén
  /// o no el viajero encima: solo para [raised] (las criaturas). [deck]
  /// sigue siendo el del viajero.
  final Map<Object, double? Function(Vector3 unitDirection)> decks = {};

  /// Lo que se pisa encima del terreno en [d] (el lomo de un titán, el
  /// pedestal de un santuario), o null: para las criaturas, que caminan
  /// sobre el piso de verdad (`criaturas.md` §7.1.1). Antes el lomo solo
  /// estaba mientras el viajero iba encima: sin él la criatura caía al
  /// terreno de abajo, dentro del titán.
  double? raised(Vector3 d) {
    var top = _raised(d);
    for (final f in decks.values) {
      final h = f(d);
      if (h != null && (top == null || h > top)) top = h;
    }
    return top;
  }

  /// Si en [d] hay una balsa (`balsa_y_viento.md` §6): ahí manda su
  /// cubierta aunque una cresta la pase. Lo pone el controlador.
  bool Function(Vector3 unitDirection)? dryDeck;

  /// El agua (o el suelo) sin nada encima al tiempo [t], sin las ondas de
  /// las estelas: donde flota una balsa.
  double waterRadius(Vector3 d, double t) {
    final g = _natural(d, t: t);
    final w = liquidSurface?.call(d);
    return w != null && w > g ? w : g;
  }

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
    if (top != null) {
      if (dryDeck?.call(d) ?? false) return top;
      return math.max(top, _ground(d));
    }
    return _ground(d);
  }

  double _ground(Vector3 d) {
    final g = _natural(d);
    final w = liquidSurface?.call(d);
    return w != null && w > g ? w : g;
  }

  // La altura natural de los últimos puntos preguntados, cada uno en su
  // casilla numerada (`rendimiento.md` §10.8): el mismo punto se pregunta
  // varias veces por cuadro (suelo, ¿es agua?, fondo) y siempre da lo mismo.
  static const _slots = 1 << 11;
  final Float64List _slotAt = Float64List(_slots * 4)
    ..fillRange(0, _slots * 4, double.nan);

  double _elevation(Vector3 d) {
    final x = d.x, y = d.y, z = d.z;
    final h = ((x * 0x1fffffff).toInt() * 73856093) ^
        ((y * 0x1fffffff).toInt() * 19349663) ^
        ((z * 0x1fffffff).toInt() * 83492791);
    final o = ((h ^ (h >> 15)) & (_slots - 1)) * 4;
    final t = _slotAt;
    if (t[o] == x && t[o + 1] == y && t[o + 2] == z) return t[o + 3];
    final e = sampler.elevation(x, y, z);
    t[o] = x;
    t[o + 1] = y;
    t[o + 2] = z;
    return t[o + 3] = e;
  }

  double _natural(Vector3 d, {double? t}) {
    final v = voxelGround?.call(d);
    final e = _elevation(d);
    final r = sampler.config.radius;
    // El fondo: lo picado o puesto, o el terreno natural.
    final floor = v ?? r + e * sampler.config.maxElevation;
    // Lago de montaña (`worldgen.md` §13.3): el agua está a su nivel sobre
    // cualquier fondo más bajo, también uno picado. Antes lo picado iba
    // primero: cerca de un túnel o de un hoyo junto a la orilla el agua
    // desaparecía y lo que nadaba se caía al fondo y volvía a subir.
    final lake = sampler.lakeLevel(d.x, d.y, d.z);
    if (lake != null && floor < r + lake) {
      return underBed?.call(d) ?? false ? floor : r + lake;
    }
    if (e > 0 || floor > r) return floor;
    // Lo que toca el agua la hace ondular (`water.md` §11): lo que flota
    // se mece al pasar el anillo.
    final ripple = t != null || waves.ripples.active.isEmpty
        ? 0.0
        : waves.ripples.height(d * r, time);
    final swell = sampler.swell(d.x, d.y, d.z);
    if (swell <= 0) return r + ripple;
    // Sobre lo bajo se apaga con la hondura (`water.md` §17).
    final depth = -e * sampler.config.maxElevation;
    final h = waves.surface(d * r, t ?? time,
        calm: swell * SeaWaves.shore(depth), open: SeaWaves.openAt(depth));
    return r + math.min(h, SeaWaves.shoreCap(depth)) + ripple;
  }

  @override
  double floorRadius(Vector3 d) =>
      voxelGround?.call(d) ??
      sampler.config.radius +
          _elevation(d) * sampler.config.maxElevation;

  /// El suelo para quien tiene los pies a [feet] ([voxelGroundFor]);
  /// NaN si su sección aún no tiene malla.
  double floorRadiusFor(Vector3 d, double feet) =>
      voxelGroundFor?.call(d, feet) ??
      sampler.config.radius +
          _elevation(d) * sampler.config.maxElevation;

  @override
  bool isWater(Vector3 d) {
    if (_raised(d) case final top?
        when top > _ground(d) || (dryDeck?.call(d) ?? false)) {
      return false;
    }
    if (liquidSurface?.call(d) != null) return true;
    final e = _elevation(d);
    final r = sampler.config.radius;
    final v = voxelGround?.call(d);
    final floor = v ?? r + e * sampler.config.maxElevation;
    // Lo mismo que [_natural]: agua donde su nivel queda sobre el fondo.
    final lake = sampler.lakeLevel(d.x, d.y, d.z);
    if (lake != null && floor < r + lake) {
      return !(underBed?.call(d) ?? false);
    }
    return e <= 0 && floor <= r;
  }

  @override
  double updraft(Vector3 position) => thermals.lift(position);

  /// Lo que se mueve y también ataja el cuerpo: los troncos caídos y la
  /// leña (`recursos.md` §5.15). Lo pone el campamento.
  Vector3? Function(Vector3 position, double radius)? movablePush;

  @override
  Vector3? obstaclePush(Vector3 position, double radius) {
    Vector3? total = obstacles.push(position, radius);
    for (final extra in [
      voxelPush?.call(position, radius),
      movablePush?.call(position, radius),
    ]) {
      if (extra == null) continue;
      total = total == null ? extra : total + extra;
    }
    return total;
  }
}
