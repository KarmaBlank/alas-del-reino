// Traducido de features/digging/data/dig_chunk_mesher.dart.
#nullable disable
namespace Worldloom.Features.Digging.Data;


/// <summary>
/// Vecinos re-mallados de un trozo (bits): −i, +i, −j, +j. Del lado sin
/// vecino, la malla se lleva al borde y a la altura del suelo natural
/// para tocar el parche en la misma arista (`picar.md` §5).
/// </summary>
public static partial class DigSides
{
    public const long LowI = 1;
    public const long HighI = 2;
    public const long LowJ = 4;
    public const long HighJ = 8;
    /// <summary>Abajo y arriba (solo en [DigChunkMesh.touches]).</summary>
    public const long Low = 16;
    /// <summary>Abajo y arriba (solo en [DigChunkMesh.touches]).</summary>
    public const long High = 32;
}

/// <summary>
/// Las uniones por aire entre los 6 lados de una sección (`cuevas_v2.md`
/// §5): el bit `a * 6 + b` (y el `b * 6 + a`) dice que del lado a se llega
/// al b sin cruzar roca. Los lados, en el orden de [DigSides]: 0 lowI,
/// 1 highI, 2 lowJ, 3 highJ, 4 abajo, 5 arriba.
/// </summary>
public static partial class DigLinks
{
    /// <summary>Toda de aire (o sin saber todavía): todo se une con todo.</summary>
    public const long All = 68719476735;
    /// <summary>Toda de roca: nada se une.</summary>
    public const long None = 0;
    [System.ThreadStatic] static byte[] _seenRoomOwn; [System.ThreadStatic] static bool _seenRoomHas;
    public static byte[] _seenRoom
    {
        get { if (!_seenRoomHas) { _seenRoomOwn = new byte[0L]; _seenRoomHas = true; } return _seenRoomOwn; }
        set { _seenRoomOwn = value; _seenRoomHas = true; }
    }
    [System.ThreadStatic] static int[] _stackOwn; [System.ThreadStatic] static bool _stackHas;
    public static int[] _stack
    {
        get { if (!_stackHas) { _stackOwn = new int[0L]; _stackHas = true; } return _stackOwn; }
        set { _stackOwn = value; _stackHas = true; }
    }

    public static bool Joins(long links, long a, long b)
    {
        return ((D.Shr(links, (a * 6 + b))) & 1) != 0;
    }

    /// <summary>
    /// Las uniones de una rejilla de densidad ([f], roca &gt; 0) en la caja de
    /// puntos [p0]..[p1] × [q0]..[q1] × [l0]..[l1] (inclusive) de una rejilla
    /// de [np] × [np] puntos por capa: relleno por inundación de cada bolsa
    /// de aire y, por bolsa, los lados que toca.
    /// </summary>
    public static long Of(double[] f, long np, long p0, long p1, long q0, long q1, long l0, long l1)
    {
        long w = p1 - p0 + 1;
        long h = q1 - q0 + 1;
        long d = l1 - l0 + 1;
        byte[] seen = _seen(w * h * d);
        int[] stack = _stack;
        long links = 0;
        for (long start = 0; start < w * h * d; start++)
        {
            if ((long)seen[start] != 0)
            {
                continue;
            }
            long sp = D.Mod(start, w);
            long sq = D.Mod((D.DivInt(start, w)), h);
            long sl = D.DivInt(start, (w * h));
            if (f[((l0 + sl) * np + q0 + sq) * np + p0 + sp] > 0L)
            {
                seen[start] = (byte)(1L);
                continue;
            }
            long sides = 0;
            long top = 0;
            stack[top++] = (int)(start);
            seen[start] = (byte)(1L);
            while (top > 0)
            {
                long k = (long)stack[(--top)];
                long p = D.Mod(k, w);
                long q = D.Mod((D.DivInt(k, w)), h);
                long l = D.DivInt(k, (w * h));
                if (p == 0)
                {
                    sides |= 1L;
                }
                if (p == (w - 1))
                {
                    sides |= 2L;
                }
                if (q == 0)
                {
                    sides |= 4L;
                }
                if (q == (h - 1))
                {
                    sides |= 8L;
                }
                if (l == 0)
                {
                    sides |= 16L;
                }
                if (l == (d - 1))
                {
                    sides |= 32L;
                }
                // Las seis vecinas sin una función adentro: era un objeto por
                // celda de aire (`rendimiento.md` §10.21).
                long at = ((l0 + l) * np + q0 + q) * np + p0 + p;
                if (p > 0)
                {
                    top = _visit(f, seen, stack, top, k - 1, at - 1);
                }
                if (p < w - 1)
                {
                    top = _visit(f, seen, stack, top, k + 1, at + 1);
                }
                if (q > 0)
                {
                    top = _visit(f, seen, stack, top, k - w, at - np);
                }
                if (q < h - 1)
                {
                    top = _visit(f, seen, stack, top, k + w, at + np);
                }
                if (l > 0)
                {
                    top = _visit(f, seen, stack, top, k - w * h, at - np * np);
                }
                if (l < d - 1)
                {
                    top = _visit(f, seen, stack, top, k + w * h, at + np * np);
                }
            }
            for (long a = 0; a < 6; a++)
            {
                if ((sides & (D.Shl(1L, a))) == 0)
                {
                    continue;
                }
                for (long b = 0; b < 6; b++)
                {
                    if ((sides & (D.Shl(1L, b))) != 0)
                    {
                        links |= D.Shl(1L, (a * 6 + b));
                    }
                }
            }
        }
        return links;
    }

    /// <summary>
    /// Anota la celda [k] (el punto [at] de la rejilla) si es de aire y no
    /// se vio; devuelve cuántas quedan por mirar.
    /// </summary>
    public static long _visit(double[] f, byte[] seen, int[] stack, long top, long k, long at)
    {
        if ((long)seen[k] != 0)
        {
            return top;
        }
        seen[k] = (byte)(1L);
        if (f[at] > 0L)
        {
            return top;
        }
        stack[top] = (int)(k);
        return top + 1;
    }

    public static byte[] _seen(long n)
    {
        if (_seenRoom.Length < n)
        {
            _seenRoom = new byte[n];
            _stack = new int[n];
        }
        else
        {
            _seenRoom.FillRange(0L, n, 0L);
        }
        return _seenRoom;
    }
}

/// <summary>
/// La malla de una sección re-mallada (`cuevas_v2.md` §5), relativa a
/// [origin] (para no perder precisión a radio 12 500). Con uv para
/// `terrain.fmat` (sin copas). [chunk] es la clave de la sección
/// ([VoxelGrid.sectionKey]) o, en [buildDigChunk], la del trozo.
///
/// [touches]: los costados donde la superficie llega al borde (bits de
/// [DigSides] y [DigSides.low]/[DigSides.high] para abajo y arriba): ahí
/// hace falta la sección vecina para no dejar la cueva abierta al vacío.
/// </summary>
public partial class DigChunkMesh
{
    public readonly long Chunk;
    public readonly Vector3 Origin;
    public readonly float[] Positions;
    public readonly float[] Normals;
    public readonly float[] Colors;
    public readonly float[] Uvs;
    public readonly uint[] Indices;
    public readonly long Touches;
    /// <summary>
    /// Qué lados se unen por aire dentro de la sección ([DigLinks]): para la
    /// oclusión por conectividad (`cuevas_v2.md` §5).
    /// </summary>
    public readonly long Links;
    /// <summary>Lo que tardó en el isolate (µs).</summary>
    public readonly long BuildUs;
    /// <summary>
    /// Los puntos de piso y de techo de las cuevas de ruido de la sección
    /// (`cuevas_v2.md` §7): de a 4 (x, y, z, tipo), tipo [spotFloor] o
    /// [spotCeiling]. Salen solo del campo (sin lo picado): iguales en todas
    /// las PCs y no se mueven al picar.
    /// </summary>
    public readonly float[] Spots;
    /// <summary>
    /// La superficie de los lagos de la sección (`cuevas_v2.md` §8), o
    /// null.
    /// </summary>
    public readonly DigWater Water;

    public DigChunkMesh(long chunk, Vector3 origin, float[] positions, float[] normals, float[] colors, float[] uvs, uint[] indices, long touches = 0, long buildUs = 0, float[] spots = null, long links = 68719476735, DigWater water = null)
    {
        this.Chunk = chunk;
        this.Origin = origin;
        this.Positions = positions;
        this.Normals = normals;
        this.Colors = colors;
        this.Uvs = uvs;
        this.Indices = indices;
        this.Touches = touches;
        this.BuildUs = buildUs;
        this.Links = links;
        this.Water = water;
        this.Spots = spots ?? new float[0L];
    }

    public long TriangleCount
    {
        get => D.DivInt(Indices.Length, 3);
    }

    public bool IsEmpty
    {
        get => Indices.IsEmpty;
    }
}

/// <summary>
/// La superficie del agua de los acuíferos en una sección (`cuevas_v2.md`
/// §8), para `lake.fmat`: posiciones relativas a [origin]; uv = el
/// punto en el plano (u, cada 512 u vuelve a 0); color: r = 125 (sin
/// orilla: el disco de la poza mide 1000 u), g y b = 100 (sin cascada), a
/// = 0,3 hondo, 1 donde hay roca a menos de 0,6 u debajo (más claro).
/// </summary>
public partial class DigWater
{
    public readonly Vector3 Origin;
    public readonly float[] Positions;
    public readonly float[] Normals;
    public readonly float[] Colors;
    public readonly float[] Uvs;
    public readonly uint[] Indices;

    public DigWater(Vector3 origin, float[] positions, float[] normals, float[] colors, float[] uvs, uint[] indices)
    {
        this.Origin = origin;
        this.Positions = positions;
        this.Normals = normals;
        this.Colors = colors;
        this.Uvs = uvs;
        this.Indices = indices;
    }
}

/// <summary>
/// La densidad natural (suelo, densidad) de las celdas de la rejilla de
/// luz ya muestreadas (§13.1), en una tabla de tamaño fijo: 64³ celdas
/// (128 u de lado sin pisarse); otra celda en el mismo lugar la reemplaza.
/// </summary>
public partial class LightCells
{
    public readonly DigBase Base;
    public readonly CaveField Field;
    public readonly long[] _keys = new long[D.Shl(1L, 18)];
    public readonly double[] _values = new double[D.Shl(2L, 18)];

    public LightCells(DigBase @base = null, CaveField @field = null)
    {
        this.Base = @base;
        this.Field = @field;
    }

    public static long _slot(long i, long j, long k)
    {
        return ((i & 63) | (D.Shl((j & 63), 6))) | (D.Shl((k & 63), 12));
    }

    public static long _key(long i, long j, long k)
    {
        return ((D.Shl((i + 32768), 32)) | (D.Shl((j + 32768), 16))) | (k + 32768);
    }

    /// <summary>El lugar de la celda si está guardada, o −1.</summary>
    public long Find(long i, long j, long k)
    {
        long s = _slot(i, j, k);
        return (_keys[s] == _key(i, j, k)) ? s : -1L;
    }

    public double GroundAt(long s)
    {
        return _values[s * 2];
    }

    public double DensityAt(long s)
    {
        return _values[s * 2 + 1];
    }

