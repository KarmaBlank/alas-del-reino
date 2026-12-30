// Traducido de features/worlds/presentation/world_switch_probe.dart.
#nullable disable
namespace Worldloom.Features.Worlds.Presentation;


/// <summary>
/// `--prueba-mundos &lt;carpeta&gt;` (`mundos.md` §8.6): crea dos mundos y va y
/// viene entre ellos y el de arranque sin cerrar el juego. En cada cambio
/// anota cuánto tardó, el peor cuadro de la carga, los FPS del mundo ya
/// cargado y la memoria privada; las fotos las saca un script de afuera
/// cuando cambia `estado.txt`. Escribe `prueba_mundos.txt` y se cierra.
/// </summary>
public static partial class WorldSwitchProbe
{
    public static string Dir;
    /// <summary>Las semillas fijas de los dos mundos de la prueba.</summary>
    public static readonly (long, long) Seeds = (918273L, 55501L);
    /// <summary>Cuántos cambios hace (A, B, arranque, A, B, arranque).</summary>
    public const long Switches = 6;
    public static readonly DartStringBuffer _log = new DartStringBuffer();
    public static readonly DartList<string> _order = new DartList<string>();
    public static readonly DartList<long> _privateMb = new DartList<long>();
    /// <summary>
    /// La memoria privada de cada visita a cada mundo después de un cambio
    /// (id → MB): se compara cada mundo consigo mismo, porque cada semilla
    /// pesa distinto.
    /// </summary>
    public static readonly DartMap<string, DartList<long>> _byWorld = new DartMap<string, DartList<long>>();
    public static readonly DartStopwatch _switchWatch = new DartStopwatch();
    public static long _done = 0;
    public static double _loadWorstMs = 0.0;
    public static double _allLoadWorstMs = 0.0;
    public static double _worstFpsAvg = 1e9;
    public static double _worstFrameMs = 0.0;
    public static bool _seedsOk = true;
    public static long _settled = 0;

    public static string _sep
    {
        get => DartPlatform.PathSeparator;
    }

    public static void _state(string s)
    {
        try
        {
            new DartFile($"{D.S(Dir)}{_sep}estado.txt").WriteAsStringSync(s);
        }
        catch (System.Exception _)
        {
        }
    }

    public static void _line(string s)
    {
        _log.Writeln(s);
        try
        {
            new DartFile($"{D.S(Dir)}{_sep}prueba_mundos.txt").WriteAsStringSync($"{D.S(_log)}");
        }
        catch (System.Exception _)
        {
        }
    }

    public static Task _wait(double s)
    {
        return DartFuture.Delayed(new DartDuration(milliseconds: D.Round((s * 1000L))));
    }

    public static long _mb(long b)
    {
        return D.Round(((double)b / (D.Shl(1L, 20))));
    }

    /// <summary>Los cuadros de [seconds] s: (FPS media, peor ms).</summary>
    public static async Task<(double, double)> _frames(double seconds)
    {
        DartList<long> stamps = new DartList<long>();
        void onTimings(DartList<FrameTiming> t)
        {
            foreach (var f in t)
            {
                stamps.Add(f.TimestampInMicroseconds(FramePhase.VsyncStart));
            }
        }
        SchedulerBinding.Instance.AddTimingsCallback(onTimings);
        var until = DartDateTime.Now().Add(new DartDuration(milliseconds: D.Round((seconds * 1000L))));
        // Pedir cuadros todo el rato: el juego dibuja siempre, pero por las
        // dudas.
        while (DartDateTime.Now().IsBefore(until))
        {
            SchedulerBinding.Instance.ScheduleFrame();
            await SchedulerBinding.Instance.EndOfFrame;
        }
        SchedulerBinding.Instance.RemoveTimingsCallback(onTimings);
        stamps.Sort();
        if (stamps.Length < 2)
        {
            return (0.0, 0.0);
        }
        double worst = 0.0;
        for (long i = 1; i < stamps.Length; i++)
        {
            double ms = (double)(stamps[i] - stamps[i - 1]) / 1000;
            if (ms > worst)
            {
                worst = ms;
            }
        }
        double span = (D.L(stamps.Last) - D.L(stamps.First)) / 1e6;
        return ((stamps.Length - 1) / span, worst);
    }

