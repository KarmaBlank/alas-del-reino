#nullable disable
using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
namespace Worldloom.Dart;

public interface IDartList : IEnumerable { long Length { get; } }
public interface IDartSet : IEnumerable { }
public interface IDartMap { DartMap<K, V> CastTo<K, V>(); IEnumerable<(object, object)> Pairs(); long Length { get; } }

/// <summary>La lista de Dart. Un arreglo (`double[]`) entra sin copiarse: comparten los datos.</summary>
public sealed class DartList<T> : IDartList, IList<T>, IReadOnlyList<T>
{
    static readonly T[] None = [];
    T[] _a; int _n; readonly bool _fixed, _ro;
    public DartList() { _a = None; }
    DartList(T[] a, int n, bool fixedLen, bool ro = false) { _a = a; _n = n; _fixed = fixedLen; _ro = ro; }

    public static implicit operator DartList<T>(T[] a) => a is null ? null : new(a, a.Length, true);
    public static DartList<T> Of(T[] a) => new(a, a.Length, false);
    public static DartList<T> Of(IEnumerable<T> e, bool growable = true) { var a = System.Linq.Enumerable.ToArray(e); return new(a, a.Length, !growable); }
    public static DartList<T> Of(DartList<T> e, bool growable = true) => new(e.AsSpan().ToArray(), e._n, !growable);
    public static DartList<T> Unmodifiable(T[] a) => new(a, a.Length, true, true);
    public static DartList<T> Unmodifiable(IEnumerable e) { var l = From(e); return new(l._a, l._n, true, true); }
    public static DartList<T> From(IEnumerable e, bool growable = true) { var l = new DartList<T>(); foreach (var x in e) l.Add(D.As<T>(x)); return growable ? l : new(l._a, l._n, true); }
    public static DartList<T> Filled(long n, T v, bool growable = false) { var a = new T[n]; System.Array.Fill(a, v); return new(a, (int)n, !growable); }
    public static DartList<T> Generate(long n, System.Func<long, T> f, bool growable = true) { var a = new T[n]; for (var i = 0; i < a.Length; i++) a[i] = f(i); return new(a, a.Length, !growable); }
    public static DartList<T> Empty(bool growable = false) => new(None, 0, !growable);

