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
        var list = WorldList.Initial();
        Save(list);
        return list;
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
