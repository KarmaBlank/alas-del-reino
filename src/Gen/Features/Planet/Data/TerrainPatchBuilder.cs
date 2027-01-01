// Traducido de features/planet/data/terrain_patch_builder.dart.
#nullable disable
namespace Worldloom.Features.Planet.Data;


/// <summary>
/// Una malla como arreglos planos, sin nada del motor gráfico.
/// Así se puede generar en un isolate y probar con tests normales.
/// </summary>
public partial class MeshArraysOfTerrainPatchBuilder
{
    /// <summary>3 floats por vértice (x, y, z).</summary>
    public readonly float[] Positions;
    /// <summary>3 floats por vértice, unitarios.</summary>
    public readonly float[] Normals;
    /// <summary>4 floats por vértice (r, g, b, a), color lineal.</summary>
    public readonly float[] Colors;
    /// <summary>3 índices por triángulo, en sentido antihorario visto desde afuera.</summary>
    public readonly uint[] Indices;
    /// <summary>
    /// 2 floats por vértice, solo con `canopy`: x cuánto tapan las copas el
    /// suelo, y 10 + qué parte son pinos (el 10 marca que es terreno: las
    /// piezas de los puntos de interés usan el mismo material con su uv).
    /// </summary>
    public readonly float[] Uvs;
    /// <summary>
    /// Si [indices] son los de [terrainPatchIndices] sin hundidos: iguales
    /// para todo parche de esa resolución (se comparten en la GPU).
    /// </summary>
    public readonly bool SharedIndices;

    public MeshArraysOfTerrainPatchBuilder(float[] positions, float[] normals, float[] colors, uint[] indices, float[] uvs = null, bool sharedIndices = false)
    {
        this.Positions = positions;
        this.Normals = normals;
        this.Colors = colors;
        this.Indices = indices;
        this.Uvs = uvs;
        this.SharedIndices = sharedIndices;
    }

    public long VertexCount
    {
        get => D.DivInt(Positions.Length, 3);
    }

    public long TriangleCount
    {
        get => D.DivInt(Indices.Length, 3);
    }
}
public static partial class TerrainPatchBuilderLib
{
    /// <summary>Los de los parches enteros, uno por resolución: se leen, no se tocan.</summary>
    [System.ThreadStatic] static DartMap<long, uint[]> _wholeIndicesOwn; [System.ThreadStatic] static bool _wholeIndicesHas;
    public static DartMap<long, uint[]> _wholeIndices
    {
        get { if (!_wholeIndicesHas) { _wholeIndicesOwn = new DartMap<long, uint[]>(); _wholeIndicesHas = true; } return _wholeIndicesOwn; }
        set { _wholeIndicesOwn = value; _wholeIndicesHas = true; }
    }
    /// <summary>
    /// Color (lineal) de una boca vista de lejos: la roca en sombra del pozo
    /// (`cuevas_v2.md` §13.7.1).
    /// </summary>
    public static readonly (double, double, double) MouthColor = (0.045, 0.038, 0.032);
    /// <summary>Un campo de cuevas por semilla (uno por isolate).</summary>
    [System.ThreadStatic] static DartMap<long, CaveField> _fieldsOwn; [System.ThreadStatic] static bool _fieldsHas;
    public static DartMap<long, CaveField> _fields
    {
        get { if (!_fieldsHas) { _fieldsOwn = new DartMap<long, CaveField>(); _fieldsHas = true; } return _fieldsOwn; }
        set { _fieldsOwn = value; _fieldsHas = true; }
    }
    /// <summary>Media franja (en unidades de aire de [CaveField.air]) del borde suave.</summary>
    public const double MouthSoft = 0.3;
    [System.ThreadStatic] static DartMap<long, CaveGeology> _geologiesOwn; [System.ThreadStatic] static bool _geologiesHas;
    public static DartMap<long, CaveGeology> _geologies
    {
        get { if (!_geologiesHas) { _geologiesOwn = new DartMap<long, CaveGeology>(); _geologiesHas = true; } return _geologiesOwn; }
        set { _geologiesOwn = value; _geologiesHas = true; }
    }