    public System.Span<T> AsSpan() => new(_a, 0, _n);
    public long Length { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => _n; set { Grow(); if (value > _a.Length) System.Array.Resize(ref _a, (int)value); if (value < _n) System.Array.Clear(_a, (int)value, _n - (int)value); _n = (int)value; } }
    public int Count => _n;
    public bool IsReadOnly => _ro;
    public bool IsEmpty => _n == 0;
    public bool IsNotEmpty => _n != 0;
    public T this[long i]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)] get { if ((ulong)i >= (ulong)_n) Range(i); return _a[i]; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] set { if ((ulong)i >= (ulong)_n || _ro) Range(i); _a[i] = value; }
    }
    T IList<T>.this[int i] { get => this[(long)i]; set => this[(long)i] = value; }
    T IReadOnlyList<T>.this[int i] => this[(long)i];
    void Range(long i) { if (_ro && (ulong)i < (ulong)_n) throw new DartUnsupportedError("lista fija"); throw new DartRangeError($"índice {i} de {_n}"); }
    void Grow() { if (_fixed) throw new DartUnsupportedError("lista de largo fijo"); }
    public T First { get => _n > 0 ? _a[0] : throw new DartStateError("No element"); set => this[0] = value; }
    public T Last { get => _n > 0 ? _a[_n - 1] : throw new DartStateError("No element"); set => this[_n - 1] = value; }
    public T Single => _n == 1 ? _a[0] : throw new DartStateError("No single element");
    public T FirstOrNull => _n > 0 ? _a[0] : default;
    public T LastOrNull => _n > 0 ? _a[_n - 1] : default;
    public T SingleOrNull => _n == 1 ? _a[0] : default;
    public T ElementAt(long i) => this[i];
    public T ElementAtOrNull(long i) => (ulong)i < (ulong)_n ? _a[i] : default;
    public IEnumerable<T> Reversed { get { for (var i = _n - 1; i >= 0; i--) yield return _a[i]; } }

    public void Add(T v) { if (_fixed) Grow(); if (_n == _a.Length) System.Array.Resize(ref _a, _n < 4 ? 8 : _n * 2); _a[_n++] = v; }
    public void AddAll(IEnumerable<T> e)
    {
        if (e is DartList<T> l) { Grow(); var k = l._n; if (_n + k > _a.Length) System.Array.Resize(ref _a, System.Math.Max(_n + k, _a.Length * 2)); System.Array.Copy(l._a, 0, _a, _n, k); _n += k; return; }
        if (ReferenceEquals(e, this)) e = System.Linq.Enumerable.ToArray(e);
        foreach (var x in e) Add(x);
    }
    public void AddAll(IEnumerable e) { foreach (var x in e) Add(D.As<T>(x)); }
    public void Clear() { Grow(); System.Array.Clear(_a, 0, _n); _n = 0; }
    public void Insert(long i, T v) { Grow(); if (_n == _a.Length) System.Array.Resize(ref _a, System.Math.Max(8, _n * 2)); System.Array.Copy(_a, i, _a, i + 1, _n - i); _a[i] = v; _n++; }
    public void InsertAll(long i, IEnumerable<T> e) { var x = System.Linq.Enumerable.ToArray(e); Grow(); if (_n + x.Length > _a.Length) System.Array.Resize(ref _a, _n + x.Length); System.Array.Copy(_a, i, _a, i + x.Length, _n - i); x.CopyTo(_a, i); _n += x.Length; }
    public T RemoveAt(long i) { Grow(); var v = this[i]; System.Array.Copy(_a, i + 1, _a, i, _n - i - 1); _a[--_n] = default; return v; }
    public T RemoveLast() { if (_n == 0) throw new DartRangeError("vacía"); return RemoveAt(_n - 1); }
    public bool Remove(object v) { for (var i = 0; i < _n; i++) if (D.Eq<object>(_a[i], v)) { RemoveAt(i); return true; } return false; }
    public void RemoveRange(long a, long b) { Grow(); System.Array.Copy(_a, b, _a, a, _n - b); System.Array.Clear(_a, (int)(_n - (b - a)), (int)(b - a)); _n -= (int)(b - a); }
    public void RemoveWhere(System.Func<T, bool> f) { Grow(); var k = 0; for (var i = 0; i < _n; i++) { var x = _a[i]; if (!f(x)) _a[k++] = x; } System.Array.Clear(_a, k, _n - k); _n = k; }
    public void RetainWhere(System.Func<T, bool> f) => RemoveWhere(x => !f(x));
    public DartList<T> Sublist(long a, long? b = null) { var e = (int)(b ?? _n); if (a < 0 || a > e || e > _n) throw new DartRangeError($"{a}..{e} de {_n}"); var r = new T[e - a]; System.Array.Copy(_a, a, r, 0, r.Length); return new(r, r.Length, false); }
    public IEnumerable<T> GetRange(long a, long b) { for (var i = a; i < b; i++) yield return this[i]; }
    public void SetRange(long a, long b, IEnumerable<T> e, long skip = 0)
    {
        if (e is DartList<T> l) { System.Array.Copy(l._a, skip, _a, a, b - a); return; }
        var i = a; foreach (var x in e) { if (skip-- > 0) continue; if (i >= b) return; this[i++] = x; }
    }
    public void SetAll(long a, IEnumerable<T> e) { foreach (var x in e) this[a++] = x; }
    public void ReplaceRange(long a, long b, IEnumerable<T> e) { RemoveRange(a, b); InsertAll(a, e); }
    public void FillRange(long a, long b, T v = default) => System.Array.Fill(_a, v, (int)a, (int)(b - a));
    public long IndexOf(object v, long from = 0) { for (var i = from; i < _n; i++) if (D.Eq<object>(_a[i], v)) return i; return -1; }
    public long LastIndexOf(object v) { for (var i = _n - 1; i >= 0; i--) if (D.Eq<object>(_a[i], v)) return i; return -1; }
    public long IndexWhere(System.Func<T, bool> f, long from = 0) { for (var i = from; i < _n; i++) if (f(_a[i])) return i; return -1; }
    public long LastIndexWhere(System.Func<T, bool> f) { for (var i = _n - 1; i >= 0; i--) if (f(_a[i])) return i; return -1; }
    public void Sort(System.Func<T, T, long> f = null) { if (_ro) throw new DartUnsupportedError("lista fija"); DartSort.Sort(_a, _n, f ?? ((a, b) => D.Compare(a, b))); }
    public void Shuffle(DartRandom r = null) { r ??= new DartRandom(); var n = (long)_n; while (n > 1) { var p = r.NextInt(n); n--; (_a[n], _a[p]) = (_a[p], _a[n]); } }
    public DartMap<long, T> AsMap() { var m = new DartMap<long, T>(); for (var i = 0; i < _n; i++) m[i] = _a[i]; return m; }
    public DartList<R> Cast<R>() { if ((object)this is DartList<R> l) return l; return DartList<R>.From(this); }
    public Enumerator GetEnumerator() => new(this);
    IEnumerator<T> IEnumerable<T>.GetEnumerator() => new Enumerator(this);
    IEnumerator IEnumerable.GetEnumerator() => new Enumerator(this);
    public override string ToString() => "[" + string.Join(", ", System.Linq.Enumerable.Select(this, D.S)) + "]";
    public T[] ToArray() => AsSpan().ToArray();

    bool ICollection<T>.Contains(T v) => IndexOf(v) >= 0;
    void ICollection<T>.CopyTo(T[] a, int i) => System.Array.Copy(_a, 0, a, i, _n);
    bool ICollection<T>.Remove(T v) => Remove(v);
    int IList<T>.IndexOf(T v) => (int)IndexOf(v);
    void IList<T>.Insert(int i, T v) => Insert(i, v);
    void IList<T>.RemoveAt(int i) => RemoveAt(i);

    public struct Enumerator(DartList<T> l) : IEnumerator<T>
    {
        int _i = -1; readonly int _n = l._n;
        public readonly T Current => l._a[_i];
        readonly object IEnumerator.Current => Current;
        public bool MoveNext() { if (l._n != _n) throw new DartConcurrentModificationError(); return ++_i < _n; }
        public void Reset() => _i = -1;
        public readonly void Dispose() { }
    }
}

