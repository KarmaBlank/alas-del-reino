// Traducido de features/audio/domain/music/sfx_synth.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain.Music;


/// <summary>Ruido blanco determinista (xorshift de 32 bits), en −1..1.</summary>
public partial class SfxSynthWhite
{
    public long _s;

    public SfxSynthWhite(long seed)
    {
        this._s = (seed & 0xffffffffL) | 1;
    }

    public double Next()
    {
        long x = _s;
        x ^= (D.Shl(x, 13)) & 0xffffffffL;
        x ^= D.Shr(x, 17);
        x ^= (D.Shl(x, 5)) & 0xffffffffL;
        _s = (x == 0) ? 1L : x;
        return ((double)_s / 0x7fffffff) - 1L;
    }

    /// <summary>0..1.</summary>
    public double Unit()
    {
        return (Next() + 1L) / 2L;
    }
}

/// <summary>Pasabanda de estado variable (Chamberlin).</summary>
public partial class Band
{
    public double _low = 0.0;
    public double _band = 0.0;
    public double _f = 0.1;
    public readonly double Q;

    public Band(double hz, double q = 1.2)
    {
        this.Q = q;
        Tune(hz);
    }

    public void Tune(double hz)
    {
        _f = 2L * System.Math.Sin((System.Math.PI * System.Math.Min(hz, (double)SynthLib.MusicRate / 6)) / SynthLib.MusicRate);
    }

    public double Run(double x)
    {
        _low += _f * _band;
        double high = x - _low - Q * _band;
        _band += _f * high;
        return _band;
    }
}

/// <summary>Pasabajos de un polo.</summary>
public partial class Low
{
    public double _y = 0.0;
    public double _k = 1.0;

    public Low(double hz)
    {
        Tune(hz);
    }

    public void Tune(double hz)
    {
        _k = 1L - System.Math.Exp(((-SfxSynthLib._twoPi) * hz) / SynthLib.MusicRate);
    }

    public double Run(double x)
    {
        return _y += (x - _y) * _k;
    }
}

/// <summary>Un efecto sonando.</summary>
public partial class SfxSynthVoice
{
    /// <summary>Calibración del plip y de la brazada (§10.11; ver `sfx_test`).</summary>
    public const double _plipLevel = 0.37;
    /// <summary>Calibración del plip y de la brazada (§10.11; ver `sfx_test`).</summary>
    public const double _swimLevel = 0.018;
    public readonly SfxEvent E;
    public readonly SfxSynthWhite _n;
    public long _delay;
    public long _age = 0;
    public bool Done = false;
    public double _gl;
    public double _gr;
    public double _pitch;
    public double _gain;
    public double _length;
    public Band _b1;
    public Low _lp;
    public Low _lp2;
    public double _ph = 0.0;
    public double _ph2 = 0.0;
    public double _bubble = 0.0;
    public double _gate = 1.0;
    public double _dripAt = -1.0;
    public readonly DartList<(double Amp, double At, double Hz)> _bubbles = new DartList<(double Amp, double At, double Hz)>();

