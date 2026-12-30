// Traducido de features/map/domain/map_grid.dart.
#nullable disable
namespace Worldloom.Features.Map.Domain;


/// <summary>
/// La grilla de la cartografía (`mapa_y_marcas.md` §3.1): el planeta como
/// un cubo inflado de 6 caras × [n]² celdas, en trozos de [chunk]² que se
/// crean al tocarlos. Cada trozo guarda un bit por celda (cartografiada)
/// y, en memoria, su color (0 = sin calcular aún).
/// </summary>
public partial class MapGrid
{
    /// <summary>Celdas por lado de cada cara.</summary>
    public const long N = 512;
    /// <summary>Celdas por lado de cada trozo.</summary>
    public const long Chunk = 32;
    /// <summary>Trozos por lado de cada cara.</summary>
    public static readonly long ChunksPerSide = D.DivInt(N, Chunk);
    public readonly DartMap<long, MapChunk> _chunks = new DartMap<long, MapChunk>();

    public MapGrid()
    {
    }

    /// <summary>Los trozos tocados (clave: [chunkKey]).</summary>
    public DartMap<long, MapChunk> Chunks
    {
        get => _chunks;
    }

    public static long ChunkKey(long face, long tx, long ty)
    {
        return (face * ChunksPerSide + ty) * ChunksPerSide + tx;
    }

    /// <summary>La celda de la dirección [d] (no hace falta que sea unitaria).</summary>
    public static (long Face, long I, long J) CellOf(Vector3 d)
    {
        return CellOfXyz(d.X, d.Y, d.Z);
    }

    public static (long Face, long I, long J) CellOfXyz(double x, double y, double z)
    {
        (long Face, double Fi, double Fj) f = CoordsOfXyz(x, y, z);
        return (Face: f.Face, I: D.Clamp(D.Floor(f.Fi), 0L, N - 1), J: D.Clamp(D.Floor(f.Fj), 0L, N - 1));
    }

    /// <summary>La cara y la posición continua (en celdas, 0–[n]) de una dirección.</summary>
    public static (long Face, double Fi, double Fj) CoordsOfXyz(double x, double y, double z)
    {
        double ax = System.Math.Abs(x);
        double ay = System.Math.Abs(y);
        double az = System.Math.Abs(z);
        long face = default;
        double u = default;
        double v = default;
        if (ax >= ay && ax >= az)
        {
            face = (x > 0L) ? 0L : 1L;
            u = ((x > 0L) ? -z : z) / ax;
            v = y / ax;
        }
        else if (ay >= az)
        {
            face = (y > 0L) ? 2L : 3L;
            u = x / ay;
            v = ((y > 0L) ? -z : z) / ay;
        }
        else
        {
            face = (z > 0L) ? 4L : 5L;
            u = ((z > 0L) ? x : -x) / az;
            v = y / az;
        }
        // Inflado: el ángulo, no la tangente, reparte las celdas más parejas.
        double a = (System.Math.Atan(u) * 4L) / System.Math.PI;
        double b = (System.Math.Atan(v) * 4L) / System.Math.PI;
        return (Face: face, Fi: (a + 1L) * 0.5 * N, Fj: (b + 1L) * 0.5 * N);
    }

    /// <summary>
    /// La dirección unitaria del punto (fi, fj) de la cara (en celdas; el
    /// centro de la celda (i, j) es (i + 0,5, j + 0,5)).
    /// </summary>
    public static Vector3 DirectionAt(long face, double fi, double fj)
    {
        double u = System.Math.Tan((((fi / N) * 2L - 1L) * System.Math.PI) / 4L);
        double v = System.Math.Tan((((fj / N) * 2L - 1L) * System.Math.PI) / 4L);
        Vector3 d = default;
        switch (face)
        {
            case 0:
                d = Vector3.Create(1.0, v, -u);
                break;
            case 1:
                d = Vector3.Create(-1.0, v, u);
                break;
            case 2:
                d = Vector3.Create(u, 1.0, -v);
                break;
            case 3:
                d = Vector3.Create(u, -1.0, v);
                break;
            case 4:
                d = Vector3.Create(u, v, 1.0);
                break;
            default:
                d = Vector3.Create(-u, v, -1.0);
                break;
        }
        d.Normalize();
        return d;
    }

    public static Vector3 CenterOf((long Face, long I, long J) c)
    {
        return DirectionAt(c.Face, c.I + 0.5, c.J + 0.5);
    }