    /// <summary>
    /// Construye la malla de un parche: una rejilla de `res × res` celdas sobre
    /// su trozo de cara, inflada a esfera y levantada con el relieve.
    ///
    /// - Las normales salen de los vecinos, incluido un anillo extra de
    ///   muestras fuera del borde: así dos parches vecinos calculan la misma
    ///   normal en su borde y la luz no marca costuras.
    /// - Alrededor del borde cuelga una "falda" (una pared corta hacia
    ///   adentro). Cuando un parche fino toca uno tosco, sus bordes no
    ///   coinciden exactamente y quedaría una rendija; la falda la tapa.
    ///
    /// [sinkChunks]: trozos de voxels (`picar.md` §5): los vértices con todo
    /// su alrededor dentro de esos trozos se hunden [VoxelGrid.sink] para que
    /// el terreno de alturas quede bajo los cubitos (y no tape los hoyos).
    ///
    /// [mouths]: pinta oscuras las bocas de las entradas de las cuevas de
    /// ruido ([CaveField], `cuevas_v2.md` §13.7.1). Solo en los parches del
    /// planeta: los trozos de picado traen la boca de verdad a menos de 90 u.
    ///
    /// [geology]: para la foto de la etapa 1 de `cuevas_v3.md` (§8): pinta
    /// los estratos y las fracturas de [CaveGeology] en el suelo, como cortes
    /// de color en una ladera. Solo detrás de `ALAS_GEOLOGIA=1`.
    ///
    /// [canopy]: la alfombra de copas (`scenery_v2.md` §19) en cada vértice,
    /// de la escenografía (este feature no la conoce: se la pasan).
    /// </summary>
    public static MeshArraysOfTerrainPatchBuilder BuildTerrainPatch(TerrainSampler sampler, PatchKey key, long res, DartSet<long> sinkChunks = null, bool mouths = false, bool geology = false, System.Func<Vector3, TerrainSample, double, (double Cover, double Pine)> canopy = null)
    {
        double radius = sampler.Config.Radius;
        double maxElevation = sampler.Config.MaxElevation;
        double step = key.Size / res;
        // Rejilla con borde: índices -1..res+1 → 0..res+2.
        long side = res + 3;
        double[] grid = new double[side * side * 3];
        // Vértices hundidos bajo los trozos re-mallados: [grid] guarda el suelo
        // natural (para normales y charcos: si no, los vecinos de lo hundido
        // salen con la normal torcida y se ven oscuros) y solo la posición baja.
        byte[] sunk = new byte[side * side];
        long vertexCount = (res + 1) * (res + 1);
        float[] colors = new float[(vertexCount + 4 * res) * 4];
        float[] uvs = (canopy is null) ? (float[])(null) : (float[])(new float[(vertexCount + 4 * res) * 2]);
        var d = new Vector3(default(Vector3.CtorZero));
        var at = new Vector3(default(Vector3.CtorZero));
        for (long j = -1; j <= res + 1; j++)
        {
            for (long i = -1; i <= res + 1; i++)
            {
                key.DirectionInto(key.U0 + i * step, key.V0 + j * step, d);
                bool inside = i >= 0 && j >= 0 && i <= res && j <= res;
                double e = default;
                if (inside)
                {
                    var s = sampler.Sample(d.X, d.Y, d.Z);
                    e = s.Elevation;
                    long c = (j * (res + 1) + i) * 4;
                    // La boca de una entrada de ruido (`cuevas_v2.md` §13.7.1): oscura
                    // desde lejos, antes de que lleguen los trozos de picado.
                    double hole = mouths ? TerrainPatchBuilderLib._mouthAt(sampler, radius, d.X, d.Y, d.Z, radius + s.Elevation * maxElevation) : 0.0;
                    double cr = s.Color.R;
                    double cg = s.Color.G;
                    double cb = s.Color.B;
                    if (geology)
                    {
                        double h = radius + s.Elevation * maxElevation;
                        _ = (cr, cg, cb) = TerrainPatchBuilderLib._geologyColor(sampler.Config.Seed, radius, d.X * h, d.Y * h, d.Z * h);
                    }
                    colors[c] = (float)(cr + (TerrainPatchBuilderLib.MouthColor.Item1 - cr) * hole);
                    colors[c + 1] = (float)(cg + (TerrainPatchBuilderLib.MouthColor.Item2 - cg) * hole);
                    colors[c + 2] = (float)(cb + (TerrainPatchBuilderLib.MouthColor.Item3 - cb) * hole);
                    colors[c + 3] = (float)(1.0);
                    if (uvs is not null)
                    {
                        double h = radius + e * maxElevation;
                        (double Cover, double Pine) cv = canopy(D.Also(at, o1_ => { o1_.SetValues(d.X * h, d.Y * h, d.Z * h); }), s, e * maxElevation);
                        long t = (j * (res + 1) + i) * 2;
                        uvs[t] = (float)(cv.Cover);
                        uvs[t + 1] = (float)(10L + cv.Pine);
                    }
                }
                else
                {
                    e = sampler.Elevation(d.X, d.Y, d.Z);
                }
                double r = radius + e * maxElevation;
                if ((sinkChunks is not null) && sinkChunks.IsNotEmpty && TerrainPatchBuilderLib._sunk(sinkChunks, key.Face, key.U0 + i * step, key.V0 + j * step, step))
                {
                    sunk[(j + 1) * side + i + 1] = (byte)(1L);
                }
                long g2 = ((j + 1) * side + i + 1) * 3;
                grid[g2] = d.X * r;
                grid[g2 + 1] = d.Y * r;
                grid[g2 + 2] = d.Z * r;
            }
        }
        long skirtVertices = 4 * res;
        float[] positions = new float[(vertexCount + skirtVertices) * 3];
        float[] normals = new float[(vertexCount + skirtVertices) * 3];
        long g(long i, long j)
        {
            return ((j + 1) * side + i + 1) * 3;
        }
        for (long j = 0; j <= res; j++)
        {
            for (long i = 0; i <= res; i++)
            {
                long v = (j * (res + 1) + i) * 3;
                long p = g(i, j);
                double k = ((long)sunk[(j + 1) * side + i + 1] == 1) ? 1L - (VoxelGrid.Sink / System.Math.Sqrt(grid[p] * grid[p] + grid[p + 1] * grid[p + 1] + grid[p + 2] * grid[p + 2])) : 1.0;
                positions[v] = (float)(grid[p] * k);
                positions[v + 1] = (float)(grid[p + 1] * k);
                positions[v + 2] = (float)(grid[p + 2] * k);
                // Diferencias centrales: (derecha − izquierda) × (arriba − abajo).
                long r = g(i + 1, j);
                long l = g(i - 1, j);
                long u = g(i, j + 1);
                long dn = g(i, j - 1);
                double ax = grid[r] - grid[l];
                double ay = grid[r + 1] - grid[l + 1];
                double az = grid[r + 2] - grid[l + 2];
                double bx = grid[u] - grid[dn];
                double by = grid[u + 1] - grid[dn + 1];
                double bz = grid[u + 2] - grid[dn + 2];
                double nx = ay * bz - az * by;
                double ny = az * bx - ax * bz;
                double nz = ax * by - ay * bx;
                double len = System.Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (len > 0L)
                {
                    nx /= len;
                    ny /= len;
                    nz /= len;
                }
                normals[v] = (float)(nx);
                normals[v + 1] = (float)(ny);
                normals[v + 2] = (float)(nz);
                // Charcos (`clima.md` §10.6): lo plano y hundido, en el alfa.
                double hAt(long q)
                {
                    return System.Math.Sqrt(grid[q] * grid[q] + grid[q + 1] * grid[q + 1] + grid[q + 2] * grid[q + 2]) - radius;
                }
                double h = hAt(p);
                double dip = (hAt(r) + hAt(l) + hAt(u) + hAt(dn)) * 0.25 - h;
                double px = grid[p];
                double py = grid[p + 1];
                double pz = grid[p + 2];
                double pl = h + radius;
                colors[(j * (res + 1) + i) * 4 + 3] = (float)(Puddles.Encode(Puddles.Mask(dip: dip, cell: step * radius, flatness: (nx * px + ny * py + nz * pz) / pl, height: h, x: px, y: py, z: pz, seed: sampler.Config.Seed)));
                // Hundido bajo un trozo picado: alfa 0, el shader no lo dibuja
                // (`cuevas_v2.md` §5).
                if ((long)sunk[(j + 1) * side + i + 1] == 1)
                {
                    colors[(j * (res + 1) + i) * 4 + 3] = (float)(0.0);
                }
            }
        }
        // Sin los triángulos que tocan un vértice hundido: caen dentro de los
        // trozos de voxels (todo el alrededor del hundido lo está), que dibujan
        // su suelo. Con el alfa a medias asomaban como láminas verdes dentro de
        // las bocas grandes de las laderas (el suelo de arriba, hundido 12 u,
        // quedaba en el aire del arco; `cuevas_v2.md` §4).
        bool anySunk = false;
        for (long k = 0; k < sunk.Length && (!anySunk); k++)
        {
            anySunk = (long)sunk[k] == 1;
        }
        uint[] indices = TerrainPatchBuilderLib.TerrainPatchIndices(res, sunk: anySunk ? (System.Func<long, long, bool>)((long i, long j) => (long)sunk[(j + 1) * side + i + 1] == 1) : (System.Func<long, long, bool>)(null));
        // Falda: el contorno del parche, recorrido en orden, con una copia de
        // cada vértice hundida hacia el centro del planeta.
        var ring = TerrainPatchBuilderLib._ring(res);
        double depth = System.Math.Max(0.6, step * radius * 2.5);
        for (long k = 0; k < ring.Length; k++)
        {
            long src = ring[k];
            long dst = vertexCount + k;
            double x = (double)positions[src * 3];
            double y = (double)positions[src * 3 + 1];
            double z = (double)positions[src * 3 + 2];
            double scale = 1L - (depth / System.Math.Sqrt(x * x + y * y + z * z));
            for (long c = 0; c < 3; c++)
            {
                positions[dst * 3 + c] = (float)((double)positions[src * 3 + c] * scale);
                normals[dst * 3 + c] = (float)((double)normals[src * 3 + c]);
            }
            for (long c = 0; c < 4; c++)
            {
                colors[dst * 4 + c] = (float)((double)colors[src * 4 + c]);
            }
            if (uvs is not null)
            {
                uvs[dst * 2] = (float)((double)uvs[src * 2]);
                uvs[dst * 2 + 1] = (float)((double)uvs[src * 2 + 1]);
            }
        }
        if (anySunk)
        {
            var rim = TerrainPatchBuilderLib.SinkRim(res, (long i, long j) => (long)sunk[(j + 1) * side + i + 1] == 1);
            if (rim.IsNotEmpty)
            {
                return TerrainPatchBuilderLib._withRim(positions, normals, colors, uvs, indices, rim, TerrainPatchBuilderLib.SinkRimDepth(step * radius));
            }
        }
        return new MeshArraysOfTerrainPatchBuilder(positions: positions, normals: normals, colors: colors, indices: indices, uvs: uvs, sharedIndices: !anySunk);
    }

