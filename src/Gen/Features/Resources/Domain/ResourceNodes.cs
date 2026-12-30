// Traducido de features/resources/domain/resource_nodes.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// Qué es un nodo de recurso (`recursos.md` §2–3). Las piedras de la
/// escenografía (`rock`, §5.12) van al final: el índice viaja en los
/// pedidos y no debe cambiar.
/// </summary>
public sealed partial class NodeKind : DartEnum
{
    public static readonly NodeKind Tree = new("tree", 0);
    public static readonly NodeKind Bush = new("bush", 1);
    public static readonly NodeKind Branch = new("branch", 2);
    public static readonly NodeKind Pebble = new("pebble", 3);
    public static readonly NodeKind Flint = new("flint", 4);
    public static readonly NodeKind TallGrass = new("tallGrass", 5);
    public static readonly NodeKind Rock = new("rock", 6);
    /// <summary>
    /// Planta que brilla de noche (`scenery_v2.md` §21); su especie
    /// (`GlowSpecies`) va en `ResourceNode.species`.
    /// </summary>
    public static readonly NodeKind GlowPlant = new("glowPlant", 7);

    public static readonly DartList<NodeKind> Values = DartList<NodeKind>.Unmodifiable(new NodeKind[] { Tree, Bush, Branch, Pebble, Flint, TallGrass, Rock, GlowPlant });

    private NodeKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un objeto del mundo que se puede talar o recoger. Su [id] es estable:
/// sale de la semilla y de su lugar en la rejilla (el id
/// `(parche, capa, celda)` de `scenery_v2.md` §2), igual en todas las PCs.
/// </summary>
public partial class ResourceNode
{
    /// <summary>
    /// Especie del arbusto de rama seca (`PlantKind.dryBush.index + 1`, la
    /// numeración de `nodeFromScenery`).
    /// </summary>
    public const long DrySpecies = 9;
    public readonly long Id;
    public readonly NodeKind Kind;
    /// <summary>
    /// Especie (pino 0, frondoso 1…; la define la escenografía). En una
    /// piedra, su variante.
    /// </summary>
    public readonly long Species;
    /// <summary>Donde toca el suelo y su "arriba".</summary>
    public readonly Vector3 Base;
    /// <summary>Donde toca el suelo y su "arriba".</summary>
    public readonly Vector3 Up;
    public readonly double Height;
    public readonly double TrunkRadius;
    public readonly double Scale;
    public readonly bool HasBerries;
    /// <summary>
    /// Hasta dónde llega el fuste de un árbol sobre su pie (u; 0: no se
    /// sabe, se usa el alto). Lo que mide el tronco caído (§5.11.2).
    /// </summary>
    public readonly double StemTop;

    public ResourceNode(long id, NodeKind kind, Vector3 @base, Vector3 up, long species = 0, double height = 0.1, double trunkRadius = 0.05, double scale = 1.0, bool hasBerries = false, double stemTop = 0.0)
    {
        this.Id = id;
        this.Kind = kind;
        this.Base = @base;
        this.Up = up;
        this.Species = species;
        this.Height = height;
        this.TrunkRadius = trunkRadius;
        this.Scale = scale;
        this.HasBerries = hasBerries;
        this.StemTop = stemTop;
    }

    public bool IsPine
    {
        get => (Kind == NodeKind.Tree) && (Species == 0);
    }

    /// <summary>Arbusto de rama seca: da más ramas (§5.7).</summary>
    public bool IsDryBush
    {
        get => (Kind == NodeKind.Bush) && (Species == DrySpecies);
    }

    /// <summary>
    /// Altura del golpe sobre el suelo (§5.3): a la cintura del viajero
    /// (`primera_persona.md` §2, 0,2 u) pero nunca más de un quinto del
    /// árbol.
    /// </summary>
    public double HitHeight
    {
        get => CutHeight(Height);
    }

    /// <summary>Altura del corte (y del tocón) de un árbol de [height] u.</summary>
    public static double CutHeight(double height)
    {
        return System.Math.Min(TravelerBody.ChopHeight, height * 0.2);
    }

