#nullable disable
using System.Collections.Generic;
using Worldloom.Features.Villages.Domain;
namespace Worldloom.Features.Villages.Data;

/// <summary>La libreta de los pueblos (`vida_y_economia.md` §13.2), en `pueblos.json` del mundo.</summary>
public sealed class TownLedger(DartFile file = null)
{
    DartFile File => file ?? SavePaths.WorldFile("pueblos.json");

    public static DartList<object> Pack(TownNote n) => DartList<object>.Of([n.Town, n.Day, (long)n.What, n.Cents, n.Nonce]);

    /// <summary>Lee un renglón; null si vino mal. [mine]: si lo escribió este jugador.</summary>
    public static TownNote? Read(object o, bool mine)
    {
        if (!D.IsList(o)) return null;
        var l = D.AsList<object>(o);
        if (l.Length < 5) return null;
        foreach (var x in l) if (!D.IsNum(x)) return null;
        long g = D.Whole(l[2]), cents = D.Whole(l[3]);
        if (g is < 0 or >= TownState.Goods || System.Math.Abs(cents) > 1_000_000) return null;
        return new(D.Whole(l[0]), D.Whole(l[1]), (Good)g, cents, D.Whole(l[4]), mine);
    }

    public List<TownNote> Load(long seed)
    {
        var o = new List<TownNote>();
        try
        {
            if (File is not { } f || !f.ExistsSync() || D.JsonDecode(f.ReadAsStringSync()) is not { } d || !D.IsMap(d)) return o;
            var all = D.AsMap<string, object>(d)[$"{seed}"];
            if (!D.IsList(all)) return o;
            foreach (var x in D.AsList<object>(all))
                if (D.IsList(x) && D.AsList<object>(x) is { Length: > 5 } l && Read(x, D.Eq(l[5], 1L) || D.Eq(l[5], 1.0)) is { } n) o.Add(n);
        }
        catch (System.Exception e) { System.Console.WriteLine($"pueblos: {e.Message}"); }
        return o;
    }

    public void Save(long seed, IEnumerable<TownNote> notes)
    {
        try
        {
            if (File is not { } f) return;
            var all = f.ExistsSync() && D.JsonDecode(f.ReadAsStringSync()) is { } d && D.IsMap(d) ? D.AsMap<string, object>(d) : new DartMap<string, object>();
            var l = new DartList<object>();
            foreach (var n in notes) { var p = Pack(n); p.Add(n.Mine ? 1L : 0L); l.Add(p); }
            all[$"{seed}"] = l;
            f.Parent.CreateSync(recursive: true);
            f.WriteAsStringSync(D.JsonEncode(all));
        }
        catch (System.Exception e) { System.Console.WriteLine($"pueblos: {e.Message}"); }
    }
}