/// <summary>El orden de Dart (no es estable, y con empates el mundo cambiaría): inserción hasta 32 y doble pivote.</summary>
static class DartSort
{
    public static void Sort<T>(T[] a, int n, System.Func<T, T, long> c) => Do(a, 0, n - 1, c);
    static void Do<T>(T[] a, int l, int r, System.Func<T, T, long> c) { if (r - l <= 32) Insertion(a, l, r, c); else Dual(a, l, r, c); }
    static void Insertion<T>(T[] a, int l, int r, System.Func<T, T, long> c)
    {
        for (var i = l + 1; i <= r; i++) { var e = a[i]; var j = i; while (j > l && c(a[j - 1], e) > 0) { a[j] = a[j - 1]; j--; } a[j] = e; }
    }
    static void Dual<T>(T[] a, int left, int right, System.Func<T, T, long> c)
    {
        var sixth = (right - left + 1) / 6; int i1 = left + sixth, i5 = right - sixth, i3 = (left + right) / 2, i2 = i3 - sixth, i4 = i3 + sixth;
        T e1 = a[i1], e2 = a[i2], e3 = a[i3], e4 = a[i4], e5 = a[i5];
        if (c(e1, e2) > 0) (e1, e2) = (e2, e1);
        if (c(e4, e5) > 0) (e4, e5) = (e5, e4);
        if (c(e1, e3) > 0) (e1, e3) = (e3, e1);
        if (c(e2, e3) > 0) (e2, e3) = (e3, e2);
        if (c(e1, e4) > 0) (e1, e4) = (e4, e1);
        if (c(e3, e4) > 0) (e3, e4) = (e4, e3);
        if (c(e2, e5) > 0) (e2, e5) = (e5, e2);
        if (c(e2, e3) > 0) (e2, e3) = (e3, e2);
        if (c(e4, e5) > 0) (e4, e5) = (e5, e4);
        T p1 = e2, p2 = e4;
        a[i1] = e1; a[i3] = e3; a[i5] = e5; a[i2] = a[left]; a[i4] = a[right];
        int less = left + 1, great = right - 1;
        var equal = c(p1, p2) == 0;
        if (equal)
        {
            var p = p1;
            for (var k = less; k <= great; k++)
            {
                var ak = a[k]; var comp = c(ak, p);
                if (comp == 0) continue;
                if (comp < 0) { if (k != less) { a[k] = a[less]; a[less] = ak; } less++; }
                else
                    while (true)
                    {
                        comp = c(a[great], p);
                        if (comp > 0) { great--; continue; }
                        if (comp < 0) { a[k] = a[less]; a[less++] = a[great]; a[great--] = ak; break; }
                        a[k] = a[great]; a[great--] = ak; break;
                    }
            }
        }
        else
            for (var k = less; k <= great; k++)
            {
                var ak = a[k];
                if (c(ak, p1) < 0) { if (k != less) { a[k] = a[less]; a[less] = ak; } less++; }
                else if (c(ak, p2) > 0)
                    while (true)
                    {
                        if (c(a[great], p2) > 0) { great--; if (great < k) break; continue; }
                        if (c(a[great], p1) < 0) { a[k] = a[less]; a[less++] = a[great]; a[great--] = ak; }
                        else { a[k] = a[great]; a[great--] = ak; }
                        break;
                    }
            }
        a[left] = a[less - 1]; a[less - 1] = p1; a[right] = a[great + 1]; a[great + 1] = p2;
        Do(a, left, less - 2, c); Do(a, great + 2, right, c);
        if (equal) return;
        if (less < i1 && great > i5)
        {
            while (c(a[less], p1) == 0) less++;
            while (c(a[great], p2) == 0) great--;
            for (var k = less; k <= great; k++)
            {
                var ak = a[k];
                if (c(ak, p1) == 0) { if (k != less) { a[k] = a[less]; a[less] = ak; } less++; }
                else if (c(ak, p2) == 0)
                    while (true)
                    {
                        if (c(a[great], p2) == 0) { great--; if (great < k) break; continue; }
                        if (c(a[great], p1) < 0) { a[k] = a[less]; a[less++] = a[great]; a[great--] = ak; }
                        else { a[k] = a[great]; a[great--] = ak; }
                        break;
                    }
            }
        }
        Do(a, less, great, c);
    }
}

/// <summary>La comparación de claves de Dart (`==`), también con valores sueltos.</summary>
sealed class DartKey<K> : IEqualityComparer<K>
{
    public static readonly DartKey<K> It = new();
    public bool Equals(K a, K b) => D.Eq(a, b);
    public int GetHashCode(K k) => k is null ? 0 : k.GetHashCode();
}

/// <summary>El mapa de Dart: recuerda el orden en que entró cada clave.</summary>
public class DartMap<K, V> : IDartMap, IEnumerable<KeyValuePair<K, V>>
{
    struct Entry { public K Key; public V Value; public bool Live; }
    readonly Dictionary<Box, int> _at; Entry[] _e = new Entry[8]; int _n, _live, _ver;
    readonly struct Box(K k) { public readonly K Key = k; }
    sealed class Cmp : IEqualityComparer<Box>
    {
        public static readonly Cmp It = new();
        public bool Equals(Box a, Box b) => typeof(K).IsValueType ? EqualityComparer<K>.Default.Equals(a.Key, b.Key) : D.Eq(a.Key, b.Key);
        public int GetHashCode(Box b) => b.Key is null ? 0 : b.Key.GetHashCode();
    }
    public DartMap() { _at = new(Cmp.It); }
    public static DartMap<K, V> Of(DartMap<K, V> o) { var m = new DartMap<K, V>(); m.AddAll(o); return m; }
    public static DartMap<K, V> From(IDartMap o) => o.CastTo<K, V>();
    public static DartMap<K, V> Unmodifiable(DartMap<K, V> o) => Of(o);
    public static DartMap<K, V> Identity() => new();
    public static DartMap<K, V> FromEntries(IEnumerable<DartMapEntry<K, V>> es) { var m = new DartMap<K, V>(); foreach (var e in es) m[e.Key] = e.Value; return m; }
    public static DartMap<K, V> FromIterable(IEnumerable it, System.Func<object, K> key = null, System.Func<object, V> value = null) { var m = new DartMap<K, V>(); foreach (var x in it) m[key == null ? D.As<K>(x) : key(x)] = value == null ? D.As<V>(x) : value(x); return m; }
    public static DartMap<K, V> FromIterables(IEnumerable<K> ks, IEnumerable<V> vs) { var m = new DartMap<K, V>(); using var v = vs.GetEnumerator(); foreach (var k in ks) { v.MoveNext(); m[k] = v.Current; } return m; }

