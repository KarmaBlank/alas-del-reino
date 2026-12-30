namespace Worldloom.Motor;

/// <summary>
/// Una malla: los datos de sus vértices y triángulos. Se arma en cualquier
/// hilo; el dibujante la sube a la placa la primera vez que se ve.
/// </summary>
public abstract class Geometry
{
    public float[] Positions, Normals, TexCoords, Colors;
    /// <summary>
    /// Otras dos coordenadas y otros cuatro números por vértice (la hierba
    /// guarda ahí la forma de cada brizna). Con [Tangents], [Normals] tampoco
    /// es una dirección: llega al material sin normalizar.
    /// </summary>
    public float[] TexCoords1, Tangents;
    /// <summary>
    /// Hasta cuatro números propios por vértice: el terreno compacto lleva
    /// ahí su normal y su color; el mar, la ola y el fondo.
    /// </summary>
    public float[] Extra;
    public int ExtraSize;
    /// <summary>Huesos y pesos, cuatro por vértice (si tiene esqueleto).</summary>
    public int[] Bones;
    public float[] Weights;
    public int[] Indices;
    public int VertexCount;

    /// <summary>
    /// La malla liviana que hace sombra en lugar de esta (`rendimiento.md`
    /// §10.23). Solo vale con un material que lo permita ([Material.PlainShade]).
    /// </summary>
    public Geometry Shade;

    /// <summary>Lo que el dibujante guarda de esta malla.</summary>
    public System.IDisposable Drawn;
    /// <summary>Sube cuando los datos cambian.</summary>
    public int Version;

    public Aabb3 LocalBounds { get; private set; }
    public void SetLocalBounds(Aabb3 aabb, Sphere sphere = null) => LocalBounds = aabb;

    /// <summary>Si los triángulos vienen dados vuelta de origen.</summary>
    public bool SourceWindingFlipped = false;

    public void SetCustomAttribute(string name, float[] data, long components)
    {
        // Los atributos propios van uno detrás del otro, en el orden en que
        // los declara el material.
        var n = (int)components;
        var count = data.Length / n;
        if (!_slots.TryGetValue(name, out var at))
        {
            at = ExtraSize;
            _slots[name] = at;
            var grown = new float[count * (ExtraSize + n)];
            for (var v = 0; v < count; v++)
                for (var c = 0; c < ExtraSize; c++) grown[v * (ExtraSize + n) + c] = Extra[v * ExtraSize + c];
            ExtraSize += n;
            Extra = grown;
        }
        for (var v = 0; v < count; v++)
            for (var c = 0; c < n; c++) Extra[v * ExtraSize + at + c] = data[v * n + c];
        Version++;
    }
    readonly Dictionary<string, int> _slots = [];

    public void MeasureBounds()
    {
        var p = Positions;
        if (p == null || p.Length < 3) { LocalBounds = null; return; }
        float x0 = p[0], y0 = p[1], z0 = p[2], x1 = x0, y1 = y0, z1 = z0;
        for (var i = 3; i + 2 < p.Length; i += 3)
        {
            float x = p[i], y = p[i + 1], z = p[i + 2];
            if (x < x0) x0 = x; if (x > x1) x1 = x;
            if (y < y0) y0 = y; if (y > y1) y1 = y;
            if (z < z0) z0 = z; if (z > z1) z1 = z;
        }
        LocalBounds = new Aabb3(default(Aabb3.CtorMinMax), Vector3.Create(x0, y0, z0), Vector3.Create(x1, y1, z1));
    }

    public static int[] ToInts(IEnumerable<long> l)
    {
        if (l == null) return null;
        if (l is long[] a) return System.Array.ConvertAll(a, x => (int)x);
        var r = new List<int>();
        foreach (var x in l) r.Add((int)x);
        return [.. r];
    }
}

public class UnskinnedGeometry : Geometry;

/// <summary>
/// La malla de algo con huesos. [UploadVertexData] recibe los vértices como
/// los arma el juego: posición, normal, uv, uv1, color, huesos y pesos.
/// </summary>
public class SkinnedGeometry : Geometry
{
    public const int Floats = 26;

    public void UploadVertexData(System.Array vertices, long vertexCount, System.Array indices, IndexType indexType = null)
    {
        var src = vertices as float[] ?? ToFloats(vertices);
        var n = (int)vertexCount;
        var stride = src.Length / System.Math.Max(n, 1);
        VertexCount = n;
        Positions = new float[n * 3];
        Normals = new float[n * 3];
        TexCoords = new float[n * 2];
        Colors = new float[n * 4];
        Bones = new int[n * 4];
        Weights = new float[n * 4];
        for (var v = 0; v < n; v++)
        {
            var o = v * stride;
            for (var c = 0; c < 3; c++) { Positions[v * 3 + c] = src[o + c]; Normals[v * 3 + c] = src[o + 3 + c]; }
            TexCoords[v * 2] = src[o + 6];
            TexCoords[v * 2 + 1] = src[o + 7];
            // Tras uv1 (2) vienen color (4), tangente (4), huesos y pesos.
            var skin = o + stride - 8;
            for (var c = 0; c < 4; c++)
            {
                Colors[v * 4 + c] = src[o + 10 + c];
                Bones[v * 4 + c] = (int)src[skin + c];
                Weights[v * 4 + c] = src[skin + 4 + c];
            }
        }
        Indices = indices switch
        {
            null => null,
            ushort[] a => System.Array.ConvertAll(a, x => (int)x),
            uint[] a => System.Array.ConvertAll(a, x => (int)x),
            _ => throw new DartArgumentError("índices"),
        };
        MeasureBounds();
        Version++;
    }

