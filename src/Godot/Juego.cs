#nullable disable
using System.Linq;
namespace Worldloom.Dibujo;

using Godot;
using RS = Godot.RenderingServer;

/// <summary>
/// El único nodo de Godot: arranca el juego y le pasa, cada cuadro, lo que
/// hacen el teclado, el ratón y los mandos. Todo lo demás vive en C# puro.
/// </summary>
public partial class Juego : Godot.Node
{
    public static Juego One;
    Dibujante _drawer;
    Lienzo _paper;
    double _clock, _wait;
    readonly System.Diagnostics.Stopwatch _watch = System.Diagnostics.Stopwatch.StartNew();
    Rid _view;
    readonly Sonda _probe = Sonda.FromEnvironment();

    public override void _Ready()
    {
        One = this;
        Features.Digging.Presentation.GrutaPhoto.Save = Save;
        _view = GetViewport().GetViewportRid();
        System.AppDomain.CurrentDomain.UnhandledException += (_, e) => GD.PrintErr(e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => { GD.PrintErr(e.Exception); e.SetObserved(); };
        if (_probe != null) System.AppDomain.CurrentDomain.FirstChanceException += (_, e) => Sonda.Note(e.Exception);
        PaintEngine.Active = new Imprenta();
        AssetBundle.Read = p => FileAccess.GetFileAsString("res://" + p);
        AssetBundle.ListAll = () => DirAccess.GetFilesAt("res://docs/release_notes").Select(f => "docs/release_notes/" + f);
        Clipboard.Put = t => DisplayServer.ClipboardSet(t);
        Clipboard.Take = () => DisplayServer.ClipboardGet();
        MethodChannel.Answer = Ventana.Answer;
        Interfaz.Mouse.OnCursor = Ventana.Cursor;
        Gamepads.Names = Ventana.Pads;
        RenderRepaintBoundary.Grab = _ => Shot();
        Input.JoyConnectionChanged += Ventana.Plugged;
        RS.ViewportSetMsaa2D(_view, RS.ViewportMsaa.Msaa4X);
        RS.ViewportSetMeasureRenderTime(_view, true);
        // Con `WL_PARTES`: cuánto tarda Godot en dibujar, entero (armar, grabar y entregar).
        if (Sonda.Splits)
        {
            RS.FramePreDraw += () => Sonda.Lap();
            RS.FramePostDraw += () => Sonda.Lap("Godot, entero");
        }
        _drawer = new Dibujante(_view);
        var layer = new CanvasLayer();
        AddChild(layer);
        _paper = new Lienzo(layer.GetCanvas());
        PutSize();
        // La biblioteca del coop: junto al .exe o, sin exportar, en el proyecto.
        Features.Coop.Data.WebrtcNative.Folders.Add(System.IO.Path.GetDirectoryName(OS.GetExecutablePath()));
        Features.Coop.Data.WebrtcNative.Folders.Add(ProjectSettings.GlobalizePath("res://nativo/webrtc"));
        Features.Coop.Data.WebrtcNative.Install();
        GetTree().AutoAcceptQuit = false;
        D.Leave = Leave;
        _ = Start();
    }

    static bool _leaving;
    /// <summary>
    /// Apaga lo que tiene hilos propios y termina ya: desarmar el motor pieza
    /// por pieza con el juego andando se cae, y no hay nada más que guardar.
    /// </summary>
    static void Leave(int code)
    {
        if (_leaving) return;
        _leaving = true;
        Task.Run(Features.Coop.Data.WebrtcNative.Stop).Wait(3000);
        System.Console.Out.Flush();
        TerminateProcess(-1, (uint)code);
    }
    [System.Runtime.InteropServices.DllImport("kernel32")] static extern bool TerminateProcess(nint process, uint code);

    static async Task Start()
    {
        if (System.Linq.Enumerable.Contains(OS.GetCmdlineUserArgs(), "--prueba-voxeles")) { try { PruebaVoxeles.Run(); } catch (System.Exception e) { GD.PrintErr(e); } Leave(0); return; }
        try { await MainLib.MainOf(DartList<string>.Of(OS.GetCmdlineUserArgs())); }
        catch (System.Exception e) { GD.PrintErr(e); }
    }

    void PutSize()
    {
        var s = GetWindow().Size;
        Letras.Ratio = System.Math.Max(1, DisplayServer.ScreenGetDpi(GetWindow().CurrentScreen) / 96.0);
        if (s.X > 0 && s.Y > 0) Ui.Resize(s.X / Letras.Ratio, s.Y / Letras.Ratio, Letras.Ratio);
    }

    /// <summary>La pantalla de ahora, a un archivo (las fotos de prueba).</summary>
    public static void Save(string path)
    {
        using var i = One.GetViewport().GetTexture().GetImage();
        i.SavePng(path);
    }

    /// <summary>La pantalla de ahora, como imagen.</summary>
    static Interfaz.Image Shot()
    {
        using var i = One.GetViewport().GetTexture().GetImage();
        i.Convert(Image.Format.Rgba8);
        return new(i.GetWidth(), i.GetHeight(), i.GetData());
    }

    public override void _Process(double delta)
    {
        var start = _watch.Elapsed.TotalMicroseconds;
        PutSize();
        _clock += delta;
        try
        {
            Sueltas.Sweep();
            Sonda.Lap();
            SceneView.Tick(delta);
            Sonda.Lap("juego");
            Ui.Frame(new DartDuration(microseconds: (long)(_clock * 1e6)));
            Sonda.Lap("pantallas");
            var size = GetWindow().Size;
            var scale = (float)System.Math.Clamp((SceneView.PixelRatio ?? Ui.PixelRatio) / Ui.PixelRatio, 0.25, 2);
            RS.ViewportSetScaling3DScale(_view, scale);
            // Con FXAA los bordes los suaviza `Efectos`, igual que en Flutter.
            var aa = SceneView.Shown?.AntiAliasingMode;
            RS.ViewportSetMsaa3D(_view, System.Environment.GetEnvironmentVariable("WL_AA") == "0" ? RS.ViewportMsaa.Disabled : aa == AntiAliasingMode.Auto || aa == AntiAliasingMode.Msaa ? RS.ViewportMsaa.Msaa4X : RS.ViewportMsaa.Disabled);
            Engine.MaxFps = (int)(SceneView.MaxFrameRate ?? 0);
            PutSync();
            _drawer.Draw(SceneView.Shown, size, scale, delta);
            Sonda.Lap();
            _paper.Draw(Ui.Picture, Ui.PixelRatio);
            Sonda.Lap("dibujo: pantallas");
        }
        catch (System.Exception e) { GD.PrintErr(e); }
        var end = _watch.Elapsed.TotalMicroseconds;
        var gpu = _drawer.GpuMs * 1000;
        SchedulerBinding.Instance.Report(new FrameTiming((long)start, (long)start, (long)end, (long)end, (long)(end + gpu)));
        _probe?.Frame(this, delta, (end - start) / 1000, gpu / 1000, _drawer.ArmMs, _drawer.MirrorMs);
    }

    // Al cambiar, y no cada cuadro: rehace la cadena de imágenes. Las
    // pruebas la fijan con `--disable-vsync`.
    bool? _sync;
    void PutSync()
    {
        var on = Features.Graphics.Domain.GraphicsOptions.VSync && !Features.Graphics.Domain.GraphicsOptions.Unlocked;
        if (_sync == on) return;
        if (_sync is null && DisplayServer.WindowGetVsyncMode() == DisplayServer.VSyncMode.Disabled) { _sync = on; return; }
        _sync = on;
        var hz = DisplayServer.ScreenGetRefreshRate();
        if (hz > 0) Features.Graphics.Domain.GraphicsOptions.ScreenHz = hz;
        DisplayServer.WindowSetVsyncMode(on ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
    }

    public override void _Input(InputEvent e)
    {
        try { Ventana.Take(e); } catch (System.Exception x) { GD.PrintErr(x); }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) _ = Features.Worlds.Presentation.Worlds.Quit();
        if (what == NotificationApplicationFocusOut) { HardwareKeyboard.Instance.ReleaseAll(); AppLifecycleListener.Tell(AppLifecycleState.Inactive); }
        if (what == NotificationApplicationFocusIn) AppLifecycleListener.Tell(AppLifecycleState.Resumed);
    }
}

/// <summary>De la ventana de Godot a lo que espera el juego: teclas, ratón, mandos y modos.</summary>
static class Ventana
{
    static readonly Dictionary<Key, LogicalKeyboardKey> _keys = Keys();

