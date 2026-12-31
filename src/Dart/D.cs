#nullable disable
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
namespace Worldloom.Dart;

/// <summary>Las cuentas de Dart que en C# dan otro resultado o no existen.</summary>
public static class D
{
    const MethodImplOptions In = MethodImplOptions.AggressiveInlining;

    public static object Todo(string what) => throw new System.NotImplementedException(what);

    [MethodImpl(In)] public static long DivInt(long a, long b) => b == -1 ? unchecked(-a) : a / b;
    /// <summary>El resto de Dart nunca es negativo.</summary>
    [MethodImpl(In)] public static long Mod(long a, long b) { if (b == -1) return 0; var r = a % b; return r < 0 ? r + (b < 0 ? -b : b) : r; }
    [MethodImpl(In)] public static double Mod(double a, double b) { var r = a % b; return r < 0 ? r + System.Math.Abs(b) : r == 0 ? 0 : r; }
    [MethodImpl(In)] public static long Shl(long a, long n) => n >= 64 ? 0 : a << (int)n;
    [MethodImpl(In)] public static long Shr(long a, long n) => a >> (int)(n >= 64 ? 63 : n);
    [MethodImpl(In)] public static long Ushr(long a, long n) => n >= 64 ? 0 : (long)((ulong)a >> (int)n);

    /// <summary>Hacia cero; fuera de rango, el tope (como Dart).</summary>
    [MethodImpl(In)]
    public static long ToInt(double v)
    {
        if (v > -9.2e18 && v < 9.2e18) return (long)v;
        return ToIntSlow(v);
    }
    static long ToIntSlow(double v)
    {
        if (double.IsNaN(v) || double.IsInfinity(v)) throw new DartUnsupportedError("Infinity or NaN toInt");
        return v >= 9.223372036854775807e18 ? long.MaxValue : v <= -9.223372036854775808e18 ? long.MinValue : (long)v;
    }
    // De un valor genérico al número que es (los arreglos guardan int o float).
    [MethodImpl(In)] public static long L(long v) => v;
    [MethodImpl(In)] public static long L(long? v) => v.Value;
    public static long L(object v) => v is long l ? l : System.Convert.ToInt64(v);
    [MethodImpl(In)] public static double R(double v) => v;
    [MethodImpl(In)] public static double R(double? v) => v.Value;
    public static double R(object v) => v is double d ? d : System.Convert.ToDouble(v);
    [MethodImpl(In)] public static long Floor(double v) => ToInt(System.Math.Floor(v));
    [MethodImpl(In)] public static long Ceil(double v) => ToInt(System.Math.Ceiling(v));
    [MethodImpl(In)] public static double RoundToDouble(double v) => System.Math.Round(v, System.MidpointRounding.AwayFromZero);
    [MethodImpl(In)] public static long Round(double v) => ToInt(RoundToDouble(v));

