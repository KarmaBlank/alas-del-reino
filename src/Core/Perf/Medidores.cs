#nullable disable
namespace Worldloom.Core.Perf;

/// <summary>El registro de memoria (`ALAS_MEMLOG=1`): una línea por minuto.</summary>
public static class MemLog
{
    public static bool Enabled = DartPlatform.Environment["ALAS_MEMLOG"] == "1";

    /// <summary>Lo subido a la placa desde cada lugar: (veces, bytes).</summary>
    public static readonly DartMap<string, (long, long)> Uploads = new();
    static readonly Dictionary<string, System.Func<long>> _sizes = [];
    static readonly string _file = DartPlatform.Environment["ALAS_MEMLOG_FILE"] ?? "memlog.txt";
    static double _t, _minuteAt, _worst;
    static long _frames, _slow;

    public static void Upload(string site, long vertices, long indices, long vertexBytes = 72)
    {
        if (!Enabled) return;
        lock (Uploads)
        {
            var (n, bytes) = Uploads.Get(site) ?? (0, 0);
            Uploads[site] = (n + 1, bytes + vertices * vertexBytes + indices * 4);
        }
    }

    public static void Size(string name, System.Func<long> count) { if (Enabled) _sizes[name] = count; }

    public static long PrivateBytes()
    {
        using var p = System.Diagnostics.Process.GetCurrentProcess();
        return p.PrivateMemorySize64;
    }

    public static DartList<string> WindowsBreakdown() => new();

    static string Mb(long b) => $"{b >> 20}";

    public static void Stage(string name) { if (Enabled) Write($"etapa={name} privada={Mb(PrivateBytes())}MB {SizesLine()}"); }

    public static string SizesLine()
    {
        var s = new List<string>();
        foreach (var (k, f) in _sizes)
        {
            try { s.Add($"{k}={f()}"); } catch { s.Add($"{k}=?"); }
        }
        return string.Join(' ', s);
    }

    static void Write(string line) => System.IO.File.AppendAllText(_file, line + "\n");

    public static void Frame(double dt)
    {
        if (!Enabled) return;
        _t += dt;
        _frames++;
        if (dt > 0.05) _slow++;
        if (dt > _worst) _worst = dt;
        var span = _t - _minuteAt;
        if (span < 60) return;
        _minuteAt = _t;
        var up = new List<string>();
        lock (Uploads) foreach (var (k, (n, bytes)) in Uploads) up.Add($"{k}={n}/{Mb(bytes)}MB");
        Write(System.FormattableString.Invariant(
            $"min={_t / 60:F1} privada={Mb(PrivateBytes())}MB csharp={Mb(System.GC.GetTotalMemory(false))}MB fps={_frames / span:F1} cuadros={_frames} >50ms={_slow} peor={_worst * 1000:F0}ms | subidas {string.Join(' ', up)} | cachés {SizesLine()}"));
        (_frames, _slow, _worst) = (0, 0, 0);
    }
}

/// <summary>
/// Vigila que el hilo del juego no se quede parado: cada 50 ms le pide que
/// conteste, y anota lo que tarda más de 300 ms.
/// </summary>
public static class StallWatch
{
    static bool _on;
    public static Task Start(string path)
    {
        var loop = System.Threading.SynchronizationContext.Current;
        if (_on || loop == null) return Task.CompletedTask;
        _on = true;
        new System.Threading.Thread(() =>
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            using var answered = new System.Threading.AutoResetEvent(false);
            while (true)
            {
                var from = clock.ElapsedMilliseconds;
                var gc = System.GC.GetTotalPauseDuration();
                loop.Post(_ => answered.Set(), null);
                answered.WaitOne();
                var wall = clock.ElapsedMilliseconds - from;
                if (wall > 300)
                    System.IO.File.AppendAllText(path, System.FormattableString.Invariant(
                        $"t={clock.Elapsed.TotalMinutes:F2}min parado={wall}ms recolector={(System.GC.GetTotalPauseDuration() - gc).TotalMilliseconds:F0}ms\n"));
                System.Threading.Thread.Sleep(50);
            }
        })
        { IsBackground = true, Name = "vigía" }.Start();
        return Task.CompletedTask;
    }
}

/// <summary>Las paradas del recolector de memoria, cada [period] (`gc_vm.txt`).</summary>
public static class VmProbe
{
    public static Task Start(string dir, DartDuration period = null)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var (pause, bytes) = (System.GC.GetTotalPauseDuration(), System.GC.GetTotalAllocatedBytes());
        DartTimer.Periodic(period ?? new DartDuration(seconds: 30), _ =>
        {
            var (p, b) = (System.GC.GetTotalPauseDuration(), System.GC.GetTotalAllocatedBytes());
            System.IO.File.AppendAllText(System.IO.Path.Combine(dir, "gc_vm.txt"), System.FormattableString.Invariant(
                $"t={clock.Elapsed.TotalMinutes:F2}min parado={(p - pause).TotalMilliseconds:F0}ms pedido={(b - bytes) >> 20}MB viejas={System.GC.CollectionCount(2)}\n"));
            (pause, bytes) = (p, b);
        });
        return Task.CompletedTask;
    }
}

/// <summary>En Dart medía cada tarea; aquí lo lento lo anota [StallWatch].</summary>
public static class SlowZone
{
    public const long LimitMs = 150;
    public static R Run<R>(System.Func<R> body) => body();
    public static void Run(System.Action body) => body();
}
