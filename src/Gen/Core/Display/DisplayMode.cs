// Traducido de core/display/display_mode.dart.
#nullable disable
namespace Worldloom.Core.Display;


/// <summary>
/// Cómo se muestra el juego (`ui.md` §13.3, Ajustes ▸ Pantalla). Dart
/// puro: el nombre guardado, el texto del menú y las reglas de arranque y
/// de Alt+Enter.
/// </summary>
public sealed partial class DisplayMode : DartEnum
{
    public static readonly DisplayMode Window = new("window", 0, "ventana", "Ventana");
    public static readonly DisplayMode Fullscreen = new("fullscreen", 1, "completa", "Pantalla completa");
    public static readonly DisplayMode Maximized = new("maximized", 2, "maximizada", "Ventana maximizada");

    public static readonly DartList<DisplayMode> Values = DartList<DisplayMode>.Unmodifiable(new DisplayMode[] { Window, Fullscreen, Maximized });
    /// <summary>Lo que se guarda en `ajustes.json` y se manda al runner.</summary>
    public readonly string Key;
    /// <summary>Lo que dice el menú.</summary>
    public readonly string Label;

    public DisplayMode(string enumName, long enumIndex, string key, string label) : base(enumName, enumIndex)
    {
        this.Key = key;
        this.Label = label;
    }

    public static DisplayMode Parse(string key)
    {
        foreach (var m in Values)
        {
            if (m.Key == key)
            {
                return m;
            }
        }
        return null;
    }

    /// <summary>
    /// Con qué arranca: lo guardado; la primera vez, pantalla completa.
    /// `--prueba` y los modos de foto ([test]) siempre en ventana: van al
    /// monitor 2 y no deben tapar nada.
    /// </summary>
    public static DisplayMode Initial(bool test, string saved = null)
    {
        if (test)
        {
            return DisplayMode.Window;
        }
        return Parse(saved) ?? DisplayMode.Fullscreen;
    }

    /// <summary>
    /// Alt+Enter: entra a pantalla completa o vuelve a [lastWindowed] (la
    /// ventana o la ventana maximizada de antes).
    /// </summary>
    public DisplayMode Toggled(DisplayMode lastWindowed)
    {
        return (this == DisplayMode.Fullscreen) ? ((lastWindowed == DisplayMode.Fullscreen) ? DisplayMode.Window : lastWindowed) : DisplayMode.Fullscreen;
    }
}
