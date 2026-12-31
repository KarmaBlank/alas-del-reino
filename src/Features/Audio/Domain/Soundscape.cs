#nullable disable
using Worldloom.Features.Audio.Domain.Music;
using Rng = System.Random;
namespace Worldloom.Features.Audio.Domain;

/// <summary>
/// El carácter de la música en un lugar (`audio.md` §12.3): escala, altura y
/// cuánto suena cada capa. Entre uno y otro se pasa de a poco.
/// </summary>
/// <param name="Scale">Semitonos de la escala desde su nota base (siete).</param>
/// <param name="Centre">Nota MIDI alrededor de la que se mueve el acorde.</param>
/// <param name="Chord">Segundos entre un cambio de acorde y el siguiente.</param>
/// <param name="Bright">Hasta dónde llegan los agudos de las cuerdas (Hz).</param>
/// <param name="Notes">Qué tan seguido vuelve el motivo (1 = cada ~9 s).</param>
public sealed record Mood(int[] Scale, double Centre, double Chord, double Bright, double Notes,
    double Strings, double Choir, double Glass, double Piano, double Bass)
{
    static readonly int[] Lydian = [0, 2, 4, 6, 7, 9, 11], Dorian = [0, 2, 3, 5, 7, 9, 10], Aeolian = [0, 2, 3, 5, 7, 8, 10],
        Bright7 = [0, 2, 4, 6, 7, 9, 10];

    public static Mood Of(MusicTheme t) =>
        t == MusicTheme.Night ? new(Aeolian, 57, 15, 800, 0.6, 0.8, 0.75, 0.55, 0.7, 1.0) :
        t == MusicTheme.Flight ? new(Lydian, 64, 10, 1900, 1.1, 1.15, 0.8, 0.8, 0.35, 0.8) :
        t == MusicTheme.Forest ? new(Dorian, 60, 13, 1000, 1.0, 0.65, 0.45, 0.9, 0.85, 0.75) :
        t == MusicTheme.Shrine ? new(Bright7, 58, 17, 900, 0.7, 0.7, 1.25, 1.0, 0.3, 1.1) :
        new(Lydian, 61, 12, 1400, 0.9, 1.0, 0.5, 0.6, 1.0, 0.8);

    public Mood Toward(Mood to, double k)
    {
        double M(double a, double b) => a + (b - a) * k;
        return new(to.Scale, M(Centre, to.Centre), M(Chord, to.Chord), M(Bright, to.Bright), M(Notes, to.Notes),
            M(Strings, to.Strings), M(Choir, to.Choir), M(Glass, to.Glass), M(Piano, to.Piano), M(Bass, to.Bass));
    }
}

/// <summary>
/// La música del mundo (`audio.md` §12): no hay piezas escritas, se compone y
/// se sintetiza sola mientras suena. Un acorde que mueve una voz por vez,
/// capas que entran y salen, un motivo que muta de a una nota y ratos largos
/// sin nada. La misma semilla da siempre la misma música.
/// </summary>
public sealed class Soundscape
{
    const double Rate = SynthLib.MusicRate, Block = 64 / Rate;
    /// <summary>
    /// Lo que dura un pasaje y el silencio hasta el siguiente (s). Una de cada
    /// tres veces no hay silencio: el nuevo sube mientras se apaga la cola del
    /// anterior. Con los fundidos, callado nunca llega a 30 s.
    /// </summary>
    public const double PassageMin = 120, PassageMax = 240, RestMin = 4, RestMax = 20, Linked = 0.34;
    /// <summary>Silencio después de una pelea (s): la música no regresa de golpe.</summary>
    public const double AfterFight = 10;
    /// <summary>Lo que tarda cada pasaje en subir y en irse (s).</summary>
    const double Opening = 12, Ending = 14;
    /// <summary>Nivel general: con él la música queda cerca de −27 dBFS (§10.7).</summary>
    const double Gain = 0.74;

