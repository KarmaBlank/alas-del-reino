// Traducido de features/audio/domain/music/score.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music;


/// <summary>
/// Voz de un canal: instrumentos **sintetizados** (`audio.md` §8). Las
/// piezas de §8.8 usan solo [piano] y [strings] (el colchón).
/// </summary>
public sealed partial class Voice : DartEnum
{
    /// <summary>Seno con soplo (ruido filtrado), vibrato retrasado y "scoop".</summary>
    public static readonly Voice Ocarina = new("ocarina", 0);
    /// <summary>Flauta / zampoña: más soplo, armónicos impares suaves.</summary>
    public static readonly Voice Flute = new("flute", 1);
    /// <summary>Arpa, laúd o charango: cuerda pulsada (Karplus-Strong).</summary>
    public static readonly Voice Harp = new("harp", 2);
    /// <summary>
    /// Cuerdas: aditiva (sierra suave de 6 armónicos) con dos voces
    /// desafinadas y ataque lento.
    /// </summary>
    public static readonly Voice Strings = new("strings", 3);
    /// <summary>
    /// Piano suave (`audio.md` §8.8.5): FM con dos cuerdas por nota,
    /// caída en dos etapas (golpe y cola de [Instrument.decay] s), martillo
    /// y toque humano.
    /// </summary>
    public static readonly Voice Piano = new("piano", 4);
    /// <summary>Bajo redondo: seno con un poco de segundo armónico.</summary>
    public static readonly Voice Bass = new("bass", 5);
    /// <summary>Corno suave: sierra filtrada con brillo que abre con la nota.</summary>
    public static readonly Voice Horn = new("horn", 6);
    /// <summary>Kit de percusión suave (tokens `k s h o t T c r q b a`).</summary>
    public static readonly Voice Drums = new("drums", 7);

    public static readonly DartList<Voice> Values = DartList<Voice>.Unmodifiable(new Voice[] { Ocarina, Flute, Harp, Strings, Piano, Bass, Horn, Drums });

