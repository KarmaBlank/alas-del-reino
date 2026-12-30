// Traducido de features/flight/presentation/gamepad_input.dart.
#nullable disable
namespace Worldloom.Features.Flight.Presentation;


/// <summary>
/// Un botón del control que hace algo al apretarlo (no mientras se
/// mantiene): montar, poderes, carrera, menú.
/// </summary>
public sealed partial class PadAction : DartEnum
{
    public static readonly PadAction Interact = new("interact", 0);
    public static readonly PadAction Power = new("power", 1);
    public static readonly PadAction Slap = new("slap", 2);
    public static readonly PadAction Race = new("race", 3);
    public static readonly PadAction NewRace = new("newRace", 4);
    public static readonly PadAction Menu = new("menu", 5);
    public static readonly PadAction Dodge = new("dodge", 6);
    // Recursos e inventario (`recursos.md` §8.3).
    public static readonly PadAction Up = new("up", 7);
    public static readonly PadAction Down = new("down", 8);
    public static readonly PadAction Left = new("left", 9);
    public static readonly PadAction Right = new("right", 10);
    public static readonly PadAction Confirm = new("confirm", 11);
    public static readonly PadAction Cancel = new("cancel", 12);

    public static readonly DartList<PadAction> Values = DartList<PadAction>.Unmodifiable(new PadAction[] { Interact, Power, Slap, Race, NewRace, Menu, Dodge, Up, Down, Left, Right, Confirm, Cancel });

