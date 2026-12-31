#nullable disable
using System.Collections.Generic;
using Worldloom.Features.Audio.Domain.Music;
using M = System.Math;
namespace Worldloom.Features.Audio.Domain;

/// <summary>El clima para el oído (`audio.md` §14): lluvia y viento fuerte (0..1), y cuánto techo hay encima (0..1).</summary>
public readonly record struct StormLevels(double Rain, double Gale, double Roof)
{
    public DartList<double> ToList() => DartList<double>.Of(new[] { Rain, Gale, Roof });

    /// <summary>Lee un mensaje; null si no es uno.</summary>
    public static StormLevels? FromList(DartList<object> v)
    {
        if (v.Length != 3 || v.Any((object x) => !D.IsNum(x))) return null;
        double At(int i) => double.IsFinite(D.Num(v[i])) ? M.Clamp(D.Num(v[i]), 0, 1) : 0;
        return new(At(0), At(1), At(2));
    }

    public bool Near(StormLevels o) => M.Abs(Rain - o.Rain) < 0.01 && M.Abs(Gale - o.Gale) < 0.01 && M.Abs(Roof - o.Roof) < 0.02;

    /// <summary>
    /// Del clima del lugar al oído. [wind] es el fondo del viento y [gust] la
    /// ráfaga que pasa; bajo el agua no llega, y sobre las nubes no llueve.
    /// </summary>
    public static StormLevels Of(double rain, double wind, double gust, double roof, double underwater, bool aboveClouds)
    {
        double dry = 1 - M.Clamp(underwater, 0, 1);
        // El viento ululando empieza con el tiempo ya feo, no con una brisa.
        double k = M.Clamp((wind - 0.35) / 0.55, 0, 1);
        return new(aboveClouds ? 0 : M.Clamp(rain, 0, 1) * dry, k * k * (3 - 2 * k) * (0.55 + 0.45 * M.Clamp(gust, 0, 1)) * dry, M.Clamp(roof, 0, 1));
    }
}

/// <summary>
/// Cómo suena la tormenta (`audio.md` §14): la lluvia, gotas sueltas, el
/// viento que ulula y los truenos. Todo por fórmula.
/// </summary>
public sealed class StormSynth
{
    const double Rate = SynthLib.MusicRate;

    struct Band
    {
        double _low, _band;
        public double Run(double x, double f, double damp)
        {
            _low += f * _band;
            _band += f * (x - _low - damp * _band);
            return _band * damp;
        }
        public static double Coef(double hz) => 2 * SynthLib._sin(M.Min(hz, 7000) / Rate / 2);
    }

    /// <summary>Un trueno: el chasquido y después los retumbos, uno por tramo del rayo.</summary>
    sealed class Thunder
    {
        public double T, Long, Gain, Near, Lp, Lp2, K, Pan;
        public readonly double[] At = new double[9], Amp = new double[9], Fade = new double[9];
        public Noise Noise;
        public Band Deep, Body, Crack;
    }

    struct Drop { public double Phase, Hz, Amp, Fade, Pan; }

    readonly List<Thunder> _thunder = [];
    readonly System.Random _rng = new(41);
    readonly Noise _n1 = new(5101), _n2 = new(5231), _n3 = new(5441);
    readonly Drop[] _drops = new Drop[14];
    readonly Hall _hall = new();
    Band _hissL, _hissR, _bodyL, _bodyR, _howl1, _howl2, _howl3;
    double _rain, _gale, _roof, _t, _lpL, _lpR, _g1, _g2, _tail;
    int _next;

    public double Volume = 0.6;
    public StormLevels Target;
    public bool Busy => _thunder.Count > 0 || _tail > 0 || _rain > 1e-4 || _gale > 1e-4 || Target.Rain > 0 || Target.Gale > 0;

    double Between(double a, double b) => a + (b - a) * _rng.NextDouble();

    /// <summary>Llega un trueno de un rayo a [distance] u, con su fuerza (0..1).</summary>
    public void Strike(double loudness, double distance)
    {
        if (!double.IsFinite(loudness) || !double.IsFinite(distance)) return;
        distance = M.Max(0, distance);
        if (_thunder.Count >= 4) _thunder.RemoveAt(0);
        var far = M.Clamp(distance / 1600, 0, 1);
        var v = new Thunder
        {
            Gain = M.Clamp(loudness, 0, 1), Near = M.Exp(-distance / 320), Long = 5 + 5 * far, Noise = new Noise(_rng.Next(1, int.MaxValue)),
            // El aire se come los agudos: lejos queda solo el retumbo.
            K = SynthLib._lpCoef(150 + 5200 * M.Exp(-distance / 300)), Pan = Between(0.25, 0.75),
        };
        for (var i = 0; i < v.At.Length; i++)
        {
            v.At[i] = i == 0 ? 0 : Between(0.1, v.Long * 0.6);
            v.Amp[i] = i == 0 ? 1 - 0.5 * far : Between(0.25, 0.8) * M.Exp(-v.At[i] / (v.Long * 0.5));
            v.Fade[i] = Between(0.3, 0.9) * (1 + far);
        }
        _thunder.Add(v);
    }

    static double Ease(double x) { x = M.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }

    double Next(Thunder v)
    {
        double t = v.T, w = v.Noise.Next(), env = 0;
        for (var i = 0; i < v.At.Length; i++)
        {
            var a = t - v.At[i];
            if (a > 0) env += v.Amp[i] * M.Min(1, a / (i == 0 ? 0.004 + 0.25 * (1 - v.Near) : 0.09)) * M.Exp(-a / v.Fade[i]);
        }
        env *= Ease((v.Long - t) / 1.6);
        var deep = v.Deep.Run(w, Band.Coef(58), 0.5) * 5.5 + v.Body.Run(w, Band.Coef(130), 0.8) * 2.4;
        // El desgarro del cielo: solo de cerca, seco y a los saltos.
        var tear = v.Near * M.Exp(-t / 0.22) * (0.55 + 0.45 * SynthLib._sin(t * 31 + 3 * SynthLib._sin(t * 7)));
        var y = M.Tanh(1.6 * deep * env) * 0.75 + v.Crack.Run(w, Band.Coef(1500), 1.4) * tear * 1.5;
        v.Lp += (y - v.Lp) * v.K;
        v.Lp2 += (v.Lp - v.Lp2) * v.K;
        return v.Lp2 * v.Gain;
    }

    /// <summary>Suma [n] muestras a lo que ya hay.</summary>
    public void Render(double[] l, double[] r, int n)
    {
        if (!Busy) return;
        double kSlow = 1 - M.Exp(-1 / (1.6 * Rate)), kRoof = 1 - M.Exp(-1 / (0.5 * Rate)), level = 0;
        double fHiss = 0, fBody = 0, h1 = 0, h2 = 0, h3 = 0, lp = 0;
        for (var i = 0; i < n; i++)
        {
            _rain += (Target.Rain - _rain) * kSlow;
            _gale += (Target.Gale - _gale) * kSlow;
            _roof += (Target.Roof - _roof) * kRoof;
            if ((i & 63) == 0)
            {
                _t += 64 / Rate;
                // Cada soplo es distinto: tres vaivenes lentos que nunca coinciden.
                _g1 = 0.5 + 0.5 * SynthLib._sin(_t * 0.071 + 0.4 * SynthLib._sin(_t * 0.023));
                _g2 = 0.5 + 0.5 * SynthLib._sin(_t * 0.113 + 0.31);
                fHiss = Band.Coef(3400 + 900 * _g2); fBody = Band.Coef(750 + 250 * _g1);
                h1 = Band.Coef(210 + 150 * _g1); h2 = Band.Coef(390 + 260 * _g2); h3 = Band.Coef(95 + 40 * _g1);
                // Bajo techo la lluvia queda afuera: sin agudos, y golpea arriba.
                lp = SynthLib._lpCoef(7000 * M.Pow(0.09, _roof));
                if (_rain > 0.02 && _rng.NextDouble() < 0.02 + 0.16 * _rain)
                    _drops[_next++ % _drops.Length] = new() { Hz = Between(900, 2600) * (1 - 0.6 * _roof), Amp = Between(0.2, 1) * (0.5 + 0.5 * _rain), Fade = Between(0.006, 0.02), Pan = _rng.NextDouble() };
            }
            double a = _n1.Next(), b = _n2.Next(), c = _n3.Next();
            double rain = _rain * (0.85 + 0.15 * _g1);
            double rl = (_hissL.Run(a, fHiss, 1.3) * 0.11 + _bodyL.Run(a, fBody, 1.2) * 0.1 * _rain) * rain;
            double rr = (_hissR.Run(b, fHiss, 1.3) * 0.11 + _bodyR.Run(b, fBody, 1.2) * 0.1 * _rain) * rain;
            for (var k = 0; k < _drops.Length; k++)
            {
                ref var d = ref _drops[k];
                if (d.Amp < 1e-3) continue;
                d.Phase += d.Hz / Rate;
                var y = SynthLib._sin(d.Phase) * d.Amp * 0.022;
                d.Amp *= 1 - 1 / (d.Fade * Rate);
                rl += y * (1 - d.Pan); rr += y * d.Pan;
            }
            _lpL += (rl - _lpL) * lp; _lpR += (rr - _lpR) * lp;
            // El ulular: ruido que silba en dos notas que suben y bajan, y un cuerpo grave.
            double gale = _gale * (1 - 0.6 * _roof);
            double w1 = _howl1.Run(c, h1, 0.1) * (0.3 + 0.7 * _g1), w2 = _howl2.Run(c, h2, 0.07) * _g2, w3 = _howl3.Run(c, h3, 0.5) * 0.8;
            double wl = (w1 * 1.1 + w2 * 0.5 + w3) * gale * 0.34, wr = (w1 * 0.6 + w2 * 1.0 + w3) * gale * 0.34;
            double tl = 0, tr = 0, send = 0;
            for (var k = _thunder.Count - 1; k >= 0; k--)
            {
                var v = _thunder[k];
                v.T += 1 / Rate;
                if (v.T > v.Long) { _thunder.RemoveAt(k); continue; }
                var y = Next(v) * (1 - 0.45 * _roof) * 0.62;
                tl += y * M.Sqrt(1 - v.Pan) * 1.2; tr += y * M.Sqrt(v.Pan) * 1.2; send += y;
            }
            var (eL, eR) = _hall.Next(send * 0.5, send * 0.5);
            tl += eL * 1.3; tr += eR * 1.3;
            level = M.Max(level, M.Abs(tl) + M.Abs(tr));
            l[i] += (_lpL + wl + tl) * Volume;
            r[i] += (_lpR + wr + tr) * Volume;
        }
        _tail = level > 2e-5 ? 2.0 : M.Max(0, _tail - n / Rate);
    }
}
