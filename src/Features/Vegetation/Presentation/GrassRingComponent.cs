#nullable disable
namespace Worldloom.Features.Vegetation.Presentation;

/// <summary>
/// Un anillo de hierba: sus teselas viven empaquetadas en [GrassRingStore] y
/// a la placa van solo las que se ven.
///
/// Cada mata desaparece a una distancia según su rango, pero la placa la
/// calcula igual aunque mida cero. Por eso el anillo se dibuja en [Cuts]
/// partes, cada una con la malla sin las matas de rango más alto: a cada
/// tesela le toca la que tiene justo las que a esa distancia se ven. Lo mismo
/// con lo ralo del suelo: donde crece la mitad de las matas va la malla sin
/// las que ahí no crecen ([Thins]).
/// </summary>
public sealed class GrassRingComponent : InstancedMeshComponent
{
    /// <summary>En cuántas partes se dibuja un anillo.</summary>
    public const int Cuts = 12;
    /// <summary>En cuántas mallas según lo tupido del suelo.</summary>
    public const int Thins = 6;
    const int Parts = Cuts * Thins;

    public readonly GrassRingStore Store;
    readonly GrassCutComponent[] _others = new GrassCutComponent[Parts - 1];
    /// <summary>Hasta qué rango trae matas cada parte, de más a menos.</summary>
    readonly float[] _ranks = new float[Cuts];

    public GrassRingComponent(GrassRingStore store, MeshGeometry geometry, Material material)
        : this(store, geometry, material, OneSided(geometry.Indices)) { }

    GrassRingComponent(GrassRingStore store, MeshGeometry geometry, Material material, int[] faces)
        : base(new InstancedMesh(geometry: Part(geometry, faces, 1, 1), material: material))
    {
        Store = store;
        var top = 0f;
        for (var i = 1; i < geometry.TexCoords.Length; i += 2) top = System.Math.Max(top, geometry.TexCoords[i]);
        for (var c = 0; c < Cuts; c++) _ranks[c] = c == 0 ? 1 : top * (Cuts - c) / Cuts;
        for (var c = 1; c < Parts; c++)
            _others[c - 1] = new GrassCutComponent(this, c, new InstancedMesh(geometry: Part(geometry, faces, _ranks[c % Cuts], Grows(c / Cuts)), material: material));
    }

    /// <summary>
    /// Las hojas vienen con cada triángulo dos veces, una por lado (el motor
    /// de antes le quitaba el sol a la cara de atrás). El material de ahora
    /// dibuja los dos lados igual: con una vez alcanza.
    /// </summary>
    static int[] OneSided(int[] faces)
    {
        var seen = new HashSet<(int, int, int)>();
        var to = new List<int>(faces.Length / 2);
        for (var i = 0; i + 2 < faces.Length; i += 3)
        {
            int a = faces[i], b = faces[i + 1], c = faces[i + 2];
            int low = System.Math.Min(a, System.Math.Min(b, c)), high = System.Math.Max(a, System.Math.Max(b, c));
            if (seen.Add((low, a + b + c - low - high, high))) to.AddRange([a, b, c]);
        }
        return [.. to];
    }

    /// <summary>Hasta qué densidad del suelo sirve la malla número [thin].</summary>
    static float Grows(int thin) => (Thins - thin) / (float)Thins;

    /// <summary>
    /// Qué malla le toca a un suelo de esta [density]: la más chica que trae
    /// todas las matas que ahí crecen.
    /// </summary>
    public static int ThinFor(double density) =>
        System.Math.Clamp((int)System.Math.Floor((1 - density) * Thins + 1e-6), 0, Thins - 1);

    /// <summary>La malla con las matas de rango hasta [rank] que crecen con densidad [grows].</summary>
    static MeshGeometry Part(MeshGeometry g, int[] faces, float rank, float grows)
    {
        var to = new List<int>(faces.Length);
        var place = new Dictionary<int, int>();
        var from = new List<int>();
        for (var i = 0; i < faces.Length; i++)
        {
            var v = faces[i];
            if (g.TexCoords[v * 2 + 1] > rank || g.Normals[v * 3 + 2] > grows) continue;
            if (!place.TryGetValue(v, out var at)) { place[v] = at = from.Count; from.Add(v); }
            to.Add(at);
        }
        float[] Pick(float[] a, int n)
        {
            if (a == null) return null;
            var r = new float[from.Count * n];
            for (var i = 0; i < from.Count; i++) System.Array.Copy(a, from[i] * n, r, i * n, n);
            return r;
        }
        return MeshGeometry.FromArrays(Pick(g.Positions, 3), Pick(g.Normals, 3), Pick(g.TexCoords, 2), Pick(g.TexCoords1, 2),
            Pick(g.Colors, 4), Pick(g.Tangents, 4), DartList<long>.Of(System.Linq.Enumerable.Select(to, x => (long)x)), bounds: g.LocalBounds);
    }

