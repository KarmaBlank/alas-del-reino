// Traducido de features/world/presentation/perf_probe.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// `--prueba-rendimiento &lt;carpeta&gt; [--minutos N]` (`rendimiento.md` §9.3):
/// juega sola en el arenero (quieta, caminando, con el hacha, el pico y el
/// martillo, de día y de noche) y cada 30 s anota los FPS, el cuadro p95 y
/// el peor, la memoria privada y lo que crece (las cachés de [MemLog]).
/// Al final escribe el veredicto en `prueba_rendimiento.txt` y se cierra:
/// código 0 si pasa, 1 si el promedio baja de [minFps] o la memoria crece
/// sin techo.
/// </summary>
public static partial class PerfProbe
{
    public static string Dir;
    /// <summary>Minutos que juega (`--minutos`).</summary>
    public static double Minutes = 12.0;
    /// <summary>El promedio mínimo (después del primer minuto).</summary>
    public const double MinFps = 58.0;
    /// <summary>
    /// Lo que puede subir la memoria privada entre el segundo y el último
    /// tercio de la corrida (MB) sin que cuente como «sin techo».
    /// </summary>
    public const long MaxGrowthMb = 150;
    /// <summary>Segundos de cada fase.</summary>
    public static readonly double PhaseSec = DartDouble.TryParse(DartPlatform.Environment["ALAS_FASE_S"] ?? "") ?? 40.0;
    /// <summary>Lo que se acomoda al empezar y no cuenta (s).</summary>
    public static readonly double _warm = (DartPlatform.Environment["ALAS_FASE_S"] is null) ? (double)(60L) : (double)(PhaseSec);
    /// <summary>Cada parte de la lógica y del render por fase: suma, peor y cuántas.</summary>
    public static readonly DartMap<string, DartMap<string, DartList<double>>> _phaseLaps = new DartMap<string, DartMap<string, DartList<double>>>();
    public static readonly DartList<string> _phases = D.Build(new DartList<string>(), l1_ =>
    {
        if (DartPlatform.Environment["ALAS_FASE"] is var s2_ && s2_ is { } t3_ && t3_ is var only)
        {
            l1_.AddAll(DartString.Split(only, ","));
        }
        else
        {
            l1_.AddAll(DartList<string>.Of(new string[] { "quieto", "caminar", "hacha", "pico", "martillo" }));
        }
    });
    public static readonly DartStringBuffer _log = new DartStringBuffer();
    public static readonly DartStringBuffer _hitchLines = new DartStringBuffer();
    // ── CPU por fase (`rendimiento.md` §10, etapa 0) ────────────────────
    public static readonly DartMap<string, DartList<DartList<double>>> _phaseMs = new DartMap<string, DartList<DartList<double>>>();
    /// <summary>
    /// `ALAS_CUADROS=1`: todas las partes de cada cuadro, a `cuadros.csv`, para
    /// ver qué tienen en común los lentos (`rendimiento.md` §10.21).
    /// </summary>
    public static readonly DartList<DartMap<string, double>> _rows = new DartList<DartMap<string, double>>();
    public static readonly DartStopwatch _gapWatch = new DartStopwatch();
    public static double _branchClock = 0.0;
    public static double _t = 0.0;
    public static double _useAt = 0.0;
    public static double _treeAt = 0.0;
    public static long _phase = -1;
    public static double _distStep = -1.0;
    public static long _winFrames = 0;
    public static long _winBuild = 0;
    public static long _winRaster = 0;
    public static string _winTag;
    public static DartDateTime _winStart = DartDateTime.Now();
    public static Node _hidden;
    /// <summary>Los tramos de la fase quieta (segundos desde que empieza).</summary>
    public static readonly DartList<(double, string)> _sweep = DartList<(double, string)>.Unmodifiable(new (double, string)[]
    {
        (6.0, "base"),
        (12.0, "sin-scenery"),
        (18.0, "base"),
        (24.0, "sin-grass-v2"),
        (30.0, "base"),
        (36.0, (string)(null)),
    });
    /// <summary>El árbol que está talando (fase «hacha») y hacia dónde lo mira.</summary>
    public static ResourceNode _tree;
    public static Vector3 _toward;
    public static long Felled = 0;

    /// <summary>
    /// Tick, render y dibujos de un cuadro, a la fase en curso. Los primeros
    /// 5 s de cada fase no cuentan (el cambio de herramienta y de sitio).
    /// </summary>
    public static void _phaseSample(DartMap<string, double> l, double dt, double hour)
    {
        if (_t < _warm || (D.Mod(_t, PhaseSec)) < 5L)
        {
            return;
        }
        double? t = l.Get("tick");
        double? r = l.Get("render");
        if ((t is null) || (r is null))
        {
            return;
        }
        if (WorldGame.LapPasses)
        {
            _rows.Add(D.Build(new DartMap<string, double>(), l4_ =>
            {
                l4_.AddAll(l);
                l4_["hueco"] = (double)_gapWatch.ElapsedMicroseconds / 1000;
                l4_["#limpieza"] = YoungHeap.Swept() ? 1.0 : 0.0;
            }));
            var o5_ = _gapWatch;
            o5_.Reset();
            o5_.Start();
        }
        bool night = hour < 6L || hour > 19L;
        var v = (_phaseMs[$"{(night ? "noche" : "día")} {_phases[D.Mod(_phase, _phases.Length)]}"] ??= DartList<DartList<double>>.Of(new DartList<double>[]
        {
            new DartList<double>(),
            new DartList<double>(),
            new DartList<double>(),
            new DartList<double>(),
        }));
        var laps = (_phaseLaps[_phases[D.Mod(_phase, _phases.Length)]] ??= new DartMap<string, DartList<double>>());
        l.ForEach((string k, double x) =>
        {
            var s = (laps[k] ??= DartList<double>.Of(new double[] { 0.0, 0.0, 0.0 }));
            s[0] += x;
            s[1] = System.Math.Max(s[1], x);
            s[2]++;
        });
        v[0].Add(t.Value);
        v[1].Add(r.Value);
        v[2].Add(l.Get("#draws") ?? 0.0);
        v[3].Add(dt * 1000L);
    }