    /// <summary>Una voz sostenida: cuerdas, coro o bajo.</summary>
    sealed class Tone
    {
        public int Layer, Degree;
        public double Hz, Pan, Level, Env, Target, Rise, Fall, Swell, SwellRate, Lp;
        public readonly double[] Phase = new double[3], Weight = new double[14];
        public double Vibrato, VibratoRate, Age;
    }

    /// <summary>Una nota de vidrio: parciales que no son múltiplos exactos, como una copa.</summary>
    sealed class Bell
    {
        public double Hz, Amp, Pan, Wait, Age;
        public readonly double[] Phase = new double[4];
    }

    /// <summary>Capas: 0 cuerdas, 1 coro, 2 bajo, 3 vidrio, 4 piano.</summary>
    readonly double[] _from = new double[5], _to = new double[5], _layer = new double[5];
    readonly Rng _rng;
    readonly System.Collections.Generic.List<Tone> _tones = [];
    readonly System.Collections.Generic.List<Bell> _bells = [];
    readonly System.Collections.Generic.List<PianoKey> _piano = [];
    /// <summary>El acorde: grados de la escala, de grave a agudo.</summary>
    readonly int[] _chord = [0, 4, 8, 9];
    readonly System.Collections.Generic.List<(int Step, double Long)> _motif = [];
    readonly Hall _hall = new();
    Mood _mood, _want;
    int[] _scale;
    int _root, _bass;
    long _seed;
    double _time, _length, _rest, _nextChord, _nextMotif, _quiet, _breathAt, _breathLong;
    double[] _dryL = [], _dryR = [], _echoL = [], _echoR = [];
    readonly double[] _ringL = new double[(int)(Rate * 0.71)], _ringR = new double[(int)(Rate * 0.53)];
    int _posL, _posR;
    double _dampL, _dampR;

    /// <summary>Está sonando un pasaje (si no, es silencio).</summary>
    public bool Playing { get; private set; }
    /// <summary>Pasajes que empezaron, y los acordes por los que pasó el último.</summary>
    public int Passages { get; private set; }
    public System.Collections.Generic.List<int[]> Chords { get; } = [];
    /// <summary>El motivo de cada vuelta del último pasaje (grados).</summary>
    public System.Collections.Generic.List<int[]> Motifs { get; } = [];
    public int Voices => _tones.Count + _bells.Count + _piano.Count;

    public Soundscape(int seed, Mood mood = null)
    {
        _rng = new Rng(seed);
        _seed = seed * 7919L + 13;
        _mood = _want = mood ?? Mood.Of(MusicTheme.Day);
        _scale = _mood.Scale;
        _root = _rng.Next(12);
        _rest = Between(2, 5);
    }

    /// <summary>Ir hacia el carácter de otro lugar: lo que suena no se corta.</summary>
    public void Go(Mood mood) => _want = mood;

    bool _eager;
    /// <summary>En el menú (§13.5) la música entra enseguida.</summary>
    public bool Eager
    {
        get => _eager;
        set { _eager = value; if (value) _rest = System.Math.Min(_rest, EagerStart); }
    }
    public const double EagerStart = 1;

    /// <summary>Callar: suelta lo que suene y deja [seconds] de silencio.</summary>
    public void Rest(double seconds)
    {
        Playing = false;
        _rest = seconds;
        foreach (var t in _tones) t.Target = 0;
    }

