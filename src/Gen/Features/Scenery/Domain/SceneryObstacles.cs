// Traducido de features/scenery/domain/scenery_obstacles.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Domain;


/// <summary>
/// Formas sólidas de rocas y árboles (`scenery.md` §6), para que el viajero
/// choque con ellas. Cada una es una **cápsula** a lo largo de su "arriba"
/// (segmento de media longitud [halfLength] y radio [radius]) achatada en
/// ese eje por [squash] (&lt; 1: elipsoide).
///
/// Las piedras usan el mismo registro con [squash] negativo: son su
/// poliedro exacto (`RockHull`, `scenery_v2.md` §20.6).
///
/// Se guardan empaquetadas en un `Float32List` de [stride] números por
/// forma, para cruzar del isolate que arma la escenografía sin copias.
/// </summary>
public partial class Obstacle
{
    public const long Stride = 9;
    public readonly Vector3 Center;
    public readonly Vector3 Up;
    public readonly double Radius;
    public readonly double HalfLength;
    public readonly double Squash;

    public Obstacle(Vector3 center, Vector3 up, double radius, double halfLength = 0.0, double squash = 1.0)
    {
        this.Center = center;
        this.Up = up;
        this.Radius = radius;
        this.HalfLength = halfLength;
        this.Squash = squash;
    }

    /// <summary>
    /// Una piedra de la [variant] (sus planos en `SceneryObstacles.rockHulls`)
    /// con el suelo en [ground], su "arriba" [up], [width] de ancho y girada
    /// [yaw] (como `addRock`).
    /// </summary>
    public static Obstacle Rock(Vector3 ground, Vector3 up, double width, long variant, double yaw)
    {
        return new Obstacle(ground, up, width, halfLength: width * RockHull.ReachBeyondWidth, squash: RockHull.Tag(variant, yaw));
    }

    public bool IsRock
    {
        get => RockHull.IsRock(Squash);
    }

    public void WriteTo(DartList<double> @out)
    {
        @out.AddAll(DartList<double>.Of(new double[]
        {
            Center.X,
            Center.Y,
            Center.Z,
            Up.X,
            Up.Y,
            Up.Z,
            Radius,
            HalfLength,
            Squash,
        }));
    }

    /// <summary>
    /// Cuánto hay que mover una esfera de radio [r] en [p] para que quede
    /// fuera de la forma, o null si no la toca ([hulls]: los planos de las
    /// piedras).
    /// </summary>
    public Vector3 Push(Vector3 p, double r, DartList<float[]> hulls = null)
    {
        hulls ??= new DartList<float[]>();
        return SceneryObstaclesLib._push(p, r, Center.X, Center.Y, Center.Z, Up.X, Up.Y, Up.Z, Radius, HalfLength, Squash, hulls);
    }
}

/// <summary>
/// Las formas de un parche por casillas (`rendimiento.md` §10.13): cada
/// casilla del plano del parche guarda, en orden, las que pueden tocar una
/// esfera de hasta [maxProbe] u ahí. Preguntar mira una casilla, no las
/// cientos de formas de un bosque; el resultado es el mismo.
/// </summary>
public partial class ObstacleGrid
{
    public const double Cell = 2.0;
    public const double MaxProbe = 1.3;
    public const double _slack = 0.01;
    public readonly Vector3 _a;
    public readonly Vector3 _b;
    public readonly double _u0;
    public readonly double _v0;
    public readonly long _cols;
    public readonly long _rows;
    /// <summary>
    /// Dónde empieza cada casilla en [items] (el lugar de la forma en los
    /// datos del parche, de menor a mayor).
    /// </summary>
    public readonly int[] Start;
    /// <summary>
    /// Dónde empieza cada casilla en [items] (el lugar de la forma en los
    /// datos del parche, de menor a mayor).
    /// </summary>
    public readonly int[] Items;

    public struct CtorPrivate { }
    public ObstacleGrid(CtorPrivate _, Vector3 _a, Vector3 _b, double _u0, double _v0, long _cols, long _rows, int[] start, int[] items)
    {
        this._a = _a;
        this._b = _b;
        this._u0 = _u0;
        this._v0 = _v0;
        this._cols = _cols;
        this._rows = _rows;
        this.Start = start;
        this.Items = items;
    }

