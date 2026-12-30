// Traducido de features/digging/domain/cave_surface.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// Dónde las cuevas abrieron la superficie (`cuevas_v3.md` §5.2): para no
/// dejar pasto, flores, matas, rocas ni árboles flotando sobre el hoyo.
///
/// Mira lo mismo que el mallador, sin lo picado por el jugador: el campo
/// de cuevas ([CaveField], las bocas de v3 o las entradas de v2) y las
/// operaciones de las cuevas de picar (`picar.md` §16, [DigCaves]: los
/// barrancos, las bocas grandes, las bajadas y sus puentes).
///
/// Las operaciones de cada región se arman la primera vez que se pregunta
/// cerca (con las 8 de alrededor: un barranco cruza el borde) y quedan en
/// un índice de celdas de [cell] u con las que tocan la superficie. Una
/// consulta lejos de todo: una búsqueda en el índice y la de las bocas.
/// </summary>
public partial class CaveSurface
{
    /// <summary>Lado de las celdas del índice (u).</summary>
    public const double Cell = 4.0;
    public readonly long Seed;
    public readonly CaveField Field;
    /// <summary>
    /// El radio del suelo natural en una dirección unitaria (el agua cuenta
    /// como el mar), el mismo que usa `buildDigCaves`.
    /// </summary>
    public readonly System.Func<Vector3, double> Ground;
    /// <summary>
    /// Regiones cuyo vecindario (3 × 3) ya está en el índice, y regiones
    /// armadas.
    /// </summary>
    public readonly DartSet<long> _covered = new DartSet<long>();
    public readonly DartSet<long> _built = new DartSet<long>();
    /// <summary>
    /// Las operaciones que tocan la superficie, en el orden en que las
    /// aplica el mallador, y por celda los índices de las que la tocan.
    /// </summary>
    public readonly DartList<DigOp> _ops = new DartList<DigOp>();
    public readonly DartMap<long, DartList<long>> _cells = new DartMap<long, DartList<long>>();

    public CaveSurface(long seed, CaveField @field, System.Func<Vector3, double> ground)
    {
        this.Seed = seed;
        this.Field = @field;
        this.Ground = ground;
    }