    [MethodImpl(In)] public static long Clamp(long v, long a, long b) => v < a ? a : v > b ? b : v;
    [MethodImpl(In)] public static double Clamp(double v, double a, double b) => v < a ? a : v <= b ? v : b; // lo que no es número da el tope, como en Dart
    [MethodImpl(In)] public static double Sign(double v) => v > 0 ? 1 : v < 0 ? -1 : v;
    [MethodImpl(In)] public static long Sign(long v) => System.Math.Sign(v);
    public static bool IsNegative(double v) => double.IsNegative(v);
    public static bool IsNegative(long v) => v < 0;
    [MethodImpl(In)] public static bool IsEven(long v) => (v & 1) == 0;
    [MethodImpl(In)] public static bool IsOdd(long v) => (v & 1) != 0;
    public static long BitLength(long v) => 64 - BitOperations.LeadingZeroCount((ulong)(v < 0 ? ~v : v));
    public static double Remainder(double a, double b) => a % b;
    public static long Remainder(long a, long b) => a % b;
    public static long ToUnsigned(long v, long bits) => bits >= 64 ? v : v & ((1L << (int)bits) - 1);
    public static long ToSigned(long v, long bits) => bits >= 64 ? v : v << (int)(64 - bits) >> (int)(64 - bits);
    public static long Gcd(long a, long b) { a = System.Math.Abs(a); b = System.Math.Abs(b); while (b != 0) (a, b) = (b, a % b); return a; }
    public static long Compare(long a, long b) => a.CompareTo(b);
    public static long Compare(double a, double b) => a == b ? (a == 0 ? (double.IsNegative(a) ? (double.IsNegative(b) ? 0 : -1) : double.IsNegative(b) ? 1 : 0) : 0) : double.IsNaN(a) ? (double.IsNaN(b) ? 0 : 1) : double.IsNaN(b) ? -1 : a < b ? -1 : 1;
    public static long Compare(object a, object b) => (a, b) switch
    {
        (string x, string y) => string.CompareOrdinal(x, y),
        (long x, long y) => x.CompareTo(y),
        (long or double, long or double) => Compare(Num(a), Num(b)),
        (System.IComparable x, _) => x.CompareTo(b),
        _ => throw new DartArgumentError("compareTo"),
    };
    /// <summary>`math.pow`: con dos enteros da un entero.</summary>
    public static double Pow(double a, double b) => System.Math.Pow(a, b);
    public static double Pow(long a, long b)
    {
        if (b < 0) return System.Math.Pow(a, b);
        long r = 1; while (b > 0) { if ((b & 1) != 0) r *= a; a *= a; b >>= 1; }
        return r;
    }

