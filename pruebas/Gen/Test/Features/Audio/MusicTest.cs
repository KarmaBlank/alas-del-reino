// Traducido de test/features/audio/music_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Audio;

public static partial class MusicTestLib
{

    /// <summary>Música de piano sutil (`docs/specs/audio.md` §8, §8.8).</summary>
    public static void MainOf()
    {
        // Toca [p] [seconds] s en bloques de 2048 y devuelve el canal izquierdo.
        double[] renderPiece(PiecePlayer p, double seconds)
        {
            long n = D.Round((seconds * SynthLib.MusicRate));
            double[] @out = new double[n];
            double[] l = new double[2048L];
            double[] r = new double[2048L];
            for (long done = 0; done < n; done += 2048L)
            {
                long k = System.Math.Min(2048L, n - done);
                l.FillRange(0L, k, 0.0);
                r.FillRange(0L, k, 0.0);
                p.Render(l, r, 0L, k, 1.0);
                @out.SetRange(done, done + k, l);
            }
            return @out;
        }
        Comprobar.Group("piezas", () =>
        {
            Comprobar.Test("los cinco temas cargan; cada frase es de piano y no hay pelea", () =>
            {
                Comprobar.Expect(MusicTheme.Values.Map((System.Func<MusicTheme, string>)((MusicTheme t) => t.EnumName)), DartList<string>.Of(new string[] { "day", "night", "flight", "forest", "shrine" }));
                foreach (var t in MusicTheme.Values)
                {
                    var piece = t.Piece();
                    Comprobar.Expect(piece.Phrases.Length, Comprobar.InInclusiveRange(5L, 7L), reason: t.EnumName);
                    foreach (var ph in piece.Phrases)
                    {
                        Comprobar.Expect(ph.Loop, Comprobar.IsFalse, reason: ph.Id);
                        // Frases de 4 a 12 s.
                        Comprobar.Expect(ph.Seconds, Comprobar.InInclusiveRange(4L, 12L), reason: ph.Id);
                        foreach (var tr in ph.Tracks)
                        {
                            Comprobar.Expect(tr.Steps, ph.Steps, reason: $"{ph.Id}/{tr.Name}");
                            Comprobar.Expect(tr.Instrument.Voice, Comprobar.AnyOf(Voice.Piano, Voice.Strings), reason: $"{ph.Id}/{tr.Name}");
                        }
                        Comprobar.Expect(((Track)(object)ph.Tracks.First).Instrument.Voice, Voice.Piano);
                        Comprobar.Expect(((Track)(object)ph.Tracks.First).Events.Where((NoteEvent e) => e.Midi is not null), Comprobar.IsNotEmpty, reason: ph.Id);
                    }
                }
            });
            Comprobar.Test("el colchón solo de noche, en vuelo alto y en el santuario", () =>
            {
                foreach (var t in MusicTheme.Values)
                {
                    bool pad = t.Piece().Phrases.Any((Song p) => p.Tracks.Any((Track tr) => tr.Instrument.Voice == Voice.Strings));
                    Comprobar.Expect(pad, DartSet<MusicTheme>.Of(new MusicTheme[] { MusicTheme.Night, MusicTheme.Flight, MusicTheme.Shrine }).Contains(t), reason: t.EnumName);
                }
            });
        });
        Comprobar.Group("frases y silencios", () =>
        {
            Comprobar.Test("silencio inicial, silencios del rango y nunca la misma frase", () =>
            {
                foreach (var t in MusicTheme.Values)
                {
                    var piece = t.Piece();
                    var p = new PiecePlayer(piece);
                    renderPiece(p, 150.0);
                    var log = p.Log;
                    Comprobar.Expect(log.Length, Comprobar.GreaterThanOrEqualTo(4L), reason: t.EnumName);
                    double first = (double)(((long End, long Phrase, long Start))(object)log.First).Start / SynthLib.MusicRate;
                    Comprobar.Expect(first, Comprobar.InInclusiveRange(piece.StartMin, piece.StartMax + 0.05), reason: t.EnumName);
                    for (long i = 1; i < log.Length; i++)
                    {
                        double gap = (double)(log[i].Start - log[i - 1].End) / SynthLib.MusicRate;
                        Comprobar.Expect(gap, Comprobar.InInclusiveRange(piece.GapMin - 0.05, piece.GapMax + 0.05), reason: $"{t.EnumName} #{i}");
                        Comprobar.Expect(log[i].Phrase, Comprobar.IsNot(log[i - 1].Phrase), reason: t.EnumName);
                        if (i >= 2 && piece.Phrases.Length > 2)
                        {
                            Comprobar.Expect(log[i].Phrase, Comprobar.IsNot(log[i - 2].Phrase), reason: t.EnumName);
                        }
                    }
                }
            });
            Comprobar.Test("la cola de una frase sigue sonando en el silencio", () =>
            {
                var p = new PiecePlayer(MusicTheme.Day.Piece());
                // Hasta el final de la primera frase.
                while (p.Log.IsEmpty || (((long End, long Phrase, long Start))(object)p.Log.First).End < 0)
                {
                    renderPiece(p, 0.1);
                }
                Comprobar.Expect(p.Phrase, Comprobar.IsNull);
                double[] tail = renderPiece(p, 0.5);
                Comprobar.Expect(tail.Any((double x) => System.Math.Abs(x) > 1e-4), Comprobar.IsTrue);
                // Y después de un rato, silencio de verdad.
                renderPiece(p, 6.0);
                if (p.Phrase is null)
                {
                    Comprobar.Expect(p.Voices, 0L);
                }
            });
            Comprobar.Test("determinista: la misma semilla, la misma música", () =>
            {
                double[] a = renderPiece(new PiecePlayer(MusicTheme.Forest.Piece()), 20.0);
                double[] b = renderPiece(new PiecePlayer(MusicTheme.Forest.Piece()), 20.0);
                Comprobar.Expect(a, b);
            });
        });
        Comprobar.Group("voces", () =>
        {
            (double, double) play(Song song, double seconds)
            {
                var p = new SongPlayer(song);
                long n = D.Round((seconds * SynthLib.MusicRate));
                double[] l = new double[n];
                double[] r = new double[n];
                p.Render(l, r, 0L, n, 1.0);
                double peak = 0.0;
                double sum = 0.0;
                for (long i = 0; i < n; i++)
                {
                    Comprobar.Expect(double.IsFinite(l[i]) && double.IsFinite(r[i]), Comprobar.IsTrue);
                    peak = System.Math.Max(peak, System.Math.Max(System.Math.Abs(l[i]), System.Math.Abs(r[i])));
                    sum += l[i] * l[i];
                }
                return (peak, System.Math.Sqrt(sum / n));
            }
            Comprobar.Test("cada voz suena, sin NaN ni pasarse", () =>
            {
                foreach (var v in Voice.Values)
                {
                    var ins = new Instrument(voice: v, volume: 0.3, release: 0.2);
                    var song = new Song(id: v.EnumName, title: v.EnumName, bpm: 120.0, tracks: DartList<Track>.Of(new Track[]
                    {
                        (v == Voice.Drums) ? new Track(default(Track.CtorDrums), "d", "k:4 s:4 h:2 o:2 t:2 T:2 c:4 r:4 q:4 b:4 a:4") : new Track("n", ins, "A4:8 C5+E5:8 . . . . . . . ."),
                    }));
                    var (peak, rms) = play(song, 2.0);
                    Comprobar.Expect(rms, Comprobar.GreaterThan(1e-3), reason: v.EnumName);
                    Comprobar.Expect(peak, Comprobar.LessThan(1.5), reason: v.EnumName);
                }
            });
            Comprobar.Test("el piano tiene cola larga y toque humano", () =>
            {
                var ins = new Instrument(voice: Voice.Piano, volume: 0.3, decay: 4.0);
                var song = new Song(id: "p", title: "p", bpm: 60.0, stepsPerBeat: 1L, loop: false, tracks: DartList<Track>.Of(new Track[] { new Track("n", ins, "A4:4 A4:4") }));
                var p = new SongPlayer(song);
                long n = 8 * SynthLib.MusicRate;
                double[] l = new double[n];
                double[] r = new double[n];
                p.Render(l, r, 0L, n, 1.0);
                double rms(long from, long len)
                {
                    double s = 0.0;
                    for (long i = from; i < from + len; i++)
                    {
                        s += l[i] * l[i];
                    }
                    return System.Math.Sqrt(s / len);
                }
                // 3 s después del golpe sigue sonando (pedal), más bajo.
                double hit = rms(0L, 4410L);
                double late = rms(3 * SynthLib.MusicRate, 4410L);
                Comprobar.Expect(late, Comprobar.GreaterThan(hit * 0.05));
                Comprobar.Expect(late, Comprobar.LessThan(hit));
                // Dos notas iguales no salen idénticas (fuerza y entrada al azar).
                double[] a = l.Sublist(0L, 2205L);
                double[] b = l.Sublist(4 * SynthLib.MusicRate, 4 * SynthLib.MusicRate + 2205);
                double diff = 0.0;
                for (long i = 0; i < a.Length; i++)
                {
                    diff += System.Math.Abs((a[i] - b[i]));
                }
                Comprobar.Expect(diff, Comprobar.GreaterThan(1L));
                // Y la pieza sin bucle no vuelve a empezar.
                Comprobar.Expect(p.Finished, Comprobar.IsTrue);
            });
            Comprobar.Test("un bucle vuelve al principio sin cortar lo que suena", () =>
            {
                var ins = new Instrument(voice: Voice.Piano, volume: 0.3, decay: 4.0);
                var p = new SongPlayer(new Song(id: "b", title: "b", bpm: 120.0, tracks: DartList<Track>.Of(new Track[] { new Track("n", ins, "C5:4 E5:4 G5:8") })));
                long len = p.LoopLength;
                double[] l = new double[4096L];
                double[] r = new double[4096L];
                long left = len - 1000;
                while (left > 0)
                {
                    long n = System.Math.Min(4096L, left);
                    p.Render(l, r, 0L, n, 1.0);
                    left -= n;
                }
                Comprobar.Expect(p.Position, len - 1000);
                long before = p.Voices;
                l.FillRange(0L, 4096L, 0.0);
                p.Render(l, r, 0L, 4096L, 1.0);
                Comprobar.Expect(p.Position, 4096L - 1000L);
                Comprobar.Expect(before, Comprobar.GreaterThan(0L));
                Comprobar.Expect(l.Sublist(900L, 1100L).Any((double x) => x != 0), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("mezcla", () =>
        {
            Comprobar.Test("sube el tema, se apaga para la pelea y vuelve", () =>
            {
                var m = new MusicMixer(new DartMap<string, System.Func<Piece>> { { "a", MusicTheme.Flight.Piece } });
                short[] @out = new short[2L * 2048L];
                m.Play("a", fadeIn: 1.0);
                long loud = 0;
                // ~30 s: silencio inicial, frases y silencios.
                for (long k = 0; k < 646; k++)
                {
                    m.Render(@out, 2048L);
                    if (D.Wide(@out).Any((long x) => x != 0))
                    {
                        loud++;
                    }
                }
                Comprobar.Expect(m.Level("a"), 1L);
                Comprobar.Expect(loud, Comprobar.GreaterThan(100L));
                // La pelea: silencio en 1,5 s.
                m.Play(null, fadeIn: 0.0, fadeOut: MusicDirector.FightFadeOut);
                for (long k = 0; k < 22; k++)
                {
                    m.Render(@out, 2048L);
                }
                Comprobar.Expect(m.Level("a"), Comprobar.InExclusiveRange(0L, 0.7));
                for (long k = 0; k < 20; k++)
                {
                    m.Render(@out, 2048L);
                }
                Comprobar.Expect(m.Level("a"), 0L);
                // Vuelve desde su silencio inicial.
                m.Play("a", fadeIn: MusicDirector.AfterFightFadeIn);
                Comprobar.Expect(m.Player("a").Log, Comprobar.IsEmpty);
                // El volumen en 0 calla todo.
                m.Volume = 0.0;
                m.Render(@out, 2048L);
                Comprobar.Expect(D.Wide(@out).Every((long x) => x == 0), Comprobar.IsTrue);
            });
            Comprobar.Test("normalizada: ni muda ni saturada", () =>
            {
                foreach (var t in MusicTheme.Values)
                {
                    double g = SynthLib.MeasureGain(t.Piece(), seconds: 3.0);
                    Comprobar.Expect(g, Comprobar.InInclusiveRange(0.05, 40L), reason: t.EnumName);
                }
            });
            Comprobar.Test("se sintetiza más rápido que en tiempo real", () =>
            {
                // Lo más cargado: una frase del santuario (eco y colchón) seguida.
                var piece = MusicTheme.Shrine.Piece();
                var watch = new DartStopwatch();
                watch.Start();
                double seconds = 0.0;
                foreach (var ph in piece.Phrases)
                {
                    var p = new SongPlayer(ph);
                    long n = p.LoopLength;
                    double[] l = new double[n];
                    double[] r = new double[n];
                    p.Render(l, r, 0L, n, 1.0);
                    seconds += (double)n / SynthLib.MusicRate;
                }
                // Sin optimizar (pruebas, JIT): igual tiene que ir sobrado.
                Comprobar.Expect((double)watch.ElapsedMilliseconds / 1000, Comprobar.LessThan(seconds * 0.6));
            });
        });
        Comprobar.Group("director", () =>
        {
            Comprobar.Test("prioridad: santuario, vuelo alto, bosque, noche, día; pelea muda", () =>
            {
                MusicTheme p(MusicContext c)
                {
                    return MusicDirector.Pick(c);
                }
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
                for (long k = 0; k < 3; k++)
                {
                    Comprobar.Expect(d.Update(forest, 0.5), Comprobar.IsNull);
                }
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
