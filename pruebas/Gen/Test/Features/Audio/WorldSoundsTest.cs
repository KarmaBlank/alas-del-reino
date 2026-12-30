// Traducido de test/features/audio/world_sounds_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Audio;

public static partial class WorldSoundsTestLib
{

    /// <summary>El ave, el agua y la pesca (`docs/specs/audio.md` §10.9).</summary>
    public static void MainOf()
    {
        Comprobar.Group("alas", () =>
        {
            // [ground] s en el suelo y luego [seconds] s en el aire con la fuerza
            // [strength] (o la de [strengthAt]) y el ala a [rate] rad/s.
            DartList<(double, SfxEvent)> fly(WingSounds w, double seconds, double rate = 16.0, double strength = 0.9, System.Func<double, double> strengthAt = null, double speed = 10.0, double ground = 0.5, double distance = 3.0)
            {
                DartList<(double, SfxEvent)> @out = new DartList<(double, SfxEvent)>();
                double phase = 0.0;
                for (double t = 0.0; t < ground + seconds; t += (double)1L / 60L)
                {
                    bool air = t >= ground;
                    phase += (air ? (double)(rate) : (double)(0L)) / 60L;
                    foreach (var e in w.Step((double)1L / 60L, wingPhase: phase, strength: air ? ((strengthAt is { } t1_ ? t1_(t - ground) : default(double?)) ?? strength) : 0.0, airborne: air, speed: air ? speed : 0.0, distance: distance))
                    {
                        @out.Add((t - ground, e));
                    }
                }
                return @out;
            }
            long flaps(DartList<(double, SfxEvent)> e)
            {
                return e.Where(((double, SfxEvent) x) => x.Item2.Kind == SfxKind.Flap).Length;
            }
            Comprobar.Test("al despegar, solo los primeros golpes; después, viento suave", () =>
            {
                var e = fly(new WingSounds(), seconds: 12.0);
                Comprobar.Expect(flaps(e), WingSounds.TakeoffBeats);
                Comprobar.Expect((((double, SfxEvent))(object)e.Where(((double, SfxEvent) x) => x.Item2.Kind == SfxKind.Flap).Last).Item1, Comprobar.LessThan(1.5));
                var wind = e.Where(((double, SfxEvent) x) => x.Item2.Kind == SfxKind.Glide).ToList();
                Comprobar.Expect(wind.Length, Comprobar.InInclusiveRange(2L, 5L));
                // Aleteando seguido, el viento es más suave que al planear.
                var glide = fly(new WingSounds(), seconds: 12.0, rate: 2.5, strength: 0.1).Where(((double, SfxEvent) x) => x.Item2.Kind == SfxKind.Glide);
                Comprobar.Expect((((double, SfxEvent))(object)wind.First).Item2.Gain, Comprobar.LessThan((((double, SfxEvent))(object)glide.First).Item2.Gain));
            });
            Comprobar.Test("al volver a subir tras planear, un par de golpes", () =>
            {
                // 3 s aleteando, 4 s planeando y otros 3 s aleteando.
                var e = fly(new WingSounds(), seconds: 10.0, strengthAt: (double t) => (t < 3L || t > 7L) ? 0.9 : 0.1);
                Comprobar.Expect(flaps(e), WingSounds.TakeoffBeats + WingSounds.ClimbBeats);
                // Un toque para sostenerse poco después de otro: nada nuevo.
                var taps = fly(new WingSounds(), seconds: 20.0, strengthAt: (double t) => ((D.Mod(t, 1.5)) < 0.6) ? 0.9 : 0.1);
                Comprobar.Expect(flaps(taps), WingSounds.TakeoffBeats);
            });
            Comprobar.Test("cada golpe varía un poco de tono y volumen", () =>
            {
                var e = fly(new WingSounds(seed: 7L), seconds: 2.0).Where(((double, SfxEvent) x) => x.Item2.Kind == SfxKind.Flap).Map((System.Func<(double, SfxEvent), SfxEvent>)(((double, SfxEvent) x) => x.Item2)).ToList();
                Comprobar.Expect(e.Map((SfxEvent x) => x.Pitch).ToSet().Length, e.Length);
                Comprobar.Expect(e.Map((SfxEvent x) => x.Gain).ToSet().Length, e.Length);
                foreach (var x in e)
                {
                    Comprobar.Expect(x.Pitch, Comprobar.InInclusiveRange(0.93, 1.07));
                }
            });
            Comprobar.Test("en el suelo no suena; aleteo flojo y lento tampoco", () =>
            {
                Comprobar.Expect(fly(new WingSounds(), seconds: 0.0, ground: 3.0), Comprobar.IsEmpty);
                Comprobar.Expect(fly(new WingSounds(), seconds: 3.0, rate: 2.5, strength: 0.1, speed: 2.0), Comprobar.IsEmpty);
            });
            Comprobar.Test("planeando rápido, el viento en las plumas cada ~3 s", () =>
            {
                var e = fly(new WingSounds(), seconds: 12.0, rate: 2.5, strength: 0.1, speed: 20.0);
                var glides = e.Where(((double, SfxEvent) x) => x.Item2.Kind == SfxKind.Glide).ToList();
                Comprobar.Expect(glides.Length, Comprobar.InInclusiveRange(3L, 5L));
                Comprobar.Expect((((double, SfxEvent))(object)glides.First).Item2.Length, Comprobar.GreaterThan(1L));
            });
            Comprobar.Test("de lejos más suave, y muy lejos nada", () =>
            {
                var near = fly(new WingSounds(), seconds: 2.0, strength: 1.0);
                var far = fly(new WingSounds(), seconds: 2.0, strength: 1.0, distance: 30.0);
                Comprobar.Expect((((double, SfxEvent))(object)far.First).Item2.Gain, Comprobar.LessThan((((double, SfxEvent))(object)near.First).Item2.Gain * 0.3));
                Comprobar.Expect(fly(new WingSounds(), seconds: 2.0, strength: 1.0, distance: 400.0), Comprobar.IsEmpty);
            });
            Comprobar.Test("60 s de crucero sobre el agua: nunca pasa de −30 dBFS", () =>
            {
                // Sostenerse sobre el agua: un toque cada 0,7 s, a 15 u/s, con la
                // cámara a 4 u (pedido del dueño, 2026-12-10).
                var w = new WingSounds();
                var s = new SfxSynth();
                s.Volume = 1.0;
                double phase = 0.0;
                double peakCruise = 0.0;
                double peakAll = 0.0;
                const long block = 735;
                // 1/60 s
                for (long f = 0; f < 62L * 60L; f++)
                {
                    double t = (double)f / 60;
                    bool air = t >= 0.5;
                    bool tap = air && (D.Mod((t - 0.5), 0.7)) < 0.35;
                    phase += (air ? (double)((tap ? (double)(16L) : (double)(2.5))) : (double)(0L)) / 60L;
                    foreach (var e in w.Step((double)1L / 60L, wingPhase: phase, strength: tap ? 0.9 : 0.1, airborne: air, speed: air ? 15.0 : 0.0, distance: 4.0))
                    {
                        s.Play(e);
                    }
                    double[] l = new double[block];
                    double[] r = new double[block];
                    s.Render(l, r, block);
                    for (long i = 0; i < block; i++)
                    {
                        double a = System.Math.Max(System.Math.Abs(l[i]), System.Math.Abs(r[i]));
                        peakAll = System.Math.Max(peakAll, a);
                        if (t > 3L)
                        {
                            peakCruise = System.Math.Max(peakCruise, a);
                        }
                    }
                }
                double db(double x)
                {
                    return (20L * System.Math.Log(x)) / D.Ln10;
                }
                Comprobar.Expect(db(peakCruise), Comprobar.LessThan(-30L));
                Comprobar.Expect(peakCruise, Comprobar.GreaterThan(0L), reason: "el viento suave se oye");
                // El despegue, unos 9 dB por debajo de antes (≈ −21 dBFS).
                Comprobar.Expect(db(peakAll), Comprobar.LessThan(-29L));
            });
        });
        Comprobar.Test("dos chapuzones seguidos del mismo cuerpo no se pisan", () =>
        {
            var g = new SplashGate();
            Comprobar.Expect(g.Step((double)1L / 60L, true), Comprobar.IsTrue);
            Comprobar.Expect(g.Step(0.2, true), Comprobar.IsFalse);
            Comprobar.Expect(g.Step(0.2, false), Comprobar.IsFalse);
            Comprobar.Expect(g.Step(0.3, true), Comprobar.IsTrue);
        });
        Comprobar.Group("agua", () =>
        {
            Comprobar.Test("caer de alto suena más grande que entrar nadando o salir", () =>
            {
                var fall = WorldSoundsLib.SplashOf(entering: true, down: 25.0, distance: 2.0);
                var swim = WorldSoundsLib.SplashOf(entering: true, down: 1.0, distance: 2.0);
                var @out = WorldSoundsLib.SplashOf(entering: false, down: 0.0, distance: 2.0);
                Comprobar.Expect(fall.Bright, 1L);
                Comprobar.Expect(swim.Bright, Comprobar.LessThan(0.5));
                Comprobar.Expect(@out.Bright, Comprobar.LessThan(swim.Bright));
                Comprobar.Expect(fall.Gain, Comprobar.GreaterThan(swim.Gain));
                Comprobar.Expect(swim.Gain, Comprobar.GreaterThan(@out.Gain));
                Comprobar.Expect(WorldSoundsLib.SplashOf(entering: true, down: 25.0, distance: 500.0), Comprobar.IsNull);
            });
        });
        Comprobar.Group("el grito", () =>
        {
            Comprobar.Test("contesta con retraso; de lejos más tarde y apagado, pero se oye", () =>
            {
                var near = WorldSoundsLib.BirdCall(distance: 5.0);
                var far = WorldSoundsLib.BirdCall(distance: 400.0);
                Comprobar.Expect(near.Delay, Comprobar.CloseTo(0.3, 0.05));
                Comprobar.Expect(far.Delay, Comprobar.GreaterThan(near.Delay + 1L));
                Comprobar.Expect(far.Gain, Comprobar.GreaterThanOrEqualTo(0.35));
                Comprobar.Expect(far.Bright, Comprobar.LessThan(near.Bright));
            });
        });
        Comprobar.Test("pan: a la derecha de la mirada suena a la derecha", () =>
        {
            (double X, double Y, double Z) look = (X: 0.0, Y: 0.0, Z: -1.0);
            (double X, double Y, double Z) up = (X: 0.0, Y: 1.0, Z: 0.0);
            Comprobar.Expect(WorldSoundsLib.PanFor((X: 1.0, Y: 0.0, Z: 0.0), look, up), Comprobar.GreaterThan(0.8));
            Comprobar.Expect(WorldSoundsLib.PanFor((X: -1.0, Y: 0.0, Z: 0.0), look, up), Comprobar.LessThan(0.2));
            Comprobar.Expect(WorldSoundsLib.PanFor((X: 0.0, Y: 0.0, Z: -1.0), look, up), Comprobar.CloseTo(0.5, 1e-9));
        });
        Comprobar.Test("la pesca avisa el lance y el corcho al cambiar de fase", () =>
        {
            DartList<(FishPhase, FishPhase)> seen = new DartList<(FishPhase, FishPhase)>();
            FishingMinigame.OnPhase = (FishPhase a, FishPhase b) => { seen.Add((a, b)); };
            var f = new FishingMinigame(() => 0.5);
            f.Phase = FishPhase.Charging;
            f.Phase = FishPhase.Flying;
            f.Phase = FishPhase.Flying;
            f.Phase = FishPhase.Waiting;
            FishingMinigame.OnPhase = null;
            Comprobar.Expect(f.Phase, FishPhase.Waiting);
            Comprobar.Expect(seen, DartList<(FishPhase, FishPhase)>.Of(new (FishPhase, FishPhase)[]
            {
                (FishPhase.Idle, FishPhase.Charging),
                (FishPhase.Charging, FishPhase.Flying),
                (FishPhase.Flying, FishPhase.Waiting),
            }));
        });
        Comprobar.Group("síntesis", () =>
        {
            (double, double) play(SfxEvent e, double seconds = 2.5)
            {
                var s = new SfxSynth();
                s.Volume = 1.0;
                s.Play(e);
                long n = D.Round((seconds * SynthLib.MusicRate));
                double peak = 0.0;
                double sum = 0.0;
                for (long done = 0; done < n; done += 1024L)
                {
                    long k = System.Math.Min(1024L, n - done);
                    double[] l = new double[k];
                    double[] r = new double[k];
                    s.Render(l, r, k);
                    for (long i = 0; i < k; i++)
                    {
                        Comprobar.Expect(double.IsFinite(l[i]) && double.IsFinite(r[i]), Comprobar.IsTrue);
                        peak = System.Math.Max(peak, System.Math.Max(System.Math.Abs(l[i]), System.Math.Abs(r[i])));
                        sum += l[i] * l[i] + r[i] * r[i];
                    }
                }
                Comprobar.Expect(s.Voices, 0L, reason: "se termina solo");
                return (peak, System.Math.Sqrt(sum / (2 * n)));
            }
            Comprobar.Test("ave, agua y pesca suenan, sin NaN ni pasarse", () =>
            {
                foreach (var e in DartList<SfxEvent>.Of(new SfxEvent[]
                {
                    new SfxEvent(SfxKind.Flap, gain: 1.0),
                    new SfxEvent(SfxKind.Flap, gain: 1.0, pitch: 0.7),
                    new SfxEvent(SfxKind.Glide, gain: 1.0, length: 1.8),
                    new SfxEvent(SfxKind.BirdCall),
                    new SfxEvent(SfxKind.BirdCall, bright: 0.3),
                    new SfxEvent(SfxKind.Splash, gain: 1.4, bright: 1.0),
                    new SfxEvent(SfxKind.Splash, gain: 0.8, bright: 0.4),
                    new SfxEvent(SfxKind.Splash, gain: 0.4, bright: 0.18),
                    new SfxEvent(SfxKind.LineCast),
                    new SfxEvent(SfxKind.BobberPlop, gain: 0.8),
                }))
                {
                    var (peak, rms) = play(e);
                    Comprobar.Expect(peak, Comprobar.InExclusiveRange(0.005, 0.5), reason: $"{e.Kind.EnumName} {D.S(e.Bright)}");
                    Comprobar.Expect(rms, Comprobar.GreaterThan(1e-4), reason: e.Kind.EnumName);
                }
            });
            Comprobar.Test("el plop del pez (§10.9.5): suave, más bajo que el corcho", () =>
            {
                double db(double x)
                {
                    return (20L * System.Math.Log(x)) / D.Ln10;
                }
                var (cork, _) = play(new SfxEvent(SfxKind.BobberPlop, gain: 0.8));
                var big = WorldSoundsLib.FishPlop(size: 1.0, distance: 0.0);
                var small = WorldSoundsLib.FishPlop(size: 0.3, distance: 0.0);
                var (pb, rb) = play(big);
                var (ps, _) = play(small);
                Comprobar.Expect(rb, Comprobar.GreaterThan(1e-4));
                Comprobar.Expect(pb, Comprobar.LessThan(cork), reason: "chill: bajo el corcho");
                // §10.11: 9 dB más bajo que antes (era −30…−20,5).
                Comprobar.Expect(db(pb), Comprobar.InInclusiveRange(-38L, -28L));
                Comprobar.Expect(ps, Comprobar.LessThan(pb * 0.7), reason: "la sombra que sube, finita");
            });
        });
        Comprobar.Group("peces a la vista (§10.9.5)", () =>
        {
            Comprobar.Test("el plop se oye cerca y casi nada lejos", () =>
            {
                var near = WorldSoundsLib.FishPlop(size: 1.0, distance: 2.0);
                var mid = WorldSoundsLib.FishPlop(size: 1.0, distance: 14.0);
                Comprobar.Expect(near.Kind, SfxKind.FishPlop);
                Comprobar.Expect(mid.Gain, Comprobar.LessThan(near.Gain * 0.6));
                Comprobar.Expect(WorldSoundsLib.FishPlop(size: 1.0, distance: 70.0), Comprobar.IsNull);
                Comprobar.Expect(WorldSoundsLib.FishPlop(size: 0.3, distance: 2.0).Gain, Comprobar.LessThan(near.Gain));
                // La sombra que sube, solo cerca.
                Comprobar.Expect(WorldSoundsLib.FishPlop(size: 0.3, distance: 18.0), Comprobar.IsNull);
                Comprobar.Expect(WorldSoundsLib.FishPlop(size: 0.3, distance: 8.0), Comprobar.IsNotNull);
                Comprobar.Expect(WorldSoundsLib.FishPlop(size: 1.0, distance: 18.0), Comprobar.IsNotNull);
            });
        });
    }
}