    public static ObstacleGrid Create(float[] f, Vector3 center)
    {
        Vector3 up = (center.Length2 < 1e-9) ? Vector3.Create(0.0, 1.0, 0.0) : center.Normalized();
        var a = ((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0)).Cross(up);
        a.Normalize();
        var b = up.Cross(a);
        long n = D.DivInt(f.Length, Obstacle.Stride);
        // La huella de cada forma: nunca más chica que lo que toca.
        double[] box = new double[n * 4];
        double u0 = DartDouble.Infinity;
        double v0 = DartDouble.Infinity;
        double u1 = -DartDouble.Infinity;
        double v1 = -DartDouble.Infinity;
        for (long k = 0; k < n; k++)
        {
            long i = k * Obstacle.Stride;
            double side = (double)f[i + 6] + MaxProbe;
            double ball = side + (double)f[i + 7];
            double squash = (double)f[i + 8];
            double along = (squash < 0L) ? ball : System.Math.Min(ball, ball * squash);
            double half(Vector3 e)
            {
                if (squash < 0L)
                {
                    return ball + _slack;
                }
                double lean = System.Math.Abs(((double)f[i + 3] * e.X + (double)f[i + 4] * e.Y + (double)f[i + 5] * e.Z));
                return System.Math.Min(ball, side + lean * along) + _slack;
            }
            double u = (double)f[i] * a.X + (double)f[i + 1] * a.Y + (double)f[i + 2] * a.Z;
            double v = (double)f[i] * b.X + (double)f[i + 1] * b.Y + (double)f[i + 2] * b.Z;
            double hu = half(a);
            double hv = half(b);
            box[k * 4] = u - hu;
            box[k * 4 + 1] = u + hu;
            box[k * 4 + 2] = v - hv;
            box[k * 4 + 3] = v + hv;
            u0 = System.Math.Min(u0, u - hu);
            u1 = System.Math.Max(u1, u + hu);
            v0 = System.Math.Min(v0, v - hv);
            v1 = System.Math.Max(v1, v + hv);
        }
        long cols = D.Floor(((u1 - u0) / Cell)) + 1;
        long rows = D.Floor(((v1 - v0) / Cell)) + 1;
        int[] start = new int[cols * rows + 1];
        void each(System.Action<long, long> put)
        {
            for (long k = 0; k < n; k++)
            {
                long i0 = D.Floor(((box[k * 4] - u0) / Cell));
                long i1 = D.Floor(((box[k * 4 + 1] - u0) / Cell));
                long j0 = D.Floor(((box[k * 4 + 2] - v0) / Cell));
                long j1 = D.Floor(((box[k * 4 + 3] - v0) / Cell));
                for (long j = j0; j <= j1; j++)
                {
                    for (long i = i0; i <= i1; i++)
                    {
                        put(j * cols + i, k);
                    }
                }
            }
        }
        each((long c, long _1) => { start[c + 1]++; });
        for (long c = 0; c < cols * rows; c++)
        {
            start[c + 1] = (int)((long)start[c + 1] + (long)start[c]);
        }
        int[] at = DartTyped.Int32ListFromList(start);
        int[] items = new int[D.L(start.Last)];
        each((long c, long k) => { items[at[c]++] = (int)(k * Obstacle.Stride); });
        return new ObstacleGrid(default(ObstacleGrid.CtorPrivate), a, b, u0, v0, cols, rows, start, items);
    }

    /// <summary>La casilla de [p], o -1 si ahí no hay nada.</summary>
    public long CellOf(Vector3 p)
    {
        long i = D.Floor(((p.X * _a.X + p.Y * _a.Y + p.Z * _a.Z - _u0) / Cell));
        long j = D.Floor(((p.X * _b.X + p.Y * _b.Y + p.Z * _b.Z - _v0) / Cell));
        return (i < 0 || j < 0 || i >= _cols || j >= _rows) ? -1L : j * _cols + i;
    }
}

public partial class SceneryObstaclesPatch
{
    public readonly Vector3 Center;
    public readonly double Reach;
    public readonly float[] Data;
    public readonly long[] Ids;
    /// <summary>
    /// Se arma la primera vez que algo pregunta cerca: la mayoría de los
    /// parches cargados nunca se tocan.
    /// </summary>
    private ObstacleGrid GridLate;
    private bool GridLateSet;
    public ObstacleGrid Grid
    {
        get
        {
            if (!GridLateSet) { GridLate = ObstacleGrid.Create(Data, Center); GridLateSet = true; }
            return GridLate;
        }
        set { GridLate = value; GridLateSet = true; }
    }

