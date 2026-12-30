// Traducido de features/scenery/data/scenery_objects.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>Qué es un objeto de la escenografía.</summary>
public sealed partial class SceneryObjectKind : DartEnum
{
    public static readonly SceneryObjectKind Tree = new("tree", 0);
    public static readonly SceneryObjectKind Bush = new("bush", 1);
    public static readonly SceneryObjectKind Rock = new("rock", 2);

    public static readonly DartList<SceneryObjectKind> Values = DartList<SceneryObjectKind>.Unmodifiable(new SceneryObjectKind[] { Tree, Bush, Rock });

    private SceneryObjectKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un objeto de la escenografía v2, legible para otras features (la tala
/// y la recolección de la fase 3; `scenery_v2.md` §8).
/// </summary>
public partial class SceneryObject
{
    /// <summary>Id estable (`sceneryObjectId`): el mismo en todas las máquinas.</summary>
    public readonly long Id;
    public readonly SceneryObjectKind Kind;
    /// <summary>Especie de la planta (null en las piedras).</summary>
    public readonly PlantKind Species;
    /// <summary>Pie en el suelo y "arriba" del objeto.</summary>
    public readonly Vector3 Base;
    /// <summary>Pie en el suelo y "arriba" del objeto.</summary>
    public readonly Vector3 Up;
    /// <summary>
    /// Alto en el mundo (u) y radio del tronco (u; 0 en piedras y matas sin
    /// tronco).
    /// </summary>
    public readonly double Height;
    /// <summary>
    /// Alto en el mundo (u) y radio del tronco (u; 0 en piedras y matas sin
    /// tronco).
    /// </summary>
    public readonly double TrunkRadius;
    /// <summary>Escala del objeto (1 = la de su variante).</summary>
    public readonly double Scale;
    /// <summary>Mata de bayas.</summary>
    public readonly bool HasBerries;
    /// <summary>
    /// Hasta dónde llega el fuste de un árbol sobre su pie (u; 0 si no es
    /// árbol): lo que mide el tronco caído (`recursos.md` §5.11.2).
    /// </summary>
    public readonly double StemTop;

    public SceneryObject(long id, SceneryObjectKind kind, PlantKind species, Vector3 @base, Vector3 up, double height, double trunkRadius, double scale, bool hasBerries, double stemTop = 0.0)
    {
        this.Id = id;
        this.Kind = kind;
        this.Species = species;
        this.Base = @base;
        this.Up = up;
        this.Height = height;
        this.TrunkRadius = trunkRadius;
        this.Scale = scale;
        this.HasBerries = hasBerries;
        this.StemTop = stemTop;
    }
}
public static partial class SceneryObjectsLib
{
    /// <summary>El fuste de cada prototipo, por semilla (se cuenta una vez).</summary>
    [System.ThreadStatic] static DartMap<long, double> _stemSharesOwn; [System.ThreadStatic] static bool _stemSharesHas;
    public static DartMap<long, double> _stemShares
    {
        get { if (!_stemSharesHas) { _stemSharesOwn = new DartMap<long, double>(); _stemSharesHas = true; } return _stemSharesOwn; }
        set { _stemSharesOwn = value; _stemSharesHas = true; }
    }

    /// <summary>
    /// Nivel de los parches de escenografía (dos más gruesos que los finos
    /// del terreno).
    /// </summary>
    public static long SceneryPatchLevel(PlanetConfig config)
    {
        return config.MaxLevel - 2;
    }

    /// <summary>
    /// Todo lo que hay en el parche [key] (del nivel [sceneryPatchLevel]),
    /// con lo cercano incluido (matas y helechos). Función pura: el mismo
    /// parche da siempre lo mismo.
    /// </summary>
    public static DartList<SceneryObject> SceneryObjects(TerrainSampler sampler, PatchKey key, DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> measures = null, DartList<SceneryKeepout> keepouts = null)
    {
        keepouts ??= new DartList<SceneryKeepout>();
        var p = SceneryPlacementLib.PlaceScenery(sampler, key, near: true, measures: measures, keepouts: keepouts);
        long seed = sampler.Config.Seed;
        return D.Build(new DartList<SceneryObject>(), l1_ =>
        {
            l1_.AddAll(SceneryObjectsLib._decode(p.Plants, p.PlantIds, plant: true, seed: seed));
            l1_.AddAll(SceneryObjectsLib._decode(p.Understory, p.UnderstoryIds, plant: true, seed: seed));
            l1_.AddAll(SceneryObjectsLib._decode(p.Rocks, p.RockIds, plant: false, seed: seed));
        });
    }

    public static IEnumerable<SceneryObject> _decode(float[] r, long[] ids, bool plant, long seed)
    {
        for (long i = 0; i < ids.Length; i++)
        {
            long o = i * SceneryRecordsLib.RecordStride;
            long proto = SceneryRecordsLib.PrototypeOf(r, o);
            PlantKind species = plant ? (PlantKind)(PlantGeneratorLib.PlantKindOf(proto)) : (PlantKind)(null);
            yield return new SceneryObject(id: ids[i], kind: (species is null) ? SceneryObjectKind.Rock : species.IsTree ? SceneryObjectKind.Tree : SceneryObjectKind.Bush, species: species, @base: SceneryRecordsLib.BaseOf(r, o), up: SceneryRecordsLib.UpOf(r, o), height: (double)r[o + 29], trunkRadius: (double)r[o + 30], scale: SceneryRecordsLib.ScaleOf(r, o), hasBerries: (double)r[o + 31] > 0.5, stemTop: ((species is not null) && species.IsTree) ? (double)r[o + 29] * SceneryObjectsLib._stemShares.PutIfAbsent(seed * 4096 + proto, () => PlantGeneratorLib.PlantStemShare(seed, proto)) : 0.0);
        }
    }
}
