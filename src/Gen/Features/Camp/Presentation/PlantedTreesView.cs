// Traducido de features/camp/presentation/planted_trees_view.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// Los árboles plantados (`recursos.md` §5.16) en el mundo: el brote
/// (una malla chica, la dibuja `CampView`) y el arbolito y el árbol con
/// **la misma malla y el mismo registro** que los de la escenografía
/// (mismo vaivén del viento, misma tala). El adulto es además un nodo de
/// árbol ([near]) y choca como los del mundo.
/// </summary>
public partial class PlantedTreesView : ResourceNodeSource
{
    /// <summary>Hasta dónde se dibujan (u).</summary>
    public const double ShowRange = 150.0;
    public readonly long WorldSeed;
    /// <summary>El estado del mundo (cambia al entrar a otro mundo en coop).</summary>
    public readonly System.Func<WorldChanges> _world;
    public readonly Node Root = new Node(name: "plantados");
    /// <summary>El registro del adulto de cada plantado (se arma una vez).</summary>
    public readonly DartMap<long, Adult> _adults = new DartMap<long, Adult>();
    /// <summary>Lo que se dibuja de cada uno.</summary>
    public readonly DartMap<long, PlantedTreesViewShown> _shown = new DartMap<long, PlantedTreesViewShown>();
    /// <summary>Las formas sólidas ya puestas.</summary>
    public readonly DartSet<long> _solid = new DartSet<long>();
    public double _age = 0.0;
    /// <summary>
    /// Sube cuando un plantado llega a adulto (o deja de haber): quien
    /// guarda los nodos cercanos los vuelve a pedir.
    /// </summary>
    public long Revision = 0;
    public long _adultCount = 0;

    public PlantedTreesView(long worldSeed, System.Func<WorldChanges> _world)
    {
        this.WorldSeed = worldSeed;
        this._world = _world;
        SceneryRenderer.PlantedRecords = _recordOf;
    }

    public WorldChanges World
    {
        get => _world();
    }

    public void Dispose()
    {
        if (D.Identical(SceneryRenderer.PlantedRecords, _recordOf))
        {
            SceneryRenderer.PlantedRecords = null;
        }
        var r = SceneryRenderer.Current;
        foreach (long id in _solid)
        {
            if (r is { } t1_) t1_.Obstacles.Remove(_solidKey(id));
        }
        _solid.Clear();
        foreach (var s in _shown.Values)
        {
            s.Piece.Dispose(Root);
        }
        _shown.Clear();
    }

    public float[] _recordOf(long id)
    {
        return PlantedIds.IsPlanted(id) ? (float[])((_adultOf(id) is { } t2_ ? t2_.Record : default(float[]))) : (float[])(null);
    }

    public Adult _adultOf(long id)
    {
        var have = _adults[id];
        if (have is not null)
        {
            return have;
        }
        var t = World.Planted[id];
        var r = SceneryRenderer.Current;
        if ((t is null) || (r is null))
        {
            return null;
        }
        var kind = PlantKind.Values[D.Clamp(t.Kind, 0L, PlantKind.Willow.Index)];
        long seed = (id ^ (WorldSeed * 7919)) & 0x3fffffff;
        (float[] Record, float[] Solids) made = SceneryPlacementLib.PlantedTreeRecord(r.Measures, kind, t.Position, t.Up, t.Yaw, seed);
        float[] rec = made.Record;
        long proto = SceneryRecordsLib.PrototypeOf(rec, 0L);
        double height = (double)rec[29];
        var a = new Adult(rec, made.Solids, new ResourceNode(id: id, kind: NodeKind.Tree, species: TreeSeeds.NodeSpeciesOf(t.Kind), @base: t.Position, up: t.Up, height: height, trunkRadius: (double)rec[30], stemTop: height * PlantGeneratorLib.PlantStemShare(WorldSeed, proto)), proto);
        return _adults[id] = a;
    }

    /// <summary>Los adultos cerca de [p] como nodos de árbol (la tala, §5.3).</summary>
    public IEnumerable<ResourceNode> Near(Vector3 p, double radius)
    {
        double r2 = radius * radius;
        foreach (var t in World.Planted.Values)
        {
            if (t.Position.DistanceToSquared(p) > r2)
            {
                continue;
            }
            if (!t.IsAdult(_age))
            {
                continue;
            }
            var a = _adultOf(t.Id);
            if (a is not null)
            {
                yield return a.Node;
            }
        }
    }