    public SfxSynthVoice(SfxEvent e, long seed)
    {
        this.E = e;
        this._n = new SfxSynthWhite(seed);
        this._delay = D.Round((e.Delay * SynthLib.MusicRate));
        double p = (D.Clamp((double)E.Pan, 0.0, 1.0) * System.Math.PI) / 2L;
        _gl = System.Math.Cos(p);
        _gr = System.Math.Sin(p);
        // Variación de cada paso: ±15 % de tono y fuerza (§10.2). El agua
        // varía más (§10.11): tono 0,82–1,22 y fuerza 0,65–1,05, para que
        // ningún plip ni brazada se repita; el chapuzón, ±10 %.
        bool wet = ((E.Kind == SfxKind.Step) && (E.Surface == Surface.Water)) || (E.Kind == SfxKind.Swim);
        bool vary = (E.Kind == SfxKind.Step) || (E.Kind == SfxKind.Brush);
        var (dp, dg) = wet ? (0.4, 0.4) : vary ? (0.3, 0.3) : (E.Kind == SfxKind.Splash) ? (0.2, 0.2) : (0.0, 0.0);
        _pitch = E.Pitch * (1L - dp * (wet ? 0.45 : 0.5) + dp * _n.Unit());
        _gain = E.Gain * (1L - dg * (wet ? 0.875 : 0.5) + dg * _n.Unit());
        _length = ((double)(E.Kind switch
        {
            var c1_ when c1_ == SfxKind.Step => ((double)(E.Surface switch
            {
                var c2_ when c2_ == Surface.Rock => 0.15,
                var c3_ when c3_ == Surface.Water => 0.3,
                _ => 0.35,
            })),
            var c5_ when c5_ == SfxKind.Swim => 1.1 / D.Clamp((double)_pitch, 0.7, 1.4),
            var c6_ when c6_ == SfxKind.Brush => 0.3,
            var c7_ when c7_ == SfxKind.Whoosh => System.Math.Max(0.5, E.Length),
            var c8_ when c8_ == SfxKind.Pickup => 0.8,
            var c9_ when c9_ == SfxKind.Colossus => 2.2,
            var c10_ when c10_ == SfxKind.Swish => 0.16 / D.Clamp((double)_pitch, 0.5, 2.0),
            var c11_ when c11_ == SfxKind.HitFlesh => 0.18,
            var c12_ when c12_ == SfxKind.HitHard => 0.15,
            var c13_ when c13_ == SfxKind.HitWet => 0.25,
            var c14_ when c14_ == SfxKind.Clang => 0.4,
            var c15_ when c15_ == SfxKind.Parry => 0.8,
            var c16_ when c16_ == SfxKind.Cloth => 0.22,
            var c17_ when c17_ == SfxKind.BowString => 0.3,
            var c18_ when c18_ == SfxKind.SpellFire => 0.6,
            var c19_ when c19_ == SfxKind.SpellIce => 0.6,
            var c20_ when c20_ == SfxKind.SpellZap => 0.45,
            var c21_ when c21_ == SfxKind.SpellEarth => 0.7,
            var c22_ when c22_ == SfxKind.SpellWater => 0.5,
            var c23_ when c23_ == SfxKind.SpellHeal => 0.9,
            var c24_ when c24_ == SfxKind.SpellWind => 0.5,
            var c25_ when c25_ == SfxKind.Hurt => 0.4,
            var c26_ when c26_ == SfxKind.Pant => 0.55,
            var c27_ when c27_ == SfxKind.Thump => 0.32,
            var c28_ when c28_ == SfxKind.Flap => 0.24 / D.Clamp((double)_pitch, 0.5, 2.0),
            var c29_ when c29_ == SfxKind.Glide => System.Math.Max(0.6, E.Length),
            var c30_ when c30_ == SfxKind.BirdCall => 1.05,
            var c31_ when c31_ == SfxKind.Splash => 0.35 + 0.55 * E.Bright,
            var c32_ when c32_ == SfxKind.LineCast => 0.6,
            var c33_ when c33_ == SfxKind.BobberPlop => 0.32,
            var c34_ when c34_ == SfxKind.FishPlop => 0.2,
            var c35_ when c35_ == SfxKind.HeartUp => 1.0,
            var c350_ when c350_ == SfxKind.Bite => 0.2,
        }));
        double p1 = _pitch;
        _b1 = ((Band)(E.Kind switch
        {
            var c36_ when c36_ == SfxKind.Step => ((Band)(E.Surface switch
            {
                var c37_ when c37_ == Surface.Grass => new Band(3000L * p1, q: 1.0),
                var c38_ when c38_ == Surface.Rock => new Band(1800L * p1, q: 0.8),
                var c39_ when c39_ == Surface.Water => new Band(600L * p1, q: 0.9),
                var c40_ when c40_ == Surface.Snow => new Band(2600L * p1, q: 1.1),
                _ => new Band(400L * p1),
            })),
            var c42_ when c42_ == SfxKind.Brush => new Band(4200L * p1, q: 1.4),
            var c43_ when c43_ == SfxKind.Whoosh => new Band(400.0, q: 1.0),
            var c44_ when c44_ == SfxKind.Swish => new Band(600L * p1, q: 0.7),
            var c45_ when c45_ == SfxKind.HitHard => new Band(2500L * p1, q: 0.9),
            var c46_ when c46_ == SfxKind.HitWet => new Band(500L * p1, q: 0.8),
            var c47_ when (c47_ == SfxKind.Clang || c47_ == SfxKind.Parry) => new Band(5000.0, q: 0.8),
            var c48_ when c48_ == SfxKind.Cloth => new Band(900L * p1, q: 0.9),
            var c49_ when c49_ == SfxKind.BowString => new Band(1400L * p1, q: 0.6),
            var c50_ when c50_ == SfxKind.SpellFire => new Band(900L * p1, q: 0.7),
            var c51_ when c51_ == SfxKind.SpellIce => new Band(6000L * p1, q: 1.2),
            var c52_ when c52_ == SfxKind.SpellZap => new Band(3500L * p1, q: 0.7),
            var c53_ when c53_ == SfxKind.SpellEarth => new Band(250L * p1, q: 0.8),
            var c54_ when (c54_ == SfxKind.SpellWater || c54_ == SfxKind.SpellWind) => new Band(500L * p1, q: 0.8),
            var c55_ when c55_ == SfxKind.Hurt => new Band(1100L * p1, q: 1.3),
            var c56_ when c56_ == SfxKind.Pant => new Band(900L * p1, q: 1.1),
            var c57_ when c57_ == SfxKind.Flap => new Band(1300L * p1, q: 0.55),
            var c58_ when c58_ == SfxKind.Glide => new Band(900L * p1, q: 0.9),
            var c59_ when c59_ == SfxKind.Splash => new Band(600L * p1, q: 0.8),
            var c60_ when c60_ == SfxKind.Swim => new Band(420L * p1, q: 1.4),
            var c61_ when c61_ == SfxKind.LineCast => new Band(2600L * p1, q: 1.6),
            var c62_ when c62_ == SfxKind.BobberPlop => new Band(1100L * p1, q: 0.9),
            var c63_ when c63_ == SfxKind.FishPlop => new Band(1400L * p1, q: 1.1),
            var c64_ when c64_ == SfxKind.BirdCall => new Band(3200L * p1, q: 1.0),
            var c640_ when c640_ == SfxKind.Bite => new Band((700L + 1500L * E.Bright) * p1, q: 0.8),
            _ => new Band(300.0),
        }));
        _lp = ((Low)(E.Kind switch
        {
            var c66_ when c66_ == SfxKind.Step => new Low(((double)(E.Surface switch
            {
                var c67_ when c67_ == Surface.Sand => 900L * p1,
                var c68_ when c68_ == Surface.Snow => 450L * p1,
                var c69_ when c69_ == Surface.Water => 650L * p1,
                _ => 500L * p1,
            }))),
            var c71_ when c71_ == SfxKind.Colossus => new Low(120L + 500L * E.Bright),
            var c72_ when ((c72_ == SfxKind.HitFlesh || c72_ == SfxKind.HitWet) || c72_ == SfxKind.Hurt) => new Low(700L * p1),
            var c73_ when c73_ == SfxKind.Thump => new Low(220L * p1),
            var c74_ when c74_ == SfxKind.SpellFire => new Low(1200L * p1),
            var c75_ when c75_ == SfxKind.SpellEarth => new Low(260L * p1),
            var c76_ when c76_ == SfxKind.Splash => new Low(300L + 300L * E.Bright),
            var c77_ when c77_ == SfxKind.Swim => new Low(240L * p1),
            var c770_ when c770_ == SfxKind.Bite => new Low(420L * p1),
            _ => new Low(8000.0),
        }));
        // Segundo polo del agua (§10.11): el golpecito del plip y el
        // murmullo de la brazada sin agudos; el chapuzón entero, apagado.
        _lp2 = ((Low)(E.Kind switch
        {
            var c79_ when c79_ == SfxKind.Step => new Low(650L * p1),
            var c80_ when c80_ == SfxKind.Swim => new Low(240L * p1),
            var c81_ when c81_ == SfxKind.Splash => new Low((1500L + 700L * E.Bright) * p1),
            _ => new Low(8000.0),
        }));
        if (E.Kind == SfxKind.Splash)
        {
            // Burbujas: 3 a 6, a destiempo, más graves si es grande.
            long n = 3 + D.Floor((_n.Unit() * 3L));
            for (long k = 0; k < n; k++)
            {
                _bubbles.Add(D.Let<(double, double, double), (double Amp, double At, double Hz)>((0.04 + _n.Unit() * (0.12 + 0.3 * E.Bright), (500L + 900L * _n.Unit()) * p1 * (1.15 - 0.4 * E.Bright), 0.5 + 0.5 * _n.Unit()), static r_ => (Amp: r_.Item3, At: r_.Item1, Hz: r_.Item2)));
            }
        }
        if ((E.Kind == SfxKind.Step) && (E.Surface == Surface.Water))
        {
            // La gota del plip y, la mitad de las veces, una gotita después.
            _bubble = 300L + 220L * _n.Unit();
            _dripAt = (_n.Unit() < 0.5) ? 0.07 + 0.05 * _n.Unit() : -1.0;
        }
        if (E.Kind == SfxKind.Swim)
        {
            // Una o dos burbujas graves en medio de la brazada.
            long n = 1 + D.Floor((_n.Unit() * 2L));
            for (long k = 0; k < n; k++)
            {
                _bubbles.Add(D.Let<(double, double, double), (double Amp, double At, double Hz)>((_length * (0.2 + 0.45 * _n.Unit()), (170L + 130L * _n.Unit()) * p1, 0.5 + 0.5 * _n.Unit()), static r_ => (Amp: r_.Item3, At: r_.Item1, Hz: r_.Item2)));
            }
        }
    }