    public MapChunk ChunkOf((long Face, long I, long J) c)
    {
        return _chunks[ChunkKey(c.Face, D.DivInt(c.I, Chunk), D.DivInt(c.J, Chunk))];
    }

    public bool Explored((long Face, long I, long J) c)
    {
        return (ChunkOf(c) is { } t1_ ? t1_.IsSet(D.Mod(c.I, Chunk), D.Mod(c.J, Chunk)) : default(bool?)) ?? false;
    }

    /// <summary>0xAARRGGBB, o 0 si no hay color aún (o no está cartografiada).</summary>
    public long ColorOf((long Face, long I, long J) c)
    {
        var k = ChunkOf(c);
        if (k is null)
        {
            return 0;
        }
        long x = D.Mod(c.I, Chunk);
        long y = D.Mod(c.J, Chunk);
        return k.IsSet(x, y) ? (long)k.Colors[y * Chunk + x] : 0L;
    }

    public MapChunk _touch(long face, long i, long j)
    {
        return _chunks.PutIfAbsent(ChunkKey(face, D.DivInt(i, Chunk), D.DivInt(j, Chunk)), (() => new MapChunk()));
    }

    /// <summary>Marca la celda; true si era nueva.</summary>
    public bool Reveal((long Face, long I, long J) c)
    {
        var k = _touch(c.Face, c.I, c.J);
        return k.Set(D.Mod(c.I, Chunk), D.Mod(c.J, Chunk));
    }

    public void SetColor((long Face, long I, long J) c, long argb)
    {
        var k = ChunkOf(c);
        if (k is null)
        {
            return;
        }
        k.Colors[(D.Mod(c.J, Chunk)) * Chunk + (D.Mod(c.I, Chunk))] = (uint)(argb);
    }

    /// <summary>
    /// Revela el disco de [radius] u alrededor de [center] (dirección) en un
    /// planeta de radio [planetRadius]. Devuelve las celdas nuevas.
    /// </summary>
    public DartList<(long Face, long I, long J)> RevealDisc(Vector3 center, double radius, double planetRadius)
    {
        DartList<(long Face, long I, long J)> @out = new DartList<(long Face, long I, long J)>();
        var up = center.Normalized();
        // Un paso de ~½ celda en la cara (≥ 11 u en las esquinas).
        const double cellU = 0.0030679615757712823;
        // ángulo por celda, en radianes
        double step = cellU * planetRadius * 0.5;
        var t1 = _tangent(up);
        var t2 = up.Cross(t1);
        long steps = D.Ceil((radius / step));
        double r2 = radius * radius;
        for (long a = -steps; a <= steps; a++)
        {
            for (long b = -steps; b <= steps; b++)
            {
                double x = a * step;
                double y = b * step;
                if (x * x + y * y > r2)
                {
                    continue;
                }
                // Del plano tangente a la esfera: el arco es la distancia real.
                double dist = System.Math.Sqrt(x * x + y * y);
                Vector3 p = default;
                if (dist < 1e-9)
                {
                    p = up;
                }
                else
                {
                    double ang = dist / planetRadius;
                    var dir = (t1 * (x / dist)) + (t2 * (y / dist));
                    p = (up * System.Math.Cos(ang)) + (dir * System.Math.Sin(ang));
                }
                (long Face, long I, long J) c = CellOfXyz(p.X, p.Y, p.Z);
                if (Reveal(c))
                {
                    @out.Add(c);
                }
            }
        }
        return @out;
    }

    /// <summary>Una tangente cualquiera de [up] (unitaria).</summary>
    public static Vector3 _tangent(Vector3 up)
    {
        Vector3 a = (System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 1.0, 0.0);
        var o2_ = (a - (up * a.Dot(up)));
        o2_.Normalize();
        return o2_;
    }

    /// <summary>Cuántas celdas hay cartografiadas.</summary>
    public long ExploredCount
    {
        get
        {
            long s = 0;
            foreach (var k in _chunks.Values)
            {
                s += k.Count;
            }
            return s;
        }
    }

