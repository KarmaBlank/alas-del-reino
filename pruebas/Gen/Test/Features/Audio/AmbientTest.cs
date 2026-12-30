// Traducido de test/features/audio/ambient_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Audio;

public static partial class AmbientTestLib
{

    /// <summary>Ambiente sintetizado: viento, ráfagas, hojas y nube (`audio.md` §9).</summary>
    public static void MainOf()
    {
        Comprobar.Group("director", () =>
        {
            AmbientLevels lv(AmbientContext c)
            {
                return AmbientDirector.Levels(c);
            }
            Comprobar.Test("en calma, casi silencio; el viento llega con la brisa", () =>
            {
                var calm = lv(new AmbientContext());
                var breeze = lv(new AmbientContext(breeze: 1.0));
                Comprobar.Expect(calm.Wind, Comprobar.LessThan(0.05));
                Comprobar.Expect(breeze.Wind, Comprobar.GreaterThan(0.35));
                // Caminar no sopla; volar rápido, sí.
                Comprobar.Expect(lv(new AmbientContext(speed: 6.0)).Wind, Comprobar.LessThan(0.1));
                Comprobar.Expect(lv(new AmbientContext(speed: 30.0)).Wind, Comprobar.GreaterThan(0.75));
                // La brisa en lo alto sopla más.
                Comprobar.Expect(lv(new AmbientContext(heightAboveGround: 150.0, breeze: 1.0)).Wind, Comprobar.GreaterThan(breeze.Wind));
                Comprobar.Expect(lv(new AmbientContext(heightAboveGround: 150.0, speed: 30.0, breeze: 1.0)).Wind, 1L);
                Comprobar.Expect(breeze.Gust, Comprobar.GreaterThan(calm.Gust));
            });
            Comprobar.Test("con tormenta, más presente pero sutil", () =>
            {
                var calm = lv(new AmbientContext());
                var storm = lv(new AmbientContext(windBase: 1.0));
                var stormGust = lv(new AmbientContext(windBase: 1.0, breeze: 1.0));
                Comprobar.Expect(storm.Wind, Comprobar.GreaterThan(calm.Wind * 3L));
                Comprobar.Expect(storm.Wind, Comprobar.LessThan(lv(new AmbientContext(breeze: 1.0)).Wind));
                Comprobar.Expect(stormGust.Wind, Comprobar.GreaterThan(lv(new AmbientContext(breeze: 1.0)).Wind));
                Comprobar.Expect(stormGust.Wind, Comprobar.LessThan(1L));
            });
            Comprobar.Test("hojas solo de día, en bosque y cerca del suelo; con la brisa", () =>
            {
                var f = new AmbientContext(forest: true, breeze: 1.0);
                Comprobar.Expect(lv(f).Leaves, Comprobar.GreaterThan(0.5));
                Comprobar.Expect(lv(new AmbientContext(forest: true)).Leaves, Comprobar.LessThan(0.1));
                Comprobar.Expect(lv(new AmbientContext(breeze: 1.0)).Leaves, 0L);
                Comprobar.Expect(lv(new AmbientContext(forest: true, breeze: 1.0, heightAboveGround: 25.0)).Leaves, 0L);
                Comprobar.Expect(lv(new AmbientContext(forest: true, breeze: 1.0, daylight: 0.05)).Leaves, 0L);
            });
            Comprobar.Test("de noche, más quieto; en la nube, apagado", () =>
            {
                var day = new AmbientContext(heightAboveGround: 60.0, breeze: 1.0);
                var night = new AmbientContext(heightAboveGround: 60.0, breeze: 1.0, daylight: 0.0);
                Comprobar.Expect(lv(night).Wind, Comprobar.CloseTo(lv(day).Wind * 0.6, 1e-9));
                Comprobar.Expect(lv(night).Gust, Comprobar.CloseTo(lv(day).Gust * 0.5, 1e-9));
                var cloud = new AmbientContext(heightAboveGround: 60.0, breeze: 1.0, cloud: 1.0);
                Comprobar.Expect(lv(cloud).Muffle, 1L);
                Comprobar.Expect(lv(cloud).Wind, Comprobar.LessThan(lv(day).Wind));
            });
            Comprobar.Test("bajo el agua: apagado, sin hojas y con menos viento", () =>
            {
                var dry = new AmbientContext(heightAboveGround: 2.0, breeze: 1.0, forest: true);
                var wet = new AmbientContext(heightAboveGround: 2.0, breeze: 1.0, forest: true, underwater: 1.0);
                Comprobar.Expect(lv(wet).Muffle, 1L);
                Comprobar.Expect(lv(wet).Leaves, 0L);
                Comprobar.Expect(lv(wet).Wind, Comprobar.LessThan(lv(dry).Wind * 0.5));
                var half = new AmbientContext(heightAboveGround: 2.0, underwater: 0.5);
                Comprobar.Expect(lv(half).Muffle, Comprobar.CloseTo(0.5, 1e-9));
            });
            Comprobar.Test("ida y vuelta por mensaje", () =>
            {
                var a = new AmbientLevels(wind: 0.5, gust: 0.4, leaves: 0.3, muffle: 0.2);
                var b = AmbientLevels.FromList(a.ToList().Cast<object>());
                Comprobar.Expect(b.Near(a, 1e-12), Comprobar.IsTrue);
                Comprobar.Expect(AmbientLevels.FromList(DartList<object>.Unmodifiable(new object[] { 2L, -1L, "x" })).ToList(), DartList<long>.Of(new long[] { 1L, 0L, 0L, 0L, 0L, 0L }));
            });
        });
        Comprobar.Group("agua (§9.6)", () =>
        {
            AmbientLevels lv(AmbientContext c)
            {
                return AmbientDirector.Levels(c);
            }
            Comprobar.Test("el mar suena cerca, nada lejos ni en lo alto", () =>
            {
                Comprobar.Expect(lv(new AmbientContext()).Water, 0L);
                var shore = lv(new AmbientContext(water: 0.6, sea: 1.0));
                Comprobar.Expect(shore.Water, Comprobar.GreaterThan(0.25));
                Comprobar.Expect(lv(new AmbientContext(water: 0.6, sea: 1.0, heightAboveGround: 30.0)).Water, 0L);
                Comprobar.Expect(lv(new AmbientContext(water: 0.6, sea: 1.0, underwater: 1.0)).Water, Comprobar.LessThan(shore.Water));
            });
            Comprobar.Test("lago o charco: agua calma, sin sonido (dueño 2026-12-18)", () =>
            {
                Comprobar.Expect(lv(new AmbientContext(water: 1.0)).Water, 0L);
                Comprobar.Expect(lv(new AmbientContext(water: 0.6, sea: 0.2)).Water, 0L);
            });
            Comprobar.Test("el mar suena a mar; el lago, a lago", () =>
            {
                Comprobar.Expect(lv(new AmbientContext(water: 1.0, sea: 1.0)).Surf, 1L);
                Comprobar.Expect(lv(new AmbientContext(water: 1.0)).Surf, 0L);
            });
            Comprobar.Test("los niveles viajan al isolate con el agua", () =>
            {
                var a = new AmbientLevels(wind: 0.2, water: 0.7, surf: 0.4);
                var b = AmbientLevels.FromList(a.ToList().Cast<object>());
                Comprobar.Expect(b.Water, Comprobar.CloseTo(0.7, 1e-9));
                Comprobar.Expect(b.Surf, Comprobar.CloseTo(0.4, 1e-9));
            });
        });
        Comprobar.Group("síntesis", () =>
        {
            // [seconds] s del ambiente solo; da (pico, rms, salto máximo).
            (double, double, double) render(AmbientSynth a, double seconds)
            {
                long n = D.Round((seconds * SynthLib.MusicRate));
                double[] l = new double[n];
                double[] r = new double[n];
                a.Render(l, r, n);
                double peak = 0.0;
                double sum = 0.0;
                double jump = 0.0;
                for (long i = 0; i < n; i++)
                {
                    Comprobar.Expect(double.IsFinite(l[i]) && double.IsFinite(r[i]), Comprobar.IsTrue);
                    peak = System.Math.Max(peak, System.Math.Max(System.Math.Abs(l[i]), System.Math.Abs(r[i])));
                    sum += l[i] * l[i] + r[i] * r[i];
                    if (i > 0)
                    {
                        jump = System.Math.Max(jump, System.Math.Abs((l[i] - l[i - 1])));
                    }
                }
                return (peak, System.Math.Sqrt(sum / (2 * n)), jump);
            }
            Comprobar.Test("suena, sin NaN ni pasarse, y bajo la música", () =>
            {
                var a = new AmbientSynth();
                a.Volume = 1.0;
                a.Target = new AmbientLevels(wind: 1.0, gust: 1.0, leaves: 1.0);
                render(a, 6.0);
                // que llegue a los niveles
                var (peak, rms, _) = render(a, 10.0);
                Comprobar.Expect(peak, Comprobar.LessThan(0.5));
                // Pleno viento con hojas: entre −40 y −30 dBFS (§9.5).
                double db = (20L * System.Math.Log(rms)) / D.Ln10;
                Comprobar.Expect(db, Comprobar.InInclusiveRange(-40L, -30L));
            });
            Comprobar.Test("el agua suena suave, bajo el viento pleno, y va y viene", () =>
            {
                foreach (double surf in DartList<double>.Of(new double[] { 0.0, 1.0 }))
                {
                    var a = new AmbientSynth();
                    a.Volume = 1.0;
                    a.Target = new AmbientLevels(water: 1.0, surf: surf);
                    render(a, 6.0);
                    // De a 0,5 s: tiene que haber olas y calmas.
                    DartList<double> rmsByPart = new DartList<double>();
                    for (long k = 0; k < 24; k++)
                    {
                        var (_, rms, jump) = render(a, 0.5);
                        Comprobar.Expect(jump, Comprobar.LessThan(0.05));
                        rmsByPart.Add(rms);
                    }
                    double loud = rmsByPart.Reduce(System.Math.Max);
                    double quiet = rmsByPart.Reduce(System.Math.Min);
                    double db = (20L * System.Math.Log(loud)) / D.Ln10;
                    // §10.11: 11 dB más bajo que antes (era −52…−32).
                    Comprobar.Expect(db, Comprobar.InInclusiveRange(-64L, -44L), reason: $"surf {D.S(surf)}");
                    Comprobar.Expect(quiet, Comprobar.LessThan(loud * 0.6), reason: $"va y viene, surf {D.S(surf)}");
                }
            });
            Comprobar.Test("los cambios van en rampa: sin cortes", () =>
            {
                var a = new AmbientSynth();
                a.Volume = 1.0;
                a.Target = new AmbientLevels(wind: 1.0, gust: 1.0, leaves: 1.0);
                var (_, _, jumpIn) = render(a, 2.0);
                a.Target = new AmbientLevels();
                var (_, _, jumpOut) = render(a, 2.0);
                // Ningún salto entre muestras como el de un corte.
                Comprobar.Expect(jumpIn, Comprobar.LessThan(0.05));
                Comprobar.Expect(jumpOut, Comprobar.LessThan(0.05));
                // A los 1,5 s del cambio ya bajó más de la mitad y no a cero.
                var b = new AmbientSynth();
                b.Target = new AmbientLevels(wind: 1.0);
                render(b, 8.0);
                b.Target = new AmbientLevels();
                render(b, 1.5);
                Comprobar.Expect(b.Wind, Comprobar.InExclusiveRange(0.2, 0.5));
            });
            Comprobar.Test("la nube apaga los agudos", () =>
            {
                double bright(double muffle)
                {
                    var a = new AmbientSynth();
                    a.Volume = 1.0;
                    a.Target = new AmbientLevels(wind: 1.0, gust: 0.5, leaves: 1.0, muffle: muffle);
                    render(a, 5.0);
                    long n = 3 * SynthLib.MusicRate;
                    double[] l = new double[n];
                    double[] r = new double[n];
                    a.Render(l, r, n);
                    // Energía de la diferencia entre muestras (los agudos).
                    double d = 0.0;
                    for (long i = 1; i < n; i++)
                    {
                        d += (l[i] - l[i - 1]) * (l[i] - l[i - 1]);
                    }
                    return d;
                }
                Comprobar.Expect(bright(1.0), Comprobar.LessThan(bright(0.0) * 0.2));
            });
            Comprobar.Test("el volumen en 0 calla el ambiente; la música no lo apaga", () =>
            {
                var m = new MusicMixer(new DartMap<string, System.Func<Piece>> { { "a", MusicTheme.Day.Piece } });
                m.Ambient.Target = new AmbientLevels(wind: 1.0);
                short[] @out = new short[2L * 2048L];
                m.Volume = 0.0;
                // música en 0: el viento sigue
                for (long k = 0; k < 40; k++)
                {
                    m.Render(@out, 2048L);
                }
                Comprobar.Expect(D.Wide(@out).Any((long x) => x != 0), Comprobar.IsTrue);
                m.Ambient.Volume = 0.0;
                m.Render(@out, 2048L);
                Comprobar.Expect(D.Wide(@out).Every((long x) => x == 0), Comprobar.IsTrue);
            });
            Comprobar.Test("se sintetiza muy por debajo del tiempo real", () =>
            {
                var a = new AmbientSynth();
                a.Target = new AmbientLevels(wind: 1.0, gust: 1.0, leaves: 1.0, muffle: 0.5);
                var watch = new DartStopwatch();
                watch.Start();
                render(a, 10.0);
                Comprobar.Expect(watch.ElapsedMilliseconds, Comprobar.LessThan(3000L));
            });
        });
    }
}
