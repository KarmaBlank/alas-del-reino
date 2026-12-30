#nullable disable
using System.Collections;
namespace Worldloom.Pruebas;
using System.Linq;

/// <summary>Lo de `flutter_test` que usan las pruebas del juego.</summary>
public class Matcher(string what, System.Func<object, bool> ok)
{
    public readonly string What = what; public readonly System.Func<object, bool> Ok = ok;
    public override string ToString() => What;
}
public sealed class TypeMatcher<T>(System.Func<T, bool> more = null, string what = null) : Matcher(what ?? typeof(T).Name, o => o is T t && (more == null || more(t)))
{
    public TypeMatcher<T> Having(System.Func<T, object> f, string name, object m) { var k = Comprobar.Wrap(m); return new(t => (more == null || more(t)) && k.Ok(f(t)), $"{What} con {name} {k}"); }
}
public class TestFailure(string m) : System.Exception(m);
public class Timeout(object d = null) { public static Timeout Factor(double f) => new(); public static readonly Timeout None = new(); }

public sealed class Suite
{
    public string Name = ""; public Suite Parent;
    public List<(string Name, System.Func<Task> Body, object Skip)> Tests = [];
    public List<Suite> Groups = []; public List<System.Func<Task>> Up = [], Down = [], UpAll = [], DownAll = []; public object Skip;
    public List<object> Order = [];
}

public static class Comprobar
{
    public static Suite Now = new();
    static List<System.Func<Task>> _later = [];
    static System.Func<Task> T(System.Action f) => () => { f(); return Task.CompletedTask; };

