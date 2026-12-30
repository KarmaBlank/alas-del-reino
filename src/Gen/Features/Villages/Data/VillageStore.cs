// Traducido de features/villages/data/village_store.dart.
#nullable disable
namespace Worldloom.Features.Villages.Data;


/// <summary>
/// Progreso en aldeas y liga, por planeta (`aldeas_y_liga.md` §12), en
/// `%APPDATA%\alas_del_reino\aldeas.json`: `{"&lt;semilla&gt;": {...}}`. Si no
/// se puede leer o escribir, sigue sin quejarse.
/// </summary>
public partial class VillageStore
{
    public readonly DartFile _override;

    public VillageStore(DartFile file = null)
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
            return SavePaths.WorldFile("aldeas.json");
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

    public VillageProgress Load(long seed)
    {
        try
        {
            var m = _readAll()[$"{seed}"];
            if (!(D.IsMap(m)))
            {
                return new VillageProgress();
            }
            return VillageProgress.FromJson(D.AsMap<object, object>(m).Cast<string, object>());
        }
        catch (System.Exception _)
        {
            return new VillageProgress();
        }
    }

    public void Save(long seed, VillageProgress p)
    {
        try
        {
            var f = _file;
            if (f is null)
            {
                return;
            }
            var all = _readAll();
            all[$"{seed}"] = p.ToJson();
            f.Parent.CreateSync(recursive: true);
            f.WriteAsStringSync(D.JsonEncode(all));
        }
        catch (System.Exception _)
        {
        }
    }
}