    private Voice(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Cómo suena un canal.</summary>
public partial class Instrument
{
    public readonly global::Worldloom.Features.Audio.Domain.Music.Voice Voice;
    /// <summary>Ganancia pico de una nota.</summary>
    public readonly double Volume;
    /// <summary>
    /// ADSR lineal (s; [sustain] es nivel 0..1). En el piano, [decay] es
    /// la cola larga (s) de una nota media.
    /// </summary>
    public readonly double Attack;
    /// <summary>
    /// ADSR lineal (s; [sustain] es nivel 0..1). En el piano, [decay] es
    /// la cola larga (s) de una nota media.
    /// </summary>
    public readonly double Decay;
    /// <summary>
    /// ADSR lineal (s; [sustain] es nivel 0..1). En el piano, [decay] es
    /// la cola larga (s) de una nota media.
    /// </summary>
    public readonly double Sustain;
    /// <summary>
    /// ADSR lineal (s; [sustain] es nivel 0..1). En el piano, [decay] es
    /// la cola larga (s) de una nota media.
    /// </summary>
    public readonly double Release;
    /// <summary>
    /// Fracción de la nota que se sostiene antes del release (articula
    /// notas repetidas).
    /// </summary>
    public readonly double Gate;
    /// <summary>
    /// Vibrato: `f·(1 + depth·sin(2π·rate·t))`, entra a partir de
    /// [vibratoDelay] s en 0.2 s.
    /// </summary>
    public readonly double VibratoRate;
    /// <summary>
    /// Vibrato: `f·(1 + depth·sin(2π·rate·t))`, entra a partir de
    /// [vibratoDelay] s en 0.2 s.
    /// </summary>
    public readonly double VibratoDepth;
    /// <summary>
    /// Vibrato: `f·(1 + depth·sin(2π·rate·t))`, entra a partir de
    /// [vibratoDelay] s en 0.2 s.
    /// </summary>
    public readonly double VibratoDelay;
    /// <summary>Soplo (ruido filtrado) de la ocarina, relativo a la nota.</summary>
    public readonly double Breath;
    /// <summary>Semitonos por debajo con los que entra la nota (sube en 50 ms).</summary>
    public readonly double Scoop;
    /// <summary>Pasabajos de un polo sobre la onda (Hz). 0: apagado.</summary>
    public readonly double Lowpass;
    /// <summary>
    /// Eco: retraso en pasos y ganancia de la primera repetición (3
    /// repeticiones: g, g², g³). 0: sin eco.
    /// </summary>
    public readonly long EchoSteps;
    public readonly double EchoGain;
    /// <summary>Semitonos que se suman a cada nota (doblar una melodía 8va abajo).</summary>
    public readonly long Transpose;
    /// <summary>
    /// Rasgueo (s): las notas simultáneas de un paso (`C5+E5+G5`) no
    /// entran juntas sino escalonadas cada [strum] s, como las cuerdas de
    /// un charango; un golpe sí y otro no va hacia arriba (orden inverso).
    /// 0: todas juntas.
    /// </summary>
    public readonly double Strum;

    public Instrument(global::Worldloom.Features.Audio.Domain.Music.Voice voice, double volume = 0.2, double attack = 0.005, double decay = 0.1, double sustain = 0.7, double release = 0.05, double gate = 1.0, double vibratoRate = 0.0, double vibratoDepth = 0.0, double vibratoDelay = 0.0, double breath = 0.0, double scoop = 0.0, double lowpass = 0.0, long echoSteps = 0, double echoGain = 0.0, long transpose = 0, double strum = 0.0)
    {
        this.Voice = voice;
        this.Volume = volume;
        this.Attack = attack;
        this.Decay = decay;
        this.Sustain = sustain;
        this.Release = release;
        this.Gate = gate;
        this.VibratoRate = vibratoRate;
        this.VibratoDepth = vibratoDepth;
        this.VibratoDelay = vibratoDelay;
        this.Breath = breath;
        this.Scoop = scoop;
        this.Lowpass = lowpass;
        this.EchoSteps = echoSteps;
        this.EchoGain = echoGain;
        this.Transpose = transpose;
        this.Strum = strum;
    }

    /// <summary>El mismo instrumento con algunos parámetros cambiados.</summary>
    public Instrument CopyWith(double? volume = default, double? attack = default, double? decay = default, double? sustain = default, double? release = default, double? gate = default, double? vibratoRate = default, double? vibratoDepth = default, double? vibratoDelay = default, double? breath = default, double? scoop = default, double? lowpass = default, double? echoGain = default, long? echoSteps = default, long? transpose = default, double? strum = default)
    {
        return new Instrument(voice: Voice, volume: volume ?? this.Volume, attack: attack ?? this.Attack, decay: decay ?? this.Decay, sustain: sustain ?? this.Sustain, release: release ?? this.Release, gate: gate ?? this.Gate, vibratoRate: vibratoRate ?? this.VibratoRate, vibratoDepth: vibratoDepth ?? this.VibratoDepth, vibratoDelay: vibratoDelay ?? this.VibratoDelay, breath: breath ?? this.Breath, scoop: scoop ?? this.Scoop, lowpass: lowpass ?? this.Lowpass, echoGain: echoGain ?? this.EchoGain, echoSteps: echoSteps ?? this.EchoSteps, transpose: transpose ?? this.Transpose, strum: strum ?? this.Strum);
    }

    /// <summary>Lo que puede sonar después del final de una nota (s).</summary>
    public double Tail
    {
        get => Release + 0.01 + 6L * Strum;
    }

    /// <summary>Texto estable con todos los parámetros (para la firma de la pieza).</summary>
    public string Signature
    {
        get => ($"{D.S(Voice)}/{D.S(Volume)}/{D.S(Attack)}/{D.S(Decay)}/{D.S(Sustain)}/{D.S(Release)}/" + $"{D.S(Gate)}/{D.S(VibratoRate)}/{D.S(VibratoDepth)}/{D.S(VibratoDelay)}/{D.S(Breath)}/{D.S(Scoop)}/" + $"{D.S(Lowpass)}/{EchoSteps}/{D.S(EchoGain)}/{Transpose}" + $"{((Strum > 0L) ? $"/strum{D.S(Strum)}" : "")}");
    }
}

/// <summary>
/// Un evento de la partitura: [midi] (nota) o [drum] (golpe), desde el
/// paso [start] durante [length] pasos.
/// </summary>
public partial class NoteEvent
{
    public readonly long Start;
    public readonly long Length;
    public readonly long? Midi;
    public readonly string Drum;

    public NoteEvent(long start, long length, long? midi = default, string drum = null)
    {
        this.Start = start;
        this.Length = length;
        this.Midi = midi;
        this.Drum = drum;
    }

    public override string ToString()
    {
        return $"NoteEvent({Start}, {Length}, {D.S((object)Midi ?? Drum)})";
    }

    public override bool Equals(object other)
    {
        return (other is NoteEvent) && (((NoteEvent)other).Start == Start) && (((NoteEvent)other).Length == Length) && (((NoteEvent)other).Midi == Midi) && (((NoteEvent)other).Drum == Drum);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Start, Length, Midi, Drum));
    }

