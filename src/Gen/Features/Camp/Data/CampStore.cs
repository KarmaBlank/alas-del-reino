// Traducido de features/camp/data/camp_store.dart.
#nullable disable
namespace Worldloom.Features.Camp.Data;


/// <summary>
/// Guardado de la fase 3 (`recursos.md` §10.3), en
/// `%APPDATA%\alas_del_reino\`:
///
/// - `jugador.json`: inventario, recetas conocidas, casilla elegida.
/// - `mundos/&lt;semilla&gt;/cambios.json`: los cambios del mundo (los escribe
///   quien es anfitrión o juega solo).
/// - `mundos/&lt;semilla&gt;/reaparicion.json`: tus puntos de reaparición.
///
/// Escritura atómica (archivo temporal y renombrar). Si algo falla, sigue
/// sin quejarse: el juego no se cae por no poder guardar.
/// </summary>
public partial class CampStore
{
    public readonly DartDirectory _override;

    public CampStore(DartDirectory root = null)
    {
        this._override = root;
    }

    public DartDirectory _root
    {
        get
        {
            if (_override is not null)
            {
                return _override;
            }
            var @base = SavePaths.World;
            if (@base is null)
            {
                return null;
            }
            return new DartDirectory(@base);
        }
    }

    public DartFile _file(DartList<string> parts)
    {
        var r = _root;
        if (r is null)
        {
            return null;
        }
        return new DartFile(D.Build(new DartList<string>(), l1_ =>
        {
            l1_.Add(r.Path);
            l1_.AddAll(parts);
        }).Join(DartPlatform.PathSeparator));
    }

    public DartMap<string, object> _read(DartList<string> parts)
    {
        try
        {
            var f = _file(parts);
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

    public void _write(DartList<string> parts, DartMap<string, object> data)
    {
        // `--prueba` no guarda nada de aquí (jugador, mundo, granja, voxels,
        // agua, fauna): la partida de siempre queda igual (`guia.md` §6).
        if (TestMode.On)
        {
            return;
        }
        try
        {
            var f = _file(parts);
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

    /// <summary>
    /// Un archivo cualquiera bajo la carpeta del juego (lo usa la fase 8:
    /// `comidas.json` y `mundos/&lt;semilla&gt;/fauna.json`).
    /// </summary>
    public DartMap<string, object> ReadJson(DartList<string> parts)
    {
        return _read(parts);
    }

    public void WriteJson(DartList<string> parts, DartMap<string, object> data)
    {
        _write(parts, data);
    }

    public DartMap<string, object> LoadPlayer()
    {
        return _read(DartList<string>.Of(new string[] { "jugador.json" }));
    }

    public void SavePlayer(DartMap<string, object> data)
    {
        _write(DartList<string>.Of(new string[] { "jugador.json" }), D.Build(new DartMap<string, object>(), l2_ =>
        {
            l2_["version"] = 1L;
            l2_.AddAll(data);
        }));
    }

    public DartMap<string, object> LoadWorld(long seed)
    {
        return _read(DartList<string>.Of(new string[] { "mundos", $"{seed}", "cambios.json" }));
    }

    public void SaveWorld(long seed, DartMap<string, object> data)
    {
        _write(DartList<string>.Of(new string[] { "mundos", $"{seed}", "cambios.json" }), data);
    }

    public object LoadRespawn(long seed)
    {
        return (_read(DartList<string>.Of(new string[] { "mundos", $"{seed}", "reaparicion.json" })) is { } t3_ ? t3_["puntos"] : default(object));
    }

    public void SaveRespawn(long seed, object data)
    {
        _write(DartList<string>.Of(new string[] { "mundos", $"{seed}", "reaparicion.json" }), new DartMap<string, object> { { "version", 1L }, { "puntos", data } });
    }
}