    public long Put(long i, long j, long k, double ground, double density)
    {
        long s = _slot(i, j, k);
        _keys[s] = _key(i, j, k);
        _values[s * 2] = ground;
        _values[s * 2 + 1] = density;
        return s;
    }
}
public static partial class DigChunkMesherLib
{
    /// <summary>
    /// Las rejillas grandes de una sección (cientos de KB), guardadas en este
    /// hilo de una a la otra: armarlas de nuevo cada vez llenaba la memoria y
    /// la limpieza frena a todos los hilos, también al que dibuja
    /// (`rendimiento.md` §10.21). Quien las pide escribe lo que usa.
    ///
    /// Campos sueltos y no un mapa por tamaño: al sacar la lista de un mapa el
    /// compilador pierde su clase exacta y cada número leído es un objeto (de
    /// 0,8 a 3,2 MB por sección, medido).
    /// </summary>
    [System.ThreadStatic] static double[] _densityRoomOwn; [System.ThreadStatic] static bool _densityRoomHas;
    public static double[] _densityRoom
    {
        get { if (!_densityRoomHas) { _densityRoomOwn = new double[0L]; _densityRoomHas = true; } return _densityRoomOwn; }
        set { _densityRoomOwn = value; _densityRoomHas = true; }
    }
    [System.ThreadStatic] static int[] _vertexRoomOwn; [System.ThreadStatic] static bool _vertexRoomHas;
    public static int[] _vertexRoom
    {
        get { if (!_vertexRoomHas) { _vertexRoomOwn = new int[0L]; _vertexRoomHas = true; } return _vertexRoomOwn; }
        set { _vertexRoomOwn = value; _vertexRoomHas = true; }
    }
    [System.ThreadStatic] static double[] _latticeRoomOwn; [System.ThreadStatic] static bool _latticeRoomHas;
    public static double[] _latticeRoom
    {
        get { if (!_latticeRoomHas) { _latticeRoomOwn = new double[0L]; _latticeRoomHas = true; } return _latticeRoomOwn; }
        set { _latticeRoomOwn = value; _latticeRoomHas = true; }
    }
    /// <summary>
    /// Lo que sube la malla re-mallada sobre el parche para no pelear en
    /// profundidad (`picar.md` §5). Los vértices del borde del conjunto (los
    /// que se llevan a la línea del borde) no suben: así tocan el parche en
    /// la misma arista, sin una rendija por donde se viera lo hundido (una
    /// línea negra en el pasto).
    /// </summary>
    public const double DigLift = 0.008;
    [System.ThreadStatic] public static LightCells _keptCells;
    [System.ThreadStatic] public static LightCells _lightCells;
    /// <summary>
    /// Cuánto se corre al azar la pared de una cueva de ruido en cada punto
    /// de la rejilla (× el lado de la celda fina, 0,15 u).
    /// </summary>
    public const double CaveJitter = 0.3;
    /// <summary>Tipos de [DigChunkMesh.spots].</summary>
    public const double SpotFloor = 0.0;
    /// <summary>Tipos de [DigChunkMesh.spots].</summary>
    public const double SpotCeiling = 1.0;
    /// <summary>
    /// Lado de la celda de los puntos de cueva (columnas): una columna al azar
    /// por celda.
    /// </summary>
    public const long SpotCell = 8;
    /// <summary>Probabilidad de un punto en cada piso (y techo) que cruza esa columna.</summary>
    public const double SpotFloorOdds = 0.69;
    /// <summary>Probabilidad de un punto en cada piso (y techo) que cruza esa columna.</summary>
    public const double SpotCeilingOdds = 0.56;
    /// <summary>Hueco mínimo sobre un piso (y bajo un techo) para que cuente (capas).</summary>
    public const long SpotRoom = 8;
    /// <summary>Qué parte de los puntos de cueva alumbra (luz de bloque, §13.3).</summary>
    public const double SpotGlowOdds = 0.3;
    /// <summary>
    /// Hasta qué hondura se mallan los trozos de una entrada (u bajo el
    /// suelo, `cuevas_v2.md` §13.7).
    /// </summary>
    public const double WindowReach = 36.0;
    /// <summary>
    /// El alfa de la mena en la pared de una cueva (`terrain.fmat`, §13.4):
    /// facetas con brillo, no la mancha del color del vértice.
    /// </summary>
    public const double OreAlpha = 0.52;
    /// <summary>La marca de la roca horneada en uv.y (más la luz de bloque, de 0 a 1).</summary>
    public const double BakedMark = 2.0;
    /// <summary>
    /// Si se hornea la luz (para medir cuánto cuesta; siempre true en el
    /// juego).
    /// </summary>
    public static bool DigBakeLight = true;
    /// <summary>
    /// Pedazos de malla sueltos de menos de este número de triángulos que
    /// no tocan el borde del trozo no se emiten (`picar.md` §3): láminas de
    /// suelo colgando del borde de un cráter en una loma.
    /// </summary>
    public const long LooseMaxTriangles = 24;
    /// <summary>Rejilla del origen de los trozos (u): múltiplos exactos en float32.</summary>
    public const double OriginGrid = 64.0;
    /// <summary>
    /// Color lineal de un vértice: el del terreno [top] en la superficie
    /// natural, que pasa al del material entre 0,05 y 0,15 u de hondura, o en
    /// cuanto lo cava una operación ([dug], su peso: el borde del hoyo se
    /// funde); o el del material sumado.
    /// Cuánto se oscurece la piedra de la pared de una cueva: gris tibio
    /// (`cuevas_v2.md` §7, §13.4; antes fría, 0,62 / 0,64 / 0,70, y con la
    /// luz del cielo salía azul).
    /// </summary>
    public static readonly (double, double, double) CaveRockShade = (0.7, 0.66, 0.6);
    /// <summary>
    /// El alfa de la roca a cielo abierto de una boca o un barranco
    /// (`terrain.fmat`: piedra con estratos, normal suave con relieve, al sol).
    /// 0,57: se funde con la de cueva (0,55) sin pasar por la piedra de la
    /// escenografía (0,6; con 0,66 salían vetas azules, `cuevas_v2.md` §13.5).
    /// </summary>
    public const double OpenRockAlpha = 0.57;
    /// <summary>
    /// Desde cuánto bajo el suelo natural (u) la pared empinada de una boca o
    /// un barranco de las cuevas es roca (`cuevas_v2.md` §13.10).
    /// </summary>
    public const double RimFrom = 0.3;
    /// <summary>
    /// La pared de una entrada se oscurece desde [mouthDarkFrom] u bajo el
    /// suelo natural, a lo largo de [mouthDarkSpan] u, hasta quedar en
    /// 1 − [mouthDarkest] de su color (§13.10).
    /// </summary>
    public const double MouthDarkFrom = 2.0;
    /// <summary>
    /// La pared de una entrada se oscurece desde [mouthDarkFrom] u bajo el
    /// suelo natural, a lo largo de [mouthDarkSpan] u, hasta quedar en
    /// 1 − [mouthDarkest] de su color (§13.10).
    /// </summary>
    public const double MouthDarkSpan = 6.0;
    /// <summary>
    /// La pared de una entrada se oscurece desde [mouthDarkFrom] u bajo el
    /// suelo natural, a lo largo de [mouthDarkSpan] u, hasta quedar en
    /// 1 − [mouthDarkest] de su color (§13.10).
    /// </summary>
    public const double MouthDarkest = 0.8;
    /// <summary>El tono cálido de esa roca (gris tibio, no el azul de la cueva).</summary>
    public static readonly (double, double, double) OpenRockWarm = (1.06, 1.0, 0.9);

    public static double[] _latticeValues(long size)
    {
        return (DigChunkMesherLib._latticeRoom.Length >= size) ? DigChunkMesherLib._latticeRoom : DigChunkMesherLib._latticeRoom = new double[size];
    }

    /// <summary>
    /// La superficie del agua en la rejilla [f] de una sección: un cuadro por
    /// celda entre columnas vecinas cuyas 4 esquinas están en la misma celda
    /// de acuífero, con el nivel dentro de las capas propias ([lo0]..[hi0]),
    /// a más de [CaveField.aquiferDry] u bajo el suelo ([b]) y con hueco al
    /// nivel en alguna esquina (las demás quedan dentro de la roca, que las
    /// tapa). [p0]..[p1]: las columnas propias (cada sección pone los cuadros
    /// de sus columnas hacia la siguiente).
    /// </summary>
    public static DigWater _waterOf(CaveField @field, double[] f, long layers, double[] b, DartList<Vector3> dirs, long np, long p0, long p1, double lo, double layer, double lo0, double hi0, System.Func<long, double> uP, System.Func<long, double> vP)
    {
        long n = p1 - p0 + 2;
        double[] level = new double[n * n];
        double[] rho = new double[n * n];
        byte[] wet = new byte[n * n];
        bool any = false;
        for (long qLoop = 0; qLoop < n; qLoop++)
        {
            long q = qLoop;
            for (long pLoop = 0; pLoop < n; pLoop++)
            {
                long p = pLoop;
                long k = (q + p0) * np + p + p0;
                var d = dirs[k];
                double l = @field.WaterLevel(d.X * lo, d.Y * lo, d.Z * lo);
                level[q * n + p] = l;
                if (l < lo0 || l >= hi0 || l > b[k] - CaveField.AquiferDry)
                {
                    level[q * n + p] = DartDouble.Nan;
                    continue;
                }
                double at(double r)
                {
                    double x = (r - lo) / layer;
                    long i = System.Math.Min(layers - 2, System.Math.Max(0L, D.Floor(x)));
                    double t = x - i;
                    return f[(i * np + q + p0) * np + p + p0] * (1L - t) + f[((i + 1) * np + q + p0) * np + p + p0] * t;
                }
                // Un túnel que cortó el lecho: sin agua colgando sobre él.
                double bed = @field.LastBed - 0.5;
                if (bed >= lo && at(l) <= 0L && at(bed) <= 0L)
                {
                    level[q * n + p] = DartDouble.Nan;
                    continue;
                }
                if (at(l) <= 0L)
                {
                    wet[q * n + p] = (byte)(1L);
                    any = true;
                }
                rho[q * n + p] = (at(l - 0.6) > 0L) ? 1.0 : 0.3;
            }
        }
        if (!any)
        {
            return null;
        }
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<double> col = new DartList<double>();
        DartList<double> uv = new DartList<double>();
        DartList<long> idx = new DartList<long>();
        int[] vix = new int[n * n];
        vix.FillRange(0L, n * n, -1L);
        Vector3 origin = default;
        long vertex(long p, long q)
        {
            long k = q * n + p;
            if ((long)vix[k] >= 0)
            {
                return (long)vix[k];
            }
            var d = dirs[(q + p0) * np + p + p0];
            var w = d * level[k];
            origin ??= Vector3.Create(D.RoundToDouble((w.X / DigChunkMesherLib.OriginGrid)) * DigChunkMesherLib.OriginGrid, D.RoundToDouble((w.Y / DigChunkMesherLib.OriginGrid)) * DigChunkMesherLib.OriginGrid, D.RoundToDouble((w.Z / DigChunkMesherLib.OriginGrid)) * DigChunkMesherLib.OriginGrid);
            var o = origin;
            pos.AddAll(DartList<double>.Of(new double[] { w.X - o.X, w.Y - o.Y, w.Z - o.Z }));
            nor.AddAll(DartList<double>.Of(new double[] { d.X, d.Y, d.Z }));
            col.AddAll(DartList<double>.Of(new double[] { 125.0, 100.0, 100.0, rho[k] }));
            double arc = (@field.Sea * System.Math.PI) / 4L;
            uv.AddAll(DartList<double>.Of(new double[]
            {
                (D.Mod(((uP(p + p0) + 1L) * arc), 512L)) / CaveFieldLib.CaveWaterSpan,
                (D.Mod(((vP(q + p0) + 1L) * arc), 512L)) / CaveFieldLib.CaveWaterSpan,
            }));
            return vix[k] = (int)((D.DivInt(pos.Length, 3)) - 1);
        }
        for (long q = 0; q < n - 1; q++)
        {
            for (long p = 0; p < n - 1; p++)
            {
                long a = q * n + p;
                long b1 = a + 1;
                long c = a + n;
                long e = a + n + 1;
                double l = level[a];
                if (double.IsNaN(l) || (level[b1] != l) || (level[c] != l) || (level[e] != l))
                {
                    continue;
                }
                if (((long)wet[a] + (long)wet[b1] + (long)wet[c] + (long)wet[e]) == 0)
                {
                    continue;
                }
                long va = vertex(p, q);
                long vb = vertex(p + 1, q);
                long vc = vertex(p, q + 1);
                long ve = vertex(p + 1, q + 1);
                idx.AddAll(DartList<long>.Of(new long[] { va, vb, ve, va, ve, vc }));
            }
        }
        if (idx.IsEmpty)
        {
            return null;
        }
        return new DigWater(origin, DartTyped.Float32ListFromList(pos), DartTyped.Float32ListFromList(nor), DartTyped.Float32ListFromList(col), DartTyped.Float32ListFromList(uv), DartTyped.Uint32ListFromList(idx));
    }