    /// <summary>
    /// Un cuadro: [age] es el reloj del mundo, [at] donde está el jugador.
    /// Devuelve los brotes a dibujar (id → matriz con su tamaño).
    /// </summary>
    public DartMap<long, Matrix4> Update(double age, Vector3 at)
    {
        _age = age;
        long adults = 0;
        foreach (var t in World.Planted.Values)
        {
            if (t.IsAdult(age))
            {
                adults++;
            }
        }
        if (adults != _adultCount)
        {
            _adultCount = adults;
            Revision++;
        }
        var r = SceneryRenderer.Current;
        var sprouts = new DartMap<long, Matrix4>();
        var seen = new DartSet<long>();
        const double r2 = 22500.0;
        foreach (var t in World.Planted.Values)
        {
            if (t.Position.DistanceToSquared(at) > r2)
            {
                continue;
            }
            (double Sprout, double Tree) look = t.Look(age);
            if (look.Sprout > 0.001)
            {
                var (x, u, z) = SceneryRecordsLib.FrameAround(t.Up, t.Yaw);
                double k2 = look.Sprout * ResourceMeshes.SproutScale;
                sprouts[t.Id] = Matrix4.Columns(Vector4.Create(x.X * k2, x.Y * k2, x.Z * k2, 0.0), Vector4.Create(u.X * k2, u.Y * k2, u.Z * k2, 0.0), Vector4.Create(z.X * k2, z.Y * k2, z.Z * k2, 0.0), Vector4.Create(t.Position.X, t.Position.Y, t.Position.Z, 1.0));
            }
            if (r is null)
            {
                continue;
            }
            // Talado: el tocón y el rebrote, como los del mundo (§5.6).
            var p = World.PresenceOf(t.Id, age);
            double k = look.Tree;
            if ((p.Show == NodeShow.Stump) || (p.Show == NodeShow.Gone))
            {
                k = 0.0;
            }
            if (p.Show == NodeShow.Growing)
            {
                k *= p.Growth;
            }
            // Mientras tiene muesca o cae, lo dibuja la tala.
            if (r.Cuts.Hides(t.Id))
            {
                k = 0.0;
            }
            Adult adult = (k > 0L) ? (Adult)(_adultOf(t.Id)) : (Adult)(null);
            if (adult is null)
            {
                continue;
            }
            seen.Add(t.Id);
            var mesh = r.Cuts.MeshOf(adult.Proto);
            if (mesh is null)
            {
                continue;
            }
            var s = _shown[t.Id];
            if (s is null)
            {
                // La pieza es una capa con una sola malla: su prototipo es el 0.
                float[] rec = DartTyped.Float32ListFromList(adult.Record);
                rec[28] = (float)(0.0);
                s = _shown[t.Id] = new PlantedTreesViewShown(new SceneryPiece(r.Cuts.Material, mesh, rec, Root, "plantado"));
                s.Scale = -1.0;
            }
            if (System.Math.Abs((s.Scale - k)) > 0.002)
            {
                s.Scale = k;
                s.Piece.Place(_scaled(adult.Record, k));
            }
            // Choca solo el árbol entero y en pie.
            bool solid = k >= 0.999 && (p.Show == NodeShow.Present);
            if (solid && _solid.Add(t.Id))
            {
                r.Obstacles.Put(_solidKey(t.Id), adult.Solids);
            }
            else if ((!solid) && _solid.Remove(t.Id))
            {
                r.Obstacles.Remove(_solidKey(t.Id));
            }
        }
        foreach (long id in _shown.Keys.ToList())
        {
            if (seen.Contains(id))
            {
                continue;
            }
            _shown.Remove(id).Piece.Dispose(Root);
            if (_solid.Remove(id))
            {
                if (r is { } t3_) t3_.Obstacles.Remove(_solidKey(id));
            }
        }
        // Lo que ya no existe (o se fue lejos) suelta su registro.
        _adults.RemoveWhere((long id, Adult _1) => !World.Planted.ContainsKey(id));
        return sprouts;
    }

    public static object _solidKey(long id)
    {
        return ("plantado", id);
    }

    /// <summary>La matriz del registro achicada [k] alrededor de su pie.</summary>
    public static Matrix4 _scaled(float[] rec, double k)
    {
        var m = Matrix4.FromList(D.Wide(rec.Sublist(0L, 16L)));
        for (long i = 0; i < 12; i++)
        {
            if ((D.Mod(i, 4)) == 3)
            {
                continue;
            }
            m.Storage[i] = (float)((double)m.Storage[i] * k);
        }
        return m;
    }
}

public partial class Adult
{
    public readonly float[] Record;
    public readonly float[] Solids;
    public readonly ResourceNode Node;
    public readonly long Proto;

    public Adult(float[] record, float[] solids, ResourceNode node, long proto)
    {
        this.Record = record;
        this.Solids = solids;
        this.Node = node;
        this.Proto = proto;
    }
}

public partial class PlantedTreesViewShown
{
    public readonly SceneryPiece Piece;
    public double Scale = 0.0;

    public PlantedTreesViewShown(SceneryPiece piece)
    {
        this.Piece = piece;
    }
}
