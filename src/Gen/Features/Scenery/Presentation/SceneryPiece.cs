// Traducido de features/scenery/presentation/scenery_piece.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Presentation;


/// <summary>Lo que la tala hace con cada pieza (para probarla sin GPU).</summary>
public interface CutPiece
{

    void Place(Matrix4 m);

    void SetValue(long i, double v);

    void Dispose(Node parent);
}

/// <summary>Una pieza de la tala o del pico (`recursos.md` §5.11–5.12): una capa de `scenery.fmat` con una sola instancia.</summary>
public partial class SceneryPiece : CutPiece
{
    public static readonly long[] _ids = DartTyped.Int64ListFromList(DartList<long>.Of(new long[] { 0L }));
    public readonly float[] _record;
    public readonly InstanceLayer _layer;

    public SceneryPiece(PreprocessedMaterial material, MeshArraysOfMeshArrays mesh, float[] record, Node parent, string name, DartSet<long> shadowLods = null)
    {
        shadowLods ??= DartSet<long>.Of(new long[] { 1L });
        this._record = DartTyped.Float32ListFromList(record);
        this._layer = new InstanceLayer(material, DartList<(MeshData Lod0, MeshData Lod1)?>.Of(new (MeshData Lod0, MeshData Lod1)?[]
        {
            (Lod0: _data(mesh), Lod1: _data(shadowLods.IsEmpty ? mesh : MeshArraysLib2.ShadowInset(mesh))),
        }), name: $"pieza-{name}", singleLod: true, shadowProxy: shadowLods.IsNotEmpty);
        parent.Add(_layer.Root);
        _put();
    }

    public void Place(Matrix4 m)
    {
        for (long i = 0; i < 16; i++)
        {
            _record[i] = (float)((double)m.Storage[i]);
        }
        _put();
    }

    /// <summary>Cambia el valor [i] del registro (el vaivén al caer).</summary>
    public void SetValue(long i, double v)
    {
        if ((double)_record[i] == v)
        {
            return;
        }
        _record[i] = (float)(v);
        _put();
    }

    public void _put()
    {
        _layer.Put(0L, _record, _ids, born: -1e6, tier: PatchTier.Detail);
    }

    public void Dispose(Node parent)
    {
        _layer.Remove(0L);
        parent.Remove(_layer.Root);
    }

    public static MeshData _data(MeshArraysOfMeshArrays m)
    {
        return MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices));
    }
}
