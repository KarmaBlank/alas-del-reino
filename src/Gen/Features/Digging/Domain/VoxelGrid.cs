// Traducido de features/digging/domain/voxel_grid.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// La rejilla de voxels del planeta (`picar.md` §2): cada cara del cubo
/// (la misma proyección «spherify» que los parches del terreno,
/// `terrain_lod.dart`) partida en [cells] × [cells] columnas, y cada
/// columna en capas de [layer] u de radio. Con radio 12 500 la columna
/// mide ~0,15 u: el viajero (~0,5 u) mide unos 3 cubitos.
///
/// Las columnas se agrupan en trozos de [chunk] × [chunk] (~2,4 u): un
/// trozo se vuelve voxels (se dibuja con cubitos y el terreno de alturas
/// se hunde debajo) cuando alguien lo pica o pone algo cerca.
///
/// Un cubito se nombra con una clave entera estable (cara, columna, capa)
/// igual en todas las PCs: es lo único que se guarda y se comparte.
/// Dart puro.
/// </summary>
public static partial class VoxelGrid
{
    /// <summary>Columnas por lado de una cara (2^17).</summary>
    public const long Cells = 131072;
    /// <summary>Columnas por lado de un trozo.</summary>
    public const long Chunk = 16;
    /// <summary>Trozos por lado de una cara.</summary>
    public static readonly long Chunks = D.DivInt(Cells, Chunk);
    /// <summary>Alto de una capa (u).</summary>
    public const double Layer = 0.15;
    /// <summary>Capa más baja que se puede nombrar (bajo el mar) y cuántas hay.</summary>
    public const long MinLayer = -1024;
    public const long LayerCount = 4096;
    /// <summary>
    /// Capas que se hunde el terreno de alturas bajo un trozo picado (12 u,
    /// lo que era la roca dura de `picar.md` §3.1). La roca dura ahora está
    /// a 80 u (`cuevas_v2.md` §2, [DigOps.maxDepth]); el hundido no baja
    /// más: las cuevas de ruido empiezan a 14 u y así nunca lo ven.
    /// </summary>
    public const long MaxDepth = 80;
    /// <summary>Cuánto se hunde el terreno de alturas bajo un trozo de voxels (u).</summary>
    public const double Sink = 12.299999999999999;
    /// <summary>Capas por sección: un trozo de 16 × 16 columnas × 64 capas (9,6 u).</summary>
    public const long SectionLayers = 64;
    /// <summary>Ancho de una columna en coordenadas de cara (−1..1).</summary>
    public const double CellSize = 0.0000152587890625;
    public static readonly double[] _uvOut = new double[2L];
    /// <summary>Lo que deja [_project]: la parte en `a` y en `b`.</summary>
    [System.ThreadStatic] static double[] _uvTmpOwn; [System.ThreadStatic] static bool _uvTmpHas;
    public static double[] _uvTmp
    {
        get { if (!_uvTmpHas) { _uvTmpOwn = new double[2L]; _uvTmpHas = true; } return _uvTmpOwn; }
        set { _uvTmpOwn = value; _uvTmpHas = true; }
    }
    [System.ThreadStatic] static float[] _uvDirOwn; [System.ThreadStatic] static bool _uvDirHas;
    public static float[] _uvDir
    {
        get { if (!_uvDirHas) { _uvDirOwn = new float[3L]; _uvDirHas = true; } return _uvDirOwn; }
        set { _uvDirOwn = value; _uvDirHas = true; }
    }

    /// <summary>La sección que contiene la capa [l].</summary>
    public static long SectionOfLayer(long l)
    {
        return D.Floor(((double)l / SectionLayers));
    }

    /// <summary>Clave de la sección [s] del trozo [chunk] (s de −16 a 47).</summary>
    public static long SectionKey(long chunk, long s)
    {
        return (D.Shl((s + 32), 29)) | chunk;
    }

    public static long ChunkOfSection(long key)
    {
        return key & ((D.Shl(1L, 29)) - 1L);
    }

    public static long SectionIndex(long key)
    {
        return (D.Shr(key, 29)) - 32;
    }

    /// <summary>Clave de la columna (cara, i, j).</summary>
    public static long ColumnKey(long face, long i, long j)
    {
        return ((D.Shl(face, 34)) | (D.Shl(i, 17))) | j;
    }

    public static long FaceOfColumn(long c)
    {
        return D.Shr(c, 34);
    }

    public static long IOf(long c)
    {
        return (D.Shr(c, 17)) & (Cells - 1);
    }

    public static long JOf(long c)
    {
        return c & (Cells - 1);
    }

    /// <summary>Clave del cubito: columna y capa.</summary>
    public static long CellKey(long column, long layerIndex)
    {
        return (D.Shl(column, 12)) | (layerIndex - MinLayer);
    }

    public static long ColumnOf(long cell)
    {
        return D.Shr(cell, 12);
    }

    public static long LayerOf(long cell)
    {
        return (cell & (LayerCount - 1)) + MinLayer;
    }