    static Dictionary<Key, LogicalKeyboardKey> Keys()
    {
        var k = new Dictionary<Key, LogicalKeyboardKey>
        {
            [Key.Space] = LogicalKeyboardKey.Space, [Key.Slash] = LogicalKeyboardKey.Slash, [Key.Backspace] = LogicalKeyboardKey.Backspace,
            [Key.Tab] = LogicalKeyboardKey.Tab, [Key.Backtab] = LogicalKeyboardKey.Tab, [Key.Enter] = LogicalKeyboardKey.Enter,
            [Key.Escape] = LogicalKeyboardKey.Escape, [Key.Delete] = LogicalKeyboardKey.Delete, [Key.Capslock] = LogicalKeyboardKey.CapsLock,
            [Key.Down] = LogicalKeyboardKey.ArrowDown, [Key.Left] = LogicalKeyboardKey.ArrowLeft, [Key.Right] = LogicalKeyboardKey.ArrowRight,
            [Key.Up] = LogicalKeyboardKey.ArrowUp, [Key.End] = LogicalKeyboardKey.End, [Key.Home] = LogicalKeyboardKey.Home,
            [Key.Pagedown] = LogicalKeyboardKey.PageDown, [Key.Pageup] = LogicalKeyboardKey.PageUp, [Key.Insert] = LogicalKeyboardKey.Insert,
            [Key.KpEnter] = LogicalKeyboardKey.NumpadEnter, [Key.KpMultiply] = LogicalKeyboardKey.NumpadMultiply, [Key.KpAdd] = LogicalKeyboardKey.NumpadAdd,
            [Key.KpSubtract] = LogicalKeyboardKey.NumpadSubtract, [Key.KpPeriod] = LogicalKeyboardKey.NumpadDecimal, [Key.KpDivide] = LogicalKeyboardKey.NumpadDivide,
        };
        for (var i = 0; i < 12; i++) k[Key.F1 + i] = new(LogicalKeyboardKey.F1.KeyId + i);
        for (var i = 0; i < 10; i++) { k[Key.Kp0 + i] = new(LogicalKeyboardKey.Numpad0.KeyId + i); k[Key.Key0 + i] = new('0' + i); }
        for (var i = 0; i < 26; i++) k[Key.A + i] = new('a' + i);
        return k;
    }