    // ── Comparar y convertir ──
    [MethodImpl(In)]
    public static bool Eq<T>(T a, T b)
    {
        if (typeof(T).IsValueType) return EqualityComparer<T>.Default.Equals(a, b);
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a is long x && b is double y) return x == y;
        if (a is double p && b is long q) return p == q;
        return a.Equals(b);
    }
    public static bool Identical(object a, object b) => ReferenceEquals(a, b) || a is long or double or bool or string && Eq(a, b);
    [MethodImpl(In)] public static bool Identical<T>(T a, T b) where T : class => ReferenceEquals(a, b);
    /// <summary>El hash de Dart (64 bits) como el de C# (32).</summary>
    public static int Hc(long h) => unchecked((int)h ^ (int)(h >> 32));
    public static long Hash<T>(T v) => v switch
    {
        null => 2011,
        long l => IntHash(l),
        double d => DoubleHash(d),
        bool b => b ? 1231 : 1237,
        string s => StringHash(s),
        ITuple t => TupleHash(t),
        _ => v.GetHashCode(),
    };
    // Los mismos números que Dart: el mundo se decide con ellos (el id de cada
    // galería de cueva, el apellido de un aldeano), así que no pueden cambiar.
    public static long IntHash(long x)
    {
        var hi = System.Math.BigMul((ulong)x, 0x2d51UL, out var lo);
        lo ^= hi; lo ^= lo >> 32;
        return (long)(lo & 0x3fffffff);
    }
    public static long DoubleHash(double d)
    {
        if (d >= long.MinValue && d < 9.2233720368547758e18 && d == (long)d) return IntHash((long)d);
        var b = System.BitConverter.DoubleToUInt64Bits(d);
        return (long)((b ^ (b >> 32)) & 0x3fffffffffffffff);
    }
    /// <summary>El de un registro sin nombres (con nombres, Dart depende del programa).</summary>
    static long TupleHash(ITuple t)
    {
        long h = t.Length;
        for (var i = 0; i < t.Length; i++)
        {
            h = 0x1fffffff & (h + Hash(t[i]));
            h = 0x1fffffff & (h + ((0x0007ffff & h) << 10));
            h ^= h >> 6;
        }
        h = 0x1fffffff & (h + ((0x03ffffff & h) << 3));
        h ^= h >> 11;
        return 0x1fffffff & (h + ((0x00003fff & h) << 15));
    }
    /// <summary>Igual en todas las PC (el de C# cambia en cada arranque).</summary>
    public static long StringHash(string s)
    {
        uint h = 0;
        foreach (var c in s) { h += c; h += h << 10; h ^= h >> 6; }
        h += h << 3; h ^= h >> 11; h += h << 15;
        h &= (1u << 30) - 1;
        return h == 0 ? 1 : h;
    }
    public static T As<T>(object o)
    {
        if (o is T t) return t;
        var ty = typeof(T);
        if (o is null) return default;
        ty = System.Nullable.GetUnderlyingType(ty) ?? ty;
        if (ty == typeof(double)) return (T)(object)Num(o);
        if (ty == typeof(long)) return (T)(object)Int(o);
        // En Dart una lista de lo que sea también es `List<dynamic>`.
        if (ty == typeof(DartList<object>) && o is IDartList) return (T)(object)ListIf(o);
        if (ty == typeof(DartMap<string, object>) && o is IDartMap) return (T)(object)MapIf<string, object>(o);
        if (ty == typeof(DartMap<object, object>) && o is IDartMap) return (T)(object)MapIf<object, object>(o);
        return (T)o;
    }
    public static double Num(object o) => o switch { double d => d, long l => l, int i => i, float f => f, _ => throw new DartTypeError($"{o?.GetType()} no es número") };
    /// <summary>
    /// El `(o as num).toInt()` de Dart. Un entero pasa tal cual: por un
    /// `double` se perdían los últimos bits de los ids de 62 bits, y al
    /// recoger una piedra se marcaba otra (`recursos.md` §2).
    /// </summary>
    public static long Whole(object o) => o switch { long l => l, int i => i, _ => ToInt(Num(o)) };
    public static long? WholeOrNull(object o) => o is null ? null : Whole(o);
    public static double? NumOrNull(object o) => o is null ? null : Num(o);
    public static double Num(double o) => o;
    public static long Int(object o) => o switch { long l => l, int i => i, double d when d == System.Math.Floor(d) => (long)d, _ => throw new DartTypeError($"{o?.GetType()} no es entero") };
    public static long? IntOrNull(object o) => o is null ? null : Int(o);
    public static bool IsNum(object o) => o is long or double;
    public static bool IsList(object o) => o is IDartList;
    public static bool IsMap(object o) => o is IDartMap;
    public static bool IsSet(object o) => o is IDartSet;
    public static bool IsIterable(object o) => o is System.Collections.IEnumerable and not string;
    public static DartList<T> AsList<T>(object o) => o switch
    {
        null => null,
        DartList<T> l => l,
        T[] a => a,
        System.Collections.IEnumerable e => DartList<T>.From(e),
        _ => throw new DartTypeError($"{o.GetType()} no es lista"),
    };
    public static DartMap<K, V> AsMap<K, V>(object o) => o switch
    {
        null => null,
        DartMap<K, V> m => m,
        IDartMap m => m.CastTo<K, V>(),
        _ => throw new DartTypeError($"{o.GetType()} no es mapa"),
    };
    public static IEnumerable<T> CastAll<T>(System.Collections.IEnumerable e) { foreach (var x in e) yield return As<T>(x); }
    /// <summary>Lo que es, si lo es; si no, null (los `case` de Dart).</summary>
    public static double? NumIf(object o) => o switch { double d => d, long l => l, int i => i, float f => f, _ => null };
    public static DartList<object> ListIf(object o) => o is IDartList ? AsList<object>(o) : null;
    public static IEnumerable<object> IterIf(object o) => o is System.Collections.IEnumerable e and not string and not IDartMap ? CastAll<object>(e) : null;
    public static DartMap<K, V> MapIf<K, V>(object o) { if (o is DartMap<K, V> s) return s; if (o is not IDartMap m) return null; foreach (var (k, _) in m.Pairs()) if (k is not K) return null; return m.CastTo<K, V>(); }
    public static IEnumerable<double> WhereNum(System.Collections.IEnumerable e) { foreach (var x in e) if (NumIf(x) is { } n) yield return n; }
    public static R Let<T, R>(T v, System.Func<T, R> f) => f(v);
    public static IEnumerable<T> WhereType<T>(System.Collections.IEnumerable e) 
    {
        // `Map` o `List` a secas (de cualquier cosa) aceptan los de cualquier tipo.
        var any = typeof(T) == typeof(DartMap<object, object>) || typeof(T) == typeof(DartMap<string, object>) || typeof(T) == typeof(DartList<object>);
        foreach (var x in e)
            if (x is T t) yield return t;
            else if (any && (typeof(T) == typeof(DartList<object>) ? ListIf(x) : typeof(T) == typeof(DartMap<string, object>) ? MapIf<string, object>(x) : (object)MapIf<object, object>(x)) is T u) yield return u;
    }

    public const double Sqrt2 = 1.4142135623730951, Sqrt12 = 0.7071067811865476, Ln2 = 0.6931471805599453, Ln10 = 2.302585092994046;
    public const double Sqrt1_2 = Sqrt12;
    /// <summary>Un arreglo angosto como lista de números de Dart (copia).</summary>
    public static double[] Wide(float[] a) => System.Array.ConvertAll(a, x => (double)x);
    public static long[] Wide(int[] a) => System.Array.ConvertAll(a, x => (long)x);
    public static long[] Wide(uint[] a) => System.Array.ConvertAll(a, x => (long)x);
    public static long[] Wide(short[] a) => System.Array.ConvertAll(a, x => (long)x);
    public static long[] Wide(ushort[] a) => System.Array.ConvertAll(a, x => (long)x);
    public static long[] Wide(byte[] a) => System.Array.ConvertAll(a, x => (long)x);

    // ── Construir ──
    public static async Task<T> BuildAsync<T>(T v, System.Func<T, Task> f) { await f(v); return v; }
    public static T Build<T>(T v, System.Action<T> f) { f(v); return v; }
    public static T Also<T>(T v, System.Action<T> f) { f(v); return v; }
    public static T AlsoIf<T>(T v, System.Action<T> f) where T : class { if (v != null) f(v); return v; }
    public static void Unawaited(Task t) => t?.ContinueWith(x => DartZone.Report(x.Exception?.InnerException), TaskContinuationOptions.OnlyOnFaulted);
    public static void Print(object o) => DartZone.Print(S(o));
    /// <summary>Cómo se cierra el juego (Godot pone el suyo).</summary>
    public static System.Action<int> Leave = System.Environment.Exit;
    public static void Exit(long code) => Leave((int)code);

    public static object JsonDecode(string s) => DartJson.Decode(s);
    public static string JsonEncode(object v, System.Func<object, object> toEncodable = null) => DartJson.Encode(v);
    public static DartUtf8 Ascii => DartUtf8.It;
    public static DartUtf8 Utf8 => DartUtf8.It;
    public static DartBase64 Base64 => DartBase64.It;
    public static string Base64Encode(byte[] b) => DartBase64.It.Encode(b);
    public static byte[] Base64Decode(string s) => DartBase64.It.Decode(s);
    public static long Pid => System.Environment.ProcessId;
    public static void Sleep(DartDuration d) => System.Threading.Thread.Sleep(d.Span);
    public static void ScheduleMicrotask(System.Action f) => (System.Threading.SynchronizationContext.Current ?? new()).Post(_ => f(), null);

    // ── Texto ──
    /// <summary>El `toString()` de Dart: los decimales siempre con punto.</summary>
    public static string S<T>(T v) => v switch
    {
        null => "null",
        string s => s,
        double d => Dbl(d),
        float f => Dbl(f),
        bool b => b ? "true" : "false",
        System.IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        ITuple t => "(" + string.Join(", ", System.Linq.Enumerable.Range(0, t.Length).Select2(i => S(t[i]))) + ")",
        System.Array a => "[" + string.Join(", ", System.Linq.Enumerable.Cast<object>(a).Select2(S)) + "]",
        _ => v.ToString(),
    };
    static IEnumerable<R> Select2<T, R>(this IEnumerable<T> e, System.Func<T, R> f) => System.Linq.Enumerable.Select(e, f);
    public static string ToString<T>(T v) => S(v);

    static string Dbl(double d)
    {
        if (double.IsNaN(d)) return "NaN";
        if (double.IsInfinity(d)) return d > 0 ? "Infinity" : "-Infinity";
        if (d == 0) return double.IsNegative(d) ? "-0.0" : "0.0";
        var a = System.Math.Abs(d);
        var r = d.ToString("R", CultureInfo.InvariantCulture);
        if (a >= 1e21 || a < 1e-6)
        {
            var e = d.ToString("E16", CultureInfo.InvariantCulture);
            // Los dígitos justos, con el exponente como Dart.
            var digits = Digits(r, out var exp);
            var m = digits.Length == 1 ? digits : digits[..1] + "." + digits[1..];
            return (d < 0 ? "-" : "") + m + "e" + (exp >= 0 ? "+" : "-") + System.Math.Abs(exp);
        }
        if (r.Contains('E'))
        {
            var digits = Digits(r, out var exp);
            r = (d < 0 ? "-" : "") + (exp >= 0
                ? digits.Length <= exp + 1 ? digits.PadRight(exp + 1, '0') : digits[..(exp + 1)] + "." + digits[(exp + 1)..]
                : "0." + new string('0', -exp - 1) + digits);
        }
        return r.Contains('.') ? r : r + ".0";
    }
    static string Digits(string r, out int exp)
    {
        r = r.TrimStart('-');
        var i = r.IndexOf('E');
        exp = i < 0 ? 0 : int.Parse(r[(i + 1)..], CultureInfo.InvariantCulture);
        var m = i < 0 ? r : r[..i];
        var p = m.IndexOf('.');
        var ip = p < 0 ? m : m[..p]; var fp = p < 0 ? "" : m[(p + 1)..];
        var all = ip + fp;
        exp += ip.Length - 1;
        var t = all.TrimStart('0');
        exp -= all.Length - t.Length;
        t = t.TrimEnd('0');
        return t.Length == 0 ? "0" : t;
    }
    /// <summary>Con el valor exacto y las mitades hacia arriba, como Dart.</summary>
    public static string ToStringAsFixed(double v, long n)
    {
        if (double.IsNaN(v) || double.IsInfinity(v)) return S(v);
        if (System.Math.Abs(v) >= 1e21) return S(v);
        var bits = System.BitConverter.DoubleToInt64Bits(v);
        var neg = bits < 0; var e = (int)(bits >> 52 & 0x7ff); var m = bits & 0xfffffffffffffL;
        if (e == 0) e++; else m |= 1L << 52;
        e -= 1075;
        var num = new BigInteger(m) * BigInteger.Pow(10, (int)n);
        BigInteger q;
        if (e >= 0) q = num << e;
        else { var half = BigInteger.One << (-e - 1); q = num + half >> -e; }
        var s = q.ToString(CultureInfo.InvariantCulture).PadLeft((int)n + 1, '0');
        if (n > 0) s = s[..^(int)n] + "." + s[^(int)n..];
        return (neg && !(q.IsZero && v == 0) ? "-" : "") + s;
    }
    public static string ToStringAsPrecision(double v, long n) => v.ToString("G" + n, CultureInfo.InvariantCulture);
    public static string ToRadixString(long v, long radix)
    {
        if (v == 0) return "0";
        var neg = v < 0; var u = neg ? (ulong)-v : (ulong)v; var s = "";
        while (u > 0) { s = "0123456789abcdefghijklmnopqrstuvwxyz"[(int)(u % (ulong)radix)] + s; u /= (ulong)radix; }
        return neg ? "-" + s : s;
    }
}