    double Between(double a, double b) => a + (b - a) * _rng.NextDouble();
    static double Smooth(double x) { x = System.Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>Nota MIDI de un grado de la escala (sigue por octavas), cerca del centro.</summary>
    double Pitch(int degree)
    {
        var octave = (int)System.Math.Floor(degree / 7.0);
        // La nota base, en la octava más cercana a una quinta bajo el centro.
        var low = _mood.Centre - 7;
        var home = _root + 12 * System.Math.Round((low - _root) / 12);
        return home + octave * 12 + _scale[degree - octave * 7];
    }

    static double Hertz(double midi) => 440 * System.Math.Pow(2, (midi - 69) / 12);

    // --- Componer --------------------------------------------------------

    void Begin()
    {
        Playing = true;
        Passages++;
        _time = 0;
        _length = Between(PassageMin, PassageMax);
        // Algunos respiran por dentro: se apagan casi del todo y vuelven.
        _breathAt = _rng.NextDouble() < 0.45 ? _length * Between(0.35, 0.65) : 1e9;
        _breathLong = Between(4, 9);
        // La tonalidad camina por quintas: vecina de la anterior, nunca un salto.
        _root = (_root + (_rng.Next(3) - 1) * 7 + 12) % 12;
        // Cada capa entra y sale a su hora; las cuerdas y el bajo sostienen todo.
        (_from[0], _to[0]) = (0, 1);
        (_from[2], _to[2]) = (Between(0, 0.12), 1);
        (_from[1], _to[1]) = (Between(0.12, 0.4), Between(0.65, 0.95));
        (_from[3], _to[3]) = (Between(0.02, 0.35), Between(0.6, 0.95));
        (_from[4], _to[4]) = (Between(0.05, 0.3), Between(0.7, 0.92));
        Chords.Clear();
        Motifs.Clear();
        _motif.Clear();
        _nextChord = 0;
        _nextMotif = Between(5, 12);
        _bass = 0;
    }

    /// <summary>Otro acorde: se mueven una o dos voces un paso; las demás siguen.</summary>
    void Change()
    {
        _scale = _want.Scale;
        if (Chords.Count > 0)
            for (int moved = 0, tries = 0, many = _rng.NextDouble() < 0.35 ? 2 : 1; moved < many && tries < 40; tries++)
            {
                var i = _rng.Next(_chord.Length);
                var to = _chord[i] + (_rng.Next(2) * 2 - 1);
                if (!Fits(i, to)) continue;
                _chord[i] = to;
                moved++;
            }
        // El bajo cambia menos que el acorde, y a notas firmes.
        if (Chords.Count % 3 == 2) _bass = ((int[])[0, 3, 4, 5, 0, -2])[_rng.Next(6)];
        Chords.Add((int[])_chord.Clone());
        for (var i = 0; i < _chord.Length; i++) Hold(0, i, _chord[i], 0);
        // El coro canta dos de las notas, una octava arriba la más alta.
        Hold(1, 4, _chord[2], 0);
        Hold(1, 5, _chord[3] + (_rng.Next(3) == 0 ? 7 : 0), 0);
        Hold(2, 6, _bass, -12);
        // Y muy arriba, casi aire, una nota del acorde.
        Hold(0, 7, _chord[1 + _rng.Next(3)] + 7, 12);
        _nextChord = _mood.Chord * Between(0.8, 1.35);
    }

    /// <summary>Que no choque con sus vecinas (ni unísono ni medio tono) ni se vaya de rango.</summary>
    bool Fits(int i, int to)
    {
        if (to < -1 || to > 13) return false;
        for (var k = 0; k < _chord.Length; k++)
        {
            if (k == i) continue;
            if (k < i ? _chord[k] >= to : _chord[k] <= to) return false;
            if (System.Math.Abs(Pitch(_chord[k]) - Pitch(to)) < 1.5) return false;
        }
        return true;
    }

    readonly Tone[] _slots = new Tone[8];

    /// <summary>La voz [slot] pasa a [degree]: si ya estaba ahí sigue; si no, se funde con la que entra.</summary>
    void Hold(int layer, int slot, int degree, int shift)
    {
        var hz = Hertz(Pitch(degree) + shift);
        var was = _slots[slot];
        if (was is { Target: > 0 } && System.Math.Abs(was.Hz / hz - 1) < 0.001) return;
        if (was != null) was.Target = 0;
        var t = new Tone
        {
            Layer = layer, Degree = degree, Hz = hz, Target = 1,
            Rise = layer == 2 ? 4 : Between(3, 6), Fall = Between(5, 8),
            Pan = layer == 2 ? 0.5 : 0.5 + (slot % 2 == 0 ? -1 : 1) * Between(0.12, 0.36),
            // Las notas agudas, más suaves.
            Level = (layer == 0 ? 0.09 : layer == 1 ? 0.085 : 0.095) * System.Math.Min(1, System.Math.Pow(260 / hz, layer == 2 ? 0 : 0.45)),
            Swell = _rng.NextDouble(), SwellRate = Between(0.05, 0.12), VibratoRate = Between(4.4, 5.4), Vibrato = _rng.NextDouble(),
        };
        for (var i = 0; i < 3; i++) t.Phase[i] = _rng.NextDouble();
        _slots[slot] = t;
        _tones.Add(t);
    }

    /// <summary>El motivo: pocas notas que caminan. Cada vuelta cambia una sola.</summary>
    void Motif()
    {
        int Walk() => ((int[])[-2, -1, 1, 2, 4, -3])[_rng.Next(6)];
        if (_motif.Count == 0)
            for (int i = 0, n = 3 + _rng.Next(3), at = _chord[2]; i < n; i++, at += Walk())
                _motif.Add((System.Math.Clamp(at, 3, 15), ((double[])[0.9, 1.35, 1.8, 2.7])[_rng.Next(4)]));
        else
        {
            var i = _rng.Next(_motif.Count);
            _motif[i] = (System.Math.Clamp(_motif[i].Step + Walk(), 3, 15), _motif[i].Long);
        }
        Motifs.Add([.. _motif.ConvertAll(m => m.Step)]);
        // Lo dice el piano o el vidrio, según el lugar; a veces los dos.
        double piano = _layer[4] * _mood.Piano, glass = _layer[3] * _mood.Glass;
        var both = _rng.NextDouble() < 0.2;
        var first = _rng.NextDouble() * (piano + glass) < piano;
        var at_ = 0.0;
        foreach (var (step, secs) in _motif)
        {
            var midi = Pitch(step) + 12;
            if (first || both) Strike(midi, at_ + Between(0, 0.05), piano);
            if (!first || both) Ring(midi + 12, at_ + Between(0, 0.08), glass);
            at_ += secs * Between(0.94, 1.1);
        }
        // Debajo, a veces, una nota grave que queda resonando.
        if (first && _rng.NextDouble() < 0.5) Strike(Pitch(_bass), Between(0, 0.4), piano * 0.8);
        _nextMotif = at_ + 9 / _mood.Notes * Between(0.55, 1.6);
    }

    void Strike(double midi, double wait, double level)
    {
        if (level < 0.03 || _piano.Count > 20) return;
        var vel = Between(0.75, 1.05);
        _piano.Add(new PianoKey(Hertz(midi), 0.225 * vel * level, 0.5 + System.Math.Clamp((midi - 66) / 36, -1, 1) * 0.25, (int)(wait * Rate), vel, _seed++));
    }

    void Ring(double midi, double wait, double level)
    {
        if (level < 0.03 || _bells.Count > 16) return;
        _bells.Add(new Bell { Hz = Hertz(System.Math.Min(midi, 96)), Amp = 0.05 * level * Between(0.7, 1.1), Pan = Between(0.15, 0.85), Wait = wait });
    }

    // --- Tocar -----------------------------------------------------------

    /// <summary>Suma [frames] muestras en [l] y [r], × [gain].</summary>
    public void Render(double[] l, double[] r, int frames, double gain)
    {
        if (_dryL.Length < frames) (_dryL, _dryR, _echoL, _echoR) = (new double[frames], new double[frames], new double[frames], new double[frames]);
        System.Array.Clear(_dryL, 0, frames);
        System.Array.Clear(_dryR, 0, frames);
        System.Array.Clear(_echoL, 0, frames);
        System.Array.Clear(_echoR, 0, frames);
        for (var at = 0; at < frames; at += 64) Piece(at, System.Math.Min(64, frames - at));
        // Ya se apagó hasta la última cola: el silencio no cuesta nada.
        _quiet = Playing || Voices > 0 ? 0 : _quiet + frames / Rate;
        if (_quiet > 25) return;
        for (var i = 0; i < frames; i++)
        {
            // Ecos que cruzan de un oído al otro, cada vez más opacos.
            double el = _ringL[_posL], er = _ringR[_posR];
            _dampL += (el - _dampL) * 0.3;
            _dampR += (er - _dampR) * 0.3;
            _ringL[_posL] = _echoL[i] + _dampR * 0.46;
            _ringR[_posR] = _echoR[i] + _dampL * 0.46;
            if (++_posL == _ringL.Length) _posL = 0;
            if (++_posR == _ringR.Length) _posR = 0;
            double x = _dryL[i] + _echoL[i] + el * 0.5, y = _dryR[i] + _echoR[i] + er * 0.5;
            var (wl, wr) = _hall.Next(x, y);
            l[i] += (x * 0.62 + wl) * Gain * gain;
            r[i] += (y * 0.62 + wr) * Gain * gain;
        }
    }

    /// <summary>Un pedacito (1,5 ms): se decide qué toca y se suman las voces.</summary>
    void Piece(int at, int n)
    {
        var dt = n / Rate;
        _mood = _mood.Toward(_want, System.Math.Min(1, dt / 6));
        if (Playing)
        {
            _time += dt;
            var breath = 1 - 0.97 * Smooth((_time - _breathAt) / 8) * Smooth((_breathAt + 16 + _breathLong - _time) / 8);
            for (var k = 0; k < 5; k++)
                _layer[k] = Smooth((_time - _from[k] * _length) / Opening) * Smooth((_to[k] * _length - _time) / Ending) * breath;
            if ((_nextChord -= dt) <= 0 && _time < _length - Ending) Change();
            if ((_nextMotif -= dt) <= 0 && breath > 0.5 && _time < _length - Ending) Motif();
            if (_time >= _length) Rest(_rng.NextDouble() < Linked ? 0 : Between(RestMin, RestMax));
        }
        else if ((_rest -= dt) <= 0) Begin();

        for (var i = _tones.Count - 1; i >= 0; i--) if (!Sustain(_tones[i], at, n, dt)) _tones.RemoveAt(i);
        for (var i = _bells.Count - 1; i >= 0; i--) if (!Chime(_bells[i], at, n, dt)) _bells.RemoveAt(i);
        for (var i = _piano.Count - 1; i >= 0; i--)
        {
            if (!_piano[i].Render(_echoL, _echoR, at, n)) _piano.RemoveAt(i);
        }
    }

    double Amount(int layer) => _layer[layer] * (layer == 0 ? _mood.Strings : layer == 1 ? _mood.Choir : _mood.Bass);

    bool Sustain(Tone t, int at, int n, double dt)
    {
        t.Age += dt;
        var was = t.Lp;
        t.Env = t.Target > 0 ? System.Math.Min(1, t.Env + dt / t.Rise) : t.Env - dt / t.Fall;
        if (t.Env <= 0) return false;
        t.Swell += dt * t.SwellRate;
        // Respira: cada voz sube y baja a su ritmo, nunca juntas.
        var breath = 0.72 + 0.28 * SynthLib._sin(t.Swell);
        var now = t.Lp = Smooth(t.Env) * breath * t.Level * Amount(t.Layer);
        if (now < 1e-5 && was < 1e-5) return true;
        double gl = System.Math.Cos(t.Pan * System.Math.PI / 2), gr = System.Math.Sin(t.Pan * System.Math.PI / 2);
        var harmonics = t.Layer == 2 ? 3 : t.Layer == 1 ? 12 : 8;
        var sum = 0.0;
        for (var k = 1; k <= harmonics; k++)
        {
            var f = t.Hz * k;
            double w;
            if (f > 9000) w = 0;
            else if (t.Layer == 1)
            {
                // Una voz: los armónicos que caen en la vocal suenan más. Va de «u» a «a» y vuelve.
                var a = 0.5 + 0.5 * SynthLib._sin(t.Swell * 0.6 + 0.2);
                w = (Formant(f, 340 + 400 * a, 170) + 0.45 * Formant(f, 760 + 400 * a, 220) + 0.1 * Formant(f, 2700, 420) + 0.05) / System.Math.Pow(k, 0.7);
            }
            else if (t.Layer == 2) w = k == 1 ? 1 : 0.16 / k;
            else
            {
                var open = f / (_mood.Bright * (0.7 + 0.5 * breath));
                w = 1.0 / k / (1 + open * open);
            }
            t.Weight[k] = w;
            sum += w;
        }
        // Mismo volumen en cualquier vocal.
        if (t.Layer == 1 && sum > 0) for (var k = 1; k <= harmonics; k++) t.Weight[k] /= sum * 0.8;
        var singers = t.Layer == 2 ? 1 : 2;
        for (var s = 0; s < singers; s++)
        {
            t.Vibrato += dt * t.VibratoRate / singers;
            var bend = t.Layer == 1 ? 1 + 0.0035 * SynthLib._sin(t.Vibrato + s * 0.37) * Smooth(t.Age / 3) + (s == 0 ? 0.0016 : -0.0016)
                : t.Layer == 0 ? 1 + (s == 0 ? 0.0019 : -0.0019) + 0.0006 * SynthLib._sin(t.Swell * 3 + s * 0.5) : 1;
            var d = t.Hz * bend / Rate;
            var ph = t.Phase[s];
            // Los dos músicos, uno a cada lado: así se siente ancho.
            double side = singers == 1 ? 0 : s == 0 ? 0.35 : -0.35, share = singers == 1 ? 1 : s == 0 ? 0.62 : 0.38, a = gl * (1 + side) * share, b = gr * (1 - side) * share;
            var amp = was;
            var step = (now - was) / n;
            for (var i = 0; i < n; i++)
            {
                ph += d;
                amp += step;
                var v = 0.0;
                for (var k = 1; k <= harmonics; k++) if (t.Weight[k] > 0.004) v += t.Weight[k] * SynthLib._sin(k * ph);
                v *= amp;
                _dryL[at + i] += v * a;
                _dryR[at + i] += v * b;
            }
            t.Phase[s] = ph - System.Math.Floor(ph);
        }
        return true;
    }

    static double Formant(double f, double centre, double wide)
    {
        var x = (f - centre) / wide;
        return 1 / (1 + x * x);
    }

    static readonly double[] Ratio = [1, 2.004, 3.012, 5.43], Share = [1, 0.32, 0.16, 0.07], Tail = [3.4, 2.1, 1.1, 0.4];

    bool Chime(Bell b, int at, int n, double dt)
    {
        if (b.Wait > 0) { b.Wait -= dt; return true; }
        double gl = System.Math.Cos(b.Pan * System.Math.PI / 2), gr = System.Math.Sin(b.Pan * System.Math.PI / 2);
        for (var p = 0; p < 4; p++)
        {
            double Level(double t) => System.Math.Exp(-t / Tail[p]) * System.Math.Min(1, t / 0.012);
            double d = b.Hz * Ratio[p] / Rate, ph = b.Phase[p], amp = b.Amp * Share[p] * Level(b.Age), to = b.Amp * Share[p] * Level(b.Age + dt), step = (to - amp) / n;
            if (b.Hz * Ratio[p] > 14000) continue;
            for (var i = 0; i < n; i++)
            {
                ph += d;
                amp += step;
                var v = SynthLib._sin(ph) * amp;
                _echoL[at + i] += v * gl;
                _echoR[at + i] += v * gr;
            }
            b.Phase[p] = ph - System.Math.Floor(ph);
        }
        return (b.Age += dt) < 16;
    }
}

/// <summary>
/// Una tecla de piano suave (`audio.md` §8.8.5): dos cuerdas apenas
/// desafinadas, un golpe que cae rápido, una cola larga y el brillo que se
/// apaga con la nota.
/// </summary>
sealed class PianoKey(double hz, double amp, double pan, int wait, double vel, long seed)
{
    const double Rate = SynthLib.MusicRate;
    static readonly double Fast = System.Math.Exp(-1 / (0.3 * Rate)), Dim = System.Math.Exp(-3 / Rate);
    readonly double _left = amp * System.Math.Cos(pan * System.Math.PI / 2), _right = amp * System.Math.Sin(pan * System.Math.PI / 2);
    // Los graves duran más y los agudos menos.
    readonly double _long = System.Math.Exp(-1 / (4 * (0.6 + 0.8 * System.Math.Clamp((1000 - hz) / 900, 0, 1)) * Rate));
    readonly Noise _noise = new(seed * 2654435761L | 1);
    double _a, _b, _c, _hit = 1, _tail = 1, _bright = 1, _soft;
    int _age;

