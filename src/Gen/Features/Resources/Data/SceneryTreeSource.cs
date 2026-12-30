// Traducido de features/resources/data/scenery_tree_source.dart.
#nullable disable
namespace Worldloom.Features.Resources.Data;


/// <summary>
/// Árboles y arbustos de la escenografía v2 como nodos de recursos
/// (`recursos.md` §3): sale del mismo reparto que se dibuja
/// (`sceneryObjects`), con el mismo id. Cada parche se arma una vez, en
/// un isolate; mientras no llega, no da nada de ese parche.
/// </summary>
public partial class SceneryTreeSource : ResourceNodeSource
{
    public readonly TerrainSampler Sampler;
    public readonly long Level;
    public readonly DartMap<PatchKey, DartList<ResourceNode>> _patches = new DartMap<PatchKey, DartList<ResourceNode>>();
    public readonly DartSet<PatchKey> _pending = new DartSet<PatchKey>();
    /// <summary>Sube cuando llega un parche nuevo.</summary>
    public long Revision = 0;

    public SceneryTreeSource(TerrainSampler sampler)
    {
        this.Sampler = sampler;
        this.Level = SceneryObjectsLib.SceneryPatchLevel(sampler.Config);
    }

    public IEnumerable<ResourceNode> Near(Vector3 p, double radius)
    {
        double r2 = radius * radius;
        foreach (var key in KeysAround(p, radius))
        {
            var list = _patches[key];
            if (list is null)
            {
                _build(key);
                continue;
            }
            foreach (var n in list)
            {
                if (n.Base.DistanceToSquared(p) <= r2)
                {
                    yield return n;
                }
            }
        }
    }

    /// <summary>Olvida los parches lejanos (memoria).</summary>
    public void ForgetFar(Vector3 p, double keep)
    {
        double r = Sampler.Config.Radius;
        _patches.RemoveWhere((PatchKey k, DartList<ResourceNode> _1) => (k.CenterDirection * r).DistanceTo(p) > keep);
    }

    /// <summary>
    /// Los parches del nivel de la escenografía que tocan la esfera de
    /// radio [radius] alrededor de [p]: se baja desde las 6 caras y solo se
    /// entra a los que pueden tocarla.
    /// </summary>
    public IEnumerable<PatchKey> KeysAround(Vector3 p, double radius)
    {
        double r = Sampler.Config.Radius;
        var todo = D.Build(new DartList<PatchKey>(), l1_ =>
        {
            for (long f = 0; f < 6; f++)
            {
                l1_.Add(new PatchKey(f, 0L, 0L, 0L));
            }
        });
        while (todo.IsNotEmpty)
        {
            var k = todo.RemoveLast();
            var c = k.CenterDirection * r;
            double reach = 0.0;
            foreach (var it2_ in DartList<(double, double)>.Of(new (double, double)[]
            {
                (k.U0, k.V0),
                (k.U0 + k.Size, k.V0),
                (k.U0, k.V0 + k.Size),
                (k.U0 + k.Size, k.V0 + k.Size),
            }))
            {
                double u = it2_.Item1;
                double v = it2_.Item2;
                double d = (k.Direction(u, v) * r).DistanceTo(c);
                if (d > reach)
                {
                    reach = d;
                }
            }
            // Margen por el relieve (lomas de hasta unas decenas de u).
            if (c.DistanceTo(p) > reach + radius + 60L)
            {
                continue;
            }
            if (k.Level == Level)
            {
                yield return k;
            }
            else
            {
                todo.AddAll(k.Children);
            }
        }
    }

    public void _build(PatchKey key)
    {
        if (!_pending.Add(key))
        {
            return;
        }
        // El claro de práctica y los asentamientos (`aldeas_y_liga.md` §14.10).
        var keepouts = D.Build(new DartList<SceneryKeepout>(), l3_ =>
        {
            l3_.AddAll(PracticeSite.KeepoutsOf(Sampler));
            l3_.AddAll(HomeShrine.KeepoutsOf(Sampler));
            l3_.AddAll(SceneryClearings.All);
        });
        D.Unawaited(WorkerPool.Shared.Run<(DartList<SceneryKeepout> Keepouts, PatchKey Key, TerrainSampler Sampler), DartList<ResourceNode>>((a0) => SceneryTreeSourceLib._buildPatch(a0), (Keepouts: keepouts, Key: key, Sampler: Sampler)).Then((DartList<ResourceNode> list) =>
        {
            _pending.Remove(key);
            _patches[key] = list;
            Revision++;
        }, onError: (object _1) => _pending.Remove(key)));
    }
}
public static partial class SceneryTreeSourceLib
{

    public static DartList<ResourceNode> _buildPatch((DartList<SceneryKeepout> Keepouts, PatchKey Key, TerrainSampler Sampler) job)
    {
        job.Sampler = new TerrainSampler(job.Sampler.Config);
        return D.Build(new DartList<ResourceNode>(), l4_ =>
        {
            foreach (var o in SceneryObjectsLib.SceneryObjects(job.Sampler, job.Key, keepouts: job.Keepouts))
            {
                if (SceneryTreeSourceLib.NodeFromScenery(o) is { } t5_) l4_.Add(t5_);
            }
        });
    }

    /// <summary>
    /// Un objeto de la escenografía como nodo. El pino es la especie 0
    /// (resina). Las piedras se pican (`recursos.md` §5.12): alto = su cima
    /// sobre el suelo, `scale` = su ancho.
    /// </summary>
    public static ResourceNode NodeFromScenery(SceneryObject o)
    {
        if (o.Kind == SceneryObjectKind.Rock)
        {
            return new ResourceNode(id: o.Id, kind: NodeKind.Rock, @base: o.Base, up: o.Up, height: o.Height, trunkRadius: 0.0, scale: o.Scale);
        }
        var species = o.Species;
        // Los troncos caídos aún no son recurso (`scenery_v2.md` §16.3).
        if ((species is null) || (species == PlantKind.Log))
        {
            return null;
        }
        bool tree = o.Kind == SceneryObjectKind.Tree;
        if (tree && o.TrunkRadius <= 0L)
        {
            return null;
        }
        return new ResourceNode(id: o.Id, kind: tree ? NodeKind.Tree : NodeKind.Bush, species: (species == PlantKind.Pine) ? 0L : species.Index + 1, @base: o.Base, up: o.Up, height: o.Height, trunkRadius: tree ? o.TrunkRadius : 0.05, stemTop: tree ? o.StemTop : 0.0, scale: tree ? 1.0 : o.Scale, hasBerries: o.HasBerries);
    }
}
