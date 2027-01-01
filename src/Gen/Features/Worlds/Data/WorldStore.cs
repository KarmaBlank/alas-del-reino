// Traducido de features/worlds/data/world_store.dart.
#nullable disable
namespace Worldloom.Features.Worlds.Data;


/// <summary>
/// La lista de mundos en `%APPDATA%\alas_del_reino\mundos.json`
/// (`mundos.md` §3). Es de la máquina, no de una partida: va en la raíz.
///
/// La migración: si no hay lista, se crea con «Mi primer mundo» apuntando
/// a la raíz, donde ya está la partida de siempre. No se mueve, copia ni
/// borra nada; correrla otra vez no cambia nada (idempotente).
/// </summary>
public partial class WorldStore
{
    public readonly DartFile _override;

    public WorldStore(DartFile file = null)
    {
        this._override = file;
    }

    public DartFile _file
    {
        get => _override ?? SavePaths.RootFile("mundos.json");
    }

    /// <summary>La lista (creándola si no existe).</summary>
    public WorldList Load()
    {
        var f = _file;
        if (f is null)
        {
            return WorldList.Initial();
        }
        try
        {
            if (f.ExistsSync())
            {
                return WorldList.FromJson(D.JsonDecode(f.ReadAsStringSync()));
            }
        }
        catch (System.Exception _)
        {
            // Ilegible: no se pisa; se juega con la lista de siempre.
            return WorldList.Initial();
        }
        // Sin partida en la raíz es alguien que juega por primera vez: terreno nuevo.
        bool played = System.IO.Directory.Exists(f.Parent.Path) && System.IO.Directory.EnumerateFiles(f.Parent.Path, "*.json")
            .Any(p => System.IO.Path.GetFileName(p) is var name && name != "identidad.json" && !WorldReset.IsSettings(name));
        var list = WorldList.Initial(played ? 1 : global::Worldloom.Features.Planet.Domain.PlanetConfig.LatestTerrain);
        Save(list);
        return list;
    }

    /// <summary>
    /// Manda la carpeta de [w] a la Papelera de reciclaje (en las pruebas la
    /// borra). True si ya no está. Solo carpetas de `partidas`: nunca la raíz.
    /// </summary>
    public bool Recycle(WorldEntry w)
    {
        var root = SavePaths.Root;
        if ((root is null) || (!System.Text.RegularExpressions.Regex.IsMatch(w.Folder, "^m[0-9a-z_]+$")))
        {
            return false;
        }
        var path = System.IO.Path.Combine(root, "partidas", w.Folder);
        if (!System.IO.Directory.Exists(path))
        {
            return true;
        }
        try
        {
            if (TestMode.On)
            {
                System.IO.Directory.Delete(path, true);
            }
            else
            {
                Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
            }
        }
        catch (System.Exception)
        {
            return false;
        }
        return !System.IO.Directory.Exists(path);
    }

    /// <summary>Escribe la lista (atómico: a un temporal y luego se renombra).</summary>
    public void Save(WorldList list)
    {
        var f = _file;
        if (f is null)
        {
            return;
        }
        try
        {
            f.Parent.CreateSync(recursive: true);
            var tmp = new DartFile($"{f.Path}.tmp");
            tmp.WriteAsStringSync(DartJsonEncoder.WithIndent("  ").Convert(list.ToJson()));
            tmp.RenameSync(f.Path);
        }
        catch (System.Exception _)
        {
        }
    }
}
