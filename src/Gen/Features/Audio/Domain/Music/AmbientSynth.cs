// Traducido de features/audio/domain/music/ambient_synth.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music;


/// <summary>Ruido blanco determinista (xorshift), en −1..1.</summary>
public partial class White
{
    public long _s;

    public White(long seed)
    {
        this._s = seed | 1;
    }

    public double Next()
    {
        long x = _s;
        x ^= (D.Shl(x, 13)) & 0xffffffffL;
        x ^= D.Shr(x, 17);
        x ^= (D.Shl(x, 5)) & 0xffffffffL;
        _s = x & 0xffffffffL;
        if (_s == 0)
        {
            _s = 1L;
        }
        return ((double)_s / 0x7fffffff) - 1L;
    }
}

/// <summary>Ruido rosado (filtro de Paul Kellet, versión económica).</summary>
public partial class Pink
{
    public readonly White _w;
    public double _b0 = 0.0;
    public double _b1 = 0.0;
    public double _b2 = 0.0;

    public Pink(long seed)
    {
        this._w = new White(seed);
    }

    public double Next()
    {
        double w = _w.Next();
        _b0 = 0.99765 * _b0 + w * 0.0990460;
        _b1 = 0.96300 * _b1 + w * 0.2965164;
        _b2 = 0.57000 * _b2 + w * 1.0526913;
        return (_b0 + _b1 + _b2 + w * 0.1848) * 0.25;
    }
}

/// <summary>Filtro de estado variable (Chamberlin): pasabanda y pasabajos.</summary>
public partial class Svf
{
    public double _low = 0.0;
    public double _band = 0.0;
    public double F = 0.1;
    public double Q = 1.2;

    public void Tune(double hz)
    {
        F = 2L * System.Math.Sin((System.Math.PI * System.Math.Min(hz, (double)SynthLib.MusicRate / 6)) / SynthLib.MusicRate);
    }

    public double Band(double x)
    {
        _low += F * _band;
        double high = x - _low - Q * _band;
        _band += F * high;
        return _band;
    }
}

/// <summary>
/// Una curva lenta al azar en 0..1: va de un valor a otro en [minS] a
/// [maxS] segundos con un coseno (las ráfagas, el temblor de las hojas).
/// </summary>
public partial class Drift
{
    public readonly White _w;
    public readonly double MinS;
    public readonly double MaxS;
    public double _from = 0.5;
    public double _to = 0.5;
    public long _len = 1;
    public long _at = 0;

    public Drift(long seed, double minS, double maxS)
    {
        this.MinS = minS;
        this.MaxS = maxS;
        this._w = new White(seed);
        _to = _rand();
        _plan();
    }

    public double _rand()
    {
        return (_w.Next() + 1L) / 2L;
    }

    public void _plan()
    {
        _from = _to;
        _to = _rand();
        _len = System.Math.Max(1L, D.Round(((MinS + (MaxS - MinS) * _rand()) * SynthLib.MusicRate)));
        _at = 0L;
    }

    /// <summary>Avanza [n] muestras y da el valor.</summary>
    public double Step(long n)
    {
        _at += n;
        if (_at >= _len)
        {
            _plan();
        }
        double t = (double)_at / _len;
        return _from + (_to - _from) * (0.5 - 0.5 * System.Math.Cos(System.Math.PI * t));
    }
}

/// <summary>
/// Una ola que lame la orilla (§9.6): sube, se queda y se va, cada
/// tanto, de un lado distinto.
/// </summary>
public partial class Lap
{
    public readonly White _w;
    public double T = 1e9;
    public double Next = 0.0;
    public double Attack = 0.3;
    public double Decay = 1.0;
    public double Peak = 0.0;
    public double Pan = 0.5;

    public Lap(long seed)
    {
        this._w = new White(seed);
    }

    public double _rand()
    {
        return (_w.Next() + 1L) / 2L;
    }

    /// <summary>Avanza [n] muestras; [surf] 0 lago, 1 mar. Devuelve la envolvente.</summary>
    public double Step(long n, double surf)
    {
        double dt = (double)n / SynthLib.MusicRate;
        T += dt;
        Next -= dt;
        if (Next <= 0L)
        {
            // Lago: golpecitos cada 1,4–3 s; mar: olas cada 5–8 s.
            Next = (1.4 + 1.6 * _rand()) * (1L - surf) + (5L + 3L * _rand()) * surf;
            Attack = 0.18 + 0.15 * _rand() + surf * (0.9 + 0.6 * _rand());
            Decay = 0.5 + 0.4 * _rand() + surf * (1.6 + 1.2 * _rand());
            Peak = 0.55 + 0.45 * _rand();
            Pan = 0.2 + 0.6 * _rand();
            T = 0.0;
        }
        if (T < Attack)
        {
            double s = System.Math.Sin(((System.Math.PI / 2L) * T) / Attack);
            return Peak * s * s;
        }
        return Peak * System.Math.Exp((-(T - Attack)) / Decay);
    }
}