    public long Length => _live;
    public bool IsEmpty => _live == 0;
    public bool IsNotEmpty => _live != 0;
    /// <summary>Lo que falta da null (0 en los números: pregunta con <see cref="Get"/>).</summary>
    public virtual V this[K k]
    {
        get => _at.TryGetValue(new(k), out var i) ? _e[i].Value : default;
        set
        {
            ref var i = ref CollectionsMarshal.GetValueRefOrAddDefault(_at, new(k), out var had);
            if (had) { _e[i].Value = value; return; }
            if (_n == _e.Length) { if (_live < _n / 2) { Compact(); i = ref CollectionsMarshal.GetValueRefOrAddDefault(_at, new(k), out _); } else System.Array.Resize(ref _e, _n * 2); }
            i = _n; _e[_n++] = new() { Key = k, Value = value, Live = true }; _live++; _ver++;
        }
    }
    void Compact() { var k = 0; for (var i = 0; i < _n; i++) if (_e[i].Live) { if (k != i) { _e[k] = _e[i]; _at[new(_e[k].Key)] = k; } k++; } System.Array.Clear(_e, k, _n - k); _n = k; }
    public bool TryGet(K k, out V v) { if (_at.TryGetValue(new(k), out var i)) { v = _e[i].Value; return true; } v = default; return false; }
    public bool ContainsKey(object k) => k is K x ? _at.ContainsKey(new(x)) : k is null && default(K) is null && _at.ContainsKey(new(default));
    public bool ContainsValue(object v) { for (var i = 0; i < _n; i++) if (_e[i].Live && D.Eq<object>(_e[i].Value, v)) return true; return false; }
    public virtual V Remove(object k) { K x; if (k is K y) x = y; else if (k is null && default(K) is null) x = default; else return default; if (!_at.Remove(new(x), out var i)) return default; var v = _e[i].Value; _e[i] = default; _live--; _ver++; if (_live == 0) _n = 0; return v; }
    public virtual void Clear() { _at.Clear(); System.Array.Clear(_e, 0, _n); _n = _live = 0; _ver++; }
    public void AddAll(DartMap<K, V> o) { foreach (var e in o) this[e.Key] = e.Value; }
    public void AddEntries(IEnumerable<DartMapEntry<K, V>> es) { foreach (var e in es) this[e.Key] = e.Value; }
    public V PutIfAbsent(K k, System.Func<V> f) { if (_at.TryGetValue(new(k), out var i)) return _e[i].Value; var v = f(); this[k] = v; return v; }
    public V Update(K k, System.Func<V, V> f, System.Func<V> ifAbsent = null) { if (_at.TryGetValue(new(k), out var i)) return _e[i].Value = f(_e[i].Value); if (ifAbsent == null) throw new DartArgumentError("clave"); return this[k] = ifAbsent(); }
    public void UpdateAll(System.Func<K, V, V> f) { for (var i = 0; i < _n; i++) if (_e[i].Live) _e[i].Value = f(_e[i].Key, _e[i].Value); }
    public void RemoveWhere(System.Func<K, V, bool> f) { DartList<K> d = null; for (var i = 0; i < _n; i++) if (_e[i].Live && f(_e[i].Key, _e[i].Value)) (d ??= new()).Add(_e[i].Key); if (d != null) foreach (var k in d) Remove(k); }
    public void ForEach(System.Action<K, V> f) { var ver = _ver; for (var i = 0; i < _n; i++) if (_e[i].Live) { f(_e[i].Key, _e[i].Value); if (ver != _ver) throw new DartConcurrentModificationError(); } }
    public IEnumerable<K> Keys => new KeyView(this);
    public IEnumerable<V> Values { get { var ver = _ver; for (var i = 0; i < _n; i++) if (_e[i].Live) { yield return _e[i].Value; if (ver != _ver) throw new DartConcurrentModificationError(); } } }
    public IEnumerable<DartMapEntry<K, V>> Entries { get { var ver = _ver; for (var i = 0; i < _n; i++) if (_e[i].Live) { yield return new(_e[i].Key, _e[i].Value); if (ver != _ver) throw new DartConcurrentModificationError(); } } }
    public DartMap<A, B> Map<A, B>(System.Func<K, V, DartMapEntry<A, B>> f) { var m = new DartMap<A, B>(); foreach (var e in this) { var x = f(e.Key, e.Value); m[x.Key] = x.Value; } return m; }
    public DartMap<A, B> Cast<A, B>() => CastTo<A, B>();
    public DartMap<A, B> CastTo<A, B>() { if ((object)this is DartMap<A, B> s) return s; var m = new DartMap<A, B>(); foreach (var e in this) m[D.As<A>(e.Key)] = D.As<B>(e.Value); return m; }
    public IEnumerable<(object, object)> Pairs() { foreach (var e in this) yield return (e.Key, e.Value); }
    /// <summary>Para `{ { clave, valor } }`.</summary>
    public void Add(K k, V v) => this[k] = v;
    public IEnumerator<KeyValuePair<K, V>> GetEnumerator() { for (var i = 0; i < _n; i++) if (_e[i].Live) yield return new(_e[i].Key, _e[i].Value); }
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public override string ToString() => "{" + string.Join(", ", System.Linq.Enumerable.Select(this, e => $"{D.S(e.Key)}: {D.S(e.Value)}")) + "}";