    /// <summary>
    /// Si la cueva abrió la superficie en la columna de (x, y, z): aire a
    /// [CaveField.openDepths] u bajo el suelo natural ([groundRadius]).
    /// Pura por semilla: no mira lo picado por el jugador.
    /// </summary>
    public bool OpenAt(double x, double y, double z, double groundRadius)
    {
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        double ux = x / len;
        double uy = y / len;
        double uz = z / len;
        // El índice de la región del punto (y sus vecinas), una vez.
        var dir = Vector3.Create(ux, uy, uz);
        (long, long, long) r = DigCaves.RegionOf(dir);
        long rk = _regionKey(r);
        if (!_covered.Contains(rk))
        {
            _cover(r, rk);
        }
        // La celda del punto a media hondura.
        double m = groundRadius - 0.5;
        var ids = _cells[_cellKey(ux * m, uy * m, uz * m)];
        if (ids is null)
        {
            return Field.OpenAt(x, y, z, groundRadius);
        }
        var ops = D.Build(new DartList<DigOp>(), l1_ =>
        {
            foreach (long i in ids)
            {
                l1_.Add(_ops[i]);
            }
        });
        foreach (double s in CaveField.OpenDepths)
        {
            double k = groundRadius - s;
            if (DigOps.DensityWith(groundRadius, ux * k, uy * k, uz * k, ops, caves: Field) < 0L)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Si hay algo abierto por las cuevas a menos de [reach] u de (x, y, z)
    /// (un punto en la superficie): una boca del campo o una operación de
    /// las cuevas de picar. false: ningún punto a menos de [reach] u puede
    /// dar [openAt] (para descartar una tesela o un objeto entero con una
    /// sola pregunta).
    /// </summary>
    public bool AnyNear(double x, double y, double z, double reach)
    {
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        (long, long, long) r = DigCaves.RegionOf(Vector3.Create(x / len, y / len, z / len));
        long rk = _regionKey(r);
        if (!_covered.Contains(rk))
        {
            _cover(r, rk);
        }
        if (Field.EntrancesNear(x, y, z, Field.MouthRadius + reach).IsNotEmpty)
        {
            return true;
        }
        long i0 = D.Floor(((x - reach) / Cell));
        long i1 = D.Floor(((x + reach) / Cell));
        long j0 = D.Floor(((y - reach) / Cell));
        long j1 = D.Floor(((y + reach) / Cell));
        long k0 = D.Floor(((z - reach) / Cell));
        long k1 = D.Floor(((z + reach) / Cell));
        for (long i = i0; i <= i1; i++)
        {
            for (long j = j0; j <= j1; j++)
            {
                for (long k = k0; k <= k1; k++)
                {
                    if (_cells.ContainsKey(_pack(i, j, k)))
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    public void _cover((long, long, long) r, long rk)
    {
        var (face, a, b) = r;
        for (long da = -1; da <= 1; da++)
        {
            for (long db = -1; db <= 1; db++)
            {
                long na = a + da;
                long nb = b + db;
                if (na < 0 || nb < 0 || na >= DigCaves.Regions || nb >= DigCaves.Regions)
                {
                    continue;
                }
                (long, long, long) n = (face, na, nb);
                long nk = _regionKey(n);
                if (!_built.Add(nk))
                {
                    continue;
                }
                var cave = DigCaves.CaveOf(Seed, n, Ground, Field.Sea, @field: Field);
                if (cave is not null)
                {
                    _index(cave.Ops);
                }
            }
        }
        _covered.Add(rk);
    }

    /// <summary>
    /// Las operaciones que llegan a la franja de la superficie (de
    /// [CaveField.openDepths].last + margen bajo el suelo hasta un poco
    /// encima), en las celdas que toca su caja.
    /// </summary>
    public void _index(DartList<DigOp> ops)
    {
        const double band = 1.5;
        foreach (var o in ops)
        {
            if (o.Kind == DigOpKind.Window)
            {
                continue;
            }
            var c = o.Center;
            double len = c.Length;
            double g = Ground(c / len);
            double reach = o.Radius + 0.2;
            // Del todo arriba del suelo o del todo debajo de la franja: no.
            if (len - reach > g + 0.5 || len + reach < g - band)
            {
                continue;
            }
            long i = _ops.Length;
            _ops.Add(o);
            double e = reach + band;
            long x0 = D.Floor(((c.X - e) / Cell));
            long x1 = D.Floor(((c.X + e) / Cell));
            long y0 = D.Floor(((c.Y - e) / Cell));
            long y1 = D.Floor(((c.Y + e) / Cell));
            long z0 = D.Floor(((c.Z - e) / Cell));
            long z1 = D.Floor(((c.Z + e) / Cell));
            for (long ix = x0; ix <= x1; ix++)
            {
                for (long iy = y0; iy <= y1; iy++)
                {
                    for (long iz = z0; iz <= z1; iz++)
                    {
                        (_cells[_pack(ix, iy, iz)] ??= new DartList<long>()).Add(i);
                    }
                }
            }
        }
    }

    public static long _regionKey((long, long, long) r)
    {
        return (r.Item1 * 64 + r.Item2) * 64 + r.Item3;
    }

    public static long _cellKey(double x, double y, double z)
    {
        return _pack(D.Floor((x / Cell)), D.Floor((y / Cell)), D.Floor((z / Cell)));
    }

    public static long _pack(long i, long j, long k)
    {
        return ((D.Shl((i + 8192), 28)) | (D.Shl((j + 8192), 14))) | (k + 8192);
    }

    /// <summary>Cuántas operaciones y celdas hay en el índice (para medir).</summary>
    public long OpCount
    {
        get => _ops.Length;
    }

    public long CellCount
    {
        get => _cells.Length;
    }
}
