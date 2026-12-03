import 'terrain_spline.dart';

/// Las curvas que "diseñan" el planeta: aquí se decide cuánto mar hay, qué
/// tan altas son las cordilleras y dónde quedan las llanuras. Se pueden
/// ajustar sin tocar el algoritmo (`worldgen.md` §2).
///
/// Todo está en **unidades del mundo** sobre el nivel del mar (el viajero
/// mide ~0,2): las cordilleras llegan a ~120, unas 600 veces el viajero,
/// para que se sienta la inmensidad.
abstract final class WorldShape {
  static const _c = ClimateAxis.continentalness;
  static const _e = ClimateAxis.erosion;
  static const _pv = ClimateAxis.peaksValleys;

  /// Tierra adentro: la erosión decide entre cordillera, sierra, colinas,
  /// llano y meseta; en lo poco erosionado, picos y valles marcan las
  /// crestas. [lift] achica todo cerca de la costa.
  static TerrainSpline _inland(double lift) => CubicSpline(_e, [
    // Cordilleras gigantes: valles hondos, crestas que pasan las nubes.
    SplinePoint(
      -0.75,
      CubicSpline(_pv, [
        SplinePoint.v(-1, 10 * lift),
        SplinePoint.v(-0.2, 45 * lift, 60 * lift),
        SplinePoint.v(0.45, 95 * lift, 45 * lift),
        SplinePoint.v(1, 120 * lift),
      ]),
    ),
    // Sierras.
    SplinePoint(
      -0.35,
      CubicSpline(_pv, [
        SplinePoint.v(-1, 6 * lift),
        SplinePoint.v(0, 24 * lift, 25 * lift),
        SplinePoint.v(1, 55 * lift),
      ]),
    ),
    // Colinas.
    SplinePoint(
      0,
      CubicSpline(_pv, [SplinePoint.v(-1, 2), SplinePoint.v(1, 14 * lift)]),
    ),
    // Llanuras amplias.
    SplinePoint(
      0.3,
      CubicSpline(_pv, [SplinePoint.v(-1, 1.1), SplinePoint.v(1, 3)]),
    ),
    // Mesetas: escalón alto y plano, con paredes.
    SplinePoint(
      0.5,
      CubicSpline(_pv, [SplinePoint.v(-1, 1.4), SplinePoint.v(1, 25 * lift)]),
    ),
    SplinePoint.v(0.62, 25 * lift),
    // Tierras muy gastadas: casi al ras del agua (pantanos).
    SplinePoint.v(0.8, 0.56),
  ]);

  /// Costa: poco erosionado da acantilados; mucho, playas tendidas.
  static final TerrainSpline _coast = CubicSpline(_e, [
    SplinePoint.v(-0.6, 12),
    SplinePoint.v(-0.2, 1.4),
    SplinePoint.v(0.3, 0.34),
  ]);

  /// Altura base según continentalidad → erosión → picos y valles.
  static final TerrainSpline offset = CubicSpline(_c, [
    SplinePoint.v(-1, -25),
    SplinePoint.v(-0.55, -15, 25),
    SplinePoint.v(-0.3, -6, 25),
    // Plataforma: agua baja y clara antes de la costa.
    SplinePoint.v(-0.17, -1.4, 7),
    SplinePoint.v(-0.1, -0.34, 4.2),
    SplinePoint(-0.05, _coast),
    SplinePoint(0.12, _inland(0.6)),
    SplinePoint(0.35, _inland(1)),
    SplinePoint(1, _inland(1)),
  ]);

  /// Cuánto relieve abrupto extra (riscos en las crestas) se permite.
  static final TerrainSpline jaggedness = CubicSpline(_c, [
    SplinePoint.v(0, 0),
    SplinePoint(
      0.25,
      CubicSpline(_e, [
        SplinePoint(
          -0.8,
          CubicSpline(_pv, [SplinePoint.v(0.2, 0), SplinePoint.v(0.9, 25)]),
        ),
        SplinePoint.v(-0.3, 0),
      ]),
    ),
  ]);
}
