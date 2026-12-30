// Traducido de features/loop/data/progress_store.dart.
#nullable disable
namespace Worldloom.Features.Loop.Data;


/// <summary>
/// Lo que juntó cada jugador, por planeta (`coop_loop.md` §2), en
/// `%APPDATA%\alas_del_reino\progreso.json`:
/// `{"&lt;semilla&gt;": {"plumas": [..], "santuarios": [..], "premio": n}}`.
/// Si no se puede leer o escribir, sigue sin quejarse.
/// </summary>
public partial class ProgressStore
{
    public readonly DartFile _override;

    public ProgressStore(DartFile file = null)
    {
        this._override = file;
    }

    public DartFile _file
    {
        get
        {
            if (_override is not null)
            {
                return _override;
            }
            return SavePaths.WorldFile("progreso.json");
        }
    }

    public DartMap<string, object> _readAll()
    {
        try
        {
            var f = _file;
            if ((f is null) || (!f.ExistsSync()))
            {
                return new DartMap<string, object>();
            }
            var data = D.JsonDecode(f.ReadAsStringSync());
            return (D.IsMap(data)) ? D.AsMap<string, object>(data) : new DartMap<string, object>();
        }
        catch (System.Exception _)
        {
            return new DartMap<string, object>();
        }
    }

    /// <summary>El progreso del planeta [seed].</summary>
    public PlanetProgress Load(long seed)
    {
        var m = _readAll()[$"{seed}"];
        if (!(D.IsMap(m)))
        {
            return new PlanetProgress();
        }
        DartSet<long> ints(object v)
        {
            return (D.IsList(v)) ? D.Build(new DartSet<long>(), l1_ =>
            {
                foreach (var x in D.AsList<object>(v))
                {
                    if (D.IsNum(x))
                    {
                        l1_.Add(D.ToInt(D.Num(x)));
                    }
                }
            }) : new DartSet<long>();
        }
        return new PlanetProgress(feathers: ints(D.AsMap<object, object>(m)["plumas"]), shrines: ints(D.AsMap<object, object>(m)["santuarios"]), bonus: ((D.NumOrNull(D.AsMap<object, object>(m)["premio"])) is { } t2_ ? D.ToInt(t2_) : default(long?)) ?? 0);
    }

    public void Save(long seed, PlanetProgress p)
    {
        try
        {
            var f = _file;
            if (f is null)
            {
                return;
            }
            var all = _readAll();
            all[$"{seed}"] = new DartMap<string, object>
            {
                { "plumas", D.Also(p.Feathers.ToList(), o3_ => { o3_.Sort(); }) },
                { "santuarios", D.Also(p.Shrines.ToList(), o4_ => { o4_.Sort(); }) },
                { "premio", p.Bonus },
            };
            f.Parent.CreateSync(recursive: true);
            f.WriteAsStringSync(D.JsonEncode(all));
        }
        catch (System.Exception _)
        {
        }
    }
}

public partial class PlanetProgress
{
    /// <summary>Las plumas tomadas (por su número).</summary>
    public readonly DartSet<long> Feathers;
    /// <summary>Los santuarios despiertos.</summary>
    public readonly DartSet<long> Shrines;
    /// <summary>Plumas de premio (al despertar santuarios).</summary>
    public long Bonus;

    public PlanetProgress(DartSet<long> feathers = null, DartSet<long> shrines = null, long bonus = 0)
    {
        this.Bonus = bonus;
        this.Feathers = feathers ?? new DartSet<long>();
        this.Shrines = shrines ?? new DartSet<long>();
    }

    public long Total
    {
        get => Feathers.Length + Bonus;
    }
}