    /// <summary>Suma [n] muestras desde [at]; false cuando ya no suena.</summary>
    public bool Render(double[] l, double[] r, int at, int n)
    {
        var i = System.Math.Min(wait, n);
        wait -= i;
        for (; i < n; i++, _age++)
        {
            var t = _age / Rate;
            _a += hz * 1.001 / Rate;
            _b += hz * 0.999 / Rate;
            _c += hz * 2.003 / Rate;
            var index = 0.06 + 0.16 * vel * _bright;
            var v = SynthLib._sin(_a + index * SynthLib._sin(_a)) + SynthLib._sin(_b + index * SynthLib._sin(_b)) + 0.22 * _bright * SynthLib._sin(_c);
            v *= 0.25 * (_hit + _tail) * System.Math.Min(1, t / 0.003);
            if (t < 0.012) v += (_soft += (_noise.Next() - _soft) * 0.2) * 0.5 * vel * (1 - t / 0.012);
            _hit *= Fast;
            _tail *= _long;
            _bright *= Dim;
            l[at + i] += v * _left;
            r[at + i] += v * _right;
        }
        return _tail > 0.0008;
    }
}

/// <summary>
/// Una nave enorme (`audio.md` §12.4): ocho líneas de eco que se mezclan entre
/// sí, con cola de unos 6 s que pierde los agudos primero.
/// </summary>
public sealed class Hall
{
    static readonly int[] Lengths = [1931, 2371, 2803, 3307, 3691, 4157, 4663, 5273];
    readonly double[][] _lines = System.Array.ConvertAll(Lengths, n => new double[n]);
    readonly int[] _at = new int[8];
    readonly double[] _damp = new double[8], _gain = System.Array.ConvertAll(Lengths, n => System.Math.Pow(10, -3.0 * n / (6.5 * SynthLib.MusicRate))), _y = new double[8];

    /// <summary>Entra una muestra por oído y sale lo que devuelve la nave.</summary>
    public (double L, double R) Next(double l, double r)
    {
        double sum = 0, outL = 0, outR = 0;
        for (var i = 0; i < 8; i++)
        {
            _damp[i] += (_lines[i][_at[i]] - _damp[i]) * 0.42;
            var y = _y[i] = _damp[i] * _gain[i];
            sum += y;
            if ((i & 1) == 0) outL += (i & 2) == 0 ? y : -y; else outR += (i & 2) == 0 ? y : -y;
        }
        sum *= 0.25;
        for (var i = 0; i < 8; i++)
        {
            _lines[i][_at[i]] = ((i & 1) == 0 ? l : r) * 0.35 + _y[i] - sum;
            if (++_at[i] == Lengths[i]) _at[i] = 0;
        }
        return (outL * 0.6, outR * 0.6);
    }
}