    public SceneryObstaclesPatch(Vector3 center, double reach, float[] data, long[] ids)
    {
        this.Center = center;
        this.Reach = reach;
        this.Data = data;
        this.Ids = ids;
    }
}

/// <summary>
/// Todas las formas sólidas cargadas, por parche. La escenografía agrega
/// las de los parches cercanos y las quita cuando los olvida.
/// </summary>
public partial class SceneryObstacles
{
    public readonly DartMap<object, SceneryObstaclesPatch> _patches = new DartMap<object, SceneryObstaclesPatch>();
    /// <summary>Para comparar con la cuenta entera (pruebas).</summary>
    public bool UseGrid = true;
    /// <summary>
    /// Las piedras picadas (`recursos.md` §5.12), por id: los planos de los
    /// cortes del pico (se suman a los de su variante; el choque sigue a lo
    /// que queda) o vacío si se partió (no choca más). Lo pone la vista de
    /// las piedras picadas con la misma forma que dibuja, que sale del
    /// estado compartido (coop) y guardado: al cargar, igual.
    /// </summary>
    public readonly DartMap<long, float[]> RockCuts = new DartMap<long, float[]>();
    /// <summary>
    /// Los planos de cada variante de piedra (nx, ny, nz, d; ancho 1), y sus
    /// caras para dibujarlas con `--choques`. Los pone la escenografía al
    /// armar las variantes de este mundo; sin ellos las piedras no chocan.
    /// </summary>
    public DartList<float[]> RockHulls = new DartList<float[]>();
    public DartList<DartList<DartList<Vector3>>> RockFaces = new DartList<DartList<DartList<Vector3>>>();

    public float[] _cutsOf(long[] ids, float[] f, long i)
    {
        if (RockCuts.IsEmpty || (ids is null) || (double)f[i + 8] >= 0L)
        {
            return null;
        }
        long k = D.DivInt(i, Obstacle.Stride);
        return (k < ids.Length) ? (float[])(RockCuts[ids[k]]) : (float[])(null);
    }

    public long PatchCount
    {
        get => _patches.Length;
    }

    /// <summary>
    /// Guarda las formas de un parche (una esfera que las envuelve a todas
    /// se calcula aquí, para descartar parches lejanos rápido).
    ///
    /// [ids]: el id de cada forma (para los cortes de [rockCuts]).
    /// </summary>
    public void Put(object key, float[] data, long[] ids = null)
    {
        if (data.Length < Obstacle.Stride)
        {
            _patches.Remove(key);
            return;
        }
        var center = new Vector3(default(Vector3.CtorZero));
        long n = D.DivInt(data.Length, Obstacle.Stride);
        for (long i = 0; i < data.Length; i += Obstacle.Stride)
        {
            center.Add(Vector3.Create((double)data[i], (double)data[i + 1], (double)data[i + 2]));
        }
        center.Scale((double)1 / n);
        double reach = 0.0;
        for (long i = 0; i < data.Length; i += Obstacle.Stride)
        {
            double d = center.DistanceTo(Vector3.Create((double)data[i], (double)data[i + 1], (double)data[i + 2])) + (double)data[i + 6] + (double)data[i + 7];
            reach = System.Math.Max(reach, d);
        }
        _patches[key] = new SceneryObstaclesPatch(center, reach, data, ids);
    }

    public void Remove(object key)
    {
        _patches.Remove(key);
    }

    public void Clear()
    {
        _patches.Clear();
    }

    /// <summary>Cada forma a ≤ [r] u de [p] (para dibujarlas con `--choques`).</summary>
    public void ForEachNear(Vector3 p, double r, System.Action<Obstacle> f)
    {
        foreach (var patch in _patches.Values)
        {
            double d = patch.Reach + r;
            if (patch.Center.DistanceToSquared(p) > d * d)
            {
                continue;
            }
            float[] a = patch.Data;
            for (long i = 0; i + Obstacle.Stride <= a.Length; i += Obstacle.Stride)
            {
                var c = Vector3.Create((double)a[i], (double)a[i + 1], (double)a[i + 2]);
                if (c.DistanceTo(p) > r + (double)a[i + 6] + (double)a[i + 7])
                {
                    continue;
                }
                f(new Obstacle(c, Vector3.Create((double)a[i + 3], (double)a[i + 4], (double)a[i + 5]), (double)a[i + 6], halfLength: (double)a[i + 7], squash: (double)a[i + 8]));
            }
        }
    }

