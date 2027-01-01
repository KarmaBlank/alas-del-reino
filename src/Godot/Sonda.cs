#nullable disable
namespace Worldloom.Dibujo;

using Godot;
using RS = Godot.RenderingServer;

/// <summary>
/// Para probar sin nadie delante: saca fotos a los segundos que diga
/// `WL_FOTOS` («20=C:/a.png;40=C:/b.png»), anota cuánto tarda cada cuadro y
/// cierra al terminar. Con un modo de fotos del juego (`--foto-… <carpeta>`)
/// guarda también cada toma que el juego anuncia en `estado.txt`.
/// </summary>
sealed class Sonda
{
    readonly List<(double At, string Path)> _shots = [];
    string _dir, _told, _saved;
    double _toldAt, _lookAt;
    readonly List<double> _frames = [], _cpu = [], _gpu = [];
    double _t, _lastCpu;
    public static bool On { get; private set; }
    /// <summary>Escribe un aviso una sola vez.</summary>
    public static void Say(string s) { if (_noted.TryAdd(s, true)) GD.Print(s); }

    // `WL_PARTES=6`: cada 6 s, cuánto tardan los cuadros y en qué se les va (ms de media).
    static readonly double _splitEvery = double.TryParse(System.Environment.GetEnvironmentVariable("WL_PARTES"), out var every) ? every : 0;
    static readonly bool _splits = _splitEvery > 0;
    public static bool Splits => _splits;
    readonly List<double> _span = [];
    double _spanLeft = _splitEvery;
    static readonly Dictionary<string, double> _parts = [];
    static long _lap;
    /// <summary>Cierra el tramo que empezó en la marca anterior (sin nombre: solo empieza).</summary>
    public static void Lap(string name = null)
    {
        if (!_splits) return;
        var now = System.Diagnostics.Stopwatch.GetTimestamp();
        if (name != null) Add(name, System.Diagnostics.Stopwatch.GetElapsedTime(_lap, now).TotalMilliseconds);
        _lap = now;
    }
    static void Add(string name, double ms)
    {
        _parts[name] = _parts.GetValueOrDefault(name) + ms;
        _now[name] = _now.GetValueOrDefault(name) + ms;
    }
    // Lo mismo, solo de este cuadro: dice qué causó cada tirón.
    static readonly Dictionary<string, double> _now = [];
    static string _why = "";

    // `WL_TURNOS="22,3:nada;terrain;scenery+impostor;sombra"`: desde el segundo
    // 22 esconde por turnos de 3 s cada tipo de cosa y dice cuánto tarda la
    // placa sin ella (el primer segundo de cada turno no cuenta).
    static readonly string[] _turns = System.Environment.GetEnvironmentVariable("WL_TURNOS")?.Split(':');
    static HashSet<string> _hidden = [];
    readonly List<(double Gpu, double All, double Mirror)> _turn = [];
    int _turnNow = -1;
    public static bool Hides(string name) => _hidden.Count > 0 && _hidden.Contains(name);
    void Turns(double dt, double gpuMs, double mirrorMs)
    {
        if (_turns == null) return;
        var when = _turns[0].Split(',');
        double from = double.Parse(when[0], System.Globalization.CultureInfo.InvariantCulture), each = double.Parse(when[1], System.Globalization.CultureInfo.InvariantCulture);
        if (_t < from) return;
        var names = _turns[1].Split(';');
        var now = (int)((_t - from) / each);
        if (now == _turnNow) { if (_t - from - now * each > 1) _turn.Add((gpuMs, dt * 1000, mirrorMs)); return; }
        if (_turn.Count > 0)
            GD.Print($"TURNO sin {names[_turnNow % names.Length],-24} placa {System.Linq.Enumerable.Average(_turn, x => x.Gpu):0.00} ms, reflejo {System.Linq.Enumerable.Average(_turn, x => x.Mirror):0.00} ms, cuadro {System.Linq.Enumerable.Average(_turn, x => x.All):0.00} ms, triángulos {RS.GetRenderingInfo(RS.RenderingInfo.TotalPrimitivesInFrame) / 1000}k");
        _turn.Clear();
        _hidden = [.. names[(_turnNow = now) % names.Length].Split('+')];
        void Touch(Motor.Node n) { n.MarkChanged(); foreach (var k in n.Children) Touch(k); }
        if (SceneView.Shown is { } c) Touch(c.Root);
    }

