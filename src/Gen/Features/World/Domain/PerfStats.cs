// Traducido de features/world/domain/perf_stats.dart.
#nullable disable
namespace Worldloom.Features.World.Domain;


/// <summary>Resumen de una serie de tiempos en milisegundos.</summary>
public partial class PerfSummary
{
    public static readonly PerfSummary Empty = new PerfSummary(count: 0L, mean: 0.0, p50: 0.0, p95: 0.0, p99: 0.0, max: 0.0, onePercentLowFps: 0.0);
    public readonly long Count;
    public readonly double Mean;
    public readonly double P50;
    public readonly double P95;
    public readonly double P99;
    public readonly double Max;
    /// <summary>FPS del promedio del 1 % de cuadros más lentos.</summary>
    public readonly double OnePercentLowFps;

    public PerfSummary(long count, double mean, double p50, double p95, double p99, double max, double onePercentLowFps)
    {
        this.Count = count;
        this.Mean = mean;
        this.P50 = p50;
        this.P95 = p95;
        this.P99 = p99;
        this.Max = max;
        this.OnePercentLowFps = onePercentLowFps;
    }

    public static PerfSummary Of(IEnumerable<double> ms)
    {
        var s = ms.ToList();
        s.Sort();
        if (s.IsEmpty)
        {
            return Empty;
        }
        double mean = s.Reduce((double a, double b) => a + b) / s.Length;
        long n = D.Ceil(((double)s.Length / 100));
        var slow = s.Sublist(s.Length - n);
        double slowMean = slow.Reduce((double a, double b) => a + b) / n;
        return new PerfSummary(count: s.Length, mean: mean, p50: PerfStatsLib.Percentile(s, 0.5), p95: PerfStatsLib.Percentile(s, 0.95), p99: PerfStatsLib.Percentile(s, 0.99), max: D.R(s.Last), onePercentLowFps: (slowMean > 0L) ? 1000L / slowMean : 0.0);
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "n", Count },
            { "media", Mean },
            { "p50", P50 },
            { "p95", P95 },
            { "p99", P99 },
            { "max", Max },
            { "low1", OnePercentLowFps },
        };
    }
}

/// <summary>Un cuadro medido.</summary>
public partial class PerfFrame
{
    /// <summary>Hora de reloj (ms desde la época), para cruzar con `nvidia-smi`.</summary>
    public readonly long WallMs;
    public readonly double FrameMs;
    public readonly string Scenario;
    /// <summary>Lógica del juego en el hilo principal.</summary>
    public readonly double TickMs;
    public readonly DartMap<string, double> Laps;

    public PerfFrame(long wallMs, double frameMs, string scenario, double tickMs = 0.0, DartMap<string, double> laps = null)
    {
        laps ??= new DartMap<string, double>();
        this.WallMs = wallMs;
        this.FrameMs = frameMs;
        this.Scenario = scenario;
        this.TickMs = tickMs;
        this.Laps = laps;
    }
}

/// <summary>Junta los cuadros de una medición y los resume por escenario.</summary>
public partial class PerfRecorder
{
    public readonly DartList<PerfFrame> Frames = new DartList<PerfFrame>();
    /// <summary>Tiempos de Flutter (`FrameTiming`) en ms: construcción y raster.</summary>
    public readonly DartList<double> BuildMs = new DartList<double>();
    /// <summary>Tiempos de Flutter (`FrameTiming`) en ms: construcción y raster.</summary>
    public readonly DartList<double> RasterMs = new DartList<double>();

    public void Add(PerfFrame f)
    {
        Frames.Add(f);
    }

    /// <summary>Escenarios en orden de aparición.</summary>
    public DartList<string> Scenarios
    {
        get
        {
            DartList<string> seen = new DartList<string>();
            foreach (var f in Frames)
            {
                if (!seen.Contains(f.Scenario))
                {
                    seen.Add(f.Scenario);
                }
            }
            return seen;
        }
    }

    /// <summary>Resumen de [scenario] (null: todos los cuadros).</summary>
    public PerfSummary FrameSummary(string scenario = null)
    {
        return PerfSummary.Of(_of(scenario).Map((PerfFrame f) => f.FrameMs));
    }

    public PerfSummary TickSummary(string scenario = null)
    {
        return PerfSummary.Of(_of(scenario).Map((PerfFrame f) => f.TickMs));
    }

