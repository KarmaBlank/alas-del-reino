// Traducido de features/update/data/patch_notes_store.dart.
#nullable disable
namespace Worldloom.Features.Update.Data;


/// <summary>
/// La última versión de las notas del parche que el jugador ya vio
/// (`distribution.md` §6), en `%APPDATA%\alas_del_reino\notas.json`. No se
/// borra al actualizar ni al desinstalar.
/// </summary>
public partial class PatchNotesStore
{
    public readonly DartFile _fileOverride;

    public PatchNotesStore(DartFile file = null)
    {
        this._fileOverride = file;
    }

    public DartFile _file
    {
        get
        {
            if (_fileOverride is not null)
            {
                return _fileOverride;
            }
            var @base = DartPlatform.Environment["APPDATA"];
            if (@base is null)
            {
                return null;
            }
            var sep = DartPlatform.PathSeparator;
            return new DartFile($"{@base}{sep}alas_del_reino{sep}notas.json");
        }
    }

    /// <summary>`''` si nunca abrió las notas.</summary>
    public string LoadSeen()
    {
        try
        {
            var f = _file;
            if ((f is null) || (!f.ExistsSync()))
            {
                return "";
            }
            var data = D.JsonDecode(f.ReadAsStringSync());
            object v = (D.IsMap(data)) ? D.AsMap<object, object>(data)["vistas"] : null;
            return (v is string) ? ((string)v) : "";
        }
        catch (System.Exception _)
        {
            return "";
        }
    }

    public void SaveSeen(string version)
    {
        try
        {
            var f = _file;
            if (f is null)
            {
                return;
            }
            f.Parent.CreateSync(recursive: true);
            f.WriteAsStringSync(D.JsonEncode(new DartMap<string, string> { { "vistas", version } }));
        }
        catch (System.Exception _)
        {
        }
    }
}
