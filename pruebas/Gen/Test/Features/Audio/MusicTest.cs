#nullable disable
using System.Linq;
namespace Worldloom.Test.Features.Audio;

/// <summary>La música que se compone sola (`audio.md` §12).</summary>
public static partial class MusicTestLib
{
    /// <summary>Toca [seconds] s y avisa de cada bloque (0,1 s).</summary>
    static void Listen(Soundscape m, double seconds, System.Action<double, double[], double[]> heard)
    {
        const int n = 4410;
        double[] l = new double[n], r = new double[n];
        for (var t = 0.0; t < seconds; t += 0.1)
        {
            System.Array.Clear(l);
            System.Array.Clear(r);
            m.Render(l, r, n, 1);
            heard(t, l, r);
        }
    }

    static double Loud(double[] l, double[] r) => System.Math.Sqrt((l.Sum(x => x * x) + r.Sum(x => x * x)) / (2 * l.Length));

    public static void MainOf()
    {
        Comprobar.Group("se compone sola", () =>
        {
            Comprobar.Test("pasajes distintos, y entre uno y otro nada o un silencio corto", () =>
            {
                var m = new Soundscape(5);
                var changes = new System.Collections.Generic.List<double>();
                var before = false;
                var firsts = new System.Collections.Generic.List<string>();
                double hush = 0, longest = 0;
                Listen(m, 900, (t, l, r) =>
                {
                    if (m.Playing != before) { changes.Add(t); before = m.Playing; }
                    // Callado de verdad (con los fundidos), nunca 30 s.
                    hush = Loud(l, r) < 0.002 ? hush + 0.1 : 0;
                    longest = System.Math.Max(longest, hush);
                    if (m.Playing && t - changes[^1] is > 60 and < 60.1) firsts.Add(string.Join("|", m.Motifs.Select(x => string.Join(",", x))));
                });
                Comprobar.Expect(changes.Count >= 3, true, reason: $"{changes.Count}");
                Comprobar.Expect(changes[0] is >= 1.9 and <= 5.2, true, reason: $"{changes[0]}");
                for (var i = 1; i < changes.Count; i++)
                {
                    var d = changes[i] - changes[i - 1];
                    var (a, b) = i % 2 == 1 ? (Soundscape.PassageMin, Soundscape.PassageMax) : (0.0, Soundscape.RestMax);
                    Comprobar.Expect(d > a - 0.3 && d < b + 0.3, true, reason: $"tramo {i}: {d}");
                }
                Comprobar.Expect(longest < 30, true, reason: $"{longest:0} s callada");
                // Nunca el mismo pasaje dos veces.
                Comprobar.Expect(firsts.Distinct().Count(), firsts.Count);
            });
            Comprobar.Test("cambia de a poquito: una o dos voces por acorde y una nota por vuelta", () =>
            {
                foreach (var t in MusicTheme.Values)
                {
                    var m = new Soundscape(9, Mood.Of(t));
                    Listen(m, 100, (_, _, _) => { });
                    Comprobar.Expect(m.Chords.Count >= 3, true, reason: $"{t.EnumName}: {m.Chords.Count} acordes");
                    for (var i = 1; i < m.Chords.Count; i++)
                    {
                        var gap = m.Chords[i].Zip(m.Chords[i - 1], (a, b) => System.Math.Abs(a - b)).ToArray();
                        Comprobar.Expect(gap.Sum() is >= 0 and <= 2, true, reason: $"{t.EnumName} acorde {i}");
                    }
                    for (var i = 1; i < m.Motifs.Count; i++)
                        Comprobar.Expect(m.Motifs[i].Zip(m.Motifs[i - 1], (a, b) => a == b ? 0 : 1).Sum() <= 1, true, reason: $"{t.EnumName} motivo {i}");
                }
            });
            Comprobar.Test("la misma semilla, la misma música; otra semilla, otra", () =>
            {
                double[] Hear(int seed)
                {
                    var m = new Soundscape(seed);
                    m.Rest(0);
                    var all = new System.Collections.Generic.List<double>();
                    Listen(m, 12, (_, l, _) => all.AddRange(l));
                    return [.. all];
                }
                var a = Hear(3);
                Comprobar.Expect(a.SequenceEqual(Hear(3)), true);
                Comprobar.Expect(a.SequenceEqual(Hear(4)), false);
            });
        });
        Comprobar.Group("cómo suena", () =>
        {
            Comprobar.Test("cerca de −27 dBFS en todos los lugares, sin golpes ni saturar", () =>
            {
                foreach (var t in MusicTheme.Values)
                {
                    var m = new Soundscape(2, Mood.Of(t));
                    m.Rest(0);
                    double sum = 0, peak = 0, jump = 0, last = 0;
                    var n = 0;
                    Listen(m, 70, (at, l, r) =>
                    {
                        if (at > 15) { sum += System.Math.Pow(Loud(l, r), 2); n++; }
                        foreach (var x in l)
                        {
                            peak = System.Math.Max(peak, System.Math.Abs(x));
                            jump = System.Math.Max(jump, System.Math.Abs(x - last));
                            last = x;
                        }
                    });
                    var db = 10 * System.Math.Log10(sum / n);
                    Comprobar.Expect(double.IsFinite(db) && db is > -31 and < -23, true, reason: $"{t.EnumName}: {db:0.0} dBFS");
                    Comprobar.Expect(peak < 0.6, true, reason: $"{t.EnumName}: pico {peak:0.00}");
                    Comprobar.Expect(jump < 0.12, true, reason: $"{t.EnumName}: salto {jump:0.000}");
                }
            });
            Comprobar.Test("cambiar de lugar no corta lo que suena", () =>
            {
                var m = new Soundscape(2);
                m.Rest(0);
                double before = 0, least = 1;
                Listen(m, 60, (t, l, r) =>
                {
                    if (System.Math.Abs(t - 35) < 0.05) { before = Loud(l, r); m.Go(Mood.Of(MusicTheme.Night)); }
                    if (t > 36) least = System.Math.Min(least, Loud(l, r));
                });
                Comprobar.Expect(least > before * 0.12, true, reason: $"{least} de {before}");
            });
            Comprobar.Test("se sintetiza muy por debajo del tiempo real", () =>
            {
                var m = new Soundscape(2, Mood.Of(MusicTheme.Shrine));
                m.Rest(0);
                Listen(m, 40, (_, _, _) => { });
                var watch = System.Diagnostics.Stopwatch.StartNew();
                Listen(m, 10, (_, _, _) => { });
                Comprobar.Expect(watch.Elapsed.TotalSeconds < 2.5, true, reason: $"{watch.Elapsed.TotalSeconds:0.00} s para 10");
            });
        });
        Comprobar.Group("mezcla", () =>
        {
            Comprobar.Test("la pelea la apaga en 1,5 s y después no vuelve de golpe", () =>
            {
                var m = new MusicMixer();
                m.Music.Rest(0);
                var @out = new short[4410];
                void Run(double s) { for (var t = 0.0; t < s; t += 0.05) m.Render(@out, 2205); }
                m.Play(MusicTheme.Day, fadeIn: 1);
                Run(20);
                Comprobar.Expect(m.Level, 1.0);
                Comprobar.Expect(System.Array.Exists(@out, x => x != 0), true);
                m.Play(null, fadeOut: MusicDirector.FightFadeOut);
                Run(1);
                Comprobar.Expect(m.Level is > 0 and < 0.7, true);
                Run(1);
                Comprobar.Expect(m.Level, 0.0);
                m.Play(MusicTheme.Day, fadeIn: MusicDirector.AfterFightFadeIn);
                Run(8);
                Comprobar.Expect(m.Music.Playing, false);
                Run(Soundscape.AfterFight);
                Comprobar.Expect(m.Music.Playing, true);
                m.Volume = 0;
                m.Render(@out, 2205);
                Comprobar.Expect(System.Array.TrueForAll(@out, x => x == 0), true);
            });
        });
        Comprobar.Group("por el camino del juego", () =>
        {
            Comprobar.Test("el hilo del sonido recibe el tema y suena", async () =>
            {
                var port = await MusicEngineLib.SpawnMusicEngine(capture: true);
                Comprobar.Expect(port is not null, true);
                port.Send(new DartMap<string, object> { { "record", true } });
                port.Send(new DartMap<string, object> { { "volume", 1.0 } });
                port.Send(new DartMap<string, object> { { "ambientVolume", 0.0 } });
                port.Send(new DartMap<string, object> { { "play", "forest" }, { "in", 3.0 }, { "out", 3.0 } });
                for (var i = 0; i < 150; i++) port.Send(new DartMap<string, object> { { "render", 0.1 } });
                var path = System.IO.Path.GetTempFileName();
                var rx = new DartReceivePort();
                port.Send(new DartMap<string, object> { { "save", path }, { "reply", rx.SendPort } });
                Comprobar.Expect(D.Eq(await rx.First, true), true);
                port.Send(new DartMap<string, object> { { "stop", true } });
                var wav = System.IO.File.ReadAllBytes(path);
                System.IO.File.Delete(path);
                var loud = 0;
                for (var i = wav.Length / 2 & ~1; i + 1 < wav.Length; i += 2) loud = System.Math.Max(loud, System.Math.Abs((int)System.BitConverter.ToInt16(wav, i)));
                Comprobar.Expect(loud > 600, true, reason: $"pico {loud}");
            });
        });
        Comprobar.Group("director", () =>
        {
            Comprobar.Test("prioridad: santuario, vuelo alto, bosque, noche, día; pelea muda", () =>
            {
                MusicTheme p(MusicContext c) => MusicDirector.Pick(c);
                Comprobar.Expect(p(new MusicContext()), MusicTheme.Day);
                Comprobar.Expect(p(new MusicContext(daylight: 0.1)), MusicTheme.Night);
                Comprobar.Expect(p(new MusicContext(daylight: 0.1, forest: true)), MusicTheme.Forest);
                Comprobar.Expect(p(new MusicContext(forest: true, flying: true, heightAboveGround: 80.0)), MusicTheme.Flight);
                Comprobar.Expect(p(new MusicContext(flying: true, heightAboveGround: 20.0)), MusicTheme.Day);
                Comprobar.Expect(p(new MusicContext(nearShrine: true, flying: true, heightAboveGround: 80.0)), MusicTheme.Shrine);
                Comprobar.Expect(p(new MusicContext(nearShrine: true, fighting: true)), Comprobar.IsNull);
            });
            Comprobar.Test("histéresis de 2 s; la pelea apaga al instante y se vuelve en 4 s", () =>
            {
                var d = new MusicDirector();
                Comprobar.Expect(d.Update(new MusicContext(), 0.5).Value.Theme, MusicTheme.Day);
                var forest = new MusicContext(forest: true);
                Comprobar.Expect(d.Update(forest, 0.5), Comprobar.IsNull);
                Comprobar.Expect(d.Update(new MusicContext(), 0.5), Comprobar.IsNull);
                // Volver al día un momento reinicia la cuenta.
                Comprobar.Expect(d.Update(forest, 1.0), Comprobar.IsNull);
                Comprobar.Expect(d.Update(forest, 0.9), Comprobar.IsNull);
                Comprobar.Expect(d.Update(forest, 0.2).Value.Theme, MusicTheme.Forest);
                (double FadeIn, double FadeOut, MusicTheme Theme) fight = d.Update(new MusicContext(fighting: true), 0.1).Value;
                Comprobar.Expect(fight.Theme, Comprobar.IsNull);
                Comprobar.Expect(fight.FadeOut, 1.5);
                Comprobar.Expect(d.Update(new MusicContext(fighting: true), 0.5), Comprobar.IsNull);
                for (long k = 0; k < 3; k++) Comprobar.Expect(d.Update(forest, 0.5), Comprobar.IsNull);
                (double FadeIn, double FadeOut, MusicTheme Theme) back = d.Update(forest, 0.5).Value;
                Comprobar.Expect(back.Theme, MusicTheme.Forest);
                Comprobar.Expect(back.FadeIn, 4L);
                // Si arranca en pelea, no suena nada hasta que termina.
                var e = new MusicDirector();
                Comprobar.Expect(e.Update(new MusicContext(fighting: true), 0.5), Comprobar.IsNull);
                Comprobar.Expect(e.Current, Comprobar.IsNull);
            });
        });
    }
}