    /// <summary>
    /// Empuje total para sacar una esfera de radio [r] en [p] de todo lo que
    /// toca (null si no toca nada). Se aplica dos veces por si al salir de
    /// una forma entra en otra (dos troncos juntos).
    /// </summary>
    public Vector3 Push(Vector3 p, double r)
    {
        Vector3 total = default;
        var at = p;
        for (long pass = 0; pass < 2; pass++)
        {
            Vector3 step = default;
            foreach (var patch in _patches.Values)
            {
                double d = patch.Reach + r;
                if (patch.Center.DistanceToSquared(at) > d * d)
                {
                    continue;
                }
                float[] f = patch.Data;
                if (UseGrid && r <= ObstacleGrid.MaxProbe)
                {
                    var g = patch.Grid;
                    long c = g.CellOf(at);
                    if (c < 0)
                    {
                        continue;
                    }
                    long k = (long)g.Start[c];
                    long end = (long)g.Start[c + 1];
                    while (k < end)
                    {
                        long i = (long)g.Items[k++];
                        var s = SceneryObstaclesLib._push(at, r, (double)f[i], (double)f[i + 1], (double)f[i + 2], (double)f[i + 3], (double)f[i + 4], (double)f[i + 5], (double)f[i + 6], (double)f[i + 7], (double)f[i + 8], RockHulls, _cutsOf(patch.Ids, f, i));
                        if (s is null)
                        {
                            continue;
                        }
                        at = at + s;
                        var o1_ = (step ?? new Vector3(default(Vector3.CtorZero)));
                        o1_.Add(s);
                        step = o1_;
                        // Se movió: sigue desde la forma que viene, en su casilla nueva.
                        c = g.CellOf(at);
                        if (c < 0)
                        {
                            break;
                        }
                        k = (long)g.Start[c];
                        end = (long)g.Start[c + 1];
                        while (k < end && (long)g.Items[k] <= i)
                        {
                            k++;
                        }
                    }
                    continue;
                }
                for (long i = 0; i + Obstacle.Stride <= f.Length; i += Obstacle.Stride)
                {
                    var s = SceneryObstaclesLib._push(at, r, (double)f[i], (double)f[i + 1], (double)f[i + 2], (double)f[i + 3], (double)f[i + 4], (double)f[i + 5], (double)f[i + 6], (double)f[i + 7], (double)f[i + 8], RockHulls, _cutsOf(patch.Ids, f, i));
                    if (s is null)
                    {
                        continue;
                    }
                    at = at + s;
                    var o2_ = (step ?? new Vector3(default(Vector3.CtorZero)));
                    o2_.Add(s);
                    step = o2_;
                }
            }
            if (step is null)
            {
                break;
            }
            var o3_ = (total ?? new Vector3(default(Vector3.CtorZero)));
            o3_.Add(step);
            total = o3_;
        }
        return total;
    }

    /// <summary>
    /// Lo primero que toca una esfera de radio [r] que va de [a] a [b] (la
    /// flecha, `combate.md` §18.30): en qué fracción del tramo (0–1), la
    /// clave del parche y si es piedra. Se prueba cada [probe] u, solo con
    /// las formas que pasan cerca del tramo. null si no toca nada.
    /// </summary>
    public (object Key, bool Rock, double T)? FirstAlong(Vector3 a, Vector3 b, double r, double probe = 0.05)
    {
        var seg = b - a;
        double len = seg.Length;
        var mid = (a + b);
        mid.Scale(0.5);
        (object Key, bool Rock, double T)? best = default;
        var p = new Vector3(default(Vector3.CtorZero));
        foreach (var e in _patches.Entries)
        {
            var patch = ((SceneryObstaclesPatch)(object)e.Value);
            double d = patch.Reach + r + (len / 2L);
            if (patch.Center.DistanceToSquared(mid) > d * d)
            {
                continue;
            }
            float[] f = patch.Data;
            for (long i = 0; i + Obstacle.Stride <= f.Length; i += Obstacle.Stride)
            {
                // Rápido: el tramo contra la esfera que envuelve la forma.
                double reach = (double)f[i + 6] + (double)f[i + 7] + r;
                double cx = (double)f[i] - a.X;
                double cy = (double)f[i + 1] - a.Y;
                double cz = (double)f[i + 2] - a.Z;
                double k = (len < 1e-9) ? 0.0 : D.Clamp((double)((cx * seg.X + cy * seg.Y + cz * seg.Z) / (len * len)), 0.0, 1.0);
                double qx = cx - seg.X * k;
                double qy = cy - seg.Y * k;
                double qz = cz - seg.Z * k;
                if (qx * qx + qy * qy + qz * qz > reach * reach)
                {
                    continue;
                }
                long steps = System.Math.Max(1L, D.Ceil((len / probe)));
                long limit = (best is null) ? steps : D.Floor((best.Value.T * steps));
                for (long s = 0; s <= limit; s++)
                {
                    double t = (double)s / steps;
                    p.SetFrom(seg);
                    p.Scale(t);
                    p.Add(a);
                    var hit = SceneryObstaclesLib._push(p, r, (double)f[i], (double)f[i + 1], (double)f[i + 2], (double)f[i + 3], (double)f[i + 4], (double)f[i + 5], (double)f[i + 6], (double)f[i + 7], (double)f[i + 8], RockHulls, _cutsOf(patch.Ids, f, i));
                    if (hit is null)
                    {
                        continue;
                    }
                    best = (Key: e.Key, Rock: RockHull.IsRock((double)f[i + 8]), T: t);
                    break;
                }
            }
        }
        return best;
    }