    sealed class KeyView(DartMap<K, V> m) : IEnumerable<K>, IContains
    {
        public bool Has(object k) => m.ContainsKey(k);
        public long N => m._live;
        public IEnumerator<K> GetEnumerator() { var ver = m._ver; for (var i = 0; i < m._n; i++) if (m._e[i].Live) { yield return m._e[i].Key; if (ver != m._ver) throw new DartConcurrentModificationError(); } }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
interface IContains { bool Has(object k); long N { get; } }

public static class DartMapExt
{
    public static T? Get<T>(this DartExpando<T> m, object k) where T : struct => m.TryGet(k, out var v) ? v : null;
    public static T PutIfAbsent<T>(this DartExpando<T> m, object k, System.Func<T> f) { if (m.TryGet(k, out var v)) return v; v = f(); m[k] = v; return v; }
    // Los `…OrNull` de Dart cuando el elemento es un número o un registro.
    extension<T>(IEnumerable<T> s) { public IEnumerator<T> Iterator => s.GetEnumerator(); }
    public static T? FirstOrNullV<T>(this IEnumerable<T> s) where T : struct { foreach (var x in s) return x; return null; }
    public static T? LastOrNullV<T>(this IEnumerable<T> s) where T : struct { T? r = null; foreach (var x in s) r = x; return r; }
    public static T? SingleOrNullV<T>(this IEnumerable<T> s) where T : struct { T? r = null; foreach (var x in s) { if (r != null) return null; r = x; } return r; }
    public static T? ElementAtOrNullV<T>(this IEnumerable<T> s, long i) where T : struct { if (i >= 0) foreach (var x in s) if (i-- == 0) return x; return null; }
    public static T? LookupV<T>(this DartSet<T> s, object v) where T : struct => s.Contains(v) ? (T)v : null;
    /// <summary>El valor, o null si la clave no está (con números, `m[k]` daría 0).</summary>
    public static V? Get<K, V>(this DartMap<K, V> m, K k) where V : struct => m.TryGet(k, out var v) ? v : null;
    public static V? RemoveOrNull<K, V>(this DartMap<K, V> m, object o) where V : struct { if (o is not K k || !m.TryGet(k, out var v)) return null; m.Remove(k); return v; }
    /// <summary>Lo mismo con una clave que puede ser null.</summary>
    public static V GetN<K, V>(this DartMap<K, V> m, K? k) where K : struct where V : class => k is { } x ? m[x] : null;
    public static V? GetNV<K, V>(this DartMap<K, V> m, K? k) where K : struct where V : struct => k is { } x ? m.Get(x) : null;
}

public sealed class DartMapEntry<K, V>(K key, V value) { public readonly K Key = key; public readonly V Value = value; public override string ToString() => $"MapEntry({D.S(Key)}: {D.S(Value)})"; }

/// <summary>El conjunto de Dart, en orden de llegada.</summary>
public class DartSet<T> : IDartSet, IEnumerable<T>, IContains
{
    readonly DartMap<T, bool> _m = new();
    public static DartSet<T> Of(IEnumerable<T> e) { var s = new DartSet<T>(); foreach (var x in e) s.Add(x); return s; }
    public static DartSet<T> From(IEnumerable e) { var s = new DartSet<T>(); foreach (var x in e) s.Add(D.As<T>(x)); return s; }
    public static DartSet<T> Unmodifiable(IEnumerable<T> e) => Of(e);
    public static DartSet<T> Identity() => new();
    public long Length => _m.Length;
    public bool IsEmpty => _m.IsEmpty;
    public bool IsNotEmpty => _m.IsNotEmpty;
    public virtual bool Add(T v) { if (_m.ContainsKey(v)) return false; _m[v] = true; return true; }
    public void AddAll(IEnumerable<T> e) { foreach (var x in e) Add(x); }
    public virtual bool Remove(object v) { var n = _m.Length; _m.Remove(v); return _m.Length != n; }
    public void RemoveAll(IEnumerable e) { foreach (var x in e) Remove(x); }
    public void RemoveWhere(System.Func<T, bool> f) { foreach (var x in System.Linq.Enumerable.ToArray(this)) if (f(x)) Remove(x); }
    public void RetainWhere(System.Func<T, bool> f) => RemoveWhere(x => !f(x));
    public void RetainAll(IEnumerable<T> e) { var s = Of(e); RetainWhere(x => s.Contains(x)); }
    public bool Contains(object v) => _m.ContainsKey(v);
    public bool ContainsAll(IEnumerable e) { foreach (var x in e) if (!Contains(x)) return false; return true; }
    public T Lookup(object v) { foreach (var x in this) if (D.Eq<object>(x, v)) return x; return default; }
    public void Clear() => _m.Clear();
    public DartSet<T> Union(DartSet<T> o) { var s = Of(this); s.AddAll(o); return s; }
    public DartSet<T> Intersection(DartSet<T> o) { var s = new DartSet<T>(); foreach (var x in this) if (o.Contains(x)) s.Add(x); return s; }
    public DartSet<T> Difference(DartSet<T> o) { var s = new DartSet<T>(); foreach (var x in this) if (!o.Contains(x)) s.Add(x); return s; }
    public DartSet<R> Cast<R>() => (object)this is DartSet<R> s ? s : DartSet<R>.From(this);
    bool IContains.Has(object k) => Contains(k);
    long IContains.N => Length;
    public IEnumerator<T> GetEnumerator() => _m.Keys.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public override string ToString() => "{" + string.Join(", ", System.Linq.Enumerable.Select(this, D.S)) + "}";
}
public class DartHashSet<T> : DartSet<T>;
public class DartHashMap<K, V> : DartMap<K, V>;

/// <summary>Lo que Dart da a cualquier `Iterable`. Perezoso, como allá.</summary>
public static class DartIterable
{
    public static IEnumerable<T> Empty<T>() => System.Linq.Enumerable.Empty<T>();
    public static IEnumerable<T> Generate<T>(long n, System.Func<long, T> f = null) { for (long i = 0; i < n; i++) yield return f == null ? (T)(object)i : f(i); }