    /// <summary>
    /// Cuánto baja la falda del borde de lo hundido con celdas de [cell] u: lo
    /// que puede separarse el suelo de esa resolución del de los trozos de
    /// voxels (`cuevas_v2.md` §13.12).
    /// </summary>
    public static double SinkRimDepth(double cell)
    {
        return System.Math.Min(3.0, 0.1 + 0.25 * cell);
    }

    /// <summary>
    /// Las aristas (de a pares de vértices) donde termina lo dibujado junto a
    /// los triángulos que se sacan por tocar un vértice hundido, en el orden
    /// del triángulo que sí se dibuja.
    /// </summary>
    public static DartList<long> SinkRim(long res, System.Func<long, long, bool> sunk)
    {
        DartList<long> @out = new DartList<long>();
        long v(long i, long j)
        {
            return j * (res + 1) + i;
        }
        bool low(long i, long j)
        {
            return i >= 0 && j >= 0 && i < res && j < res && (sunk(i, j) || sunk(i + 1, j) || sunk(i, j + 1));
        }
        bool high(long i, long j)
        {
            return i >= 0 && j >= 0 && i < res && j < res && (sunk(i + 1, j) || sunk(i + 1, j + 1) || sunk(i, j + 1));
        }
        for (long j = 0; j < res; j++)
        {
            for (long i = 0; i < res; i++)
            {
                bool a = low(i, j);
                bool b = high(i, j);
                if (!a)
                {
                    if (high(i, j - 1))
                    {
                        @out.AddAll(DartList<long>.Of(new long[] { v(i, j), v(i + 1, j) }));
                    }
                    if (b)
                    {
                        @out.AddAll(DartList<long>.Of(new long[] { v(i + 1, j), v(i, j + 1) }));
                    }
                    if (high(i - 1, j))
                    {
                        @out.AddAll(DartList<long>.Of(new long[] { v(i, j + 1), v(i, j) }));
                    }
                }
                if (!b)
                {
                    if (low(i + 1, j))
                    {
                        @out.AddAll(DartList<long>.Of(new long[] { v(i + 1, j), v(i + 1, j + 1) }));
                    }
                    if (low(i, j + 1))
                    {
                        @out.AddAll(DartList<long>.Of(new long[] { v(i + 1, j + 1), v(i, j + 1) }));
                    }
                    if (a)
                    {
                        @out.AddAll(DartList<long>.Of(new long[] { v(i, j + 1), v(i + 1, j) }));
                    }
                }
            }
        }
        return @out;
    }