    /// <summary>Corre en un isolate: re-malla las secciones del trabajo.</summary>
    public static DartList<DigChunkMesh> BuildDigChunks((bool Caves, DartList<(bool Cave, DartList<DartList<double>> Ops, long Section, long Sides, long Skirt, long Stride)> Chunks, PlanetConfig Config) job)
    {
        var @base = DigBase.Shared(job.Config);
        CaveField @field = job.Caves ? (CaveField)(CaveV3SwitchLib.CaveFieldOf(job.Config, @base)) : (CaveField)(null);
        // Las secciones vecinas pisan sus cajas de luz casi enteras (2,4 u de
        // sección contra 24 u de margen): la densidad natural de cada celda
        // queda guardada en este hilo de un trabajo al otro
        // (`rendimiento.md` §10.13). Solo depende de la semilla.
        var last = DigChunkMesherLib._keptCells;
        LightCells cells = ((last is not null) && D.Identical(last.Base, @base) && D.Identical(last.Field, @field)) ? last : DigChunkMesherLib._keptCells = new LightCells(@base, @field);
        return DigChunkMesherLib.WithLightCells<DartList<DigChunkMesh>>(() => DigChunkMesherLib._buildAll(job, @base, @field), cells);
    }

    /// <summary>
    /// Corre [f] con la densidad de las celdas de luz guardada entre
    /// secciones (un trabajo de mallado).
    /// </summary>
    public static T WithLightCells<T>(System.Func<T> f, LightCells cells = null)
    {
        var old = DigChunkMesherLib._lightCells;
        DigChunkMesherLib._lightCells = (cells ?? old) ?? new LightCells();
        try
        {
            return f();
        }
        finally
        {
            DigChunkMesherLib._lightCells = old;
        }
    }

    public static DartList<DigChunkMesh> _buildAll((bool Caves, DartList<(bool Cave, DartList<DartList<double>> Ops, long Section, long Sides, long Skirt, long Stride)> Chunks, PlanetConfig Config) job, DigBase @base, CaveField @field)
    {
        return D.Build(new DartList<DigChunkMesh>(), l1_ =>
        {
            foreach ((bool Cave, DartList<DartList<double>> Ops, long Section, long Sides, long Skirt, long Stride) c in job.Chunks)
            {
                l1_.Add(DigChunkMesherLib.BuildDigSection(@base, @field, c.Section, D.Build(new DartList<DigOp>(), l2_ =>
                {
                    foreach (var o in c.Ops)
                    {
                        if (DigOp.FromList(o) is { } t3_) l2_.Add(t3_);
                    }
                }), c.Sides, cave: c.Cave, stride: c.Stride, skirt: c.Skirt));
            }
        });
    }

    /// <summary>Desde qué desnivel del suelo dentro de una celda (u) se la pinta como pared.</summary>
    const double CliffStep = 0.8;

    /// <summary>Desde qué desnivel entre dos medidas vecinas (u) el rango deja margen.</summary>
    const double SteepFrom = 2.0;

    /// <summary>Entre qué radios va el suelo natural del trozo [chunk].</summary>
    public static (double Low, double High) GroundRangeOf(DigBase @base, long chunk)
    {
        const long n = 16;
        long face = VoxelGrid.FaceOfChunk(chunk);
        long i0 = VoxelGrid.CiOf(chunk) * n;
        long j0 = VoxelGrid.CjOf(chunk) * n;
        double lo = DartDouble.Infinity;
        double hi = -DartDouble.Infinity;
        var row = new double[n / 4 + 1];
        double steep = 0;
        for (long q = 0; q <= n; q += D.DivInt(n, 4))
        {
            double left = 0;
            for (long p = 0; p <= n; p += D.DivInt(n, 4))
            {
                double r = @base.RadiusAt(face, VoxelGrid.Edge(i0 + p), VoxelGrid.Edge(j0 + q));
                lo = System.Math.Min(lo, r);
                hi = System.Math.Max(hi, r);
                if (p > 0) steep = System.Math.Max(steep, System.Math.Abs(r - left));
                if (q > 0) steep = System.Math.Max(steep, System.Math.Abs(r - row[p / 4]));
                row[p / 4] = left = r;
            }
        }
        // En una pared con surcos, lo más alto y lo más bajo caen entre dos medidas: sin
        // margen, esa franja quedaba fuera (`worldgen.md` §23).
        if (steep > SteepFrom) { lo -= steep; hi += steep; }
        return (lo, hi);
    }

    /// <summary>
    /// El rango de radios que hay que mallar en el trozo [chunk] por el suelo
    /// y las operaciones [ops] (como antes de las secciones): del fondo de lo
    /// picado hasta el aire sobre lo sumado.
    /// </summary>
    public static (double Hi, double Lo) DigRangeOf(DigBase @base, long chunk, DartList<DigOp> ops, (double Low, double High)? ground = null)
    {
        var (lo, hi) = ground ?? GroundRangeOf(@base, chunk);
        double minB = lo;
        double maxB = hi;
        lo -= 0.45;
        hi += 0.45;
        foreach (var o in ops)
        {
            double len = o.Center.Length;
            switch (o.Kind)
            {
                case var c4_ when c4_ == DigOpKind.Dig:
                case var c5_ when c5_ == DigOpKind.Carve:
                    lo = System.Math.Min(lo, len - o.Tall - 0.3);
                    if (o.Crag is not null) hi = System.Math.Max(hi, len + o.Tall);
                    break;
                case var c6_ when c6_ == DigOpKind.Add:
                    hi = System.Math.Max(hi, len + o.Radius + 0.3);
                    break;
                case var c7_ when c7_ == DigOpKind.Flat:
                case var c8_ when c8_ == DigOpKind.FlatCut:
                    lo = System.Math.Min(lo, o.Plane - 0.3);
                    hi = System.Math.Max(hi, o.Plane + 0.3);
                    break;
                case var c9_ when c9_ == DigOpKind.Window:
                    lo = System.Math.Min(lo, len - DigChunkMesherLib.WindowReach);
                    break;
                default: throw new DartStateError("switch");
            }
        }
        lo = System.Math.Max(lo, minB - DigOps.MaxDepth - 0.6);
        hi = System.Math.Min(hi, maxB + 4.2);
        return (Hi: hi, Lo: lo);
    }

    /// <summary>
    /// Las secciones del trozo [chunk] entre los radios [lo] y [hi] en un
    /// planeta de radio [radius].
    /// </summary>
    public static IEnumerable<long> SectionsBetween(double radius, double lo, double hi)
    {
        long a = VoxelGrid.SectionOfLayer(D.Floor(((lo - radius) / VoxelGrid.Layer)));
        long b = VoxelGrid.SectionOfLayer(D.Floor(((hi - radius) / VoxelGrid.Layer)));
        for (long s = a; s <= b; s++)
        {
            yield return s;
        }
    }

    /// <summary>
    /// El trozo [chunk] entero (todas las secciones de su rango) en una malla:
    /// para las pruebas y lo que necesite la columna junta.
    /// </summary>
    public static DigChunkMesh BuildDigChunk(DigBase @base, long chunk, DartList<DigOp> ops, long sides, bool cave = false, CaveField @field = null)
    {
        (double Hi, double Lo) range = DigChunkMesherLib.DigRangeOf(@base, chunk, ops);
        var parts = D.Build(new DartList<DigChunkMesh>(), l10_ =>
        {
            foreach (long s in DigChunkMesherLib.SectionsBetween(@base.PlanetRadius, range.Lo, range.Hi))
            {
                l10_.Add(DigChunkMesherLib.BuildDigSection(@base, @field, VoxelGrid.SectionKey(chunk, s), ops, sides, cave: cave));
            }
        });
        return DigChunkMesherLib.MergeDigMeshes(chunk, parts);
    }

    /// <summary>Junta [parts] en una malla (con el origen de la primera).</summary>
    public static DigChunkMesh MergeDigMeshes(long chunk, DartList<DigChunkMesh> parts)
    {
        float[] spots = DartTyped.Float32ListFromList(D.Build(new DartList<double>(), l11_ =>
        {
            foreach (var m in parts)
            {
                l11_.AddAll(D.Wide(m.Spots));
            }
        }));
        var full = D.Build(new DartList<DigChunkMesh>(), l12_ =>
        {
            foreach (var m in parts)
            {
                if (!m.IsEmpty)
                {
                    l12_.Add(m);
                }
            }
        });
        if (full.IsEmpty)
        {
            return new DigChunkMesh(chunk, parts.IsEmpty ? new Vector3(default(Vector3.CtorZero)) : ((DigChunkMesh)(object)parts.First).Origin, new float[0L], new float[0L], new float[0L], new float[0L], new uint[0L]);
        }
        if (full.Length == 1)
        {
            var m = ((DigChunkMesh)(object)full.First);
            return new DigChunkMesh(chunk, m.Origin, m.Positions, m.Normals, m.Colors, m.Uvs, m.Indices, touches: m.Touches, spots: spots);
        }
        var origin = ((DigChunkMesh)(object)full.First).Origin;
        long vc = 0;
        long ic = 0;
        foreach (var m in full)
        {
            vc += D.DivInt(m.Positions.Length, 3);
            ic += m.Indices.Length;
        }
        float[] pos = new float[vc * 3];
        float[] nor = new float[vc * 3];
        float[] col = new float[vc * 4];
        float[] uv = new float[vc * 2];
        uint[] idx = new uint[ic];
        long v0 = 0;
        long i0 = 0;
        long touches = 0;
        foreach (var m in full)
        {
            long n = D.DivInt(m.Positions.Length, 3);
            var d = m.Origin - origin;
            for (long k = 0; k < n; k++)
            {
                pos[(v0 + k) * 3] = (float)((double)m.Positions[k * 3] + d.X);
                pos[(v0 + k) * 3 + 1] = (float)((double)m.Positions[k * 3 + 1] + d.Y);
                pos[(v0 + k) * 3 + 2] = (float)((double)m.Positions[k * 3 + 2] + d.Z);
            }
            nor.SetRange(v0 * 3, (v0 + n) * 3, m.Normals);
            col.SetRange(v0 * 4, (v0 + n) * 4, m.Colors);
            uv.SetRange(v0 * 2, (v0 + n) * 2, m.Uvs);
            for (long k = 0; k < m.Indices.Length; k++)
            {
                idx[i0 + k] = (uint)((long)m.Indices[k] + v0);
            }
            v0 += n;
            i0 += m.Indices.Length;
            touches |= m.Touches;
        }
        return new DigChunkMesh(chunk, origin, pos, nor, col, uv, idx, touches: touches, spots: spots);
    }