    extension<T>(IEnumerable<T> s)
    {
        public long Length => s is IDartList l ? l.Length : s is IContains c ? c.N : System.Linq.Enumerable.LongCount(s);
        public bool IsEmpty => !System.Linq.Enumerable.Any(s);
        public bool IsNotEmpty => System.Linq.Enumerable.Any(s);
        public T First { get { foreach (var x in s) return x; throw new DartStateError("No element"); } }
        public T Last { get { var any = false; T r = default; foreach (var x in s) { r = x; any = true; } return any ? r : throw new DartStateError("No element"); } }
        public T Single { get { var n = 0; T r = default; foreach (var x in s) { r = x; n++; } return n == 1 ? r : throw new DartStateError("Not single"); } }
        public T FirstOrNull { get { foreach (var x in s) return x; return default; } }
        public T LastOrNull { get { T r = default; foreach (var x in s) r = x; return r; } }
        public T SingleOrNull { get { var n = 0; T r = default; foreach (var x in s) { r = x; n++; } return n == 1 ? r : default; } }
        public IEnumerable<(long, T)> Indexed { get { long i = 0; foreach (var x in s) yield return (i++, x); } }
        public IEnumerable<T> NonNulls { get { foreach (var x in s) if (x is not null) yield return x; } }
    }
    public static IEnumerable<R> Map<T, R>(this IEnumerable<T> s, System.Func<T, R> f) { foreach (var x in s) yield return f(x); }
    public static IEnumerable<T> Where<T>(this IEnumerable<T> s, System.Func<T, bool> f) { foreach (var x in s) if (f(x)) yield return x; }
    public static IEnumerable<R> Expand<T, R>(this IEnumerable<T> s, System.Func<T, IEnumerable<R>> f) { foreach (var x in s) foreach (var y in f(x)) yield return y; }
    public static IEnumerable<T> Take<T>(this IEnumerable<T> s, long n) { if (n <= 0) yield break; foreach (var x in s) { yield return x; if (--n <= 0) yield break; } }
    public static IEnumerable<T> Skip<T>(this IEnumerable<T> s, long n) { foreach (var x in s) if (n-- <= 0) yield return x; }
    public static IEnumerable<T> TakeWhile<T>(this IEnumerable<T> s, System.Func<T, bool> f) => System.Linq.Enumerable.TakeWhile(s, f);
    public static IEnumerable<T> SkipWhile<T>(this IEnumerable<T> s, System.Func<T, bool> f) => System.Linq.Enumerable.SkipWhile(s, f);
    public static IEnumerable<T> FollowedBy<T>(this IEnumerable<T> s, IEnumerable<T> o) { foreach (var x in s) yield return x; foreach (var x in o) yield return x; }
    public static IEnumerable<R> Cast<T, R>(this IEnumerable<T> s) => D.CastAll<R>(s);
    public static bool Any<T>(this IEnumerable<T> s, System.Func<T, bool> f) { foreach (var x in s) if (f(x)) return true; return false; }
    public static bool Every<T>(this IEnumerable<T> s, System.Func<T, bool> f) { foreach (var x in s) if (!f(x)) return false; return true; }
    public static bool Contains<T>(this IEnumerable<T> s, object v) { if (s is IContains c) return c.Has(v); foreach (var x in s) if (D.Eq<object>(x, v)) return true; return false; }
    public static R Fold<T, R>(this IEnumerable<T> s, R v, System.Func<R, T, R> f) { foreach (var x in s) v = f(v, x); return v; }
    public static T Reduce<T>(this IEnumerable<T> s, System.Func<T, T, T> f) { var any = false; T v = default; foreach (var x in s) { v = any ? f(v, x) : x; any = true; } return any ? v : throw new DartStateError("No element"); }
    public static T FirstWhere<T>(this IEnumerable<T> s, System.Func<T, bool> f, System.Func<T> orElse = null) { foreach (var x in s) if (f(x)) return x; return orElse != null ? orElse() : throw new DartStateError("No element"); }
    public static T LastWhere<T>(this IEnumerable<T> s, System.Func<T, bool> f, System.Func<T> orElse = null) { var any = false; T r = default; foreach (var x in s) if (f(x)) { r = x; any = true; } return any ? r : orElse != null ? orElse() : throw new DartStateError("No element"); }
    public static T SingleWhere<T>(this IEnumerable<T> s, System.Func<T, bool> f, System.Func<T> orElse = null) { var n = 0; T r = default; foreach (var x in s) if (f(x)) { r = x; n++; } return n == 1 ? r : n == 0 && orElse != null ? orElse() : throw new DartStateError("Not single"); }
    public static void ForEach<T>(this IEnumerable<T> s, System.Action<T> f) { foreach (var x in s) f(x); }
    public static T ElementAt<T>(this IEnumerable<T> s, long i) => System.Linq.Enumerable.ElementAt(s, (int)i);
    public static T ElementAtOrNull<T>(this IEnumerable<T> s, long i) => System.Linq.Enumerable.ElementAtOrDefault(s, (int)i);
    public static string Join<T>(this IEnumerable<T> s, string sep = "") => string.Join(sep, System.Linq.Enumerable.Select(s, D.S));
    public static DartList<T> ToList<T>(this IEnumerable<T> s, bool growable = true) => DartList<T>.Of(s, growable);
    public static DartSet<T> ToSet<T>(this IEnumerable<T> s) => DartSet<T>.Of(s);
    public static DartMap<string, T> AsNameMap<T>(this IEnumerable<T> s) where T : DartEnum { var m = new DartMap<string, T>(); foreach (var x in s) m[x.EnumName] = x; return m; }
    public static T ByName<T>(this IEnumerable<T> s, string n) where T : DartEnum { foreach (var x in s) if (x.EnumName == n) return x; throw new DartArgumentError($"No enum value with that name: {n}"); }
}

/// <summary>Los arreglos de números de Dart son arreglos de C#.</summary>
public static class DartTyped
{
    public static byte[] Bytes(System.Array a) { if (a is byte[] x) return x; var b = new byte[System.Buffer.ByteLength(a)]; System.Buffer.BlockCopy(a, 0, b, 0, b.Length); return b; }
    static T[] View<T>(System.Array a, long s, long? e) { if (a is T[] t) return s == 0 && (e ?? t.Length) == t.Length ? t : t[(int)s..(int)(e ?? t.Length)]; var b = Bytes(a); var n = Unsafe.SizeOf<T>(); var r = new T[((e ?? b.Length / n) - s)]; System.Buffer.BlockCopy(b, (int)s * n, r, 0, r.Length * n); return r; }
    /// <summary>OJO: copia (una vista de Dart escribiría en la original).</summary>
    public static double[] Float64ListSublistView(System.Array a, long s = 0, long? e = null) => View<double>(a, s, e);
    public static double[] Float64ListView(DartBuffer b, long o = 0, long? n = null) => View<double>(b.Bytes, o / Unsafe.SizeOf<double>(), n is { } k ? o / Unsafe.SizeOf<double>() + k : null);
    /// <summary>OJO: copia (una vista de Dart escribiría en la original).</summary>
    public static float[] Float32ListSublistView(System.Array a, long s = 0, long? e = null) => View<float>(a, s, e);
    public static float[] Float32ListView(DartBuffer b, long o = 0, long? n = null) => View<float>(b.Bytes, o / Unsafe.SizeOf<float>(), n is { } k ? o / Unsafe.SizeOf<float>() + k : null);
    /// <summary>OJO: copia (una vista de Dart escribiría en la original).</summary>
    public static int[] Int32ListSublistView(System.Array a, long s = 0, long? e = null) => View<int>(a, s, e);
    public static int[] Int32ListView(DartBuffer b, long o = 0, long? n = null) => View<int>(b.Bytes, o / Unsafe.SizeOf<int>(), n is { } k ? o / Unsafe.SizeOf<int>() + k : null);
    /// <summary>OJO: copia (una vista de Dart escribiría en la original).</summary>
    public static uint[] Uint32ListSublistView(System.Array a, long s = 0, long? e = null) => View<uint>(a, s, e);
    public static uint[] Uint32ListView(DartBuffer b, long o = 0, long? n = null) => View<uint>(b.Bytes, o / Unsafe.SizeOf<uint>(), n is { } k ? o / Unsafe.SizeOf<uint>() + k : null);
    /// <summary>OJO: copia (una vista de Dart escribiría en la original).</summary>
    public static long[] Int64ListSublistView(System.Array a, long s = 0, long? e = null) => View<long>(a, s, e);
    public static long[] Int64ListView(DartBuffer b, long o = 0, long? n = null) => View<long>(b.Bytes, o / Unsafe.SizeOf<long>(), n is { } k ? o / Unsafe.SizeOf<long>() + k : null);
    /// <summary>OJO: copia (una vista de Dart escribiría en la original).</summary>
    public static byte[] Uint8ListSublistView(System.Array a, long s = 0, long? e = null) => View<byte>(a, s, e);
    public static byte[] Uint8ListView(DartBuffer b, long o = 0, long? n = null) => View<byte>(b.Bytes, o / Unsafe.SizeOf<byte>(), n is { } k ? o / Unsafe.SizeOf<byte>() + k : null);
    /// <summary>OJO: copia (una vista de Dart escribiría en la original).</summary>
    public static ushort[] Uint16ListSublistView(System.Array a, long s = 0, long? e = null) => View<ushort>(a, s, e);
    public static ushort[] Uint16ListView(DartBuffer b, long o = 0, long? n = null) => View<ushort>(b.Bytes, o / Unsafe.SizeOf<ushort>(), n is { } k ? o / Unsafe.SizeOf<ushort>() + k : null);
    /// <summary>OJO: copia (una vista de Dart escribiría en la original).</summary>
    public static short[] Int16ListSublistView(System.Array a, long s = 0, long? e = null) => View<short>(a, s, e);
    public static short[] Int16ListView(DartBuffer b, long o = 0, long? n = null) => View<short>(b.Bytes, o / Unsafe.SizeOf<short>(), n is { } k ? o / Unsafe.SizeOf<short>() + k : null);