public static class DartInt
{
    public static long Parse(string s, long radix = 10) => TryParse(s, radix) ?? throw new DartFormatException("Invalid number", s);
    public static long? TryParse(string s, long radix = 10)
    {
        s = s.Trim(); if (s.Length == 0) return null;
        var neg = s[0] == '-'; var t = neg || s[0] == '+' ? s[1..] : s;
        if (radix == 10 && t.StartsWith("0x", System.StringComparison.OrdinalIgnoreCase)) { radix = 16; t = t[2..]; }
        if (t.Length == 0) return null;
        ulong v = 0;
        foreach (var c in t)
        {
            var d = c is >= '0' and <= '9' ? c - '0' : c is >= 'a' and <= 'z' ? c - 'a' + 10 : c is >= 'A' and <= 'Z' ? c - 'A' + 10 : 99;
            if (d >= radix) return null;
            v = v * (ulong)radix + (ulong)d;
        }
        return neg ? -(long)v : (long)v;
    }
    public static long FromEnvironment(string n, long defaultValue = 0) => defaultValue;
}

public static class DartDouble
{
    public const double Infinity = double.PositiveInfinity, NegativeInfinity = double.NegativeInfinity, Nan = double.NaN,
        MaxFinite = double.MaxValue, MinPositive = double.Epsilon;
    public static double Parse(string s) => TryParse(s) ?? throw new DartFormatException("Invalid double", s);
    public static double? TryParse(string s) => double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
}