    /// <summary>
    /// Re-malla la sección [key] ([VoxelGrid.sectionKey]) desde la densidad
    /// (`picar.md` §2, §5; `cuevas_v2.md` §5): surface nets sobre puntos en
    /// los centros de las columnas (el trozo más una columna de cada lado) y
    /// capas de 0,15 u alineadas al radio del planeta (64 por sección, más una
    /// de cada lado). Cada sección emite solo sus aristas: dos vecinas, al
    /// costado o arriba, no se pisan ni dejan rendija.
    ///
    /// [field]: las cuevas de ruido (null: solo el suelo y las operaciones).
    /// [cave]: el trozo tiene una cueva (las menas son más ricas, §14).
    /// [stride]: 2 malla a media resolución (puntos cada 2 columnas y 2 capas,
    /// 0,3 u): las secciones solo de cueva (`cuevas_v2.md` §5), con 4 veces
    /// menos triángulos. Sus puntos caen en la misma rejilla que los de las
    /// vecinas de media resolución (columnas y capas pares desde el borde).
    /// [skirt]: los lados ([DigSides]) donde la vecina es de resolución
    /// entera: ahí la malla de media se estira una celda dentro de la vecina
    /// (un faldón que tapa la rendija entre resoluciones).
    /// </summary>
    /// <summary>Lo que tardó cada etapa de la última sección (ms): suelo, ruido, densidad, malla y luz.</summary>
    [System.ThreadStatic] public static double[] Stages;

