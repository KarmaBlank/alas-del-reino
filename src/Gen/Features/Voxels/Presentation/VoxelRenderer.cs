// Traducido de features/voxels/presentation/voxel_renderer.dart.
#nullable disable
namespace Worldloom.Features.Voxels.Presentation;


/// <summary>
/// Dibuja la parcela de voxels (`micro_voxels.md` §3): un nodo por trozo
/// (sólidos y agua aparte). Los trozos que cambian se vuelven a mallar en
/// isolates, de a tandas, los más cercanos a la cámara primero.
/// </summary>
public partial class VoxelRenderer
{
    public readonly VoxelWorld World;
    public readonly PreprocessedMaterial _solid;
    public readonly PreprocessedMaterial _water;
    public readonly Node Root = new Node(name: "voxels");
    public readonly DartMap<long, Node> _nodes = new DartMap<long, Node>();
    public bool _building = false;
    /// <summary>Rectángulos dibujados (para el HUD).</summary>
    public long Quads = 0;
    public readonly DartMap<long, long> _quadsPer = new DartMap<long, long>();

    public struct CtorPrivate { }
    public VoxelRenderer(CtorPrivate _, VoxelWorld world, PreprocessedMaterial _solid, PreprocessedMaterial _water)
    {
        this.World = world;
        this._solid = _solid;
        this._water = _water;
    }

    public static async Task<VoxelRenderer> Create(VoxelWorld world)
    {
        var solid = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/voxel.fmat");
        var water = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/voxel_water.fmat");
        return new VoxelRenderer(default(VoxelRenderer.CtorPrivate), world, solid, water);
    }

    /// <summary>Malla todos los trozos visibles (al cargar).</summary>
    public async Task BuildAll()
    {
        DartList<long> all = new DartList<long>();
        for (long cx = 0; cx < World.ChunksX; cx++)
        {
            for (long cy = 0; cy < World.ChunksY; cy++)
            {
                for (long cz = 0; cz < World.ChunksZ; cz++)
                {
                    long i = World.ChunkIndex(cx, cy, cz);
                    if (World.EmptyChunk(i) || World.BuriedChunk(cx, cy, cz))
                    {
                        continue;
                    }
                    all.Add(i);
                }
            }
        }
        // Cuatro isolates a la vez.
        const long lanes = 4;
        var parts = DartList<DartList<long>>.Generate(lanes, (long l) => D.Build(new DartList<long>(), l1_ =>
        {
            for (long k = l; k < all.Length; k += lanes)
            {
                l1_.Add(all[k]);
            }
        }));
        await DartFuture.Wait(D.Build(new DartList<Task>(), l2_ =>
        {
            foreach (var p in parts)
            {
                l2_.Add(_build(p));
            }
        }));
        World.Dirty.Clear();
    }

    /// <summary>Llamar cada cuadro: vuelve a mallar lo que cambió.</summary>
    public void Update(Vector3 camera, double time)
    {
        _water.Parameters.SetFloat("time", time);
        if (_building || World.Dirty.IsEmpty)
        {
            return;
        }
        var list = World.Dirty.ToList();
        double dist(long i)
        {
            long cz = D.Mod(i, World.ChunksZ);
            long cy = D.Mod((D.DivInt(i, World.ChunksZ)), World.ChunksY);
            long cx = D.DivInt(i, (World.ChunksZ * World.ChunksY));
            const double half = 0.2;
            return (Vector3.Create(cx * VoxelWorldLib.ChunkSize * VoxelWorldLib.VoxelSize + half, cy * VoxelWorldLib.ChunkSize * VoxelWorldLib.VoxelSize + half, cz * VoxelWorldLib.ChunkSize * VoxelWorldLib.VoxelSize + half) - camera).Length;
        }
        list.Sort((long a, long b) => D.Compare(dist(a), dist(b)));
        var batch = list.Take(12L).ToList();
        World.Dirty.RemoveAll(batch);
        _building = true;
        _build(batch).WhenComplete(() => _building = false);
    }

