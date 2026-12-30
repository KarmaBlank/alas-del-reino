// Traducido de features/menu/domain/pause_menu.dart.
#nullable disable
namespace Worldloom.Features.Menu.Domain;


/// <summary>Las entradas de la pantalla principal, en orden.</summary>
public sealed partial class PauseEntry : DartEnum
{
    public static readonly PauseEntry Resume = new("resume", 0, "Continuar");
    public static readonly PauseEntry Map = new("map", 1, "Mapa");
    public static readonly PauseEntry Character = new("character", 2, "Equipo");
    public static readonly PauseEntry Inventory = new("inventory", 3, "Inventario");
    public static readonly PauseEntry Codex = new("codex", 4, "Códice");
    public static readonly PauseEntry Options = new("options", 5, "Opciones");
    public static readonly PauseEntry Friends = new("friends", 6, "Jugar con amigos");
    public static readonly PauseEntry SaveQuit = new("saveQuit", 7, "Guardar y salir al menú");

    public static readonly DartList<PauseEntry> Values = DartList<PauseEntry>.Unmodifiable(new PauseEntry[] { Resume, Map, Character, Inventory, Codex, Options, Friends, SaveQuit });
    public readonly string Label;

    public PauseEntry(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }
}

/// <summary>Las pestañas de Opciones, en orden.</summary>
public sealed partial class OptionsTab : DartEnum
{
    public static readonly OptionsTab Graphics = new("graphics", 0, "Gráficos");
    public static readonly OptionsTab Display = new("display", 1, "Pantalla");
    public static readonly OptionsTab Sound = new("sound", 2, "Sonido");
    public static readonly OptionsTab Controls = new("controls", 3, "Controles");
    public static readonly OptionsTab Accessibility = new("accessibility", 4, "Accesibilidad");
    public static readonly OptionsTab Language = new("language", 5, "Idioma");

    public static readonly DartList<OptionsTab> Values = DartList<OptionsTab>.Unmodifiable(new OptionsTab[] { Graphics, Display, Sound, Controls, Accessibility, Language });
    public readonly string Label;

    public OptionsTab(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }
}

public sealed partial class PauseScreen : DartEnum
{
    public static readonly PauseScreen Main = new("main", 0);
    public static readonly PauseScreen Options = new("options", 1);
    public static readonly PauseScreen Character = new("character", 2);

    public static readonly DartList<PauseScreen> Values = DartList<PauseScreen>.Unmodifiable(new PauseScreen[] { Main, Options, Character });

    private PauseScreen(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Estado del menú. `open` en falso: no se dibuja ni se queda con teclas.</summary>
public partial class PauseMenu
{
    public bool Open = false;
    public PauseScreen Screen = PauseScreen.Main;
    /// <summary>La entrada marcada en la principal (flechas y Enter).</summary>
    public long Selected = 0;
    public OptionsTab Tab = OptionsTab.Graphics;
    /// <summary>En Equipo: «Tus criaturas» en vez de «Tú» (`ui.md` §13.7.1).</summary>
    public bool Creatures = false;
    /// <summary>Equipo se abrió desde la mochila: Esc cierra, no va a la principal.</summary>
    public bool Direct = false;

    /// <summary>
    /// En solo el mundo se detiene con el menú abierto; en una sala del
    /// coop sigue (los demás juegan, §13.1).
    /// </summary>
    public static bool PausesWorld(bool open, bool inRoom)
    {
        return open && (!inRoom);
    }

    public PauseEntry Current
    {
        get => PauseEntry.Values[Selected];
    }

    public void Show()
    {
        Open = true;
        Screen = PauseScreen.Main;
        Selected = 0L;
        Direct = false;
    }

    /// <summary>Directo a Equipo (el botón de la mochila).</summary>
    public void ShowEquipment()
    {
        Show();
        Screen = PauseScreen.Character;
        Direct = true;
    }

    public void Close()
    {
        Open = false;
        Screen = PauseScreen.Main;
    }

    /// <summary>
    /// Esc: desde Opciones o Equipo vuelve a la principal (con esa
    /// entrada marcada); desde la principal cierra (= Continuar); cerrado,
    /// abre.
    /// </summary>
    public void Escape()
    {
        if (!Open)
        {
            Show();
        }
        else if ((Screen != PauseScreen.Main) && (!Direct))
        {
            Selected = ((Screen == PauseScreen.Options) ? PauseEntry.Options : PauseEntry.Character).Index;
            Screen = PauseScreen.Main;
        }
        else
        {
            Close();
        }
    }

    /// <summary>
    /// ↑ / ↓ en la principal (da la vuelta); ← / → cambian de pestaña en
    /// Opciones y en Equipo.
    /// </summary>
    public void Move(long delta)
    {
        if (Screen == PauseScreen.Main)
        {
            long n = PauseEntry.Values.Length;
            Selected = D.Mod((Selected + delta), n);
            if (Selected < 0)
            {
                Selected += n;
            }
        }
        else if (Screen == PauseScreen.Options)
        {
            long n = OptionsTab.Values.Length;
            Tab = OptionsTab.Values[D.Mod(((D.Mod((Tab.Index + delta), n)) + n), n)];
        }
        else
        {
            Creatures = !Creatures;
        }
    }

    /// <summary>
    /// Elegir una entrada (clic o Enter). Devuelve lo que la página debe
    /// hacer afuera del menú, o null si el menú lo resolvió solo (abrir
    /// Opciones o Equipo). Toda entrada que sale al juego cierra el menú.
    /// </summary>
    public PauseEntry Choose(PauseEntry e)
    {
        Selected = e.Index;
        if (e == PauseEntry.Options)
        {
            Screen = PauseScreen.Options;
            return null;
        }
        if (e == PauseEntry.Character)
        {
            Screen = PauseScreen.Character;
            return null;
        }
        // «Guardar y salir al menú» lo deja abierto: la página pregunta o funde.
        if (e != PauseEntry.SaveQuit)
        {
            Close();
        }
        return e;
    }
}
