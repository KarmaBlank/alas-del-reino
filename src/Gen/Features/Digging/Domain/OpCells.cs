// Traducido de features/digging/domain/op_cells.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// Las operaciones de un trozo repartidas en celdas de [size] u
/// (`rendimiento.md` §10.8). Cada celda guarda solo las que la tocan, en
/// su orden; la mayoría guarda **cero**: ahí manda el suelo natural y no
/// hay nada que revisar. Preguntar por un punto lee su celda, no las de al
/// lado ni las operaciones del trozo entero.
///
/// El resultado es exacto: fuera de su alcance una operación no cambia ni
/// la densidad ni el material. Dart puro.
/// </summary>
public partial class OpCells
{
    /// <summary>Lado de una celda: algo más que el hueco de un golpe.</summary>
    public const double Size = 0.75;
    /// <summary>Con tan pocas no vale la pena repartir.</summary>
    public const long Few = 4;
    /// <summary>
    /// Lo más lejos de su radio donde una operación cuenta: la pared de un
    /// golpe ([DigOp.apply], una capa; [DigOps.materialWith], 0,1 u) y un
    /// respiro para el redondeo.
    /// </summary>
    public const double Slack = 0.16;
    public static readonly DartList<DigOp> _none = new DartList<DigOp>();
    /// <summary>Todas las del trozo, en orden.</summary>
    public readonly DartList<DigOp> All;
    public readonly DartMap<long, DartList<DigOp>> _cells = new DartMap<long, DartList<DigOp>>();

    public OpCells(DartList<DigOp> all)
    {
        this.All = all;
    }

    /// <summary>Cuántas celdas tienen su lista armada (para medir).</summary>
    public long Length
    {
        get => _cells.Length;
    }

    public static long _key(long i, long j, long k)
    {
        return ((D.Shl((i & 0xfffff), 40)) | (D.Shl((j & 0xfffff), 20))) | (k & 0xfffff);
    }

    /// <summary>Las que pueden cambiar algo en (x, y, z).</summary>
    public DartList<DigOp> At(double x, double y, double z)
    {
        if (All.Length <= Few)
        {
            return All;
        }
        long i = D.Floor((x / Size));
        long j = D.Floor((y / Size));
        long k = D.Floor((z / Size));
        return (_cells[_key(i, j, k)] ??= _fill(i, j, k));
    }

    public DartList<DigOp> _fill(long i, long j, long k)
    {
        double x0 = i * Size;
        double y0 = j * Size;
        double z0 = k * Size;
        DartList<DigOp> @out = default;
        foreach (var o in All)
        {
            double dx = _gap(o.X, x0);
            double dy = _gap(o.Y, y0);
            double dz = _gap(o.Z, z0);
            double r = o.Radius + Slack;
            if (dx * dx + dy * dy + dz * dz <= r * r)
            {
                (@out ??= new DartList<DigOp>()).Add(o);
            }
        }
        return @out ?? _none;
    }

    /// <summary>Distancia de [c] al tramo de la celda que empieza en [from].</summary>
    public static double _gap(double c, double from)
    {
        return (c < from) ? from - c : (c > from + Size) ? c - from - Size : 0.0;
    }
}