    /// <summary>
    /// Nivel de cada tipo frente al ambiente (~−30 dBFS) y a la música
    /// (−27): los pasos y el roce, sutiles (pico ≈ −22 dBFS al 100 %).
    /// </summary>
    public double _level
    {
        get => ((double)(E.Kind switch
        {
            var c83_ when c83_ == SfxKind.Step && (E.Surface == Surface.Water) => 0.2 * _plipLevel,
            var c84_ when c84_ == SfxKind.Step => 0.2,
            var c85_ when c85_ == SfxKind.Brush => 0.2,
            var c86_ when c86_ == SfxKind.Whoosh => 0.5,
            var c87_ when c87_ == SfxKind.Pickup => 1.0,
            var c88_ when c88_ == SfxKind.Colossus => 0.7,
            var c89_ when c89_ == SfxKind.Swish => 0.7,
            var c90_ when ((c90_ == SfxKind.HitFlesh || c90_ == SfxKind.HitHard) || c90_ == SfxKind.HitWet) => 1.0,
            var c91_ when c91_ == SfxKind.Clang => 0.8,
            var c92_ when c92_ == SfxKind.Parry => 0.8,
            var c93_ when c93_ == SfxKind.Cloth => 0.6,
            var c94_ when c94_ == SfxKind.BowString => 0.8,
            var c95_ when ((((((c95_ == SfxKind.SpellFire || c95_ == SfxKind.SpellIce) || c95_ == SfxKind.SpellZap) || c95_ == SfxKind.SpellEarth) || c95_ == SfxKind.SpellWater) || c95_ == SfxKind.SpellHeal) || c95_ == SfxKind.SpellWind) => 0.7,
            var c96_ when c96_ == SfxKind.Hurt => 0.9,
            var c97_ when c97_ == SfxKind.Pant => 0.5,
            var c98_ when c98_ == SfxKind.Thump => 1.0,
            var c99_ when c99_ == SfxKind.Flap => 0.085,
            var c100_ when c100_ == SfxKind.Glide => 0.093,
            var c101_ when c101_ == SfxKind.BirdCall => 0.75,
            var c102_ when c102_ == SfxKind.Splash => 0.18,
            var c103_ when c103_ == SfxKind.LineCast => 0.8,
            var c104_ when c104_ == SfxKind.BobberPlop => 0.2,
            var c105_ when c105_ == SfxKind.FishPlop => 0.1,
            var c106_ when c106_ == SfxKind.HeartUp => 0.55,
            var c107_ when c107_ == SfxKind.Swim => _swimLevel,
            var c1070_ when c1070_ == SfxKind.Bite => 0.9,
        }));
    }

    public void Render(double[] l, double[] r, long frames, double volume)
    {
        long i = 0;
        if (_delay > 0)
        {
            long skip = System.Math.Min(_delay, frames);
            _delay -= skip;
            i = skip;
        }
        long total = D.Round((_length * SynthLib.MusicRate));
        for (; i < frames; i++)
        {
            if (_age >= total)
            {
                Done = true;
                return;
            }
            double t = (double)_age / SynthLib.MusicRate;
            // Ajustes lentos cada 32 muestras (barrido del soplo).
            if ((_age & 31) == 0)
            {
                _tune(t);
            }
            _age++;
            double s = _sample(t) * _gain * volume * _level;
            if (E.Kind == SfxKind.Whoosh)
            {
                // El soplo cruza el estéreo de un lado al otro (§10.4).
                double k = t / _length;
                double p = (D.Clamp((double)(E.Pan + (1L - 2L * E.Pan) * k), 0.0, 1.0) * System.Math.PI) / 2L;
                l[i] += s * System.Math.Cos(p);
                r[i] += s * System.Math.Sin(p);
            }
            else
            {
                l[i] += s * _gl;
                r[i] += s * _gr;
            }
        }
    }

