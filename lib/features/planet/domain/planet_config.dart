/// Parámetros que definen un planeta. Con la misma [seed] y los mismos
/// valores, todos los jugadores generan exactamente el mismo mundo: por eso
/// en multijugador solo hace falta compartir este objeto, no la malla.
class PlanetConfig {
  const PlanetConfig({
    required this.seed,
    this.radius = 2500,
    this.maxElevation = 28,
    this.patchResolution = 32,
    this.maxLevel = 8,
  });

  /// Semilla de todo el ruido del planeta.
  final int seed;

  /// Radio del nivel del mar, en unidades del mundo. El viajero mide ~0,2:
  /// el planeta tiene ~78 000 viajeros de circunferencia. Lo bastante
  /// grande para que al volar bajo el horizonte se vea casi recto.
  final double radius;

  /// Cuántas veces más grande es este planeta que el de referencia (radio
  /// 500). El ruido del terreno se escala con esto para que lomas, colinas
  /// y lagos midan lo mismo en el mundo sin importar el tamaño del planeta.
  double get scale => radius / 500;

  /// Altura máxima sobre (y profundidad bajo) el nivel del mar.
  final double maxElevation;

  /// Celdas por arista de cada parche de terreno (todos los niveles usan la
  /// misma: un parche lejano es grande y por eso más tosco).
  final int patchResolution;

  /// Cuántas veces se puede subdividir una cara del cubo. Con 8 y radio
  /// 2500, el parche más fino mide ~15 unidades y sus celdas ~0,5.
  final int maxLevel;

  PlanetConfig copyWith({int? seed}) => PlanetConfig(
    seed: seed ?? this.seed,
    radius: radius,
    maxElevation: maxElevation,
    patchResolution: patchResolution,
    maxLevel: maxLevel,
  );
}
