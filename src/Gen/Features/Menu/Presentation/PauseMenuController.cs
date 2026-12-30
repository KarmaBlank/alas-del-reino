// Traducido de features/menu/presentation/pause_menu_controller.dart.
#nullable disable
namespace Worldloom.Features.Menu.Presentation;


/// <summary>El menú de pausa para la vista: [PauseMenu] y avisa cada cambio.</summary>
public partial class PauseMenuController : ChangeNotifier
{
    public readonly PauseMenu State = new PauseMenu();

    public bool Open
    {
        get => State.Open;
    }

    public void Escape()
    {
        _do(State.Escape);
    }

    public void Close()
    {
        _do(State.Close);
    }

    public void Move(long delta)
    {
        _do(() => { State.Move(delta); });
    }

    public void PickTab(OptionsTab t)
    {
        _do(() => { State.Tab = t; });
    }

    public void PickCreatures(bool on)
    {
        _do(() => { State.Creatures = on; });
    }

    public void ShowEquipment()
    {
        _do(State.ShowEquipment);
    }

    public void Back()
    {
        _do(() =>
        {
            if (State.Screen != PauseScreen.Main)
            {
                State.Escape();
            }
        });
    }

    /// <summary>Elige y avisa; devuelve lo que la página debe hacer (o null).</summary>
    public PauseEntry Choose(PauseEntry e)
    {
        var r = State.Choose(e);
        NotifyListeners();
        return r;
    }

    public void _do(System.Action f)
    {
        f();
        NotifyListeners();
    }
}