    public void _tune(double t)
    {
        switch (E.Kind)
        {
            case var c108_ when c108_ == SfxKind.Whoosh:
                _b1.Tune(350L + 900L * System.Math.Sin(System.Math.PI * D.Clamp((double)(t / _length), 0.0, 1.0)));
                break;
            case var c109_ when c109_ == SfxKind.Swish:
                // Sube de 600 a 2 400 Hz: el filo cortando el aire.
                _b1.Tune((600L + 1800L * D.Clamp((double)(t / _length), 0.0, 1.0)) * _pitch);
                break;
            case var c110_ when c110_ == SfxKind.HitWet:
                _b1.Tune((500L + 1500L * System.Math.Min(1.0, t / 0.2)) * _pitch);
                break;
            case var c111_ when c111_ == SfxKind.SpellWater:
                // El chapoteo sube de 500 a 2 000 Hz.
                _b1.Tune((500L + 1500L * D.Clamp((double)(t / _length), 0.0, 1.0)) * _pitch);
                break;
            case var c112_ when c112_ == SfxKind.SpellWind:
                // Soplo que sube y baja (los de movimiento).
                _b1.Tune((400L + 1400L * System.Math.Sin(System.Math.PI * D.Clamp((double)(t / _length), 0.0, 1.0))) * _pitch);
                break;
            case var c113_ when c113_ == SfxKind.Flap:
                // El ala baja: el aire empujado cae de ~600 a ~300 Hz.
                // El ala baja: el aire que pasa entre las plumas cae de ~1600 a
                // ~900 Hz (sin graves: aire, no tela).
                _b1.Tune((1600L - 700L * D.Clamp((double)(t / _length), 0.0, 1.0)) * _pitch);
                break;
            case var c114_ when c114_ == SfxKind.Glide:
                // El viento en las plumas sube y baja con la ráfaga.
                _b1.Tune((800L + 700L * System.Math.Sin(System.Math.PI * D.Clamp((double)(t / _length), 0.0, 1.0))) * _pitch);
                _gate = 0.75 + 0.25 * System.Math.Sin(SfxSynthLib._twoPi * 11L * t + 1.3 * System.Math.Sin(SfxSynthLib._twoPi * 3L * t));
                break;
            case var c115_ when c115_ == SfxKind.Splash:
                // El agua que salta: el ruido sube de grave a ~1,3 kHz (antes
                // a 2,6: siseaba, §10.11).
                _b1.Tune((450L + 850L * System.Math.Min(1.0, t / (0.12 + 0.1 * E.Bright))) * _pitch);
                break;
            case var c116_ when c116_ == SfxKind.LineCast:
                // El carrete suelta sedal cada vez más despacio: el zumbido se
                // corta a ~60 → 20 golpes por segundo.
                _gate = (System.Math.Sin(SfxSynthLib._twoPi * (60L * t - 33L * t * t)) > (-0.2)) ? 1.0 : 0.35;
                break;
            case var c117_ when c117_ == SfxKind.SpellZap:
                // El chisporroteo del rayo: el ruido se corta a saltos.
                _gate = (_n.Unit() < 0.5) ? 1.0 : 0.1;
                break;
            case var c118_ when c118_ == SfxKind.Step && (E.Surface == Surface.Snow):
                // Crujido granulado: el ruido se abre y se cierra a saltos.
                _gate = (_n.Unit() < 0.55) ? 1.0 : 0.15;
                break;
            default:
                break;
        }
    }

    public double _sin(double hz)
    {
        _ph += hz / SynthLib.MusicRate;
        if (_ph > 1L)
        {
            _ph -= 1L;
        }
        return System.Math.Sin(SfxSynthLib._twoPi * _ph);
    }

    /// <summary>Sube suave de 0 a 1 en [a] s (medio coseno): ningún ataque pica.</summary>
    public static double _rise(double t, double a)
    {
        if (t >= a)
        {
            return 1.0;
        }
        double s = System.Math.Sin(((System.Math.PI / 2L) * t) / a);
        return s * s;
    }

    /// <summary>
    /// El pie en el agua (§10.11): «plip», una gota redonda que sube de
    /// tono (la burbuja que se cierra), un golpecito de agua muy apagado
    /// (ruido por dos polos de ~650 Hz) y, a veces, una gotita después.
    /// Sin siseo: nada pasa de ~2 kHz.
    /// </summary>
    public double _plip(double t, double w)
    {
        _ph += (_bubble * _pitch * (1L + 3.5 * t)) / SynthLib.MusicRate;
        double drop = System.Math.Sin(SfxSynthLib._twoPi * _ph) * _rise(t, 0.005) * System.Math.Exp((-t) / 0.045);
        double body = _lp2.Run(_lp.Run(w)) * _rise(t, 0.008) * System.Math.Exp((-t) / 0.035) * 3L;
        double drip = 0.0;
        double t2 = t - _dripAt;
        if (_dripAt > 0L && t2 > 0L)
        {
            _ph2 += (_bubble * 1.45 * _pitch * (1L + 3L * t2)) / SynthLib.MusicRate;
            drip = System.Math.Sin(SfxSynthLib._twoPi * _ph2) * _rise(t2, 0.004) * System.Math.Exp((-t2) / 0.025) * 0.3;
        }
        // Se apaga del todo al final (sin corte).
        double tail = _rise(_length - t, 0.04);
        return (drop * 0.55 + body * 0.5 + drip) * tail * 0.6;
    }

    /// <summary>
    /// Una brazada (§10.11): el agua que se empuja, un murmullo grave
    /// (ruido por dos polos de ~240 Hz y un remolino de ~420 Hz) que sube
    /// en un tercio y se va despacio, con una o dos burbujas graves.
    /// </summary>
    public double _stroke(double t, double w)
    {
        double k = D.Clamp((double)(t / _length), 0.0, 1.0);
        double env = default;
        if (k < 0.3)
        {
            double s = System.Math.Sin(((System.Math.PI / 2L) * k) / 0.3);
            env = s * s;
        }
        else
        {
            double c = System.Math.Cos(((System.Math.PI / 2L) * (k - 0.3)) / 0.7);
            env = c * c;
        }
        double rumble = _lp2.Run(_lp.Run(w)) * 6L;
        double swirl = _b1.Run(w) * 0.35;
        double bubbles = 0.0;
        foreach ((double Amp, double At, double Hz) b in _bubbles)
        {
            double bt = t - b.At;
            if (bt < 0L || bt > 0.2)
            {
                continue;
            }
            bubbles += System.Math.Sin(SfxSynthLib._twoPi * b.Hz * (1L + 2.5 * bt) * bt) * _rise(bt, 0.006) * System.Math.Exp((-bt) / 0.045) * b.Amp;
        }
        return ((rumble + swirl) * env + bubbles * 0.35) * _rise(_length - t, 0.05);
    }

