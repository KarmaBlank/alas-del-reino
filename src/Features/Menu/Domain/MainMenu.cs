#nullable disable
namespace Worldloom.Features.Menu.Domain;

public enum MainEntry { Continue, Worlds, Friends, Options, Quit }
public enum MainScreen { Main, Worlds, Friends, Options }

/// <summary>El menú principal (`menu_principal.md` §1): qué pantalla y qué entrada.</summary>
public sealed class MainMenu
{
    public static readonly (MainEntry Entry, string Label)[] Entries =
        [(MainEntry.Continue, "Continuar"), (MainEntry.Worlds, "Mundos"), (MainEntry.Friends, "Jugar con amigos"), (MainEntry.Options, "Opciones"), (MainEntry.Quit, "Salir")];
    public MainScreen Screen { get; private set; }
    public int Selected { get; private set; }

    public void Move(int by) { if (Screen == MainScreen.Main) Selected = (Selected + by + Entries.Length) % Entries.Length; }
    public void Mark(MainEntry e) => Selected = (int)e;
    public void Back() => Screen = MainScreen.Main;
    public void Reset() { Screen = MainScreen.Main; Selected = 0; }

    /// <summary>Entra en [e]; true si le toca a la página (jugar o cerrar).</summary>
    public bool Choose(MainEntry e)
    {
        Mark(e);
        if (e is MainEntry.Continue or MainEntry.Quit) return true;
        Screen = e == MainEntry.Worlds ? MainScreen.Worlds : e == MainEntry.Friends ? MainScreen.Friends : MainScreen.Options;
        return false;
    }
}