    public static Sonda FromEnvironment()
    {
        var s = System.Environment.GetEnvironmentVariable("WL_FOTOS");
        var args = OS.GetCmdlineUserArgs();
        string dir = null;
        for (var i = 0; i + 1 < args.Length; i++)
            if ((args[i].StartsWith("--foto-") || args[i].StartsWith("--video-") || args[i].StartsWith("--prueba-")) && System.IO.Directory.Exists(args[i + 1])) dir = args[i + 1];
        if (string.IsNullOrEmpty(s) && dir == null) return null;
        var p = new Sonda { _dir = dir };
        On = true;
        if (string.IsNullOrEmpty(s)) return p;
        foreach (var x in s.Split(';'))
            p._shots.Add((double.Parse(x[..x.IndexOf('=')], System.Globalization.CultureInfo.InvariantCulture), x[(x.IndexOf('=') + 1)..]));
        return p;
    }

    // `WL_TECLAS="24=W:4;30=Tab:0.1;33=clic:0.1;35=mouse:300,0;36=toca640,300:0.1;
    // 37=escribe:hola;38=eje1,-1:3;40=boton0:0.1"`: aprieta, hace clic, mueve el
    // mouse, escribe o usa el mando a esos segundos, como si viniera de Windows.
    readonly List<(double At, InputEvent What)> _hands = Hands();

