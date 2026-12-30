// Traducido de features/audio/domain/music/synth.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music;


/// <summary>Ruido blanco determinista (xorshift), en −1..1.</summary>
public partial class Noise
{
    public long _s;

    public Noise(long _s)
    {
        this._s = _s;
    }

    public double Next()
    {
        long x = _s;
        x ^= (D.Shl(x, 13)) & 0xffffffffL;
        x ^= D.Shr(x, 17);
        x ^= (D.Shl(x, 5)) & 0xffffffffL;
        _s = x & 0xffffffffL;
        return ((double)_s / 0x7fffffff) - 1.0;
    }
}

/// <summary>Una nota (o golpe) que suena.</summary>
public partial class Note
{
    public readonly Instrument Ins;
    public readonly double Freq;
    public readonly double Amp;
    public readonly double Pan;
    /// <summary>
    /// Fuerza del golpe (toque humano, ~0,88..1,12): el piano suena más
    /// opaco cuanto más suave.
    /// </summary>
    public readonly double Vel;
    public readonly string Drum;
    /// <summary>Muestras hasta que empieza y muestras que se sostiene.</summary>
    public long Delay;
    public readonly long Gate;
    public readonly Noise _noise;
    public double _gl;
    public double _gr;
    public long _age = 0;
    public bool Done = false;
    public double _relFrom = -1.0;
    public long _relAge = 0;
    public double _ph1 = 0.0;
    public double _ph2 = 0.0;
    public double _lp = 0.0;
    public double _lp2 = 0.0;
    public double _env = 0.0;
    // Piano (§8.8.5): golpe que cae rápido, cola larga y brillo que se
    // apaga, como multiplicadores por muestra (sin `exp` por muestra).
    public double _ph3 = 0.0;
    // Piano (§8.8.5): golpe que cae rápido, cola larga y brillo que se
    // apaga, como multiplicadores por muestra (sin `exp` por muestra).
    public double _fast = 1.0;
    // Piano (§8.8.5): golpe que cae rápido, cola larga y brillo que se
    // apaga, como multiplicadores por muestra (sin `exp` por muestra).
    public double _slow = 1.0;
    // Piano (§8.8.5): golpe que cae rápido, cola larga y brillo que se
    // apaga, como multiplicadores por muestra (sin `exp` por muestra).
    public double _bright = 1.0;
    public double _kFast = 1.0;
    public double _kSlow = 1.0;
    public double _kBright = 1.0;
    // Cuerda pulsada (Karplus-Strong).
    public double[] _ks;
    public long _ksPos = 0;
    public double _ksLoss = 1.0;

    public Note(Instrument ins, double freq, double amp, double pan, long delay, long gate, long seed, string drum = null, double vel = 1.0)
    {
        this.Ins = ins;
        this.Freq = freq;
        this.Amp = amp;
        this.Pan = pan;
        this.Delay = delay;
        this.Gate = gate;
        this.Drum = drum;
        this.Vel = vel;
        this._noise = new Noise(seed | 1);
        double p = (D.Clamp((double)Pan, 0.0, 1.0) * System.Math.PI) / 2L;
        _gl = System.Math.Cos(p);
        _gr = System.Math.Sin(p);
        if (Ins.Voice == Voice.Harp)
        {
            _initString();
        }
        if (Ins.Voice == Voice.Piano)
        {
            _initPiano();
        }
    }

    public void _initPiano()
    {
        // La cola: [Instrument.decay] s en una nota media; los graves duran
        // más (×1,4) y los agudos menos (×0,6).
        double pitch = D.Clamp((double)((1000L - Freq) / 900L), 0.0, 1.0);
        double tail = System.Math.Max(0.3, Ins.Decay) * (0.6 + 0.8 * pitch);
        _kFast = System.Math.Exp((-1L) / (0.3 * SynthLib.MusicRate));
        _kSlow = System.Math.Exp((-1L) / (tail * SynthLib.MusicRate));
        _kBright = System.Math.Exp((double)(-3) / SynthLib.MusicRate);
    }

    public void _initString()
    {
        long n = System.Math.Max(2L, D.Round(((SynthLib.MusicRate / Freq) - 0.5)));
        double[] buf = new double[n];
        // Ruido algo filtrado: el pulsado de una cuerda de tripa, no metálico.
        double lp = 0.0;
        for (long i = 0; i < n; i++)
        {
            lp += (_noise.Next() - lp) * 0.5;
            buf[i] = lp;
        }
        _ks = buf;
        // Que se apague a 1/1000 en ~1,6 s (los graves un poco más).
        double t60 = 1.6 + (120L / Freq);
        _ksLoss = System.Math.Exp(System.Math.Log(0.001) / (t60 * Freq));
    }

