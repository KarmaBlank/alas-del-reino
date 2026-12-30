#nullable disable
using System.IO;
namespace Worldloom.Features.Worlds.Data;
using Path = System.IO.Path;

/// <summary>El identificador del mundo, en `identidad.json` de su carpeta (`coop.md` §9.2).</summary>
public static class WorldIdentityStore
{
    public const string FileName = "identidad.json";

    /// <summary>
    /// El del mundo en [folder]; si no tiene, lo crea y lo guarda. Null si no
    /// se pudo leer o guardar: uno distinto cada vez no sirve.
    /// </summary>
    public static string Ensure(string folder)
    {
        if (folder is null) return null;
        try
        {
            var path = Path.Combine(folder, FileName);
            if (File.Exists(path) && _parse(File.ReadAllText(path)) is { } known) return known;
            var id = WorldIdentity.New();
            Directory.CreateDirectory(folder);
            File.WriteAllText(path + ".tmp", D.JsonEncode(new DartMap<string, object> { { "id", id } }));
            File.Move(path + ".tmp", path, overwrite: true);
            return id;
        }
        catch (System.Exception)
        {
            return null;
        }
    }

    static string _parse(string text)
    {
        try
        {
            var j = D.JsonDecode(text);
            return D.IsMap(j) && D.AsMap<object, object>(j)["id"] is string id && WorldIdentity.IsValid(id) ? id : null;
        }
        catch (System.Exception)
        {
            return null;
        }
    }
}