    static float[] ToFloats(System.Array a)
    {
        var r = new float[System.Buffer.ByteLength(a) / 4];
        System.Buffer.BlockCopy(a, 0, r, 0, r.Length * 4);
        return r;
    }
}

public class MeshAttributeData(float[] data, long components)
{
    public readonly float[] Data = data;
    public readonly long Components = components;
}

/// <summary>Los datos sueltos de una malla, antes de ser una.</summary>
public class MeshData
{
    public readonly float[] Positions, Normals, TexCoords, Colors;
    public readonly DartList<long> Indices;
    public readonly DartMap<string, MeshAttributeData> CustomAttributes;
    public long VertexCount => Positions.Length / 3;

    MeshData(float[] p, float[] n, float[] t, float[] c, DartList<long> i, DartMap<string, MeshAttributeData> custom)
    {
        Positions = p;
        Normals = n ?? SmoothNormals(p, Geometry.ToInts(i));
        TexCoords = t;
        Colors = c;
        Indices = i;
        CustomAttributes = custom;
    }

    public static MeshData Build(
        float[] positions, float[] normals = null, float[] texCoords = null, float[] texCoords1 = null,
        float[] colors = null, float[] tangents = null, DartList<long> indices = null,
        PrimitiveType primitiveType = null, DartMap<string, MeshAttributeData> customAttributes = null) =>
        new(positions, normals, texCoords, colors, indices, customAttributes);

    /// <summary>La normal de cada vértice: el promedio de sus caras, por área.</summary>
    public static float[] SmoothNormals(float[] p, int[] idx)
    {
        var n = new float[p.Length];
        var count = idx?.Length ?? p.Length / 3;
        for (var t = 0; t + 2 < count; t += 3)
        {
            int a = (idx?[t] ?? t) * 3, b = (idx?[t + 1] ?? t + 1) * 3, c = (idx?[t + 2] ?? t + 2) * 3;
            double ux = p[b] - p[a], uy = p[b + 1] - p[a + 1], uz = p[b + 2] - p[a + 2];
            double vx = p[c] - p[a], vy = p[c + 1] - p[a + 1], vz = p[c + 2] - p[a + 2];
            float x = (float)(uy * vz - uz * vy), y = (float)(uz * vx - ux * vz), z = (float)(ux * vy - uy * vx);
            foreach (var o in (System.ReadOnlySpan<int>)[a, b, c]) { n[o] += x; n[o + 1] += y; n[o + 2] += z; }
        }
        for (var o = 0; o + 2 < n.Length; o += 3)
        {
            var l = System.Math.Sqrt(n[o] * (double)n[o] + n[o + 1] * (double)n[o + 1] + n[o + 2] * (double)n[o + 2]);
            if (l < 1e-20) { n[o + 2] = 1; continue; }
            n[o] = (float)(n[o] / l); n[o + 1] = (float)(n[o + 1] / l); n[o + 2] = (float)(n[o + 2] / l);
        }
        return n;
    }
}

public class MeshGeometry : UnskinnedGeometry
{
    protected MeshGeometry(float[] positions, float[] normals, float[] texCoords, float[] colors, int[] indices, Aabb3 bounds)
    {
        VertexCount = positions.Length / 3;
        Positions = positions;
        Normals = normals ?? MeshData.SmoothNormals(positions, indices);
        TexCoords = texCoords;
        Colors = colors;
        Indices = indices;
        if (bounds != null) SetLocalBounds(bounds); else MeasureBounds();
    }

    protected MeshGeometry((float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) a)
        : this(a.Positions, a.Normals, a.TexCoords, a.Colors, ToInts(a.Indices), null) { }

    public static MeshGeometry FromArrays(
        float[] positions, float[] normals = null, float[] texCoords = null, float[] texCoords1 = null,
        float[] colors = null, float[] tangents = null, DartList<long> indices = null,
        PrimitiveType primitiveType = null, Aabb3 bounds = null, GeometryStorage storage = null,
        object bufferArena = null, bool retainCpuData = true) =>
        new(positions, normals, texCoords, colors, ToInts(indices), bounds) { TexCoords1 = texCoords1, Tangents = tangents };