    /// <summary>
    /// Percentil [q] de cada lap (de todos los cuadros; un lap que no
    /// corrió en un cuadro cuenta 0).
    /// </summary>
    public DartMap<string, double> LapQuantile(double q)
    {
        var by = new DartMap<string, DartList<double>>();
        foreach (var f in Frames)
        {
            foreach (var e in f.Laps.Entries)
            {
                if (DartString.StartsWith(((string)(object)e.Key), "#"))
                {
                    continue;
                }
                (by[((string)(object)e.Key)] ??= new DartList<double>()).Add(D.R(e.Value));
            }
        }
        return D.Build(new DartMap<string, double>(), l1_ =>
        {
            foreach (var e in by.Entries)
            {
                l1_[((string)(object)e.Key)] = PerfStatsLib.Percentile(D.Also((D.Also(((DartList<double>)(object)e.Value), o3_ =>
                {
                    o3_.AddAll(DartList<double>.Filled(Frames.Length - ((DartList<double>)(object)e.Value).Length, 0.0));
                })), o2_ => { o2_.Sort(); }), q);
            }
        });
    }

    /// <summary>
    /// La media de cada lap en todos los cuadros (`media`) y en el 5 % más
    /// lento (`lentos`): lo que más sube entre una y otra es lo que causa los
    /// bajones (`rendimiento.md` §4.9).
    /// </summary>
    public DartMap<string, DartMap<string, double>> LapMeans()
    {
        if (Frames.IsEmpty)
        {
            return new DartMap<string, DartMap<string, double>>();
        }
        var sorted = DartList<PerfFrame>.Of(Frames);
        sorted.Sort((PerfFrame a, PerfFrame b) => D.Compare(b.FrameMs, a.FrameMs));
        var slow = sorted.Take(D.Ceil(((double)Frames.Length / 20))).ToList();
        DartMap<string, double> mean(DartList<PerfFrame> of)
        {
            var sum = new DartMap<string, double>();
            foreach (var f in of)
            {
                foreach (var e in f.Laps.Entries)
                {
                    sum[((string)(object)e.Key)] = (sum.Get(((string)(object)e.Key)) ?? 0.0) + D.R(e.Value);
                }
            }
            return D.Build(new DartMap<string, double>(), l4_ =>
            {
                foreach (var e in sum.Entries)
                {
                    l4_[((string)(object)e.Key)] = D.RoundToDouble(((D.R(e.Value) / of.Length) * 100L)) / 100L;
                }
            });
        }
        return new DartMap<string, DartMap<string, double>> { { "media", mean(Frames) }, { "lentos", mean(slow) } };
    }

    /// <summary>p95 de cada lap del escenario.</summary>
    public DartMap<string, double> LapP95(string scenario = null)
    {
        var by = new DartMap<string, DartList<double>>();
        foreach (var f in _of(scenario))
        {
            foreach (var e in f.Laps.Entries)
            {
                (by[((string)(object)e.Key)] ??= new DartList<double>()).Add(D.R(e.Value));
            }
        }
        return D.Build(new DartMap<string, double>(), l5_ =>
        {
            foreach (var e in by.Entries)
            {
                l5_[((string)(object)e.Key)] = PerfStatsLib.Percentile(D.Also(((DartList<double>)(object)e.Value), o6_ => { o6_.Sort(); }), 0.95);
            }
        });
    }

    /// <summary>
    /// Rango de hora de reloj [desde, hasta] de cada escenario (puede
    /// repetirse un escenario en tramos separados: se dan todos).
    /// </summary>
    public DartMap<string, DartList<(long, long)>> Spans()
    {
        var @out = new DartMap<string, DartList<(long, long)>>();
        string cur = default;
        long start = 0;
        long last = 0;
        foreach (var f in Frames)
        {
            if (f.Scenario != cur)
            {
                if (cur is not null)
                {
                    (@out[cur] ??= new DartList<(long, long)>()).Add((start, last));
                }
                cur = f.Scenario;
                start = f.WallMs;
            }
            last = f.WallMs;
        }
        if (cur is not null)
        {
            (@out[cur] ??= new DartList<(long, long)>()).Add((start, last));
        }
        return @out;
    }

    public IEnumerable<PerfFrame> _of(string s)
    {
        return (s is null) ? (IEnumerable<PerfFrame>)(Frames) : (IEnumerable<PerfFrame>)(Frames.Where((PerfFrame f) => f.Scenario == s));
    }