    /// <summary>
    /// La malla con una falda de [depth] u colgando de las aristas [rim]: sin
    /// ella, mirando de costado se veía por debajo del suelo.
    /// </summary>
    public static MeshArraysOfTerrainPatchBuilder _withRim(float[] positions, float[] normals, float[] colors, float[] uvs, uint[] indices, DartList<long> rim, double depth)
    {
        long first = D.DivInt(positions.Length, 3);
        var low = new DartMap<long, long>();
        foreach (long v in rim)
        {
            low.PutIfAbsent(v, () => first + low.Length);
        }
        float[] grow(float[] a, long n2)
        {
            float[] b = new float[a.Length + low.Length * n2];
            b.SetAll(0L, a);
            foreach (var e in low.Entries)
            {
                for (long c = 0; c < n2; c++)
                {
                    b[D.L(e.Value) * n2 + c] = (float)((double)a[D.L(e.Key) * n2 + c]);
                }
            }
            return b;
        }
        float[] pos = grow(positions, 3L);
        foreach (long e in low.Values)
        {
            double x = (double)pos[e * 3];
            double y = (double)pos[e * 3 + 1];
            double z = (double)pos[e * 3 + 2];
            double k = 1L - (depth / System.Math.Sqrt(x * x + y * y + z * z));
            pos[e * 3] = (float)(x * k);
            pos[e * 3 + 1] = (float)(y * k);
            pos[e * 3 + 2] = (float)(z * k);
        }
        uint[] idx = new uint[indices.Length + rim.Length * 3];
        idx.SetAll(0L, indices);
        long n = indices.Length;
        for (long k = 0; k < rim.Length; k += 2L)
        {
            long a = rim[k];
            long b = rim[k + 1];
            long la = low.Get(a).Value;
            long lb = low.Get(b).Value;
            // De cara a lo hundido.
            foreach (long v in DartList<long>.Of(new long[] { a, la, b, b, la, lb }))
            {
                idx[n++] = (uint)(v);
            }
        }
        return new MeshArraysOfTerrainPatchBuilder(positions: pos, normals: grow(normals, 3L), colors: grow(colors, 4L), indices: idx, uvs: (uvs is null) ? (float[])(null) : (float[])(grow(uvs, 2L)), sharedIndices: false);
    }

