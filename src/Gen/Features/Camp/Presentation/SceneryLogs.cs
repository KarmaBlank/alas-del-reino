// Traducido de features/camp/presentation/scenery_logs.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// Los troncos caídos y los tocones genéricos (`recursos.md` §5.11.5) con
/// el material de la escenografía (`scenery.fmat`): la misma luz, el
/// mismo relleno de noche y la misma corteza que los árboles de pie.
/// Antes iban con un material PBR propio y de noche se veían negros, sin
/// textura ni luz (dueño, 2026-12-18).
///
/// Cada uno es una instancia de un cilindro de 7 lados, de largo 1 y
/// radio 1 en el eje Y ([logMesh]), escalado por su matriz.
/// </summary>
public partial class SceneryLogs
{
    /// <summary>Un cilindro por cada décimo de punta: 1,0 (parejo) a 0,2.</summary>
    public const int Tapers = 9;
    public static readonly MeshData[] _data = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, Tapers), i =>
    {
        var m = SceneryLogsLib.LogMesh(1.0 - i * 0.1);
        return MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices));
    }));

    /// <summary>Cuánto se tiñe la corteza genérica para la de cada especie.</summary>
    public static Vector3 BarkOf(long species)
    {
        var c = LogShape.Bark(species);
        if (c is null)
        {
            return null;
        }
        c.Divide(SceneryLogsLib.LogBark);
        return c;
    }
    public readonly Node Parent;
    public readonly InstanceLayer _layer;
    public readonly DartSet<long> _ids = new DartSet<long>();

    public SceneryLogs(PreprocessedMaterial material, Node parent)
    {
        this.Parent = parent;
        this._layer = new InstanceLayer(material, DartList<(MeshData Lod0, MeshData Lod1)?>.Of(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(_data, d => ((MeshData Lod0, MeshData Lod1)?)(d, d)))), name: "troncos", singleLod: true, shadowLods: DartSet<long>.Of(new long[] { 1L }));
        Parent.Add(_layer.Root);
    }

    public bool Has(long id)
    {
        return _ids.Contains(id);
    }

    /// <summary>
    /// Pone (o mueve) el [id] con la matriz [m]; [tone] tiñe la corteza (el
    /// tocón quemado).
    /// </summary>
    public void Put(long id, Matrix4 m, Vector3 tone = null, double taper = 1.0)
    {
        _ids.Add(id);
        var r = SceneryLogsLib.LogRecordOf(m, tone: tone);
        r[28] = (float)D.Clamp(System.Math.Round((1.0 - taper) * 10), 0.0, Tapers - 1.0);
        _layer.Put(id, r, DartTyped.Int64ListFromList(DartList<long>.Of(new long[] { id })), born: -1e6, tier: PatchTier.Detail);
    }

    public void Remove(long id)
    {
        if (_ids.Remove(id))
        {
            _layer.Remove(id);
        }
    }

    public void Dispose()
    {
        foreach (long id in _ids)
        {
            _layer.Remove(id);
        }
        _ids.Clear();
        Parent.Remove(_layer.Root);
    }
}
public static partial class SceneryLogsLib
{
    /// <summary>Corteza del tronco genérico (marca de corteza de `scenery.fmat`).</summary>
    public static readonly Vector3 LogBark = Vector3.Create(0.36, 0.26, 0.17);

    /// <summary>
    /// El registro de un tronco con la matriz [m] (ver `scenery_records.dart`):
    /// sin fundido de entrada, se va de 260 a 320 u, sin musgo ni vaivén.
    /// </summary>
    public static float[] LogRecordOf(Matrix4 m, Vector3 tone = null)
    {
        float[] r = new float[SceneryRecordsLib.RecordStride];
        for (long i = 0; i < 16; i++)
        {
            r[i] = (float)((double)m.Storage[i]);
        }
        r[16] = (float)(-1e6);
        // nacimiento
        r[17] = (float)(260.0);
        // inicio del fundido de salida
        r[18] = (float)(320.0);
        // fin
        var t = tone ?? Vector3.All(1.0);
        r[20] = (float)(t.X);
        r[21] = (float)(t.Y);
        r[22] = (float)(t.Z);
        r[28] = (float)(0.0);
        // prototipo 0 de su capa
        return r;
    }

