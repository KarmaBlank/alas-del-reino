// Traducido de features/stations/data/station_store.dart.
#nullable disable
namespace Worldloom.Features.Stations.Data;


/// <summary>
/// Guardado de las colas (`estaciones.md` §5), en
/// `%APPDATA%\alas_del_reino\mundos\&lt;semilla&gt;\estaciones.json`, junto a
/// `bases.json`. Lo escribe quien es anfitrión o juega solo. Escritura
/// atómica; si algo falla, sigue sin quejarse.
/// </summary>
public partial class StationStore
{
    public readonly DartDirectory _override;

    public StationStore(DartDirectory root = null)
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
        return new DartFile(DartList<string>.Of(new string[] { @base, "mundos", $"{seed}", "estaciones.json" }).Join(DartPlatform.PathSeparator));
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