    public static DigChunkMesh BuildDigSection(DigBase @base, CaveField @field, long key, DartList<DigOp> ops, long sides, bool cave = false, long stride = 1, long skirt = 0)
    {
        var watch = new DartStopwatch();
        watch.Start();
        var stages = Stages ??= new double[5];
        long stageAt = System.Diagnostics.Stopwatch.GetTimestamp();
        void stage(int i) { long now = System.Diagnostics.Stopwatch.GetTimestamp(); stages[i] = (now - stageAt) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; stageAt = now; }
        long chunk = VoxelGrid.ChunkOfSection(key);
        long section = VoxelGrid.SectionIndex(key);
        long seed = @base.Sampler.Config.Seed;
        double radius = @base.PlanetRadius;
        long st = stride;
        // A media resolución, un punto más de cada lado (para el faldón).
        long pad = (st > 1) ? 1L : 0L;
        const long full = 16;
        long n = D.DivInt(full, st);
        long np = n + 2 + 2 * pad;
        // puntos: −1..16 (de a st columnas)
        long sl = D.DivInt(VoxelGrid.SectionLayers, st);
        double layer = VoxelGrid.Layer * st;
        long face = VoxelGrid.FaceOfChunk(chunk);
        long i0 = VoxelGrid.CiOf(chunk) * full;
        long j0 = VoxelGrid.CjOf(chunk) * full;
        const double cs = 0.0000152587890625;
        double uP(long p)
        {
            return VoxelGrid.Edge(i0 + (p - 1 - pad) * st) + (cs / 2L);
        }
        double vP(long q)
        {
            return VoxelGrid.Edge(j0 + (q - 1 - pad) * st) + (cs / 2L);
        }
        // Puntos radiales: de la capa L0 − st a L0 + 64 (66 puntos; 34 a media
        // resolución, más el faldón).
        long l0 = section * VoxelGrid.SectionLayers - st * (1 + pad);
        long nl = sl + 2 + 2 * pad;
        double lo = radius + l0 * VoxelGrid.Layer;
        double hi = lo + (nl - 1) * layer;
        DigWater water = default;
        DigChunkMesh empty(long links2 = 0)
        {
            return new DigChunkMesh(key, new Vector3(default(Vector3.CtorZero)), new float[0L], new float[0L], new float[0L], new float[0L], new uint[0L], buildUs: watch.ElapsedMicroseconds, links: links2, water: water);
        }
        // Suelo natural en cada punto de costado.
        double[] b = new double[np * np];
        double minB = DartDouble.Infinity;
        double maxB = -DartDouble.Infinity;
        for (long q = 0; q < np; q++)
        {
            for (long p = 0; p < np; p++)
            {
                double r = @base.RadiusAt(face, uP(p), vP(q));
                b[q * np + p] = r;
                minB = System.Math.Min(minB, r);
                maxB = System.Math.Max(maxB, r);
            }
        }
        // Lo que puede cambiar la densidad aquí: la superficie, las cuevas de
        // ruido o una operación.
        bool surface = hi >= minB - 0.6 && lo <= maxB + 0.6;
        // Una entrada de las cuevas (§13.7): el techo de las cuevas sube hasta
        // el suelo en sus columnas.
        bool windowed = (@field is not null) && ops.Any((DigOp o) => o.Kind == DigOpKind.Window);
        bool caves = (@field is not null) && (lo < maxB - @field.Ceiling || windowed) && hi > minB - @field.FloorDepth;
        bool touchedByOps = false;
        foreach (var o in ops)
        {
            double len = o.Center.Length;
            double top = len + o.Tall + 0.3;
            double bottom = (o.Kind == DigOpKind.Window) ? len - DigChunkMesherLib.WindowReach : len - o.Tall - 0.3;
            bool r = ((o.Kind == DigOpKind.Flat) || (o.Kind == DigOpKind.FlatCut)) ? (o.Plane - 0.3 <= hi && o.Plane + 0.3 >= lo) : (bottom <= hi && top >= lo);
            if (r)
            {
                touchedByOps = true;
                break;
            }
        }
        if ((!surface) && (!caves) && (!touchedByOps))
        {
            return empty((lo > maxB) ? DigLinks.All : DigLinks.None);
        }
        // Bajo la roca dura no hay nada que mallar.
        if (hi < minB - DigOps.MaxDepth - 0.6)
        {
            return empty();
        }
        // Direcciones y densidad en cada punto.
        var dirs = DartList<Vector3>.Generate(np * np, (long k) =>
        {
            long p = D.Mod(k, np);
            long q = D.DivInt(k, np);
            return VoxelGrid.Direction(face, uP(p), vP(q));
        });
        // El techo de las cuevas en cada columna (más arriba en una entrada).
        double ceiling = (@field is { } t13_ ? ((double?)t13_.Ceiling) : default(double?)) ?? CaveField.Top;
        double[] colTop = new double[np * np];
        colTop.FillRange(0L, np * np, ceiling);
        if (windowed)
        {
            for (long k = 0; k < np * np; k++)
            {
                var d = dirs[k];
                colTop[k] = @field.TopAt(d.X, d.Y, d.Z, @base.RadiusAt(face, uP(D.Mod(k, np)), vP(D.DivInt(k, np))));
            }
        }
        stage(0);
        CaveLattice lattice = default;
        if (caves)
        {
            double x0 = DartDouble.Infinity;
            double y0 = DartDouble.Infinity;
            double z0 = DartDouble.Infinity;
            double x1 = -DartDouble.Infinity;
            double y1 = -DartDouble.Infinity;
            double z1 = -DartDouble.Infinity;
            foreach (long k in DartList<long>.Of(new long[] { 0L, np - 1, np * (np - 1), np * np - 1 }))
            {
                foreach (double r in DartList<double>.Of(new double[] { lo, hi }))
                {
                    var w = dirs[k] * r;
                    x0 = System.Math.Min(x0, w.X);
                    y0 = System.Math.Min(y0, w.Y);
                    z0 = System.Math.Min(z0, w.Z);
                    x1 = System.Math.Max(x1, w.X);
                    y1 = System.Math.Max(y1, w.Y);
                    z1 = System.Math.Max(z1, w.Z);
                }
            }
            lattice = new CaveLattice(@field, x0 - 0.1, y0 - 0.1, z0 - 0.1, x1 + 0.1, y1 + 0.1, z1 + 0.1, room: DigChunkMesherLib._latticeValues);
        }
        stage(1);
        bool v3 = (@field is { } t14_ ? t14_.V3 : default(CaveWorldV3)) is not null;
        if (DigChunkMesherLib._densityRoom.Length < np * np * nl)
        {
            DigChunkMesherLib._densityRoom = new double[np * np * nl];
        }
        double[] f = DigChunkMesherLib._densityRoom;
        long fi(long p, long q, long l)
        {
            return (l * np + q) * np + p;
        }
        long pos0 = 0;
        long neg0 = 0;
        for (long q = 0; q < np; q++)
        {
            for (long p = 0; p < np; p++)
            {
                var d = dirs[q * np + p];
                double br = b[q * np + p];
                for (long l = 0; l < nl; l++)
                {
                    double r = lo + l * layer;
                    double x = d.X * r;
                    double y = d.Y * r;
                    double z = d.Z * r;
                    double v = br - r;
                    if ((lattice is not null) && v > colTop[q * np + p])
                    {
                        // La pared de ruido se muestrea en un punto corrido al azar hasta
                        // [caveJitter] × la celda: un tubo cortado por la rejilla repetía
                        // las mismas caras columna tras columna y se leía con anillos
                        // (`cuevas_v2.md` §7). Del punto global: las secciones vecinas
                        // (y las de la otra resolución) ven lo mismo en la costura.
                        long h = DigChunkMesherLib._spotHash((D.Shl(face, 24)) ^ (i0 + (p - 1 - pad) * st), j0 + (q - 1 - pad) * st, l0 + l * st, 0x51EDL);
                        // En v3 no: el campo ya es la rejilla de 0,5 u interpolada.
                        double amp = v3 ? 0.0 : 2L * DigChunkMesherLib.CaveJitter * VoxelGrid.Layer;
                        double jx = (((double)(h & 0x3FF) / 1023) - 0.5) * amp;
                        double jy = (((double)((D.Shr(h, 10)) & 0x3FF) / 1023) - 0.5) * amp;
                        double jz = (((double)((D.Shr(h, 20)) & 0x3FF) / 1023) - 0.5) * amp;
                        v = System.Math.Min(v, -lattice.Air(x + jx, y + jy, z + jz, br));
                    }
                    if (ops.IsNotEmpty)
                    {
                        v = DigOps.ApplyAll(v, x, y, z, r, ops);
                    }
                    f[fi(p, q, l)] = v;
                    if (v > 0L)
                    {
                        pos0++;
                    }
                    else
                    {
                        neg0++;
                    }
                }
            }
        }
        stage(2);
        // El agua de los acuíferos (§8): solo con el campo de cuevas.
        double ownLo = lo + (1 + pad) * layer;
        double ownHi = ownLo + sl * layer;
        water = ((@field is null) || (!caves)) ? (DigWater)(null) : (DigWater)(DigChunkMesherLib._waterOf(@field, f, nl, b, dirs, np, 1 + pad, pad + n, lo, layer, ownLo, ownHi, uP, vP));
        if (pos0 == 0)
        {
            return empty(DigLinks.All);
        }
        if (neg0 == 0)
        {
            return empty();
        }
        // Los puntos propios de la sección: sin el borde (ni el faldón).
        long links = DigLinks.Of(f, np, 1 + pad, pad + n, 1 + pad, pad + n, 1 + pad, pad + sl);
        // Un vértice por celda que cruza la superficie, en (p, q, l) fraccional.
        long nc = np - 1;
        // celdas: 0..16 (la k va del punto k al k+1)
        long ncl = nl - 1;
        if (DigChunkMesherLib._vertexRoom.Length < nc * nc * ncl)
        {
            DigChunkMesherLib._vertexRoom = new int[nc * nc * ncl];
        }
        int[] vIndex = DigChunkMesherLib._vertexRoom;
        vIndex.FillRange(0L, nc * nc * ncl, -1L);
        long ci(long p, long q, long l)
        {
            return (l * nc + q) * nc + p;
        }
        DartList<double> vp = new DartList<double>();
        // p, q, l fraccionales
        DartList<long> vcell = new DartList<long>();
        // la celda (p, q) de cada vértice
        DartList<long> vlayer = new DartList<long>();
        // y su capa
        var corners = DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
        {
            DartList<long>.Unmodifiable(new long[] { 0L, 0L, 0L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 0L, 0L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 1L, 0L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 1L, 0L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 0L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 0L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 1L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 1L, 1L }),
        });
        var edges = DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
        {
            DartList<long>.Unmodifiable(new long[] { 0L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 2L, 3L }),
            DartList<long>.Unmodifiable(new long[] { 4L, 5L }),
            DartList<long>.Unmodifiable(new long[] { 6L, 7L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 2L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 3L }),
            DartList<long>.Unmodifiable(new long[] { 4L, 6L }),
            DartList<long>.Unmodifiable(new long[] { 5L, 7L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 4L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 5L }),
            DartList<long>.Unmodifiable(new long[] { 2L, 6L }),
            DartList<long>.Unmodifiable(new long[] { 3L, 7L }),
        });
        double[] cv = new double[8L];
        for (long l = 0; l < ncl; l++)
        {
            for (long q = 0; q < nc; q++)
            {
                for (long p = 0; p < nc; p++)
                {
                    long inside = 0;
                    for (long k = 0; k < 8; k++)
                    {
                        var c = corners[k];
                        cv[k] = f[fi(p + c[0], q + c[1], l + c[2])];
                        if (cv[k] > 0L)
                        {
                            inside++;
                        }
                    }
                    if ((inside == 0) || (inside == 8))
                    {
                        continue;
                    }
                    double sp = 0.0;
                    double sq = 0.0;
                    double sll = 0.0;
                    long count = 0;
                    foreach (var e in edges)
                    {
                        double a = cv[e[0]];
                        double bb = cv[e[1]];
                        if ((a > 0L) == (bb > 0L))
                        {
                            continue;
                        }
                        double t = a / (a - bb);
                        var ca = corners[e[0]];
                        var cb = corners[e[1]];
                        sp += ca[0] + (cb[0] - ca[0]) * t;
                        sq += ca[1] + (cb[1] - ca[1]) * t;
                        sll += ca[2] + (cb[2] - ca[2]) * t;
                        count++;
                    }
                    vIndex[ci(p, q, l)] = (int)(D.DivInt(vp.Length, 3));
                    vp.AddAll(DartList<double>.Of(new double[] { p + (sp / count), q + (sq / count), l + (sll / count) }));
                    vcell.AddAll(DartList<long>.Of(new long[] { p, q }));
                    vlayer.Add(l);
                }
            }
        }
        // Posiciones: (u, v, r). Del lado sin vecino, la primera y la última
        // celda de la superficie del suelo se llevan a la línea del borde y al
        // suelo natural (las paredes de las cuevas, no: esas las cierra la
        // sección vecina).
        long vc = D.DivInt(vp.Length, 3);
        var center = VoxelGrid.Direction(face, VoxelGrid.Edge(i0 + (D.DivInt(full, 2))), VoxelGrid.Edge(j0 + (D.DivInt(full, 2))));
        // El origen, en una rejilla de [originGrid] u: los trozos vecinos
        // comparten el mismo (casi siempre) y cada uno es exacto en float32, así
        // la costura entre trozos no abre rendijas de redondeo (líneas negras).
        var c0 = center * @base.RadiusAt(face, VoxelGrid.Edge(i0 + (D.DivInt(full, 2))), VoxelGrid.Edge(j0 + (D.DivInt(full, 2))));
        double snap(double x)
        {
            return D.RoundToDouble((x / DigChunkMesherLib.OriginGrid)) * DigChunkMesherLib.OriginGrid;
        }
        var origin = Vector3.Create(snap(c0.X), snap(c0.Y), snap(c0.Z));
        byte[] snappedV = new byte[vc];
        float[] pos = new float[vc * 3];
        float[] nor = new float[vc * 3];
        float[] col = new float[vc * 4];
        float[] uv = new float[vc * 2];
        var world = DartList<Vector3>.Filled(vc, new Vector3(default(Vector3.CtorZero)));
        // Para la roca por pendiente: cuánto bajo el suelo natural y el color
        // de la piedra en cada vértice.
        double[] belowV = new double[vc];
        float[] rockV = new float[vc * 3];
        byte[] openV = new byte[vc];
        // La mena que asoma en la pared (§13.4): ni el tono de roca la tapa.
        byte[] oreV = new byte[vc];
        // Cuánto bajo el suelo natural (u), si es pared de cueva y si es nieve
        // (para oscurecer la boca por hondura y no dejarla blanca, §13.10).
        double[] depthV = new double[vc];
        byte[] caveV = new byte[vc];
        byte[] snowV = new byte[vc];
        // Roca a cielo abierto (revisión v2.1): en una boca o un barranco de
        // las cuevas, hasta dónde baja el aire desde el cielo en cada columna
        // (el radio de la primera roca bajo el suelo natural). Lo que queda a
        // la vista del cielo es piedra cálida con estratos y relieve; lo de
        // adentro, la roca de cueva.
        // Una ventana de 9 × 9 columnas a 1 u (más ancha que la sección: bajo
        // una saliente de la pared el cielo se ve de costado).
        double[] skyTo = default;
        const long skyN = 9;
        const long skyHalf = 4;
        double skyStep = cs / VoxelGrid.Layer;
        // ~1 u en u, v
        double uMid = VoxelGrid.Edge(i0 + (D.DivInt(full, 2)));
        double vMid = VoxelGrid.Edge(j0 + (D.DivInt(full, 2)));
        if (cave)
        {
            var axis = VoxelGrid.Direction(face, uMid, vMid);
            var near = D.Build(new DartList<DigOp>(), l15_ =>
            {
                foreach (var o in ops)
                {
                    if ((o.Kind == DigOpKind.Carve) && (o.Center - (axis * o.Center.Dot(axis))).Length < o.Radius + 6.5)
                    {
                        l15_.Add(o);
                    }
                }
            });
            skyTo = new double[skyN * skyN];
            for (long j = 0; j < skyN; j++)
            {
                for (long i = 0; i < skyN; i++)
                {
                    double u = uMid + (i - skyHalf) * skyStep;
                    double v = vMid + (j - skyHalf) * skyStep;
                    var d = VoxelGrid.Direction(face, u, v);
                    double br = @base.RadiusAt(face, u, v);
                    double r = br + 0.2;
                    if (near.IsNotEmpty)
                    {
                        while (r > lo - 1L)
                        {
                            if (DigOps.ApplyAll(br - r, d.X * r, d.Y * r, d.Z * r, r, near) > 0L)
                            {
                                break;
                            }
                            r -= 0.5;
                        }
                    }
                    skyTo[j * skyN + i] = r;
                }
            }
        }
        // Si el punto (u, v, r) ve el cielo: alguna columna a menos de 3 u baja
        // abierta hasta su altura.
        bool openSky(double u, double v, double r)
        {
            double[] sky = skyTo;
            if (sky is null)
            {
                return false;
            }
            double fi2 = ((u - uMid) / skyStep) + skyHalf;
            double fj = ((v - vMid) / skyStep) + skyHalf;
            long i02 = System.Math.Max(0L, D.Ceil((fi2 - 3L)));
            long i1 = System.Math.Min(skyN - 1, D.Floor((fi2 + 3L)));
            long j02 = System.Math.Max(0L, D.Ceil((fj - 3L)));
            long j1 = System.Math.Min(skyN - 1, D.Floor((fj + 3L)));
            for (long j = j02; j <= j1; j++)
            {
                for (long i = i02; i <= i1; i++)
                {
                    double di = i - fi2;
                    double dj = j - fj;
                    if (di * di + dj * dj > 9L)
                    {
                        continue;
                    }
                    if (r >= sky[j * skyN + i] - 1.0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        double uEdge0 = VoxelGrid.Edge(i0);
        double uEdge1 = VoxelGrid.Edge(i0 + full);
        double vEdge0 = VoxelGrid.Edge(j0);
        double vEdge1 = VoxelGrid.Edge(j0 + full);
        long touches = 0;
        double[] rgb = new double[3L];
        double[] shade = new double[3L];
        for (long k = 0; k < vc; k++)
        {
            double fp = vp[k * 3];
            double fq = vp[k * 3 + 1];
            double fl = vp[k * 3 + 2];
            double u = uP(0L) + fp * cs * st;
            double v = vP(0L) + fq * cs * st;
            double r = lo + fl * layer;
            bool snapped = false;
            long cellP = vcell[k * 2];
            long cellQ = vcell[k * 2 + 1];
            long cellL = vlayer[k];
            double g0 = @base.RadiusAt(face, u, v);
            // Solo la superficie del suelo (y lo picado cerca de ella) se pega al
            // parche del costado.
            bool nearGround = r > g0 - 1.0;
            if (nearGround)
            {
                if (cellP <= pad && ((sides & DigSides.LowI) == 0))
                {
                    u = uEdge0;
                    snapped = true;
                }
                else if (cellP >= nc - 1 - pad && ((sides & DigSides.HighI) == 0))
                {
                    u = uEdge1;
                    snapped = true;
                }
                if (cellQ <= pad && ((sides & DigSides.LowJ) == 0))
                {
                    v = vEdge0;
                    snapped = true;
                }
                else if (cellQ >= nc - 1 - pad && ((sides & DigSides.HighJ) == 0))
                {
                    v = vEdge1;
                    snapped = true;
                }
            }
            if (!snapped)
            {
                // Solo la celda que cruza el borde: las de más afuera (el punto de
                // más de la media resolución) están enteras en la vecina, y
                // marcarlas traía vecinas vacías (`cuevas_v2.md` §5).
                if (cellP == pad)
                {
                    touches |= DigSides.LowI;
                }
                if (cellP == (nc - 1 - pad))
                {
                    touches |= DigSides.HighI;
                }
                if (cellQ == pad)
                {
                    touches |= DigSides.LowJ;
                }
                if (cellQ == (nc - 1 - pad))
                {
                    touches |= DigSides.HighJ;
                }
            }
            if (cellL == pad)
            {
                touches |= DigSides.Low;
            }
            if (cellL == (ncl - 1 - pad))
            {
                touches |= DigSides.High;
            }
            (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(face, u, v);
            if (snapped)
            {
                r = g.Radius;
                snappedV[k] = (byte)(1L);
            }
            var d = VoxelGrid.Direction(face, u, v);
            var w = d * (snapped ? r : r + DigChunkMesherLib.DigLift);
            world[k] = w;
            pos[k * 3] = (float)(w.X - origin.X);
            pos[k * 3 + 1] = (float)(w.Y - origin.Y);
            pos[k * 3 + 2] = (float)(w.Z - origin.Z);
            // Color: el del terreno cerca de la superficie natural; más hondo (o
            // sumado), el del material (§3).
            double ground = g.Radius;
            // Las paredes y el techo de un hoyo son del material de adentro
            // aunque estén cerca de la superficie (si no, quedaban verdes y a la
            // sombra casi negras); lo aplanado, de la capa de arriba sin pasto.
            var r16_ = DigOps.MaterialWith(w.X, w.Y, w.Z, ground, ops, (long depth) => DigRules.Layer(g.Biome, g.Color, depth), DigRules.FlatTop(g.Biome, g.Color));
            // En una pared, medio paso al costado son diez unidades «de hondo»: la cara
            // salía a manchas de tierra y de cueva. Si el suelo natural pasa por esta
            // celda y nadie la picó, es superficie (`worldgen.md` §23).
            if (!r16_.Added && r16_.Dug < 0.25 && System.Math.Abs(r - ground) > 0.03)
            {
                long at = cellQ * np + cellP;
                double lowest = System.Math.Min(System.Math.Min(b[at], b[at + 1]), System.Math.Min(b[at + np], b[at + np + 1]));
                double highest = System.Math.Max(System.Math.Max(b[at], b[at + 1]), System.Math.Max(b[at + np], b[at + np + 1]));
                if (highest - lowest > CliffStep && r > lowest - 0.3 && r < highest + 0.3)
                {
                    ground = r;
                    r16_ = DigOps.MaterialWith(w.X, w.Y, w.Z, ground, ops, (long depth) => DigRules.Layer(g.Biome, g.Color, depth), DigRules.FlatTop(g.Biome, g.Color));
                }
            }
            double above = r - ground;
            var m0 = r16_.M;
            bool added = r16_.Added;
            double dug0 = r16_.Dug;
            // La pared de una cueva de ruido es roca de cueva (`cuevas_v2.md` §7).
            // Lo que ve el cielo (una boca, un barranco) no es pared de cueva
            // aunque esté hondo.
            bool open = openSky(u, v, r);
            // En una entrada (§13.7), todo lo que está bajo el suelo natural es
            // pared de la cueva (roca; al cielo, roca al aire).
            bool entrance = windowed && (!added) && (-above) > 0.4 && @field.TopAt(w.X, w.Y, w.Z, ground) < CaveField.Top - 0.5;
            bool noiseWall = (!added) && (!open) && ((-above) > ceiling - 1L || entrance);
            double dug = (noiseWall || entrance) ? System.Math.Max(dug0, 1.0) : dug0;
            bool inCave = (cave || noiseWall) && (!open);
            // Las vetas de la piedra (§14), en el punto de la superficie.
            var m = DigOres.Refine(seed, m0, added, w.X, w.Y, w.Z, -above, cave: inCave ? 1.0 : 0.0);
            DigChunkMesherLib._color(m, g.Color, above, added, dug, rgb);
            // En la pared de una cueva la mena asoma en puntos aislados (§15.3):
            // fuera de ellos, piedra.
            bool speck = DigOres.WallSpeck(w.X, w.Y, w.Z);
            if (inCave && dug > 0L && (m != m0) && (!speck))
            {
                DigChunkMesherLib._color(m0, g.Color, above, added, dug, rgb);
            }
            double cr = rgb[0];
            double cg = rgb[1];
            double cb = rgb[2];
            DigOres.WallShadeInto(w.X, w.Y, w.Z, shade);
            double kr = shade[0];
            double kg = shade[1];
            double kb = shade[2];
            bool ore = inCave && dug > 0L && (m != m0) && speck;
            if (ore)
            {
                oreV[k] = (byte)(1L);
            }
            // Y la piedra de la pared varía de tono: se lee como roca (§15.3).
            if (inCave && dug > 0L && (m0 == DigMaterial.Stone))
            {
                // Más oscura y fría que la piedra de afuera: roca de cueva, no el
                // lila claro de antes (`cuevas_v2.md` §7).
                cr *= kr * DigChunkMesherLib.CaveRockShade.Item1;
                cg *= kg * DigChunkMesherLib.CaveRockShade.Item2;
                cb *= kb * DigChunkMesherLib.CaveRockShade.Item3;
            }
            // A cielo abierto: gris tibio con estratos (bandas por la altura, que
            // ondulan con el tono de la pared).
            if (open && dug > 0L && (m0 == DigMaterial.Stone))
            {
                double strata = 0.88 + 0.12 * System.Math.Sin(r * ((2L * System.Math.PI) / 1.7) + kr * 9.0);
                cr *= kr * DigChunkMesherLib.OpenRockWarm.Item1 * strata;
                cg *= kg * DigChunkMesherLib.OpenRockWarm.Item2 * strata;
                cb *= kb * DigChunkMesherLib.OpenRockWarm.Item3 * strata;
            }
            belowV[k] = inCave ? -1.0 : -above;
            depthV[k] = -above;
            if (inCave)
            {
                caveV[k] = (byte)(1L);
            }
            if ((m0 == DigMaterial.Snow) || ((m0 == DigMaterial.Sod) && (DigRules.Looks(g.Color) == DigMaterial.Snow)))
            {
                snowV[k] = (byte)(1L);
            }
            if (open)
            {
                openV[k] = (byte)(1L);
            }
            {
                var (sr, sg, sb) = DigRules.Color(DigMaterial.Stone, g.Color);
                // A cielo abierto, gris tibio con estratos.
                var (wr, wg, wb) = open ? DigChunkMesherLib.OpenRockWarm : (1.0, 1.0, 1.0);
                double strata = open ? 0.88 + 0.12 * System.Math.Sin(r * ((2L * System.Math.PI) / 1.7) + kr * 9.0) : 1.0;
                rockV[k * 3] = (float)(sr * kr * wr * strata);
                rockV[k * 3 + 1] = (float)(sg * kg * wg * strata);
                rockV[k * 3 + 2] = (float)(sb * kb * wb * strata);
            }
            col[k * 4] = (float)(cr);
            col[k * 4 + 1] = (float)(cg);
            col[k * 4 + 2] = (float)(cb);
            // La pared de una cueva va por la piedra tallada de `terrain.fmat`
            // (alfa 0,55; las rocas de la escenografía van con 0,6): caras
            // planas que se marcan aun sin sol, vetas y grietas; con el alfa 1
            // del suelo se veía lisa (§15.3).
            col[k * 4 + 3] = (float)((inCave && (dug >= 0.25 || added)) ? (ore ? DigChunkMesherLib.OreAlpha : 0.55) : (open && (dug >= 0.25 || added)) ? DigChunkMesherLib.OpenRockAlpha : 1.0);
            uv[k * 2] = (float)(0.0);
            uv[k * 2 + 1] = (float)(10.0);
            // terreno sin copas (`scenery_v2.md` §19)
        }
        // Caras: por cada arista propia que cruza la superficie, un cuadro con
        // los vértices de las 4 celdas de alrededor, de frente al aire.
        DartList<long> idx = new DartList<long>();
        var nacc = DartList<Vector3>.Generate(vc, (long _1) => new Vector3(default(Vector3.CtorZero)));
        Vector3 pointAt(long p, long q, long l)
        {
            return dirs[q * np + p] * (lo + l * layer);
        }
        // Hacia dónde mira cada cuadro sale de la rejilla (de qué lado está la
        // roca y si (p, q, l) es derecha o zurda en esta cara), no de la normal
        // de su primer triángulo: en el borde de un hoyo el cuadro se dobla, esa
        // normal salía al revés y las dos caras quedaban de espaldas; el motor no
        // las dibuja y se veía a través del suelo (`picar.md` §5.2).
        var o0 = pointAt(0L, 0L, 0L);
        bool right = (pointAt(1L, 0L, 0L) - o0).Cross(pointAt(0L, 1L, 0L) - o0).Dot(pointAt(0L, 0L, 1L) - o0) > 0L;
        // Tres vectores para todos los triángulos (`rendimiento.md` §10.21).
        var ea = new Vector3(default(Vector3.CtorZero));
        var eb = new Vector3(default(Vector3.CtorZero));
        var fn = new Vector3(default(Vector3.CtorZero));
        void tri(long a, long b2, long c)
        {
            var x = world[a];
            ea.SetFrom(world[b2]);
            ea.Sub(x);
            eb.SetFrom(world[c]);
            eb.Sub(x);
            ea.CrossInto(eb, fn);
            // En una pendiente la superficie cruza varias capas en la misma
            // columna del borde: al llevarlas todas a la línea del borde y al
            // suelo, sus triángulos se doblan y miran hacia abajo (negros, y
            // oscurecían las normales de alrededor). Esos van dados vuelta, de
            // cara al aire, y sin sumar a las normales: sin ellos quedaba una
            // rendija junto al borde por donde se veía el parche hundido (el
            // borde de un trozo es la normal del suelo natural igual).
            if ((long)snappedV[a] + (long)snappedV[b2] + (long)snappedV[c] > 0 && fn.Dot(x) <= 0L)
            {
                if (fn.Length2 > 1e-14)
                {
                    idx.Add(a);
                    idx.Add(c);
                    idx.Add(b2);
                }
                return;
            }
            idx.Add(a);
            idx.Add(b2);
            idx.Add(c);
            nacc[a].Add(fn);
            nacc[b2].Add(fn);
            nacc[c].Add(fn);
        }
        void quad(long a, long b2, long c, long d, bool flip)
        {
            if (a < 0 || b2 < 0 || c < 0 || d < 0)
            {
                return;
            }
            // Todo sobre la línea del borde: un cuadro sin área (volteado al azar).
            if (((long)snappedV[a] + (long)snappedV[b2] + (long)snappedV[c] + (long)snappedV[d]) == 4)
            {
                return;
            }
            if (flip)
            {
                tri(a, c, b2);
                tri(a, d, c);
            }
            else
            {
                tri(a, b2, c);
                tri(a, c, d);
            }
        }
        // Las aristas propias: capas 1..64 (la 0 y la 65 son de las vecinas);
        // con faldón, también la primera fila de la vecina de ese lado.
        long from(long side)
        {
            return 1 + pad - (((skirt & side) != 0) ? 1L : 0L);
        }
        long to(long side, long last)
        {
            return last + pad + (((skirt & side) != 0) ? 1L : 0L);
        }
        long pFrom = from(DigSides.LowI);
        long pTo = to(DigSides.HighI, n);
        long qFrom = from(DigSides.LowJ);
        long qTo = to(DigSides.HighJ, n);
        long lFrom = from(DigSides.Low);
        long lTo = to(DigSides.High, sl);
        for (long l = lFrom; l <= lTo; l++)
        {
            for (long q = qFrom; q <= qTo; q++)
            {
                for (long p = pFrom; p <= pTo; p++)
                {
                    double f0 = f[fi(p, q, l)];
                    // Radial: (p, q, l)–(p, q, l+1).
                    double f1 = f[fi(p, q, l + 1)];
                    if ((f0 > 0L) != (f1 > 0L))
                    {
                        quad((long)vIndex[ci(p - 1, q - 1, l)], (long)vIndex[ci(p, q - 1, l)], (long)vIndex[ci(p, q, l)], (long)vIndex[ci(p - 1, q, l)], (f0 > 0L) != right);
                    }
                    // A lo largo de p: (p, q, l)–(p+1, q, l).
                    if (p + 1 < np)
                    {
                        double f2 = f[fi(p + 1, q, l)];
                        if ((f0 > 0L) != (f2 > 0L))
                        {
                            quad((long)vIndex[ci(p, q - 1, l - 1)], (long)vIndex[ci(p, q, l - 1)], (long)vIndex[ci(p, q, l)], (long)vIndex[ci(p, q - 1, l)], (f0 > 0L) != right);
                        }
                    }
                    // A lo largo de q: (p, q, l)–(p, q+1, l).
                    if (q + 1 < np)
                    {
                        double f2 = f[fi(p, q + 1, l)];
                        if ((f0 > 0L) != (f2 > 0L))
                        {
                            quad((long)vIndex[ci(p - 1, q, l - 1)], (long)vIndex[ci(p, q, l - 1)], (long)vIndex[ci(p, q, l)], (long)vIndex[ci(p - 1, q, l)], (f0 > 0L) == right);
                        }
                    }
                }
            }
        }
        DigChunkMesherLib.DropLooseTriangles(idx, vc, vcell, nc, layers: vlayer, ncl: ncl, border: 1 + pad);
        Crag crag = null;
        foreach (var o in ops) crag ??= o.Crag;
        if (idx.IsEmpty)
        {
            return empty(links);
        }
        for (long k = 0; k < vc; k++)
        {
            var v = nacc[k];
            if ((long)snappedV[k] == 1)
            {
                // En el borde, la normal del suelo natural: la misma que el parche
                // vecino (sin costura de luz) y sin los dobleces de la pendiente.
                v.SetFrom(DigChunkMesherLib._baseNormal(@base, face, world[k]));
            }
            else if (v.Length2 > 1e-30)
            {
                v.Normalize();
            }
            else
            {
                v.SetFrom(world[k].Normalized());
            }
            nor[k * 3] = (float)(v.X);
            nor[k * 3 + 1] = (float)(v.Y);
            nor[k * 3 + 2] = (float)(v.Z);
            // Roca por pendiente (`cuevas_v2.md` §4): una pared de más de ~50°
            // a más de 2 u bajo el suelo (barranco, boca, hoyo hondo) es piedra
            // tallada, no pasto ni tierra; el pasto queda en el borde de arriba.
            double below = belowV[k];
            // Desde 2 u bajo el suelo (un hoyo del jugador sigue de su material);
            // en una boca o un barranco de las cuevas, desde 0,3 u: el labio es
            // de roca y se lee de lejos (§13.10).
            double from2 = (((long)openV[k] == 1) || windowed) ? DigChunkMesherLib.RimFrom : 2.0;
            if (below > from2)
            {
                var w = world[k];
                double len = w.Length;
                double slope = (v.X * w.X + v.Y * w.Y + v.Z * w.Z) / len;
                double t = (1L - DigChunkMesherLib._unit((slope - 0.6) / 0.2)) * DigChunkMesherLib._unit(below - from2);
                if (t > 0L && ((long)oreV[k] == 0))
                {
                    for (long c = 0; c < 3; c++)
                    {
                        col[k * 4 + c] = (float)((double)col[k * 4 + c] + (((double)rockV[k * 3 + c] - (double)col[k * 4 + c]) * t));
                    }
                    // La de una boca o un barranco, roca al sol (`terrain.fmat`).
                    if (t > 0.5)
                    {
                        col[k * 4 + 3] = (float)(((long)openV[k] == 1) ? DigChunkMesherLib.OpenRockAlpha : 0.55);
                    }
                }
            }
            // En una boca, la nieve (también la de la pared de cueva, que va con
            // el material de la capa) pasa a roca aunque sea poco empinada: si no,
            // la boca se leía como un cuenco blanco (§13.10).
            if (windowed && ((long)snowV[k] == 1) && ((long)oreV[k] == 0) && depthV[k] > DigChunkMesherLib.RimFrom)
            {
                double t = DigChunkMesherLib._unit(depthV[k] - DigChunkMesherLib.RimFrom);
                for (long c = 0; c < 3; c++)
                {
                    col[k * 4 + c] = (float)((double)col[k * 4 + c] + (((double)rockV[k * 3 + c] - (double)col[k * 4 + c]) * t));
                }
                if (t > 0.5)
                {
                    col[k * 4 + 3] = (float)(((long)openV[k] == 1) ? DigChunkMesherLib.OpenRockAlpha : 0.55);
                }
            }
            // La entrada de un peñasco (§15.11): roca, y más oscura hacia adentro.
            if (crag is not null && (long)oreV[k] == 0)
            {
                var w = world[k];
                double inside = crag.Depth(w.X, w.Y, w.Z, w.Length);
                if (inside > 0)
                {
                    bool painted = (double)rockV[k * 3] + (double)rockV[k * 3 + 1] + (double)rockV[k * 3 + 2] > 0.01;
                    for (long c = 0; c < 3; c++)
                    {
                        double own = (double)col[k * 4 + c];
                        col[k * 4 + c] = (float)((painted ? own + ((double)rockV[k * 3 + c] - own) * inside : own) * (1 - 0.8 * inside));
                    }
                }
            }
            // Una entrada se oscurece hacia adentro, por la hondura bajo el suelo
            // natural: de afuera se lee como boca negra, no como roca al sol
            // (§13.10).
            if (windowed && ((long)caveV[k] == 1) && ((long)oreV[k] == 0))
            {
                double x = DigChunkMesherLib._unit((depthV[k] - DigChunkMesherLib.MouthDarkFrom) / DigChunkMesherLib.MouthDarkSpan);
                // Más adentro ya no se la ve desde afuera: vuelve al tono de cueva (si
                // no, quien iba por la garganta pisaba un suelo negro).
                double back = 1L - DigChunkMesherLib._unit((depthV[k] - 9.0) / 5.0);
                double dark = 1L - DigChunkMesherLib.MouthDarkest * x * x * (3L - 2L * x) * back;
                for (long c = 0; c < 3; c++)
                {
                    col[k * 4 + c] = (float)((double)col[k * 4 + c] * dark);
                }
            }
        }
        // La luz horneada (§13): si hay roca (de cueva o al aire), en el canal
        // `uv` de sus vértices; y los puntos de cueva (hongos) de la rejilla de
        // luz.
        float[] spots = default;
        bool rock = false;
        for (long k = 0; k < vc && (!rock); k++)
        {
            if ((double)col[k * 4 + 3] < 0.8)
            {
                rock = true;
            }
        }
        if ((rock || (lattice is not null)) && DigChunkMesherLib.DigBakeLight)
        {
            stage(3);
            var (light, own) = DigChunkMesherLib._bakeLight(@base, @field, ops, dirs, np, ownLo, ownHi, seed, chunk, section);
            if (rock)
            {
                double[] lit = new double[2L];
                for (long k = 0; k < vc; k++)
                {
                    if ((double)col[k * 4 + 3] >= 0.8)
                    {
                        continue;
                    }
                    var w = world[k];
                    light.VertexInto(w.X, w.Y, w.Z, (double)nor[k * 3], (double)nor[k * 3 + 1], (double)nor[k * 3 + 2], lit);
                    // uv.y entre 2 y 3: la marca de roca horneada (`terrain.fmat`; la
                    // alfombra de copas va con 10 o más; las hojas, de 0 a 1).
                    uv[k * 2] = (float)(lit[0]);
                    uv[k * 2 + 1] = (float)(DigChunkMesherLib.BakedMark + lit[1]);
                }
            }
            spots = own;
        }
        stage(4);
        (float[] Col, float[] Nor, float[] Pos, float[] Uv) hem = DigChunkMesherLib._hem(idx, snappedV, world, origin, pos, nor, col, uv, st);
        return new DigChunkMesh(key, origin, hem.Pos, hem.Nor, hem.Col, hem.Uv, DartTyped.Uint32ListFromList(idx), touches: touches, buildUs: watch.ElapsedMicroseconds, spots: spots, links: links, water: water);
    }

    /// <summary>
    /// Cuánto baja la falda del borde de los trozos (u) en una malla de
    /// resolución [stride] (`cuevas_v2.md` §13.12): de más lejos, el terreno de
    /// al lado es más grueso y se separa más.
    /// </summary>
    public static double DigHemDepth(long stride)
    {
        return 0.4 * stride;
    }

    /// <summary>
    /// Cuelga una falda de las aristas sueltas del borde con el terreno (sus
    /// dos vértices llevados a la línea del borde, [snapped]): el terreno de
    /// alturas de al lado es más grueso, no pasa por los mismos puntos y,
    /// mirando de costado, por esa rendija se veía por debajo del suelo.
    /// Agrega sus triángulos a [idx] y devuelve los vértices con los suyos.
    /// </summary>
    public static (float[] Col, float[] Nor, float[] Pos, float[] Uv) _hem(DartList<long> idx, byte[] snapped, DartList<Vector3> world, Vector3 origin, float[] pos, float[] nor, float[] col, float[] uv, long stride)
    {
        var edges = new DartSet<(long, long)>();
        for (long t = 0; t < idx.Length; t += 3L)
        {
            for (long q = 0; q < 3; q++)
            {
                long a = idx[t + q];
                long b = idx[t + (D.Mod((q + 1), 3))];
                if (((long)snapped[a] == 0) || ((long)snapped[b] == 0))
                {
                    continue;
                }
                // La misma arista al revés: la comparten dos triángulos.
                if (!edges.Remove((b, a)))
                {
                    edges.Add((a, b));
                }
            }
        }
        if (edges.IsEmpty)
        {
            return (Col: col, Nor: nor, Pos: pos, Uv: uv);
        }
        var low = new DartMap<long, long>();
        foreach (var it17_ in edges)
        {
            long a = it17_.Item1;
            long b = it17_.Item2;
            low.PutIfAbsent(a, () => snapped.Length + low.Length);
            low.PutIfAbsent(b, () => snapped.Length + low.Length);
        }
        float[] grow(float[] a, long n)
        {
            float[] b = new float[a.Length + low.Length * n];
            b.SetAll(0L, a);
            foreach (var e in low.Entries)
            {
                for (long c = 0; c < n; c++)
                {
                    b[D.L(e.Value) * n + c] = (float)((double)a[D.L(e.Key) * n + c]);
                }
            }
            return b;
        }
        float[] p = grow(pos, 3L);
        double depth = DigChunkMesherLib.DigHemDepth(stride);
        foreach (var e in low.Entries)
        {
            var w = world[D.L(e.Key)] * (1L - (depth / world[D.L(e.Key)].Length));
            p[D.L(e.Value) * 3] = (float)(w.X - origin.X);
            p[D.L(e.Value) * 3 + 1] = (float)(w.Y - origin.Y);
            p[D.L(e.Value) * 3 + 2] = (float)(w.Z - origin.Z);
        }
        foreach (var it18_ in edges)
        {
            long a = it18_.Item1;
            long b = it18_.Item2;
            idx.AddAll(DartList<long>.Of(new long[] { a, low.Get(a).Value, b, b, low.Get(a).Value, low.Get(b).Value }));
        }
        return D.Let<(float[], float[], float[], float[]), (float[] Col, float[] Nor, float[] Pos, float[] Uv)>((p, grow(nor, 3L), grow(col, 4L), grow(uv, 2L)), static r_ => (Col: r_.Item3, Nor: r_.Item2, Pos: r_.Item1, Uv: r_.Item4));
    }

    /// <summary>
    /// Hornea la luz de la sección (§13.1) en la caja de sus puntos propios
    /// ([ownLo]..[ownHi] de radio en las columnas [dirs]) más el margen, y
    /// devuelve también sus puntos de cueva (§13.3): los de la rejilla de
    /// luz cuyo lugar cae en esta sección (x, y, z, piso 0 / techo 1).
    /// </summary>
    public static (CaveLight, float[]) _bakeLight(DigBase @base, CaveField @field, DartList<DigOp> ops, DartList<Vector3> dirs, long np, double ownLo, double ownHi, long seed, long chunk, long section)
    {
        double x0 = DartDouble.Infinity;
        double y0 = DartDouble.Infinity;
        double z0 = DartDouble.Infinity;
        double x1 = -DartDouble.Infinity;
        double y1 = -DartDouble.Infinity;
        double z1 = -DartDouble.Infinity;
        foreach (long k in DartList<long>.Of(new long[] { 0L, np - 1, np * (np - 1), np * np - 1 }))
        {
            foreach (double r in DartList<double>.Of(new double[] { ownLo, ownHi }))
            {
                var w = dirs[k] * r;
                x0 = System.Math.Min(x0, w.X);
                y0 = System.Math.Min(y0, w.Y);
                z0 = System.Math.Min(z0, w.Z);
                x1 = System.Math.Max(x1, w.X);
                y1 = System.Math.Max(y1, w.Y);
                z1 = System.Math.Max(z1, w.Z);
            }
        }
        var d = new Vector3(default(Vector3.CtorZero));
        // El suelo natural y la densidad sin lo picado (las cuevas de ruido).
        // [fine]: con el campo suavizado (la pared de verdad, para poner los
        // hongos); si no, el aproximado de la rejilla de luz.
        // Quedan en [nat]: el suelo y la densidad (sin un registro por celda).
        double[] nat = new double[2L];
        double[] uvAt = new double[2L];
        void natural(double x, double y, double z, bool fine = false)
        {
            d.SetValues(x, y, z);
            double r = d.Length;
            d.Scale(1L / r);
            long face = VoxelGrid.FaceUvInto(d, uvAt);
            double br = @base.RadiusAt(face, uvAt[0], uvAt[1]);
            double v = br - r;
            if ((@field is not null) && v > CaveField.EntranceTop && (v > CaveField.Top || v > @field.TopAt(x, y, z, br)))
            {
                v = System.Math.Min(v, -(fine ? @field.Air(x, y, z, br) : @field.AirCoarse(x, y, z, br)));
            }
            nat[0] = br;
            nat[1] = v;
        }
        // En el centro de una celda, con la de este trabajo si ya se muestreó.
        // Devuelve su lugar en la tabla (un entero: sin basura por celda).
        var cells = DigChunkMesherLib._lightCells ?? new LightCells();
        long cellNatural(long gi, long gj, long gk)
        {
            long hit = cells.Find(gi, gj, gk);
            if (hit >= 0)
            {
                return hit;
            }
            natural((gi + 0.5) * CaveLight.Cell, (gj + 0.5) * CaveLight.Cell, (gk + 0.5) * CaveLight.Cell);
            return cells.Put(gi, gj, gk, nat[0], nat[1]);
        }
        long cellAt(long gi, long gj, long gk)
        {
            long s = cellNatural(gi, gj, gk);
            double v = cells.DensityAt(s);
            // Roca maciza y sin nada picado: ni la raíz.
            if (ops.IsEmpty && v > 0L)
            {
                return 0;
            }
            double x = (gi + 0.5) * CaveLight.Cell;
            double y = (gj + 0.5) * CaveLight.Cell;
            double z = (gk + 0.5) * CaveLight.Cell;
            double r = System.Math.Sqrt(x * x + y * y + z * z);
            if (ops.IsNotEmpty)
            {
                v = DigOps.ApplyAll(v, x, y, z, r, ops);
            }
            if (v > 0L)
            {
                return 0;
            }
            return (r > cells.GroundAt(s)) ? 2L : 1L;
        }
        DartList<double> own = new DartList<double>();
        DartList<(long, long, long)> emitters(CaveLight l)
        {
            if (@field is null)
            {
                return new DartList<(long, long, long)>();
            }
            DartList<(long, long, long)> @out = new DartList<(long, long, long)>();
            for (long k = 0; k < l.Nz; k++)
            {
                for (long j = 0; j < l.Ny; j++)
                {
                    for (long i = 0; i < l.Nx; i++)
                    {
                        if ((long)l.Air[l.Index(i, j, k)] == 0)
                        {
                            continue;
                        }
                        long gi = l.Gx0 + i;
                        long gj = l.Gy0 + j;
                        long gk = l.Gz0 + k;
                        // Primero la suerte (barata): la de piso o la de techo.
                        long hf = DigChunkMesherLib._spotHash(seed, gi, gj, gk * 4 + 1);
                        long hc = DigChunkMesherLib._spotHash(seed, gi, gj, gk * 4 + 2);
                        bool maybeFloor = ((double)(hf & 0xFFFF) / 0x10000) < DigChunkMesherLib.SpotFloorOdds;
                        bool maybeCeiling = ((double)(hc & 0xFFFF) / 0x10000) < DigChunkMesherLib.SpotCeilingOdds;
                        if ((!maybeFloor) && (!maybeCeiling))
                        {
                            continue;
                        }
                        // De las cuevas de ruido, sin lo picado (picar no los mueve).
                        double cx = l.Cx(i);
                        double cy = l.Cy(j);
                        double cz = l.Cz(k);
                        long s = cellNatural(gi, gj, gk);
                        double br = cells.GroundAt(s);
                        if (cells.DensityAt(s) > 0L)
                        {
                            continue;
                        }
                        double len = System.Math.Sqrt(cx * cx + cy * cy + cz * cz);
                        if (br - len < CaveField.Top + 1L)
                        {
                            continue;
                        }
                        bool rockAt((long, long, long) c)
                        {
                            return cells.DensityAt(cellNatural(c.Item1, c.Item2, c.Item3)) > 0L;
                        }
                        (long, long, long) below = CaveLight.Below(gi, gj, gk);
                        (long, long, long) above = CaveLight.Above(gi, gj, gk);
                        bool rockBelow = rockAt(below);
                        bool rockAbove = rockAt(above);
                        // Piso: roca abajo y hueco arriba; techo: al revés.
                        bool floor = maybeFloor && rockBelow && (!rockAbove);
                        bool ceiling = (!floor) && maybeCeiling && rockAbove && (!rockBelow);
                        if ((!floor) && (!ceiling))
                        {
                            continue;
                        }
                        // No todos alumbran: [spotGlowOdds] (los hongos que brillan); la
                        // luz queda en charcos y lo demás a oscuras (§13.3).
                        if ((DigChunkMesherLib._spotHash(seed, gi, gj, gk * 4 + 3) & 0xFFFF) < DigChunkMesherLib.SpotGlowOdds * 0x10000L)
                        {
                            @out.Add((gi, gj, gk));
                        }
                        // Su lugar (solo si puede ser de esta sección: a menos de una
                        // celda de su caja): la pared a lo largo de la vertical
                        // (bisección).
                        const double pad = 2.0;
                        if (cx < x0 - pad || cx > x1 + pad || cy < y0 - pad || cy > y1 + pad || cz < z0 - pad || cz > z1 + pad)
                        {
                            continue;
                        }
                        var up = Vector3.Create(cx, cy, cz);
                        up.Scale(1L / len);
                        double sign = floor ? -1.0 : 1.0;
                        double a = 0.0;
                        double b = CaveLight.Cell * 1.2;
                        // La celda es hueco en la aproximada; en la de verdad, también.
                        natural(cx, cy, cz, fine: true);
                        if (nat[1] > 0L)
                        {
                            continue;
                        }
                        natural(cx + up.X * sign * b, cy + up.Y * sign * b, cz + up.Z * sign * b, fine: true);
                        if (nat[1] <= 0L)
                        {
                            continue;
                        }
                        for (long it = 0; it < 10; it++)
                        {
                            double m = (a + b) / 2L;
                            natural(cx + up.X * sign * m, cy + up.Y * sign * m, cz + up.Z * sign * m, fine: true);
                            if (nat[1] > 0L)
                            {
                                b = m;
                            }
                            else
                            {
                                a = m;
                            }
                        }
                        double px = cx + up.X * sign * a;
                        double py = cy + up.Y * sign * a;
                        double pz = cz + up.Z * sign * a;
                        var pd = Vector3.Create(px, py, pz);
                        double pr = pd.Length;
                        (long Face, double U, double V) f = VoxelGrid.FaceUv(D.Also(pd, o19_ => { o19_.Scale(1L / pr); }));
                        if (VoxelGrid.ChunkAtUv(f.Face, f.U, f.V) != chunk)
                        {
                            continue;
                        }
                        if (VoxelGrid.SectionOfLayer(VoxelGrid.LayerAt(@base.PlanetRadius, pr)) != section)
                        {
                            continue;
                        }
                        own.AddAll(DartList<double>.Of(new double[]
                        {
                            px,
                            py,
                            pz,
                            floor ? DigChunkMesherLib.SpotFloor : DigChunkMesherLib.SpotCeiling,
                        }));
                    }
                }
            }
            return @out;
        }
        var light = CaveLight.Bake(x0, y0, z0, x1, y1, z1, cellAt: cellAt, emitters: emitters);
        return (light, own.IsEmpty ? (float[])(null) : (float[])(DartTyped.Float32ListFromList(own)));
    }

    public static long _spotHash(long a, long b, long c, long d)
    {
        long h = 0x27D4EB2F ^ a;
        h = ((h ^ b) * 0x9E3779B1L) & 0x3FFFFFFF;
        h ^= D.Shr(h, 15);
        h = ((h ^ c) * 0x9E3779B1L) & 0x3FFFFFFF;
        h ^= D.Shr(h, 15);
        h = ((h ^ d) * 0x9E3779B1L) & 0x3FFFFFFF;
        return h ^ (D.Shr(h, 15));
    }

    /// <summary>
    /// Quita de [idx] los pedazos sueltos (unidos por vértices compartidos)
    /// chicos y lejos del borde del trozo ([vcell]: la celda (p, q) de cada
    /// vértice; las celdas 0 y [nc] − 1 son el borde).
    ///
    /// [layers] (con [ncl] capas de celdas): las capas de cada vértice; las
    /// del borde de arriba y de abajo de una sección también son borde.
    /// </summary>
    public static void DropLooseTriangles(DartList<long> idx, long vc, DartList<long> vcell, long nc, DartList<long> layers = null, long ncl = 0, long border = 1)
    {
        var parent = DartList<long>.Generate(vc, (long k) => k);
        long find(long a)
        {
            while (parent[a] != a)
            {
                parent[a] = parent[parent[a]];
                a = parent[a];
            }
            return a;
        }
        for (long t = 0; t < idx.Length; t += 3L)
        {
            long a = find(idx[t]);
            for (long s = 1; s < 3; s++)
            {
                long b = find(idx[t + s]);
                if (a != b)
                {
                    parent[b] = a;
                }
            }
        }
        var count = new DartMap<long, long>();
        var edge = new DartSet<long>();
        for (long t = 0; t < idx.Length; t += 3L)
        {
            long r = find(idx[t]);
            count[r] = (count.Get(r) ?? 0) + 1;
        }
        for (long k = 0; k < vc; k++)
        {
            long p = vcell[k * 2];
            long q = vcell[k * 2 + 1];
            if (p <= border || q <= border || p >= nc - 1 - border || q >= nc - 1 - border)
            {
                edge.Add(find(k));
            }
            else if ((layers is not null) && (layers[k] <= border || layers[k] >= ncl - 1 - border))
            {
                edge.Add(find(k));
            }
        }
        if (count.Length < 2)
        {
            return;
        }
        DartList<long> @out = new DartList<long>();
        for (long t = 0; t < idx.Length; t += 3L)
        {
            long r = find(idx[t]);
            if (count.Get(r).Value < DigChunkMesherLib.LooseMaxTriangles && (!edge.Contains(r)))
            {
                continue;
            }
            @out.AddAll(DartList<long>.Of(new long[] { idx[t], idx[t + 1], idx[t + 2] }));
        }
        var o20_ = idx;
        o20_.Clear();
        o20_.AddAll(@out);
    }

    /// <summary>La normal del suelo natural en [p] (diferencias de 0,15 u en la base).</summary>
    public static Vector3 _baseNormal(DigBase @base, long face, Vector3 p)
    {
        var up = p.Normalized();
        (long Face, double U, double V) f = VoxelGrid.FaceUv(up);
        const double e = 0.00000762939453125;
        Vector3 at(double u, double v)
        {
            return VoxelGrid.Direction(face, u, v) * @base.RadiusAt(face, u, v);
        }
        var du = at(f.U + e, f.V) - at(f.U - e, f.V);
        var dv = at(f.U, f.V + e) - at(f.U, f.V - e);
        var n = du.Cross(dv);
        if (n.Length2 < 1e-30)
        {
            return up;
        }
        n.Normalize();
        return (n.Dot(up) < 0L) ? -n : n;
    }

    /// <summary>
    ///
    /// Queda en [out].
    /// </summary>
    public static void _color(DigMaterial m, LinearColor top, double above, bool added, double dug, double[] @out)
    {
        var (mr, mg, mb) = DigRules.Color(m, top);
        if (added && above > 0.03)
        {
            @out[0] = mr;
            @out[1] = mg;
            @out[2] = mb;
            return;
        }
        double t = System.Math.Max(DigChunkMesherLib._unit(((-above) - 0.05) / 0.1), DigChunkMesherLib._unit(dug / 0.25));
        @out[0] = top.R + (mr - top.R) * t;
        @out[1] = top.G + (mg - top.G) * t;
        @out[2] = top.B + (mb - top.B) * t;
    }

    /// <summary>Entre 0 y 1, sin `clamp` (deja basura, `rendimiento.md` §10.21).</summary>
    public static double _unit(double x)
    {
        return (x <= 0L) ? 0.0 : ((x > 1L) ? 1.0 : x);
    }
}