    static void Act(InputEvent e)
    {
        var fake = Core.Input.WinInput.Fake;
        void Press(int vk, bool down) { if (down) fake.Add(vk); else fake.Remove(vk); }
        if (e is InputEventMouseMotion m) { Core.Input.WinInput.FakeCursor.X += (int)m.Relative.X; Core.Input.WinInput.FakeCursor.Y += (int)m.Relative.Y; }
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b) Press(1, b.Pressed);
        if (e is InputEventKey k)
            Press(k.Keycode switch { Key.Shift => 0xA0, Key.Ctrl => 0xA2, Key.Tab => 9, Key.Escape => 27, Key.Enter => 13, >= Key.F1 and <= Key.F12 => 0x70 + (int)(k.Keycode - Key.F1), _ => (int)k.Keycode }, k.Pressed);
        Input.ParseInputEvent(e);
    }

    static List<(double, InputEvent)> Hands()
    {
        var to = new List<(double, InputEvent)>();
        double N(string x) => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture);
        foreach (var x in (System.Environment.GetEnvironmentVariable("WL_TECLAS") ?? "").Split(';', System.StringSplitOptions.RemoveEmptyEntries))
        {
            var at = N(x[..x.IndexOf('=')]);
            var (what, how) = (x[(x.IndexOf('=') + 1)..x.IndexOf(':')], x[(x.IndexOf(':') + 1)..]);
            if (what == "mouse")
            {
                var d = how.Split(',');
                for (var i = 0; i < 10; i++) to.Add((at + i * 0.02, new InputEventMouseMotion { Position = new(640, 360), Relative = new((float)N(d[0]) / 10, (float)N(d[1]) / 10) }));
                continue;
            }
            if (what == "rueda")
            {
                // «rueda:5» aleja, «rueda:-5» acerca (montado, hasta la 1.ª persona).
                var n = (int)N(how);
                for (var i = 0; i < System.Math.Abs(n); i++)
                    foreach (var down in new[] { true, false })
                        to.Add((at + i * 0.05 + (down ? 0 : 0.02), new InputEventMouseButton { ButtonIndex = n < 0 ? MouseButton.WheelUp : MouseButton.WheelDown, Pressed = down, Factor = 1, Position = new(640, 360) }));
                continue;
            }
            if (what == "escribe")
            {
                for (var i = 0; i < how.Length; i++)
                    foreach (var down in new[] { true, false })
                        to.Add((at + i * 0.1 + (down ? 0 : 0.05), new InputEventKey { Keycode = (Key)char.ToUpperInvariant(how[i]), Unicode = down ? how[i] : 0, Pressed = down }));
                continue;
            }
            if (what.StartsWith("mueve"))
            {
                // «mueve640,300:0»: solo pasa el mouse por ahí.
                var d = what[5..].Split(',');
                to.Add((at, new InputEventMouseMotion { Position = new((float)N(d[0]), (float)N(d[1])) }));
                continue;
            }
            if (what.StartsWith("toca"))
            {
                // «toca640,300:0.1»: un clic en ese punto, con el cursor suelto.
                var d = what[4..].Split(','); Vector2 q = new((float)N(d[0]), (float)N(d[1]));
                to.Add((at - 0.05, new InputEventMouseMotion { Position = q }));
                foreach (var down in new[] { true, false }) to.Add((down ? at : at + N(how), new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = q }));
                continue;
            }
            if (what.StartsWith("eje"))
            {
                // «eje1,-1:3»: la palanca del mando.
                var d = what[3..].Split(',');
                foreach (var down in new[] { true, false }) to.Add((down ? at : at + N(how), new InputEventJoypadMotion { Axis = (JoyAxis)(int)N(d[0]), AxisValue = down ? (float)N(d[1]) : 0 }));
                continue;
            }
            if (what.StartsWith("boton"))
            {
                foreach (var down in new[] { true, false }) to.Add((down ? at : at + N(how), new InputEventJoypadButton { ButtonIndex = (JoyButton)(int)N(what[5..]), Pressed = down }));
                continue;
            }
            foreach (var down in new[] { true, false })
                to.Add((down ? at : at + N(how), what == "clic" ? new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = new(640, 360) }
                    : new InputEventKey { Keycode = System.Enum.Parse<Key>(what), PhysicalKeycode = System.Enum.Parse<Key>(what), Pressed = down }));
        }
        if (to.Count > 0) Core.Input.WinInput.Fake = [];
        to.Sort((a, b) => a.Item1.CompareTo(b.Item1));
        return to;
    }

    // `WL_RAFAGA="40,90,C:/x"`: desde el segundo 40, 90 cuadros seguidos a esa
    // carpeta (la mitad de grandes), para buscar parpadeos con `tools/parpadeo.py`.
    static readonly string[] _burst = System.Environment.GetEnvironmentVariable("WL_RAFAGA")?.Split(',');
    int _burstAt;
    void Burst(Juego g)
    {
        if (_burst == null || _t < double.Parse(_burst[0], System.Globalization.CultureInfo.InvariantCulture) || _burstAt >= int.Parse(_burst[1])) return;
        var i = g.GetViewport().GetTexture().GetImage();
        var path = System.IO.Path.Combine(_burst[2], $"{_burstAt++:000}.jpg");
        System.Threading.Tasks.Task.Run(() => { i.Resize(i.GetWidth() / 2, i.GetHeight() / 2, Image.Interpolation.Bilinear); i.SaveJpg(path, 0.92f); i.Dispose(); });
    }

    public void Frame(Juego g, double dt, double cpuMs, double gpuMs, double armMs, double mirrorMs)
    {
        _t += dt;
        Burst(g);
        while (_hands.Count > 0 && _t >= _hands[0].At) { Act(_hands[0].What); _hands.RemoveAt(0); }
        _frames.Add(dt * 1000);
        Turns(dt, gpuMs, mirrorMs);
        if (_splits)
        {
            Core.Perf.SubLaps.Sink ??= static (n, ms) => Add("  " + n, ms);
            Add("Godot arma el dibujo", armMs);
            if (Features.Camp.Presentation.CampController.Live?.Game is { } w)
                foreach (var e in w.LastLaps.Entries) if (!e.Key.StartsWith("pase")) Add("juego: " + e.Key, e.Value);
            _span.Add(dt * 1000);
            Add("(placa)", gpuMs);
            Add("(placa: reflejo del agua)", mirrorMs);
            if ((_spanLeft -= dt) <= 0)
            {
                _spanLeft = _splitEvery;
                GD.Print($"PARTES t={_t:0} {1000 / Mean(_span):0} FPS media={Mean(_span):0.00} p95={P(_span, .95):0.0} p99={P(_span, .99):0.0} peor={P(_span, 1):0.0}");
                foreach (var (k, v) in System.Linq.Enumerable.OrderByDescending(_parts, x => x.Value))
                    if (v / _span.Count >= 0.04 && !k.Contains('#')) GD.Print($"  {v / _span.Count,6:0.00} {k}");
                Tally();
                foreach (var mirror in Espejo.All) GD.Print($"  espejo: {mirror}");
                _parts.Clear();
                _span.Clear();
            }
        }
        if (dt > 0.04 && _t > 15) GD.Print($"tirón {Time.GetTicksMsec() / 1000.0:0.0}s: {dt * 1000:0} ms, el juego en el anterior {_lastCpu:0} ms {_why}");
        if (_splits)
        {
            _why = cpuMs < 15 ? "" : string.Join(" · ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(_now, x => x.Value), 9), x => $"{x.Key.Trim()} {x.Value:0}"));
            _now.Clear();
        }
        _lastCpu = cpuMs;
        _cpu.Add(cpuMs);
        _gpu.Add(gpuMs);
        if (_dir != null) Told(g);
        if (_shots.Count == 0 || _t < _shots[0].At) return;
        var (_, path) = _shots[0];
        _shots.RemoveAt(0);
        using var i = g.GetViewport().GetTexture().GetImage();
        i.SavePng(path);
        GD.Print($"foto {path} t={_t:0.0} cuadros={_frames.Count} media={Mean(_frames):0.0}ms p99={P(_frames, .99):0.0}ms " +
            $"cpu={Mean(_cpu):0.0}ms gpu={Mean(_gpu):0.0}ms dibujos={RS.GetRenderingInfo(RS.RenderingInfo.TotalDrawCallsInFrame)} " +
            $"triangulos={RS.GetRenderingInfo(RS.RenderingInfo.TotalPrimitivesInFrame)} copias={Copias.Drawn} video={RS.GetRenderingInfo(RS.RenderingInfo.VideoMemUsed) / 1048576}MB");
        if (SceneView.Shown is { } c && c.Camera is { } m)
            GD.Print($"  ojo {m.Position} mira {m.Forward} arriba {m.Up} exposicion {c.Exposure} sol {c.DirectionalLight?.Direction} {c.DirectionalLight?.Color} x{c.DirectionalLight?.Intensity} " +
                $"cielo {c.Skybox?.Source?.ZenithColor} niebla {c.Fog.Color} {c.Fog.Density} max {c.Fog.MaxOpacity} ambiente {c.EnvironmentIntensity} sh0 {c.SkyEnvironment?.Terms[0]} pasos {string.Join(",", System.Linq.Enumerable.Select(c.Passes, x => x.GetType().Name + x.Enabled))}");
        _frames.Clear(); _cpu.Clear(); _gpu.Clear();
        if (_shots.Count == 0) D.Exit(0);
    }

    /// <summary>Quién pone los triángulos.</summary>
    static void Tally()
    {
        if (SceneView.Shown is not { } c) return;
        var all = new Dictionary<string, (long Seen, long Shade, int Groups)>();
        foreach (var i in c.Render.Instanced) (i.Drawn as Copias)?.Tally(all);
        void Walk(Motor.Node n)
        {
            if (!n.Visible) return;
            if (n.Mesh != null)
                foreach (var g in n.Mesh.Primitives)
                {
                    var key = "nodo " + Copias.Name(g.Material);
                    var was = all.GetValueOrDefault(key);
                    var t = Copias.Triangles(g.Geometry);
                    all[key] = (was.Seen + (g.Visible ? t : 0), was.Shade + (n.ShadowCastingMode != Motor.ShadowCastingMode.Off ? t : 0), was.Groups + 1);
                }
            foreach (var k in n.Children) Walk(k);
        }
        Walk(c.Root);
        GD.Print($"  triángulos en el cuadro: {RS.GetRenderingInfo(RS.RenderingInfo.TotalPrimitivesInFrame)}, dibujos {RS.GetRenderingInfo(RS.RenderingInfo.TotalDrawCallsInFrame)}");
        foreach (var (k, v) in System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(all, x => x.Value.Seen + x.Value.Shade), 24))
            GD.Print($"  {v.Seen / 1000,6}k a la vista {v.Shade / 1000,6}k en sombra  {v.Groups,4} grupos  {k}");
    }

    /// <summary>Guarda la toma que el juego acaba de anunciar.</summary>
    void Told(Juego g)
    {
        if (_t >= _lookAt)
        {
            _lookAt = _t + 0.05;
            string now = null;
            if (!System.IO.File.Exists(System.IO.Path.Combine(_dir, "estado.txt"))) return;
            try { now = System.IO.File.ReadAllText(System.IO.Path.Combine(_dir, "estado.txt")).Trim(); } catch (System.IO.IOException) { }
            if (!string.IsNullOrEmpty(now) && now != _told) (_told, _toldAt) = (now, _t + 0.1);
        }
        if (_told == "fin" && _t > _toldAt + 1) { D.Exit(0); return; }
        if (_told == null || _told == _saved || _told == "fin" || _t < _toldAt) return;
        _saved = _told;
        using var i = g.GetViewport().GetTexture().GetImage();
        i.SavePng(System.IO.Path.Combine(_dir, _told.Split('\n')[0] + ".png"));
        if (SceneView.Shown is not { } c) return;
        GD.Print($"toma {_told.Split('\n')[0]}: exposicion {c.Exposure:0.000} ambiente {c.EnvironmentIntensity:0.000} sol {c.DirectionalLight?.Color} x{c.DirectionalLight?.Intensity:0.00} " +
            $"cuadro {Mean(Last(_frames)):0.0} cpu {Mean(Last(_cpu)):0.0} gpu {Mean(Last(_gpu)):0.0} ms, dibujos {RS.GetRenderingInfo(RS.RenderingInfo.TotalDrawCallsInFrame)}, triángulos {RS.GetRenderingInfo(RS.RenderingInfo.TotalPrimitivesInFrame)}");
        foreach (var p in c.Passes)
            if (p is CloudPass k) GD.Print($"  nubes {k.Enabled}: " + string.Join(" ", System.Linq.Enumerable.Select(k.Info, x => x.ToString("0.###"))));
    }

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _noted = new();
    [System.ThreadStatic] static bool _noting;
    /// <summary>Anota cada error distinto donde nace, aunque alguien lo atrape.</summary>
    public static void Note(System.Exception e)
    {
        if (_noting) return;
        _noting = true;
        var at = new System.Diagnostics.StackTrace(2, true);
        var s = $"{e.GetType().Name}: {e.Message}";
        for (var i = 0; i < System.Math.Min(at.FrameCount, 9); i++)
            if (at.GetFrame(i) is { } f && f.GetMethod() is { } m) s += $"\n    {m.DeclaringType?.Name}.{m.Name} {System.IO.Path.GetFileName(f.GetFileName())}:{f.GetFileLineNumber()}";
        if (_noted.TryAdd(s, true)) System.Console.WriteLine("ERROR " + s);
        _noting = false;
    }

    static List<double> Last(List<double> l) => l.GetRange(System.Math.Max(0, l.Count - 90), System.Math.Min(90, l.Count));
    static double Mean(List<double> l) { double s = 0; foreach (var x in l) s += x; return l.Count == 0 ? 0 : s / l.Count; }
    static double P(List<double> l, double p) { if (l.Count == 0) return 0; var c = new List<double>(l); c.Sort(); return c[(int)((c.Count - 1) * p)]; }
}