    /// <summary>Envolvente ADSR (lineal, como Ecos) en el segundo [t].</summary>
    public double _adsr(double t)
    {
        double a = System.Math.Max(Ins.Attack, 0.001);
        if (t < a)
        {
            return t / a;
        }
        double d = System.Math.Max(Ins.Decay, 0.001);
        if (t < a + d)
        {
            return 1L - (((1L - Ins.Sustain) * (t - a)) / d);
        }
        return Ins.Sustain;
    }

    /// <summary>Suma [frames] muestras en [l] y [r] desde [offset], × [gain].</summary>
    public void Render(double[] l, double[] r, long offset, long frames, double gain)
    {
        long i = offset;
        long end = offset + frames;
        if (Delay > 0)
        {
            long skip = System.Math.Min(Delay, frames);
            Delay -= skip;
            i += skip;
        }
        double g = Amp * gain;
        for (; i < end; i++)
        {
            double s = _sample();
            if (Done)
            {
                return;
            }
            l[i] += s * g * _gl;
            r[i] += s * g * _gr;
        }
    }

    public double _sample()
    {
        double t = (double)_age / SynthLib.MusicRate;
        _age++;
        if (Drum is not null)
        {
            return _drum(t);
        }
        // Envolvente con su suelta al pasar la compuerta.
        double env = default;
        if (_age <= Gate)
        {
            if (Ins.Voice == Voice.Piano)
            {
                env = ((t < 0.003) ? (double)(t / 0.003) : (double)(1L)) * (0.5 * _fast + 0.5 * _slow);
                _fast *= _kFast;
                _slow *= _kSlow;
            }
            else
            {
                env = _adsr(t);
            }
            _env = env;
        }
        else
        {
            if (_relFrom < 0L)
            {
                _relFrom = _env;
            }
            double rel = System.Math.Max(Ins.Release, 0.02) + (((Ins.Voice == Voice.Harp) || (Ins.Voice == Voice.Piano)) ? (double)(0.25) : (double)(0L));
            double k = 1L - (_relAge / (rel * SynthLib.MusicRate));
            _relAge++;
            if (k <= 0L)
            {
                Done = true;
                return 0.0;
            }
            env = _relFrom * k;
        }
        switch (Ins.Voice)
        {
            case var c1_ when c1_ == Voice.Harp:
                double[] b = _ks;
                long n = b.Length;
                double y = b[_ksPos];
                double next = b[((_ksPos + 1) == n) ? 0L : _ksPos + 1];
                b[_ksPos] = (y + next) * 0.5 * _ksLoss;
                _ksPos = ((_ksPos + 1) == n) ? 0L : _ksPos + 1;
                // La cuerda tiene su propia caída: la envolvente solo la apaga.
                double hold = (_age <= Gate) ? 1.0 : env / System.Math.Max(_relFrom, 1e-6);
                if (_age > SynthLib.MusicRate * 4)
                {
                    Done = true;
                }
                // (Niveles medidos por pista contra la ocarina: `audio.md` §8.3.)
                return y * 4.0 * hold;
            case var c2_ when c2_ == Voice.Ocarina:
            case var c3_ when c3_ == Voice.Flute:
                double f = _pitch(t);
                _ph1 += f / SynthLib.MusicRate;
                bool flute = Ins.Voice == Voice.Flute;
                double tone = flute ? SynthLib._sin(_ph1) + 0.05 * SynthLib._sin(2L * _ph1) + 0.14 * SynthLib._sin(3L * _ph1) : SynthLib._sin(_ph1) + 0.08 * SynthLib._sin(2L * _ph1) + 0.03 * SynthLib._sin(3L * _ph1);
                // Soplo: ruido filtrado, más al empezar la nota.
                _lp += (_noise.Next() - _lp) * (flute ? 0.22 : 0.15);
                double puff = 1L + 2L * System.Math.Max(0.0, 1L - (t / 0.08));
                return (tone + _lp * Ins.Breath * (flute ? 4L : 3L) * puff) * env;
            case var c4_ when c4_ == Voice.Strings:
                double f2 = _pitch(t);
                _ph1 += (f2 * 1.0015) / SynthLib.MusicRate;
                _ph2 += (f2 * 0.9985) / SynthLib.MusicRate;
                double s = 0.0;
                double w = 1.0;
                for (long k = 1; k <= 6; k++)
                {
                    s += ((SynthLib._sin(k * _ph1) + SynthLib._sin(k * _ph2)) * w) / k;
                    w *= 0.82;
                }
                double cut = (Ins.Lowpass > 0L) ? Ins.Lowpass : 3000.0;
                _lp += (s * 0.6 - _lp) * SynthLib._lpCoef(cut);
                return _lp * env;
            case var c5_ when c5_ == Voice.Horn:
                double f3 = _pitch(t);
                _ph1 += f3 / SynthLib.MusicRate;
                // El brillo se abre con la nota.
                double bright = 0.3 + 0.35 * System.Math.Min(1.0, t / 0.08) * env;
                double s2 = 0.0;
                double w2 = 1.0;
                for (long k = 1; k <= 8; k++)
                {
                    s2 += (SynthLib._sin(k * _ph1) * w2) / k;
                    w2 *= bright;
                }
                return s2 * 0.8 * env;
            case var c6_ when c6_ == Voice.Piano:
                // Dos cuerdas apenas desafinadas (±0,1 %: el batido lento) y un
                // 2.º parcial algo inarmónico, como una cuerda de verdad.
                _ph1 += (Freq * 1.001) / SynthLib.MusicRate;
                _ph2 += (Freq * 0.999) / SynthLib.MusicRate;
                _ph3 += (Freq * 2.003) / SynthLib.MusicRate;
                // FM (relación 1): el índice baja con la nota y con un golpe suave.
                double index = 0.06 + 0.16 * Vel * _bright;
                _bright *= _kBright;
                double s3 = SynthLib._sin(_ph1 + index * SynthLib._sin(_ph1)) + SynthLib._sin(_ph2 + index * SynthLib._sin(_ph2)) + 0.22 * _bright * SynthLib._sin(_ph3);
                // Martillo: un soplo de ruido grave en los primeros 12 ms.
                double hammer = 0.0;
                if (t < 0.012)
                {
                    _lp += (_noise.Next() - _lp) * 0.2;
                    hammer = _lp * 0.5 * Vel * (1L - (t / 0.012));
                }
                return s3 * 0.5 * env + hammer;
            case var c7_ when c7_ == Voice.Bass:
                _ph1 += _pitch(t) / SynthLib.MusicRate;
                return (SynthLib._sin(_ph1) + 0.25 * SynthLib._sin(2L * _ph1) + 0.08 * SynthLib._sin(3L * _ph1)) * env * 0.6;
            case var c8_ when c8_ == Voice.Drums:
                return 0.0;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>La altura con scoop (entra desde abajo) y vibrato retrasado.</summary>
    public double _pitch(double t)
    {
        double f = Freq;
        if (Ins.Scoop > 0L && t < 0.05)
        {
            f *= D.Pow(2L, ((-Ins.Scoop) * (1L - (t / 0.05))) / 12L);
        }
        if (Ins.VibratoDepth > 0L && t > Ins.VibratoDelay)
        {
            double ramp = System.Math.Min(1.0, (t - Ins.VibratoDelay) / 0.2);
            f *= 1L + Ins.VibratoDepth * ramp * SynthLib._sin(Ins.VibratoRate * t);
        }
        return f;
    }

    /// <summary>
    /// Percusión suave: bombos y toms de seno que cae, el resto ruido
    /// filtrado.
    /// </summary>
    public double _drum(double t)
    {
        if (t > 2.5)
        {
            Done = true;
            return 0.0;
        }
        double n = _noise.Next();
        _lp += (n - _lp) * 0.3;
        _lp2 += (_lp - _lp2) * 0.08;
        double hp = n - _lp;
        double band = _lp - _lp2;
        double tone(double f0, double f1, double fall)
        {
            double f = f1 + (f0 - f1) * System.Math.Exp((-t) * fall);
            _ph1 += f / SynthLib.MusicRate;
            return SynthLib._sin(_ph1);
        }
        double v = ((double)(Drum switch
        {
            "k" => tone(110.0, 48.0, 25.0) * System.Math.Exp((-t) * 9L) * 0.9 + band * System.Math.Exp((-t) * 120L) * 0.3,
            "b" => tone(75.0, 45.0, 14.0) * System.Math.Exp((-t) * 5L) * 0.9,
            "s" => band * System.Math.Exp((-t) * 18L) * 1.2 + tone(190.0, 170.0, 30.0) * System.Math.Exp((-t) * 30L) * 0.25,
            "h" => hp * System.Math.Exp((-t) * 60L) * 0.3,
            "o" => hp * System.Math.Exp((-t) * 10L) * 0.22,
            "t" => tone(170.0, 120.0, 12.0) * System.Math.Exp((-t) * 8L) * 0.7,
            "T" => tone(125.0, 85.0, 12.0) * System.Math.Exp((-t) * 7L) * 0.75,
            "c" => hp * System.Math.Exp((-t) * 2.5) * 0.16,
            "r" => tone(2900.0, 2900.0, 1.0) * System.Math.Exp((-t) * 4L) * 0.06 + hp * System.Math.Exp((-t) * 6L) * 0.06,
            "q" => hp * System.Math.Min(1.0, t / 0.01) * System.Math.Exp((-t) * 25L) * 0.25,
            "a" => band * System.Math.Exp((-t) * 80L) * 0.6 + tone(1700.0, 1700.0, 1.0) * System.Math.Exp((-t) * 60L) * 0.15,
            _ => 0.0,
        }));
        if (t > 0.05 && System.Math.Abs(v) < 1e-5 && (Drum != "c"))
        {
            Done = true;
        }
        return v * 0.6;
    }
}

/// <summary>Toca una pieza en bucle, con exactitud de muestra.</summary>
public partial class SongPlayer
{
    /// <summary>Tope de voces a la vez (`audio.md` §8.5).</summary>
    public const long MaxVoices = 48;
    public readonly global::Worldloom.Features.Audio.Domain.Music.Song Song;
    public readonly long _sps;
    public readonly DartList<long> _next;
    public readonly DartList<bool> _strumFlip;
    public readonly DartList<Note> _notes = new DartList<Note>();
    public long _pos = 0;
    public long _seed = 1;
    /// <summary>Azar del toque humano del piano (determinista por [seed]).</summary>
    public long _human;

    public SongPlayer(global::Worldloom.Features.Audio.Domain.Music.Song song, long seed = 1)
    {
        this.Song = song;
        this._human = ((seed * 2654435761L + 12345) & 0x7fffffff) | 1;
        this._sps = song.SamplesPerStep(SynthLib.MusicRate);
        this._next = DartList<long>.Filled(song.Tracks.Length, 0L);
        this._strumFlip = DartList<bool>.Filled(song.Tracks.Length, false);
    }

    public double _rand()
    {
        long x = _human;
        x ^= (D.Shl(x, 13)) & 0x7fffffff;
        x ^= D.Shr(x, 17);
        x ^= (D.Shl(x, 5)) & 0x7fffffff;
        _human = (x == 0) ? 1L : x;
        return (double)_human / 0x7fffffff;
    }

    /// <summary>Muestras de una vuelta.</summary>
    public long LoopLength
    {
        get => Song.Steps * _sps;
    }

    /// <summary>Muestra dentro de la vuelta.</summary>
    public long Position
    {
        get => _pos;
    }

    public long Voices
    {
        get => _notes.Length;
    }

    /// <summary>
    /// Una pieza sin bucle que ya llegó al final (sus notas pueden seguir
    /// sonando).
    /// </summary>
    public bool Finished
    {
        get => (!Song.Loop) && _pos >= LoopLength;
    }

    /// <summary>Terminada y sin nada sonando.</summary>
    public bool Silent
    {
        get => Finished && _notes.IsEmpty;
    }

    /// <summary>Desde el principio y sin nada sonando.</summary>
    public void Restart()
    {
        _pos = 0L;
        _notes.Clear();
        _next.FillRange(0L, _next.Length, 0L);
    }

    /// <summary>Suma [frames] muestras de la pieza en [l] y [r] desde [offset].</summary>
    public void Render(double[] l, double[] r, long offset, long frames, double gain)
    {
        long done = 0;
        while (done < frames)
        {
            if (Finished)
            {
                // Sin bucle: después del final solo resuenan las colas.
                foreach (var note in _notes)
                {
                    note.Render(l, r, offset + done, frames - done, gain);
                }
                _notes.RemoveWhere((Note x) => x.Done);
                return;
            }
            long room = LoopLength - _pos;
            long n = System.Math.Min(frames - done, room);
            _spawn(_pos, _pos + n);
            foreach (var note in _notes)
            {
                note.Render(l, r, offset + done, n, gain);
            }
            _notes.RemoveWhere((Note x) => x.Done);
            _pos += n;
            done += n;
            if (_pos >= LoopLength && Song.Loop)
            {
                _pos = 0L;
                _next.FillRange(0L, _next.Length, 0L);
            }
        }
    }

    /// <summary>Arranca las notas que empiezan en [from, to) de la vuelta.</summary>
    public void _spawn(long from, long to)
    {
        var tracks = Song.Tracks;
        for (long ti = 0; ti < tracks.Length; ti++)
        {
            var track = tracks[ti];
            var ev = track.Events;
            var ins = track.Instrument;
            // Paneo: la melodía al centro, el resto un poco a cada lado (el
            // piano va por altura, abajo).
            double trackPan = (ti == 0) ? 0.5 : 0.5 + (D.IsOdd(ti) ? -1L : 1L) * (0.12 + 0.04 * (D.Mod(ti, 3)));
            bool piano = ins.Voice == Voice.Piano;
            long lastStart = -1;
            long chordIndex = 0;
            while (_next[ti] < ev.Length)
            {
                var e = ev[_next[ti]];
                long at = e.Start * _sps;
                if (at >= to)
                {
                    break;
                }
                _next[ti]++;
                if (at < from)
                {
                    continue;
                }
                if (e.Start != lastStart)
                {
                    lastStart = e.Start;
                    chordIndex = 0L;
                    _strumFlip[ti] = !_strumFlip[ti];
                }
                else
                {
                    chordIndex++;
                }
                long strum = (ins.Strum > 0L) ? D.Round((ins.Strum * SynthLib.MusicRate * (_strumFlip[ti] ? chordIndex : 6 - chordIndex))) : 0L;
                long? midi = e.Midi;
                double freq = (midi is null) ? 0.0 : ScoreLib.MidiToHz(midi.Value + ins.Transpose);
                long gate = System.Math.Max(1L, D.Round((e.Length * _sps * ins.Gate)));
                // Piano: graves a la izquierda, agudos a la derecha (±0,25), y
                // toque humano: fuerza ±12 % y entrada 0–16 ms (§8.8.5).
                double pan = (piano && (midi is not null)) ? 0.5 + D.Clamp((double)((double)(midi.Value + ins.Transpose - 60) / 36), -1.0, 1.0) * 0.25 : trackPan;
                double vel = piano ? 1L + (_rand() * 2L - 1L) * 0.12 : 1.0;
                long lag = piano ? D.Round((_rand() * 0.016 * SynthLib.MusicRate)) : 0L;
                // Muestras desde el principio de este tramo.
                long delay = at - from + strum + lag;
                _add(new Note(ins: ins, freq: freq, amp: ins.Volume * track.Gain * vel, pan: pan, delay: delay, gate: gate, seed: _seed++ * 2654435761L, drum: e.Drum, vel: vel));
                // Eco: tres repeticiones que se apagan.
                if (ins.EchoSteps > 0 && ins.EchoGain > 0L)
                {
                    double g = 1.0;
                    for (long k = 1; k <= 3; k++)
                    {
                        g *= ins.EchoGain;
                        _add(new Note(ins: ins, freq: freq, amp: ins.Volume * track.Gain * vel * g, pan: pan + (D.IsOdd(k) ? 0.15 : -0.15), delay: delay + k * ins.EchoSteps * _sps, gate: gate, seed: _seed++ * 2654435761L, drum: e.Drum, vel: vel));
                    }
                }
            }
        }
    }

    public void _add(Note n)
    {
        if (_notes.Length >= MaxVoices)
        {
            _notes.RemoveAt(0L);
        }
        _notes.Add(n);
    }
}

/// <summary>Reverb de sala grande (Freeverb chico: 4 peines + 2 pasatodo por lado).</summary>
public partial class Reverb
{
    public readonly double Wet;
    public readonly double _feedback;
    /// <summary>Cuánto apaga los agudos de la cola.</summary>
    public readonly double Damp;
    public readonly DartList<double[]> _combs = new DartList<double[]>();
    public readonly DartList<double[]> _alls = new DartList<double[]>();
    public DartList<long> _combPos;
    public DartList<long> _allPos;
    public double[] _combStore;

    public Reverb(double wet = 0.28, double room = 0.84, double damp = 0.25)
    {
        this.Wet = wet;
        this.Damp = damp;
        this._feedback = room;
        foreach (long side in DartList<long>.Of(new long[] { 0L, 23L }))
        {
            foreach (long len in DartList<long>.Unmodifiable(new long[] { 1116L, 1188L, 1277L, 1356L }))
            {
                _combs.Add(new double[len + side]);
            }
            foreach (long len in DartList<long>.Unmodifiable(new long[] { 556L, 441L }))
            {
                _alls.Add(new double[len + side]);
            }
        }
        _combPos = DartList<long>.Filled(_combs.Length, 0L);
        _combStore = new double[_combs.Length];
        _allPos = DartList<long>.Filled(_alls.Length, 0L);
    }

    /// <summary>Pasa [l] y [r] (en el lugar) por la sala.</summary>
    public void Process(double[] l, double[] r, long frames)
    {
        for (long i = 0; i < frames; i++)
        {
            double input = (l[i] + r[i]) * 0.03;
            l[i] += _side(0L, input) * Wet;
            r[i] += _side(1L, input) * Wet;
        }
    }

    public double _side(long side, double input)
    {
        double @out = 0.0;
        for (long c = side * 4; c < side * 4 + 4; c++)
        {
            double[] buf = _combs[c];
            long p = _combPos[c];
            double y = buf[p];
            _combStore[c] = y * (1L - Damp) + _combStore[c] * Damp;
            buf[p] = input + _combStore[c] * _feedback;
            _combPos[c] = ((p + 1) == buf.Length) ? 0L : p + 1;
            @out += y;
        }
        for (long a = side * 2; a < side * 2 + 2; a++)
        {
            double[] buf = _alls[a];
            long p = _allPos[a];
            double b = buf[p];
            buf[p] = @out + b * 0.5;
            _allPos[a] = ((p + 1) == buf.Length) ? 0L : p + 1;
            @out = b - @out;
        }
        return @out;
    }
}

/// <summary>
/// Toca un [Piece] (§8.8.2): silencio inicial, una frase al azar (nunca
/// la última ni la anterior), un silencio al azar de su rango y otra
/// frase. Las colas de una frase siguen sonando en el silencio.
/// </summary>
public partial class PiecePlayer
{
    public readonly global::Worldloom.Features.Audio.Domain.Music.Piece Piece;
    public long _rng;
    /// <summary>Frases que todavía suenan (la actual y colas de las anteriores).</summary>
    public readonly DartList<SongPlayer> _active = new DartList<SongPlayer>();
    public SongPlayer _current;
    /// <summary>Muestras de silencio hasta la próxima frase.</summary>
    public long _wait = 0;
    public long _last = -1;
    public long _prev = -1;
    public long _count = 0;
    /// <summary>Muestras tocadas desde [restart].</summary>
    public long _clock = 0;
    /// <summary>
    /// Las últimas frases que empezaron: (índice, muestra de inicio, muestra
    /// de final de partitura o -1 si sigue). Para las pruebas.
    /// </summary>
    public readonly DartList<(long End, long Phrase, long Start)> Log = new DartList<(long End, long Phrase, long Start)>();

    public PiecePlayer(global::Worldloom.Features.Audio.Domain.Music.Piece piece)
    {
        this.Piece = piece;
        this._rng = ((piece.Seed * 2246822519L + 7) & 0x7fffffff) | 1;
        Restart();
    }

    /// <summary>Frase que suena ahora (null: silencio entre frases).</summary>
    public long? Phrase
    {
        get => (_current is null) ? (long?)(null) : (long?)(_last);
    }

    public long Voices
    {
        get => _active.Fold(0L, (long a, SongPlayer p) => a + p.Voices);
    }

    public double _rand()
    {
        long x = _rng;
        x ^= (D.Shl(x, 13)) & 0x7fffffff;
        x ^= D.Shr(x, 17);
        x ^= (D.Shl(x, 5)) & 0x7fffffff;
        _rng = (x == 0) ? 1L : x;
        return (double)_rng / 0x7fffffff;
    }

    public long _seconds(double a, double b)
    {
        return D.Round(((a + (b - a) * _rand()) * SynthLib.MusicRate));
    }

    /// <summary>Desde el silencio inicial y sin nada sonando.</summary>
    public void Restart()
    {
        _active.Clear();
        _current = null;
        _clock = 0L;
        Log.Clear();
        _wait = _seconds(Piece.StartMin, Piece.StartMax);
    }

    public void _next()
    {
        long n = Piece.Phrases.Length;
        long k = default;
        long tries = 0;
        do
        {
            k = D.Clamp(D.Floor((_rand() * n)), 0L, n - 1);
        }
        while (((k == _last) || ((k == _prev) && n > 2)) && n > 1 && (++tries) < 50);
        _prev = _last;
        _last = k;
        var p = new SongPlayer(Piece.Phrases[k], seed: Piece.Seed * 977 + (++_count));
        _current = p;
        _active.Add(p);
        if (Log.Length >= 64)
        {
            Log.RemoveAt(0L);
        }
        Log.Add((End: -1L, Phrase: k, Start: _clock));
    }

    /// <summary>Suma [frames] muestras en [l] y [r] desde [offset], × [gain].</summary>
    public void Render(double[] l, double[] r, long offset, long frames, double gain)
    {
        long done = 0;
        while (done < frames)
        {
            if ((_current is null) && _wait <= 0)
            {
                _next();
            }
            var cur = _current;
            long n = (cur is null) ? System.Math.Min(frames - done, _wait) : System.Math.Min(frames - done, cur.LoopLength - cur.Position);
            foreach (var p in _active)
            {
                p.Render(l, r, offset + done, n, gain);
            }
            _clock += n;
            done += n;
            if (cur is null)
            {
                _wait -= n;
            }
            else if (cur.Finished)
            {
                _current = null;
                _wait = _seconds(Piece.GapMin, Piece.GapMax);
                (long End, long Phrase, long Start) e = (((long End, long Phrase, long Start))(object)Log.Last);
                Log[Log.Length - 1] = (End: _clock, Phrase: e.Phrase, Start: e.Start);
            }
            _active.RemoveWhere((SongPlayer p) => p.Silent);
        }
    }
}

/// <summary>La mezcla de todos los temas con sus fundidos (`audio.md` §8.4).</summary>
public partial class MusicMixer
{
    public readonly DartMap<string, System.Func<Piece>> _themes;
    /// <summary>Ganancia extra por tema (ninguno la usa hoy).</summary>
    public readonly DartMap<string, double> ExtraGain;
    public readonly DartMap<string, PiecePlayer> _players = new DartMap<string, PiecePlayer>();
    public readonly DartMap<string, double> _gains = new DartMap<string, double>();
    public readonly DartMap<string, double> _level = new DartMap<string, double>();
    public readonly DartMap<string, double> _target = new DartMap<string, double>();
    /// <summary>Cambio de nivel por muestra de cada tema mientras se funde.</summary>
    public readonly DartMap<string, double> _step = new DartMap<string, double>();
    public readonly Reverb _reverb = new Reverb();
    /// <summary>El ambiente (`audio.md` §9): sin reverb y con su propio volumen.</summary>
    public readonly AmbientSynth Ambient = new AmbientSynth();
    /// <summary>Los efectos (`audio.md` §10): sin reverb, con el volumen de Ambiente.</summary>
    public readonly SfxSynth Sfx = new SfxSynth();
    public double[] _l = new double[0L];
    public double[] _r = new double[0L];
    public double[] _tl = new double[0L];
    public double[] _tr = new double[0L];
    /// <summary>Volumen general (0..1).</summary>
    public double Volume = 0.6;
    /// <summary>El tema que sube ahora (null: silencio).</summary>
    public string Current;

    public MusicMixer(DartMap<string, System.Func<Piece>> themes, DartMap<string, double> extraGain = null)
    {
        extraGain ??= new DartMap<string, double>();
        this.ExtraGain = extraGain;
        this._themes = themes;
    }

    public IEnumerable<string> Themes
    {
        get => _themes.Keys;
    }

    /// <summary>Nivel actual de [theme] (0..1).</summary>
    public double Level(string theme)
    {
        return _level.Get(theme) ?? 0.0;
    }

    /// <summary>El reproductor de [theme] (lo arma si hace falta).</summary>
    public PiecePlayer Player(string theme)
    {
        return _player(theme);
    }

    public PiecePlayer _player(string id)
    {
        return (_players[id] ??= ((System.Func<PiecePlayer>)(() =>
        {
            var piece = _themes[id]();
            _gains[id] = SynthLib.MeasureGain(piece) * (ExtraGain.Get(id) ?? 1L);
            return new PiecePlayer(piece);
        }))());
    }

    /// <summary>
    /// Arma ya los temas (o solo [only]) y mide su ganancia, para no
    /// hacerlo al cambiar.
    /// </summary>
    public void WarmUp(string only = null)
    {
        foreach (var id in _themes.Keys)
        {
            if ((only is null) || (id == only))
            {
                _player(id);
            }
        }
    }

    /// <summary>
    /// Hace sonar [theme] (null: silencio): sube en [fadeIn] s y lo demás
    /// baja en [fadeOut] s. Si venía apagado, empieza desde el principio.
    /// </summary>
    public void Play(string theme, double fadeIn = 3.0, double fadeOut = 3.0)
    {
        Current = theme;
        foreach (var id in _themes.Keys)
        {
            bool on = id == theme;
            _target[id] = on ? 1.0 : 0.0;
            _step[id] = 1L / (System.Math.Max(on ? fadeIn : fadeOut, 0.01) * SynthLib.MusicRate);
            if (on && Level(id) <= 0L)
            {
                _player(id).Restart();
            }
        }
    }

    /// <summary>Llena [out] (estéreo intercalado, 16 bits) con [frames] muestras.</summary>
    public void Render(short[] @out, long frames)
    {
        if (_l.Length < frames)
        {
            _l = new double[frames];
            _r = new double[frames];
            _tl = new double[frames];
            _tr = new double[frames];
        }
        double[] l = _l;
        double[] r = _r;
        l.FillRange(0L, frames, 0.0);
        r.FillRange(0L, frames, 0.0);
        foreach (var id in _themes.Keys)
        {
            double lv = Level(id);
            double tg = _target.Get(id) ?? 0.0;
            if (lv <= 0L && tg <= 0L)
            {
                continue;
            }
            // Rampa lineal dentro del bloque (sin escalones audibles).
            double step = _step.Get(id) ?? 1.0;
            double end = (tg > lv) ? System.Math.Min(tg, lv + step * frames) : System.Math.Max(tg, lv - step * frames);
            var p = _player(id);
            double g = _gains.Get(id) ?? 1.0;
            // El tema se renderiza aparte y se suma con la rampa.
            double[] tl = _tl;
            double[] tr = _tr;
            tl.FillRange(0L, frames, 0.0);
            tr.FillRange(0L, frames, 0.0);
            p.Render(tl, tr, 0L, frames, g);
            for (long i = 0; i < frames; i++)
            {
                double k = lv + (end - lv) * ((double)i / frames);
                l[i] += tl[i] * k;
                r[i] += tr[i] * k;
            }
            lv = end;
            _level[id] = lv;
            if (lv <= 0L && tg <= 0L)
            {
                p.Restart();
            }
        }
        _reverb.Process(l, r, frames);
        double v = D.Clamp((double)Volume, 0.0, 1.0);
        for (long i = 0; i < frames; i++)
        {
            l[i] *= v;
            r[i] *= v;
        }
        Ambient.Render(l, r, frames);
        Sfx.Render(l, r, frames);
        for (long i = 0; i < frames; i++)
        {
            @out[2 * i] = (short)(D.Round((_limit(l[i]) * 32767L)));
            @out[2 * i + 1] = (short)(D.Round((_limit(r[i]) * 32767L)));
        }
    }

    /// <summary>Limitador suave: lineal hasta 0,6 y luego se curva hacia 1.</summary>
    public static double _limit(double x)
    {
        double a = System.Math.Abs(x);
        if (a <= 0.6)
        {
            return x;
        }
        double y = 0.6 + 0.4 * _tanh(System.Math.Min((a - 0.6) / 0.4, 10.0));
        return (x < 0L) ? -y : y;
    }

    public static double _tanh(double x)
    {
        double e = System.Math.Exp(2L * x);
        return (e - 1L) / (e + 1L);
    }
}
public static partial class SynthLib
{
    /// <summary>Muestras por segundo de toda la música.</summary>
    public const long MusicRate = 44100;
    public const long _tableSize = 4096;
    public static readonly double[] _sineTable = ((System.Func<double[]>)(() =>
    {
        double[] t = new double[SynthLib._tableSize + 1];
        for (long i = 0; i <= SynthLib._tableSize; i++)
        {
            t[i] = System.Math.Sin((2L * System.Math.PI * i) / SynthLib._tableSize);
        }
        return t;
    }))();
    /// <summary>
    /// Valor eficaz que busca la normalización (−27 dBFS: más sutil frente
    /// al ambiente, §10.7).
    /// </summary>
    public const double MusicTargetRms = 0.0447;

    /// <summary>Seno de una fase en vueltas (1 = 2π), por tabla.</summary>
    public static double _sin(double phase)
    {
        double x = (phase - System.Math.Floor((double)phase)) * SynthLib._tableSize;
        long i = D.ToInt(x);
        double a = SynthLib._sineTable[i];
        return a + (SynthLib._sineTable[i + 1] - a) * (x - i);
    }

    /// <summary>Coeficiente de un pasabajos de un polo a [hz].</summary>
    public static double _lpCoef(double hz)
    {
        return 1L - System.Math.Exp(((-2L) * System.Math.PI * hz) / SynthLib.MusicRate);
    }

    /// <summary>
    /// Ganancia que lleva [piece] a [musicTargetRms], midiendo sus primeras
    /// frases seguidas, **sin** los silencios de entre ellas, hasta juntar
    /// [seconds] s de sonido (`audio.md` §8.8.6).
    /// </summary>
    public static double MeasureGain(Piece piece, double seconds = 8.0)
    {
        long target = D.Round((seconds * SynthLib.MusicRate));
        const long block = 1024;
        double[] l = new double[block];
        double[] r = new double[block];
        double sum = 0.0;
        long frames = 0;
        for (long k = 0; frames < target; k++)
        {
            var p = new SongPlayer(piece.Phrases[D.Mod(k, piece.Phrases.Length)], seed: k + 1);
            long left = p.LoopLength;
            while (left > 0 && frames < target)
            {
                long n = System.Math.Min(block, left);
                l.FillRange(0L, n, 0.0);
                r.FillRange(0L, n, 0.0);
                p.Render(l, r, 0L, n, 1.0);
                for (long i = 0; i < n; i++)
                {
                    sum += l[i] * l[i] + r[i] * r[i];
                }
                frames += n;
                left -= n;
            }
        }
        double rms = System.Math.Sqrt(sum / System.Math.Max((double)1L, (double)(2 * frames)));
        return (rms < 1e-6) ? 1.0 : D.Clamp((double)(SynthLib.MusicTargetRms / rms), 0.05, 40.0);
    }
}