    static LogicalKeyboardKey KeyOf(InputEventKey e)
    {
        var right = e.Location == KeyLocation.Right;
        switch (e.Keycode)
        {
            case Key.Ctrl: return right ? LogicalKeyboardKey.ControlRight : LogicalKeyboardKey.ControlLeft;
            case Key.Shift: return right ? LogicalKeyboardKey.ShiftRight : LogicalKeyboardKey.ShiftLeft;
            case Key.Alt: return right ? LogicalKeyboardKey.AltRight : LogicalKeyboardKey.AltLeft;
            case Key.Meta: return right ? LogicalKeyboardKey.MetaRight : LogicalKeyboardKey.MetaLeft;
        }
        return _keys.TryGetValue(e.Keycode, out var k) ? k : new((long)e.Keycode & 0xFFFFFF);
    }

    public static void Take(InputEvent e)
    {
        var r = Ui.PixelRatio;
        switch (e)
        {
            case InputEventKey k:
            {
                if (Core.Input.KeyMap.Event(KeyOf(k), k.Pressed) is not { } key) break;
                var time = new DartDuration(milliseconds: (long)Time.GetTicksMsec());
                var code = new PhysicalKeyboardKey((long)k.PhysicalKeycode);
                var text = k.Unicode >= 32 && k.Unicode != 127 ? char.ConvertFromUtf32((int)k.Unicode) : null;
                HardwareKeyboard.Instance.Take(!k.Pressed ? new KeyUpEvent(code, key, time)
                    : k.Echo ? new KeyRepeatEvent(code, key, time, text) : new KeyDownEvent(code, key, time, text));
                break;
            }
            case InputEventMouseMotion m:
                Interfaz.Mouse.Move(m.Position.X / r, m.Position.Y / r, m.Relative.X / r, m.Relative.Y / r);
                break;
            case InputEventMouseButton b:
            {
                double x = b.Position.X / r, y = b.Position.Y / r;
                var notch = b.Factor > 0 ? b.Factor * 100 : 100;
                switch (b.ButtonIndex)
                {
                    case MouseButton.WheelUp: if (b.Pressed) Interfaz.Mouse.Wheel(x, y, 0, -notch); break;
                    case MouseButton.WheelDown: if (b.Pressed) Interfaz.Mouse.Wheel(x, y, 0, notch); break;
                    case MouseButton.Left: Interfaz.Mouse.Button(x, y, 1, b.Pressed); break;
                    case MouseButton.Right: Interfaz.Mouse.Button(x, y, 2, b.Pressed); break;
                    case MouseButton.Middle: Interfaz.Mouse.Button(x, y, 4, b.Pressed); break;
                    case MouseButton.Xbutton1: Interfaz.Mouse.Button(x, y, 8, b.Pressed); break;
                    case MouseButton.Xbutton2: Interfaz.Mouse.Button(x, y, 16, b.Pressed); break;
                }
                break;
            }
            case InputEventJoypadButton j:
                if (_buttons.TryGetValue(j.ButtonIndex, out var gb)) Gamepads.Moves.Add(new() { Button = gb, Value = j.Pressed ? 1 : 0 });
                break;
            case InputEventJoypadMotion a:
                if (_axes.TryGetValue(a.Axis, out var ga))
                    // Arriba es positivo, como lo leía el juego.
                    Gamepads.Moves.Add(new() { Axis = ga, Value = a.Axis is JoyAxis.LeftY or JoyAxis.RightY ? -a.AxisValue : a.AxisValue });
                break;
        }
    }

