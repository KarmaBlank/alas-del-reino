// Traducido de test/features/audio/sfx_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Audio;

public static partial class SfxTestLib
{

    /// <summary>Efectos y música más sutil (`docs/specs/audio.md` §10).</summary>
    public static void MainOf()
    {
        Comprobar.Group("suelo", () =>
        {
            Comprobar.Test("según bioma, agua y nieve", () =>
            {
                Surface s(Biome b, bool sea = false, double c = 0.3)
                {
                    return SfxRules.Surface(b, r: c, g: c, b: c, underSea: sea);
                }
                Comprobar.Expect(s(Biome.Meadow), Surface.Grass);
                Comprobar.Expect(s(Biome.DryGrass), Surface.Grass);
                Comprobar.Expect(s(Biome.Beach), Surface.Sand);
                Comprobar.Expect(s(Biome.Rock), Surface.Rock);
                Comprobar.Expect(s(Biome.Cliffs), Surface.Rock);
                Comprobar.Expect(s(Biome.Forest), Surface.Dirt);
                Comprobar.Expect(s(Biome.Swamp), Surface.Dirt);
                Comprobar.Expect(s(Biome.Meadow, sea: true), Surface.Water);
                Comprobar.Expect(s(Biome.ShallowSea), Surface.Water);
                // El color de la nieve manda sobre el bioma.
                Comprobar.Expect(s(Biome.Rock, c: 0.9), Surface.Snow);
                Comprobar.Expect(s(Biome.Tundra, c: 0.9), Surface.Snow);
            });
            Comprobar.Test("roce: fuerte con hierba alta, suave en pradera, nada en roca", () =>
            {
                Comprobar.Expect(SfxRules.Brush(tallPlants: true, surface: Surface.Dirt), 0.9);
                Comprobar.Expect(SfxRules.Brush(tallPlants: false, surface: Surface.Grass), Comprobar.InExclusiveRange(0L, 0.9));
                Comprobar.Expect(SfxRules.Brush(tallPlants: false, surface: Surface.Rock), 0L);
            });
        });
        Comprobar.Group("zancada", () =>
        {
            Comprobar.Test("dos pasos por ciclo, con la cadencia del viajero", () =>
            {
                var c = new StepClock();
                long steps = 0;
                // 10 s caminando a 2 u/s: 1,6 ciclos/s → 32 pasos.
                for (long k = 0; k < 600; k++)
                {
                    steps += c.Advance((double)1L / 60L, SfxRules.TravelerCycles(2.0), moving: true);
                }
                Comprobar.Expect(steps, Comprobar.InInclusiveRange(31L, 33L));
            });
            Comprobar.Test("quieto o en el aire no pisa; al arrancar el paso llega pronto", () =>
            {
                var c = new StepClock();
                for (long k = 0; k < 120; k++)
                {
                    Comprobar.Expect(c.Advance((double)1L / 60L, 3.0, moving: false), 0L);
                }
                double t = 0.0;
                while (c.Advance((double)1L / 60L, SfxRules.TravelerCycles(2.0), moving: true) == 0)
                {
                    t += (double)1L / 60L;
                }
                Comprobar.Expect(t, Comprobar.LessThan(0.25));
            });
            Comprobar.Test("alterna los pies", () =>
            {
                var c = new StepClock();
                DartList<long> feet = new DartList<long>();
                for (long k = 0; k < 300; k++)
                {
                    if (c.Advance((double)1L / 60L, 1.0, moving: true) > 0)
                    {
                        feet.Add(c.Foot);
                    }
                }
                for (long i = 1; i < feet.Length; i++)
                {
                    Comprobar.Expect(feet[i], Comprobar.IsNot(feet[i - 1]));
                }
            });
        });
        Comprobar.Group("coloso", () =>
        {
            Comprobar.Test("más suave cuanto más lejos, se calla lejos y llega con retraso", () =>
            {
                var near = SfxRules.ColossusStep(10.0, 1.0);
                var mid = SfxRules.ColossusStep(80.0, 1.0);
                var far = SfxRules.ColossusStep(400.0, 1.0);
                Comprobar.Expect(near.Gain, Comprobar.GreaterThan(mid.Gain));
                Comprobar.Expect(mid.Gain, Comprobar.GreaterThan(far.Gain));
                Comprobar.Expect(far.Bright, Comprobar.LessThan(near.Bright));
                Comprobar.Expect(SfxRules.ColossusStep(700.0, 1.0), Comprobar.IsNull);
                // Uno más grande se oye más lejos y más grave.
                Comprobar.Expect(SfxRules.ColossusStep(700.0, 2.0), Comprobar.IsNotNull);
                Comprobar.Expect(SfxRules.ColossusStep(50.0, 2.0).Pitch, Comprobar.LessThan(near.Pitch));
                Comprobar.Expect(mid.Delay, Comprobar.CloseTo((double)80L / 340L, 1e-9));
            });
        });
        Comprobar.Group("mensajes", () =>
        {
            Comprobar.Test("ida y vuelta, y basura descartada", () =>
            {
                var e = new SfxEvent(SfxKind.Step, surface: Surface.Snow, gain: 0.7, pan: 0.3, pitch: 0.8, delay: 0.1);
                var b = SfxEvent.FromList(e.ToList().Cast<object>());
                Comprobar.Expect(b.Kind, SfxKind.Step);
                Comprobar.Expect(b.Surface, Surface.Snow);
                Comprobar.Expect(b.Gain, Comprobar.CloseTo(0.7, 1e-9));
                Comprobar.Expect(b.Delay, Comprobar.CloseTo(0.1, 1e-9));
                Comprobar.Expect(SfxEvent.FromList(DartList<object>.Unmodifiable(new object[] { 99L, 0L, 1L, 0.5, 1L, 0L, 1L, 0L })), Comprobar.IsNull);
                Comprobar.Expect(SfxEvent.FromList(DartList<object>.Unmodifiable(new object[] { 0L, 0L, "x" })), Comprobar.IsNull);
            });
        });
        Comprobar.Group("síntesis", () =>
        {
            (double, double, long) play(SfxEvent e, double seconds = 2.5)
            {
                var s = new SfxSynth();
                s.Volume = 1.0;
                s.Play(e);
                long n = D.Round((seconds * SynthLib.MusicRate));
                double[] l = new double[n];
                double[] r = new double[n];
                for (long done = 0; done < n; done += 1024L)
                {
                    long k = System.Math.Min(1024L, n - done);
                    double[] bl = new double[k];
                    double[] br = new double[k];
                    s.Render(bl, br, k);
                    l.SetRange(done, done + k, bl);
                    r.SetRange(done, done + k, br);
                }
                double peak = 0.0;
                double sum = 0.0;
                long first = -1;
                for (long i = 0; i < n; i++)
                {
                    Comprobar.Expect(double.IsFinite(l[i]) && double.IsFinite(r[i]), Comprobar.IsTrue);
                    double a = System.Math.Max(System.Math.Abs(l[i]), System.Math.Abs(r[i]));
                    if (first < 0 && a > 1e-4)
                    {
                        first = i;
                    }
                    peak = System.Math.Max(peak, a);
                    sum += l[i] * l[i] + r[i] * r[i];
                }
                Comprobar.Expect(s.Voices, 0L, reason: "se termina solo");
                return (peak, System.Math.Sqrt(sum / (2 * n)), first);
            }
            Comprobar.Test("cada paso suena, sin NaN ni pasarse", () =>
            {
                foreach (var surface in Surface.Values)
                {
                    var (peak, rms, _) = play(new SfxEvent(SfxKind.Step, surface: surface, gain: 1.2));
                    Comprobar.Expect(peak, Comprobar.InExclusiveRange(0.01, 0.9), reason: surface.EnumName);
                    Comprobar.Expect(rms, Comprobar.GreaterThan(1e-4), reason: surface.EnumName);
                }
            });
            Comprobar.Test("roce, soplo, recoger y coloso suenan sin pasarse", () =>
            {
                foreach (var e in DartList<SfxEvent>.Of(new SfxEvent[]
                {
                    new SfxEvent(SfxKind.Brush, gain: 0.9),
                    new SfxEvent(SfxKind.Whoosh, gain: 1.0, length: 3.0, pan: 0.15),
                    new SfxEvent(SfxKind.Pickup),
                    SfxRules.ColossusStep(5.0, 2.0),
                }))
                {
                    var (peak, rms, _) = play(e, seconds: 4.0);
                    Comprobar.Expect(peak, Comprobar.InExclusiveRange(0.005, 0.95), reason: e.Kind.EnumName);
                    Comprobar.Expect(rms, Comprobar.GreaterThan(1e-4), reason: e.Kind.EnumName);
                }
            });
            Comprobar.Test("los del combate suenan cortos y sin pasarse (§10.8.1)", () =>
            {
                foreach (var k in DartList<SfxKind>.Of(new SfxKind[]
                {
                    SfxKind.Swish,
                    SfxKind.HitFlesh,
                    SfxKind.HitHard,
                    SfxKind.HitWet,
                    SfxKind.Clang,
                    SfxKind.Parry,
                    SfxKind.Cloth,
                    SfxKind.BowString,
                    SfxKind.SpellFire,
                    SfxKind.SpellIce,
                    SfxKind.SpellZap,
                    SfxKind.SpellEarth,
                    SfxKind.SpellWater,
                    SfxKind.SpellHeal,
                    SfxKind.SpellWind,
                    SfxKind.Hurt,
                    SfxKind.Pant,
                    SfxKind.Thump,
                }))
                {
                    foreach (double pitch in DartList<double>.Of(new double[] { 0.7, 1.0, 1.3 }))
                    {
                        var (peak, rms, _) = play(new SfxEvent(k, gain: 1.2, pitch: pitch), seconds: 1.2);
                        Comprobar.Expect(peak, Comprobar.InExclusiveRange(0.005, 0.5), reason: k.EnumName);
                        Comprobar.Expect(rms, Comprobar.GreaterThan(1e-4), reason: k.EnumName);
                    }
                }
            });
            Comprobar.Test("el retraso se respeta y el volumen en 0 calla", () =>
            {
                var (_, _, first) = play(new SfxEvent(SfxKind.Pickup, delay: 0.5), seconds: 1.5);
                Comprobar.Expect((double)first / SynthLib.MusicRate, Comprobar.InInclusiveRange(0.5, 0.52));
                var s = new SfxSynth();
                s.Volume = 0.0;
                s.Play(new SfxEvent(SfxKind.Pickup));
                double[] l = new double[2048L];
                double[] r = new double[2048L];
                s.Render(l, r, 2048L);
                Comprobar.Expect(l.Every((double x) => x == 0), Comprobar.IsTrue);
            });
            Comprobar.Test("tope de efectos a la vez", () =>
            {
                var s = new SfxSynth();
                for (long k = 0; k < 40; k++)
                {
                    s.Play(new SfxEvent(SfxKind.Colossus));
                }
                Comprobar.Expect(s.Voices, SfxSynth.MaxVoices);
            });
            Comprobar.Test("el mezclador los suma con el volumen de ambiente", () =>
            {
                var m = new MusicMixer(new DartMap<string, System.Func<Piece>> { { "a", MusicTheme.Day.Piece } });
                m.Volume = 0.0;
                m.Sfx.Play(new SfxEvent(SfxKind.Step, gain: 1.2));
                short[] @out = new short[2L * 2048L];
                m.Render(@out, 2048L);
                Comprobar.Expect(D.Wide(@out).Any((long x) => x != 0), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("hilos de viento", () =>
        {
            Comprobar.Test("avisan cuando un hilo empieza a verse, con su vida", () =>
            {
                var w = new WindWisps();
                DartList<double> births = new DartList<double>();
                // Desde que empieza una brisa (§9.5), cuando nacen.
                var (t0, _) = Breeze.Window(0L);
                for (long k = 0; k < 600; k++)
                {
                    w.Update(t0 + ((double)k / 60), Vector3.Create(0.0, 0.0, 12500.0), Vector3.Create(3.2, 0.0, 1.1));
                    births.AddAll(w.TakeBirths());
                }
                // 10 s con 8 hilos de 2,6–4,4 s.
                Comprobar.Expect(births.Length, Comprobar.InInclusiveRange(6L, 40L));
                foreach (double life in births)
                {
                    Comprobar.Expect(life, Comprobar.InInclusiveRange(2.6, 4.4));
                }
                Comprobar.Expect(w.TakeBirths(), Comprobar.IsEmpty);
            });
        });
        Comprobar.Group("música más sutil", () =>
        {
            Comprobar.Test("más baja y con silencios más largos", () =>
            {
                Comprobar.Expect((20L * System.Math.Log(SynthLib.MusicTargetRms)) / D.Ln10, Comprobar.CloseTo(-27L, 0.1));
                var gaps = new DartMap<MusicTheme, (double, double)>
                {
                    { MusicTheme.Day, (14.0, 30.0) },
                    { MusicTheme.Night, (20.0, 40.0) },
                    { MusicTheme.Flight, (8.0, 18.0) },
                    { MusicTheme.Forest, (16.0, 34.0) },
                    { MusicTheme.Shrine, (7.0, 16.0) },
                };
                foreach (var e in gaps.Entries)
                {
                    var p = ((MusicTheme)(object)e.Key).Piece();
                    Comprobar.Expect((p.GapMin, p.GapMax), (((double, double))(object)e.Value), reason: ((MusicTheme)(object)e.Key).EnumName);
                    Comprobar.Expect((p.StartMin, p.StartMax), (4.0, 9.0), reason: ((MusicTheme)(object)e.Key).EnumName);
                }
            });
        });
    }
}
