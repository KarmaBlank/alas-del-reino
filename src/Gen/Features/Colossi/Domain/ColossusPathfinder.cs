// Traducido de features/colossi/domain/colossus_pathfinder.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


/// <summary>
/// Una ruta de colosal: puntos (direcciones unitarias) y el largo
/// acumulado hasta cada uno, en u (`colosales.md` §3).
/// </summary>
public partial class ColossusRoute
{
    public readonly DartList<Vector3> Points;
    public readonly double[] Lengths;
    public readonly double PlanetRadius;
    /// <summary>
    /// Largo del camino hasta el punto de paso a la vista (solo en las rutas
    /// de [ColossusPathfinder.firstSighting] y `approach`; si no, 0).
    /// </summary>
    public readonly double SightingDistance;

    public ColossusRoute(DartList<Vector3> points, double planetRadius, double sightingDistance = 0.0)
    {
        this.Points = points;
        this.PlanetRadius = planetRadius;
        this.SightingDistance = sightingDistance;
        this.Lengths = new double[points.Length];
        for (long k = 1; k < Points.Length; k++)
        {
            double d = D.Clamp((double)Points[k - 1].Dot(Points[k]), -1.0, 1.0);
            Lengths[k] = Lengths[k - 1] + System.Math.Acos(d) * PlanetRadius;
        }
    }

    public double Length
    {
        get => Lengths.IsEmpty ? 0.0 : D.R(Lengths.Last);
    }

    /// <summary>El punto (dirección unitaria) a [distance] u del inicio.</summary>
    public Vector3 At(double distance)
    {
        if ((Points.Length == 1) || distance <= 0L)
        {
            return ((Vector3)(object)Points.First).Clone();
        }
        if (distance >= Length)
        {
            return ((Vector3)(object)Points.Last).Clone();
        }
        long lo = 0;
        long hi = Lengths.Length - 1;
        while (hi - lo > 1)
        {
            long mid = D.Shr((lo + hi), 1);
            if (Lengths[mid] <= distance)
            {
                lo = mid;
            }
            else
            {
                hi = mid;
            }
        }
        double span = Lengths[hi] - Lengths[lo];
        double t = (span <= 0L) ? 0.0 : (distance - Lengths[lo]) / span;
        var o1_ = ((Points[lo] * (1L - t)) + (Points[hi] * t));
        o1_.Normalize();
        return o1_;
    }
}

/// <summary>Busca caminos baratos sobre un [TerrainCostMap] (`colosales.md` §3–4).</summary>
public partial class ColossusPathfinder
{
    public readonly TerrainCostMap Map;
    /// <summary>Para desempatar candidatos igual en cualquier máquina.</summary>
    public readonly long Seed;

    public ColossusPathfinder(TerrainCostMap map, long seed = 0)
    {
        this.Map = map;
        this.Seed = seed;
    }

    /// <summary>Celdas bloqueadas por zonas extra (las bases del jugador).</summary>
    public DartSet<long> BlockedBy(IEnumerable<ProtectedZone> zones)
    {
        return D.Build(new DartSet<long>(), l2_ =>
        {
            foreach (var z in zones)
            {
                l2_.AddAll(Map.CellsWithin(z));
            }
        });
    }

    /// <summary>A* de [from] a [to] (direcciones). Null si no hay camino.</summary>
    public ColossusRoute FindPath(Vector3 from, Vector3 to, ColossusGait gait, IEnumerable<ProtectedZone> extraZones = null, bool smooth = true)
    {
        extraZones ??= new DartList<ProtectedZone>();
        var blocked = BlockedBy(extraZones);
        long a = Map.CellOf(from.X, from.Y, from.Z);
        long b = Map.CellOf(to.X, to.Y, to.Z);
        var cells = _astar(a, b, gait, blocked);
        if (cells is null)
        {
            return null;
        }
        return _route(cells, gait, blocked, smooth);
    }

    /// <summary>
    /// A* de [from] hasta la primera celda que se puede pisar a ≤ [slack] u
    /// de [to] (la más barata de alcanzar: un bolsón de agua encerrado
    /// cerca del destino no la engaña). Null si no llega.
    /// </summary>
    public ColossusRoute FindPathNear(Vector3 from, Vector3 to, ColossusGait gait, double slack)
    {
        var t = to.Normalized();
        long a = Map.CellOf(from.X, from.Y, from.Z);
        var cells = _astar(a, Map.CellOf(t.X, t.Y, t.Z), gait, new DartSet<long>(), goal: (long c) => Map.DistanceTo(c, t.X, t.Y, t.Z) <= slack, slack: slack);
        if (cells is null)
        {
            return null;
        }
        return _route(cells, gait, new DartSet<long>(), true);
    }

