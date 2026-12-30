// Traducido de features/planet/domain/planet_config.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>
/// Parámetros que definen un planeta. Con la misma [seed] y los mismos
/// valores, todos los jugadores generan exactamente el mismo mundo: por eso
/// en multijugador solo hace falta compartir este objeto, no la malla.
/// </summary>
public partial class PlanetConfig
{
    /// <summary>Semilla de todo el ruido del planeta.</summary>
    public readonly long Seed;
    /// <summary>
    /// Radio del nivel del mar, en unidades del mundo. El viajero mide ~0,2:
    /// el planeta tiene ~390 000 viajeros de circunferencia (el dueño lo
    /// pidió 5 veces más grande el 2026-12-03). Lo bastante
    /// grande para que al volar bajo el horizonte se vea casi recto.
    /// </summary>
    public readonly double Radius;
    /// <summary>Altura máxima sobre (y profundidad bajo) el nivel del mar.</summary>
    public readonly double MaxElevation;
    /// <summary>
    /// Celdas por arista de cada parche de terreno (todos los niveles usan la
    /// misma: un parche lejano es grande y por eso más tosco).
    /// </summary>
    public readonly long PatchResolution;
    /// <summary>
    /// Cuántas veces se puede subdividir una cara del cubo. Con 10 y radio
    /// 12 500, el parche más fino mide ~19 unidades y sus celdas ~0,6.
    /// </summary>
    public readonly long MaxLevel;
    /// <summary>
    /// Continentes y puntos de interés (`worldgen.md` §15). Lo arma
    /// `AtlasBuilder` al cargar (es función de la semilla) y viaja aquí para
    /// que cada isolate que crea un `TerrainSampler(config)` lo tenga. Sin
    /// atlas el terreno sale sin puntos de interés (pero con continentes).
    /// </summary>
    public readonly WorldAtlas Atlas;

    public PlanetConfig(long seed, double radius = 12500.0, double maxElevation = 200.0, long patchResolution = 32, long maxLevel = 10, WorldAtlas atlas = null)
    {
        this.Seed = seed;
        this.Radius = radius;
        this.MaxElevation = maxElevation;
        this.PatchResolution = patchResolution;
        this.MaxLevel = maxLevel;
        this.Atlas = atlas;
    }

    /// <summary>Otra semilla quita el atlas (era de la semilla vieja).</summary>
    public PlanetConfig CopyWith(long? seed = default)
    {
        return new PlanetConfig(seed: seed ?? this.Seed, radius: Radius, maxElevation: MaxElevation, patchResolution: PatchResolution, maxLevel: MaxLevel, atlas: ((seed is null) || (seed.Value == this.Seed)) ? (WorldAtlas)(Atlas) : (WorldAtlas)(null));
    }

    /// <summary>La misma configuración con su atlas.</summary>
    public PlanetConfig WithAtlas(WorldAtlas atlas)
    {
        return new PlanetConfig(seed: Seed, radius: Radius, maxElevation: MaxElevation, patchResolution: PatchResolution, maxLevel: MaxLevel, atlas: atlas);
    }
}
