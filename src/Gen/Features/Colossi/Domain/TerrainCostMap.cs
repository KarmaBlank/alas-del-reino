// Traducido de features/colossi/domain/terrain_cost_map.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


/// <summary>Qué hay en una celda del mapa de costo (`colosales.md` §1).</summary>
public sealed partial class CellKind : DartEnum
{
    public static readonly CellKind Land = new("land", 0);
    public static readonly CellKind Shallow = new("shallow", 1);
    public static readonly CellKind Deep = new("deep", 2);
    public static readonly CellKind Lake = new("lake", 3);

    public static readonly DartList<CellKind> Values = DartList<CellKind>.Unmodifiable(new CellKind[] { Land, Shallow, Deep, Lake });

    private CellKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Un círculo donde un colosal no entra (aldea, santuario, nido, base).</summary>
public partial class ProtectedZone
{
    /// <summary>Dirección unitaria del centro.</summary>
    public readonly double X;
    /// <summary>Dirección unitaria del centro.</summary>
    public readonly double Y;
    /// <summary>Dirección unitaria del centro.</summary>
    public readonly double Z;
    /// <summary>Radio en u.</summary>
    public readonly double Radius;

    public ProtectedZone(double x, double y, double z, double radius)
    {
        this.X = x;
        this.Y = y;
        this.Z = z;
        this.Radius = radius;
    }

    public struct CtorAt { }
    public ProtectedZone(CtorAt _, Vector3 dir, double radius)
    {
        this.Radius = radius;
        this.X = dir.X;
        this.Y = dir.Y;
        this.Z = dir.Z;
    }
}

/// <summary>Cómo camina (o nada) un colosal: decide qué pasos puede dar.</summary>
public partial class ColossusGait
{
    /// <summary>Cuánto cuesta un tramo nadando (por u) frente a uno en llano.</summary>
    public const double SwimCost = 6.0;
    /// <summary>Uno de mar: solo agua honda.</summary>
    public static readonly ColossusGait Ocean = new ColossusGait(sea: true, maxSlope: DartDouble.Infinity);
    /// <summary>Si solo va por agua honda.</summary>
    public readonly bool Sea;
    /// <summary>Pendiente máxima (tangente) entre celdas.</summary>
    public readonly double MaxSlope;
    /// <summary>Si uno de tierra puede cruzar agua baja.</summary>
    public readonly bool Wades;
    /// <summary>Si uno de tierra puede cruzar agua honda nadando (los domados).</summary>
    public readonly bool Swims;

    public ColossusGait(bool sea, double maxSlope, bool wades = false, bool swims = false)
    {
        this.Sea = sea;
        this.MaxSlope = maxSlope;
        this.Wades = wades;
        this.Swims = swims;
    }

    /// <summary>
    /// Uno de tierra del [size] dado (alto en u): cuanto más grande, más
    /// tendido tiene que ser el suelo (chico 0,45, grande 0,3).
    /// </summary>
    public static ColossusGait Land(double size, bool wades = false, bool swims = false)
    {
        return new ColossusGait(sea: false, maxSlope: D.Clamp((double)(0.55 - 0.005 * size), 0.3, 0.45), wades: wades || swims, swims: swims);
    }

    /// <summary>
    /// Uno de tierra domado (`colosales.md` §11.4): además cruza el mar
    /// nadando, caro ([swimCost]): prefiere tierra y bajíos.
    /// </summary>
    public static ColossusGait Tamed(double size)
    {
        return ColossusGait.Land(size, swims: true);
    }
}

/// <summary>Un corredor ancho de llanura o valle (§2).</summary>
public partial class Corridor
{
    public readonly long Continent;
    /// <summary>Celdas núcleo del corredor.</summary>
    public readonly int[] Cells;
    /// <summary>Distancia más grande entre dos de sus celdas (u).</summary>
    public readonly double Length;
    /// <summary>Las dos celdas de las puntas.</summary>
    public readonly long A;
    /// <summary>Las dos celdas de las puntas.</summary>
    public readonly long B;