    public static bool operator ==(NoteEvent a, NoteEvent b) => D.Eq(a, b);
    public static bool operator !=(NoteEvent a, NoteEvent b) => !D.Eq(a, b);
}

/// <summary>Un canal de la pieza: instrumento + partitura ya leída.</summary>
public partial class Track
{
    public readonly string Name;
    public readonly global::Worldloom.Features.Audio.Domain.Music.Instrument Instrument;
    public readonly double Gain;
    /// <summary>Largo en pasos.</summary>
    public readonly long Steps;
    /// <summary>Eventos en orden de inicio.</summary>
    public readonly DartList<NoteEvent> Events;

    public Track(string name, global::Worldloom.Features.Audio.Domain.Music.Instrument instrument, string score, double gain = 1.0) : this(default(CtorPrivate), name, instrument, ScoreLib.ParseScore(score), gain)
    {
    }

    /// <summary>Pista de batería.</summary>
    public struct CtorDrums { }
    public Track(CtorDrums _, string name, string score, double gain = 1.0) : this(default(CtorPrivate), name, new global::Worldloom.Features.Audio.Domain.Music.Instrument(voice: Voice.Drums, volume: 1.0), ScoreLib.ParseScore(score, drums: true), gain)
    {
    }

    public struct CtorPrivate { }
    public Track(CtorPrivate _, string name, global::Worldloom.Features.Audio.Domain.Music.Instrument instrument, (DartList<NoteEvent> Events, long Steps) parsed, double gain)
    {
        this.Name = name;
        this.Instrument = instrument;
        this.Gain = gain;
        this.Steps = parsed.Steps;
        this.Events = DartList<NoteEvent>.Unmodifiable(parsed.Events);
    }

    public bool IsDrums
    {
        get => Instrument.Voice == Voice.Drums;
    }

    public string Signature
    {
        get => $"{Name}|{Instrument.Signature}|{D.S(Gain)}|{Steps}|{Events.Join(",")}";
    }
}

/// <summary>Una pieza: tempo, pistas y si es un bucle o un jingle.</summary>
public partial class Song
{
    public readonly string Id;
    public readonly string Title;
    public readonly double Bpm;
    /// <summary>Pasos por pulso (4 = semicorcheas en 4/4; 3 en 6/8; 2 en 3/4).</summary>
    public readonly long StepsPerBeat;
    public readonly long BeatsPerBar;
    public readonly DartList<Track> Tracks;
    /// <summary>Bucle (fondo) o jingle (una vez).</summary>
    public readonly bool Loop;
    /// <summary>Pico de la mezcla normalizada.</summary>
    public readonly double Peak;
    /// <summary>Largo en pasos (todas las pistas miden lo mismo).</summary>
    public readonly long Steps;

    public Song(string id, string title, double bpm, DartList<Track> tracks, long stepsPerBeat = 4, long beatsPerBar = 4, bool loop = true, double peak = 0.5)
    {
        this.Id = id;
        this.Title = title;
        this.Bpm = bpm;
        this.StepsPerBeat = stepsPerBeat;
        this.BeatsPerBar = beatsPerBar;
        this.Tracks = tracks;
        this.Loop = loop;
        this.Peak = peak;
        this.Steps = tracks.IsEmpty ? 0L : ((Track)(object)tracks.First).Steps;
        foreach (var t in Tracks)
        {
            if (t.Steps != Steps)
            {
                throw new DartArgumentError(($"{Id}: la pista {t.Name} mide {t.Steps} pasos y " + $"{((Track)(object)Tracks.First).Name} {Steps}"));
            }
        }
    }