public static class DartString
{
    public static long Length(string s) => s.Length;
    public static bool IsEmpty(string s) => s.Length == 0;
    public static bool IsNotEmpty(string s) => s.Length != 0;
    public static string At(string s, long i) => s[(int)i].ToString();
    public static long CodeUnitAt(string s, long i) => s[(int)i];
    public static DartList<long> CodeUnits(string s) { var r = new DartList<long>(); foreach (var c in s) r.Add(c); return r; }
    public static IEnumerable<long> Runes(string s) { foreach (var r in s.EnumerateRunes()) yield return r.Value; }
    public static string Substring(string s, long a, long? b = null) => s[(int)a..(int)(b ?? s.Length)];
    public static string Trim(string s) => s.Trim();
    public static string TrimLeft(string s) => s.TrimStart();
    public static string TrimRight(string s) => s.TrimEnd();
    public static string ToLowerCase(string s) => s.ToLowerInvariant();
    public static string ToUpperCase(string s) => s.ToUpperInvariant();
    public static string PadLeft(string s, long n, string p = " ") { while (s.Length < n) s = p + s; return s; }
    public static string PadRight(string s, long n, string p = " ") { while (s.Length < n) s += p; return s; }
    public static string Repeat(string s, long n) { var b = new System.Text.StringBuilder(); for (long i = 0; i < n; i++) b.Append(s); return b.ToString(); }
    public static bool StartsWith(string s, string p, long i = 0) => string.CompareOrdinal(s, (int)i, p, 0, p.Length) == 0;
    public static bool StartsWith(string s, DartRegExp p, long i = 0) => p.MatchAsPrefix(s, i) != null;
    public static bool EndsWith(string s, string p) => s.EndsWith(p, System.StringComparison.Ordinal);
    public static bool Contains(string s, string p, long i = 0) => s.IndexOf(p, (int)i, System.StringComparison.Ordinal) >= 0;
    public static bool Contains(string s, DartRegExp p, long i = 0) => p.HasMatch(s[(int)i..]);
    public static long IndexOf(string s, string p, long i = 0) => s.IndexOf(p, (int)i, System.StringComparison.Ordinal);
    public static long IndexOf(string s, DartRegExp p, long i = 0) => p.R.Match(s, (int)i) is { Success: true } m ? m.Index : -1;
    public static long LastIndexOf(string s, string p, long? i = null) => i is { } k ? s.LastIndexOf(p, (int)System.Math.Min(k + p.Length - 1, s.Length - 1), System.StringComparison.Ordinal) : s.LastIndexOf(p, System.StringComparison.Ordinal);
    public static string ReplaceAll(string s, string a, string b) => a.Length == 0 ? s : s.Replace(a, b, System.StringComparison.Ordinal);
    public static string ReplaceAll(string s, DartRegExp a, string b) => a.R.Replace(s, _ => b);
    public static string ReplaceFirst(string s, string a, string b, long i = 0) { var k = s.IndexOf(a, (int)i, System.StringComparison.Ordinal); return k < 0 ? s : s[..k] + b + s[(k + a.Length)..]; }
    public static string ReplaceFirst(string s, DartRegExp a, string b, long i = 0) => a.R.Replace(s, _ => b, 1, (int)i);
    public static string ReplaceAllMapped(string s, DartRegExp a, System.Func<DartMatch, string> f) => a.R.Replace(s, m => f(new DartMatch(m)));
    public static string ReplaceRange(string s, long a, long? b, string r) => s[..(int)a] + r + s[(int)(b ?? s.Length)..];
    public static DartList<string> Split(string s, string p)
    {
        if (p.Length > 0) return DartList<string>.Of(s.Split(p));
        var r = new DartList<string>(); foreach (var c in s) r.Add(c.ToString()); return r;
    }
    public static DartList<string> Split(string s, DartRegExp p)
    {
        var r = new DartList<string>(); var i = 0;
        foreach (System.Text.RegularExpressions.Match m in p.R.Matches(s)) { r.Add(s[i..m.Index]); i = m.Index + m.Length; }
        r.Add(s[i..]); return r;
    }
    public static string FromCharCode(long c) => char.ConvertFromUtf32((int)c);
    public static string FromCharCodes(IEnumerable<long> cs, long a = 0, long? b = null)
    {
        var s = new System.Text.StringBuilder(); long i = 0;
        foreach (var c in cs) { if (i >= a && (b is null || i < b)) { if (c < 0x10000) s.Append((char)c); else s.Append(char.ConvertFromUtf32((int)c)); } i++; }
        return s.ToString();
    }
    public static string FromCharCodes(byte[] cs, long a = 0, long? b = null) => FromCharCodes(D.Wide(cs), a, b);
    public static string FromEnvironment(string n, string defaultValue = "") => defaultValue;
}