    public static void _writeRows()
    {
        if (_rows.IsEmpty)
        {
            return;
        }
        var keys = D.Build(new DartSet<string>(), l6_ =>
        {
            foreach (var r in _rows)
            {
                l6_.AddAll(r.Keys);
            }
        }).ToList();
        keys.Sort();
        var @out = new DartStringBuffer(keys.Join(";"));
        @out.Writeln();
        foreach (var r in _rows)
        {
            @out.Writeln(D.Build(new DartList<string>(), l7_ =>
            {
                foreach (var k in keys)
                {
                    l7_.Add(D.ToStringAsFixed((r.Get(k) ?? 0.0), 3L));
                }
            }).Join(";"));
        }
        new DartFile($"{D.S(Dir)}{_sep}cuadros.csv").WriteAsStringSync($"{D.S(@out)}");
    }

    public static void _writePhases()
    {
        _writeRows();
        if ((BranchCost.Instance is { } t10_ ? t10_.ToJson() : default(DartMap<string, DartMap<string, double>>)) is var s8_ && s8_ is { } t9_ && t9_ is var cost)
        {
            new DartFile($"{D.S(Dir)}{_sep}ramas.json").WriteAsStringSync($"{D.S(cost)}");
        }
        var @out = new DartStringBuffer("fase;cuadros;tick_m;tick95;render_m;render95;suma95;draws;hueco95\n");
        double mean(DartList<double> v)
        {
            return v.Reduce((double a, double b) => a + b) / v.Length;
        }
        double p95(DartList<double> v)
        {
            return (D.Also(D.Build(new DartList<double>(), l12_ =>
            {
                l12_.AddAll(v);
            }), o11_ => { o11_.Sort(); }))[D.Clamp(D.Floor((v.Length * 0.95)), 0L, v.Length - 1)];
        }
        foreach (var e in _phaseMs.Entries)
        {
            var r13_ = ((DartList<DartList<double>>)(object)e.Value);
            var t = r13_[0];
            var r = r13_[1];
            var d = r13_[2];
            var g = r13_[3];
            var sum = D.Build(new DartList<double>(), l14_ =>
            {
                for (long i = 0; i < t.Length; i++)
                {
                    l14_.Add(t[i] + r[i]);
                }
            });
            @out.Writeln(D.Build(new DartList<object>(), l15_ =>
            {
                l15_.Add(((string)(object)e.Key));
                l15_.Add(t.Length);
                foreach (double x in DartList<double>.Of(new double[] { mean(t), p95(t), mean(r), p95(r), p95(sum), mean(d), p95(g) }))
                {
                    l15_.Add(D.ToStringAsFixed(x, 2L));
                }
            }).Join(";"));
        }
        var parts = new DartStringBuffer("fase;parte;media;peor\n");
        foreach (var e in _phaseLaps.Entries)
        {
            var rows = ((DartMap<string, DartList<double>>)(object)e.Value).Entries.ToList();
            rows.Sort((DartMapEntry<string, DartList<double>> a, DartMapEntry<string, DartList<double>> b) => D.Compare(((DartList<double>)(object)b.Value)[0], ((DartList<double>)(object)a.Value)[0]));
            foreach (var r in rows)
            {
                parts.Writeln(($"{((string)(object)e.Key)};{((string)(object)r.Key)};" + $"{D.ToStringAsFixed((((DartList<double>)(object)r.Value)[0] / ((DartList<double>)(object)r.Value)[2]), 3L)};" + $"{D.ToStringAsFixed(((DartList<double>)(object)r.Value)[1], 2L)}"));
            }
        }
        new DartFile($"{D.S(Dir)}{_sep}secciones.txt").WriteAsStringSync(D.Build(new DartList<string>(), l16_ =>
        {
            foreach (var e in DigController.Tally.Entries)
            {
                l16_.Add($"{((string)(object)e.Key)}: {D.L(e.Value)}");
            }
        }).Join("\n"));
        new DartFile($"{D.S(Dir)}{_sep}partes.csv").WriteAsStringSync($"{D.S(parts)}");
        new DartFile($"{D.S(Dir)}{_sep}fases.csv").WriteAsStringSync($"{D.S(@out)}");
    }

    public static void _nodesLine(WorldGame game)
    {
        var c = new NodeCensus();
        c.Step(game.Scene);
        SchedulerBinding.Instance.AddPostFrameCallback((DartDuration _1) =>
        {
            var n = c.Step(game.Scene);
            if (n is null)
            {
                return;
            }
            var rows = n.Entries.ToList();
            rows.Sort((DartMapEntry<string, DartMap<string, long>> a, DartMapEntry<string, DartMap<string, long>> b) => D.Compare((((DartMap<string, long>)(object)b.Value).Get("nodos") ?? 0), ((DartMap<string, long>)(object)a.Value).Get("nodos") ?? 0));
            var sent = (InstancedMeshComponent.Uploads ??= new DartMap<string, long>());
            var most = sent.Entries.ToList();
            most.Sort((DartMapEntry<string, long> a, DartMapEntry<string, long> b) => D.Compare(D.L(b.Value), D.L(a.Value)));
            new DartFile($"{D.S(Dir)}{_sep}subidas.txt").WriteAsStringSync(($"fase={_phases[D.Mod(System.Math.Max(0L, _phase), _phases.Length)]}\n" + $"{most.Take(60L).Map((System.Func<DartMapEntry<string, long>, string>)((DartMapEntry<string, long> e) => $"{D.L(e.Value)} {((string)(object)e.Key)}")).Join("\n")}\n"), mode: DartFileMode.Append);
            sent.Clear();
            new DartFile($"{D.S(Dir)}{_sep}nodos.txt").WriteAsStringSync(($"fase={_phases[D.Mod(System.Math.Max(0L, _phase), _phases.Length)]} " + $"{(rows.Map((System.Func<DartMapEntry<string, DartMap<string, long>>, string>)((DartMapEntry<string, DartMap<string, long>> e) => $"{((string)(object)e.Key)}:{D.S(((DartMap<string, long>)(object)e.Value))}")).Join(" "))}\n"), mode: DartFileMode.Append);
        });
    }

