import 'world_atlas.dart';

/// Parámetros que definen un planeta. Con la misma [seed] y los mismos
/// valores, todos los jugadores generan exactamente el mismo mundo: por eso
/// en multijugador solo hace falta compartir este objeto, no la malla.
class PlanetConfig {
  const PlanetConfig({
    required this.seed,
    this.radius = 12500,
    this.maxElevation = 200,
    this.patchResolution = 32,
    this.maxLevel = 10,
    this.atlas,
  });

  /// Semilla de todo el ruido del planeta.
  final int seed;

  /// Radio del nivel del mar, en unidades del mundo. El viajero mide ~0,2:
  /// el planeta tiene ~390 000 viajeros de circunferencia (el dueño lo
  /// pidió 5 veces más grande el 2026-12-03). Lo bastante
  /// grande para que al volar bajo el horizonte se vea casi recto.
  final double radius;

  /// Altura máxima sobre (y profundidad bajo) el nivel del mar.
  final double maxElevation;

  /// Celdas por arista de cada parche de terreno (todos los niveles usan la
  /// misma: un parche lejano es grande y por eso más tosco).
  final int patchResolution;

  /// Cuántas veces se puede subdividir una cara del cubo. Con 10 y radio
  /// 12 500, el parche más fino mide ~19 unidades y sus celdas ~0,6.
  final int maxLevel;

  /// Continentes y puntos de interés (`worldgen.md` §15). Lo arma
  /// `AtlasBuilder` al cargar (es función de la semilla) y viaja aquí para
  /// que cada isolate que crea un `TerrainSampler(config)` lo tenga. Sin
  /// atlas el terreno sale sin puntos de interés (pero con continentes).
  final WorldAtlas? atlas;

  /// Otra semilla quita el atlas (era de la semilla vieja).
  PlanetConfig copyWith({int? seed}) => PlanetConfig(
    seed: seed ?? this.seed,
    radius: radius,
    maxElevation: maxElevation,
    patchResolution: patchResolution,
    maxLevel: maxLevel,
    atlas: seed == null || seed == this.seed ? atlas : null,
  );

  /// La misma configuración con su atlas.
  PlanetConfig withAtlas(WorldAtlas? atlas) => PlanetConfig(
    seed: seed,
    radius: radius,
    maxElevation: maxElevation,
    patchResolution: patchResolution,
    maxLevel: maxLevel,
    atlas: atlas,
  );
}
