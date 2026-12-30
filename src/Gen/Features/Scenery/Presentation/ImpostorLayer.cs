// Traducido de features/scenery/presentation/impostor_layer.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Presentation;


/// <summary>
/// Impostores de los árboles (`scenery_v2.md` §5): un cuadro por árbol
/// con su imagen del atlas (`impostor.fmat`), de los 110–125 u (donde
/// sale el árbol simple, [treeOutStart]–[treeOutEnd]) hasta los 820–900 u.
///
/// **Pocas** [InstancedMesh] para todos (§13: cada malla es un dibujo por
/// pase), sin recorte por instancia (son decenas de miles y cada una
/// cuesta dos triángulos) y sin sombra. Los parches se agregan y se
/// quitan de a uno (las últimas instancias pasan a los lugares libres),
/// sin rearmar la malla.
///
/// Repartidos en [buckets] mallas por parche (§23): el motor rehace los
/// datos de **todas** las instancias de una malla cuando cambia una sola,
/// y con una única malla de ~55 000 eso costaba 10–15 ms en cada cuadro
/// en que entraba o salía un parche (al llegar a un lugar nuevo, decenas
/// de cuadros seguidos).
/// </summary>
public partial class ImpostorLayer
{
    /// <summary>
    /// Cuántas mallas (dibujos por pase) se reparten los parches: con 8,
    /// un parche que cambia rehace ~1/8 de las instancias (~1–2 ms en el
    /// peor caso) y se pagan 7 dibujos más por pase.
    /// </summary>
    public const long Buckets = 8;
    public readonly PreprocessedMaterial Material;
    public readonly DartList<Bucket> _buckets = new DartList<Bucket>();
    /// <summary>Por prototipo: radio, esquina (uv) y centro de la esfera.</summary>
    public readonly DartList<float[]> _tiles;
    public readonly Node Root = new Node(name: "impostor-layer");
    public readonly DartMap<PatchKey, (double Born, long[] Ids, float[] Records)> _patches = new DartMap<PatchKey, (double Born, long[] Ids, float[] Records)>();
    public readonly float[] _attrs = new float[12L];
    public long _turn = 0;

    /// <summary>
    /// [geometry] arma el cuadro: **uno por malla**. Con la misma geometría en
    /// todas, la pasada de profundidad del motor las junta en un solo dibujo y
    /// para eso copia y sube los datos de todas las instancias (~20 000) en
    /// cada cuadro, en vez de usar los que ya están en la GPU
    /// (`rendimiento.md` §4.9).
    /// </summary>
    public struct CtorPrivate { }
    public ImpostorLayer(CtorPrivate _, PreprocessedMaterial material, DartList<float[]> _tiles, System.Func<MeshGeometry> geometry)
    {
        this.Material = material;
        this._tiles = _tiles;
        for (long i = 0; i < Buckets; i++)
        {
            var b = new Bucket(new AlwaysVisibleMesh(geometry(), Material));
            _buckets.Add(b);
            Root.Add(D.Also(new Node(name: $"impostors-{i}"), o1_ =>
            {
                o1_.AddComponent(new InstancedMeshComponent(b.Mesh));
                o1_.ShadowCastingMode = ShadowCastingMode.Off;
            }));
        }
    }

    /// <summary>
    /// [atlas]: los impostores de los prototipos de árbol, en orden (el
    /// prototipo es el índice de su cuadro).
    /// </summary>
    public static async Task<ImpostorLayer> Create(ImpostorAtlas atlas)
    {
        var material = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/impostor.fmat");
        var sampling = new TextureSampling(maxMipmapLevels: 4L, addressMode: SamplerAddressMode.ClampToEdge);
        var color = Texture2D.FromPixels(atlas.Color, atlas.Width, atlas.Height, content: TextureContent.Data, sampling: sampling);
        var normal = Texture2D.FromPixels(atlas.Normal, atlas.Width, atlas.Height, content: TextureContent.Data, sampling: sampling);
        var o2_ = material.Parameters;
        o2_.SetTexture("impostor_color", color.GpuTexture, sampler: color.SampledSampler);
        o2_.SetTexture("impostor_normal", normal.GpuTexture, sampler: normal.SampledSampler);
        o2_.SetVec2("frame_uv", Vector2.Create((double)atlas.Frame / atlas.Width, (double)atlas.Frame / atlas.Height));
        o2_.SetFloat("facet", 0.3);
        // Entra donde se va el árbol simple.
        o2_.SetVec2("near_band", Vector2.Create(SceneryPlacementLib.TreeOutStart, SceneryPlacementLib.TreeOutEnd));
        double reach = 1.0;
        DartList<float[]> tiles = new DartList<float[]>();
        foreach ((Vector3 Center, double Radius, long X, long Y) t in atlas.Tiles)
        {
            reach = System.Math.Max(reach, t.Center.Length + t.Radius);
            tiles.Add(DartTyped.Float32ListFromList(DartList<double>.Of(new double[]
            {
                t.Radius,
                (double)t.X / atlas.Width,
                (double)t.Y / atlas.Height,
                t.Center.X,
                t.Center.Y,
                t.Center.Z,
            })));
        }
        // La esquina va en uv; la posición solo da un volumen (no se recorta).
        double r = reach;
        MeshGeometry geometry()
        {
            return MeshGeometry.FromMeshData(MeshData.Build(positions: DartTyped.Float32ListFromList(DartList<double>.Of(new double[] { -r, (-0.2) * r, -r, r, 2L * r, r, r, 0.0, -r, -r, 0.0, r })), normals: DartTyped.Float32ListFromList(DartList<double>.Of(new double[] { 0.0, 0.0, 1.0, 0.0, 0.0, 1.0, 0.0, 0.0, 1.0, 0.0, 0.0, 1.0 })), texCoords: DartTyped.Float32ListFromList(DartList<double>.Of(new double[] { -1.0, -1.0, 1.0, -1.0, 1.0, 1.0, -1.0, 1.0 })), indices: DartList<long>.Unmodifiable(new long[] { 0L, 1L, 2L, 0L, 2L, 3L })));
        }
        return new ImpostorLayer(default(ImpostorLayer.CtorPrivate), material, tiles, geometry);
    }