    public static void Test(string n, System.Action f, object skip = null, object timeout = null, object tags = null, string testOn = null, object retry = null) => Now.Order.Add((n, T(f), skip));
    public static void Test(string n, System.Func<Task> f, object skip = null, object timeout = null, object tags = null, string testOn = null, object retry = null) => Now.Order.Add((n, f, skip));
    [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)] public static void Test<R>(string n, System.Func<R> f, object skip = null, object timeout = null) => Now.Order.Add((n, T(() => f()), skip));
    public static void Group(string n, System.Action f, object skip = null, object timeout = null) { var s = new Suite { Name = Now.Name == "" ? n : Now.Name + " " + n, Parent = Now, Skip = skip }; Now.Order.Add(s); var o = Now; Now = s; f(); Now = o; }
    public static void SetUp(System.Action f) => Now.Up.Add(T(f)); public static void SetUp(System.Func<Task> f) => Now.Up.Add(f); [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)] public static void SetUp<R>(System.Func<R> f) => Now.Up.Add(T(() => f()));
    public static void TearDown(System.Action f) => Now.Down.Add(T(f)); public static void TearDown(System.Func<Task> f) => Now.Down.Add(f); [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)] public static void TearDown<R>(System.Func<R> f) => Now.Down.Add(T(() => f()));
    public static void SetUpAll(System.Action f) => Now.UpAll.Add(T(f)); public static void SetUpAll(System.Func<Task> f) => Now.UpAll.Add(f); [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)] public static void SetUpAll<R>(System.Func<R> f) => Now.UpAll.Add(T(() => f()));
    public static void TearDownAll(System.Action f) => Now.DownAll.Add(T(f)); public static void TearDownAll(System.Func<Task> f) => Now.DownAll.Add(f); [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)] public static void TearDownAll<R>(System.Func<R> f) => Now.DownAll.Add(T(() => f()));
    public static void AddTearDown(System.Action f) => _later.Add(T(f)); public static void AddTearDown(System.Func<Task> f) => _later.Add(f); [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)] public static void AddTearDown<R>(System.Func<R> f) => _later.Add(T(() => f()));
    public static void PrintOnFailure(string s) { }
    public static void MarkTestSkipped(string s) { }
    public static async Task PumpEventQueue(long times = 20) { for (var i = 0; i < times; i++) await Task.Delay(1); }
    public static dynamic Fail(string m = null) => throw new TestFailure(m);

    public static void Expect(object actual, object matcher, object reason = null, object skip = null)
    {
        var m = Wrap(matcher);
        if (m.Ok(actual)) return;
        throw new TestFailure($"esperaba {Show(m.What)}, salió {Show(D.S(actual))}{(reason == null ? "" : " — " + reason)}");
    }
    public static async Task ExpectLater(object actual, object matcher, object reason = null)
    {
        if (actual is Task t && Wrap(matcher) is Throws th) { try { await t; } catch (System.Exception e) { if (th.M.Ok(e)) return; throw new TestFailure($"lanzó {e}"); } throw new TestFailure("no lanzó"); }
        if (actual is Task u) { await u; actual = u.GetType().GetProperty("Result")?.GetValue(u); }
        Expect(actual, matcher, reason);
    }
    static string Show(string s) => s.Length > 300 ? s[..300] + "…" : s;
    public static Matcher Wrap(object m) => m switch
    {
        Matcher x => x,
        System.Delegate d when d.Method.ReturnType == typeof(bool) && d.Method.GetParameters().Length == 1 => new("predicado", o => (bool)d.DynamicInvoke(o)),
        _ => EqualsTo(m),
    };

    /// <summary>`equals` de Dart: colecciones por contenido, números por valor.</summary>
    public static bool Deep(object a, object b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (b is Matcher want) return want.Ok(a);
        if (a is null || b is null) return false;
        if (Num(a, out var x) && Num(b, out var y)) return a is long && b is long ? (long)a == (long)b : x == y;
        if (a is string || b is string) return a.Equals(b);
        if (a is System.Runtime.CompilerServices.ITuple ta && b is System.Runtime.CompilerServices.ITuple tb) return ta.Length == tb.Length && Enumerable.Range(0, ta.Length).All(i => Deep(ta[i], tb[i]));
        if (a is IDartMap p && b is IDartMap q)
        {
            if (p.Length != q.Length) return false;
            var l = q.Pairs().ToList();
            foreach (var (k, v) in p.Pairs()) { var at = l.FindIndex(e => Deep(e.Item1, k)); if (at < 0 || !Deep(v, l[at].Item2)) return false; }
            return true;
        }
        if (a is IDartSet && b is IEnumerable bs) { var l = bs.Cast<object>().ToList(); var al = ((IEnumerable)a).Cast<object>().ToList(); return al.Count == l.Count && al.All(v => l.Any(w => Deep(v, w))); }
        if (a is IEnumerable e1 && b is IEnumerable e2) { var i = e1.GetEnumerator(); var j = e2.GetEnumerator(); while (true) { var m = i.MoveNext(); if (m != j.MoveNext()) return false; if (!m) return true; if (!Deep(i.Current, j.Current)) return false; } }
        return a.Equals(b);
    }
    static bool Num(object o, out double v) { v = 0; switch (o) { case double d: v = d; return true; case long l: v = l; return true; case int i: v = i; return true; case float f: v = f; return true; case byte b: v = b; return true; case uint u: v = u; return true; case short s: v = s; return true; case ushort s: v = s; return true; default: return false; } }
    static bool Cmp(object o, object w, System.Func<double, double, bool> f) => Num(o, out var a) && Num(w, out var b) && f(a, b);
    static IEnumerable<object> Items(object o) => o is IDartMap m ? m.Pairs().Select(p => p.Item1) : ((IEnumerable)o).Cast<object>();
    static Matcher EqualsTo(object v) => new(D.S(v), o => Deep(o, v));

    public static Matcher Equals_(object v, long limit = 100) => EqualsTo(v);
    public static Matcher Same(object v) => new($"el mismo {D.S(v)}", o => ReferenceEquals(o, v) || v is System.ValueType or string && Equals(o, v));
    public static readonly Matcher IsTrue = new("true", o => o is true), IsFalse = new("false", o => o is false), IsNull = new("null", o => o is null), IsNotNull = new("no null", o => o is not null),
        IsEmpty = new("vacío", o => o is string s ? s == "" : !Items(o).Any()), IsNotEmpty = new("no vacío", o => o is string s ? s != "" : Items(o).Any()),
        IsNaN = new("NaN", o => o is double.NaN), IsNotNaN = new("no NaN", o => o is not double.NaN), IsPositive = new("> 0", o => Cmp(o, 0.0, (a, b) => a > b)), IsNegative = new("< 0", o => Cmp(o, 0.0, (a, b) => a < b)), IsZero = new("0", o => Cmp(o, 0.0, (a, b) => a == b)), IsNonZero = new("≠ 0", o => Cmp(o, 0.0, (a, b) => a != b)), IsNonNegative = new("≥ 0", o => Cmp(o, 0.0, (a, b) => a >= b)),
        Anything = new("lo que sea", _ => true), IsList = new("lista", o => o is IDartList), IsMap = new("mapa", o => o is IDartMap),
        ReturnsNormally = new("sin error", o => { ((System.Delegate)o).DynamicInvoke(); return true; }), Completes = new("termina", o => o is Task);
    public static Matcher CloseTo(double v, double d) => new($"{v}±{d}", o => Cmp(o, v, (a, b) => System.Math.Abs(a - b) <= d));
    public static Matcher MoreOrLessEquals(double v, double epsilon = 1e-10) => CloseTo(v, epsilon);
    public static Matcher GreaterThan(object v) => new($"> {D.S(v)}", o => Rel(o, v, c => c > 0)); public static Matcher GreaterThanOrEqualTo(object v) => new($"≥ {D.S(v)}", o => Rel(o, v, c => c >= 0));
    public static Matcher LessThan(object v) => new($"< {D.S(v)}", o => Rel(o, v, c => c < 0)); public static Matcher LessThanOrEqualTo(object v) => new($"≤ {D.S(v)}", o => Rel(o, v, c => c <= 0));
    static bool Rel(object o, object v, System.Func<int, bool> f) => Num(o, out var a) && Num(v, out var b) ? !double.IsNaN(a) && !double.IsNaN(b) && f(a.CompareTo(b)) : f((int)D.Compare(o, v));
    public static Matcher InInclusiveRange(double a, double b) => new($"{a}..{b}", o => Num(o, out var x) && x >= a && x <= b);
    public static Matcher InExclusiveRange(double a, double b) => new($"{a}..{b} (sin los bordes)", o => Num(o, out var x) && x > a && x < b);
    public static Matcher HasLength(object n) { var m = Wrap(n); return new($"largo {m}", o => m.Ok(o is string s ? s.Length : (long)Items(o).Count())); }
    public static Matcher Contains(object v) => new($"contiene {D.S(v)}", o => (o is System.Exception x ? x.Message : o) is string s ? s.Contains(v is Matcher ? throw new TestFailure("texto") : (string)v) : Items(o).Any(Wrap(v).Ok));
    public static Matcher ContainsAll(IEnumerable v) => new("contiene todo", o => o is string s ? v.Cast<string>().All(s.Contains) : v.Cast<object>().All(x => Items(o).Any(Wrap(x).Ok)));
    public static Matcher ContainsPair(object k, object v) => new($"{D.S(k)}: {D.S(v)}", o => ((IDartMap)o).Pairs().Any(p => Deep(p.Item1, k) && Wrap(v).Ok(p.Item2)));
    public static Matcher IsNot(object v) { var m = Wrap(v); return new($"no {m}", o => !m.Ok(o)); }
    public static TypeMatcher<T> IsA<T>() => new();
    public static Matcher AnyOf(object a, object b = null, object c = null, object d = null, object e = null, object f = null, object g = null) { var l = List(a, b, c, d, e, f, g); return new("alguno de " + string.Join(" / ", l), o => l.Any(m => m.Ok(o))); }
    public static Matcher AllOf(object a, object b = null, object c = null, object d = null, object e = null, object f = null, object g = null) { var l = List(a, b, c, d, e, f, g); return new(string.Join(" y ", l), o => l.All(m => m.Ok(o))); }
    static List<Matcher> List(params object[] v) => (v[0] is IEnumerable e and not string ? e.Cast<object>() : v.Where(x => x != null)).Select(Wrap).ToList();
    public static Matcher EveryElement(object v) { var m = Wrap(v); return new($"todos {m}", o => Items(o).All(m.Ok)); }
    public static Matcher AnyElement(object v) { var m = Wrap(v); return new($"alguno {m}", o => Items(o).Any(m.Ok)); }
    public static Matcher OrderedEquals(IEnumerable v) => EqualsTo(v);
    public static Matcher UnorderedEquals(IEnumerable v) => new("los mismos", o => { var a = Items(o).ToList(); foreach (var x in v) { var i = a.FindIndex(y => Wrap(x).Ok(y)); if (i < 0) return false; a.RemoveAt(i); } return a.Count == 0; });
    public static Matcher StartsWith(string v) => new($"empieza con {v}", o => ((string)o).StartsWith(v, System.StringComparison.Ordinal)); public static Matcher EndsWith(string v) => new($"termina con {v}", o => ((string)o).EndsWith(v, System.StringComparison.Ordinal));
    public static Matcher IsIn(object l) => new("uno de la lista", o => Items(l).Any(x => Deep(x, o)));
    public static Matcher Matches(object v) => new($"calza {v}", o => (v as DartRegExp ?? new DartRegExp((string)v)).HasMatch((string)o));

    public sealed class Throws(Matcher m) : Matcher($"lanza {m}", o => { try { var r = ((System.Delegate)o).DynamicInvoke(); if (r is Task t) t.GetAwaiter().GetResult(); return false; } catch (System.Reflection.TargetInvocationException e) { return m.Ok(e.InnerException); } catch (System.Exception e) { return m.Ok(e); } }) { public readonly Matcher M = m; }
    public static Matcher ThrowsA(object m) => new Throws(Wrap(m));
    public static readonly Matcher ThrowsStateError = new Throws(IsA<DartStateError>()), ThrowsArgumentError = new Throws(IsA<DartArgumentError>()), ThrowsRangeError = new Throws(IsA<DartRangeError>()), ThrowsFormatException = new Throws(IsA<DartFormatException>()), ThrowsUnsupportedError = new Throws(IsA<DartUnsupportedError>()), ThrowsException = new Throws(Anything);

    // ── Correr ──
    public static async Task<(int Ok, int Bad, int Skip)> Run(Suite s, string only)
    {
        int ok = 0, bad = 0, skip = 0;
        if (s.Order.Count > 0 && s.Skip is null or false)
            foreach (var f in s.UpAll) try { await f(); } catch (System.Exception e) { System.Console.WriteLine($"  ✗ {s.Name} (setUpAll): {First(e)}"); bad++; }
        foreach (var x in s.Order)
        {
            if (x is Suite g) { if (g.Skip is null or false) { var r = await Run(g, only); ok += r.Ok; bad += r.Bad; skip += r.Skip; } else skip++; continue; }
            var (n, body, sk) = ((string, System.Func<Task>, object))x;
            var full = (s.Name + " " + n).Trim();
            if (only != null && !full.Contains(only)) continue;
            if (sk is not null and not false) { skip++; continue; }
            var chain = new List<Suite>(); for (var p = s; p != null; p = p.Parent) chain.Insert(0, p);
            _later = [];
            try
            {
                foreach (var c in chain) foreach (var f in c.Up) await f();
                await body();
                ok++;
            }
            catch (System.Exception e) { bad++; System.Console.WriteLine($"  ✗ {full}: {First(e)}"); }
            for (var i = _later.Count - 1; i >= 0; i--) try { await _later[i](); } catch { }
            chain.Reverse();
            foreach (var c in chain) foreach (var f in c.Down) try { await f(); } catch { }
        }
        foreach (var f in s.DownAll) try { await f(); } catch { }
        return (ok, bad, skip);
    }
    static string First(System.Exception e)
    {
        if (e is TestFailure) return e.Message + At(e);
        while (e.InnerException != null) e = e.InnerException;
        return $"{e.GetType().Name}: {e.Message}{At(e)}";
    }
    static string At(System.Exception e) => " @ " + string.Join(" < ", (e.StackTrace ?? "").Split('\n').Where(l => l.Contains("Worldloom") && !l.Contains("Pruebas.") && !l.Contains("Dart.D")).Take(e is TestFailure ? 1 : 3).Select(l => l.Trim().Replace("at Worldloom.", "").Split('(')[0] + (l.Contains(":line") ? l[l.LastIndexOf(":line")..].Trim() : "")));
}