/// <summary>Los `enum` de Dart: valores únicos con su nombre y su orden.</summary>
public abstract class DartEnum : System.IComparable
{
    protected DartEnum(string name, long index) { EnumName = name; Index = index; }
    public readonly string EnumName;
    public readonly long Index;
    public int CompareTo(object o) => Index.CompareTo(((DartEnum)o).Index);
    public override string ToString() => $"{GetType().Name}.{EnumName}";
}

public interface DartComparable<T> : System.IComparable
{
    long CompareTo(T other);
    int System.IComparable.CompareTo(object o) => (int)CompareTo((T)o);
}

/// <summary>`math.Random` de Dart, número por número: de él sale el mundo.</summary>
public sealed class DartRandom
{
    ulong _s;
    static long _next = System.DateTime.Now.Ticks;
    public DartRandom(long? seed = null)
    {
        // `_Random._setupSeed` de la máquina virtual: mezcla de Thomas Wang.
        ulong n = unchecked((ulong)(seed ?? System.Threading.Interlocked.Increment(ref _next) * 2654435761L));
        ulong h = Mix(n);
        if (h == 0) h = 0x5a17;
        _s = h;
        NextState(); NextState(); NextState(); NextState();
    }
    static ulong Mix(ulong n)
    {
        unchecked
        {
            n = ~n + (n << 21); n ^= n >> 24; n *= 265; n ^= n >> 14; n *= 21; n ^= n >> 28; n += n << 31;
        }
        return n;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void NextState() => _s = 0xffffda61UL * (_s & 0xffffffffUL) + (_s >> 32);
    public static DartRandom Secure() => new();
    public long NextInt(long max)
    {
        if (max <= 0 || max > 1L << 32) throw new DartRangeError("max");
        if ((max & -max) == max) { NextState(); return (long)(_s & 0xffffffffUL) & (max - 1); }
        long r32, r;
        do { NextState(); r32 = (long)(_s & 0xffffffffUL); r = r32 % max; } while (r32 - r + max > 1L << 32);
        return r;
    }
    public double NextDouble() => (double)((NextInt(1 << 26) << 27) + NextInt(1 << 27)) / (1L << 53);
    public bool NextBool() => NextInt(2) == 0;
}

public static class DartObject
{
    public static long Hash(params object[] v) => HashAll(v);
    public static long HashAll(System.Collections.IEnumerable v) { var h = new System.HashCode(); foreach (var x in v) h.Add(x); return h.ToHashCode(); }
    public static long HashAllUnordered(System.Collections.IEnumerable v) { long h = 0; foreach (var x in v) h += System.HashCode.Combine(x); return h; }
}