    /// <summary>Clave del trozo (cara, ci, cj).</summary>
    public static long ChunkKey(long face, long ci, long cj)
    {
        return ((D.Shl(face, 26)) | (D.Shl(ci, 13))) | cj;
    }

    public static long ChunkOfColumn(long c)
    {
        return ChunkKey(FaceOfColumn(c), D.DivInt(IOf(c), Chunk), D.DivInt(JOf(c), Chunk));
    }

    public static long FaceOfChunk(long k)
    {
        return D.Shr(k, 26);
    }

    public static long CiOf(long k)
    {
        return (D.Shr(k, 13)) & (Chunks - 1);
    }

    public static long CjOf(long k)
    {
        return k & (Chunks - 1);
    }

    /// <summary>El trozo que contiene el punto (u, v) de la cara [face].</summary>
    public static long ChunkAtUv(long face, double u, double v)
    {
        long ci = D.Floor((((u + 1L) / 2L) * Chunks));
        long cj = D.Floor((((v + 1L) / 2L) * Chunks));
        if (ci < 0)
        {
            ci = 0L;
        }
        if (ci > Chunks - 1)
        {
            ci = Chunks - 1;
        }
        if (cj < 0)
        {
            cj = 0L;
        }
        if (cj > Chunks - 1)
        {
            cj = Chunks - 1;
        }
        return ChunkKey(face, ci, cj);
    }

    /// <summary>Coordenada de cara del borde [i] (0..cells).</summary>
    public static double Edge(long i)
    {
        return (-1L) + i * CellSize;
    }

    /// <summary>Dirección unitaria del punto (u, v) de la cara [face].</summary>
    public static Vector3 Direction(long face, double u, double v)
    {
        (Vector3 A, Vector3 B, Vector3 N) f = TerrainLodLib.CubeFaces[face];
        return TerrainLodLib.CubeToSphere(f.N.X + u * f.A.X + v * f.B.X, f.N.Y + u * f.A.Y + v * f.B.Y, f.N.Z + u * f.A.Z + v * f.B.Z);
    }

    /// <summary>Centro de la columna [c] (dirección unitaria).</summary>
    public static Vector3 ColumnDirection(long c)
    {
        return Direction(FaceOfColumn(c), Edge(IOf(c)) + (CellSize / 2L), Edge(JOf(c)) + (CellSize / 2L));
    }

    /// <summary>Radio del fondo de la capa [l] con el planeta de radio [radius].</summary>
    public static double LayerBottom(double radius, long l)
    {
        return radius + l * Layer;
    }

    /// <summary>La capa que contiene el radio [r].</summary>
    public static long LayerAt(double radius, double r)
    {
        return D.Clamp(D.Floor(((r - radius) / Layer)), MinLayer, MinLayer + LayerCount - 1);
    }

    /// <summary>
    /// Capa de la superficie natural: la última sólida (su tapa queda en
    /// el suelo o hasta una capa encima, nunca debajo).
    /// </summary>
    public static long NaturalTop(double radius, double groundRadius)
    {
        return LayerAt(radius, groundRadius);
    }

    /// <summary>
    /// La cara y las coordenadas (u, v) de la dirección [d]: la inversa de
    /// [direction] (Newton sobre la proyección, 3 pasos bastan).
    ///
    /// Sin crear vectores: se llama miles de veces por sección mallada y la
    /// basura frena a todos los hilos (`rendimiento.md` §10.13). Los puntos
    /// intermedios pasan por float32 ([_uvTmp]), como en un [Vector3].
    /// </summary>
    public static (long Face, double U, double V) FaceUv(Vector3 d)
    {
        long face = FaceUvInto(d, _uvOut);
        return (Face: face, U: _uvOut[0], V: _uvOut[1]);
    }

    /// <summary>[faceUv] sin crear nada: devuelve la cara y deja (u, v) en [out].</summary>
    public static long FaceUvInto(Vector3 d, double[] @out)
    {
        double ax = System.Math.Abs(d.X);
        double ay = System.Math.Abs(d.Y);
        double az = System.Math.Abs(d.Z);
        long face = default;
        if (ax >= ay && ax >= az)
        {
            face = (d.X > 0L) ? 0L : 1L;
        }
        else if (ay >= az)
        {
            face = (d.Y > 0L) ? 2L : 3L;
        }
        else
        {
            face = (d.Z > 0L) ? 4L : 5L;
        }
        (Vector3 A, Vector3 B, Vector3 N) f = TerrainLodLib.CubeFaces[face];
        double dn = d.Dot(f.N);
        // Primera aproximación: proyección gnomónica.
        double da = d.Dot(f.A);
        double db = d.Dot(f.B);
        double u = _unit(da / dn);
        double v = _unit(db / dn);
        const double h = 0.000001;
        for (long k = 0; k < 4; k++)
        {
            _project(f, u, v);
            double pa = _uvTmp[0];
            double pb = _uvTmp[1];
            double eu = pa - da;
            double ev = pb - db;
            if (System.Math.Abs(eu) < 1e-12 && System.Math.Abs(ev) < 1e-12)
            {
                break;
            }
            _project(f, u + h, v);
            double a11 = (_uvTmp[0] - pa) / h;
            double a21 = (_uvTmp[1] - pb) / h;
            _project(f, u, v + h);
            double a12 = (_uvTmp[0] - pa) / h;
            double a22 = (_uvTmp[1] - pb) / h;
            double det = a11 * a22 - a12 * a21;
            if (System.Math.Abs(det) < 1e-15)
            {
                break;
            }
            u -= (eu * a22 - ev * a12) / det;
            v -= (ev * a11 - eu * a21) / det;
            u = _unit(u);
            v = _unit(v);
        }
        @out[0] = u;
        @out[1] = v;
        return face;
    }