    /// <summary>El contorno de un parche de [res] celdas por lado, en orden.</summary>
    public static DartList<long> _ring(long res)
    {
        return D.Build(new DartList<long>(), l2_ =>
        {
            for (long i = 0; i < res; i++)
            {
                l2_.Add(i);
            }
            for (long j = 0; j < res; j++)
            {
                l2_.Add(j * (res + 1) + res);
            }
            for (long i = res; i > 0; i--)
            {
                l2_.Add(res * (res + 1) + i);
            }
            for (long j = res; j > 0; j--)
            {
                l2_.Add(j * (res + 1));
            }
        });
    }

    /// <summary>
    /// Los índices de un parche de [res] celdas por lado: dos triángulos por
    /// celda y la falda (sus vértices van después de los `(res + 1)²` de la
    /// rejilla). Con [sunk], sin los triángulos que tocan un vértice hundido:
    /// caen dentro de los trozos de voxels (todo el alrededor del hundido lo
    /// está), que dibujan su suelo. Con el alfa a medias asomaban como
    /// láminas verdes dentro de las bocas grandes de las laderas (el suelo de
    /// arriba, hundido 12 u, quedaba en el aire del arco; `cuevas_v2.md` §4).
    ///
    /// Sin [sunk] son iguales para todos los parches de esa resolución: el
    /// terreno comparte un solo buffer (`rendimiento.md` §7.4).
    /// </summary>
    public static uint[] TerrainPatchIndices(long res, System.Func<long, long, bool> sunk = null)
    {
        if (sunk is null)
        {
            return (TerrainPatchBuilderLib._wholeIndices[res] ??= TerrainPatchBuilderLib._patchIndices(res, null));
        }
        return TerrainPatchBuilderLib._patchIndices(res, sunk);
    }

