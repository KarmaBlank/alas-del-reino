// Traducido de core/gpu/buffer_pool.dart.
#nullable disable
namespace Worldloom.Core.Gpu;


/// <summary>
/// Un pool de buffers reutilizables (`rendimiento.md` §7.2).
///
/// En Windows, flutter_scene no puede soltar un `DeviceBuffer`: la memoria
/// nativa queda hasta que el GC de Dart finaliza su objeto, y el GC no la
/// ve. Rehacer mallas (el picado, el terreno) pedía buffers nuevos sin
/// parar y la memoria privada llegaba a 5,2 GB. Con el pool, una malla
/// rehecha usa un buffer que otra soltó.
///
/// - Las capacidades van en clases desde [minBytes] ([capacityFor]): un
///   buffer sirve para cualquier malla de su clase.
/// - Lo soltado espera [holdFrames] cuadros antes de volver a darse: la
///   GPU puede estar leyéndolo todavía (el motor tiene hasta 4 cuadros en
///   vuelo).
/// - Lo libre no pasa de [maxFreeBytes]; lo que sobra se deja al GC.
///
/// Dart puro y genérico en [T] (el buffer), para probarse sin GPU.
/// </summary>
public partial class BufferPool<T>
{
    public readonly System.Func<long, T> _create;
    public readonly long MinBytes;
    public readonly long HoldFrames;
    public readonly long MaxFreeBytes;
    public readonly DartMap<long, DartList<T>> _free = new DartMap<long, DartList<T>>();
    public readonly DartList<(T, long, long)> _held = new DartList<(T, long, long)>();
    public long _frame = 0;
    /// <summary>
    /// Bytes en uso, libres y esperando; buffers creados, reusados y dejados
    /// al GC (para medir).
    /// </summary>
    public long LiveBytes = 0;
    /// <summary>
    /// Bytes en uso, libres y esperando; buffers creados, reusados y dejados
    /// al GC (para medir).
    /// </summary>
    public long FreeBytes = 0;
    /// <summary>
    /// Bytes en uso, libres y esperando; buffers creados, reusados y dejados
    /// al GC (para medir).
    /// </summary>
    public long HeldBytes = 0;
    public long Created = 0;
    public long Reused = 0;
    public long Dropped = 0;

    public BufferPool(System.Func<long, T> _create, long minBytes = 65536, long holdFrames = 4, long maxFreeBytes = 201326592)
    {
        this._create = _create;
        this.MinBytes = minBytes;
        this.HoldFrames = holdFrames;
        this.MaxFreeBytes = maxFreeBytes;
    }

    /// <summary>
    /// La capacidad que se usa para [bytes]: la potencia de 2 que alcanza,
    /// en pasos de un octavo de la anterior (se desperdicia ≤ 12,5 %; con
    /// potencias de 2 justas, un parche de 6 MB ocupaba 8).
    /// </summary>
    public long CapacityFor(long bytes)
    {
        if (bytes <= MinBytes)
        {
            return MinBytes;
        }
        long c = MinBytes;
        while (c < bytes)
        {
            c = D.Shl(c, 1L);
        }
        long step = D.Shr(c, 4);
        return (D.DivInt((bytes + step - 1), step)) * step;
    }

    /// <summary>Un buffer de al menos [bytes] y su capacidad.</summary>
    public (T, long) Acquire(long bytes)
    {
        long cap = CapacityFor(bytes);
        LiveBytes += cap;
        var list = _free[cap];
        if ((list is not null) && list.IsNotEmpty)
        {
            FreeBytes -= cap;
            Reused++;
            return (list.RemoveLast(), cap);
        }
        Created++;
        return (_create(cap), cap);
    }

    /// <summary>
    /// Devuelve [buffer] (de capacidad [cap]); se puede volver a dar en
    /// [holdFrames] cuadros.
    /// </summary>
    public void Release(T buffer, long cap)
    {
        LiveBytes -= cap;
        HeldBytes += cap;
        _held.Add((buffer, cap, _frame));
    }

    /// <summary>Fin del cuadro: lo que ya esperó pasa a libre.</summary>
    public void EndFrame()
    {
        _frame++;
        if (_held.IsEmpty)
        {
            return;
        }
        long k = 0;
        while (k < _held.Length && _frame - _held[k].Item3 >= HoldFrames)
        {
            var (b, cap, _) = _held[k];
            HeldBytes -= cap;
            if (FreeBytes + cap > MaxFreeBytes)
            {
                Dropped++;
            }
            else
            {
                (_free[cap] ??= new DartList<T>()).Add(b);
                FreeBytes += cap;
            }
            k++;
        }
        if (k > 0)
        {
            _held.RemoveRange(0L, k);
        }
    }
}
