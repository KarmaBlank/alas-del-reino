// Traducido de features/creatures/domain/solid_path.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// El camino de la compañera alrededor de la obra (`criaturas.md`
/// §7.2.3). Dart puro.
///
/// Si algo sólido corta la línea de ella a su meta, arma un camino con A*
/// en una grilla local del plano del suelo y va al punto más lejano del
/// camino que ve derecho. Sin camino, se frena.
/// </summary>
public partial class SolidRoute
{
    /// <summary>Cada cuánto mira si la línea a la meta está libre (s).</summary>
    public const double CheckEvery = 0.25;
    /// <summary>
    /// Cada cuánto rehace el camino mientras siga tapado (s), y cuánto
    /// tiene que moverse la meta para rehacerlo antes (u).
    /// </summary>
    public const double ReplanEvery = 1.0;
    /// <summary>
    /// Cada cuánto rehace el camino mientras siga tapado (s), y cuánto
    /// tiene que moverse la meta para rehacerlo antes (u).
    /// </summary>
    public const double GoalMoved = 1.5;
    /// <summary>Lo más que explora el A* (celdas).</summary>
    public const long MaxNodes = 1500;
    /// <summary>Cuánto más allá de la meta y de ella puede ir el camino (u).</summary>
    public const double Margin = 6.0;
    /// <summary>
    /// Qué parte de su medio ancho prueba el camino: el cuerpo se resbala
    /// un poco por los bordes (§4.7.5). Menos deja pasar el camino por
    /// rendijas donde el cuerpo no entra.
    /// </summary>
    public const double WidthShare = 0.85;
    public double _check = 0.0;
    public double _age = DartDouble.Infinity;
    public bool _clear = true;
    public DartList<Vector3> _path;
    public readonly Vector3 _goalAt = new Vector3(default(Vector3.CtorZero));

    /// <summary>Si la última vez no encontró camino (la meta encerrada).</summary>
    public bool NoPath
    {
        get => (!_clear) && (_path is null);
    }

    /// <summary>Si va siguiendo un camino (la línea derecha estaba tapada).</summary>
    public bool Detouring
    {
        get => (!_clear) && (_path is not null);
    }

    /// <summary>El camino de ahora (para las pruebas y el dibujo de depuración).</summary>
    public DartList<Vector3> Path
    {
        get => _path;
    }

    public void Reset()
    {
        _check = 0.0;
        _age = DartDouble.Infinity;
        _clear = true;
        _path = null;
    }

    /// <summary>
    /// Hacia dónde ir (tangente, unitaria) desde [from] a [goal], o null si
    /// no hay camino (se frena). [cell]: el lado de la celda de la grilla
    /// (u). [blocked] y [ground] los da el mundo.
    /// </summary>
    public Vector3 Steer(double dt, Vector3 from, Vector3 goal, Vector3 up, double cell, System.Func<Vector3, bool> blocked, System.Func<Vector3, Vector3> ground)
    {
        _check -= dt;
        _age += dt;
        if (_check <= 0L)
        {
            _check = CheckEvery;
            _clear = LineClear(from, goal, cell, blocked, ground);
            if (_clear)
            {
                _path = null;
            }
        }
        if ((!_clear) && (_age >= ReplanEvery || _goalAt.DistanceTo(goal) > GoalMoved || ((_path is not null) && _path.IsEmpty)))
        {
            _age = 0.0;
            _goalAt.SetFrom(goal);
            _path = Plan(from: from, goal: goal, up: up, cell: cell, blocked: blocked, ground: ground);
        }
        Vector3 flat(Vector3 v)
        {
            var t = v - (up * v.Dot(up));
            return (t.Length2 < 1e-12) ? new Vector3(default(Vector3.CtorZero)) : t.Normalized();
        }
        if (_clear)
        {
            return flat(goal - from);
        }
        var p = _path;
        if (p is null)
        {
            return null;
        }
        // Lo ya pasado se descarta; va al más lejano que ve derecho (de los
        // próximos 6).
        while (p.Length > 1 && _flatDist(((Vector3)(object)p.First), from, up) < cell * 0.75)
        {
            p.RemoveAt(0L);
        }
        if (p.IsEmpty)
        {
            return flat(goal - from);
        }
        var target = ((Vector3)(object)p.First);
        for (long k = System.Math.Min(p.Length, 6L) - 1; k > 0; k--)
        {
            if (LineClear(from, p[k], cell, blocked, ground))
            {
                target = p[k];
                break;
            }
        }
        return flat(target - from);
    }

    public static double _flatDist(Vector3 a, Vector3 b, Vector3 up)
    {
        var d = a - b;
        d.Sub(up * d.Dot(up));
        return d.Length;
    }

