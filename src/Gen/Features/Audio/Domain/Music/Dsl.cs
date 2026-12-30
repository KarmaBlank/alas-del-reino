// Traducido de features/audio/domain/music/dsl.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music;


/// <summary>Un acorde cifrado (`Dm`, `F#m7`, `D/C`, `Gmaj7`, `Asus4`).</summary>
public partial class Chord
{
    public static readonly DartMap<string, DartList<long>> _qualities = new DartMap<string, DartList<long>>
    {
        { "", DartList<long>.Unmodifiable(new long[] { 0L, 4L, 7L }) },
        { "m", DartList<long>.Unmodifiable(new long[] { 0L, 3L, 7L }) },
        { "7", DartList<long>.Unmodifiable(new long[] { 0L, 4L, 7L, 10L }) },
        { "m7", DartList<long>.Unmodifiable(new long[] { 0L, 3L, 7L, 10L }) },
        { "maj7", DartList<long>.Unmodifiable(new long[] { 0L, 4L, 7L, 11L }) },
        { "sus2", DartList<long>.Unmodifiable(new long[] { 0L, 2L, 7L }) },
        { "sus4", DartList<long>.Unmodifiable(new long[] { 0L, 5L, 7L }) },
        { "dim", DartList<long>.Unmodifiable(new long[] { 0L, 3L, 6L }) },
        { "aug", DartList<long>.Unmodifiable(new long[] { 0L, 4L, 8L }) },
        { "5", DartList<long>.Unmodifiable(new long[] { 0L, 7L }) },
        { "add9", DartList<long>.Unmodifiable(new long[] { 0L, 4L, 7L, 14L }) },
        { "madd9", DartList<long>.Unmodifiable(new long[] { 0L, 3L, 7L, 14L }) },
        { "7b9", DartList<long>.Unmodifiable(new long[] { 0L, 4L, 7L, 10L, 13L }) },
    };
    public static readonly DartRegExp _re = new DartRegExp("^([A-G][#b]?)([a-z0-9]*)(?:/([A-G][#b]?))?$");
    /// <summary>Clase de altura (0 = do) de la fundamental y del bajo.</summary>
    public readonly long Root;
    public readonly long Bass;
    /// <summary>Intervalos (semitonos) desde la fundamental.</summary>
    public readonly DartList<long> Intervals;

    public Chord(long root, DartList<long> intervals, long bass)
    {
        this.Root = root;
        this.Intervals = intervals;
        this.Bass = bass;
    }

    public static Chord Parse(string name)
    {
        var m = _re.FirstMatch(name);
        DartList<long> quality = (m is null) ? (DartList<long>)(null) : (DartList<long>)(_qualities[m.Group(2L)]);
        if ((m is null) || (quality is null))
        {
            throw new DartFormatException("acorde desconocido", name);
        }
        long root = D.Mod(ScoreLib.NoteToMidi($"{D.S(m.Group(1L))}0").Value, 12);
        var slash = m.Group(3L);
        return new Chord(root, quality, (slash is null) ? root : D.Mod(ScoreLib.NoteToMidi($"{slash}0").Value, 12));
    }

    /// <summary>
    /// Notas del acorde (todas las octavas) más cercanas a [center],
    /// [count] de ellas, de grave a agudo: conducción de voces suave.
    /// </summary>
    public DartList<long> Voiced(long center, long count)
    {
        var all = D.Build(new DartSet<long>(), l1_ =>
        {
            for (long oct = 1; oct <= 8; oct++)
            {
                foreach (long i in Intervals)
                {
                    l1_.Add(12 * oct + Root + i);
                }
            }
        }).ToList();
        all.Sort((long a, long b) =>
        {
            long d = D.Compare(System.Math.Abs((a - center)), System.Math.Abs((b - center)));
            return (d != 0) ? d : D.Compare(a, b);
        });
        var o2_ = all.Take(count).ToList();
        o2_.Sort();
        return o2_;
    }
}
public static partial class DslLib
{

    /// <summary>`'Dm Bb F C'` con [steps] pasos cada uno → `'Dm:16 Bb:16 F:16 C:16'`.</summary>
    public static string Ch(string names, long steps)
    {
        return DartString.Split(names, new DartRegExp("\\s+")).Where((string s) => DartString.IsNotEmpty(s)).Map((System.Func<string, string>)((string s) => $"{s}:{steps}")).Join(" ");
    }