    public static double[] Float64ListFromList(IEnumerable<double> e) => System.Linq.Enumerable.ToArray(e);
    public static float[] Float32ListFromList(IEnumerable<double> e) => [.. System.Linq.Enumerable.Select(e, x => (float)x)];
    public static float[] Float32ListFromList(float[] e) => (float[])e.Clone();
    public static double[] Float64ListFromList(float[] e) => System.Array.ConvertAll(e, x => (double)x);
    public static int[] Int32ListFromList(IEnumerable<long> e) => [.. System.Linq.Enumerable.Select(e, x => unchecked((int)x))];
    public static int[] Int32ListFromList(int[] e) => (int[])e.Clone();
    public static uint[] Uint32ListFromList(IEnumerable<long> e) => [.. System.Linq.Enumerable.Select(e, x => unchecked((uint)x))];
    public static uint[] Uint32ListFromList(uint[] e) => (uint[])e.Clone();
    public static long[] Int64ListFromList(IEnumerable<long> e) => System.Linq.Enumerable.ToArray(e);
    public static byte[] Uint8ListFromList(IEnumerable<long> e) => [.. System.Linq.Enumerable.Select(e, x => unchecked((byte)x))];
    public static byte[] Uint8ListFromList(byte[] e) => (byte[])e.Clone();
    public static ushort[] Uint16ListFromList(IEnumerable<long> e) => [.. System.Linq.Enumerable.Select(e, x => unchecked((ushort)x))];