    private PadAction(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Lee el control (Xbox, PlayStation y otros, paquete `gamepads`) y lo
/// junta con el teclado (`flight.md`, control):
///
/// - Stick izquierdo: girar y subir/bajar (caminar en el suelo).
/// - Stick derecho: la cámara.
/// - A: aletear/saltar · B o gatillo derecho: impulso.
/// - X: montar, bajarse o llamar al ave · Y: poder · LB: aletazo.
/// - LT: esquivar (`loop_criaturas.md` §14).
/// - View/Back: carrera (en el podio, revancha) · RB: carrera nueva ·
///   Start/Menú: el panel (como Esc).
///
/// Si el control no está o el complemento falla, no hace nada: el
/// teclado sigue igual.
/// </summary>
public partial class GamepadInput
{
    /// <summary>
    /// Radianes por segundo a fondo, convertidos a "píxeles de mouse" con la
    /// sensibilidad actual (así el ajuste de Esc vale para los dos).
    /// </summary>
    public const double LookSpeed = 2.6;
    public static readonly DartMap<GamepadButton, PadAction> _press = new DartMap<GamepadButton, PadAction>
    {
        { GamepadButton.X, PadAction.Interact },
        { GamepadButton.Y, PadAction.Power },
        { GamepadButton.LeftBumper, PadAction.Slap },
        { GamepadButton.Back, PadAction.Race },
        { GamepadButton.RightBumper, PadAction.NewRace },
        { GamepadButton.Start, PadAction.Menu },
        { GamepadButton.LeftTrigger, PadAction.Dodge },
        { GamepadButton.DpadUp, PadAction.Up },
        { GamepadButton.DpadDown, PadAction.Down },
        { GamepadButton.DpadLeft, PadAction.Left },
        { GamepadButton.DpadRight, PadAction.Right },
        { GamepadButton.A, PadAction.Confirm },
        { GamepadButton.B, PadAction.Cancel },
    };
    public readonly System.Action<PadAction> OnAction;
    /// <summary>Nombre del control conectado, o null.</summary>
    public readonly ValueNotifier<string> Connected = new ValueNotifier<string>(null);
    public DartStreamSubscription _events;
    public DartStreamSubscription _connections;
    public readonly DartMap<GamepadAxis, double> _axes = new DartMap<GamepadAxis, double>();
    public readonly DartSet<GamepadButton> _held = new DartSet<GamepadButton>();

    public GamepadInput(System.Action<PadAction> onAction)
    {
        this.OnAction = onAction;
        try
        {
            _events = Gamepads.NormalizedEvents.Listen(_onEvent, onError: (object _1) =>
            {
            });
            _connections = Gamepads.ConnectionEvents.Listen((GamepadConnectionEvent e) =>
            {
                Connected.Value = (e.Type == GamepadConnectionEventType.Connected) ? (string)(e.Name) : (string)(null);
                if (((string)(object)Connected.Value) is null)
                {
                    _clear();
                }
            }, onError: (object _1) =>
            {
            });
            D.Unawaited(Gamepads.List().Then((DartList<GamepadController> pads) =>
            {
                if (pads.IsNotEmpty)
                {
                    Connected.Value = ((GamepadController)(object)pads.First).Name;
                }
            }).CatchError((object _1) =>
            {
            }));
        }
        catch (System.Exception _)
        {
        }
    }

    /// <summary>
    /// Si el botón [b] está apretado (mantener X, gatillo derecho para usar
    /// la herramienta: `recursos.md` §8.3).
    /// </summary>
    public bool IsHeld(GamepadButton b)
    {
        return _held.Contains(b);
    }

    /// <summary>X apretada (mantener para arrancar o desarmar).</summary>
    public bool InteractHeld
    {
        get => _held.Contains(GamepadButton.X);
    }

    /// <summary>El gatillo derecho a fondo (analógico o digital).</summary>
    public bool RightTriggerHeld
    {
        get => _held.Contains(GamepadButton.RightTrigger) || _axis(GamepadAxis.RightTrigger) > 0.5;
    }

    public void _onEvent(NormalizedGamepadEvent e)
    {
        var axis = e.Axis;
        if (axis is not null)
        {
            _axes[axis] = e.Value;
            return;
        }
        var button = e.Button;
        if (button is null)
        {
            return;
        }
        bool down = e.Value > 0.5;
        bool was = _held.Contains(button);
        if (down)
        {
            _held.Add(button);
        }
        else
        {
            _held.Remove(button);
        }
        var action = _press[button];
        if ((action is not null) && down && (!was))
        {
            OnAction(action);
        }
    }

    public void _clear()
    {
        _axes.Clear();
        _held.Clear();
    }

    public double _axis(GamepadAxis a)
    {
        return _axes.Get(a) ?? 0.0;
    }

    /// <summary>LB mantenido: el gancho (`santuarios_y_mazmorras.md` §3.2).</summary>
    public bool Hook
    {
        get => _held.Contains(GamepadButton.LeftBumper);
    }

    /// <summary>La entrada del teclado más la del control.</summary>
    public FlightInput Merge(FlightInput keys)
    {
        if (_axes.IsEmpty && _held.IsEmpty)
        {
            return keys;
        }
        var (x, y) = StickLib.StickDeadzone(_axis(GamepadAxis.LeftStickX), _axis(GamepadAxis.LeftStickY));
        return new FlightInput(turn: D.Clamp((double)(keys.Turn + x), -1.0, 1.0), pitch: D.Clamp((double)(keys.Pitch + y), -1.0, 1.0), action: keys.Action || _held.Contains(GamepadButton.A), boost: keys.Boost || _held.Contains(GamepadButton.B) || _held.Contains(GamepadButton.RightTrigger) || _axis(GamepadAxis.RightTrigger) > 0.3, walk: keys.Walk, interact: keys.Interact);
    }

    /// <summary>
    /// Cuánto mover la cámara este cuadro, en píxeles de mouse (dx, dy; y
    /// hacia abajo como el mouse).
    /// </summary>
    public (double, double) Look(double dt, double sensitivity)
    {
        var (x, y) = StickLib.StickDeadzone(_axis(GamepadAxis.RightStickX), _axis(GamepadAxis.RightStickY));
        if ((x == 0) && (y == 0))
        {
            return (0.0, 0.0);
        }
        double px = (LookSpeed * dt) / sensitivity;
        // Stick arriba = mirar arriba (como mouse hacia arriba).
        return (x * px, (-y) * px);
    }

    public void Dispose()
    {
        D.Unawaited((_events is { } t1_ ? t1_.Cancel() : default(Task)));
        D.Unawaited((_connections is { } t2_ ? t2_.Cancel() : default(Task)));
    }
}
