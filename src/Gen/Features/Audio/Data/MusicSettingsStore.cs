// Traducido de features/audio/data/music_settings_store.dart.
#nullable disable
namespace Worldloom.Features.Audio.Data;


/// <summary>
/// Los volúmenes de la música y del ambiente entre partidas (`audio.md`
/// §8.4, §9.2), en el mismo
/// `%APPDATA%\alas_del_reino\ajustes.json` de la cámara, con su propia
/// clave. Si no se puede leer o escribir, sigue con el de siempre.
/// </summary>
public static partial class MusicSettingsStore
{
    public const string _key = "volumen_musica";
    public const string _ambientKey = "volumen_ambiente";

    public static DartFile _file
    {
        get
        {
            var @base = DartPlatform.Environment["APPDATA"];
            if (@base is null)
            {
                return null;
            }
            return new DartFile(($"{@base}{DartPlatform.PathSeparator}alas_del_reino" + $"{DartPlatform.PathSeparator}ajustes.json"));
        }
    }

    public static DartMap<string, object> _read()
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

    /// <summary>0..1, o null si nunca se cambió.</summary>
    public static double? LoadVolume()
    {
        return ((D.NumOrNull(_read()[_key])) is { } t1_ ? t1_ : default(double?));
    }

    public static void SaveVolume(double value)
    {
        _save(_key, value);
    }

    /// <summary>Volumen del ambiente: 0..1, o null si nunca se cambió.</summary>
    public static double? LoadAmbientVolume()
    {
        return ((D.NumOrNull(_read()[_ambientKey])) is { } t2_ ? t2_ : default(double?));
    }

    public static void SaveAmbientVolume(double value)
    {
        _save(_ambientKey, value);
    }

    public static void _save(string key, double value)
    {
        try
        {
            var f = _file;
            if (f is null)
            {
                return;
            }
            var data = _read();
            data[key] = value;
            f.Parent.CreateSync(recursive: true);
            f.WriteAsStringSync(D.JsonEncode(data));
        }
        catch (System.Exception _)
        {
        }
    }
}
