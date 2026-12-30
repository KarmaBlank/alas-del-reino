#nullable disable
namespace Worldloom.Core.Gpu;

/// <summary>
/// Las mallas que se hacen y deshacen todo el tiempo (el suelo, los hoyos).
/// En Godot la placa guarda sus propios buffers: aquí solo se sueltan en
/// cuanto dejan de usarse, sin esperar al recolector.
/// </summary>
public sealed class PooledGeometry : UnskinnedGeometry
{
    PooledGeometry() { }

    public static readonly bool Enabled = DartPlatform.Environment["ALAS_SIN_POOL"] != "1";

    /// <summary>Cuentas de buffers, para los informes.</summary>
    public static readonly BufferPool<DeviceBuffer> Pool = new(_ => new DeviceBuffer([]));

    public static PooledGeometry Build(float[] positions, IEnumerable<long> indices, float[] normals = null,
        float[] colors = null, float[] uvs = null, string site = "pool")
    {
        var g = new PooledGeometry
        {
            VertexCount = positions.Length / 3, Positions = positions, Normals = normals, Colors = colors, TexCoords = uvs,
            Indices = ToInts(indices),
        };
        MemLog.Upload(site, g.VertexCount, g.Indices.Length);
        g.MeasureBounds();
        return g;
    }

    /// <summary>Una malla de vértices compactos (`TerrainVertexPack`: lugar 3, normal 3, uv 2).</summary>
    public static PooledGeometry BuildPacked(float[] vertices, long stride, VertexBufferDescriptor layout, Aabb3 bounds,
        uint[] indices = null, BufferView sharedIndices = null, IndexType sharedType = null, string site = "pool")
    {
        var g = new PooledGeometry { Indices = indices != null ? System.Array.ConvertAll(indices, x => (int)x) : Of(sharedIndices, sharedType) };
        g.Unpack([vertices], (int)stride / 4);
        MemLog.Upload(site, g.VertexCount, indices?.Length ?? 0, vertexBytes: stride);
        g.SetLocalBounds(bounds);
        return g;
    }

    static int[] Of(BufferView v, IndexType type) => v.Indices(type == IndexType.Int32 ? 4 : 2);

    void Unpack(List<float[]> parts, int floats)
    {
        var n = 0;
        foreach (var p in parts) n += p.Length / floats;
        (VertexCount, Positions, Extra, ExtraSize, TexCoords) = (n, new float[n * 3], new float[n * 3], 3, new float[n * 2]);
        var v = 0;
        foreach (var p in parts)
            for (var o = 0; o + floats <= p.Length; o += floats, v++)
            {
                System.Array.Copy(p, o, Positions, v * 3, 3);
                System.Array.Copy(p, o + 3, Extra, v * 3, 3);
                TexCoords[v * 2] = p[o + 6];
                TexCoords[v * 2 + 1] = p[o + 7];
            }
    }

    internal static PooledGeometry Join(List<float[]> parts, long stride, BufferView indices, IndexType type, Aabb3 bounds)
    {
        var g = new PooledGeometry { Indices = Of(indices, type) };
        g.Unpack(parts, (int)stride / 4);
        g.SetLocalBounds(bounds);
        return g;
    }

    /// <summary>Índices que usan muchas mallas iguales.</summary>
    public static (IndexType Type, BufferView View) SharedIndexBuffer(uint[] indices, long vertexCount)
    {
        var wide = vertexCount > 0xFFFF;
        MemLog.Upload("indicesCompartidos", 0, indices.Length);
        return (wide ? IndexType.Int32 : IndexType.Int16,
            new BufferView(new DeviceBuffer(System.Array.ConvertAll(indices, x => (int)x)), 0, indices.Length * (wide ? 4L : 2L)));
    }

    public static Aabb3 BoundsOf(float[] positions)
    {
        if (positions.Length < 3) return null;
        var g = new PooledGeometry { Positions = positions };
        g.MeasureBounds();
        return g.LocalBounds;
    }

    /// <summary>Ya está en la placa y no cambia más: la copia de la memoria sobra.</summary>
    internal void DropData() => (Positions, Normals, Colors, TexCoords, Extra, Indices) = (null, null, null, null, null, null);

    /// <summary>Suelta lo que la placa guarda. Después de esto no se puede dibujar.</summary>
    public void Release()
    {
        Drawn?.Dispose();
        Drawn = null;
    }

    public static void ReleaseOf(Node node)
    {
        if (node?.Mesh is { } m && m.Primitives.Length > 0 && m.Primitives[0].Geometry is PooledGeometry g)
        {
            (g.Shade as PooledGeometry)?.Release();
            g.Release();
        }
    }
}

/// <summary>Una malla que se junta de a pedazos, en varios cuadros.</summary>
public sealed class PackedAssembly(long vertexBytes, string site = "pool")
{
    readonly List<float[]> _parts = [];
    readonly string _site = site;

    public void Add(float[] vertices) => _parts.Add(vertices);

    public PooledGeometry Finish(long stride, VertexBufferDescriptor layout, BufferView indices, IndexType indexType, Aabb3 bounds)
    {
        MemLog.Upload(_site, vertexBytes / 4, 0, vertexBytes: 4);
        return PooledGeometry.Join(_parts, stride, indices, indexType, bounds);
    }

    public void Cancel() => _parts.Clear();
}