    public async Task _build(DartList<long> indices)
    {
        if (indices.IsEmpty)
        {
            return;
        }
        // Copia con borde de cada trozo (en este hilo; es una copia rápida).
        DartList<(long Index, byte[] Materials, (long, long, long) Origin, byte[] Water)> jobs = new DartList<(long Index, byte[] Materials, (long, long, long) Origin, byte[] Water)>();
        foreach (long i in indices)
        {
            long cz = D.Mod(i, World.ChunksZ);
            long cy = D.Mod((D.DivInt(i, World.ChunksZ)), World.ChunksY);
            long cx = D.DivInt(i, (World.ChunksZ * World.ChunksY));
            if (World.EmptyChunk(i))
            {
                jobs.Add((Index: i, Materials: (byte[])(null), Origin: (0L, 0L, 0L), Water: (byte[])(null)));
                continue;
            }
            (byte[] Materials, byte[] Water) p = World.Padded(cx, cy, cz);
            jobs.Add((Index: i, Materials: p.Materials, Origin: (cx * VoxelWorldLib.ChunkSize, cy * VoxelWorldLib.ChunkSize, cz * VoxelWorldLib.ChunkSize), Water: p.Water));
        }
        var built = await IsolatesLib.Compute<DartList<(long Index, byte[] Materials, (long, long, long) Origin, byte[] Water)>, DartList<(long Index, long Quads, MeshData Solid, MeshData Water)>>((a0) => VoxelRendererLib._meshJobs(a0), jobs);
        foreach ((long Index, long Quads, MeshData Solid, MeshData Water) r in built)
        {
            var old = _nodes.Remove(r.Index);
            if (old is not null)
            {
                Root.Remove(old);
            }
            Quads -= _quadsPer.RemoveOrNull(r.Index) ?? 0;
            if ((r.Solid is null) && (r.Water is null))
            {
                continue;
            }
            var node = new Node(name: "voxel-chunk");
            if (r.Solid is not null)
            {
                node.Add(new Node(name: "voxel-solid", mesh: new Mesh(MeshGeometry.FromMeshData(r.Solid), _solid)));
            }
            if (r.Water is not null)
            {
                node.Add(D.Also(new Node(name: "voxel-water", mesh: new Mesh(MeshGeometry.FromMeshData(r.Water), _water)), o3_ => { o3_.ShadowCastingMode = ShadowCastingMode.Off; }));
            }
            Root.Add(node);
            _nodes[r.Index] = node;
            _quadsPer[r.Index] = r.Quads;
            Quads += r.Quads;
        }
    }
}
public static partial class VoxelRendererLib
{

    // Corre en un isolate.
    public static DartList<(long Index, long Quads, MeshData Solid, MeshData Water)> _meshJobs(DartList<(long Index, byte[] Materials, (long, long, long) Origin, byte[] Water)> jobs)
    {
        return D.Build(new DartList<(long Index, long Quads, MeshData Solid, MeshData Water)>(), l4_ =>
        {
            foreach ((long Index, byte[] Materials, (long, long, long) Origin, byte[] Water) j in jobs)
            {
                if (j.Materials is null)
                {
                    l4_.Add((Index: j.Index, Quads: 0L, Solid: (MeshData)(null), Water: (MeshData)(null)));
                }
                else
                {
                    l4_.Add(VoxelRendererLib._mesh(j));
                }
            }
        });
    }

    public static (long Index, long Quads, MeshData Solid, MeshData Water) _mesh((long Index, byte[] Materials, (long, long, long) Origin, byte[] Water) j)
    {
        (VoxelMesh Solid, VoxelMesh Water) m = VoxelMesherLib.MeshChunk(j.Materials, j.Water, j.Origin);
        MeshData pack(VoxelMesh v)
        {
            return (v is null) ? (MeshData)(null) : (MeshData)(MeshData.Build(positions: v.Positions, normals: v.Normals, texCoords: v.Uvs, colors: v.Colors, indices: D.Wide(v.Indices)));
        }
        return (Index: j.Index, Quads: ((m.Solid is { } t5_ ? ((long?)t5_.QuadCount) : default(long?)) ?? 0) + ((m.Water is { } t6_ ? ((long?)t6_.QuadCount) : default(long?)) ?? 0), Solid: pack(m.Solid), Water: pack(m.Water));
    }
}
