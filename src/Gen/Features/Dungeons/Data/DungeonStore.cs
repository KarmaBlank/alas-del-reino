// Traducido de features/dungeons/data/dungeon_store.dart.
#nullable disable
namespace Worldloom.Features.Dungeons.Data;


/// <summary>
/// Las mazmorras que resolvió este jugador en cada planeta
/// (`mazmorras.md` §4), en `mazmorras.json` del mundo. Si no se puede leer
/// o escribir, sigue sin quejarse.
/// </summary>
public partial class DungeonStore
{
    public readonly DartFile _override;

    readonly string _name;

    public DungeonStore(DartFile file = null, string name = "mazmorras.json")
    {
        _name = name;
        this._override = file;
    }

    public DartFile _file
    {
        get => _override ?? SavePaths.WorldFile(_name);
    }

    public DartMap<string, object> _all()
    {
        try
        {
            var f = _file;
            if ((f is null) || (!f.ExistsSync()))
            {
                return new DartMap<string, object>();
            }
            var d = D.JsonDecode(f.ReadAsStringSync());
            return (D.IsMap(d)) ? D.AsMap<string, object>(d) : new DartMap<string, object>();
        }
        catch (System.Exception _)
        {
            return new DartMap<string, object>();
        }
    }

    public DartSet<long> Load(long seed)
    {
        var l = _all()[$"{seed}"];
        return (D.IsList(l)) ? D.Build(new DartSet<long>(), l1_ =>
        {
            foreach (var x in D.AsList<object>(l))
            {
                if (D.IsNum(x))
                {
                    l1_.Add(D.Whole(x));
                }
            }
        }) : new DartSet<long>();
    }

    public void Save(long seed, DartSet<long> cleared)
    {
        try
        {
            var f = _file;
            if (f is null)
            {
                return;
            }
            var all = _all();
            all[$"{seed}"] = (D.Also(cleared.ToList(), o2_ => { o2_.Sort(); }));
            f.Parent.CreateSync(recursive: true);
            f.WriteAsStringSync(D.JsonEncode(all));
        }
        catch (System.Exception _)
        {
        }
    }
}
