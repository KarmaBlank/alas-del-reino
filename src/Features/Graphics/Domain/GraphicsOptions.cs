#nullable disable
namespace Worldloom.Features.Graphics.Domain;

/// <summary>
/// Todo lo que el jugador puede cambiar de los gráficos
/// (`opciones_graficas.md`). Quien dibuja le pregunta a esto, no al perfil.
/// </summary>
public sealed record GraphicsOptions
{
    /// <summary>Resolución interna del 3D, en % de la ventana (50 a 100).</summary>
    public int Scale { get; init; } = 100;
    /// <summary>0 bajas, 1 medias, 2 altas.</summary>
    public int Shadows { get; init; } = 2;
    public bool SunRays { get; init; } = true;
    /// <summary>La sombra chica donde dos cosas se tocan.</summary>
    public bool Contact { get; init; } = true;
    /// <summary>Bordes suavizados al dibujar (si no, después, más barato).</summary>
    public bool FineEdges { get; init; } = true;
    public int Clouds { get; init; } = 2;
    /// <summary>Reflejos del agua: 0 no, 1 bajos (sin los árboles de cerca), 2 medios, 3 altos.</summary>
    public int Mirrors { get; init; } = 3;
    /// <summary>Hasta dónde llega el pasto.</summary>
    public int Grass { get; init; } = 2;
    /// <summary>Cuántas matas de pasto por metro, en % de lo de siempre (25 a 200).</summary>
    public int GrassDensity { get; init; } = 100;
    /// <summary>Luces de noche a la vez.</summary>
    public int Lights { get; init; } = 2;
    /// <summary>Distancia de dibujado: el número en `DrawDistance.Values`. No es del perfil.</summary>
    public int Distance { get; init; } = 1;

    /// <summary>Las de ahora.</summary>
    public static GraphicsOptions Current = new();
    /// <summary>Sincronía vertical. Va aparte: no cambia cómo se ve.</summary>
    public static bool VSync = true;
    /// <summary>Los Hz de la pantalla (los dice la ventana): con sincronía no se pasa de ahí.</summary>
    public static double ScreenHz = 60;
    /// <summary>Midiendo: sin sincronía ni tope de FPS.</summary>
    public static bool Unlocked;

    public static readonly GraphicsOptions High = new();
    public static readonly GraphicsOptions Medium = new() { Scale = 70, Shadows = 1, Contact = false, FineEdges = false, Clouds = 1, Mirrors = 2, Lights = 1 };
    public static readonly GraphicsOptions Low = new()
    {
        Scale = 50, Shadows = 0, SunRays = false, Contact = false, FineEdges = false, Clouds = 0, Mirrors = 0, Grass = 1, Lights = 0,
    };
    /// <summary>Automática: todo menos lo más caro; la resolución la mueve `AutoQuality`.</summary>
    public static readonly GraphicsOptions Auto = new() { Contact = false, FineEdges = false };

    /// <summary>Las de un perfil (`high`, `medium`, `low`, `auto`); null si no es uno.</summary>
    public static GraphicsOptions Of(string profile) => profile switch
    {
        "high" => High, "medium" => Medium, "low" => Low, "auto" => Auto, _ => null,
    };

    /// <summary>A qué perfil elegible son iguales; `custom` si a ninguno.</summary>
    public string Profile
    {
        get
        {
            foreach (var p in new[] { "high", "medium", "low" })
                if (Of(p) with { Distance = Distance } == this) return p;
            return "custom";
        }
    }

    /// <summary>Cuánto más allá siguen las matas ralas de lejos (`grass_v2.md`, «Hasta dónde se ve»).</summary>
    public double GrassFar => Grass switch { 0 or 1 => 1.0, _ => 1.7 };
    /// <summary>Lado de la imagen del reflejo respecto de la entera.</summary>
    public double MirrorScale => Mirrors switch { 1 => 0.4, 2 => 0.65, _ => 1.0 };
    /// <summary>Hasta dónde llega el pasto respecto de siempre.</summary>
    public double GrassReach => Grass switch { 0 => 0.55, 1 => 0.75, _ => 1.0 };
    /// <summary>Cuánto más largos son los pasos dentro de las nubes.</summary>
    public double CloudStep => Clouds switch { 0 => 2.0, 1 => 1.6, _ => 1.0 };

    // ── Guardado ─────────────────────────────────────────────────────

    public DartMap<string, object> ToMap()
    {
        var m = new DartMap<string, object>();
        m["resolucion"] = (long)Scale;
        m["sombras"] = (long)Shadows;
        m["rayos"] = SunRays;
        m["contacto"] = Contact;
        m["bordes"] = FineEdges;
        m["nubes"] = (long)Clouds;
        m["reflejos"] = (long)Mirrors;
        m["pasto"] = (long)Grass;
        m["densidadPasto"] = (long)GrassDensity;
        m["luces"] = (long)Lights;
        m["distancia"] = (long)Distance;
        return m;
    }

    /// <summary>Lo guardado; lo que falte o no se entienda sale de [rest].</summary>
    public static GraphicsOptions FromMap(DartMap<string, object> m, GraphicsOptions rest)
    {
        int N(string k, int or, int low, int high) => m[k] is long or int or double ? (int)System.Math.Clamp(System.Convert.ToDouble(m[k]), low, high) : or;
        bool B(string k, bool or) => m[k] is bool b ? b : or;
        return new()
        {
            Scale = N("resolucion", rest.Scale, 50, 100), Shadows = N("sombras", rest.Shadows, 0, 2), SunRays = B("rayos", rest.SunRays),
            Contact = B("contacto", rest.Contact), FineEdges = B("bordes", rest.FineEdges), Clouds = N("nubes", rest.Clouds, 0, 2),
            Mirrors = m["reflejos"] is bool old ? (old ? 3 : 0) : N("reflejos", rest.Mirrors, 0, 3), Grass = N("pasto", rest.Grass, 0, 2), GrassDensity = N("densidadPasto", rest.GrassDensity, 25, 200),
            Lights = N("luces", rest.Lights, 0, 2), Distance = N("distancia", rest.Distance, 0, 7),
        };
    }
}