    /// <summary>Lo llama cada página del juego al terminar de cargar.</summary>
    public static async Task PageReady(WorldGame game)
    {
        if (Dir is null)
        {
            return;
        }
        if (Worlds.Switches == 0)
        {
            _line($"Prueba de mundos (mundos.md §8.6), {D.S(DartDateTime.Now())}");
            _line(($"Arranque en «{Worlds.Current.Name}» (semilla " + $"{Worlds.Current.Seed}), carpeta {D.S(SavePaths.World)}"));
            var a = Worlds.Create("Prueba A", Seeds.Item1);
            var b = Worlds.Create("Prueba B", Seeds.Item2);
            var o1_ = _order;
            o1_.Clear();
            o1_.AddAll(DartList<string>.Of(new string[] { a.Id, b.Id, Worlds.Current.Id, a.Id, b.Id, Worlds.Current.Id }));
        }
        else
        {
            long took = _switchWatch.ElapsedMilliseconds;
            _switchWatch.Stop();
            _line(($"  listo en {D.ToStringAsFixed(((double)took / 1000), 1L)} s; peor cuadro de " + $"la carga {D.ToStringAsFixed(_loadWorstMs, 0L)} ms"));
        }
        bool seedOk = (game.Config is { } t2_ ? ((long?)t2_.Seed) : default(long?)) == Worlds.Current.Seed;
        if (!seedOk)
        {
            _seedsOk = false;
        }
        _line(($"Mundo «{Worlds.Current.Name}»: semilla del planeta " + $"{D.S((game.Config is { } t3_ ? ((long?)t3_.Seed) : default(long?)))} ({(seedOk ? "bien" : "MAL")}), " + $"guarda en {D.S(SavePaths.World)}"));
        // Que se acomode (pasto, piedras y sombras alrededor) antes de medir.
        await _wait(10.0);
        var (fps, worst) = await _frames(5.0);
        if (fps < _worstFpsAvg)
        {
            _worstFpsAvg = fps;
        }
        if (worst > _worstFrameMs)
        {
            _worstFrameMs = worst;
        }
        long priv = _mb(MemLog.PrivateBytes());
        _privateMb.Add(priv);
        if (Worlds.Switches > 0)
        {
            (_byWorld[Worlds.Current.Id] ??= new DartList<long>()).Add(priv);
        }
        _line(($"  FPS {D.ToStringAsFixed(fps, 1L)}, peor cuadro " + $"{D.ToStringAsFixed(worst, 1L)} ms; memoria privada {priv} MB " + $"(rss {_mb(DartProcessInfo.CurrentRss)} MB)"));
        _state($"mundo_{Worlds.Switches}");
        await _wait(1.5);
        _settled++;
        if (_done >= Switches)
        {
            _finish();
            return;
        }
        var next = _order[_done];
        _done++;
        var name = (Worlds.List.ById(next) is { } t4_ ? t4_.Name : default(string)) ?? next;
        _line("");
        _line($"Cambio {_done}: de «{Worlds.Current.Name}» a «{name}»");
        _loadWorstMs = 0.0;
        long last = 0;
        void onTimings(DartList<FrameTiming> t)
        {
            foreach (var f in t)
            {
                long at = f.TimestampInMicroseconds(FramePhase.VsyncStart);
                if (last != 0)
                {
                    double ms = (double)(at - last) / 1000;
                    if (ms > _loadWorstMs)
                    {
                        _loadWorstMs = ms;
                    }
                }
                last = at;
            }
        }
        SchedulerBinding.Instance.AddTimingsCallback(onTimings);
        void stopWhenFaded()
        {
            if (((string)(object)NativeLoading.Overlay.Value) is not null)
            {
                return;
            }
            NativeLoading.Overlay.RemoveListener(stopWhenFaded);
            SchedulerBinding.Instance.RemoveTimingsCallback(onTimings);
            if (_loadWorstMs > _allLoadWorstMs)
            {
                _allLoadWorstMs = _loadWorstMs;
            }
        }
        var o5_ = _switchWatch;
        o5_.Reset();
        o5_.Start();
        D.Unawaited(Worlds.Open(next));
        NativeLoading.Overlay.AddListener(stopWhenFaded);
        // La foto de la carga, a mitad de camino.
        await _wait(1.2);
        _state($"carga_{_done}");
    }

    public static void _finish()
    {
        long last = D.L(_privateMb.Last);
        long mid = (_privateMb.Length > 3) ? _privateMb[3] : last;
        // Lo que creció cada mundo de su primera a su última visita tras un
        // cambio (la del arranque no cuenta: todavía no llenó las cachés).
        long growth = 0;
        DartList<string> perWorld = new DartList<string>();
        foreach (var it6_ in _byWorld.Entries)
        {
            var key = it6_.Key;
            var value = it6_.Value;
            if (value.Length < 2)
            {
                continue;
            }
            long g = D.L(value.Last) - D.L(value.First);
            if (g > growth)
            {
                growth = g;
            }
            perWorld.Add($"{((Worlds.List.ById(key) is { } t7_ ? t7_.Name : default(string)) ?? key)}: {value.Join(" → ")}");
        }
        _line("");
        _line("Resumen");
        _line($"  memoria privada por mundo cargado (MB): {_privateMb.Join(", ")}");
        _line(($"  antes de los cambios: {D.L(_privateMb.First)} MB; tras 3 cambios: " + $"{mid} MB; tras 6: {last} MB"));
        _line($"  cada mundo, visita tras visita (MB): {perWorld.Join("; ")}");
        _line(($"  lo más que creció un mundo entre visitas: {growth} MB " + "(límite 150 MB)"));
        _line(($"  peor FPS media {D.ToStringAsFixed(_worstFpsAvg, 1L)}; peor cuadro " + $"jugando {D.ToStringAsFixed(_worstFrameMs, 1L)} ms; peor cuadro de carga " + $"{D.ToStringAsFixed(_allLoadWorstMs, 0L)} ms"));
        bool ok = _seedsOk && growth <= 150 && (_settled == (Switches + 1));
        _line(($"  semillas {(_seedsOk ? "bien" : "MAL")}; resultado: " + $"{(ok ? "PASA" : "NO PASA")}"));
        _state("fin");
        new DartTimer(new DartDuration(seconds: 2L), () => { D.Exit(0L); });
    }
}