    /// <summary>
    /// La ruta que pasa a la vista de [viewer] (dirección) en los primeros
    /// 10–20 min a [speed] u/s (§4). Null si no hay dónde.
    /// </summary>
    public ColossusRoute FirstSighting(Vector3 viewer, ColossusGait gait, double speed = 3.0, IEnumerable<ProtectedZone> extraZones = null)
    {
        extraZones ??= new DartList<ProtectedZone>();
        var blocked = BlockedBy(extraZones);
        var v = viewer.Normalized();
        foreach (long w in _sightPoints(v, gait, blocked).Take(6L))
        {
            var tree = _dijkstra(w, gait, blocked, v, 8000.0);
            // Aparición: el camino hasta W mide 10–20 min (lo más cerca de 15)
            // y empieza a ≥ 4 km del espectador.
            long spawn = -1;
            double best = DartDouble.Infinity;
            foreach (var e in tree.Length.Entries)
            {
                if (D.R(e.Value) < speed * 600L || D.R(e.Value) > speed * 1200L)
                {
                    continue;
                }
                if (Map.DistanceTo(D.L(e.Key), v.X, v.Y, v.Z) < 4000L)
                {
                    continue;
                }
                double score = System.Math.Abs((D.R(e.Value) - speed * 900L)) + _jitter(D.L(e.Key)) * 50L;
                if (score < best)
                {
                    best = score;
                    spawn = D.L(e.Key);
                }
            }
            if (spawn < 0)
            {
                continue;
            }
            // Salida: a 5–7 km del espectador, lo más lejos de la aparición.
            long exit = -1;
            double far = -1.0;
            foreach (long c in tree.Length.Keys)
            {
                double dv = Map.DistanceTo(c, v.X, v.Y, v.Z);
                if (dv < 5000L || dv > 7000L)
                {
                    continue;
                }
                double d = Map.Distance(c, spawn);
                if (d > far)
                {
                    far = d;
                    exit = c;
                }
            }
            var toW = tree.PathTo(spawn).Reversed.ToList();
            // S … W
            DartList<long> @out = (exit < 0) ? DartList<long>.Of(new long[] { w }) : tree.PathTo(exit);
            // W … X
            var first = _route(toW, gait, blocked, true);
            var second = _route(@out, gait, blocked, true);
            return new ColossusRoute(D.Build(new DartList<Vector3>(), l3_ =>
            {
                l3_.AddAll(first.Points);
                l3_.AddAll(second.Points.Skip(1L));
            }), Map.PlanetRadius, sightingDistance: first.Length);
        }
        return null;
    }

    /// <summary>
    /// Si el jugador viajó: ruta desde [from] (el colosal) hasta un punto a
    /// 1–3 km de [viewer] (§4). Null si no llega.
    /// </summary>
    public ColossusRoute Approach(Vector3 from, Vector3 viewer, ColossusGait gait, IEnumerable<ProtectedZone> extraZones = null)
    {
        extraZones ??= new DartList<ProtectedZone>();
        var blocked = BlockedBy(extraZones);
        var v = viewer.Normalized();
        long a = Map.CellOf(from.X, from.Y, from.Z);
        foreach (long w in _sightPoints(v, gait, blocked).Take(6L))
        {
            var cells = _astar(a, w, gait, blocked);
            if (cells is null)
            {
                continue;
            }
            var r = _route(cells, gait, blocked, true);
            return new ColossusRoute(r.Points, Map.PlanetRadius, sightingDistance: r.Length);
        }
        return null;
    }

    /// <summary>
    /// Celdas a 1–3 km de [v] donde se puede estar, las mejores primero
    /// (cerca de 2 km y de un corredor).
    /// </summary>
    public DartList<long> _sightPoints(Vector3 v, ColossusGait gait, DartSet<long> blocked)
    {
        long center = Map.CellOf(v.X, v.Y, v.Z);
        DartList<(double, long)> @out = new DartList<(double, long)>();
        var seen = DartSet<long>.Of(new long[] { center });
        var queue = DartList<long>.Of(new long[] { center });
        var corridor = D.Build(new DartSet<long>(), l4_ =>
        {
            foreach (var c in Map.Corridors.Values)
            {
                l4_.AddAll(D.Wide(c.Cells));
            }
        });
        for (long k = 0; k < queue.Length; k++)
        {
            long c = queue[k];
            for (long m = 0; m < 8; m++)
            {
                long o = (long)Map.Neighbors[c * 8 + m];
                if (o < 0 || (!seen.Add(o)))
                {
                    continue;
                }
                double d = Map.DistanceTo(o, v.X, v.Y, v.Z);
                if (d > 3000L + Map.CellSize)
                {
                    continue;
                }
                queue.Add(o);
                if (d < 1000L || d > 3000L)
                {
                    continue;
                }
                if (!Map.Standable(o, gait, blocked))
                {
                    continue;
                }
                double score = (System.Math.Abs((d - 2000L)) / 1000L) + (corridor.Contains(o) ? (double)(0L) : (double)(0.5)) + _jitter(o) * 0.2;
                @out.Add((score, o));
            }
        }
        @out.Sort(((double, long) x, (double, long) y) => D.Compare(x.Item1, y.Item1));
        return D.Build(new DartList<long>(), l5_ =>
        {
            foreach ((double, long) e in @out)
            {
                l5_.Add(e.Item2);
            }
        });
    }