    /// <summary>
    /// La primera forma que toca la esfera de radio [r] en [p]: su clave y
    /// si es piedra (el fuego busca árboles, `fuego.md` §2). Con [rock], solo
    /// piedras. null si nada.
    /// </summary>
    public (object Key, bool Rock)? Touching(Vector3 p, double r, bool rock = false)
    {
        foreach (var e in _patches.Entries)
        {
            var patch = ((SceneryObstaclesPatch)(object)e.Value);
            double d = patch.Reach + r;
            if (patch.Center.DistanceToSquared(p) > d * d)
            {
                continue;
            }
            float[] f = patch.Data;
            for (long i = 0; i + Obstacle.Stride <= f.Length; i += Obstacle.Stride)
            {
                if (rock && !RockHull.IsRock((double)f[i + 8]))
                {
                    continue;
                }
                var hit = SceneryObstaclesLib._push(p, r, (double)f[i], (double)f[i + 1], (double)f[i + 2], (double)f[i + 3], (double)f[i + 4], (double)f[i + 5], (double)f[i + 6], (double)f[i + 7], (double)f[i + 8], RockHulls, _cutsOf(patch.Ids, f, i));
                if (hit is not null)
                {
                    return (Key: e.Key, Rock: RockHull.IsRock((double)f[i + 8]));
                }
            }
        }
        return null;
    }
}
public static partial class SceneryObstaclesLib
{

    public static Vector3 _push(Vector3 p, double r, double cx, double cy, double cz, double ux, double uy, double uz, double radius, double half, double squash, DartList<float[]> hulls, float[] cuts = null)
    {
        if (squash < 0L)
        {
            // Partida: ya no hay piedra (los pedazos no chocan).
            if ((cuts is not null) && cuts.IsEmpty)
            {
                return null;
            }
            return RockHull.Push(p, r, cx, cy, cz, ux, uy, uz, radius, squash, hulls, cuts);
        }
        double dx = p.X - cx;
        double dy = p.Y - cy;
        double dz = p.Z - cz;
        double along = dx * ux + dy * uy + dz * uz;
        // Rápido: fuera de la esfera que envuelve la forma.
        double reach = radius + half + r;
        if (dx * dx + dy * dy + dz * dz > reach * reach)
        {
            return null;
        }
        double lx = dx - ux * along;
        double ly = dy - uy * along;
        double lz = dz - uz * along;
        // En el espacio "des-achatado" la forma es una cápsula normal.
        double a = along / squash;
        double t = D.Clamp((double)a, -half, half);
        double qa = a - t;
        double len2 = lx * lx + ly * ly + lz * lz + qa * qa;
        double need = radius + r;
        if (len2 >= need * need)
        {
            return null;
        }
        double len = System.Math.Sqrt(len2);
        if (len < 1e-6)
        {
            return Vector3.Create(ux, uy, uz) * need;
        }
        double k = (need - len) / len;
        // Lo lateral sale tal cual; lo que va por el eje vuelve a achatarse.
        double pa = qa * k * squash;
        return Vector3.Create(lx * k + ux * pa, ly * k + uy * pa, lz * k + uz * pa);
    }
}