    static readonly Dictionary<JoyButton, GamepadButton> _buttons = new()
    {
        [JoyButton.A] = GamepadButton.A, [JoyButton.B] = GamepadButton.B, [JoyButton.X] = GamepadButton.X, [JoyButton.Y] = GamepadButton.Y,
        [JoyButton.LeftShoulder] = GamepadButton.LeftBumper, [JoyButton.RightShoulder] = GamepadButton.RightBumper, [JoyButton.Back] = GamepadButton.Back,
        [JoyButton.Start] = GamepadButton.Start, [JoyButton.Guide] = GamepadButton.Home, [JoyButton.LeftStick] = GamepadButton.LeftStick,
        [JoyButton.RightStick] = GamepadButton.RightStick, [JoyButton.DpadUp] = GamepadButton.DpadUp, [JoyButton.DpadDown] = GamepadButton.DpadDown,
        [JoyButton.DpadLeft] = GamepadButton.DpadLeft, [JoyButton.DpadRight] = GamepadButton.DpadRight,
    };
    static readonly Dictionary<JoyAxis, GamepadAxis> _axes = new()
    {
        [JoyAxis.LeftX] = GamepadAxis.LeftStickX, [JoyAxis.LeftY] = GamepadAxis.LeftStickY, [JoyAxis.RightX] = GamepadAxis.RightStickX,
        [JoyAxis.RightY] = GamepadAxis.RightStickY, [JoyAxis.TriggerLeft] = GamepadAxis.LeftTrigger, [JoyAxis.TriggerRight] = GamepadAxis.RightTrigger,
    };

    public static IEnumerable<string> Pads()
    {
        foreach (var i in Input.GetConnectedJoypads()) yield return Input.GetJoyName(i);
    }
    public static void Plugged(long id, bool on) => Gamepads.Plugs.Add(new()
    { Type = on ? GamepadConnectionEventType.Connected : GamepadConnectionEventType.Disconnected, Name = on ? Input.GetJoyName((int)id) : "" });

    public static void Cursor(MouseCursor c)
    {
        Input.MouseMode = c == SystemMouseCursors.None ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
        Input.SetDefaultCursorShape(c == SystemMouseCursors.Click ? Input.CursorShape.PointingHand : c == SystemMouseCursors.Text ? Input.CursorShape.Ibeam : Input.CursorShape.Arrow);
    }

    /// <summary>Lo que el juego le pide a la ventana.</summary>
    public static object Answer(string channel, string method, object data)
    {
        if (channel == "worldloom/pantalla" && method == "modo")
            DisplayServer.WindowSetMode((string)data switch
            {
                "completa" => DisplayServer.WindowMode.Fullscreen, "maximizada" => DisplayServer.WindowMode.Maximized, _ => DisplayServer.WindowMode.Windowed,
            });
        else if (channel == "worldloom/carga") GD.Print($"carga {Time.GetTicksMsec() / 1000.0:0.0}s: {method} {data}");
        return null;
    }
}
