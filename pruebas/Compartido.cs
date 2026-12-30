#nullable disable
using System.Reflection;
using System.Runtime.CompilerServices;
namespace Worldloom.Pruebas;

/// <summary>
/// Foto de todo lo que comparten los hilos (los campos fijos y lo que cuelga de
/// un trabajo). Dos fotos alrededor de un trabajo dicen qué datos toca: esos
/// tienen que ser de cada hilo.
/// </summary>
public static class Compartido
{
    public static Dictionary<string, long> Photo(params (string, object)[] roots)
    {
        var o = new Dictionary<string, long>();
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var q = new Queue<(string, object, int)>();
        foreach (var t in typeof(D).Assembly.GetTypes())
        {
            if (t.ContainsGenericParameters || t.Namespace?.StartsWith("Worldloom") != true || t.Namespace.StartsWith("Worldloom.Pruebas") || t.Namespace.StartsWith("Worldloom.Test") || t.Namespace.StartsWith("Worldloom.Interfaz")) continue;
            foreach (var f in t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (f.IsLiteral || f.GetCustomAttribute<System.ThreadStaticAttribute>() != null || f.Name.Contains('<')) continue;
                object v; try { v = f.GetValue(null); } catch { continue; }
                Put($"{t.Name}.{f.Name}", v, 0);
            }
        }
        foreach (var (n, v) in roots) Put(n, v, 0);
        while (q.TryDequeue(out var x))
        {
            var (path, v, depth) = x;
            if (v is System.Array a)
            {
                var e = a.GetType().GetElementType();
                if (e.IsPrimitive)
                {
                    var h = new System.HashCode();
                    var b = new byte[System.Buffer.ByteLength(a)]; System.Buffer.BlockCopy(a, 0, b, 0, b.Length); h.AddBytes(b);
                    o[path + "[]"] = h.ToHashCode();
                }
                else { o[path + ".Length"] = a.Length; if (a.Length <= 4096) { var i = 0; foreach (var y in a) Put($"{path}[{i++}]", y, depth); } }
                continue;
            }
            for (var t = v.GetType(); t != null && t != typeof(object); t = t.BaseType)
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!f.FieldType.IsPointer) Put($"{path}.{f.Name}", f.GetValue(v), depth);
        }
        return o;

        void Put(string path, object v, int depth)
        {
            if (v == null) { o[path] = 0; return; }
            var t = v.GetType();
            if (t.IsPrimitive || t.IsEnum || v is string || v is decimal) { o[path] = v.GetHashCode(); return; }
            if (v is System.Delegate || v is System.Type || t.Namespace?.StartsWith("System.Threading") == true || t.Namespace?.StartsWith("System.Reflection") == true) return;
            if (t.IsValueType) { if (depth < 14) q.Enqueue((path, v, depth + 1)); return; }
            o[path] = RuntimeHelpers.GetHashCode(v);
            if (depth < 14 && seen.Add(v)) q.Enqueue((path, v, depth + 1));
        }
    }

    public static void Changes(string what, Dictionary<string, long> a, Dictionary<string, long> b)
    {
        var c = new SortedDictionary<string, int>();
        foreach (var (k, v) in b) if (!a.TryGetValue(k, out var w) || w != v) { var n = System.Text.RegularExpressions.Regex.Replace(k, @"\[\d+\]", "[i]"); c[n] = c.GetValueOrDefault(n) + 1; }
        System.Console.WriteLine($"{what}: {c.Count}");
        var i = 0; foreach (var (k, n) in c) if (i++ < 60) System.Console.WriteLine($"   {k} ×{n}");
    }
}
