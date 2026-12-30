// Traducido de core/save/save_paths.dart.
#nullable disable
namespace Worldloom.Core.Save;


/// <summary>
/// Dónde se guarda todo (`mundos.md` §3). Antes cada guardado armaba
/// `%APPDATA%\alas_del_reino` por su cuenta; ahora lo de la partida va a la
/// carpeta del mundo elegido y lo del jugador de la máquina (ajustes, coop,
/// notas de versión, la lista de mundos) a la raíz.
///
/// «Mi primer mundo» (la partida de antes de los mundos) usa la raíz tal
/// cual: no se mueve ni se copia nada. Los mundos nuevos van a
/// `partidas\&lt;id&gt;\`, con la misma forma por dentro.
/// </summary>
public static partial class SavePaths
{
    /// <summary>La carpeta del mundo dentro de `partidas\` (null: la raíz).</summary>
    public static string _world;
    /// <summary>De visita en el mundo de un amigo: su identificador (`coop.md` §9.2).</summary>
    public static string _visit;

    public static string _sep
    {
        get => DartPlatform.PathSeparator;
    }

    /// <summary>
    /// `%APPDATA%\alas_del_reino` (null sin APPDATA). Se lee en cada uso:
    /// `--prueba` relanza con otro APPDATA.
    /// </summary>
    public static string Root
    {
        get
        {
            var @base = DartPlatform.Environment["APPDATA"];
            if (@base is null)
            {
                return null;
            }
            return $"{@base}{_sep}alas_del_reino";
        }
    }

    /// <summary>La carpeta de la partida de ahora.</summary>
    public static string World
    {
        get
        {
            var r = Root;
            if (r is null)
            {
                return null;
            }
            if (_visit is not null)
            {
                return $"{r}{_sep}visitas{_sep}{_visit}";
            }
            var w = _world;
            return (w is null) ? r : $"{r}{_sep}partidas{_sep}{w}";
        }
    }

    /// <summary>El id de carpeta del mundo de ahora (null: la raíz).</summary>
    public static string WorldFolder
    {
        get => _world;
    }

    /// <summary>Elige la carpeta del mundo (antes de cargar nada).</summary>
    public static void UseWorld(string folder)
    {
        _visit = null;
        _world = ((folder is null) || DartString.IsEmpty(folder)) ? (string)(null) : (string)(folder);
    }

    /// <summary>
    /// Lo mío en el mundo [worldId] de un amigo (`coop.md` §9.2). Llega por la
    /// red: si no tiene la forma exacta no se usa en una ruta.
    /// </summary>
    public static void UseVisit(string worldId)
    {
        if (!global::Worldloom.Features.Worlds.Domain.WorldIdentity.IsValid(worldId))
        {
            throw new System.ArgumentException("Identificador de mundo no válido");
        }
        _visit = worldId;
    }

    /// <summary>`world` + [name] (null sin APPDATA).</summary>
    public static DartFile WorldFile(string name)
    {
        var w = World;
        return (w is null) ? (DartFile)(null) : (DartFile)(new DartFile($"{w}{_sep}{name}"));
    }

    /// <summary>`root` + [name] (null sin APPDATA).</summary>
    public static DartFile RootFile(string name)
    {
        var r = Root;
        return (r is null) ? (DartFile)(null) : (DartFile)(new DartFile($"{r}{_sep}{name}"));
    }
}