    public double _jitter(long c)
    {
        long h = (c * 0x9E3779B1L + Seed * 0x85EBCA6BL) & 0xffffffffL;
        h ^= D.Shr(h, 15);
        h = (h * 0x2C1B3C6D) & 0xffffffffL;
        h ^= D.Shr(h, 12);
        return (double)h / 0xffffffffL;
    }

    public DartList<long> _astar(long a, long b, ColossusGait gait, DartSet<long> blocked, System.Func<long, bool> goal = null, double slack = 0.0)
    {
        // Uno de mar que ya estaba pegado a la orilla puede salir de ahí.
        if (!Map.Standable(a, gait, blocked) && !(gait.Sea && Map.IsSea(a)))
        {
            return null;
        }
        if ((goal is null) && (!Map.Standable(b, gait, blocked)))
        {
            return null;
        }
        System.Func<long, bool> done = goal ?? (System.Func<long, bool>)((long c) => c == b);
        double bx = Map.Dirs[b * 3];
        double by = Map.Dirs[b * 3 + 1];
        double bz = Map.Dirs[b * 3 + 2];
        var g = new DartMap<long, double> { { a, 0.0 } };
        var parent = new DartMap<long, long>();
        double guess(long c)
        {
            return System.Math.Max(0.0, Map.DistanceTo(c, bx, by, bz) - slack);
        }
        var heap = new Heap();
        heap.Push(guess(a), a);
        var closed = new DartSet<long>();
        while (heap.IsNotEmpty)
        {
            long c = heap.Pop();
            if (done(c))
            {
                var path = DartList<long>.Of(new long[] { c });
                long k = c;
                while (k != a)
                {
                    k = parent.Get(k).Value;
                    path.Add(k);
                }
                return path.Reversed.ToList();
            }
            if (!closed.Add(c))
            {
                continue;
            }
            double gc = g.Get(c).Value;
            for (long m = 0; m < 8; m++)
            {
                long o = (long)Map.Neighbors[c * 8 + m];
                if (o < 0 || closed.Contains(o))
                {
                    continue;
                }
                double step = Map.StepCost(c, o, gait, blocked);
                if (step == DartDouble.Infinity)
                {
                    continue;
                }
                double ng = gc + step;
                if (ng < (g.Get(o) ?? DartDouble.Infinity))
                {
                    g[o] = ng;
                    parent[o] = c;
                    heap.Push(ng + guess(o), o);
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Dijkstra desde [a] hasta [range] u de [v]. Guarda el largo (u) del
    /// camino más barato a cada celda.
    /// </summary>
    public Tree _dijkstra(long a, ColossusGait gait, DartSet<long> blocked, Vector3 v, double range)
    {
        var cost = new DartMap<long, double> { { a, 0.0 } };
        var length = new DartMap<long, double> { { a, 0.0 } };
        var parent = new DartMap<long, long>();
        var heap = new Heap();
        heap.Push(0.0, a);
        var closed = new DartSet<long>();
        while (heap.IsNotEmpty)
        {
            long c = heap.Pop();
            if (!closed.Add(c))
            {
                continue;
            }
            for (long m = 0; m < 8; m++)
            {
                long o = (long)Map.Neighbors[c * 8 + m];
                if (o < 0 || closed.Contains(o))
                {
                    continue;
                }
                if (Map.DistanceTo(o, v.X, v.Y, v.Z) > range)
                {
                    continue;
                }
                double step = Map.StepCost(c, o, gait, blocked);
                if (step == DartDouble.Infinity)
                {
                    continue;
                }
                double nc = cost.Get(c).Value + step;
                if (nc < (cost.Get(o) ?? DartDouble.Infinity))
                {
                    cost[o] = nc;
                    length[o] = length.Get(c).Value + Map.Distance(c, o);
                    parent[o] = c;
                    heap.Push(nc, o);
                }
            }
        }
        return new Tree(a, length, parent);
    }

    /// <summary>Ruta por los centros de [cells], alisada si [smooth] (§3).</summary>
    public ColossusRoute _route(DartList<long> cells, ColossusGait gait, DartSet<long> blocked, bool smooth)
    {
        var keep = DartList<long>.Of(new long[] { D.L(cells.First) });
        if (smooth)
        {
            long i = 0;
            while (i < cells.Length - 1)
            {
                long j = System.Math.Min(i + 24, cells.Length - 1);
                while (j > i + 1 && (!_clear(cells[i], cells[j], gait, blocked)))
                {
                    j--;
                }
                keep.Add(cells[j]);
                i = j;
            }
        }
        else
        {
            keep.AddAll(cells.Skip(1L));
        }
        return new ColossusRoute(D.Build(new DartList<Vector3>(), l6_ =>
        {
            foreach (long c in keep)
            {
                l6_.Add(Map.Direction(c));
            }
        }), Map.PlanetRadius);
    }

    /// <summary>
    /// Si el tramo directo de [a] a [b] se puede caminar: muestreado cada
    /// octavo de celda (y a 0,15 celda de cada lado), sin celdas prohibidas
    /// ni pendientes de más.
    /// </summary>
    public bool _clear(long a, long b, ColossusGait gait, DartSet<long> blocked)
    {
        var pa = Map.Direction(a);
        var pb = Map.Direction(b);
        long steps = D.Ceil((Map.Distance(a, b) / (Map.CellSize * 0.125)));
        // Mira también a 0,15 celda de cada lado: una celda que el tramo
        // apenas roza en la esquina no se escapa entre dos muestras.
        var side = pa.Cross(pb);
        if (side.Length2 > 0L)
        {
            side.Normalize();
            side.Scale((Map.CellSize * 0.15) / Map.PlanetRadius);
        }
        long prev = a;
        for (long k = 1; k <= steps; k++)
        {
            double t = (double)k / steps;
            var p = ((pa * (1L - t)) + (pb * t));
            p.Normalize();
            foreach (var q in DartList<Vector3>.Of(new Vector3[] { p + side, p - side }))
            {
                long by = Map.CellOf(q.X, q.Y, q.Z);
                // El atajo tampoco pasa pegado a una ladera (§12.3.1).
                if (!Map.Standable(by, gait, blocked) || !Map.Roomy(by))
                {
                    return false;
                }
            }
            long c = Map.CellOf(p.X, p.Y, p.Z);
            if (c == prev)
            {
                continue;
            }
            if (!Map.Standable(c, gait, blocked))
            {
                return false;
            }
            if (!Map.SlopeOk(prev, c, gait))
            {
                return false;
            }
            prev = c;
        }
        return true;
    }
}

public partial class Tree
{
    public readonly long Root;
    public readonly DartMap<long, double> Length;
    public readonly DartMap<long, long> Parent;

    public Tree(long root, DartMap<long, double> length, DartMap<long, long> parent)
    {
        this.Root = root;
        this.Length = length;
        this.Parent = parent;
    }

    /// <summary>De la raíz a [c].</summary>
    public DartList<long> PathTo(long c)
    {
        var @out = DartList<long>.Of(new long[] { c });
        long k = c;
        while (k != Root)
        {
            k = Parent.Get(k).Value;
            @out.Add(k);
        }
        return @out.Reversed.ToList();
    }
}

/// <summary>Montículo mínimo de (prioridad, celda).</summary>
public partial class Heap
{
    public readonly DartList<double> _p = new DartList<double>();
    public readonly DartList<long> _c = new DartList<long>();

    public bool IsNotEmpty
    {
        get => _p.IsNotEmpty;
    }

    public void Push(double p, long c)
    {
        _p.Add(p);
        _c.Add(c);
        long i = _p.Length - 1;
        while (i > 0)
        {
            long up = D.Shr((i - 1), 1);
            if (_p[up] <= _p[i])
            {
                break;
            }
            _swap(i, up);
            i = up;
        }
    }

    public long Pop()
    {
        long top = _c[0];
        double lastP = _p.RemoveLast();
        long lastC = _c.RemoveLast();
        if (_p.IsNotEmpty)
        {
            _p[0] = lastP;
            _c[0] = lastC;
            long i = 0;
            while (true)
            {
                long l = 2 * i + 1;
                long r = l + 1;
                long m = i;
                if (l < _p.Length && _p[l] < _p[m])
                {
                    m = l;
                }
                if (r < _p.Length && _p[r] < _p[m])
                {
                    m = r;
                }
                if (m == i)
                {
                    break;
                }
                _swap(i, m);
                i = m;
            }
        }
        return top;
    }

    public void _swap(long a, long b)
    {
        double tp = _p[a];
        _p[a] = _p[b];
        _p[b] = tp;
        long tc = _c[a];
        _c[a] = _c[b];
        _c[b] = tc;
    }
}