    public double _sample(double t)
    {
        double w = _n.Next();
        switch (E.Kind)
        {
            case var c119_ when c119_ == SfxKind.Step && (E.Surface == Surface.Water):
                return _plip(t, w);
            case var c120_ when c120_ == SfxKind.Step:
                // Golpe del pie: seno grave que cae.
                double thump = _sin(80L * _pitch * (1L + 0.6 * System.Math.Exp((-t) * 60L))) * System.Math.Exp((-t) / 0.035);
                switch (E.Surface)
                {
                    case var c121_ when c121_ == Surface.Dirt:
                        return thump * 0.55 + _lp.Run(w) * System.Math.Exp((-t) / 0.05) * 0.9;
                    case var c122_ when c122_ == Surface.Grass:
                        return thump * 0.35 + _b1.Run(w) * System.Math.Exp((-t) / 0.06) * 0.35 + _lp.Run(w) * System.Math.Exp((-t) / 0.04) * 0.4;
                    case var c123_ when c123_ == Surface.Rock:
                        return thump * 0.3 + _b1.Run(w) * System.Math.Exp((-t) / 0.012) * 0.9;
                    case var c124_ when c124_ == Surface.Sand:
                        double env8 = (t < 0.02) ? t / 0.02 : System.Math.Exp((-(t - 0.02)) / 0.07);
                        return _lp.Run(w) * env8 * 1.1 + thump * 0.15;
                    case var c125_ when c125_ == Surface.Water:
                        return 0.0;
                    case var c126_ when c126_ == Surface.Snow:
                        double env7 = ((t < 0.015) ? (double)(t / 0.015) : (double)(1L)) * System.Math.Exp((-t) / 0.1);
                        return _b1.Run(w) * _gate * env7 * 0.6 + _lp.Run(w) * env7 * 0.5 + thump * 0.2;
                    default: throw new DartStateError("switch");
                }
                break;
            case var c127_ when c127_ == SfxKind.Brush:
                double env2 = System.Math.Sin(System.Math.PI * System.Math.Min(1.0, t / 0.28));
                return _b1.Run(w) * env2 * env2 * 0.5;
            case var c128_ when c128_ == SfxKind.Whoosh:
                double k = System.Math.Sin(System.Math.PI * D.Clamp((double)(t / _length), 0.0, 1.0));
                return _b1.Run(w) * k * k * 0.12;
            case var c129_ when c129_ == SfxKind.Pickup:
                // Dos notas de campanita, la 2.ª una 5.ª arriba a los 70 ms.
                double note(double ph, double t0)
                {
                    if (t0 < 0L)
                    {
                        return 0.0;
                    }
                    double env7 = ((t0 < 0.003) ? (double)(t0 / 0.003) : (double)(1L)) * System.Math.Exp((-t0) / 0.18);
                    return (System.Math.Sin(SfxSynthLib._twoPi * ph) + 0.2 * System.Math.Sin(2L * SfxSynthLib._twoPi * ph)) * env7;
                }
                _ph += 1318.5 / SynthLib.MusicRate;
                if (t >= 0.07)
                {
                    _ph2 += 1975.5 / SynthLib.MusicRate;
                }
                return (note(_ph, t) + 0.8 * note(_ph2, t - 0.07)) * 0.08;
            case var c130_ when c130_ == SfxKind.Swish:
                double k2 = System.Math.Sin(System.Math.PI * D.Clamp((double)(t / _length), 0.0, 1.0));
                return _b1.Run(w) * k2 * k2 * 0.9;
            case var c131_ when c131_ == SfxKind.HitFlesh:
                // Golpe sordo: seno grave que cae y ruido apagado.
                double body2 = _sin(60L * _pitch * (1L + 0.85 * System.Math.Exp((-t) * 40L))) * System.Math.Exp((-t) / 0.06);
                return (body2 * 0.7 + _lp.Run(w) * System.Math.Exp((-t) / 0.03) * 1.4) * 0.5;
            case var c132_ when c132_ == SfxKind.HitHard:
                // Seco y brillante: clic de ruido y dos parciales inarmónicos.
                double click = _b1.Run(w) * System.Math.Exp((-t) / 0.012) * 1.6;
                _ph2 += (1730L * _pitch) / SynthLib.MusicRate;
                double ring = (_sin(1170L * _pitch) + 0.6 * System.Math.Sin(SfxSynthLib._twoPi * _ph2)) * System.Math.Exp((-t) / 0.045) * 0.25;
                return (click + ring) * 0.45;
            case var c133_ when c133_ == SfxKind.HitWet:
                double body3 = _sin(70L * _pitch * (1L + 0.7 * System.Math.Exp((-t) * 35L))) * System.Math.Exp((-t) / 0.06);
                double splash = _b1.Run(w) * ((t < 0.03) ? t / 0.03 : System.Math.Exp((-(t - 0.03)) / 0.07));
                return (body3 * 0.6 + _lp.Run(w) * System.Math.Exp((-t) / 0.03) + splash * 0.8) * 0.45;
            case var c134_ when c134_ == SfxKind.Clang:
                // Metal: parciales que se apagan, con clic al chocar.
                double p(double hz, double decay)
                {
                    return System.Math.Sin(SfxSynthLib._twoPi * hz * _pitch * t) * System.Math.Exp((-t) / decay);
                }
                double metal = p(1200.0, 0.12) + 0.7 * p(1870.0, 0.09) + 0.5 * p(2650.0, 0.06);
                return (metal * 0.22 + _b1.Run(w) * System.Math.Exp((-t) / 0.008) * 0.8) * 0.5;
            case var c135_ when c135_ == SfxKind.Parry:
                // Campanada brillante con cola larga.
                double p2(double hz, double decay)
                {
                    return System.Math.Sin(SfxSynthLib._twoPi * hz * _pitch * t) * System.Math.Exp((-t) / decay);
                }
                double bell = p2(2637.0, 0.25) + 0.6 * p2(3951.0, 0.18) + 0.3 * p2(1318.5, 0.3);
                return (bell * 0.25 + _b1.Run(w) * System.Math.Exp((-t) / 0.006) * 0.7) * 0.5;
            case var c136_ when c136_ == SfxKind.Cloth:
                double env3 = System.Math.Sin(System.Math.PI * D.Clamp((double)(t / _length), 0.0, 1.0));
                return _b1.Run(w) * env3 * env3 * 0.7;
            case var c1360_ when c1360_ == SfxKind.Bite:
                // Se parte en pedacitos: cinco crujidos cada vez más flojos.
                double crunch = 0;
                for (var bit = 0; bit < 5; bit++)
                {
                    double since = t - (0.028 * bit + 0.004 * System.Math.Sin(bit * 7.3 + _pitch * 40));
                    if (since > 0) crunch += System.Math.Exp((-since) / 0.009) * (1 - 0.15 * bit);
                }
                return (_b1.Run(w) * crunch * 1.1 + _lp.Run(w) * System.Math.Exp((-t) / 0.05) * 0.8) * System.Math.Min(1, t / 0.002) * 0.4;
            case var c137_ when c137_ == SfxKind.BowString:
                // Chasquido de cuerda: un golpe seco y un zumbido grave que cae.
                double snap = _b1.Run(w) * System.Math.Exp((-t) / 0.01) * 1.2;
                double hum = _sin(180L * _pitch * (1L + 0.3 * System.Math.Exp((-t) * 20L))) * System.Math.Exp((-t) / 0.09);
                return (snap + hum * 0.5) * 0.45;
            case var c138_ when c138_ == SfxKind.SpellFire:
                // Llamarada: ruido grave que sopla y chasquidos sueltos.
                double env4 = ((t < 0.04) ? (double)(t / 0.04) : (double)(1L)) * System.Math.Exp((-t) / 0.22);
                double crackle = (_n.Unit() < 0.02) ? w * System.Math.Exp((-t) / 0.3) : 0.0;
                return (_lp.Run(w) * env4 * 1.3 + _b1.Run(w) * env4 * 0.5 + crackle * 0.6) * 0.4;
            case var c139_ when c139_ == SfxKind.SpellIce:
                // Cristal: parciales altos que titilan y un siseo.
                double p3(double hz, double decay)
                {
                    return System.Math.Sin(SfxSynthLib._twoPi * hz * _pitch * t) * System.Math.Exp((-t) / decay);
                }
                double shimmer = 0.6 + 0.4 * System.Math.Sin(SfxSynthLib._twoPi * 18L * t);
                double glass = (p3(2093.0, 0.25) + 0.7 * p3(3136.0, 0.18) + 0.5 * p3(4186.0, 0.12)) * shimmer;
                return (glass * 0.18 + _b1.Run(w) * System.Math.Exp((-t) / 0.08) * 0.4) * 0.5;
            case var c140_ when c140_ == SfxKind.SpellZap:
                // Rayo: zumbido áspero de 110 Hz y chispazos agudos.
                double buzz = ((_sin(110L * _pitch) > 0L) ? 1.0 : -1.0) * System.Math.Exp((-t) / 0.12);
                double sparks = _b1.Run(w) * _gate * System.Math.Exp((-t) / 0.15);
                return (buzz * 0.25 + sparks * 1.2) * 0.4;
            case var c141_ when c141_ == SfxKind.SpellEarth:
                // Tierra: golpe muy grave y retumbo.
                double body4 = _sin(45L * _pitch * (1L + 0.8 * System.Math.Exp((-t) * 25L))) * System.Math.Exp((-t) / 0.18);
                double rumble2 = _lp.Run(w) * ((t < 0.03) ? (double)(t / 0.03) : (double)(1L)) * System.Math.Exp((-t) / 0.3);
                return (body4 * 0.8 + rumble2 * 2L) * 0.45;
            case var c142_ when c142_ == SfxKind.SpellWater:
                double env5 = ((t < 0.03) ? (double)(t / 0.03) : (double)(1L)) * System.Math.Exp((-t) / 0.15);
                double bubble = System.Math.Sin(SfxSynthLib._twoPi * 700L * _pitch * (1L + 3L * t) * t) * System.Math.Exp((-t) / 0.1);
                return (_b1.Run(w) * env5 * 0.9 + bubble * 0.2) * 0.45;
            case var c143_ when c143_ == SfxKind.SpellHeal:
                // Tres notas que suben (sol, si, re), suaves y largas.
                double note3(double hz, double t0)
                {
                    if (t0 < 0L)
                    {
                        return 0.0;
                    }
                    double env7 = ((t0 < 0.01) ? (double)(t0 / 0.01) : (double)(1L)) * System.Math.Exp((-t0) / 0.3);
                    return System.Math.Sin(SfxSynthLib._twoPi * hz * _pitch * t0) * env7;
                }
                return (note3(784.0, t) + note3(988.0, t - 0.08) + note3(1175.0, t - 0.16)) * 0.09;
            case var c144_ when c144_ == SfxKind.SpellWind:
                double k3 = System.Math.Sin(System.Math.PI * D.Clamp((double)(t / _length), 0.0, 1.0));
                return _b1.Run(w) * k3 * k3 * 0.6;
            case var c145_ when c145_ == SfxKind.Pant:
                // Inspira corto y exhala más largo: aire en la banda de la voz.
                double inhale = (t < 0.15) ? System.Math.Sin((System.Math.PI * t) / 0.15) * 0.45 : 0.0;
                double et = t - 0.2;
                double exhale = (et <= 0L) ? 0.0 : ((et < 0.05) ? et / 0.05 : System.Math.Exp((-(et - 0.05)) / 0.12));
                return _b1.Run(w) * (inhale + exhale) * 0.5;
            case var c146_ when c146_ == SfxKind.Hurt:
                // Golpe sordo en el pecho y, apenas después, un resoplido corto
                // (aire filtrado en la banda de la voz que sube y se apaga).
                double thump2 = _sin(55L * _pitch * (1L + 0.9 * System.Math.Exp((-t) * 45L))) * System.Math.Exp((-t) / 0.07);
                double muffle = _lp.Run(w) * System.Math.Exp((-t) / 0.025);
                double bt = t - 0.05;
                double breath = (bt <= 0L) ? 0.0 : _b1.Run(w) * ((bt < 0.04) ? bt / 0.04 : System.Math.Exp((-(bt - 0.04)) / 0.08)) * 0.7;
                return (thump2 * 0.7 + muffle * 1.2 + breath) * 0.5;
            case var c147_ when c147_ == SfxKind.Thump:
                // La capa grave: un seno que cae de ~95 a 48 Hz en 0,3 s y un
                // golpe de ruido muy apagado (se siente más que se oye).
                double sub = _sin(48L * _pitch * (1L + 1.0 * System.Math.Exp((-t) * 30L))) * ((t < 0.004) ? (double)(t / 0.004) : (double)(1L)) * System.Math.Exp((-t) / 0.11);
                double knock = _lp.Run(w) * System.Math.Exp((-t) / 0.02);
                return (sub * 0.85 + knock * 1.5) * 0.5;
            case var c148_ when c148_ == SfxKind.Flap:
                // «Fsss»: aire y plumas, con entrada suave (sin golpe) y un poco
                // de roce arriba.
                double rise = (t < 0.035) ? System.Math.Sin(((System.Math.PI / 2L) * t) / 0.035) : 1.0;
                double env6 = rise * rise * System.Math.Exp((-System.Math.Max(0.0, t - 0.035)) / 0.07);
                double air = _b1.Run(w) * env6;
                double feather = w * env6 * 0.12;
                return (air + feather) * 0.5;
            case var c149_ when c149_ == SfxKind.Glide:
                double k4 = System.Math.Sin(System.Math.PI * D.Clamp((double)(t / _length), 0.0, 1.0));
                return _b1.Run(w) * _gate * k4 * k4 * 0.5;
            case var c150_ when c150_ == SfxKind.BirdCall:
                // Un grito de ave grande, propio: «kii» corto que sube y un
                // «iiiar» largo que cae, con vibrato, armónicos y un eco.
                // La envolvente: el «kii» (0–0,14 s) y el «iiiar» (desde 0,2 s).
                double cry(double t0)
                {
                    if (t0 < 0L)
                    {
                        return 0.0;
                    }
                    if (t0 < 0.14)
                    {
                        return System.Math.Sin((System.Math.PI * t0) / 0.14);
                    }
                    double u = t0 - 0.2;
                    if (u < 0L)
                    {
                        return 0.0;
                    }
                    return ((u < 0.03) ? (double)(u / 0.03) : (double)(1L)) * System.Math.Exp((-u) / 0.28);
                }
                // Fases acumuladas (la del grito y la de su eco).
                double env1 = cry(t);
                double env22 = cry(t - 0.19);
                double hzAt(double t0)
                {
                    if (t0 < 0.14)
                    {
                        return 1500L + 500L * (t0 / 0.14);
                    }
                    return 2000L - 700L * System.Math.Min(1.0, System.Math.Max(0.0, t0 - 0.2) / 0.5);
                }
                double vib = 1L + 0.025 * System.Math.Sin(SfxSynthLib._twoPi * 7L * t);
                _ph += (hzAt(t) * vib * _pitch) / SynthLib.MusicRate;
                if (t >= 0.19)
                {
                    _ph2 += (hzAt(t - 0.19) * vib * _pitch) / SynthLib.MusicRate;
                }
                // De lejos ([SfxEvent.bright] bajo) los armónicos se apagan.
                double h = E.Bright;
                double voice(double ph)
                {
                    return System.Math.Sin(SfxSynthLib._twoPi * ph) + 0.45 * h * System.Math.Sin(2L * SfxSynthLib._twoPi * ph) + 0.2 * h * System.Math.Sin(3L * SfxSynthLib._twoPi * ph);
                }
                double rasp = _b1.Run(w) * 0.12;
                return (voice(_ph) * env1 * (1L + rasp) + voice(_ph2) * env22 * 0.22) * 0.16;
            case var c151_ when c151_ == SfxKind.Splash:
                // Golpe en el agua, el rocío que sube y burbujas.
                double big = E.Bright;
                double hit = ((t < 0.006) ? (double)(t / 0.006) : (double)(1L)) * System.Math.Exp((-t) / (0.05 + 0.1 * big));
                double spray = _b1.Run(w) * ((t < 0.02) ? t / 0.02 : System.Math.Exp((-(t - 0.02)) / (0.08 + 0.18 * big)));
                double body5 = _lp.Run(w) * hit * (0.5 + 0.6 * big);
                double thud = _sin(70L * _pitch * (1L + System.Math.Exp((-t) * 30L))) * System.Math.Exp((-t) / 0.08) * big;
                double bubbles = 0.0;
                foreach ((double Amp, double At, double Hz) b in _bubbles)
                {
                    double bt2 = t - b.At;
                    if (bt2 < 0L || bt2 > 0.12)
                    {
                        continue;
                    }
                    // Una burbuja: un seno que sube rápido y se apaga.
                    bubbles += System.Math.Sin(SfxSynthLib._twoPi * b.Hz * (1L + 4L * bt2) * bt2) * System.Math.Exp((-bt2) / 0.03) * b.Amp;
                }
                // Todo por un pasabajos de ~1,5–2,2 kHz: agua, no siseo.
                return _lp2.Run((spray * 0.9 + body5 + thud * 0.5 + bubbles * 0.18) * 0.5);
            case var c152_ when c152_ == SfxKind.Swim:
                return _stroke(t, w);
            case var c153_ when c153_ == SfxKind.LineCast:
                // El silbido de la caña al principio y el zumbido del sedal que
                // sale del carrete.
                double swish = (t < 0.14) ? System.Math.Sin((System.Math.PI * t) / 0.14) * System.Math.Sin((System.Math.PI * t) / 0.14) : 0.0;
                double k5 = D.Clamp((double)(t / _length), 0.0, 1.0);
                double zip = ((t < 0.08) ? 0.0 : System.Math.Min(1.0, (t - 0.08) / 0.05)) * (1L - k5) * (1L - k5);
                return (_b1.Run(w) * (_gate * zip * 0.7) + w * swish * 0.08) * 0.5;
            case var c154_ when c154_ == SfxKind.BobberPlop:
                // «Plop»: una gota grave que sube de tono, y su salpicadura.
                double plop = System.Math.Sin(SfxSynthLib._twoPi * 260L * _pitch * (1L + 6L * t) * t) * ((t < 0.004) ? (double)(t / 0.004) : (double)(1L)) * System.Math.Exp((-t) / 0.05);
                double drip2 = _b1.Run(w) * System.Math.Exp((-t) / 0.025);
                double ring2 = System.Math.Sin(SfxSynthLib._twoPi * 900L * _pitch * (1L + 3L * t) * t) * System.Math.Exp(-D.Pow((t - 0.08) / 0.02, 2L)) * 0.25;
                return (plop * 0.9 + drip2 * 0.5 + ring2) * 0.45;
            case var c155_ when c155_ == SfxKind.FishPlop:
                // Una gota que entra: un seno que sube de tono (la cavidad que se
                // cierra), un rocío finito y, en los grandes, una gotita que
                // vuelve a caer a los 70 ms. Ataque de 3 ms: nada pica.
                double size = D.Clamp((double)E.Bright, 0.0, 1.0);
                double @base = (520L - 220L * size) * _pitch;
                double drop = System.Math.Sin(SfxSynthLib._twoPi * @base * (1L + 9L * t) * t) * ((t < 0.003) ? (double)(t / 0.003) : (double)(1L)) * System.Math.Exp((-t) / (0.025 + 0.03 * size));
                double mist = _b1.Run(w) * System.Math.Exp((-t) / (0.02 + 0.05 * size)) * size;
                double t2 = t - 0.07;
                double drip = (t2 > 0L) ? System.Math.Sin(SfxSynthLib._twoPi * @base * 1.8 * (1L + 6L * t2) * t2) * ((t2 < 0.003) ? (double)(t2 / 0.003) : (double)(1L)) * System.Math.Exp((-t2) / 0.02) * 0.35 * size : 0.0;
                return (drop * 0.8 + mist * 0.4 + drip) * 0.5;
            case var c156_ when c156_ == SfxKind.HeartUp:
                // Dos notas de campanita, sol y re, suaves y largas: la 2.ª a los
                // 0,12 s; ataque de 12 ms para que no piquen.
                double note2(double hz, double t0)
                {
                    if (t0 < 0L)
                    {
                        return 0.0;
                    }
                    double env7 = ((t0 < 0.012) ? (double)(t0 / 0.012) : (double)(1L)) * System.Math.Exp((-t0) / 0.22);
                    double p4 = SfxSynthLib._twoPi * hz * _pitch * t0;
                    return (System.Math.Sin(p4) + 0.15 * System.Math.Sin(2L * p4)) * env7;
                }
                return (note2(784.0, t) + 0.85 * note2(1175.0, t - 0.12)) * 0.07;
            case var c157_ when c157_ == SfxKind.Colossus:
                // Seno que cae de 55 a 32 Hz (más grave si es más grande) y
                // retumbo de ruido grave; de lejos, apagado.
                double f = (32L + 23L * System.Math.Exp((-t) * 3L)) * _pitch;
                double body = _sin(f) * System.Math.Exp((-t) / 0.35);
                double env = ((t < 0.05) ? (double)(t / 0.05) : (double)(1L)) * System.Math.Exp((-t) / 0.6);
                double rumble = _lp.Run(w) * env * 2.2;
                double knock2 = _b1.Run(w) * System.Math.Exp((-t) / 0.04) * 0.6 * E.Bright;
                return (body * 0.8 + rumble + knock2) * 0.5;
            default: throw new DartStateError("switch");
        }
    }
}