public partial class AmbientSynth
{
    /// <summary>Muestras entre recálculos de filtros (≈ 1,5 ms).</summary>
    public const long _block = 64;
    /// <summary>Ganancias de calibración: a pleno viento ronda −33 dBFS (§9.5).</summary>
    public const double WindGain = 0.14;
    public const double LeavesGain = 0.065;
    /// <summary>
    /// El agua (§9.6, §10.11): un lamido suave, muy por debajo de la música
    /// y de las hojas (rms ≈ −62 dBFS el lago, −57 el mar; picos ≈ −43).
    /// Antes 0,075 (−51 y −45): al dueño le sonaba fuerte y feo.
    /// </summary>
    public const double WaterGain = 0.021;
    /// <summary>Pasabajos de un polo del agua (Hz): sin agudos (§10.11).</summary>
    public const double WaterLowpass = 1100.0;
    /// <summary>Fundidos (s) de los niveles (§9.2).</summary>
    public const double Fade = 1.5;
    public const double CloudFade = 0.8;
    public static readonly double _waterK = 1L - System.Math.Exp(((-2L) * System.Math.PI * WaterLowpass) / SynthLib.MusicRate);
    public readonly Pink _pinkL;
    public readonly Pink _pinkR;
    public readonly White _whiteL;
    public readonly White _whiteR;
    public readonly Drift _gusts;
    public readonly Drift _flutter;
    public readonly Svf _bandL = new Svf();
    public readonly Svf _bandR = new Svf();
    public readonly Svf _leafL = D.Also(new Svf(), o1_ => { o1_.Q = 1.6; });
    public readonly Svf _leafR = D.Also(new Svf(), o2_ => { o2_.Q = 1.6; });
    public readonly Lap _lapA;
    public readonly Lap _lapB;
    public readonly Svf _washA = D.Also(new Svf(), o3_ => { o3_.Q = 0.8; });
    public readonly Svf _washB = D.Also(new Svf(), o4_ => { o4_.Q = 0.8; });
    public readonly Svf _fizz = D.Also(new Svf(), o5_ => { o5_.Q = 1.2; });
    public double _hpL = 0.0;
    public double _hpR = 0.0;
    public double _lpL = 0.0;
    public double _lpR = 0.0;
    public double _lpCoef = 1.0;
    public double _wlL = 0.0;
    public double _wlR = 0.0;
    /// <summary>Niveles actuales (siguen a los buscados).</summary>
    public double Wind = 0.0;
    /// <summary>Niveles actuales (siguen a los buscados).</summary>
    public double Gust = 0.0;
    /// <summary>Niveles actuales (siguen a los buscados).</summary>
    public double Leaves = 0.0;
    /// <summary>Niveles actuales (siguen a los buscados).</summary>
    public double Muffle = 0.0;
    /// <summary>Niveles actuales (siguen a los buscados).</summary>
    public double Water = 0.0;
    /// <summary>Niveles actuales (siguen a los buscados).</summary>
    public double Surf = 0.0;
    /// <summary>Volumen del ambiente en Ajustes (0..1).</summary>
    public double Volume = 0.6;
    /// <summary>Niveles buscados; se llega a ellos con fundidos.</summary>
    public AmbientLevels Target = new AmbientLevels();
    public readonly double _k = 1L - System.Math.Exp((-1L) / (Fade * SynthLib.MusicRate));
    public readonly double _kCloud = 1L - System.Math.Exp((-1L) / (CloudFade * SynthLib.MusicRate));

    public AmbientSynth(long seed = 7)
    {
        this._pinkL = new Pink(seed * 3 + 1);
        this._pinkR = new Pink(seed * 5 + 2);
        this._whiteL = new White(seed * 7 + 3);
        this._whiteR = new White(seed * 11 + 4);
        this._gusts = new Drift(seed * 13 + 5, 4.0, 10.0);
        this._flutter = new Drift(seed * 17 + 6, 0.06, 0.16);
        this._lapA = new Lap(seed * 19 + 7);
        this._lapB = D.Also(new Lap(seed * 23 + 8), o6_ => { o6_.Next = 0.9; });
    }

    /// <summary>Nada suena ni va a sonar.</summary>
    public bool Silent
    {
        get => Wind < 1e-4 && Leaves < 1e-4 && Water < 1e-4 && Target.Wind <= 0L && Target.Leaves <= 0L && Target.Water <= 0L;
    }