    /// <summary>Acordes de un cifrado `'Dm:16 Bb:16'` (`.:n` = sin acorde).</summary>
    public static DartList<(Chord, long)> ParseChords(string chords)
    {
        return D.Build(new DartList<(Chord, long)>(), l3_ =>
        {
            foreach (var t in DartString.Split(chords, new DartRegExp("\\s+")))
            {
                if (DartString.IsNotEmpty(t) && (t != "|"))
                {
                    l3_.Add(((System.Func<(Chord, long)>)(() =>
                    {
                        long i = DartString.LastIndexOf(t, ":");
                        if (i <= 0)
                        {
                            throw new DartFormatException("falta la duración", t);
                        }
                        var name = DartString.Substring(t, 0L, i);
                        long n = DartInt.Parse(DartString.Substring(t, i + 1));
                        return ((name == ".") ? (Chord)(null) : (Chord)(Chord.Parse(name)), n);
                    }))());
                }
            }
        });
    }

    /// <summary>Tokens de ritmo `x`, `.`, `-` con duración opcional (`x:2`).</summary>
    public static DartList<(string, long)> _rhythm(string rhythm)
    {
        return D.Build(new DartList<(string, long)>(), l4_ =>
        {
            foreach (var t in DartString.Split(rhythm, new DartRegExp("\\s+")))
            {
                if (DartString.IsNotEmpty(t) && (t != "|"))
                {
                    l4_.Add(((System.Func<(string, long)>)(() =>
                    {
                        long i = DartString.LastIndexOf(t, ":");
                        return (i <= 0) ? (t, 1L) : (DartString.Substring(t, 0L, i), DartInt.Parse(DartString.Substring(t, i + 1)));
                    }))());
                }
            }
        });
    }

    /// <summary>
    /// Recorre [rhythm] en bucle durante cada acorde de [chords] y escribe
    /// [hit] en cada `x` (con el índice de golpe dentro del acorde), silencio
    /// en `.` y liga en `-`.
    /// </summary>
    public static string _perChord(string chords, string rhythm, System.Func<Chord, long, string> hit)
    {
        var r = DslLib._rhythm(rhythm);
        DartList<string> @out = new DartList<string>();
        foreach (var it5_ in DslLib.ParseChords(chords))
        {
            var chord = it5_.Item1;
            long steps = it5_.Item2;
            if (chord is null)
            {
                @out.Add($".:{steps}");
                continue;
            }
            long pos = 0;
            long ri = 0;
            long hits = 0;
            while (pos < steps)
            {
                var (kind, len) = r[D.Mod(ri++, r.Length)];
                long l = (len < steps - pos) ? len : steps - pos;
                switch (kind)
                {
                    case "x":
                        @out.Add($"{hit(chord, hits++)}:{l}");
                        break;
                    case ".":
                        @out.Add($".:{l}");
                        break;
                    case "-":
                        @out.Add($"-:{l}");
                        break;
                    default:
                        throw new DartFormatException("ritmo desconocido", kind);
                }
                pos += l;
            }
        }
        return @out.Join(" ");
    }

    /// <summary>
    /// Arpegio: en cada `x` del [rhythm] la nota siguiente de [shape] sobre
    /// el acorde voiceado cerca de [center] con [count] notas (un índice
    /// ≥ count sube de octava).
    /// </summary>
    public static string Arp(string chords, long center = 64, long count = 3, DartList<long> shape = null, string rhythm = "x")
    {
        shape ??= DartList<long>.Unmodifiable(new long[] { 0L, 1L, 2L, 1L });
        return DslLib._perChord(chords, rhythm, (Chord c, long i) =>
        {
            var tones = c.Voiced(center, count);
            long k = shape[D.Mod(i, shape.Length)];
            return ScoreLib.MidiToNote(tones[D.Mod(k, tones.Length)] + 12 * (D.DivInt(k, tones.Length)));
        });
    }

    /// <summary>
    /// Acordes / díadas con ritmo: en cada `x` suenan juntas las [count]
    /// notas del acorde más cercanas a [center].
    /// </summary>
    public static string Comp(string chords, string rhythm, long center = 64, long count = 2)
    {
        return DslLib._perChord(chords, rhythm, (Chord c, long _1) => c.Voiced(center, count).Map(ScoreLib.MidiToNote).Join("+"));
    }