    /// <summary>
    /// Lo que de verdad llega a la pantalla en [s] (null: todo): el % de
    /// cuadros que no dibujaron (se volvió a presentar la imagen anterior)
    /// y los cuadros nuevos por segundo (`rendimiento.md` §4.7).
    /// </summary>
    public DartMap<string, double> Presented(string s = null)
    {
        long n = 0;
        long skipped = 0;
        double ms = 0.0;
        foreach (var f in _of(s))
        {
            n++;
            ms += f.FrameMs;
            if ((f.Laps.Get("#salteado") ?? 0.0) > 0L)
            {
                skipped++;
            }
        }
        if (n == 0)
        {
            return new DartMap<string, double> { { "salteados_pct", 0.0 }, { "presentados_por_s", 0.0 } };
        }
        return new DartMap<string, double>
        {
            { "salteados_pct", D.RoundToDouble((((double)skipped / n) * 1000L)) / 10L },
            { "presentados_por_s", (ms == 0) ? 0.0 : D.RoundToDouble((((n - skipped) / (ms / 1000L)) * 10L)) / 10L },
        };
    }

    public DartMap<string, object> ToJson(DartMap<string, object> meta = null)
    {
        meta ??= new DartMap<string, object>();
        return D.Build(new DartMap<string, object>(), l7_ =>
        {
            l7_.AddAll(meta);
            l7_["total"] = FrameSummary().ToJson();
            l7_["presentado"] = Presented();
            l7_["tick"] = TickSummary().ToJson();
            l7_["flutter_build"] = PerfSummary.Of(BuildMs).ToJson();
            l7_["flutter_raster"] = PerfSummary.Of(RasterMs).ToJson();
            l7_["laps_p99"] = LapQuantile(0.99);
            l7_["laps_max"] = LapQuantile(1.0);
            l7_["laps_medias"] = LapMeans();
            l7_["peores"] = D.Build(new DartList<DartMap<string, object>>(), l8_ =>
            {
                foreach (var f in (D.Also(DartList<PerfFrame>.Of(Frames), o9_ => { o9_.Sort((PerfFrame a, PerfFrame b) => D.Compare(b.FrameMs, a.FrameMs)); })).Take(12L))
                {
                    l8_.Add(new DartMap<string, object>
                    {
                        { "ms", f.FrameMs },
                        { "escenario", f.Scenario },
                        { "reloj", f.WallMs },
                        { "tick", f.TickMs },
                        { "laps", D.Build(new DartMap<string, double>(), l10_ =>
                        {
                            foreach (var e in f.Laps.Entries)
                            {
                                if (D.R(e.Value) >= 0.5 || DartString.StartsWith(((string)(object)e.Key), "#"))
                                {
                                    l10_[((string)(object)e.Key)] = D.R(e.Value);
                                }
                            }
                        }) },
                    });
                }
            });
            l7_["escenarios"] = D.Build(new DartList<DartMap<string, object>>(), l11_ =>
            {
                foreach (var s in Scenarios)
                {
                    l11_.Add(new DartMap<string, object>
                    {
                        { "nombre", s },
                        { "cuadro", FrameSummary(s).ToJson() },
                        { "presentado", Presented(s) },
                        { "tick", TickSummary(s).ToJson() },
                        { "laps_p95", LapP95(s) },
                        { "tramos", D.Build(new DartList<DartList<long>>(), l12_ =>
                        {
                            foreach (var it13_ in Spans()[s])
                            {
                                long a = it13_.Item1;
                                long b = it13_.Item2;
                                l12_.Add(DartList<long>.Of(new long[] { a, b }));
                            }
                        }) },
                    });
                }
            });
        });
    }
}
public static partial class PerfStatsLib
{

    /// <summary>
    /// Percentil [q] (0–1) de una lista **ya ordenada**, por interpolación
    /// lineal entre los dos vecinos.
    /// </summary>
    public static double Percentile(DartList<double> sorted, double q)
    {
        if (sorted.IsEmpty)
        {
            return 0.0;
        }
        double pos = D.Clamp((double)q, 0.0, 1.0) * (sorted.Length - 1);
        long i = D.Floor(pos);
        double f = pos - i;
        if (i + 1 >= sorted.Length)
        {
            return D.R(sorted.Last);
        }
        return sorted[i] + (sorted[i + 1] - sorted[i]) * f;
    }
}
