#nullable disable
namespace Worldloom.Features.Building.Domain;

/// <summary>Un número que nunca se repite: la marca de un cambio. Dos marcas iguales, nada cambió.</summary>
public static class ChangeStamp
{
    static long _last;
    public static long Next() => System.Threading.Interlocked.Increment(ref _last);
}

/// <summary>
/// Las piezas de un mundo con su lista por obra al día: quien pregunta por una
/// obra no recorre las de las demás, y <see cref="RevOf"/> dice si cambió.
/// </summary>
public class PieceMap : DartMap<long, PieceRecord>
{
    readonly DartMap<long, DartMap<long, PieceRecord>> _byBase = new();
    readonly DartMap<long, long> _rev = new();
    readonly DartMap<long, (long Rev, DartMap<PieceUse, DartList<PieceRecord>> By)> _uses = new();
    readonly DartMap<long, (long Rev, DartList<PieceRecord> List)> _usable = new();

    /// <summary>La marca del último cambio en cualquier obra.</summary>
    public long Revision { get; private set; }

    /// <summary>La marca del último cambio en las piezas de una obra (0: nunca tuvo).</summary>
    public long RevOf(long @base) => _rev[@base];

    /// <summary>Las piezas de una obra, en el orden en que se pusieron.</summary>
    public IEnumerable<PieceRecord> Of(long @base) => _byBase[@base]?.Values ?? [];

    public long CountOf(long @base) => _byBase[@base]?.Length ?? 0;

    /// <summary>Las que sirven para <paramref name="use"/>, de la más vieja a la más nueva. Se arma una vez por cambio.</summary>
    public DartList<PieceRecord> WithUse(long @base, PieceUse use)
    {
        var rev = RevOf(@base);
        if (!_uses.TryGet(@base, out var c) || c.Rev != rev)
        {
            var by = new DartMap<PieceUse, DartList<PieceRecord>>();
            foreach (var p in Of(@base)) (by[p.Def.Use] ??= new()).Add(p);
            foreach (var l in by.Values) l.Sort((a, b) => a.Id.CompareTo(b.Id));
            _uses[@base] = c = (rev, by);
        }
        return c.By[use] ?? new();
    }

    /// <summary>Las que sirven para algo (cofres, estaciones, camas…), en el orden en que se pusieron.</summary>
    public DartList<PieceRecord> Usable(long @base)
    {
        var rev = RevOf(@base);
        if (_usable.TryGet(@base, out var c) && c.Rev == rev) return c.List;
        var l = new DartList<PieceRecord>();
        foreach (var p in Of(@base))
            if (p.Def.Use != PieceUse.None) l.Add(p);
        _usable[@base] = (rev, l);
        return l;
    }

    void Touch(long @base) => Revision = _rev[@base] = ChangeStamp.Next();

    public override PieceRecord this[long key]
    {
        get => base[key];
        set
        {
            var old = base[key];
            if (ReferenceEquals(old, value)) return;
            if (old != null && old.Base != value.Base)
            {
                _byBase[old.Base]?.Remove(key);
                Touch(old.Base);
            }
            base[key] = value;
            (_byBase[value.Base] ??= new())[key] = value;
            Touch(value.Base);
        }
    }

    public override PieceRecord Remove(object key)
    {
        var old = base.Remove(key);
        if (old == null) return null;
        _byBase[old.Base]?.Remove(key);
        Touch(old.Base);
        return old;
    }

    public override void Clear()
    {
        foreach (var b in _byBase.Keys) Touch(b);
        base.Clear();
        _byBase.Clear();
        _uses.Clear();
        _usable.Clear();
    }
}

/// <summary>Las puertas abiertas; avisa cuál cambió.</summary>
public class DoorSet(System.Action<long> onChange) : DartSet<long>
{
    public readonly System.Action<long> OnChange = onChange;

    public override bool Add(long value)
    {
        var did = base.Add(value);
        if (did) OnChange(value);
        return did;
    }

    public override bool Remove(object value)
    {
        var did = base.Remove(value);
        if (did) OnChange((long)value);
        return did;
    }
}