    /// <summary>
    /// Línea de bajo: [pattern] se repite desde el principio de cada acorde.
    /// Tokens (con `:n` opcional): `R`/`1` bajo (o nota de la barra), `3`
    /// tercera, `5` quinta, `7` séptima (b7 si el acorde no la tiene), `8`
    /// octava, `4` cuarta, `6` sexta, `L` quinta abajo, `b` semitono abajo,
    /// `w` tono abajo, `.` silencio, `-` liga.
    /// </summary>
    public static string BassLine(string chords, string pattern, long octave = 2)
    {
        var p = DslLib._rhythm(pattern);
        DartList<string> @out = new DartList<string>();
        foreach (var it6_ in DslLib.ParseChords(chords))
        {
            var chord = it6_.Item1;
            long steps = it6_.Item2;
            if (chord is null)
            {
                @out.Add($".:{steps}");
                continue;
            }
            long @base = 12 * (octave + 1);
            long bass = @base + chord.Bass;
            long root = @base + chord.Root;
            var iv = chord.Intervals;
            long pos = 0;
            long pi = 0;
            while (pos < steps)
            {
                var (kind, len) = p[D.Mod(pi++, p.Length)];
                long l = (len < steps - pos) ? len : steps - pos;
                long? midi = ((long?)(kind switch
                {
                    var c7_ when (c7_ == "R" || c7_ == "1") => bass,
                    "3" => root + iv[1],
                    "5" => root + ((iv.Length > 2) ? iv[2] : D.L(iv.Last)),
                    "7" => root + ((iv.Length > 3) ? iv[3] : 10L),
                    "8" => bass + 12,
                    "4" => bass + 5,
                    "6" => bass + 9,
                    "L" => bass - 5,
                    "b" => bass - 1,
                    "w" => bass - 2,
                    var c8_ when (c8_ == "." || c8_ == "-") => null,
                    _ => throw new DartFormatException("bajo desconocido", kind),
                }));
                @out.Add((midi is null) ? $"{kind}:{l}" : $"{ScoreLib.MidiToNote(midi.Value)}:{l}");
                pos += l;
            }
        }
        return @out.Join(" ");
    }

    /// <summary>
    /// Un compás (o frase) de [steps] pasos: lanza [ArgumentError] si no
    /// mide eso (atrapa errores de conteo al componer).
    /// </summary>
    public static string Bar(string s, long steps = 16, bool drums = false)
    {
        long n = ScoreLib.ParseScore(s, drums: drums).Steps;
        if (n != steps)
        {
            throw new DartArgumentError($"el compás mide {n} pasos, no {steps}: \"{s}\"");
        }
        return s;
    }

    /// <summary>
    /// [s] transportado [semitones] semitonos (las notas; silencios, ligas
    /// y duraciones quedan igual). Para doblar una melodía en otra octava
    /// dentro de la misma pista.
    /// </summary>
    public static string Shift(string s, long semitones)
    {
        return DartString.Split(s, new DartRegExp("\\s+")).Where((string t) => DartString.IsNotEmpty(t)).Map((System.Func<string, string>)((string t) =>
        {
            long i = DartString.LastIndexOf(t, ":");
            string head = (i > 0) ? DartString.Substring(t, 0L, i) : t;
            string dur = (i > 0) ? DartString.Substring(t, i) : "";
            if ((head == ".") || (head == "-") || (head == "|"))
            {
                return t;
            }
            var notes = DartString.Split(head, "+").Map((System.Func<string, string>)((string n) =>
            {
                long? m = ScoreLib.NoteToMidi(n);
                if (m is null)
                {
                    throw new DartFormatException("nota desconocida", t);
                }
                return ScoreLib.MidiToNote(m.Value + semitones);
            }));
            return $"{notes.Join("+")}{dur}";
        })).Join(" ");
    }

    /// <summary>[s] repetido [n] veces.</summary>
    public static string Rep(string s, long n)
    {
        return DartList<string>.Filled(n, s).Join(" ");
    }

    /// <summary>Une frases.</summary>
    public static string Join(DartList<string> parts)
    {
        return parts.Join(" ");
    }
}
