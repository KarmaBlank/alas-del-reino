import 'terrain_spline.dart';

/// Las curvas que "diseñan" el planeta: aquí se decide cuánto mar hay, qué
/// tan altas son las cordilleras y dónde quedan las llanuras. Se pueden
/// ajustar sin tocar el algoritmo (`worldgen.md` §2).
///
/// Las alturas son normalizadas: 1 = `PlanetConfig.maxElevation` sobre el
/// mar, −1 lo mismo bajo el mar.
abstract final class WorldShape {
  static const _c = ClimateAxis.continentalness;
  static const _e = ClimateAxis.erosion;
  static const _pv = ClimateAxis.peaksValleys;

  /// Tierra adentro: la erosión decide entre montaña, colinas, llano y
  /// meseta; en lo poco erosionado, picos y valles marcan las cordilleras.
  static TerrainSpline _inland({required double lift}) => CubicSpline(_e, [
    // Cordilleras: valles hondos, crestas altas.
    SplinePoint(
      -0.75,
      CubicSpline(_pv, [
        SplinePoint.v(-1, 0.16 * lift),
        SplinePoint.v(-0.2, 0.42 * lift, 0.5),
        SplinePoint.v(0.45, 0.78 * lift, 0.4),
        SplinePoint.v(1, 0.95 * lift),
      ]),
    ),
    // Sierras bajas.
    SplinePoint(
      -0.35,
      CubicSpline(_pv, [
        SplinePoint.v(-1, 0.1 * lift),
        SplinePoint.v(0, 0.24 * lift, 0.25),
        SplinePoint.v(1, 0.48 * lift),
      ]),
    ),
    // Colinas.
    SplinePoint(
      0,
      CubicSpline(_pv, [
        SplinePoint.v(-1, 0.06),
        SplinePoint.v(1, 0.22 * lift),
      ]),
    ),
    // Llanuras amplias.
    SplinePoint(
      0.3,
      CubicSpline(_pv, [SplinePoint.v(-1, 0.04), SplinePoint.v(1, 0.1)]),
    ),
    // Mesetas: escalón alto y plano.
    SplinePoint(
      0.5,
      CubicSpline(_pv, [SplinePoint.v(-1, 0.05), SplinePoint.v(1, 0.3)]),
    ),
    SplinePoint.v(0.62, 0.3),
    // Tierras muy gastadas: bajas, casi al ras del agua (pantanos).
    SplinePoint.v(0.8, 0.02),
  ]);

  /// Costa: poco erosionado da acantilados; mucho, playas tendidas.
  static final TerrainSpline _coast = CubicSpline(_e, [
    SplinePoint.v(-0.6, 0.16),
    SplinePoint.v(-0.2, 0.05),
    SplinePoint.v(0.3, 0.012),
  ]);

  /// Altura base según continentalidad → erosión → picos y valles.
  static final TerrainSpline offset = CubicSpline(_c, [
    SplinePoint.v(-1, -0.9),
    SplinePoint.v(-0.55, -0.55, 0.9),
    SplinePoint.v(-0.3, -0.22, 0.9),
    // Plataforma: agua baja y clara antes de la costa.
    SplinePoint.v(-0.17, -0.05, 0.25),
    SplinePoint.v(-0.1, -0.012, 0.15),
    SplinePoint(-0.05, _coast),
    SplinePoint(0.12, _inland(lift: 0.75)),
    SplinePoint(0.35, _inland(lift: 1)),
    SplinePoint(1, _inland(lift: 1)),
  ]);

  /// Cuánto relieve abrupto extra (riscos en las crestas) se permite.
  static final TerrainSpline jaggedness = CubicSpline(_c, [
    SplinePoint.v(0, 0),
    SplinePoint(
      0.25,
      CubicSpline(_e, [
        SplinePoint(
          -0.8,
          CubicSpline(_pv, [SplinePoint.v(0.2, 0), SplinePoint.v(0.9, 0.16)]),
        ),
        SplinePoint.v(-0.3, 0),
      ]),
    ),
  ]);
}
