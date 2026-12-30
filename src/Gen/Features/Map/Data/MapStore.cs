// Traducido de features/map/data/map_store.dart.
#nullable disable
namespace Worldloom.Features.Map.Data;


/// <summary>
/// Guardado del mapa (`mapa_y_marcas.md` §7):
/// `%APPDATA%\alas_del_reino\mundos\&lt;semilla&gt;\mapa.json`, de cada
/// jugador en su máquina. Escritura atómica; si algo falla, sigue sin
/// quejarse.
/// </summary>
public partial class MapStore
{
    public readonly DartDirectory _override;

    public MapStore(DartDirectory root = null)
    {
        this._override = root;
    }

    public DartFile _file(long seed)
    {
        var @base = (_override is { } t1_ ? t1_.Path : default(string)) ?? SavePaths.World;
        if (@base is null)
        {
            return null;
        }
        var s = DartPlatform.PathSeparator;
        return new DartFile($"{@base}{s}mundos{s}{seed}{s}mapa.json");
    }

    public DartMap<string, object> Load(long seed)
    {
        try
        {
            var f = _file(seed);
            if ((f is null) || (!f.ExistsSync()))
            {
                return null;
            }
            var data = D.JsonDecode(f.ReadAsStringSync());
            return (D.IsMap(data)) ? (DartMap<string, object>)(D.AsMap<string, object>(data)) : (DartMap<string, object>)(null);
        }
        catch (System.Exception _)
        {
            return null;
        }
    }

    public void Save(long seed, DartMap<string, object> data)
    {
        try
        {
            var f = _file(seed);
            if (f is null)
            {
                return;
            }
            f.Parent.CreateSync(recursive: true);
            var tmp = new DartFile($"{f.Path}.tmp");
            tmp.WriteAsStringSync(D.JsonEncode(data));
            if (f.ExistsSync())
            {
                f.DeleteSync();
            }
            tmp.RenameSync(f.Path);
        }
        catch (System.Exception _)
        {
        }
    }
}