    public long Count
    {
        get => _buckets.Fold(0L, (long n, Bucket b) => n + b.Mesh.InstanceCount);
    }

    /// <summary>Las instancias de cada malla (para las pruebas y `debugStats`).</summary>
    public DartList<long> BucketCounts
    {
        get => D.Build(new DartList<long>(), l3_ =>
        {
            foreach (var b in _buckets)
            {
                l3_.Add(b.Mesh.InstanceCount);
            }
        });
    }

    public bool Contains(PatchKey key)
    {
        return _patches.ContainsKey(key);
    }

    public IEnumerable<PatchKey> Keys
    {
        get => _patches.Keys;
    }

    public Bucket _bucketOf(PatchKey key)
    {
        return _buckets[D.Mod(D.Hash(key), Buckets)];
    }

    /// <summary>
    /// Los cambios se anotan y llegan a las mallas en [flush], de a una
    /// malla por cuadro: si en un cuadro entraban parches de todas, se
    /// rehacían todas (~55 000 instancias) igual que con una sola.
    /// </summary>
    public void Put(PatchKey key, float[] records, long[] ids, double born, SceneryPresence presence = null)
    {
        _patches[key] = (Born: born, Ids: ids, Records: records);
        _bucketOf(key).Pending[key] = presence;
    }

    public void Remove(PatchKey key)
    {
        if (_patches.RemoveOrNull(key) is not null)
        {
            _bucketOf(key).Pending[key] = null;
        }
    }

    /// <summary>Vuelve a preguntar qué queda en pie en [key].</summary>
    public void Refresh(PatchKey key, SceneryPresence presence)
    {
        if (!_patches.ContainsKey(key))
        {
            return;
        }
        _bucketOf(key).Pending[key] = presence;
    }

    /// <summary>
    /// Lleva a su malla los cambios pendientes de una sola malla (la
    /// siguiente que tenga); una vez por cuadro. [all]: todas (al cargar).
    /// </summary>
    public void Flush(bool all = false)
    {
        for (long i = 0; i < Buckets; i++)
        {
            var b = _buckets[D.Mod((_turn + i), Buckets)];
            if (b.Pending.IsEmpty)
            {
                continue;
            }
            var work = DartMap<PatchKey, SceneryPresence>.Of(b.Pending);
            b.Pending.Clear();
            foreach (var e in work.Entries)
            {
                _drop(((PatchKey)(object)e.Key));
                if (_patches.ContainsKey(((PatchKey)(object)e.Key)))
                {
                    _add(((PatchKey)(object)e.Key), ((SceneryPresence)(object)e.Value));
                }
            }
            if (!all)
            {
                _turn = D.Mod((_turn + i + 1), Buckets);
                return;
            }
        }
    }

    /// <summary>Si quedan cambios sin llevar a las mallas.</summary>
    public bool Pending
    {
        get => _buckets.Any((Bucket b) => b.Pending.IsNotEmpty);
    }

    public void _add(PatchKey key, SceneryPresence presence)
    {
        (double Born, long[] Ids, float[] Records) p = _patches.Get(key).Value;
        var b = _bucketOf(key);
        b.Shown[key] = (Born: p.Born, Records: p.Records);
        float[] r = p.Records;
        for (long i = 0; i < p.Ids.Length; i++)
        {
            long off = i * SceneryRecordsLib.RecordStride;
            long proto = SceneryRecordsLib.PrototypeOf(r, off);
            if (proto >= _tiles.Length)
            {
                continue;
            }
            double k = (presence is { } t4_ ? t4_.ScaleOf(p.Ids[i]) : default(double?)) ?? 1.0;
            if (k <= 0L)
            {
                continue;
            }
            long slot = b.Mesh.AddInstance(InstanceLayerLib.SceneryMatrix(r, off, k, InstanceLayerLib.SceneryScratch));
            b.Owner.Add(key);
            b.OffOf.Add(off);
            b.ScaleOf.Add(k);
            this._setAttributes(b, slot, p.Records, off, p.Born);
            (b.Where[key] ??= new DartList<long>()).Add(slot);
        }
    }