    public long StepsPerBar
    {
        get => StepsPerBeat * BeatsPerBar;
    }

    public long Bars
    {
        get => D.DivInt(Steps, StepsPerBar);
    }

    /// <summary>Segundos por paso (nominal).</summary>
    public double StepSeconds
    {
        get => (60L / Bpm) / StepsPerBeat;
    }

    /// <summary>Muestras por paso a [sampleRate] (entero: bucles exactos).</summary>
    public long SamplesPerStep(long sampleRate)
    {
        return D.Round((StepSeconds * sampleRate));
    }

    /// <summary>Largo nominal (s) de la partitura (sin colas).</summary>
    public double Seconds
    {
        get => Steps * StepSeconds;
    }

    /// <summary>La misma pieza con solo la pista [name] (para medir niveles).</summary>
    public Song Solo(string name)
    {
        return new Song(id: Id, title: Title, bpm: Bpm, stepsPerBeat: StepsPerBeat, beatsPerBar: BeatsPerBar, tracks: D.Build(new DartList<Track>(), l1_ =>
        {
            foreach (var t in Tracks)
            {
                if (t.Name == name)
                {
                    l1_.Add(t);
                }
            }
        }), loop: Loop, peak: Peak);
    }

    /// <summary>
    /// Texto estable de toda la partitura (cambia si cambia cualquier
    /// nota o parámetro).
    /// </summary>
    public string Signature
    {
        get => ($"{Id}|{D.S(Bpm)}|{StepsPerBeat}|{D.S(Loop)}|{D.S(Peak)}|" + $"{Tracks.Map((System.Func<Track, string>)((Track t) => t.Signature)).Join("#")}");
    }

    /// <summary>Hash FNV-1a de 32 bits de [signature], en hex (nombre de caché).</summary>
    public string Hash
    {
        get
        {
            long h = 0x811c9dc5L;
            foreach (long c in DartString.CodeUnits(Signature))
            {
                h ^= c;
                h = (h * 0x01000193) & 0xffffffffL;
            }
            return DartString.PadLeft(D.ToRadixString(h, 16L), 8L, "0");
        }
    }
}

/// <summary>
/// Un tema de §8.8: frases cortas que se eligen al azar, con silencios
/// al azar entre ellas (`audio.md` §8.8.2).
/// </summary>
public partial class Piece
{
    public readonly string Id;
    public readonly string Title;
    /// <summary>Las frases (canciones sin bucle).</summary>
    public readonly DartList<Song> Phrases;
    /// <summary>Silencio (s) entre el final de una frase y la siguiente.</summary>
    public readonly double GapMin;
    /// <summary>Silencio (s) entre el final de una frase y la siguiente.</summary>
    public readonly double GapMax;
    /// <summary>Silencio (s) antes de la primera frase.</summary>
    public readonly double StartMin;
    /// <summary>Silencio (s) antes de la primera frase.</summary>
    public readonly double StartMax;
    /// <summary>Semilla del azar (determinista).</summary>
    public readonly long Seed;

    public Piece(string id, string title, DartList<Song> phrases, double gapMin, double gapMax, double startMin = 2.0, double startMax = 5.0, long seed = 1)
    {
        this.Id = id;
        this.Title = title;
        this.Phrases = phrases;
        this.GapMin = gapMin;
        this.GapMax = gapMax;
        this.StartMin = startMin;
        this.StartMax = startMax;
        this.Seed = seed;
        if (Phrases.IsEmpty)
        {
            throw new DartArgumentError($"{Id}: sin frases");
        }
        foreach (var p in Phrases)
        {
            if (p.Steps <= 0 || p.Loop)
            {
                throw new DartArgumentError(($"{Id}: la frase {p.Id} tiene que medir algo y no " + "ser un bucle"));
            }
        }
        if (GapMax < GapMin || StartMax < StartMin)
        {
            throw new DartArgumentError($"{Id}: rango de silencio al revés");
        }
    }
}
public static partial class ScoreLib
{
    /// <summary>Golpes del kit de batería (`b` bombo legüero, `a` su aro).</summary>
    public static readonly DartSet<string> KDrumTokens = DartSet<string>.Of(new string[] { "k", "s", "h", "o", "t", "T", "c", "r", "q", "b", "a" });
    public static readonly DartMap<string, long> _pitchClass = new DartMap<string, long>
    {
        { "C", 0L },
        { "D", 2L },
        { "E", 4L },
        { "F", 5L },
        { "G", 7L },
        { "A", 9L },
        { "B", 11L },
    };
    public static readonly DartRegExp _noteRe = new DartRegExp("^([A-G])([#b]?)(-?\\d)$");
    public static readonly DartList<string> _sharpNames = DartList<string>.Unmodifiable(new string[]
    {
        "C",
        "C#",
        "D",
        "D#",
        "E",
        "F",
        "F#",
        "G",
        "G#",
        "A",
        "A#",
        "B",
    });