    public static string _sep
    {
        get => DartPlatform.PathSeparator;
    }

    public static void _line(string s)
    {
        _log.Writeln(s);
        try
        {
            new DartFile($"{D.S(Dir)}{_sep}prueba_rendimiento.txt").WriteAsStringSync($"{D.S(_log)}");
        }
        catch (System.Exception _)
        {
        }
    }

    // ── Desglose del costo por rama (`rendimiento.md` §9.8) ─────────────
    // `ALAS_DESGLOSE=1`: cada 30 s, una captura del grafo de render (draws,
    // triángulos y CPU por pase y por rama) en `desglose.txt`; y en cada
    // fase quieta, la vegetación y el pasto se esconden 6 s cada uno entre
    // tramos de base, anotando la hora de cada tramo en `tramos.txt` (para
    // cruzarla con el uso de la GPU que anota nvidia-smi afuera).
    // ── Distancia de dibujado (§9.8, etapa C) ───────────────────────────
    // `ALAS_AB_DIST=1`: cada vuelta entera usa una distancia (Media, Corta,
    // Larga, …) para medir su costo en la misma partida. En cada fase
    // quieta, la misma vista con Media, Corta, Larga y otra vez Media
    // (`distancia.txt` anota la de cada muestra).
    public static bool _distAb
    {
        get => DartPlatform.Environment["ALAS_AB_DIST"] == "1";
    }

    public static DrawDistance _cycleDistance
    {
        get => DartList<DrawDistance>.Unmodifiable(new DrawDistance[]
        {
            DrawDistance.Medium,
            DrawDistance.Short,
            DrawDistance.Long,
        })[D.Mod((D.DivInt(System.Math.Max(0L, _phase), _phases.Length)), 3)];
    }

    public static void _distanceStep(string name)
    {
        double local = _t - _phase * PhaseSec;
        long cycle = D.DivInt(_phase, _phases.Length);
        if (local < _distStep)
        {
            _distStep = -1.0;
        }
        void at(double s, System.Action f)
        {
            if (local >= s && _distStep < s)
            {
                f();
            }
        }
        if (name != "quieto")
        {
            DrawDistance.Current = _cycleDistance;
        }
        else
        {
            at(0.0, () => { DrawDistance.Current = DrawDistance.Medium; });
            at(4.0, () => { _photo($"d{cycle}_1media"); });
            at(4.2, () => { DrawDistance.Current = DrawDistance.Short; });
            at(6.0, () => { _photo($"d{cycle}_2corta"); });
            at(6.2, () => { DrawDistance.Current = DrawDistance.Long; });
            at(8.0, () => { _photo($"d{cycle}_3larga"); });
            at(8.2, () => { DrawDistance.Current = DrawDistance.Medium; });
            at(10.0, () => { _photo($"d{cycle}_4media"); });
            at(10.2, () => { DrawDistance.Current = _cycleDistance; });
        }
        _distStep = local;
    }

    /// <summary>
    /// Pide una foto de la ventana (la saca un script de afuera al ver el
    /// archivo `&lt;nombre&gt;.pedir`).
    /// </summary>
    public static void _photo(string name)
    {
        var d = Dir;
        if (d is not null)
        {
            new DartFile($"{d}{_sep}{name}.pedir").WriteAsStringSync("");
        }
    }

    public static bool _breakdownOn
    {
        get => DartPlatform.Environment["ALAS_DESGLOSE"] == "1";
    }

    public static void _hideSweep(WorldGame game)
    {
        double local = _t - _phase * PhaseSec;
        string tag = default;
        bool started = false;
        foreach (var it17_ in _sweep)
        {
            double at = it17_.Item1;
            var name = it17_.Item2;
            if (local >= at)
            {
                tag = name;
                started = true;
            }
        }
        if ((!started) || (tag == _winTag))
        {
            return;
        }
        _closeWindow();
        if (_hidden is { } t18_) t18_.Visible = true;
        _hidden = null;
        _winTag = tag;
        if (tag is null)
        {
            return;
        }
        if (DartString.StartsWith(tag, "sin-"))
        {
            var branch = DartString.Substring(tag, 4L);
            foreach (var n in game.Scene.Root.Children)
            {
                if (n.Name == branch)
                {
                    n.Visible = false;
                    _hidden = n;
                    break;
                }
            }
        }
        _winFrames = _winBuild = _winRaster = 0L;
        _winStart = DartDateTime.Now();
    }

    public static void _closeWindow()
    {
        var tag = _winTag;
        var d = Dir;
        if ((tag is null) || (d is null) || (_winFrames == 0))
        {
            return;
        }
        // Se descarta el primer medio segundo (el cambio recién hecho).
        new DartFile($"{d}{_sep}tramos.txt").WriteAsStringSync(($"{_winStart.ToIso8601String()} {DartDateTime.Now().ToIso8601String()} " + $"fase={D.DivInt(_phase, _phases.Length)} tramo={tag} cuadros={_winFrames} " + $"buildUs={D.DivInt(_winBuild, _winFrames)} rasterUs={D.DivInt(_winRaster, _winFrames)}\n"), mode: DartFileMode.Append);
    }