    public static MeshGeometry FromMeshData(
        MeshData data, GeometryStorage storage = null, object bufferArena = null, bool retainCpuData = true)
    {
        var g = new MeshGeometry(data.Positions, data.Normals, data.TexCoords, data.Colors, ToInts(data.Indices), null);
        if (data.CustomAttributes != null)
            foreach (var (k, a) in data.CustomAttributes) g.SetCustomAttribute(k, a.Data, a.Components);
        return g;
    }
}

public sealed class GeometryStorage(string n, long i) : DartEnum(n, i)
{
    public static readonly GeometryStorage Fixed = new("fixed", 0), Updatable = new("updatable", 1);
}

public sealed class PrimitiveType(string n, long i) : DartEnum(n, i)
{
    public static readonly PrimitiveType Triangle = new("triangle", 0);
}

public sealed class IndexType(string n, long i) : DartEnum(n, i)
{
    public static readonly IndexType Int16 = new("int16", 0), Int32 = new("int32", 1);
}

/// <summary>Una malla con su material; un [Mesh] lleva una o más.</summary>
public class MeshPrimitive(Geometry geometry, Material material)
{
    internal Mesh Owner;
    Geometry _geometry = geometry;
    Material _material = material;
    bool _visible = true;
    void Touch() { if (Owner != null) foreach (var n in Owner.Owners) n.MarkChanged(); }

    public Geometry Geometry { get => _geometry; set { _geometry = value; Touch(); } }
    public Material Material { get => _material; set { if (!ReferenceEquals(_material, value)) { _material = value; Touch(); } } }
    /// <summary>Si se ve su color (la sombra sigue).</summary>
    public bool Visible { get => _visible; set { if (_visible != value) { _visible = value; Touch(); } } }
}

public class Mesh
{
    public Mesh(Geometry geometry, Material material) : this(default, [new MeshPrimitive(geometry, material)]) { }

    public struct CtorPrimitives { }
    public Mesh(CtorPrimitives _, DartList<MeshPrimitive> primitives)
    {
        Primitives = primitives;
        foreach (var p in primitives) p.Owner = this;
    }

    public readonly DartList<MeshPrimitive> Primitives;
    /// <summary>Los nodos que la llevan.</summary>
    public readonly HashSet<Node> Owners = [];

    public Aabb3 LocalBounds
    {
        get
        {
            Aabb3 box = null;
            foreach (var p in Primitives)
            {
                var b = p.Geometry.LocalBounds;
                if (b == null) return null;
                if (box == null) box = new Aabb3(default(Aabb3.CtorCopy), b); else box.Hull(b);
            }
            return box;
        }
    }
}

/// <summary>Los huesos que mueven una malla.</summary>
public class Skin
{
    public readonly DartList<Node> Joints = new();
    public readonly DartList<Matrix4> InverseBindMatrices = new();
    /// <summary>Lo que el dibujante guarda de este esqueleto.</summary>
    public System.IDisposable Drawn;

    /// <summary>
    /// La matriz de cada hueso en el mundo (12 números por hueso, por filas):
    /// su lugar × el inverso de su pose de reposo, medida desde [Origin].
    /// </summary>
    public virtual int WritePose(ref float[] rows)
    {
        // Desde el primer hueso y no desde el centro del planeta (a 12 500 u):
        // la placa redondea los pesos, y ese redondeo por 12 500 corría cada
        // vértice con más de un hueso (`criaturas.md` §4.6.1).
        Origin = default;
        foreach (var j in Joints)
            if (j != null) { var g = j.GlobalTransform.Storage; Origin = new(g[12], g[13], g[14]); break; }
        var n = (int)Joints.Length;
        if (rows == null || rows.Length < n * 12) rows = new float[n * 12];
        for (var j = 0; j < n; j++)
        {
            var node = Joints[j];
            if (node == null) { WriteRows(Identity, Identity, rows, j * 12, Origin); continue; }
            WriteRows(node.GlobalTransform.Storage, InverseBindMatrices[j].Storage, rows, j * 12, Origin);
        }
        return n;
    }

    /// <summary>Desde dónde están medidos los huesos de [WritePose].</summary>
    public System.Numerics.Vector3 Origin;

    static readonly float[] Identity = Matrix4.Identity().Storage;

    /// <summary>a × b (por columnas) escrito por filas.</summary>
    public static void WriteRows(float[] a, float[] b, float[] rows, int at, System.Numerics.Vector3 from = default)
    {
        for (var c = 0; c < 4; c++)
        {
            float x = b[c * 4], y = b[c * 4 + 1], z = b[c * 4 + 2], w = b[c * 4 + 3];
            for (var r = 0; r < 3; r++)
                rows[at + r * 4 + c] = a[r] * x + a[4 + r] * y + a[8 + r] * z + (a[12 + r] - from[r]) * w;
        }
    }
}
