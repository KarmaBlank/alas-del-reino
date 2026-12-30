// Traducido de core/display/display_controller.dart.
#nullable disable
namespace Worldloom.Core.Display;


/// <summary>
/// Pantalla completa, ventana o ventana maximizada (`ui.md` §13.3). Pide
/// el modo al runner de Windows por el canal `worldloom/pantalla` (estilo
/// WS_POPUP sobre el monitor de la ventana, `windows/runner`), lo guarda
/// y atiende Alt+Enter en todo el juego. F11 no: es de `--prueba`.
/// </summary>
public partial class DisplayController
{
    /// <summary>El de todo el juego (lo arma `main.dart`).</summary>
    public static DisplayController Live;
    /// <summary>Leer y guardar el modo (`ajustes.json`). Sin ellos, no se guarda.</summary>
    public readonly System.Func<string> Load;
    public readonly System.Action<string> Save;
    public readonly MethodChannel _channel;
    /// <summary>El modo de ahora.</summary>
    public readonly ValueNotifier<DisplayMode> Mode = new ValueNotifier<DisplayMode>(DisplayMode.Window);
    /// <summary>La ventana (normal o maximizada) a la que vuelve Alt+Enter.</summary>
    public DisplayMode _lastWindowed = DisplayMode.Window;
    public bool _test = false;

    public DisplayController(System.Func<string> load = null, System.Action<string> save = null, MethodChannel channel = null)
    {
        this.Load = load;
        this.Save = save;
        this._channel = channel ?? new MethodChannel("worldloom/pantalla");
    }

    /// <summary>
    /// Arranca con lo guardado (la primera vez, pantalla completa; en
    /// [test], ventana) y escucha Alt+Enter.
    /// </summary>
    public void Start(bool test)
    {
        _test = test;
        var first = DisplayMode.Initial(saved: (Load is { } t1_ ? t1_() : default(string)), test: test);
        _apply(first);
        HardwareKeyboard.Instance.AddHandler(HandleKey);
    }

    public void Stop()
    {
        HardwareKeyboard.Instance.RemoveHandler(HandleKey);
    }

    /// <summary>
    /// Cambiar el modo (Ajustes ▸ Pantalla). Se recuerda entre partidas,
    /// salvo en `--prueba` y los modos de foto.
    /// </summary>
    public void Set(DisplayMode m)
    {
        _apply(m);
        if (!_test)
        {
            if (Save is { } t2_) t2_(m.Key);
        }
    }

    /// <summary>Alt+Enter.</summary>
    public void Toggle()
    {
        Set(((DisplayMode)(object)Mode.Value).Toggled(_lastWindowed));
    }

    /// <summary>Alt+Enter (sin repetir al mantener). true: lo tomó.</summary>
    public bool HandleKey(KeyEvent e)
    {
        if (!(e is KeyDownEvent))
        {
            return false;
        }
        if ((((KeyDownEvent)e).LogicalKey != LogicalKeyboardKey.Enter) && (((KeyDownEvent)e).LogicalKey != LogicalKeyboardKey.NumpadEnter))
        {
            return false;
        }
        if (!HardwareKeyboard.Instance.IsAltPressed)
        {
            return false;
        }
        Toggle();
        return true;
    }

    public void _apply(DisplayMode m)
    {
        if (m != DisplayMode.Fullscreen)
        {
            _lastWindowed = m;
        }
        Mode.Value = m;
        // Fuera de Windows (o en los tests) no hay runner que escuche.
        _channel.InvokeMethod<object>("modo", m.Key).CatchError((object _1) =>
        {
        });
    }
}