    public static double _unit(double x)
    {
        return (x < (-1.0)) ? -1.0 : ((x > 1.0) ? 1.0 : x);
    }

    /// <summary>La dirección de (u, v) ([direction]), proyectada en los ejes de [f].</summary>
    public static void _project((Vector3 A, Vector3 B, Vector3 N) f, double u, double v)
    {
        double x = f.N.X + u * f.A.X + v * f.B.X;
        double y = f.N.Y + u * f.A.Y + v * f.B.Y;
        double z = f.N.Z + u * f.A.Z + v * f.B.Z;
        double x2 = x * x;
        double y2 = y * y;
        double z2 = z * z;
        _uvDir[0] = (float)(x * System.Math.Sqrt(1L - (y2 / 2L) - (z2 / 2L) + ((y2 * z2) / 3L)));
        _uvDir[1] = (float)(y * System.Math.Sqrt(1L - (z2 / 2L) - (x2 / 2L) + ((z2 * x2) / 3L)));
        _uvDir[2] = (float)(z * System.Math.Sqrt(1L - (x2 / 2L) - (y2 / 2L) + ((x2 * y2) / 3L)));
        double px = (double)_uvDir[0];
        double py = (double)_uvDir[1];
        double pz = (double)_uvDir[2];
        _uvTmp[0] = px * f.A.X + py * f.A.Y + pz * f.A.Z;
        _uvTmp[1] = px * f.B.X + py * f.B.Y + pz * f.B.Z;
    }

    /// <summary>La columna de la dirección [d].</summary>
    public static long ColumnAt(Vector3 d)
    {
        (long Face, double U, double V) f = FaceUv(d);
        long i = D.Clamp((D.Floor(((f.U + 1L) / CellSize))), 0L, Cells - 1);
        long j = D.Clamp((D.Floor(((f.V + 1L) / CellSize))), 0L, Cells - 1);
        return ColumnKey(f.Face, i, j);
    }

    /// <summary>Las columnas del trozo [k], fila por fila.</summary>
    public static IEnumerable<long> ColumnsOf(long k)
    {
        long face = FaceOfChunk(k);
        long i0 = CiOf(k) * Chunk;
        long j0 = CjOf(k) * Chunk;
        for (long j = 0; j < Chunk; j++)
        {
            for (long i = 0; i < Chunk; i++)
            {
                yield return ColumnKey(face, i0 + i, j0 + j);
            }
        }
    }

    /// <summary>
    /// Los trozos a menos de [margin] columnas del borde que toca la
    /// columna [c] (incluido el suyo): los que hay que volver voxels para
    /// que el hoyo nunca quede pegado al terreno de alturas.
    /// </summary>
    public static DartSet<long> ChunksAround(long c, long margin)
    {
        long face = FaceOfColumn(c);
        long i = IOf(c);
        long j = JOf(c);
        var @out = new DartSet<long>();
        for (long dj = -margin; dj <= margin; dj += margin)
        {
            for (long di = -margin; di <= margin; di += margin)
            {
                long ii = D.Clamp((i + di), 0L, Cells - 1);
                long jj = D.Clamp((j + dj), 0L, Cells - 1);
                @out.Add(ChunkKey(face, D.DivInt(ii, Chunk), D.DivInt(jj, Chunk)));
            }
        }
        if (margin == 0)
        {
            @out.Add(ChunkOfColumn(c));
        }
        return @out;
    }

    /// <summary>Ancho aproximado de una columna (u) en un planeta de [radius].</summary>
    public static double ColumnWidth(double radius)
    {
        return ((radius * System.Math.PI) / 2L) * CellSize;
    }

    /// <summary>
    /// Ancho de verdad de la columna [c] (u) en un planeta de [radius]: el
    /// menor de sus dos lados, medido. [columnWidth] lo pasa ~2 veces (0,30
    /// contra 0,11–0,19 u: más angostas hacia las esquinas de la cara), así
    /// que para saber cuántas columnas toca una esfera se usa este
    /// (`picar.md` §5; si no, una sala de cueva dejaba trozos sin re-mallar).
    /// </summary>
    public static double LocalColumnWidth(long c, double radius)
    {
        long face = FaceOfColumn(c);
        double u = Edge(IOf(c)) + (CellSize / 2L);
        double v = Edge(JOf(c)) + (CellSize / 2L);
        var p = Direction(face, u, v);
        double a = Direction(face, u + CellSize, v).DistanceTo(p);
        double b = Direction(face, u, v + CellSize).DistanceTo(p);
        return System.Math.Min(a, b) * radius;
    }
}