    extension<T>(T[] s)
    {
        public bool IsEmpty => s.Length == 0;
        public bool IsNotEmpty => s.Length != 0;
        public T First => s[0];
        public T Last => s[^1];
        public long OffsetInBytes => 0;
        public long LengthInBytes => s.Length * (long)Unsafe.SizeOf<T>();
        /// <summary>Los bytes: los mismos si ya es `byte[]`, una copia si no.</summary>
        public DartBuffer Buffer => new(Bytes(s));
    }
    public static T[] Sublist<T>(this T[] s, long a, long? b = null) => s[(int)a..(int)(b ?? s.Length)];
    public static void SetAll<T>(this T[] s, long i, T[] e) => System.Array.Copy(e, 0, s, i, e.Length);
    public static void SetAll(this float[] s, long i, IEnumerable<double> e) { foreach (var x in e) s[i++] = (float)x; }
    public static void SetAll(this double[] s, long i, IEnumerable<double> e) { foreach (var x in e) s[i++] = x; }
    public static void SetAll(this byte[] s, long i, IEnumerable<long> e) { foreach (var x in e) s[i++] = (byte)x; }
    public static void SetAll(this int[] s, long i, IEnumerable<long> e) { foreach (var x in e) s[i++] = (int)x; }
    public static void SetAll(this uint[] s, long i, IEnumerable<long> e) { foreach (var x in e) s[i++] = (uint)x; }
    public static void SetRange<T>(this T[] s, long a, long b, T[] e, long skip = 0) => System.Array.Copy(e, skip, s, a, b - a);
    public static void SetRange(this double[] s, long a, long b, IEnumerable<double> e, long skip = 0) => ((DartList<double>)s).SetRange(a, b, e, skip);
    public static void SetRange(this float[] s, long a, long b, IEnumerable<double> e, long skip = 0) { foreach (var x in e) { if (skip-- > 0) continue; if (a >= b) return; s[a++] = (float)x; } }
    public static void SetRange(this byte[] s, long a, long b, IEnumerable<long> e, long skip = 0) { foreach (var x in e) { if (skip-- > 0) continue; if (a >= b) return; s[a++] = (byte)x; } }
    public static void FillRange(this double[] s, long a, long b, double v = 0) => System.Array.Fill(s, v, (int)a, (int)(b - a));
    public static void FillRange(this float[] s, long a, long b, double v = 0) => System.Array.Fill(s, (float)v, (int)a, (int)(b - a));
    public static void FillRange(this int[] s, long a, long b, long v = 0) => System.Array.Fill(s, (int)v, (int)a, (int)(b - a));
    public static void FillRange(this uint[] s, long a, long b, long v = 0) => System.Array.Fill(s, (uint)v, (int)a, (int)(b - a));
    public static void FillRange(this byte[] s, long a, long b, long v = 0) => System.Array.Fill(s, (byte)v, (int)a, (int)(b - a));
    public static void FillRange(this short[] s, long a, long b, long v = 0) => System.Array.Fill(s, (short)v, (int)a, (int)(b - a));
    public static void FillRange(this ushort[] s, long a, long b, long v = 0) => System.Array.Fill(s, (ushort)v, (int)a, (int)(b - a));
    public static void FillRange(this long[] s, long a, long b, long v = 0) => System.Array.Fill(s, v, (int)a, (int)(b - a));
    public static void Sort<T>(this T[] s, System.Func<T, T, long> f = null) => ((DartList<T>)s).Sort(f);
    public static long IndexOf<T>(this T[] s, object v) => ((DartList<T>)s).IndexOf(v);
}

/// <summary>Cola por los dos lados.</summary>
public class DartQueue<T> : IEnumerable<T>, IContains
{
    T[] _a = new T[16]; int _h, _n;
    public static DartQueue<T> Of(IEnumerable<T> e) { var q = new DartQueue<T>(); q.AddAll(e); return q; }
    public long Length => _n; public bool IsEmpty => _n == 0; public bool IsNotEmpty => _n != 0;
    public T First => _n > 0 ? _a[_h] : throw new DartStateError("No element"); public T Last => _n > 0 ? _a[(_h + _n - 1) & (_a.Length - 1)] : throw new DartStateError("No element");
    void Room() { if (_n < _a.Length) return; var b = new T[_n * 2]; for (var i = 0; i < _n; i++) b[i] = _a[(_h + i) & (_a.Length - 1)]; _a = b; _h = 0; }
    public void Add(T v) { Room(); _a[(_h + _n++) & (_a.Length - 1)] = v; } public void AddLast(T v) => Add(v); public void AddAll(IEnumerable<T> e) { foreach (var x in e) Add(x); }
    public void AddFirst(T v) { Room(); _h = (_h - 1) & (_a.Length - 1); _a[_h] = v; _n++; }
    public T RemoveFirst() { var v = First; _a[_h] = default; _h = (_h + 1) & (_a.Length - 1); _n--; return v; }
    public T RemoveLast() { var v = Last; _n--; _a[(_h + _n) & (_a.Length - 1)] = default; return v; }
    public void RemoveWhere(System.Func<T, bool> f) { var keep = new List<T>(); foreach (var x in this) if (!f(x)) keep.Add(x); Clear(); AddAll(keep); }
    public void Clear() { System.Array.Clear(_a); _h = _n = 0; }
    bool IContains.Has(object k) { foreach (var x in this) if (D.Eq<object>(x, k)) return true; return false; } long IContains.N => _n;
    public IEnumerator<T> GetEnumerator() { for (var i = 0; i < _n; i++) yield return _a[(_h + i) & (_a.Length - 1)]; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
public class DartListQueue<T>(long? n = null) : DartQueue<T>;

/// <summary>Mapa siempre ordenado por su comparación.</summary>
public class DartSplayTreeMap<K, V>(System.Func<K, K, long> compare = null) : IEnumerable<KeyValuePair<K, V>>
{
    readonly SortedDictionary<K, V> _m = new(Comparer<K>.Create((a, b) => System.Math.Sign(compare == null ? D.Compare(a, b) : compare(a, b))));
    public long Length => _m.Count; public bool IsEmpty => _m.Count == 0; public bool IsNotEmpty => _m.Count != 0;
    public V this[K k] { get => _m.TryGetValue(k, out var v) ? v : default; set => _m[k] = value; }
    public bool TryGet(K k, out V v) => _m.TryGetValue(k, out v);
    public bool ContainsKey(K k) => _m.ContainsKey(k);
    public K FirstKey() { foreach (var e in _m) return e.Key; return default; }
    public V Remove(K k) => _m.Remove(k, out var v) ? v : default;
    public void Clear() => _m.Clear();
    public IEnumerable<K> Keys => _m.Keys; public IEnumerable<V> Values => _m.Values;
    public IEnumerator<KeyValuePair<K, V>> GetEnumerator() => _m.GetEnumerator(); IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
public static class DartSplayExt { public static V? RemoveOrNull<K, V>(this DartSplayTreeMap<K, V> m, K k) where V : struct { if (!m.TryGet(k, out var v)) return null; m.Remove(k); return v; } public static V? Get<K, V>(this DartSplayTreeMap<K, V> m, K k) where V : struct => m.TryGet(k, out var v) ? v : null; public static K? FirstKeyV<K, V>(this DartSplayTreeMap<K, V> m) where K : struct { foreach (var e in m) return e.Key; return null; } }