    public static async Task _captureBreakdown(WorldGame game, DartStopwatch watch)
    {
        var d = Dir;
        if ((d is null) || (_hidden is not null))
        {
            return;
        }
        try
        {
            Scene.DebugAllowRenderGraphCapture = true;
            var r = await game.Scene.CaptureRenderGraph(request: new RenderGraphCaptureRequest(captureImages: false));
            // Por rama: draws y triángulos de color (opaco + translúcido) y de
            // sombra/profundidad.
            var by = new DartMap<string, DartList<long>>();
            DartList<string> passes = new DartList<string>();
            DartList<(long, string)> top = new DartList<(long, string)>();
            foreach (var p in r.Passes)
            {
                passes.Add($"{p.Name}:{D.S((double)D.Round(((double)p.CpuMicros / 100)) / 10)}");
                foreach (var dr in p.Draws)
                {
                    var parts = DartString.Split((dr.NodePath ?? "-"), "/");
                    string branch = (parts.Length > 1) ? parts[1] : parts[0];
                    // 0 color (opaco + translúcido), 1 sombra, 2 profundidad previa.
                    long k = ((long)(dr.Phase switch
                    {
                        var c19_ when (c19_ == DrawPhase.Opaque || c19_ == DrawPhase.Translucent) => 0L,
                        var c20_ when c20_ == DrawPhase.Shadow => 1L,
                        _ => 2L,
                    }));
                    long tris = (D.DivInt(dr.VertexCount, 3)) * System.Math.Max(1L, dr.InstanceCount);
                    var v = by.PutIfAbsent(branch, () => DartList<long>.Filled(6L, 0L));
                    v[k * 2]++;
                    v[k * 2 + 1] += tris;
                    top.Add((tris, ($"{dr.Phase.EnumName}:{D.S(dr.NodePath)}" + $" v={dr.VertexCount} i={dr.InstanceCount}")));
                }
            }
            var rows = by.Entries.ToList();
            rows.Sort((DartMapEntry<string, DartList<long>> a, DartMapEntry<string, DartList<long>> b) => D.Compare((((DartList<long>)(object)b.Value)[1] + ((DartList<long>)(object)b.Value)[3] + ((DartList<long>)(object)b.Value)[5]), ((DartList<long>)(object)a.Value)[1] + ((DartList<long>)(object)a.Value)[3] + ((DartList<long>)(object)a.Value)[5]));
            top.Sort(((long, string) a, (long, string) b) => D.Compare(b.Item1, a.Item1));
            new DartFile($"{d}{_sep}desglose.txt").WriteAsStringSync(($"t={D.ToStringAsFixed(((double)watch.ElapsedMilliseconds / 60000), 1L)}min " + $"fase={_phases[D.Mod(System.Math.Max(0L, _phase), _phases.Length)]} " + $"pases[ms] {passes.Join(" ")} | ramas[draws/tris color, sombra, " + $"profundidad] {(rows.Map((System.Func<DartMapEntry<string, DartList<long>>, string>)((DartMapEntry<string, DartList<long>> e) => ($"{((string)(object)e.Key)}:{((DartList<long>)(object)e.Value)[0]}/{((DartList<long>)(object)e.Value)[1]}," + $"{((DartList<long>)(object)e.Value)[2]}/{((DartList<long>)(object)e.Value)[3]},{((DartList<long>)(object)e.Value)[4]}/{((DartList<long>)(object)e.Value)[5]}"))).Join(" "))}" + $" | instancias {((SceneryRenderer.Current is { } t22_ ? t22_.DebugLayers.Map((System.Func<InstanceLayer, string>)((InstanceLayer l) => l.DebugInstances)).Join(" ") : default(string)) ?? "-")}" + $" | mayores {top.Take(12L).Map((System.Func<(long, string), string>)(((long, string) e) => $"{e.Item1}={e.Item2}")).Join(" ; ")}\n"), mode: DartFileMode.Append);
        }
        catch (System.Exception e)
        {
            new DartFile($"{d}{_sep}desglose.txt").WriteAsStringSync($"error {D.S(e)}\n", mode: DartFileMode.Append);
        }
    }

