#nullable disable
namespace Worldloom.Features.Vegetation.Presentation;

/// <summary>
/// Un anillo de hierba: sus teselas viven empaquetadas en [GrassRingStore] y
/// a la placa van solo las que se ven, en un dibujo.
/// </summary>
public sealed class GrassRingComponent(GrassRingStore store, MeshGeometry geometry, Material material)
    : InstancedMeshComponent(new InstancedMesh(geometry: geometry, material: material))
{
    public readonly GrassRingStore Store = store;

    /// <summary>La caja de una tesela, con margen para lo que el shader mueve.</summary>
    public static Aabb3 TileBox
    {
        get
        {
            var (cx, cy, cz) = GrassRingStore.BoxCenter;
            var (hx, hy, hz) = GrassRingStore.BoxHalf;
            return Aabb3.CenterAndHalfExtents(Vector3.Create(cx, cy, cz), Vector3.Create(hx, hy, hz));
        }
    }

    public static GrassRingStore StoreFor(MeshGeometry geometry) => new(sourceFlipped: geometry.SourceWindingFlipped);

    /// <summary>En el juego de antes adelantaba el recorte en otro hilo; aquí cuesta menos que mandarlo.</summary>
    public void LookAhead(Frustum view) { }

    int[] _seen = [];
    double[] _planes = [];
    long _version = -1;
    int _count;

    public override int WriteVisible(double[] planes, ref float[] buffer, out bool same)
    {
        same = _version == Store.Version && System.MemoryExtensions.SequenceEqual<double>(planes, _planes);
        if (same) return _count;
        (_version, _planes) = (Store.Version, (double[])planes.Clone());
        var n = (int)Store.Length;
        if (_seen.Length < n) _seen = new int[n * 2];
        _count = (int)GrassRingStore.Cut(Store.Bounds, n, planes, _seen);
        var need = _count * InstancePack.Floats;
        if (buffer == null || buffer.Length < need) buffer = new float[System.Math.Max(need, 256 * InstancePack.Floats) * 3 / 2];
        var full = InstancedMesh.Material is PreprocessedMaterial m ? m.Info.FullRow : 0;
        const int floats = (int)GrassRingStore.RecordFloats;
        for (var i = 0; i < _count; i++)
        {
            var r = System.MemoryExtensions.AsSpan(Store.AllRecords, _seen[i] * floats, floats);
            InstancePack.WriteTinted(r[..16], r.Slice(16, 4), r[20..], full, System.MemoryExtensions.AsSpan(buffer, i * InstancePack.Floats, InstancePack.Floats));
        }
        return _count;
    }
}