    /// <summary>
    /// Si de [a] a [b] no hay nada sólido: muestras cada media celda, en el
    /// suelo (sin la punta de salida, que puede estar rozando una pared).
    /// </summary>
    public static bool LineClear(Vector3 a, Vector3 b, double cell, System.Func<Vector3, bool> blocked, System.Func<Vector3, Vector3> ground)
    {
        var d = b - a;
        double len = d.Length;
        long n = D.Ceil((len / (cell * 0.5)));
        for (long i = 1; i <= n; i++)
        {
            var p = a + (d * ((double)i / n));
            if (blocked(ground(p)))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Un camino de [from] a [goal] con A* en celdas de [cell] u del plano
    /// del suelo en [from] (8 vecinos). Los puntos van en el suelo; el
    /// último es la meta. null si no hay (la meta encerrada) o si explora
    /// más de [maxNodes]. La celda de salida cuenta como libre (puede estar
    /// rozando una pared) y llegar a ≤ 1,5 celdas de la meta es llegar.
    /// </summary>
    public static DartList<Vector3> Plan(Vector3 from, Vector3 goal, Vector3 up, double cell, System.Func<Vector3, bool> blocked, System.Func<Vector3, Vector3> ground)
    {
        var u = up.Normalized();
        var east = u.Cross(Vector3.Create(0.0, 0.0, 1.0));
        if (east.Length2 < 1e-6)
        {
            east = u.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        east.Normalize();
        var north = east.Cross(u);
        north.Normalize();
        var g = goal - from;
        double gx = g.Dot(east) / cell;
        double gz = g.Dot(north) / cell;
        double reach = System.Math.Sqrt(gx * gx + gz * gz) + (Margin / cell);
        long key(long i, long j)
        {
            return (i + 4096) * 8192 + (j + 4096);
        }
        var pointOf = new DartMap<long, Vector3>();
        var freeOf = new DartMap<long, bool>();
        Vector3 at(long i, long j)
        {
            return pointOf.PutIfAbsent(key(i, j), () => ground(from + (east * (i * cell)) + (north * (j * cell))));
        }
        // Tapada en su centro, prueba corrida ⅓ de celda a cada lado: un
        // hueco más angosto que la celda (una puerta) casi nunca cae justo en
        // la grilla. El punto libre queda como el de la celda.
        var nudge = DartList<(double, double)>.Unmodifiable(new (double, double)[]
        {
            (1.0, 0.0),
            (-1.0, 0.0),
            (0.0, 1.0),
            (0.0, -1.0),
        });
        bool free(long i, long j)
        {
            if ((i == 0) && (j == 0))
            {
                return true;
            }
            return freeOf.PutIfAbsent(key(i, j), () =>
            {
                if (!blocked(at(i, j)))
                {
                    return true;
                }
                foreach (var it1_ in nudge)
                {
                    double a = it1_.Item1;
                    double b = it1_.Item2;
                    var p = ground(from + (east * ((i + (a / 3L)) * cell)) + (north * ((j + (b / 3L)) * cell)));
                    if (!blocked(p))
                    {
                        pointOf[key(i, j)] = p;
                        return true;
                    }
                }
                return false;
            });
        }
        double h(long i, long j)
        {
            double dx = System.Math.Abs((i - gx));
            double dz = System.Math.Abs((j - gz));
            return System.Math.Max(dx, dz) + (D.Sqrt2 - 1L) * System.Math.Min(dx, dz);
        }
        var cost = new DartMap<long, double> { { key(0L, 0L), 0.0 } };
        var cameFrom = new DartMap<long, long>();
        var open = new DartSplayTreeMap<(double, long), (long, long)>(((double, long) a, (double, long) b) => (a.Item1 != b.Item1) ? D.Compare(a.Item1, b.Item1) : D.Compare(a.Item2, b.Item2));
        long seq = 0;
        open[(h(0L, 0L), seq++)] = (0L, 0L);
        long explored = 0;
        while (open.IsNotEmpty)
        {
            (double, long) first = open.FirstKeyV().Value;
            var (i, j) = open.RemoveOrNull(first).Value;
            long k = key(i, j);
            double c = cost.Get(k).Value;
            // Una entrada vieja (ya se llegó más barato).
            if (first.Item1 > c + h(i, j) + 1e-9)
            {
                continue;
            }
            if (h(i, j) <= 1.5)
            {
                DartList<Vector3> @out = new DartList<Vector3>();
                long at0 = k;
                while (at0 != key(0L, 0L))
                {
                    @out.Add(pointOf[at0]);
                    at0 = cameFrom.Get(at0).Value;
                }
                var o2_ = @out.Reversed.ToList();
                o2_.Add(goal.Clone());
                return o2_;
            }
            if ((++explored) > MaxNodes)
            {
                return null;
            }
            for (long di = -1; di <= 1; di++)
            {
                for (long dj = -1; dj <= 1; dj++)
                {
                    if ((di == 0) && (dj == 0))
                    {
                        continue;
                    }
                    long ni = i + di;
                    long nj = j + dj;
                    if (System.Math.Sqrt(ni * ni + nj * nj) > reach)
                    {
                        continue;
                    }
                    if (!free(ni, nj))
                    {
                        continue;
                    }
                    // En diagonal, sin cortar la esquina de una pared.
                    if ((di != 0) && (dj != 0) && ((!free(i + di, j)) || (!free(i, j + dj))))
                    {
                        continue;
                    }
                    long nk = key(ni, nj);
                    double nc = c + (((di != 0) && (dj != 0)) ? D.Sqrt2 : 1.0);
                    if (nc >= (cost.Get(nk) ?? DartDouble.Infinity))
                    {
                        continue;
                    }
                    cost[nk] = nc;
                    cameFrom[nk] = k;
                    at(ni, nj);
                    open[(nc + h(ni, nj), seq++)] = (ni, nj);
                }
            }
        }
        return null;
    }
}