    /// <summary>Lo llama la página del juego al terminar de cargar.</summary>
    public static async Task PageReady(WorldGame game)
    {
        if (Dir is null)
        {
            return;
        }
        new DartDirectory(Dir).CreateSync(recursive: true);
        WorldGame.LapPasses = DartPlatform.Environment["ALAS_CUADROS"] == "1";
        _line($"Prueba de rendimiento (rendimiento.md §9.3), {D.S(DartDateTime.Now())}");
        _line(($"{D.S(Minutes)} min; fases de {D.ToStringAsFixed(PhaseSec, 0L)} s: " + $"{_phases.Join(", ")}; cada vuelta, +3 h de reloj"));
        // Que se acomode antes de jugar.
        await DartFuture.Delayed(new DartDuration(seconds: 10L));
        // Tick + render de flutter_scene por cuadro (acumulado), para
        // compararlo con el build de Flutter (buildMs10): la diferencia es lo
        // de los widgets.
        double gameSum = 0.0;
        long gameFrames = 0;
        MemLog.Size("juegoMs10", () => (gameFrames == 0) ? 0L : D.Round(((gameSum / gameFrames) * 10L)));
        game.ScriptInput = (double dt) =>
        {
            var l = game.LastLaps;
            _phaseSample(l, dt, D.R(game.Hour.Value));
            // `ALAS_RAMAS` a pie: lo que cuesta cada rama (§10.8).
            _branchClock += dt;
            if (BranchCost.Instance is { } t23_) t23_.Frame(game.Scene, _branchClock, l.Get("render") ?? 0.0, l.Get("#draws") ?? 0.0);
            if (l.Get("tick") is var s24_ && s24_ is { } t25_ && t25_ is var t)
            {
                gameSum += t + (l.Get("render") ?? 0L);
                gameFrames++;
            }
            return _input(game, dt);
        };
        // Los tirones, con sus partes, a `tirones.txt`.
        var hitches = new DartFile($"{D.S(Dir)}{_sep}tirones.txt");
        var clock = new DartStopwatch();
        clock.Start();
        // Testigos del GC grande (§9.6.1): cada 100 ms un objeto que vive
        // 4 s (pasa a la generación vieja) y después se suelta. Solo los
        // junta un GC de la generación vieja: su finalizador dice cuándo.
        D.Unawaited(VmProbe.Start(Dir));
        // Cola de cada pool (acumulado): trabajos que esperaron más de 250 ms
        // y la peor espera. Si suben, los trozos cercanos tardan en salir
        // (`rendimiento.md` §9.6.2).
        MemLog.Size("distancia", () => D.Round((DrawDistance.Scale * 10L)));
        MemLog.Size("colaTrozos250", () => WorkerPool.Shared.WaitsOver250);
        MemLog.Size("colaTrozosPeorMs", () => WorkerPool.Shared.MaxWaitMs);
        MemLog.Size("colaLenta250", () => WorkerPool.Heavy.WaitsOver250);
        MemLog.Size("colaLentaPeorMs", () => WorkerPool.Heavy.MaxWaitMs);
        // Recorre todos los hilos de Windows 20 veces por segundo: gasta casi
        // un núcleo, así que solo se prende a pedido (`rendimiento.md` §10.13).
        if (DartPlatform.Environment["ALAS_VIGIA"] == "1")
        {
            D.Unawaited(StallWatch.Start($"{D.S(Dir)}{_sep}parado.txt"));
        }
        var gcFile = new DartFile($"{D.S(Dir)}{_sep}gc.txt");
        double gcLast = -1.0;
        long gcBatch = 0;
        var gcSeen = new DartFinalizer<long>((long _1) =>
        {
            double now = (double)clock.ElapsedMilliseconds / 1000;
            if (now - gcLast > 0.5 && gcBatch > 0)
            {
                try
                {
                    gcFile.WriteAsStringSync($"t={D.ToStringAsFixed((gcLast / 60L), 2L)}min testigos={gcBatch}\n", mode: DartFileMode.Append);
                }
                catch (System.Exception _2)
                {
                }
                gcBatch = 0L;
            }
            gcLast = now;
            gcBatch++;
        });
        DartList<object> witnesses = new DartList<object>();
        DartTimer.Periodic(new DartDuration(milliseconds: 100L), (DartTimer _1) =>
        {
            var w = new object();
            gcSeen.Attach(w, 0L);
            witnesses.Add(w);
            if (witnesses.Length > 40)
            {
                witnesses.RemoveAt(0L);
            }
        });
        WorldGame.HitchLog = (string line) =>
        {
            try
            {
                double now = (double)clock.ElapsedMilliseconds / 1000;
                // En memoria hasta el final: escribir al disco en cada cuadro lento
                // hacía otro (`rendimiento.md` §10.14).
                _hitchLines.Write(($"t={D.ToStringAsFixed(((double)clock.ElapsedMilliseconds / 60000), 2L)}min " + $"fase={_phases[D.Mod(System.Math.Max(0L, _phase), _phases.Length)]} {line} " + $"gcViejoHace={((gcLast < 0L) ? "-" : D.ToStringAsFixed((now - gcLast), 1L))}s\n"));
            }
            catch (System.Exception _)
            {
            }
        };
        // ¿El hilo de Dart estuvo parado? Un timer de 5 ms que se atrasa
        // dice que sí; si no se atrasa, el cuadro esperó al raster.
        var beat = new DartStopwatch();
        beat.Start();
        long beatLast = 0;
        DartTimer.Periodic(new DartDuration(milliseconds: 5L), (DartTimer _1) =>
        {
            long now = beat.ElapsedMilliseconds;
            if (now - beatLast > 200)
            {
                if (WorldGame.HitchLog is { } t26_) t26_($"dart parado={now - beatLast}ms");
            }
            beatLast = now;
        });
        // Acumulados desde el inicio (memlog.txt también lee estas cifras:
        // si se reiniciaran al leerlas, cada archivo vería la mitad).
        long slowBuild = 0;
        long slowRaster = 0;
        long slowWait = 0;
        MemLog.Size("lentosUI", () => slowBuild);
        MemLog.Size("lentosRaster", () => slowRaster);
        MemLog.Size("lentosEspera", () => slowWait);
        // Promedio del build de la UI y del raster (ms ×10) desde el inicio.
        // El build es el tick, el render de flutter_scene y los widgets:
        // restando tickMs10 y renderMs10 queda lo de los widgets.
        long buildSum = 0;
        long rasterSum = 0;
        long timedFrames = 0;
        MemLog.Size("buildMs10", () => (timedFrames == 0) ? 0L : D.Round((((double)buildSum / timedFrames) / 100L)));
        MemLog.Size("rasterMs10", () => (timedFrames == 0) ? 0L : D.Round((((double)rasterSum / timedFrames) / 100L)));
        FrameTiming prevTiming = default;
        DartList<long> stamps = new DartList<long>();
        void onTimings(DartList<FrameTiming> t)
        {
            foreach (var f in t)
            {
                var pf = prevTiming;
                prevTiming = f;
                if ((pf is not null) && f.TotalSpan.InMilliseconds > WorldGame.HitchOver * 1000L)
                {
                    long us(FrameTiming x, FramePhase p)
                    {
                        return x.TimestampInMicroseconds(p);
                    }
                    if (WorldGame.HitchLog is { } t27_) t27_(("fases " + $"rasterAnteriorTermina={D.Round(((double)(us(pf, FramePhase.RasterFinish) - us(f, FramePhase.VsyncStart)) / 1000))} " + $"buildEmpieza={D.Round(((double)(us(f, FramePhase.BuildStart) - us(f, FramePhase.VsyncStart)) / 1000))} " + $"rasterEmpieza={D.Round(((double)(us(f, FramePhase.RasterStart) - us(f, FramePhase.VsyncStart)) / 1000))} " + $"rasterAnterior={pf.RasterDuration.InMilliseconds}"));
                }
                stamps.Add(f.TimestampInMicroseconds(FramePhase.VsyncStart));
                // Cuadros que pasan de 16 ms, por la fase culpable (§9.6.2).
                if (f.BuildDuration.InMicroseconds > 16000)
                {
                    slowBuild++;
                }
                buildSum += f.BuildDuration.InMicroseconds;
                rasterSum += f.RasterDuration.InMicroseconds;
                _winFrames++;
                _winBuild += f.BuildDuration.InMicroseconds;
                _winRaster += f.RasterDuration.InMicroseconds;
                timedFrames++;
                if (f.RasterDuration.InMicroseconds > 16000)
                {
                    slowRaster++;
                }
                if (f.VsyncOverhead.InMicroseconds > 16000)
                {
                    slowWait++;
                }
                // Un cuadro lento según Flutter: cuánto fue del hilo de la UI
                // (build: el tick, el render de flutter_scene y lo de Dart) y
                // cuánto del de raster (el driver GL, las subidas a la GPU).
                if (f.TotalSpan.InMilliseconds > WorldGame.HitchOver * 1000L)
                {
                    if (WorldGame.HitchLog is { } t28_) t28_(($"flutter total={f.TotalSpan.InMilliseconds}ms " + $"build={f.BuildDuration.InMilliseconds} " + $"raster={f.RasterDuration.InMilliseconds} " + $"espera={f.VsyncOverhead.InMilliseconds}"));
                }
            }
        }
        SchedulerBinding.Instance.AddTimingsCallback(onTimings);
        DartList<(double, long)> windows = new DartList<(double, long)>();
        var watch = new DartStopwatch();
        watch.Start();
        long windowStart = 0;
        while (watch.ElapsedMilliseconds < Minutes * 60000L)
        {
            await DartFuture.Delayed(new DartDuration(seconds: 30L));
            var s = stamps.Sublist(windowStart);
            s.Sort();
            windowStart = stamps.Length;
            var gaps = D.Build(new DartList<double>(), l29_ =>
            {
                for (long i = 1; i < s.Length; i++)
                {
                    l29_.Add((double)(s[i] - s[i - 1]) / 1000);
                }
            });
            gaps.Sort();
            double span = (s.Length < 2) ? (double)(1L) : (double)((D.L(s.Last) - D.L(s.First)) / 1e6);
            double fps = (s.Length < 2) ? 0.0 : (s.Length - 1) / span;
            double p95 = gaps.IsEmpty ? (double)(0L) : (double)(gaps[D.Floor((gaps.Length * 0.95))]);
            double worst = gaps.IsEmpty ? (double)(0L) : (double)(D.R(gaps.Last));
            long mb = D.Shr(MemLog.PrivateBytes(), 20);
            windows.Add((fps, mb));
            if (_breakdownOn)
            {
                D.Unawaited(_captureBreakdown(game, watch));
            }
            _nodesLine(game);
            // Qué se dibuja, por rama de la escena: mallas, en la vista, con
            // sombra e instancias (para el culling, §9.7).
            try
            {
                var c = game.Census().Entries.ToList();
                c.Sort((DartMapEntry<string, DartMap<string, long>> a, DartMapEntry<string, DartMap<string, long>> b) => D.Compare((((DartMap<string, long>)(object)b.Value).Get("mallas") ?? 0), ((DartMap<string, long>)(object)a.Value).Get("mallas") ?? 0));
                new DartFile($"{D.S(Dir)}{_sep}censo.txt").WriteAsStringSync(($"t={D.ToStringAsFixed(((double)watch.ElapsedMilliseconds / 60000), 1L)}min " + $"fase={_phases[D.Mod(System.Math.Max(0L, _phase), _phases.Length)]} " + $"{(c.Map((System.Func<DartMapEntry<string, DartMap<string, long>>, string>)((DartMapEntry<string, DartMap<string, long>> e) => $"{((string)(object)e.Key)}:{(((DartMap<string, long>)(object)e.Value).Get("mallas") ?? 0)}/{(((DartMap<string, long>)(object)e.Value).Get("vista") ?? 0)}/{(((DartMap<string, long>)(object)e.Value).Get("sombra") ?? 0)}")).Join(" "))}\n"), mode: DartFileMode.Append);
            }
            catch (System.Exception _)
            {
            }
            if (DrawCensus.On)
            {
                try
                {
                    new DartFile($"{D.S(Dir)}{_sep}dibujos.csv").WriteAsStringSync(DrawCensus.Take());
                }
                catch (System.Exception _)
                {
                }
            }
            try
            {
                new DartFile($"{D.S(Dir)}{_sep}censo_lejos.txt").WriteAsStringSync(($"t={D.ToStringAsFixed(((double)watch.ElapsedMilliseconds / 60000), 1L)}min " + $"fase={_phases[D.Mod(System.Math.Max(0L, _phase), _phases.Length)]} " + $"{PerfProbeLib._distanceCensus(game)}\n"), mode: DartFileMode.Append);
            }
            catch (System.Exception _)
            {
            }
            _line(($"t={D.ToStringAsFixed(((double)watch.ElapsedMilliseconds / 60000), 1L)}min " + $"fase={_phases[D.Mod(System.Math.Max(0L, _phase), _phases.Length)]} " + $"hora={D.ToStringAsFixed(D.R(game.Hour.Value), 1L)} " + $"fps={D.ToStringAsFixed(fps, 1L)} p95={D.ToStringAsFixed(p95, 1L)}ms " + $"peor={D.ToStringAsFixed(worst, 0L)}ms privada={mb}MB " + $"taladosPrueba={Felled} " + $"| {MemLog.SizesLine()}"));
        }
        SchedulerBinding.Instance.RemoveTimingsCallback(onTimings);
        game.ScriptInput = null;
        _writePhases();
        // El veredicto: sin el primer minuto (se acomoda).
        var rest = windows.Skip(2L).ToList();
        double avg = rest.IsEmpty ? 0.0 : rest.Map(((double, long) w) => w.Item1).Reduce((double a, double b) => a + b) / rest.Length;
        long third = D.Floor(((double)rest.Length / 3));
        double meanMb(IEnumerable<(double, long)> w)
        {
            return w.IsEmpty ? 0.0 : (double)w.Map(((double, long) x) => x.Item2).Reduce((long a, long b) => a + b) / w.Length;
        }
        double mid = meanMb(rest.Skip(third).Take(third));
        double last = meanMb(rest.Skip(rest.Length - third));
        double growth = last - mid;
        bool fpsOk = avg >= MinFps;
        bool memOk = (third == 0) || growth <= MaxGrowthMb;
        _line("");
        _line(($"FPS promedio {D.ToStringAsFixed(avg, 1L)} (mínimo {D.S(MinFps)}): " + $"{(fpsOk ? "bien" : "MAL")}"));
        _line(($"Memoria: tercio del medio {D.ToStringAsFixed(mid, 0L)} MB, último " + $"{D.ToStringAsFixed(last, 0L)} MB, sube {D.ToStringAsFixed(growth, 0L)} " + $"(tope {MaxGrowthMb}): {(memOk ? "bien" : "MAL")}"));
        hitches.WriteAsStringSync(D.S(_hitchLines));
        _line((fpsOk && memOk) ? "PASA" : "FALLA");
        D.Exit((fpsOk && memOk) ? 0L : 1L);
    }

