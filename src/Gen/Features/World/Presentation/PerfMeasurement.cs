// Traducido de features/world/presentation/perf_measurement.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;


/// <summary>
/// Medición fija (`--medir`, `rendimiento.md` §3): graba cada cuadro del
/// vuelo del autopiloto con su escenario y, al terminar, escribe
/// `perf_medicion.json` y cierra el juego.
/// </summary>
public partial class PerfMeasurement
{
    /// <summary>Segundos del autopiloto que no cuentan (carga, despegue).</summary>
    public const double Warmup = 8.0;
    /// <summary>Un ciclo de 70 s de día y otro de noche.</summary>
    public const double NightAt = 78.0;
    public const double End = 150.0;
    public readonly QualityMode Quality;
    /// <summary>ms de cada etapa de la carga del planeta.</summary>
    public readonly DartMap<string, long> LoadTimes;
    public readonly PerfRecorder Recorder = new PerfRecorder();
    public readonly InstanceChurn Churn = new InstanceChurn();
    public bool _night = false;
    public bool _done = false;
    /// <summary>
    /// Por rama de la escena: lo más que hubo de mallas visibles, de las
    /// que dan sombra y de instancias (`WorldGame` lo llena cada 5 s).
    /// </summary>
    public readonly DartMap<string, DartMap<string, long>> Census = new DartMap<string, DartMap<string, long>>();
    public readonly DartMap<string, DartMap<string, long>> _censusSum = new DartMap<string, DartMap<string, long>>();
    public long _censusCount = 0;
    /// <summary>Nodos por rama (etapa 0 de §10): el último censo de [NodeCensus].</summary>
    public DartMap<string, DartMap<string, long>> Nodes = new DartMap<string, DartMap<string, long>>();

    public PerfMeasurement(QualityMode quality, DartMap<string, long> loadTimes = null)
    {
        loadTimes ??= new DartMap<string, long>();
        this.Quality = quality;
        this.LoadTimes = loadTimes;
        SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
    }

    /// <summary>Hay que poner la noche (lo hace el juego con `setHour`).</summary>
    public bool WantsNight
    {
        get => !_night;
    }

    public void _onTimings(DartList<FrameTiming> timings)
    {
        if (_done)
        {
            return;
        }
        foreach (var t in timings)
        {
            Recorder.BuildMs.Add((double)t.BuildDuration.InMicroseconds / 1000);
            Recorder.RasterMs.Add((double)t.RasterDuration.InMicroseconds / 1000);
        }
    }

    /// <summary>Etiqueta del tramo del ciclo de 70 s del autopiloto.</summary>
    public static string Phase(double t)
    {
        double c = D.Mod(t, 70L);
        if (c < 25L)
        {
            return "vuelo bajo";
        }
        if (c < 28L || (c >= 48L && c < 51L))
        {
            return "giro";
        }
        if (c < 48L)
        {
            return "subida a nubes";
        }
        return "picada";
    }

    /// <summary>
    /// Un cuadro de [frameMs] a la hora [clock] del autopiloto. Devuelve
    /// `true` cuando hay que poner la noche.
    /// </summary>
    public bool Frame(double clock, double frameMs, double tickMs, DartMap<string, double> laps, double renderScale)
    {
        if (_done || clock < Warmup)
        {
            return false;
        }
        if (clock >= End)
        {
            _finish(renderScale);
            return false;
        }
        if (clock >= NightAt && (!_night))
        {
            _night = true;
            return true;
        }
        // Los 2 s después de cambiar la hora no cuentan (la luz se asienta).
        if (clock >= NightAt && clock < NightAt + 2L)
        {
            return false;
        }
        Recorder.Add(new PerfFrame(wallMs: DartDateTime.Now().MillisecondsSinceEpoch, frameMs: frameMs, scenario: $"{(_night ? "noche" : "día")} {Phase(clock)}", tickMs: tickMs, laps: DartMap<string, double>.Of(laps)));
        return false;
    }

    /// <summary>La media de cada número del censo.</summary>
    public DartMap<string, DartMap<string, double>> CensusMean
    {
        get => D.Build(new DartMap<string, DartMap<string, double>>(), l1_ =>
        {
            foreach (var e in _censusSum.Entries)
            {
                l1_[((string)(object)e.Key)] = D.Build(new DartMap<string, double>(), l2_ =>
                {
                    foreach (var v in ((DartMap<string, long>)(object)e.Value).Entries)
                    {
                        l2_[((string)(object)v.Key)] = D.RoundToDouble((((double)D.L(v.Value) / ((_censusCount == 0) ? 1L : _censusCount)) * 10L)) / 10L;
                    }
                });
            }
        });
    }

    public void AddNodes(DartMap<string, DartMap<string, long>> now)
    {
        Nodes = now;
    }

    /// <summary>Suma un censo: se queda con el máximo de cada número.</summary>
    public void AddCensus(DartMap<string, DartMap<string, long>> now)
    {
        _censusCount++;
        foreach (var e in now.Entries)
        {
            var sum = (_censusSum[((string)(object)e.Key)] ??= new DartMap<string, long>());
            foreach (var v in ((DartMap<string, long>)(object)e.Value).Entries)
            {
                sum[((string)(object)v.Key)] = (sum.Get(((string)(object)v.Key)) ?? 0) + D.L(v.Value);
            }
        }
        foreach (var e in now.Entries)
        {
            var m = (Census[((string)(object)e.Key)] ??= new DartMap<string, long>());
            foreach (var v in ((DartMap<string, long>)(object)e.Value).Entries)
            {
                if (D.L(v.Value) > (m.Get(((string)(object)v.Key)) ?? 0))
                {
                    m[((string)(object)v.Key)] = D.L(v.Value);
                }
            }
        }
    }

    public void _finish(double renderScale)
    {
        _done = true;
        SchedulerBinding.Instance.RemoveTimingsCallback(_onTimings);
        var view = ((FlutterView)(object)PlatformDispatcher.Instance.Views.First);
        var json = Recorder.ToJson(meta: D.Build(new DartMap<string, object>(), l3_ =>
        {
            l3_["fecha"] = DartDateTime.Now().ToIso8601String();
            l3_["calidad"] = Quality.EnumName;
            l3_["escala"] = renderScale;
            l3_["ancho"] = D.Round(view.PhysicalSize.Width);
            l3_["alto"] = D.Round(view.PhysicalSize.Height);
            l3_["cpu_nucleos"] = DartPlatform.NumberOfProcessors;
            l3_["carga_ms"] = LoadTimes;
            l3_["mallas"] = Census;
            l3_["mallas_media"] = CensusMean;
            l3_["nodos"] = Nodes;
            if ((BranchCost.Instance is { } t5_ ? t5_.ToJson() : default(DartMap<string, DartMap<string, double>>)) is { } t4_) l3_["ramas"] = t4_;
        }));
        if (BranchCost.Instance is not null)
        {
            Churn.Write();
        }
        new DartFile("perf_medicion.json").WriteAsStringSync(DartJsonEncoder.WithIndent(" ").Convert(json));
        D.Exit(0L);
    }
}