/// <summary>Los efectos que suenan, con su volumen (el de Ambiente, §10.8).</summary>
public partial class SfxSynth
{
    /// <summary>Tope de efectos a la vez (se roba el más viejo).</summary>
    public const long MaxVoices = 24;
    public readonly DartList<SfxSynthVoice> _voices = new DartList<SfxSynthVoice>();
    public long _seed = 1;
    /// <summary>Volumen (0..1).</summary>
    public double Volume = 0.6;

    public long Voices
    {
        get => _voices.Length;
    }

    public void Play(SfxEvent e)
    {
        if (e.Gain <= 0L)
        {
            return;
        }
        if (_voices.Length >= MaxVoices)
        {
            _voices.RemoveAt(0L);
        }
        _voices.Add(new SfxSynthVoice(e, (_seed++ * 2654435761L) & 0x7fffffff));
    }

    /// <summary>Suma [frames] muestras en [l] y [r].</summary>
    public void Render(double[] l, double[] r, long frames)
    {
        if (_voices.IsEmpty)
        {
            return;
        }
        double v = D.Clamp((double)Volume, 0.0, 1.0);
        if (v <= 0L)
        {
            _voices.Clear();
            return;
        }
        foreach (var voice in _voices)
        {
            voice.Render(l, r, frames, v);
        }
        _voices.RemoveWhere((SfxSynthVoice x) => x.Done);
    }
}
public static partial class SfxSynthLib
{
    public const double _twoPi = 6.283185307179586;
}