    /// <summary>
    /// La entrada de cada cuadro: camina, gira y usa la herramienta de la
    /// fase.
    /// </summary>
    public static FlightInput _input(WorldGame game, double dt)
    {
        _t += dt;
        long phase = D.Floor((_t / PhaseSec));
        var camp = CampController.Live;
        if (phase != _phase)
        {
            _phase = phase;
            var name2 = _phases[D.Mod(phase, _phases.Length)];
            if (DartString.StartsWith(name2, "bosque-"))
            {
                TomaFija.Stand(game);
            }
            // Cada vuelta entera, 3 h más: pasa por el día y la noche.
            if (phase > 0 && ((D.Mod(phase, _phases.Length)) == 0))
            {
                game.AdvanceHours(3.0);
            }
            string tool = ((string)(name2 switch
            {
                "hacha" => Items.Hacha,
                "pico" => DigItems.Pico,
                "martillo" => BuildMaterials.Martillo,
                _ => null,
            }));
            if (camp is not null)
            {
                long slot = -1;
                for (long i = 0; i < Inventory.HotbarSize; i++)
                {
                    if ((tool is not null) && ((camp.Inventory.Slots[i] is { } t31_ ? t31_.Id : default(string)) == tool))
                    {
                        slot = i;
                    }
                }
                // Sin herramienta: una casilla vacía (o la última).
                if (slot < 0)
                {
                    slot = Inventory.HotbarSize - 1;
                    for (long i = 0; i < Inventory.HotbarSize; i++)
                    {
                        if (camp.Inventory.Slots[i] is null)
                        {
                            slot = i;
                            break;
                        }
                    }
                }
                camp.Select(slot);
            }
        }
        var name = _phases[D.Mod(phase, _phases.Length)];
        if ((name == "quieto") && _breakdownOn)
        {
            _hideSweep(game);
        }
        if (_distAb)
        {
            _distanceStep(name);
        }
        double every = ((double)(name switch
        {
            "hacha" => 0.9,
            "pico" => 0.5,
            "martillo" => 1.5,
            _ => 0.0,
        }));
        // Con el hacha, parada delante de un árbol de verdad: lo tala entero
        // (deja tocón y troncos, como al jugar) y sigue con el próximo.
        if ((name == "hacha") && (camp is not null))
        {
            if (!_chopTree(game, camp))
            {
                return new FlightInput();
            }
        }
        if (((name == "pico") || (name == "martillo")) && game.LookPitch < 0.5)
        {
            // El pico y el martillo, mirando al suelo de delante (positivo:
            // hacia abajo).
            game.Look(0.0, (0.6 - game.LookPitch) / FollowCamera.Sensitivity);
        }
        if (every > 0L && _t - _useAt >= every)
        {
            _useAt = _t;
            if (name == "martillo")
            {
                // El clic del martillo lo toma la obra: coloca la pieza que mira
                // (un piso por clic, mientras alcancen los materiales).
                var b = BuildingController.Live;
                if (b is not null)
                {
                    // Primera mitad de la fase, pisos; después paredes, y a cada
                    // pared que mira le abre un hueco con X (`construccion_v3.md`
                    // §5), como hace el dueño.
                    bool half = (D.Mod(_t, PhaseSec)) > (PhaseSec / 2L);
                    long want = Pieces.All.IndexWhere((PieceDef d) => d.Id == (half ? Pieces.Pared : Pieces.Suelo));
                    if (want >= 0)
                    {
                        b.Selected.Value = want;
                    }
                    b.Primary();
                    D.ScheduleMicrotask(b.Release);
                    if (half)
                    {
                        b.HammerKey(LogicalKeyboardKey.KeyX, shift: false, ctrl: false);
                    }
                }
            }
            else
            {
                if (camp is { } t33_) t33_.Use();
                // Soltar al cuadro siguiente (el clic, no mantenido).
                D.ScheduleMicrotask(() => { if (camp is { } t34_) t34_.UseUp(); });
            }
        }
        return ((FlightInput)(name switch
        {
            var c35_ when ((c35_ == "quieto" || c35_ == "hacha") || c35_ == "bosque-quieto") => new FlightInput(),
            "bosque-caminar" => new FlightInput(turn: 0.25, pitch: 1.0),
            "bosque-correr" => new FlightInput(turn: 0.25, pitch: 1.0, boost: true),
            "caminar" => new FlightInput(turn: 0.25, pitch: 1.0),
            _ => new FlightInput(turn: 0.12, pitch: 0.35),
        }));
    }