    // ── Guardado (§7) ───────────────────────────────────────────────────
    public DartMap<string, string> ToJson()
    {
        var @out = new DartMap<string, string>();
        foreach (var e in _chunks.Entries)
        {
            if (((MapChunk)(object)e.Value).Count == 0)
            {
                continue;
            }
            long k = D.L(e.Key);
            long face = D.DivInt(k, (ChunksPerSide * ChunksPerSide));
            long rest = D.Mod(k, (ChunksPerSide * ChunksPerSide));
            @out[$"{face}:{D.Mod(rest, ChunksPerSide)}:{D.DivInt(rest, ChunksPerSide)}"] = D.Base64Encode(((MapChunk)(object)e.Value).Bits);
        }
        return @out;
    }

    /// <summary>
    /// Carga [json] (los trozos del guardado). Devuelve las celdas
    /// cartografiadas, para calcular su color.
    /// </summary>
    public DartList<(long Face, long I, long J)> Load(DartMap<string, object> json)
    {
        _chunks.Clear();
        DartList<(long Face, long I, long J)> cells = new DartList<(long Face, long I, long J)>();
        if (json is null)
        {
            return cells;
        }
        foreach (var e in json.Entries)
        {
            var parts = DartString.Split(((string)(object)e.Key), ":");
            var v = e.Value;
            if ((parts.Length != 3) || (!(v is string)))
            {
                continue;
            }
            long? face = DartInt.TryParse(parts[0]);
            long? tx = DartInt.TryParse(parts[1]);
            long? ty = DartInt.TryParse(parts[2]);
            if ((face is null) || (tx is null) || (ty is null))
            {
                continue;
            }
            if (face.Value < 0 || face.Value > 5)
            {
                continue;
            }
            if (tx.Value < 0 || ty.Value < 0 || tx.Value >= ChunksPerSide || ty.Value >= ChunksPerSide)
            {
                continue;
            }
            byte[] bytes = default;
            try
            {
                bytes = D.Base64Decode(((string)v));
            }
            catch (System.Exception _)
            {
                continue;
            }
            if (bytes.Length != MapChunk.Bytes)
            {
                continue;
            }
            var k = new MapChunk();
            k.Bits.SetAll(0L, bytes);
            k.Recount();
            _chunks[ChunkKey(face.Value, tx.Value, ty.Value)] = k;
            for (long y = 0; y < Chunk; y++)
            {
                for (long x = 0; x < Chunk; x++)
                {
                    if (k.IsSet(x, y))
                    {
                        cells.Add((Face: face.Value, I: tx.Value * Chunk + x, J: ty.Value * Chunk + y));
                    }
                }
            }
        }
        return cells;
    }
}

/// <summary>Un trozo de [MapGrid.chunk]² celdas.</summary>
public partial class MapChunk
{
    public static readonly long Bytes = D.DivInt((MapGrid.Chunk * MapGrid.Chunk), 8);
    public readonly byte[] Bits = new byte[Bytes];
    public readonly uint[] Colors = new uint[MapGrid.Chunk * MapGrid.Chunk];
    public long Count = 0;

    public bool IsSet(long x, long y)
    {
        long b = y * MapGrid.Chunk + x;
        return ((long)Bits[D.Shr(b, 3)] & (D.Shl(1L, (b & 7)))) != 0;
    }

    public bool Set(long x, long y)
    {
        long b = y * MapGrid.Chunk + x;
        long m = D.Shl(1L, (b & 7));
        if (((long)Bits[D.Shr(b, 3)] & m) != 0)
        {
            return false;
        }
        Bits[D.Shr(b, 3)] = (byte)((long)Bits[D.Shr(b, 3)] | m);
        Count++;
        return true;
    }

    public void Recount()
    {
        long s = 0;
        foreach (long v in Bits)
        {
            long x = v;
            while (x != 0)
            {
                s += x & 1;
                x = D.Shr(x, 1L);
            }
        }
        Count = s;
    }
}

/// <summary>Cuánto se revela (`mapa_y_marcas.md` §3.2).</summary>
public static partial class Reveal
{
    /// <summary>A pie, sobre el suelo.</summary>
    public const double Ground = 180.0;
    /// <summary>Por cada u de altura sobre el suelo.</summary>
    public const double PerHeight = 1.2;
    /// <summary>Tope.</summary>
    public const double Max = 1200.0;
    /// <summary>Alrededor del punto del catalejo.</summary>
    public const double Spyglass = 150.0;

    public static double Radius(double heightAboveGround)
    {
        return System.Math.Min(Ground + PerHeight * System.Math.Max(heightAboveGround, (double)0L), Max);
    }
}
