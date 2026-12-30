// Traducido de features/interaction/domain/point_grid.dart.
#nullable disable
namespace Worldloom.Features.Interaction.Domain;


/// <summary>
/// Rejilla espacial de puntos (`recursos.md` §5.1): agrupa cosas por
/// celdas cúbicas de [cell] u para que el objetivo de la E mire solo las
/// celdas cerca del jugador y no todo lo cargado. Se arma al cambiar lo
/// cercano (no en cada cuadro) y reusa sus listas. Dart puro.
/// </summary>
public partial class PointGrid<T>
{
    public readonly double Cell;
    public readonly double _inv;
    public readonly DartMap<long, DartList<T>> _cells = new DartMap<long, DartList<T>>();
    public readonly DartList<DartList<T>> _pool = new DartList<DartList<T>>();
    public long _count = 0;

    public PointGrid(double cell)
    {
        this.Cell = cell;
        this._inv = 1L / cell;
    }

    /// <summary>Cuántas cosas tiene.</summary>
    public long Length
    {
        get => _count;
    }

    public void Clear()
    {
        foreach (var l in _cells.Values)
        {
            l.Clear();
            _pool.Add(l);
        }
        _cells.Clear();
        _count = 0L;
    }

    public void Add(T item, Vector3 at)
    {
        long k = _key(_q(at.X), _q(at.Y), _q(at.Z));
        (_cells[k] ??= _pool.IsNotEmpty ? _pool.RemoveLast() : new DartList<T>()).Add(item);
        _count++;
    }

    /// <summary>
    /// Llama a [visit] con cada cosa de las celdas que tocan la esfera de
    /// [radius] alrededor de [at]. Puede incluir algunas un poco más lejos:
    /// quien llama filtra por distancia exacta.
    /// </summary>
    public void Near(Vector3 at, double radius, System.Action<T> visit)
    {
        long x0 = _q(at.X - radius);
        long x1 = _q(at.X + radius);
        long y0 = _q(at.Y - radius);
        long y1 = _q(at.Y + radius);
        long z0 = _q(at.Z - radius);
        long z1 = _q(at.Z + radius);
        for (long x = x0; x <= x1; x++)
        {
            for (long y = y0; y <= y1; y++)
            {
                for (long z = z0; z <= z1; z++)
                {
                    var l = _cells[_key(x, y, z)];
                    if (l is null)
                    {
                        continue;
                    }
                    for (long i = 0; i < l.Length; i++)
                    {
                        visit(l[i]);
                    }
                }
            }
        }
    }

    public long _q(double v)
    {
        return D.Floor((v * _inv));
    }

    /// <summary>21 bits por eje: alcanza para ±10⁶ celdas.</summary>
    public static long _key(long x, long y, long z)
    {
        return ((D.Shl((x & 0x1fffff), 42)) | (D.Shl((y & 0x1fffff), 21))) | (z & 0x1fffff);
    }
}