    /// <summary>
    /// Busca el árbol de pie más cercano, se para delante mirándolo a la
    /// altura del tajo y vuelve true cuando ya puede golpear.
    /// </summary>
    public static bool _chopTree(WorldGame game, CampController camp)
    {
        var rider = game.LocalState.Rider;
        var t = _tree;
        // ¿Sigue de pie? Si no, el próximo.
        if ((t is not null) && (camp.NearestTree(t.Base, 0.3) is null))
        {
            Felled++;
            t = _tree = null;
        }
        if ((t is null) || _t - _treeAt > 30L)
        {
            // Cada vez más lejos: el prado se queda sin árboles.
            t = camp.NearestTree(rider.Position, 80.0, beyond: 0.5) ?? camp.NearestTree(rider.Position, 250.0, beyond: 0.5);
            if (t is null)
            {
                return false;
            }
            _tree = t;
            _treeAt = _t;
            var away = rider.Position - t.Base;
            var flat = away - (t.Up * away.Dot(t.Up));
            _toward = (flat.Length2 > 1e-6) ? -flat.Normalized() : t.Up.Cross(Vector3.Create(0.0, 1.0, 0.3)).Normalized();
        }
        var toward = _toward;
        double r = t.TrunkRadius * t.Scale;
        var at = t.Base - (toward * (r + 0.42));
        var up = at.Normalized();
        rider.Position.SetFrom(up * (game.FlightWorld.SurfaceRadius(up) + 0.12));
        var f = toward - (up * toward.Dot(up));
        rider.Forward = f.Normalized();
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
        // La vista hacia el tronco, a la altura del tajo.
        var h = game.CameraHeading;
        var want = toward - (up * toward.Dot(up));
        if (h.Length2 > 1e-8 && want.Length2 > 1e-8)
        {
            want = want.Normalized();
            double angle = System.Math.Atan2(h.Cross(want).Dot(up), h.Dot(want));
            double eyeH = TravelerBody.FeetBelowCenter + TravelerBody.EyeAboveCenter();
            double pitch = System.Math.Atan2(eyeH - t.HitHeight, r + 0.42);
            game.Look(angle / FollowCamera.Sensitivity, (pitch - game.LookPitch) / FollowCamera.Sensitivity);
        }
        return _t - _treeAt > 0.6;
    }
}
public static partial class PerfProbeLib
{

