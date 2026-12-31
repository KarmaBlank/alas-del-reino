#nullable disable
using System.Runtime.InteropServices;
namespace Worldloom.Core.Input;

/// <summary>
/// Las teclas apretadas ahora mismo, preguntadas a Windows: no dependen de
/// que llegue el evento, así que ninguna queda colgada.
/// </summary>
public sealed class WinKeys
{
    /// <summary>En las pruebas el teclado de verdad no es el de la prueba: solo eventos.</summary>
    public static WinKeys TryLoad() => DartPlatform.IsWindows && !DartPlatform.Environment.ContainsKey("FLUTTER_TEST") ? new() : null;

    /// <summary>Cada tecla con su número en Windows.</summary>
    public static readonly DartMap<LogicalKeyboardKey, long> Table = Build();

    static DartMap<LogicalKeyboardKey, long> Build()
    {
        var t = new DartMap<LogicalKeyboardKey, long>();
        for (var i = 0; i < 26; i++) t[new(LogicalKeyboardKey.KeyA.KeyId + i)] = 0x41 + i;
        for (var i = 0; i < 10; i++) t[new(LogicalKeyboardKey.Digit0.KeyId + i)] = 0x30 + i;
        t[LogicalKeyboardKey.Space] = 0x20;
        for (var i = 0; i < 12; i++) t[new(LogicalKeyboardKey.F1.KeyId + i)] = 0x70 + i;
        t[LogicalKeyboardKey.ShiftLeft] = 0xA0;
        t[LogicalKeyboardKey.ShiftRight] = 0xA1;
        t[LogicalKeyboardKey.ControlLeft] = 0xA2;
        t[LogicalKeyboardKey.ControlRight] = 0xA3;
        t[LogicalKeyboardKey.AltLeft] = 0xA4;
        t[LogicalKeyboardKey.AltRight] = 0xA5;
        t[LogicalKeyboardKey.ArrowLeft] = 0x25;
        t[LogicalKeyboardKey.ArrowUp] = 0x26;
        t[LogicalKeyboardKey.ArrowRight] = 0x27;
        t[LogicalKeyboardKey.ArrowDown] = 0x28;
        t[LogicalKeyboardKey.Tab] = 0x09;
        t[LogicalKeyboardKey.Enter] = 0x0D;
        t[LogicalKeyboardKey.Escape] = 0x1B;
        t[LogicalKeyboardKey.Backspace] = 0x08;
        return t;
    }

    /// <summary>Lo apretado, si la ventana del juego está al frente; si no, nada.</summary>
    public DartSet<LogicalKeyboardKey> Poll()
    {
        var down = new DartSet<LogicalKeyboardKey>();
        if (!WinInput.OwnWindow(out _)) return down;
        foreach (var (key, vk) in Table)
            if (WinInput.Down((int)vk)) down.Add(KeyMap.To(key));
        return down;
    }
}

/// <summary>Las pocas funciones de Windows para el teclado y el ratón.</summary>
public static partial class WinInput
{
    public struct Point { public int X, Y; }
    public struct Rect { public int Left, Top, Right, Bottom; }

    [LibraryImport("user32")] private static partial short GetAsyncKeyState(int key);
    [LibraryImport("user32")] private static partial nint GetForegroundWindow();
    [LibraryImport("user32")] private static partial uint GetWindowThreadProcessId(nint window, out uint pid);
    [LibraryImport("user32")] private static partial int GetCursorPos(out Point p);
    [LibraryImport("user32", EntryPoint = "SetCursorPos")] private static partial int PutCursor(int x, int y);
    [LibraryImport("user32")] private static partial int GetClientRect(nint window, out Rect r);
    [LibraryImport("user32")] private static partial int ClientToScreen(nint window, ref Point p);
    [LibraryImport("user32", EntryPoint = "ClipCursor")] private static partial int ClipCursor(ref Rect r);
    [LibraryImport("user32", EntryPoint = "ClipCursor")] private static partial int FreeCursor(nint none);

    static readonly uint Pid = (uint)System.Environment.ProcessId;

    /// <summary>Para probar sin nadie delante (`WL_TECLAS`): lo que contestaría Windows. null en el juego.</summary>
    public static HashSet<int> Fake;
    public static Point FakeCursor;

    public static bool Down(int key) => Fake?.Contains(key) ?? (GetAsyncKeyState(key) & 0x8000) != 0;
    public static Point Cursor() { if (Fake != null) return FakeCursor; GetCursorPos(out var p); return p; }
    public static void SetCursorPos(int x, int y) { if (Fake != null) FakeCursor = new() { X = x, Y = y }; else PutCursor(x, y); }
    public static void Unclip() => FreeCursor(0);

    /// <summary>Si la ventana al frente es del juego.</summary>
    public static bool OwnWindow(out nint window)
    {
        window = GetForegroundWindow();
        if (Fake != null) return true;
        if (window == 0) return false;
        GetWindowThreadProcessId(window, out var pid);
        return pid == Pid;
    }

    /// <summary>
    /// El centro de la ventana del juego en la pantalla, o null si al frente
    /// hay otro programa. También encierra el cursor en ella.
    /// </summary>
    public static Point? OwnWindowCenter()
    {
        if (Fake != null) return new() { X = 640, Y = 360 };
        if (!OwnWindow(out var window) || GetClientRect(window, out var r) == 0) return null;
        var corner = new Point();
        ClientToScreen(window, ref corner);
        var box = new Rect { Left = corner.X, Top = corner.Y, Right = corner.X + r.Right, Bottom = corner.Y + r.Bottom };
        ClipCursor(ref box);
        return new() { X = corner.X + r.Right / 2, Y = corner.Y + r.Bottom / 2 };
    }
}
