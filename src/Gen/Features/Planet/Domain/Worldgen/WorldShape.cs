// Traducido de features/planet/domain/worldgen/world_shape.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain.Worldgen;


/// <summary>
/// Las curvas que "diseñan" el planeta: aquí se decide cuánto mar hay, qué
/// tan altas son las cordilleras y dónde quedan las llanuras. Se pueden
/// ajustar sin tocar el algoritmo (`worldgen.md` §2).
///
/// Todo está en **unidades del mundo** sobre el nivel del mar (el viajero
/// mide ~0,2): las cordilleras llegan a ~120, unas 600 veces el viajero,
/// para que se sienta la inmensidad.
/// </summary>
public static partial class WorldShape
{
    public const long _c = 0;
    public const long _e = 1;
    public const long _pv = 2;
    /// <summary>Costa: poco erosionado da acantilados; mucho, playas tendidas.</summary>
    public static readonly TerrainSpline _coast = new CubicSpline(_e, DartList<SplinePoint>.Of(new SplinePoint[]
    {
        new SplinePoint(default(SplinePoint.CtorV), -0.6, 12.0),
        new SplinePoint(default(SplinePoint.CtorV), -0.2, 1.4),
        new SplinePoint(default(SplinePoint.CtorV), 0.3, 0.34),
    }));
    /// <summary>Altura base según continentalidad → erosión → picos y valles.</summary>
    public static readonly TerrainSpline Offset = new CubicSpline(_c, DartList<SplinePoint>.Of(new SplinePoint[]
    {
        new SplinePoint(default(SplinePoint.CtorV), -1.0, -25.0),
        new SplinePoint(default(SplinePoint.CtorV), -0.55, -15.0, 25.0),
        new SplinePoint(default(SplinePoint.CtorV), -0.3, -6.0, 25.0),
        new SplinePoint(default(SplinePoint.CtorV), -0.17, -1.4, 7.0),
        new SplinePoint(default(SplinePoint.CtorV), -0.1, -0.34, 4.2),
        new SplinePoint(-0.05, _coast),
        new SplinePoint(0.12, _inland(0.6)),
        new SplinePoint(0.35, _inland(1.0)),
        new SplinePoint(1.0, _inland(1.0)),
    }));
    /// <summary>Cuánto relieve abrupto extra (riscos en las crestas) se permite.</summary>
    public static readonly TerrainSpline Jaggedness = new CubicSpline(_c, DartList<SplinePoint>.Of(new SplinePoint[]
    {
        new SplinePoint(default(SplinePoint.CtorV), 0.0, 0.0),
        new SplinePoint(0.25, new CubicSpline(_e, DartList<SplinePoint>.Of(new SplinePoint[]
        {
            new SplinePoint(-0.8, new CubicSpline(_pv, DartList<SplinePoint>.Of(new SplinePoint[]
            {
                new SplinePoint(default(SplinePoint.CtorV), 0.2, 0.0),
                new SplinePoint(default(SplinePoint.CtorV), 0.9, 25.0),
            }))),
            new SplinePoint(default(SplinePoint.CtorV), -0.3, 0.0),
        }))),
    }));

    /// <summary>
    /// Tierra adentro: la erosión decide entre cordillera, sierra, colinas,
    /// llano y meseta; en lo poco erosionado, picos y valles marcan las
    /// crestas. [lift] achica todo cerca de la costa.
    /// </summary>
    public static TerrainSpline _inland(double lift)
    {
        return new CubicSpline(_e, DartList<SplinePoint>.Of(new SplinePoint[]
        {
            new SplinePoint(-0.75, new CubicSpline(_pv, DartList<SplinePoint>.Of(new SplinePoint[]
            {
                new SplinePoint(default(SplinePoint.CtorV), -1.0, 10L * lift),
                new SplinePoint(default(SplinePoint.CtorV), -0.2, 45L * lift, 60L * lift),
                new SplinePoint(default(SplinePoint.CtorV), 0.45, 95L * lift, 45L * lift),
                new SplinePoint(default(SplinePoint.CtorV), 1.0, 120L * lift),
            }))),
            new SplinePoint(-0.35, new CubicSpline(_pv, DartList<SplinePoint>.Of(new SplinePoint[]
            {
                new SplinePoint(default(SplinePoint.CtorV), -1.0, 6L * lift),
                new SplinePoint(default(SplinePoint.CtorV), 0.0, 24L * lift, 25L * lift),
                new SplinePoint(default(SplinePoint.CtorV), 1.0, 55L * lift),
            }))),
            new SplinePoint(0.0, new CubicSpline(_pv, DartList<SplinePoint>.Of(new SplinePoint[]
            {
                new SplinePoint(default(SplinePoint.CtorV), -1.0, 2.0),
                new SplinePoint(default(SplinePoint.CtorV), 1.0, 14L * lift),
            }))),
            new SplinePoint(0.3, new CubicSpline(_pv, DartList<SplinePoint>.Of(new SplinePoint[]
            {
                new SplinePoint(default(SplinePoint.CtorV), -1.0, 1.1),
                new SplinePoint(default(SplinePoint.CtorV), 1.0, 3.0),
            }))),
            new SplinePoint(0.5, new CubicSpline(_pv, DartList<SplinePoint>.Of(new SplinePoint[]
            {
                new SplinePoint(default(SplinePoint.CtorV), -1.0, 1.4),
                new SplinePoint(default(SplinePoint.CtorV), 1.0, 25L * lift),
            }))),
            new SplinePoint(default(SplinePoint.CtorV), 0.62, 25L * lift),
            new SplinePoint(default(SplinePoint.CtorV), 0.8, 0.56),
        }));
    }
}