    public static uint[] _patchIndices(long res, System.Func<long, long, bool> sunk)
    {
        bool s(long i, long j)
        {
            return (sunk is not null) && sunk(i, j);
        }
        uint[] indices = new uint[res * res * 6 + res * 4 * 12];
        long n = 0;
        void tri(long a, long b, long c)
        {
            indices[n++] = (uint)(a);
            indices[n++] = (uint)(b);
            indices[n++] = (uint)(c);
        }
        for (long j = 0; j < res; j++)
        {
            for (long i = 0; i < res; i++)
            {
                long v00 = j * (res + 1) + i;
                long v10 = v00 + 1;
                long v01 = v00 + res + 1;
                long v11 = v01 + 1;
                if ((!s(i, j)) && (!s(i + 1, j)) && (!s(i, j + 1)))
                {
                    tri(v00, v10, v01);
                }
                if ((!s(i + 1, j)) && (!s(i + 1, j + 1)) && (!s(i, j + 1)))
                {
                    tri(v10, v11, v01);
                }
            }
        }
        var ring = TerrainPatchBuilderLib._ring(res);
        long vertexCount = (res + 1) * (res + 1);
        for (long k = 0; k < ring.Length; k++)
        {
            long a = ring[k];
            long b = ring[D.Mod((k + 1), ring.Length)];
            long sa = vertexCount + k;
            long sb = vertexCount + (D.Mod((k + 1), ring.Length));
            // Las dos caras de la pared, para que se vea desde cualquier lado.
            tri(a, b, sa);
            tri(b, sb, sa);
            tri(a, sa, b);
            tri(b, sa, sb);
        }
        return (n == indices.Length) ? indices : indices.Sublist(0L, n);
    }

