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

/// <summary>La mezcla: la música (`audio.md` §12), el ambiente y los efectos.</summary>
public partial class MusicMixer
{
    /// <summary>La música, que se compone sola.</summary>
    public readonly Soundscape Music;
    /// <summary>El ambiente (`audio.md` §9): con su propio volumen.</summary>
    public readonly AmbientSynth Ambient = new AmbientSynth();
    /// <summary>Los efectos (`audio.md` §10): con el volumen de Ambiente.</summary>
    public readonly SfxSynth Sfx = new SfxSynth();
    /// <summary>Los titanes (`audio.md` §13), con su valle.</summary>
    public readonly TitanSynth Titans = new TitanSynth();
    /// <summary>La tormenta (`audio.md` §14).</summary>
    public readonly StormSynth Storm = new StormSynth();
    double _hush;
    double[] _l = new double[0], _r = new double[0], _tl = new double[0], _tr = new double[0];
    /// <summary>Volumen general (0..1).</summary>
    public double Volume = 0.6;
    /// <summary>El tema de ahora (null: silencio, la pelea).</summary>
    public MusicTheme Current;
    double _step;
    /// <summary>Cuánto suena la música (0..1): baja en la pelea y vuelve.</summary>
    public double Level { get; private set; }

    public MusicMixer(int seed = 1) => Music = new Soundscape(seed);

    /// <summary>
    /// La música toma el carácter de [theme], de a poco. Con null se apaga en
    /// [fadeOut] s (la pelea) y al volver empieza por un rato de silencio.
    /// </summary>
    public void Play(MusicTheme theme, double fadeIn = 3.0, double fadeOut = 3.0)
    {
        Current = theme;
        if (theme is not null) Music.Go(Mood.Of(theme));
        _step = 1 / (System.Math.Max(theme is null ? fadeOut : fadeIn, 0.01) * SynthLib.MusicRate);
    }

    /// <summary>Llena [out] (estéreo intercalado, 16 bits) con [frames] muestras.</summary>
    public void Render(short[] @out, long frames)
    {
        var n = (int)frames;
        if (_l.Length < n) (_l, _r, _tl, _tr) = (new double[n], new double[n], new double[n], new double[n]);
        double[] l = _l, r = _r;
        System.Array.Clear(l, 0, n);
        System.Array.Clear(r, 0, n);
        double was = Level, want = Current is null ? 0 : 1;
        if (was > 0 || want > 0)
        {
            Level = want > was ? System.Math.Min(want, was + _step * n) : System.Math.Max(want, was - _step * n);
            System.Array.Clear(_tl, 0, n);
            System.Array.Clear(_tr, 0, n);
            Music.Render(_tl, _tr, n, System.Math.Clamp(Volume, 0, 1));
            for (var i = 0; i < n; i++)
            {
                // Rampa dentro del bloque: sin escalones audibles.
                // Con un titán cerca la música se retira (§13.1).
                _hush += (Titans.Presence - _hush) * 8e-6;
                var k = (was + (Level - was) * i / n) * (1 - 0.66 * _hush);
                l[i] = _tl[i] * k;
                r[i] = _tr[i] * k;
            }
            if (Level <= 0) Music.Rest(Soundscape.AfterFight);
        }
        Ambient.Render(l, r, frames);
        Sfx.Render(l, r, frames);
        Titans.Render(l, r, n);
        Storm.Render(l, r, n);
        for (var i = 0; i < n; i++)
        {
            @out[2 * i] = (short)System.Math.Round(Limit(l[i]) * 32767);
            @out[2 * i + 1] = (short)System.Math.Round(Limit(r[i]) * 32767);
        }
    }

    /// <summary>Limitador suave: lineal hasta 0,6 y luego se curva hacia 1.</summary>
    static double Limit(double x)
    {
        var a = System.Math.Abs(x);
        return a <= 0.6 ? x : System.Math.Sign(x) * (0.6 + 0.4 * System.Math.Tanh((a - 0.6) / 0.4));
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
}
