// Traducido de core/input/held_keys.dart.
#nullable disable
namespace Worldloom.Core.Input;


/// <summary>
/// El estado del teclado del juego (`ui.md` §13.8): la única [KeyLatch].
/// Lo mantenido sin las teclas que quedaron colgadas al perder el foco
/// (`WindowFocus`), los toques de un cuadro y lo armado con eventos.
/// </summary>
public static partial class HeldKeys
{
    public static readonly KeyLatch Latch = _make();
    public static bool _started = false;

    public static KeyLatch _make()
    {
        var win = WinKeys.TryLoad();
        if (win is null)
        {
            return new KeyLatch();
        }
        return new KeyLatch(poll: win.Poll, polledKeys: WinKeys.Table.Keys.ToSet());
    }

    /// <summary>Lo que se lee para moverse y construir.</summary>
    public static DartSet<LogicalKeyboardKey> Pressed
    {
        get => Latch.Pressed;
    }

    public static bool IsPressed(LogicalKeyboardKey k)
    {
        return Latch.IsPressed(k);
    }

    /// <summary>Apretada o tocada en este cuadro (un toque corto no se pierde).</summary>
    public static bool Down(LogicalKeyboardKey k)
    {
        return Latch.Down(k);
    }

    /// <summary>Una vez: escucha todos los eventos, tenga quien tenga el foco.</summary>
    public static void Start()
    {
        if (_started)
        {
            return;
        }
        _started = true;
        HardwareKeyboard.Instance.AddHandler(Latch.OnEvent);
    }

    /// <summary>Al perder el foco; devuelve lo mantenido, para soltarlo.</summary>
    public static DartList<LogicalKeyboardKey> ForgetAll()
    {
        return Latch.ForgetAll();
    }
}