    /// <summary>Radio para apuntar (§5.1).</summary>
    public double PickRadius
    {
        get => ((double)(Kind switch
        {
            var c1_ when c1_ == NodeKind.Tree => TrunkRadius,
            var c2_ when c2_ == NodeKind.Bush => 0.35 * Scale,
            var c3_ when c3_ == NodeKind.TallGrass => 0.08,
            var c4_ when c4_ == NodeKind.Rock => 0.85 * Scale,
            _ => 0.05,
        }));
    }
}

/// <summary>
/// Los nodos cercanos. La escenografía (fase 2) y esta fase (ramas,
/// guijarros, matas) dan cada una los suyos.
/// </summary>
public interface ResourceNodeSource
{

    /// <summary>
    /// Los nodos cuyo pie está a menos de [radius] de [p] (solo lo ya
    /// cargado; no construye nada nuevo).
    /// </summary>
    IEnumerable<ResourceNode> Near(Vector3 p, double radius);
}

/// <summary>Junta varias fuentes.</summary>
public partial class MergedNodeSource : ResourceNodeSource
{
    public readonly DartList<ResourceNodeSource> Sources;

    public MergedNodeSource(DartList<ResourceNodeSource> sources)
    {
        this.Sources = sources;
    }

    public IEnumerable<ResourceNode> Near(Vector3 p, double radius)
    {
        foreach (var s in Sources)
        {
            foreach (var y_ in s.Near(p, radius)) yield return y_;
        }
    }
}

/// <summary>Cómo está un nodo para dibujarlo (§3).</summary>
public sealed partial class NodeShow : DartEnum
{
    public static readonly NodeShow Present = new("present", 0);
    public static readonly NodeShow Stump = new("stump", 1);
    public static readonly NodeShow Gone = new("gone", 2);
    public static readonly NodeShow Growing = new("growing", 3);

    public static readonly DartList<NodeShow> Values = DartList<NodeShow>.Unmodifiable(new NodeShow[] { Present, Stump, Gone, Growing });

    private NodeShow(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

public partial class NodePresence
{
    public static readonly NodePresence Present = new NodePresence(NodeShow.Present);
    public static readonly NodePresence Stump = new NodePresence(NodeShow.Stump, 0.0);
    public static readonly NodePresence Gone = new NodePresence(NodeShow.Gone, 0.0);
    public readonly NodeShow Show;
    /// <summary>0..1 mientras crece (escala del brote al árbol).</summary>
    public readonly double Growth;

    public NodePresence(NodeShow show, double growth = 1.0)
    {
        this.Show = show;
        this.Growth = growth;
    }
}

/// <summary>
/// Lo que la escenografía lee para no dibujar lo talado o tomado, dibujar
/// el tocón o escalar lo que vuelve a crecer.
/// </summary>
public interface NodeStateView
{

    NodePresence PresenceOf(long id, double worldTime);

    /// <summary>
    /// Sube con cada cambio: quien dibuja rearma solo entonces (y cada tanto
    /// para lo que crece).
    /// </summary>
    long Revision { get; }
}

/// <summary>
/// Ids de nodos: cara (3 bits), nivel (5), x e y del parche (20 + 20),
/// celda (10) y capa (4). Caben en un int de 64 bits.
/// </summary>
public static partial class NodeIds
{

    public static long Pack(long face, long level, long x, long y, long cell, long layer)
    {
        return (D.Shl(((D.Shl(((D.Shl(((D.Shl(((D.Shl((face & 7), 5)) | (level & 31)), 20)) | (x & 0xFFFFF)), 20)) | (y & 0xFFFFF)), 10)) | (cell & 0x3FF)), 4)) | (layer & 15);
    }

    public static long LayerOf(long id)
    {
        return id & 15;
    }

    public static long CellOf(long id)
    {
        return (D.Shr(id, 4)) & 0x3FF;
    }
}