    /// <summary>
    /// MIDI de un nombre de nota (`C4` = 60, `F#3`, `Bb5`). `null` si no es
    /// una nota.
    /// </summary>
    public static long? NoteToMidi(string name)
    {
        var m = ScoreLib._noteRe.FirstMatch(name);
        if (m is null)
        {
            return null;
        }
        long acc = ((long)(m.Group(2L) switch
        {
            "#" => 1L,
            "b" => -1L,
            _ => 0L,
        }));
        return 12 * (DartInt.Parse(m.Group(3L)) + 1) + ScoreLib._pitchClass.Get(m.Group(1L)).Value + acc;
    }

    /// <summary>Nombre (con sostenidos) de un MIDI.</summary>
    public static string MidiToNote(long midi)
    {
        return $"{ScoreLib._sharpNames[D.Mod(midi, 12)]}{(D.DivInt(midi, 12)) - 1}";
    }

    /// <summary>Frecuencia (Hz) de un MIDI, La4 = 440.</summary>
    public static double MidiToHz(double midi)
    {
        return 440.0 * D.Pow(2L, (midi - 69L) / 12L);
    }

    /// <summary>
    /// Pasos y eventos de un texto de partitura (§ 2 de music.md). Lanza
    /// [FormatException] con el token culpable.
    /// </summary>
    public static (DartList<NoteEvent> Events, long Steps) ParseScore(string score, bool drums = false)
    {
        DartList<NoteEvent> events = new DartList<NoteEvent>();
        long step = 0;
        // Índices (en events) de las notas del último token sonoro, para ligar.
        DartList<long> last = new DartList<long>();
        foreach (var raw in DartString.Split(score, new DartRegExp("\\s+")))
        {
            if (DartString.IsEmpty(raw) || (raw == "|"))
            {
                continue;
            }
            var token = raw;
            long n = 1;
            long colon = DartString.LastIndexOf(raw, ":");
            if (colon > 0)
            {
                token = DartString.Substring(raw, 0L, colon);
                n = DartInt.TryParse(DartString.Substring(raw, colon + 1)) ?? throw new DartFormatException("duración inválida", raw);
                if (n <= 0)
                {
                    throw new DartFormatException("duración inválida", raw);
                }
            }
            if (token == ".")
            {
                last = new DartList<long>();
            }
            else if (token == "-")
            {
                if (last.IsEmpty && (!drums))
                {
                    throw new DartFormatException("liga sin nota", raw);
                }
                foreach (long i in last)
                {
                    var e = events[i];
                    events[i] = new NoteEvent(e.Start, e.Length + n, midi: e.Midi, drum: e.Drum);
                }
            }
            else
            {
                last = new DartList<long>();
                foreach (var part in DartString.Split(token, "+"))
                {
                    if (drums)
                    {
                        if (!ScoreLib.KDrumTokens.Contains(part))
                        {
                            throw new DartFormatException("golpe desconocido", raw);
                        }
                        last.Add(events.Length);
                        events.Add(new NoteEvent(step, n, drum: part));
                    }
                    else
                    {
                        long midi = ScoreLib.NoteToMidi(part) ?? throw new DartFormatException("nota desconocida", raw);
                        last.Add(events.Length);
                        events.Add(new NoteEvent(step, n, midi: midi));
                    }
                }
            }
            step += n;
        }
        return (Events: events, Steps: step);
    }
}