    /// <summary>
    /// El rango más alto que todavía se ve a [distance] u del viajero (la
    /// vuelta de `FadeLimit` en `grass_tiles.gdshader`); menos de 0, ninguno.
    /// </summary>
    public static double RankAt(double distance, double reach, double farEnd)
    {
        var l = distance / System.Math.Max(reach, 1e-3);
        if (l <= 8) return 1;
        if (l <= 15) return 0.45 + (15 - l) / 7 * 0.55;
        if (l <= 35) return 0.2 + (35 - l) / 20 * 0.25;
        return l < farEnd ? (farEnd - l) / (farEnd - 35) * 0.2 : -1;
    }

    public override void OnMount()
    {
        base.OnMount();
        foreach (var o in _others) { o.Node = Node; o.OnMount(); }
    }

    public override void OnUnmount()
    {
        base.OnUnmount();
        foreach (var o in _others) o.OnUnmount();
    }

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
    (float X, float Y, float Z) _player;
    double _reach;
    readonly List<int>[] _chosen = [.. System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, Parts), _ => new List<int>())];
    /// <summary>Sube cada vez que se vuelve a repartir.</summary>
    long _turn;
    readonly long[] _written = new long[Parts];

    /// <summary>Qué teselas se ven, y con cuál de las partes.</summary>
    void Choose(double[] planes)
    {
        var material = (PreprocessedMaterial)InstancedMesh.Material;
        var player = material.Parameters.Get3("player");
        var reach = material.Parameters.GetFloat("reach");
        if (_version == Store.Version && player == _player && reach == _reach && System.MemoryExtensions.SequenceEqual<double>(planes, _planes)) return;
        (_version, _player, _reach, _planes) = (Store.Version, player, reach, (double[])planes.Clone());
        _turn++;
        var farEnd = material.Parameters.GetFloat("far_end");
        foreach (var c in _chosen) c.Clear();
        var n = (int)Store.Length;
        if (_seen.Length < n) _seen = new int[n * 2];
        var seen = (int)GrassRingStore.Cut(Store.Bounds, n, planes, _seen);
        const int floats = (int)GrassRingStore.RecordFloats;
        for (var i = 0; i < seen; i++)
        {
            var r = System.MemoryExtensions.AsSpan(Store.AllRecords, _seen[i] * floats, floats);
            var rank = RankAt(Nearest(r, player), reach, farEnd);
            if (rank < 0) continue;
            var cut = 0;
            while (cut + 1 < Cuts && _ranks[cut + 1] >= rank) cut++;
            // La densidad va en la fracción; la parte entera es lo abierto por las cuevas.
            var density = r[29] - System.Math.Floor(r[29]);
            _chosen[cut + Cuts * ThinFor(density)].Add(_seen[i]);
        }
    }

    /// <summary>
    /// Lo más cerca que puede estar del viajero la raíz de una mata de la
    /// tesela: su centro menos lo que mide, con sus nueve alturas.
    /// </summary>
    static double Nearest(System.ReadOnlySpan<float> r, (float X, float Y, float Z) p)
    {
        float x = r[12] + r[0] + r[8] - p.X, y = r[13] + r[1] + r[9] - p.Y, z = r[14] + r[2] + r[10] - p.Z;
        var tall = 0f;
        for (var i = 20; i < 29; i++) tall = System.Math.Max(tall, System.Math.Abs(r[i]));
        // Los lados son casi perpendiculares; el 0,1 cubre lo que falta.
        var half = System.Math.Sqrt(r[0] * r[0] + r[1] * r[1] + r[2] * r[2] + r[8] * r[8] + r[9] * r[9] + r[10] * r[10]) * 1.1;
        return System.Math.Sqrt(x * x + y * y + z * z) - half - tall;
    }

    internal int Write(int cut, double[] planes, ref float[] buffer, out bool same)
    {
        Choose(planes);
        var who = _chosen[cut];
        same = _written[cut] == _turn;
        if (same) return who.Count;
        _written[cut] = _turn;
        var need = who.Count * InstancePack.Floats;
        if (buffer == null || buffer.Length < need) buffer = new float[System.Math.Max(need, 64 * InstancePack.Floats) * 3 / 2];
        var full = ((PreprocessedMaterial)InstancedMesh.Material).Info.FullRow;
        const int floats = (int)GrassRingStore.RecordFloats;
        for (var i = 0; i < who.Count; i++)
        {
            var r = System.MemoryExtensions.AsSpan(Store.AllRecords, who[i] * floats, floats);
            InstancePack.WriteTinted(r[..16], r.Slice(16, 4), r[20..], full, System.MemoryExtensions.AsSpan(buffer, i * InstancePack.Floats, InstancePack.Floats));
        }
        return who.Count;
    }

    public override int WriteVisible(double[] planes, ref float[] buffer, out bool same) => Write(0, planes, ref buffer, out same);
}

/// <summary>Otra de las partes en que se dibuja un anillo.</summary>
sealed class GrassCutComponent(GrassRingComponent ring, int cut, InstancedMesh mesh) : InstancedMeshComponent(mesh)
{
    public override int WriteVisible(double[] planes, ref float[] buffer, out bool same) => ring.Write(cut, planes, ref buffer, out same);
}