    /// <summary>Suma [frames] muestras del ambiente en [l] y [r] (× [volume]).</summary>
    public void Render(double[] l, double[] r, long frames)
    {
        if (Silent || Volume <= 0L)
        {
            // Igual sigue a los buscados para no saltar al volver.
            _follow(frames);
            return;
        }
        double v = D.Clamp((double)Volume, 0.0, 1.0);
        for (long i0 = 0; i0 < frames; i0 += _block)
        {
            long n = System.Math.Min(_block, frames - i0);
            double g = _gusts.Step(n);
            double fl = _flutter.Step(n);
            // La ráfaga sube volumen y brillo (media ≈ 1).
            double swell = 1L - 0.5 * Gust + Gust * 1.0 * g;
            _bandL.Tune(260L + 520L * g * (0.4 + Gust) + 260L * Wind);
            _bandR.Tune(280L + 500L * g * (0.4 + Gust) + 250L * Wind);
            _leafL.Tune(3200L + 900L * fl);
            _leafR.Tune(3600L + 800L * (1L - fl));
            // Nube: pasabajos de ~8 kHz a ~600 Hz.
            double cut = 8000L * D.Pow((double)600L / 8000L, Muffle);
            _lpCoef = 1L - System.Math.Exp(((-2L) * System.Math.PI * cut) / SynthLib.MusicRate);
            double rustle = (0.3 + 0.7 * fl) * (0.5 + 0.5 * g);
            // El agua: dos olas que se cruzan. Lago: más aguda y corta (~900
            // Hz); mar: más grave y larga (~380 Hz) con el siseo de la espuma.
            double ea = _lapA.Step(n, Surf);
            double eb = _lapB.Step(n, Surf);
            _washA.Tune((620L - 320L * Surf) * (0.85 + 0.3 * ea));
            _washB.Tune((680L - 360L * Surf) * (0.85 + 0.3 * eb));
            _fizz.Tune(1500L + 400L * ea);
            double wa = Water * WaterGain * ea;
            double wb = Water * WaterGain * eb;
            double la = 1L - _lapA.Pan;
            double ra = _lapA.Pan;
            double lb = 1L - _lapB.Pan;
            double rb = _lapB.Pan;
            for (long i = i0; i < i0 + n; i++)
            {
                _step();
                double w = Wind * swell * WindGain;
                double lf = Leaves * rustle * LeavesGain;
                // Hojas: ruido blanco sin graves por un pasabanda agudo.
                double wl = _whiteL.Next();
                double wr = _whiteR.Next();
                _hpL += (wl - _hpL) * 0.2;
                _hpR += (wr - _hpR) * 0.2;
                double pl = _pinkL.Next();
                double pr = _pinkR.Next();
                double sl = _bandL.Band(pl) * w + _leafL.Band(wl - _hpL) * lf;
                double sr = _bandR.Band(pr) * w + _leafR.Band(wr - _hpR) * lf;
                if (Water > 1e-4)
                {
                    double a = _washA.Band(pl) * wa;
                    double b = _washB.Band(pr) * wb;
                    double f = _fizz.Band(wl - _hpL) * (wa + wb) * 0.12 * Surf;
                    _wlL += (a * la + b * lb + f - _wlL) * _waterK;
                    _wlR += (a * ra + b * rb + f - _wlR) * _waterK;
                    sl += _wlL;
                    sr += _wlR;
                }
                _lpL += (sl - _lpL) * _lpCoef;
                _lpR += (sr - _lpR) * _lpCoef;
                l[i] += _lpL * v;
                r[i] += _lpR * v;
            }
        }
    }

    public void _step()
    {
        var t = Target;
        Wind += (t.Wind - Wind) * _k;
        Gust += (t.Gust - Gust) * _k;
        Leaves += (t.Leaves - Leaves) * _k;
        Muffle += (t.Muffle - Muffle) * _kCloud;
        Water += (t.Water - Water) * _k;
        Surf += (t.Surf - Surf) * _k;
    }

    public void _follow(long frames)
    {
        double a = D.Pow(1L - _k, frames);
        double b = D.Pow(1L - _kCloud, frames);
        var t = Target;
        Wind = t.Wind + (Wind - t.Wind) * a;
        Gust = t.Gust + (Gust - t.Gust) * a;
        Leaves = t.Leaves + (Leaves - t.Leaves) * a;
        Muffle = t.Muffle + (Muffle - t.Muffle) * b;
        Water = t.Water + (Water - t.Water) * a;
        Surf = t.Surf + (Surf - t.Surf) * a;
    }
}