    /// <summary>
    /// Mallas en la vista por rama y por distancia a la cámara (§9.7): cuáles
    /// se dibujan lejos y podrían no dibujarse. Tramos: &lt;100 u, &lt;300, &lt;800,
    /// más lejos y sin caja (se dibujan siempre). Rama:c/m/l/ll/sc.
    /// </summary>
    public static string _distanceCensus(WorldGame game)
    {
        var cam = game.Scene.Camera;
        if (cam is null)
        {
            return "";
        }
        var eye = cam.Position;
        var @out = new DartMap<string, DartList<long>>();
        void walk(Node n, DartList<long> into)
        {
            if (!n.Visible)
            {
                return;
            }
            var mesh = n.Mesh;
            var inst = n.GetComponent<InstancedMeshComponent>();
            long draws = ((mesh is { } t37_ ? ((long?)t37_.Primitives.Length) : default(long?)) ?? 0) + ((inst is null) ? 0L : 1L);
            if (draws > 0 && n.IsVisibleTo(cam, new Size(1920.0, 1080.0)))
            {
                var b = (mesh is { } t38_ ? t38_.LocalBounds : default(Aabb3));
                if ((b is null) || (inst is not null))
                {
                    into[4] += draws;
                }
                else
                {
                    var c = n.GlobalTransform.Transformed3(b.Center);
                    double d = c.DistanceTo(eye);
                    into[(d < 100L) ? 0L : (d < 300L) ? 1L : (d < 800L) ? 2L : 3L] += draws;
                }
            }
            foreach (var c in n.Children)
            {
                walk(c, into);
            }
        }
        foreach (var top in game.Scene.Root.Children)
        {
            walk(top, (@out[DartString.IsEmpty(top.Name) ? "(sin nombre)" : top.Name] ??= DartList<long>.Of(new long[] { 0L, 0L, 0L, 0L, 0L })));
        }
        var e = @out.Entries.Where((DartMapEntry<string, DartList<long>> e2) => ((DartList<long>)(object)e2.Value).Any((long v) => v > 0)).ToList();
        e.Sort((DartMapEntry<string, DartList<long>> a, DartMapEntry<string, DartList<long>> b) => D.Compare((((DartList<long>)(object)b.Value)[2] + ((DartList<long>)(object)b.Value)[3]), ((DartList<long>)(object)a.Value)[2] + ((DartList<long>)(object)a.Value)[3]));
        return e.Map((System.Func<DartMapEntry<string, DartList<long>>, string>)((DartMapEntry<string, DartList<long>> e2) => $"{((string)(object)e2.Key)}:{((DartList<long>)(object)e2.Value).Join("/")}")).Join(" ");
    }
}