    public Corridor(long continent, int[] cells, double length, long a, long b)
    {
        this.Continent = continent;
        this.Cells = cells;
        this.Length = length;
        this.A = a;
        this.B = b;
    }
}

/// <summary>
/// Mapa de costo del terreno para los colosales (`colosales.md` §1–2).
///
/// Rejilla cubo-esfera de 6 × [n] × [n] celdas en arreglos planos: se
/// arma una vez por semilla (en un isolate) y se copia barato.
/// </summary>
public partial class TerrainCostMap
{
    /// <summary>Pendiente máxima de una celda abierta (llanura o valle, §2).</summary>
    public const double OpenSlope = 0.25;
    /// <summary>Vecinas abiertas que necesita una celda núcleo (§2).</summary>
    public const long CoreNeighbors = 6;
    // ---------------------------------------------------------------------
    // Rejilla cubo-esfera.
    public static readonly DartList<DartList<double>> _normals = DartList<DartList<double>>.Unmodifiable(new DartList<double>[]
    {
        DartList<double>.Unmodifiable(new double[] { 1.0, 0.0, 0.0 }),
        DartList<double>.Unmodifiable(new double[] { -1.0, 0.0, 0.0 }),
        DartList<double>.Unmodifiable(new double[] { 0.0, 1.0, 0.0 }),
        DartList<double>.Unmodifiable(new double[] { 0.0, -1.0, 0.0 }),
        DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 1.0 }),
        DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, -1.0 }),
    });
    public static readonly DartList<DartList<double>> _e1 = DartList<DartList<double>>.Unmodifiable(new DartList<double>[]
    {
        DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, -1.0 }),
        DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 1.0 }),
        DartList<double>.Unmodifiable(new double[] { 1.0, 0.0, 0.0 }),
        DartList<double>.Unmodifiable(new double[] { 1.0, 0.0, 0.0 }),
        DartList<double>.Unmodifiable(new double[] { 1.0, 0.0, 0.0 }),
        DartList<double>.Unmodifiable(new double[] { -1.0, 0.0, 0.0 }),
    });
    public static readonly DartList<DartList<double>> _e2 = DartList<DartList<double>>.Unmodifiable(new DartList<double>[]
    {
        DartList<double>.Unmodifiable(new double[] { 0.0, 1.0, 0.0 }),
        DartList<double>.Unmodifiable(new double[] { 0.0, 1.0, 0.0 }),
        DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, -1.0 }),
        DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 1.0 }),
        DartList<double>.Unmodifiable(new double[] { 0.0, 1.0, 0.0 }),
        DartList<double>.Unmodifiable(new double[] { 0.0, 1.0, 0.0 }),
    });
    /// <summary>Celdas por lado de cada cara.</summary>
    public readonly long N;
    public readonly double PlanetRadius;
    /// <summary>Lado aproximado de una celda (u).</summary>
    public readonly double CellSize;
    /// <summary>Dirección unitaria del centro de cada celda (x, y, z).</summary>
    public readonly double[] Dirs;
    /// <summary>Altura del suelo en el centro (u sobre el mar).</summary>
    public readonly float[] Heights;
    /// <summary>[CellKind.index] de cada celda.</summary>
    public readonly byte[] Kinds;
    /// <summary>Continente de cada celda (id de la placa).</summary>
    public readonly byte[] Continents;
    /// <summary>1 si la celda está en una zona protegida.</summary>
    public readonly byte[] Protected;
    /// <summary>
    /// Cuánto sube la ladera pegada a cada celda (u sobre su centro), a lo que llega
    /// el cuerpo de un titán (§12.3.1): los centros, a 200 u uno de otro, no la ven.
    /// </summary>
    public readonly float[] Walls;
    /// <summary>A cuánto del centro se mira la ladera (u), y desde qué alto estorba.</summary>
    public const double WallReach = 150.0, SeaReach = 320.0, WallRoom = 20.0;

    /// <summary>Si el cuerpo cabe en [c] sin meterse en una ladera ni, nadando, en la orilla.</summary>
    public bool Roomy(long c) => Walls[c] <= (Heights[c] > 0 ? WallRoom : 0.5);

    /// <summary>Cuántas veces más cuesta pasar por [c]: pegado a una pared, casi nunca.</summary>
    double _crowd(long c)
    {
        double over = (double)Walls[c] - WallRoom;
        return over <= 0 ? 1.0 : 1.0 + System.Math.Min(over, 60.0);
    }

    /// <summary>8 vecinas por celda (−1 si no hay).</summary>
    public readonly int[] Neighbors;
    /// <summary>El corredor más largo de cada continente (por id).</summary>
    public readonly DartMap<long, Corridor> Corridors = new DartMap<long, Corridor>();

    public struct CtorPrivate { }
    public TerrainCostMap(CtorPrivate _, long n, double planetRadius, double[] dirs, float[] heights, byte[] kinds, byte[] continents, byte[] @protected, int[] neighbors, float[] walls = null)
    {
        this.N = n;
        this.PlanetRadius = planetRadius;
        this.Dirs = dirs;
        this.Heights = heights;
        this.Kinds = kinds;
        this.Continents = continents;
        this.Protected = @protected;
        this.Neighbors = neighbors;
        this.Walls = walls ?? new float[heights.Length];
        this.CellSize = ((System.Math.PI / 2L) * planetRadius) / n;
        _findCorridors();
    }

    public long CellCount
    {
        get => 6 * N * N;
    }

    /// <summary>
    /// Arma el mapa para la semilla de [config] (con su atlas, si lo trae).
    /// ~1 s con `n = 96`: llamarlo en un isolate.
    /// </summary>
    public static TerrainCostMap Build(PlanetConfig config, IEnumerable<ProtectedZone> zones = null, long n = 96)
    {
        zones ??= new DartList<ProtectedZone>();
        var sampler = new TerrainSampler(config);
        long count = 6 * n * n;
        double[] dirs = new double[count * 3];
        float[] heights = new float[count];
        byte[] kinds = new byte[count];
        byte[] continents = new byte[count];
        var p = new Vector3(default(Vector3.CtorZero));
        for (long c = 0; c < count; c++)
        {
            _dirOf(n, c, p);
            dirs[c * 3] = p.X;
            dirs[c * 3 + 1] = p.Y;
            dirs[c * 3 + 2] = p.Z;
            double h = sampler.Elevation(p.X, p.Y, p.Z) * config.MaxElevation;
            heights[c] = (float)(h);
            double? lake = (h > 0L) ? (double?)(sampler.LakeLevel(p.X, p.Y, p.Z)) : (double?)(null);
            kinds[c] = (byte)((((lake is not null) && h < lake.Value) ? CellKind.Lake : (h < (-7L)) ? CellKind.Deep : (h < 0L) ? CellKind.Shallow : CellKind.Land).Index);
            continents[c] = (byte)(sampler.Plates.ContinentAt(p.X, p.Y, p.Z).Id);
        }
        int[] neighbors = new int[count * 8];
        neighbors.FillRange(0L, count * 8, -1L);
        var q = new Vector3(default(Vector3.CtorZero));
        for (long f = 0; f < 6; f++)
        {
            for (long j = 0; j < n; j++)
            {
                for (long i = 0; i < n; i++)
                {
                    long c = (f * n + j) * n + i;
                    long k = 0;
                    for (long dj = -1; dj <= 1; dj++)
                    {
                        for (long di = -1; di <= 1; di++)
                        {
                            if ((di == 0) && (dj == 0))
                            {
                                continue;
                            }
                            _faceDir(n, f, i + di, j + dj, q);
                            long o = _cellOf(n, q.X, q.Y, q.Z);
                            if (o == c)
                            {
                                continue;
                            }
                            bool dup = false;
                            for (long m = 0; m < k; m++)
                            {
                                if ((long)neighbors[c * 8 + m] == o)
                                {
                                    dup = true;
                                }
                            }
                            if (!dup)
                            {
                                neighbors[c * 8 + k++] = (int)(o);
                            }
                        }
                    }
                }
            }
        }
        float[] walls = new float[count];
        for (long c = 0; c < count; c++)
        {
            if (kinds[c] == (byte)CellKind.Lake.Index) continue;
            bool wet = heights[c] <= 0;
            if (wet)
            {
                // Mar adentro no hay orilla que buscar; y en los bajíos no entra.
                if (kinds[c] != (byte)CellKind.Deep.Index || heights[c] < -45) continue;
            }
            else
            {
                // Solo donde el suelo se mueve: en el llano no hay pared que buscar.
                double most = 0;
                for (long k = 0; k < 8; k++)
                {
                    long o = neighbors[c * 8 + k];
                    if (o >= 0) most = System.Math.Max(most, System.Math.Abs((double)heights[o] - (double)heights[c]));
                }
                if (most < 10) continue;
            }
            p.SetValues(dirs[c * 3], dirs[c * 3 + 1], dirs[c * 3 + 2]);
            var t = p.Cross(System.Math.Abs(p.Y) < 0.9 ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
            t.Normalize();
            var b = p.Cross(t);
            double top = 0;
            for (int k = 0; k < 20; k++)
            {
                double a = k * System.Math.PI / 10, r = (wet ? SeaReach : WallReach) * (k % 2 == 0 ? 1.0 : 0.55) / config.Radius;
                var at = (p + t * (System.Math.Cos(a) * r) + b * (System.Math.Sin(a) * r)).Normalized();
                top = System.Math.Max(top, sampler.Elevation(at.X, at.Y, at.Z) * config.MaxElevation);
            }
            walls[c] = (float)System.Math.Max(0, top - System.Math.Max(0.0, (double)heights[c]));
        }
        var map = new TerrainCostMap(default(TerrainCostMap.CtorPrivate), n, config.Radius, dirs, heights, kinds, continents, new byte[count], neighbors, walls);
        foreach (var z in zones)
        {
            foreach (long c in map.CellsWithin(z))
            {
                map.Protected[c] = (byte)(1L);
            }
        }
        if (zones.IsNotEmpty)
        {
            map._findCorridors();
        }
        return map;
    }

    /// <summary>La celda de la dirección (x, y, z) (no hace falta que sea unitaria).</summary>
    public long CellOf(double x, double y, double z)
    {
        return _cellOf(N, x, y, z);
    }

    public Vector3 Direction(long c)
    {
        return Vector3.Create(Dirs[c * 3], Dirs[c * 3 + 1], Dirs[c * 3 + 2]);
    }

    public CellKind KindOf(long c)
    {
        return CellKind.Values[(long)Kinds[c]];
    }

    /// <summary>Distancia en u entre los centros de dos celdas (sobre la esfera).</summary>
    public double Distance(long a, long b)
    {
        return DistanceTo(a, Dirs[b * 3], Dirs[b * 3 + 1], Dirs[b * 3 + 2]);
    }

    /// <summary>Distancia en u del centro de [a] a la dirección unitaria (x, y, z).</summary>
    public double DistanceTo(long a, double x, double y, double z)
    {
        double d = Dirs[a * 3] * x + Dirs[a * 3 + 1] * y + Dirs[a * 3 + 2] * z;
        return System.Math.Acos(D.Clamp((double)d, -1.0, 1.0)) * PlanetRadius;
    }

    /// <summary>Celdas cuyo centro queda a ≤ radio + media celda de la zona.</summary>
    public DartList<long> CellsWithin(ProtectedZone z)
    {
        double reach = z.Radius + CellSize * 0.5;
        long start = CellOf(z.X, z.Y, z.Z);
        var @out = DartList<long>.Of(new long[] { start });
        var seen = DartSet<long>.Of(new long[] { start });
        for (long k = 0; k < @out.Length; k++)
        {
            long c = @out[k];
            for (long m = 0; m < 8; m++)
            {
                long o = (long)Neighbors[c * 8 + m];
                if (o < 0 || (!seen.Add(o)))
                {
                    continue;
                }
                if (DistanceTo(o, z.X, z.Y, z.Z) <= reach)
                {
                    @out.Add(o);
                }
            }
        }
        return @out;
    }

    /// <summary>Si [gait] puede estar en la celda [c] (sin mirar la pendiente).</summary>
    public bool Standable(long c, ColossusGait gait, DartSet<long> blocked = null)
    {
        if ((long)Protected[c] != 0)
        {
            return false;
        }
        if ((blocked is not null) && blocked.Contains(c))
        {
            return false;
        }
        long k = (long)Kinds[c];
        if (gait.Sea)
        {
            return k == CellKind.Deep.Index && Roomy(c);
        }
        if (k == CellKind.Land.Index)
        {
            return true;
        }
        if (gait.Swims && (k == CellKind.Deep.Index))
        {
            return true;
        }
        return gait.Wades && (k == CellKind.Shallow.Index);
    }

    /// <summary>Si [c] es agua de mar (baja u honda).</summary>
    public bool IsSea(long c)
    {
        return ((long)Kinds[c] == CellKind.Deep.Index) || ((long)Kinds[c] == CellKind.Shallow.Index);
    }

    /// <summary>
    /// Si la pendiente de [a] a [b] le sirve a [gait]: el que nada no mira
    /// el fondo (entra y sale del agua por la orilla).
    /// </summary>
    public bool SlopeOk(long a, long b, ColossusGait gait)
    {
        if (gait.Sea)
        {
            return true;
        }
        if (gait.Swims && (IsSea(a) || IsSea(b)))
        {
            return true;
        }
        double d = Distance(a, b);
        return d <= 0L || (System.Math.Abs(((double)Heights[b] - (double)Heights[a])) / d) <= gait.MaxSlope;
    }

    /// <summary>Costo de pasar de [a] a su vecina [b] (§1): infinito si no se puede.</summary>
    public double StepCost(long a, long b, ColossusGait gait, DartSet<long> blocked = null)
    {
        if (!Standable(b, gait, blocked))
        {
            return DartDouble.Infinity;
        }
        double d = Distance(a, b);
        // Un paso en diagonal roza la esquina de las otras dos celdas: no
        // puede cortar por una prohibida.
        if (d > CellSize * 1.2)
        {
            // Las dos de la esquina, mirando apenas a cada lado del medio: con
            // muestras a lo largo, una que solo roza se escapaba.
            double mx = (Dirs[a * 3] + Dirs[b * 3]) * 0.5, my = (Dirs[a * 3 + 1] + Dirs[b * 3 + 1]) * 0.5, mz = (Dirs[a * 3 + 2] + Dirs[b * 3 + 2]) * 0.5;
            double ex = Dirs[b * 3] - Dirs[a * 3], ey = Dirs[b * 3 + 1] - Dirs[a * 3 + 1], ez = Dirs[b * 3 + 2] - Dirs[a * 3 + 2];
            double sx = my * ez - mz * ey, sy = mz * ex - mx * ez, sz = mx * ey - my * ex;
            for (int k = -2; k <= 2; k++)
            {
                double u = k * 0.06;
                long m = CellOf(mx + sx * u, my + sy * u, mz + sz * u);
                if ((m != a) && (m != b) && (!Standable(m, gait, blocked) || !SlopeOk(a, m, gait) || !SlopeOk(m, b, gait)))
                {
                    return DartDouble.Infinity;
                }
            }
        }
        double crowd = _crowd(b);
        if (gait.Sea)
        {
            return d * crowd;
        }
        if (gait.Swims && ((long)Kinds[b] == CellKind.Deep.Index))
        {
            return d * ColossusGait.SwimCost * crowd;
        }
        if (gait.Swims && (IsSea(a) || IsSea(b)))
        {
            return d * 1.5 * crowd;
        }
        double slope = System.Math.Abs(((double)Heights[b] - (double)Heights[a])) / d;
        if (slope > gait.MaxSlope)
        {
            return DartDouble.Infinity;
        }
        return d * (1L + 6L * slope * slope) * crowd;
    }

    /// <summary>Pendiente más alta de [c] con sus vecinas de tierra.</summary>
    public double Steepness(long c)
    {
        double s = 0.0;
        for (long m = 0; m < 8; m++)
        {
            long o = (long)Neighbors[c * 8 + m];
            if (o < 0)
            {
                continue;
            }
            s = System.Math.Max(s, System.Math.Abs(((double)Heights[o] - (double)Heights[c])) / Distance(c, o));
        }
        return s;
    }

    /// <summary>Si la celda es llanura o fondo de valle (§2).</summary>
    public bool IsOpen(long c)
    {
        return ((long)Kinds[c] == CellKind.Land.Index) && ((long)Protected[c] == 0) && Steepness(c) <= OpenSlope;
    }

    public void _findCorridors()
    {
        Corridors.Clear();
        long count = CellCount;
        byte[] open = new byte[count];
        for (long c = 0; c < count; c++)
        {
            if (IsOpen(c))
            {
                open[c] = (byte)(1L);
            }
        }
        byte[] core = new byte[count];
        for (long c = 0; c < count; c++)
        {
            if ((long)open[c] == 0)
            {
                continue;
            }
            long opened = 0;
            for (long m = 0; m < 8; m++)
            {
                long o = (long)Neighbors[c * 8 + m];
                if (o >= 0 && ((long)open[o] != 0))
                {
                    opened++;
                }
            }
            bool all = opened >= CoreNeighbors;
            if (all)
            {
                core[c] = (byte)(1L);
            }
        }
        byte[] seen = new byte[count];
        for (long c = 0; c < count; c++)
        {
            if (((long)core[c] == 0) || ((long)seen[c] != 0))
            {
                continue;
            }
            var group = DartList<long>.Of(new long[] { c });
            seen[c] = (byte)(1L);
            for (long k = 0; k < group.Length; k++)
            {
                long g = group[k];
                for (long m = 0; m < 8; m++)
                {
                    long o = (long)Neighbors[g * 8 + m];
                    if (o < 0 || ((long)core[o] == 0) || ((long)seen[o] != 0))
                    {
                        continue;
                    }
                    seen[o] = (byte)(1L);
                    group.Add(o);
                }
            }
            // Dos barridos: la más lejana de una cualquiera, y la más lejana
            // de esa.
            long farthest(long from)
            {
                long best = from;
                double bd = -1.0;
                foreach (long g in group)
                {
                    double d = Distance(from, g);
                    if (d > bd)
                    {
                        bd = d;
                        best = g;
                    }
                }
                return best;
            }
            long a = farthest(c);
            long b = farthest(a);
            double length = Distance(a, b);
            // El continente que más celdas tiene en el grupo.
            var votes = new DartMap<long, long>();
            foreach (long g in group)
            {
                votes[(long)Continents[g]] = (votes.Get((long)Continents[g]) ?? 0) + 1;
            }
            long cont = D.L(votes.Entries.Reduce((DartMapEntry<long, long> x, DartMapEntry<long, long> y) => (D.L(x.Value) >= D.L(y.Value)) ? x : y).Key);
            // Las puntas, donde el cuerpo cabe (§12.3.1): ahí aparece y ahí se queda.
            var ends = group.Where((long g) => Roomy(g) && (long)Continents[g] == cont).ToList();
            if (ends.IsNotEmpty)
            {
                long nearest(long to) { long best = ends[0]; foreach (long g in ends) if (Distance(to, g) < Distance(to, best)) best = g; return best; }
                long one = nearest(a), two = nearest(b);
                if (one != two) { a = one; b = two; }
            }
            var old = Corridors[cont];
            if ((old is null) || length > old.Length)
            {
                Corridors[cont] = new Corridor(cont, DartTyped.Int32ListFromList(group), length, a, b);
            }
        }
    }

    public static void _dirOf(long n, long c, Vector3 @out)
    {
        long f = D.DivInt(c, (n * n));
        long r = D.Mod(c, (n * n));
        _faceDir(n, f, D.Mod(r, n), D.DivInt(r, n), @out);
    }

    /// <summary>
    /// Dirección unitaria del centro de (i, j) en la cara [f]; fuera de
    /// 0..n−1 sigue de largo por el plano de la cara (para las vecinas).
    /// </summary>
    public static void _faceDir(long n, long f, long i, long j, Vector3 @out)
    {
        double u = System.Math.Tan(((((i + 0.5) / n) * 2L - 1L) * System.Math.PI) / 4L);
        double v = System.Math.Tan(((((j + 0.5) / n) * 2L - 1L) * System.Math.PI) / 4L);
        var no = _normals[f];
        var a = _e1[f];
        var b = _e2[f];
        @out.SetValues(no[0] + a[0] * u + b[0] * v, no[1] + a[1] * u + b[1] * v, no[2] + a[2] * u + b[2] * v);
        @out.Normalize();
    }

    public static long _cellOf(long n, double x, double y, double z)
    {
        double ax = System.Math.Abs(x);
        double ay = System.Math.Abs(y);
        double az = System.Math.Abs(z);
        long f = default;
        if (ax >= ay && ax >= az)
        {
            f = (x > 0L) ? 0L : 1L;
        }
        else if (ay >= az)
        {
            f = (y > 0L) ? 2L : 3L;
        }
        else
        {
            f = (z > 0L) ? 4L : 5L;
        }
        var no = _normals[f];
        var a = _e1[f];
        var b = _e2[f];
        double dn = x * no[0] + y * no[1] + z * no[2];
        double u = (x * a[0] + y * a[1] + z * a[2]) / dn;
        double v = (x * b[0] + y * b[1] + z * b[2]) / dn;
        long idx(double t)
        {
            return D.Clamp(D.Floor(((((System.Math.Atan(t) / (System.Math.PI / 4L)) + 1L) / 2L) * n)), 0L, n - 1);
        }
        return (f * n + idx(v)) * n + idx(u);
    }
}
