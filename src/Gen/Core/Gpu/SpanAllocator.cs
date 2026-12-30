// Traducido de core/gpu/span_allocator.dart.
#nullable disable
namespace Worldloom.Core.Gpu;


/// <summary>
/// Reparte tramos de una tira de [capacity] lugares (`rendimiento.md`
/// §10.17): el primero libre donde quepa; al devolverlo se junta con sus
/// vecinos libres.
/// </summary>
public partial class SpanAllocator
{
    public long _capacity;
    /// <summary>Tramos libres (desde, cuántos), en orden y sin tocarse.</summary>
    public readonly DartList<(long, long)> _free = new DartList<(long, long)>();

    public SpanAllocator(long capacity)
    {
        this._capacity = capacity;
        if (capacity > 0)
        {
            _free.Add((0L, capacity));
        }
    }

    public long Capacity
    {
        get => _capacity;
    }

    /// <summary>Dónde termina lo último ocupado.</summary>
    public long End
    {
        get
        {
            if (_free.IsEmpty)
            {
                return _capacity;
            }
            var (at, n) = (((long, long))(object)_free.Last);
            return ((at + n) == _capacity) ? at : _capacity;
        }
    }

    /// <summary>Desde dónde van [count] lugares, o null si no caben.</summary>
    public long? Take(long count)
    {
        for (long i = 0; i < _free.Length; i++)
        {
            var (at, n) = _free[i];
            if (n < count)
            {
                continue;
            }
            if (n == count)
            {
                _free.RemoveAt(i);
            }
            else
            {
                _free[i] = (at + count, n - count);
            }
            return at;
        }
        return null;
    }

    public void Give(long at, long count)
    {
        if (count == 0)
        {
            return;
        }
        long i = 0;
        while (i < _free.Length && _free[i].Item1 < at)
        {
            i++;
        }
        _free.Insert(i, (at, count));
        if (i + 1 < _free.Length && ((at + count) == _free[i + 1].Item1))
        {
            _free[i] = (at, count + _free[i + 1].Item2);
            _free.RemoveAt(i + 1);
        }
        if (i > 0 && ((_free[i - 1].Item1 + _free[i - 1].Item2) == at))
        {
            _free[i - 1] = (_free[i - 1].Item1, _free[i - 1].Item2 + _free[i].Item2);
            _free.RemoveAt(i);
        }
    }

    /// <summary>Agranda la tira; lo repartido no se mueve.</summary>
    public void Grow(long capacity)
    {
        long old = _capacity;
        if (capacity <= old)
        {
            return;
        }
        _capacity = capacity;
        Give(old, capacity - old);
    }
}
