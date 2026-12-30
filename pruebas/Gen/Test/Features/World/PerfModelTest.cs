// Traducido de test/features/world/perf_model_test.dart.
#nullable disable
namespace Worldloom.Test.Features.World;

public static partial class PerfModelTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("percentiles (rendimiento.md §4)", () =>
        {
            Comprobar.Test("interpola entre vecinos", () =>
            {
                var s = DartList<double>.Of(new double[] { 10.0, 20.0, 30.0, 40.0, 50.0 });
                Comprobar.Expect(PerfStatsLib.Percentile(s, 0.0), 10L);
                Comprobar.Expect(PerfStatsLib.Percentile(s, 0.5), 30L);
                Comprobar.Expect(PerfStatsLib.Percentile(s, 1.0), 50L);
                Comprobar.Expect(PerfStatsLib.Percentile(s, 0.9), Comprobar.CloseTo(46L, 1e-9));
                Comprobar.Expect(PerfStatsLib.Percentile(new DartList<double>(), 0.5), 0L);
            });
            Comprobar.Test("1 % low: el promedio de los cuadros más lentos", () =>
            {
                // 99 cuadros a 16,7 ms y uno de 50: el 1 % low son 20 FPS.
                var ms = D.Build(new DartList<double>(), l1_ =>
                {
                    for (long i = 0; i < 99; i++)
                    {
                        l1_.Add(16.7);
                    }
                    l1_.Add(50.0);
                });
                var s = PerfSummary.Of(ms);
                Comprobar.Expect(s.Count, 100L);
                Comprobar.Expect(s.Max, 50L);
                Comprobar.Expect(s.OnePercentLowFps, Comprobar.CloseTo(20L, 1e-9));
                Comprobar.Expect(s.P50, Comprobar.CloseTo(16.7, 1e-9));
            });
            Comprobar.Test("vacío no rompe", () => { Comprobar.Expect(PerfSummary.Of(new DartList<double>()).Count, 0L); });
        });
        Comprobar.Group("grabador por escenario", () =>
        {
            Comprobar.Test("la media de cada parte, en todos y en el 5 % más lento (§4.9)", () =>
            {
                var r = new PerfRecorder();
                for (long i = 0; i < 40; i++)
                {
                    bool slow = (i == 7) || (i == 30);
                    r.Add(new PerfFrame(wallMs: i * 16, frameMs: slow ? 30.0 : 16.0, scenario: "vuelo", tickMs: 1.0, laps: D.Build(new DartMap<string, double>(), l2_ =>
                    {
                        l2_["render"] = slow ? 20.0 : 10.0;
                        if (slow)
                        {
                            l2_["pasto"] = 4.0;
                        }
                    })));
                }
                Comprobar.Expect(r.LapMeans(), new DartMap<string, DartMap<string, double>>
                {
                    { "media", new DartMap<string, double> { { "render", 10.5 }, { "pasto", 0.2 } } },
                    { "lentos", new DartMap<string, double> { { "render", 20.0 }, { "pasto", 4.0 } } },
                });
                Comprobar.Expect(new PerfRecorder().LapMeans(), Comprobar.IsEmpty);
            });
            Comprobar.Test("resume cada escenario y sus tramos de reloj", () =>
            {
                var r = new PerfRecorder();
                long t = 1000;
                void add(string s, double ms, DartMap<string, double> laps = null)
                {
                    laps ??= new DartMap<string, double>();
                    r.Add(new PerfFrame(wallMs: t, frameMs: ms, scenario: s, tickMs: ms / 10L, laps: laps));
                    t += D.Round(ms);
                }
                for (long i = 0; i < 10; i++)
                {
                    add("día vuelo bajo", 16.0, laps: new DartMap<string, double> { { "pasto", 1.0 + i } });
                }
                for (long i = 0; i < 10; i++)
                {
                    add("día picada", 20.0);
                }
                add("día vuelo bajo", 30.0);
                Comprobar.Expect(r.Scenarios, DartList<string>.Of(new string[] { "día vuelo bajo", "día picada" }));
                Comprobar.Expect(r.FrameSummary("día picada").Mean, 20L);
                Comprobar.Expect(r.FrameSummary("día vuelo bajo").Max, 30L);
                Comprobar.Expect(r.FrameSummary().Count, 21L);
                Comprobar.Expect(r.LapP95("día vuelo bajo").Get("pasto"), Comprobar.CloseTo(9.55, 1e-9));
                // Dos tramos separados del mismo escenario.
                Comprobar.Expect(r.Spans()["día vuelo bajo"].Length, 2L);
                Comprobar.Expect((((long, long))(object)r.Spans()["día picada"].Single).Item1, 1160L);
                var json = r.ToJson(meta: new DartMap<string, object> { { "calidad", "alta" } });
                Comprobar.Expect(json["calidad"], "alta");
                Comprobar.Expect((D.AsList<object>(json["escenarios"])).Length, 2L);
            });
        });
        Comprobar.Test("cuadros salteados y tasa presentada (rendimiento.md §4.7)", () =>
        {
            var r = new PerfRecorder();
            for (long i = 0; i < 10; i++)
            {
                r.Add(new PerfFrame(wallMs: i, frameMs: 100.0, scenario: "a", laps: new DartMap<string, double> { { "#salteado", D.IsEven(i) ? 1.0 : 0.0 } }));
            }
            r.Add(new PerfFrame(wallMs: 10L, frameMs: 1000.0, scenario: "b"));
            Comprobar.Expect(r.Presented("a"), new DartMap<string, double> { { "salteados_pct", 50.0 }, { "presentados_por_s", 5.0 } });
            Comprobar.Expect(r.Presented("b"), new DartMap<string, double> { { "salteados_pct", 0.0 }, { "presentados_por_s", 1.0 } });
            Comprobar.Expect(r.ToJson()["presentado"], Comprobar.IsA<DartMap<string, double>>());
        });
        Comprobar.Group("modelo de GPU (rendimiento.md §5)", () =>
        {
            Comprobar.Test("normaliza al reloj máximo", () =>
            {
                // 60 % de uso a media velocidad = 30 % del trabajo a tope.
                var s = new GpuSample(wallMs: 0L, utilization: 0.6, clockMhz: 1545.0);
                Comprobar.Expect(GpuModel.BusyMsAtMaxClock(s, 16.67, 3090.0), Comprobar.CloseTo(5.0, 0.01));
            });
            Comprobar.Test("la RTX 5070 rinde unas 4 veces una GTX 1060", () =>
            {
                double k = GpuModel.Scale(GpuSpec.Rtx5070, GpuSpec.Gtx1060);
                // 0,5·(30,9·0,6/4,4) + 0,5·(672/192) = 0,5·4,214 + 0,5·3,5.
                Comprobar.Expect(k, Comprobar.CloseTo(3.857, 0.01));
                Comprobar.Expect(GpuModel.Scale(GpuSpec.Gtx1060, GpuSpec.Gtx1060), 1L);
            });
            Comprobar.Test("las objetivo van de la más fuerte a la más débil", () =>
            {
                var k = D.Build(new DartList<double>(), l3_ =>
                {
                    foreach (var g in GpuSpec.Targets)
                    {
                        l3_.Add(GpuModel.Scale(GpuSpec.Rtx5070, g));
                    }
                });
                // La 1660 y la 1060 empatan casi (misma memoria): basta que la
                // 2060 sea la más rápida y la Iris Xe la más lenta.
                Comprobar.Expect(D.R(k.First), Comprobar.LessThan(k.Skip(1L).Reduce((double a, double b) => (a < b) ? a : b)));
                Comprobar.Expect(D.R(k.Last), Comprobar.GreaterThan(k.Take(k.Length - 1).Reduce((double a, double b) => (a > b) ? a : b)));
            });
            Comprobar.Test("escala con los píxeles dibujados", () =>
            {
                double full = GpuModel.Estimate(refMs: 4.0, from: GpuSpec.Rtx5070, to: GpuSpec.Gtx1060);
                double half = GpuModel.Estimate(refMs: 4.0, from: GpuSpec.Rtx5070, to: GpuSpec.Gtx1060, renderScale: 0.5);
                // 3/4 escala con los píxeles (÷4) y 1/4 es fijo.
                Comprobar.Expect(half, Comprobar.CloseTo(full * ((0.75 / 4L) + 0.25), 1e-9));
                // Medido en 1440p: a 1080p cuesta menos.
                double at1440 = GpuModel.Estimate(refMs: 4.0, from: GpuSpec.Rtx5070, to: GpuSpec.Gtx1060, measuredPixels: 2560L * 1440L);
                Comprobar.Expect(at1440, Comprobar.CloseTo(full * (((0.75 * 1920L * 1080L) / (2560L * 1440L)) + 0.25), 1e-9));
            });
            Comprobar.Test("FPS con vsync", () =>
            {
                Comprobar.Expect(GpuModel.Fps(10.0), 60L);
                Comprobar.Expect(GpuModel.Fps(25.0), 40L);
            });
        });
    }
}