    /// <summary>
    /// Si el vértice (u, v) y sus 8 vecinos a [step] caen en [chunks]: así
    /// ningún triángulo hundido asoma fuera de los trozos de voxels.
    /// </summary>
    public static bool _sunk(DartSet<long> chunks, long face, double u, double v, double step)
    {
        for (long dj = -1; dj <= 1; dj++)
        {
            for (long di = -1; di <= 1; di++)
            {
                if (!chunks.Contains(VoxelGrid.ChunkAtUv(face, u + di * step, v + dj * step)))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>
    /// Cuánto de boca hay en el vértice de dirección (x, y, z) con el suelo
    /// a [ground]: 1 donde el ruido abre el suelo, 0 lejos de toda entrada.
    /// </summary>
    public static double _mouthAt(TerrainSampler sampler, double sea, double x, double y, double z, double ground)
    {
        // Con `ALAS_CUEVAS_V3=1`, las bocas de la red (`cuevas_v3.md` §5.2).
        var @field = (TerrainPatchBuilderLib._fields[sampler.Config.Seed * 8 + sampler.Config.Terrain] ??= CaveV3SwitchLib.CaveFieldOf(sampler.Config, new DigBase(sampler)));
        if (ground < sea + CaveField.EntranceGround)
        {
            return 0.0;
        }
        if (@field.EntrancesNear(x * ground, y * ground, z * ground).IsEmpty)
        {
            return 0.0;
        }
        // Un poco bajo el suelo (como el corte del pasto): aire es hueco.
        double r = ground - 0.6;
        double a = @field.Air(x * r, y * r, z * r, ground);
        double t = D.Clamp((double)((a + TerrainPatchBuilderLib.MouthSoft) / (2L * TerrainPatchBuilderLib.MouthSoft)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    /// <summary>
    /// El color de la foto de geología (`cuevas_v3.md` §8, etapa 1): estrato
    /// duro claro (caliza), blando ocre, el borde entre estratos oscuro y las
    /// fracturas casi negras. Lineal.
    /// </summary>
    public static (double, double, double) _geologyColor(long seed, double sea, double x, double y, double z)
    {
        var g = (TerrainPatchBuilderLib._geologies[seed] ??= new CaveGeology(seed, sea));
        (double Along, bool Hard, long Layer, double Thickness) st = g.StratumAt(x, y, z);
        var (r, gr, b) = st.Hard ? (0.62, 0.57, 0.47) : (0.33, 0.22, 0.12);
        // Un poco de variación por estrato para que se lean los vecinos iguales.
        double v = 0.9 + 0.2 * ((double)(D.Mod((st.Layer * 37), 11)) / 10);
        r *= v;
        gr *= v;
        b *= v;
        // El plano entre estratos.
        double edge = System.Math.Min(st.Along, 1L - st.Along) * st.Thickness;
        double e = (1L - D.Clamp((double)(edge / 0.35), 0.0, 1.0)) * 0.6;
        // Las fracturas.
        double fd = g.FractureAt(x, y, z).Distance;
        double f = 1L - D.Clamp((double)((fd - 0.3) / 0.6), 0.0, 1.0);
        double k = System.Math.Max(e, f * 0.9);
        return (r * (1L - k) + 0.03 * k, gr * (1L - k) + 0.025 * k, b * (1L - k) + 0.02 * k);
    }
}