    /// <summary>
    /// Cilindro de 7 lados, largo 1 y radio 1 en el eje Y: lados de corteza
    /// (facetados) y tapas de madera clara con color liso. [taper]: el
    /// radio de la punta (y = 0,5) sobre el del pie.
    /// </summary>
    public static MeshArraysOfMeshArrays LogMesh(double taper = 1.0)
    {
        const long sides = 7;
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<double> col = new DartList<double>();
        DartList<double> uv = new DartList<double>();
        DartList<long> idx = new DartList<long>();
        long vertex(Vector3 p, Vector3 n, Vector3 c, double mark, double u, double v)
        {
            pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
            nor.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
            col.AddAll(DartList<double>.Of(new double[] { c.X, c.Y, c.Z, mark }));
            uv.AddAll(DartList<double>.Of(new double[] { u, v }));
            return (D.DivInt(pos.Length, 3)) - 1;
        }
        Vector3 rim(long k, double y)
        {
            double a = (k * 2 * System.Math.PI) / sides;
            double k2 = (y > 0L) ? taper : 1.0;
            return Vector3.Create(System.Math.Cos(a) * k2, y, System.Math.Sin(a) * k2);
        }
        for (long k = 0; k < sides; k++)
        {
            var a0 = rim(k, -0.5);
            var a1 = rim(k + 1, -0.5);
            var b0 = rim(k, 0.5);
            var b1 = rim(k + 1, 0.5);
            double mid = ((k + 0.5) * 2L * System.Math.PI) / sides;
            var n = Vector3.Create(System.Math.Cos(mid), 0.0, System.Math.Sin(mid));
            double u0 = (double)k / sides;
            double u1 = (double)(k + 1) / sides;
            long i0 = vertex(a0, n, SceneryLogsLib.LogBark, SurfaceMark.Bark, u0, 0.0);
            long i1 = vertex(a1, n, SceneryLogsLib.LogBark, SurfaceMark.Bark, u1, 0.0);
            long i2 = vertex(b1, n, SceneryLogsLib.LogBark, SurfaceMark.Bark, u1, 1.0);
            long i3 = vertex(b0, n, SceneryLogsLib.LogBark, SurfaceMark.Bark, u0, 1.0);
            idx.AddAll(DartList<long>.Of(new long[] { i0, i2, i1, i0, i3, i2 }));
        }
        // Tapas: madera clara con un anillo más oscuro en el borde.
        foreach (double y in DartList<double>.Of(new double[] { -0.5, 0.5 }))
        {
            var n = Vector3.Create(0.0, (y > 0L) ? 1.0 : -1.0, 0.0);
            long c = vertex(Vector3.Create(0.0, y, 0.0), n, TreeCutter.WoodColor, SurfaceMark.CutWood, 0.5, 0.5);
            for (long k = 0; k < sides; k++)
            {
                long a = vertex(rim(k, y), n, TreeCutter.WoodRing, SurfaceMark.CutWood, 0.0, 0.0);
                long b = vertex(rim(k + 1, y), n, TreeCutter.WoodRing, SurfaceMark.CutWood, 0.0, 0.0);
                idx.AddAll((y > 0L) ? DartList<long>.Of(new long[] { c, b, a }) : DartList<long>.Of(new long[] { c, a, b }));
            }
        }
        return new MeshArraysOfMeshArrays(DartTyped.Float32ListFromList(pos), DartTyped.Float32ListFromList(nor), DartTyped.Float32ListFromList(col), DartTyped.Float32ListFromList(uv), DartTyped.Uint32ListFromList(idx));
    }
}
