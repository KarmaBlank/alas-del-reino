// Traducido de features/flight/data/camera_settings_store.dart.
#nullable disable
using Worldloom.Features.Graphics.Domain;
namespace Worldloom.Features.Flight.Data;


/// <summary>
/// Guarda los ajustes de la cámara entre partidas (`camera.md` §6), en
/// `%APPDATA%\alas_del_reino\ajustes.json`. Si no se puede leer o
/// escribir, sigue con los valores por defecto sin quejarse.
/// </summary>
public partial class CameraSettingsStore
{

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

    public static void _write(string key, object value)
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

    /// <summary>Las teclas cambiadas (`KeyMap.Text`).</summary>
    public static string LoadKeys() => _read()["teclas"] as string;
    public static void SaveKeys(string value) => _write("teclas", value);

    public static double? LoadSensitivity()
    {
        return ((D.NumOrNull(_read()["sensibilidad_camara"])) is { } t1_ ? t1_ : default(double?));
    }

    public static void SaveSensitivity(double value)
    {
        _write("sensibilidad_camara", value);
    }

    /// <summary>Campo de visión en primera persona (grados).</summary>
    public static double? LoadFirstPersonFov()
    {
        return ((D.NumOrNull(_read()["fov_primera_persona"])) is { } t2_ ? t2_ : default(double?));
    }

    public static void SaveFirstPersonFov(double value)
    {
        _write("fov_primera_persona", value);
    }

    /// <summary>Calidad gráfica (`render_quality.md`): `auto`, `high`, `medium`, `low`.</summary>
    public static string LoadQuality()
    {
        return (string)_read()["calidad"];
    }

    public static void SaveQuality(string value)
    {
        _write("calidad", value);
    }

    /// <summary>Opciones avanzadas (`opciones_graficas.md`); null si nunca se tocaron.</summary>
    public static GraphicsOptions LoadGraphics() => _read()["graficos"] is { } m && D.IsMap(m) ? GraphicsOptions.FromMap(D.AsMap<string, object>(m), GraphicsOptions.High) : null;

    public static void SaveGraphics(GraphicsOptions o)
    {
        _write("graficos", o.ToMap());
        SaveQuality(o.Profile);
        SaveDrawDistance(DrawDistance.Values[o.Distance].EnumName);
    }

    /// <summary>Tope de FPS (`render_quality.md` §4): 30, 60 o null (sin tope).</summary>
    public static double? LoadFpsLimit()
    {
        return ((D.NumOrNull(_read()["limite_fps"])) is { } t3_ ? t3_ : default(double?));
    }

    public static void SaveFpsLimit(double? value)
    {
        _write("limite_fps", value);
    }

    /// <summary>
    /// Distancia de dibujado (`rendimiento.md` §9.7): `short`, `medium`,
    /// `long`.
    /// </summary>
    public static string LoadDrawDistance()
    {
        return (string)_read()["distancia_dibujo"];
    }

    public static void SaveDrawDistance(string value)
    {
        _write("distancia_dibujo", value);
    }

    /// <summary>El ave que elegiste (semilla del genoma, `mount.md` §14.7).</summary>
    public static long? LoadBird()
    {
        return D.WholeOrNull(_read()["ave"]);
    }

    public static void SaveBird(long seed)
    {
        _write("ave", seed);
    }

    /// <summary>
    /// Controles (`flight.md`): invertir el vuelo, invertir el mouse y
    /// manejar el ave con la cámara.
    /// </summary>
    public static bool LoadFlag(string key)
    {
        return D.Eq(_read()[key], true);
    }

    public static void SaveFlag(string key, bool value)
    {
        _write(key, value);
    }

    /// <summary>
    /// Un número suelto de Opciones (p. ej. `tamano_interfaz`, `ui.md`
    /// §13.3).
    /// </summary>
    public static double? LoadNumber(string key)
    {
        return ((D.NumOrNull(_read()[key])) is { } t5_ ? t5_ : default(double?));
    }

    public static void SaveNumber(string key, double value)
    {
        _write(key, value);
    }

    /// <summary>Pantalla: `ventana`, `completa` o `maximizada` (`ui.md` §13.3).</summary>
    public static string LoadDisplay()
    {
        return (string)_read()["pantalla"];
    }

    public static void SaveDisplay(string key)
    {
        _write("pantalla", key);
    }
}
