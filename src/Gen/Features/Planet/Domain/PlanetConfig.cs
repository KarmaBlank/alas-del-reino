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

    /// <summary>
    /// Con qué terreno nació el mundo (`worldgen.md` §22.5): 1, el de antes de la 0.26.0;
    /// 2, con montañas grandes, surcos y hoyas; 3, la primera montaña cerca y el inicio frente
    /// a una cueva (§22.7); 4, las columnas de roca terminan quebradas (§23);
    /// 5, cordilleras por todo el mundo (§24). Nunca cambia: movería el suelo bajo las obras.
    /// </summary>
    public readonly long Terrain;
    /// <summary>El de los mundos nuevos.</summary>
    public const long LatestTerrain = 5;

    /// <summary>Las montañas grandes (§22.2); null si todavía no se eligieron o no lleva.</summary>
    public readonly Massif[] Massifs;

    /// <summary>Dónde se empieza y hacia dónde se mira (§22.7); null: el de antes.</summary>
    public readonly (Vector3 At, Vector3 Look)? Start;

    public PlanetConfig(long seed, double radius = 12500.0, double? maxElevation = null, long patchResolution = 32, long maxLevel = 10, WorldAtlas atlas = null, long terrain = 1, Massif[] massifs = null, (Vector3 At, Vector3 Look)? start = null)
    {
        this.Terrain = terrain;
        this.Massifs = massifs;
        this.Start = start;
        this.Seed = seed;
        this.Radius = radius;
        this.MaxElevation = maxElevation ?? (terrain >= 5 ? Massif.RangeTop : terrain >= 2 ? Massif.Top : 200.0);
        this.PatchResolution = patchResolution;
        this.MaxLevel = maxLevel;
        this.Atlas = atlas;
    }

    /// <summary>Otra semilla quita el atlas y las montañas (eran de la semilla vieja).</summary>
    public PlanetConfig CopyWith(long? seed = default)
    {
        bool same = (seed is null) || (seed.Value == this.Seed);
        return new PlanetConfig(seed: seed ?? this.Seed, radius: Radius, maxElevation: MaxElevation, patchResolution: PatchResolution, maxLevel: MaxLevel, atlas: same ? Atlas : null, terrain: Terrain, massifs: same ? Massifs : null, start: same ? Start : null);
    }

    /// <summary>La misma configuración con su atlas.</summary>
    public PlanetConfig WithAtlas(WorldAtlas atlas)
    {
        return new PlanetConfig(seed: Seed, radius: Radius, maxElevation: MaxElevation, patchResolution: PatchResolution, maxLevel: MaxLevel, atlas: atlas, terrain: Terrain, massifs: Massifs, start: Start);
    }

    /// <summary>La misma configuración con sus montañas grandes.</summary>
    public PlanetConfig WithMassifs(Massif[] massifs)
    {
        return new PlanetConfig(seed: Seed, radius: Radius, maxElevation: MaxElevation, patchResolution: PatchResolution, maxLevel: MaxLevel, atlas: Atlas, terrain: Terrain, massifs: massifs, start: Start);
    }

    /// <summary>La misma configuración con su inicio.</summary>
    public PlanetConfig WithStart((Vector3 At, Vector3 Look)? start)
    {
        return new PlanetConfig(seed: Seed, radius: Radius, maxElevation: MaxElevation, patchResolution: PatchResolution, maxLevel: MaxLevel, atlas: Atlas, terrain: Terrain, massifs: Massifs, start: start);
    }
}
