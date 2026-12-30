// Traducido de features/building/data/building_store.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;


/// <summary>
/// Guardado de la fase 9 (`construccion.md` §12), en
/// `%APPDATA%\alas_del_reino\`:
///
/// - `mundos/&lt;semilla&gt;/bases.json`: bases, piezas, cofres, macetas y la
///   lista de deshacer (lo escribe quien es anfitrión o juega solo);
/// - `jugador_construccion.json`: equipo del ave, alforjas y en qué base
///   está el establo de cada mundo.
///
/// Escritura atómica; si algo falla, sigue sin quejarse.
/// </summary>
public partial class BuildingStore
{
    public readonly DartDirectory _override;

    public BuildingStore(DartDirectory root = null)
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
    /// El mundo guardado. Si es de antes de v3 (`construccion_v3.md` §9:
    /// la migración devuelve los bloques y cambia cimientos), primero lo
    /// copia a `bases.json.pre_v3.bak` junto al original, una sola vez.
    /// </summary>
    public DartMap<string, object> LoadWorld(long seed)
    {
        var parts = DartList<string>.Of(new string[] { "mundos", $"{seed}", "bases.json" });
        var d = _read(parts);
        if ((d is not null) && NeedsBackup(d))
        {
            BackupPreV3(seed);
        }
        return d;
    }

    /// <summary>Si [d] se migra al cargarlo (formato de antes de v3).</summary>
    public static bool NeedsBackup(DartMap<string, object> d)
    {
        var v = d["v"];
        return ((D.IsNum(v)) ? D.ToInt(D.Num(v)) : 0L) < BuildState.FormatVersion;
    }

    /// <summary>
    /// Copia `bases.json` a `bases.json.pre_v3.bak` (sin pisar una copia
    /// que ya esté). Devuelve el archivo de respaldo, o null si no se pudo.
    /// </summary>
    public DartFile BackupPreV3(long seed)
    {
        try
        {
            var f = _file(DartList<string>.Of(new string[] { "mundos", $"{seed}", "bases.json" }));
            if ((f is null) || (!f.ExistsSync()))
            {
                return null;
            }
            var bak = new DartFile($"{f.Path}.pre_v3.bak");
            if (!bak.ExistsSync())
            {
                f.CopySync(bak.Path);
            }
            return bak;
        }
        catch (System.Exception _)
        {
            return null;
        }
    }

    public void SaveWorld(long seed, DartMap<string, object> data)
    {
        _write(DartList<string>.Of(new string[] { "mundos", $"{seed}", "bases.json" }), data);
    }

    public DartMap<string, object> LoadPlayer()
    {
        return _read(DartList<string>.Of(new string[] { "jugador_construccion.json" }));
    }

    public void SavePlayer(DartMap<string, object> data)
    {
        _write(DartList<string>.Of(new string[] { "jugador_construccion.json" }), D.Build(new DartMap<string, object>(), l2_ =>
        {
            l2_["version"] = 1L;
            l2_.AddAll(data);
        }));
    }
}