    /// <summary>
    /// Quita las instancias de [key]: las últimas de su malla pasan a sus
    /// lugares.
    /// </summary>
    public void _drop(PatchKey key)
    {
        var b = _bucketOf(key);
        b.Shown.RemoveOrNull(key);
        var mine = b.Where.Remove(key);
        if (mine is null)
        {
            return;
        }
        mine.Sort();
        foreach (long slot in mine.Reversed)
        {
            long last = b.Owner.Length - 1;
            if (slot != last)
            {
                var moved = b.Where[b.Owner[last]];
                moved[moved.IndexOf(last)] = slot;
                var owner = b.Owner[slot] = b.Owner[last];
                long off = b.OffOf[slot] = b.OffOf[last];
                double k = b.ScaleOf[slot] = b.ScaleOf[last];
                // La que se mueve nunca es de [key]: su dueño sigue en la malla.
                (double Born, float[] Records) rec = b.Shown.Get(owner).Value;
                b.Mesh.SetInstanceTransform(slot, InstanceLayerLib.SceneryMatrix(rec.Records, off, k, InstanceLayerLib.SceneryScratch));
                this._setAttributes(b, slot, rec.Records, off, rec.Born);
            }
            b.Mesh.RemoveInstanceAt(last);
            b.Owner.RemoveLast();
            b.OffOf.RemoveLast();
            b.ScaleOf.RemoveLast();
        }
    }
}

/// <summary>Una de las mallas de [ImpostorLayer] y lo que sabe de sus instancias.</summary>
public partial class Bucket
{
    public readonly AlwaysVisibleMesh Mesh;
    /// <summary>
    /// De qué parche es cada instancia (en el orden de la malla), y su
    /// registro y escala: al moverla se rearma de ahí (sin guardar una
    /// matriz ni una lista por instancia).
    /// </summary>
    public readonly DartList<PatchKey> Owner = new DartList<PatchKey>();
    public readonly DartList<long> OffOf = new DartList<long>();
    public readonly DartList<double> ScaleOf = new DartList<double>();
    /// <summary>Dónde está cada instancia de cada parche.</summary>
    public readonly DartMap<PatchKey, DartList<long>> Where = new DartMap<PatchKey, DartList<long>>();
    /// <summary>
    /// Los parches que están en la malla, con lo que se usó para ponerlos
    /// (el de [ImpostorLayer] puede ir adelantado mientras hay cambios
    /// pendientes).
    /// </summary>
    public readonly DartMap<PatchKey, (double Born, float[] Records)> Shown = new DartMap<PatchKey, (double Born, float[] Records)>();
    /// <summary>
    /// Cambios por llevar a la malla: parche → presencia (lo saca si ya no
    /// está en la capa).
    /// </summary>
    public readonly DartMap<PatchKey, SceneryPresence> Pending = new DartMap<PatchKey, SceneryPresence>();

    public Bucket(AlwaysVisibleMesh mesh)
    {
        this.Mesh = mesh;
    }
}

public static class Anon
{
    extension(ImpostorLayer self)
    {

        public void _setAttributes(Bucket b, long slot, float[] r, long off, double born)
        {
            float[] t = self._tiles[SceneryRecordsLib.PrototypeOf(r, off)];
            var o5_ = self._attrs;
            o5_[0] = (float)(born);
            o5_[1] = (float)((double)t[0]);
            o5_[2] = (float)((double)t[1]);
            o5_[3] = (float)((double)t[2]);
            o5_[4] = (float)((double)r[off + 20]);
            o5_[5] = (float)((double)r[off + 21]);
            o5_[6] = (float)((double)r[off + 22]);
            // §24.1: cuánto se mece y su alto en el modelo (el viento del
            // impostor, igual que el de la malla).
            o5_[7] = (float)((double)r[off + 27]);
            o5_[8] = (float)((double)t[3]);
            o5_[9] = (float)((double)t[4]);
            o5_[10] = (float)((double)t[5]);
            o5_[11] = (float)((double)r[off + 24]);
            b.Mesh.SetInstanceAttributes(slot, self._attrs);
        }
    }
}

/// <summary>
/// Una malla que el motor nunca recorta: los impostores rodean a la
/// cámara, y así no recalcula la caja de decenas de miles de instancias
/// cada vez que cambia un parche.
/// </summary>
public partial class AlwaysVisibleMesh : InstancedMesh
{
    public static readonly Aabb3 _everything = new Aabb3(default(Aabb3.CtorMinMax), Vector3.All(-1e6), Vector3.All(1e6));

    public AlwaysVisibleMesh(MeshGeometry geometry, PreprocessedMaterial material) : base(geometry: geometry, material: material)
    {
    }

    public override Aabb3 AggregateBounds
    {
        get => _everything;
    }
}
