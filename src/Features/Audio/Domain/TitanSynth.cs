#nullable disable
using System.Collections.Generic;
using Worldloom.Features.Audio.Domain.Music;
using M = System.Math;
namespace Worldloom.Features.Audio.Domain;

/// <summary>
/// Cómo suena un titán (`audio.md` §13): pisadas, llamadas, crujidos y
/// respiración por fórmula, dentro de un valle que devuelve el eco.
/// </summary>
public sealed class TitanSynth
{
    const double Rate = SynthLib.MusicRate;

    /// <summary>Un filtro resonante chico (pasabanda).</summary>
    struct Band
    {
        double _low, _band;
        public double Run(double x, double hz, double damp)
        {
            var f = 2 * SynthLib._sin(M.Min(hz, 7000) / Rate / 2);
            _low += f * _band;
            var high = x - _low - damp * _band;
            _band += f * high;
            return _band * damp;
        }
    }

    /// <summary>Un terrón que cae o un golpecito de corteza: corto, y se apaga.</summary>
    struct Grain { public double At, Hz, Amp, Pan, Fade; public Band Body; }

    sealed class Voice
    {
        public TitanNote Note;
        public double T, Long, Gain, Lp, LpK, F0, Rough, End, Roll, Want = 1, Crumb = 1;
        public Noise Noise;
        public Band A, B, C, D, E, F, Leaf, Leaf2;
        public Grain[] Grains = [];
        public readonly double[] Phase = new double[4], Weight = new double[20];
        public int Tick;
    }

    readonly List<Voice> _voices = [];
    readonly System.Random _rng = new(17);
    // El valle: tres rebotes cruzados y una nave al fondo.
    static readonly double[] Taps = [0.43, 0.81, 1.37], TapGain = [0.8, 0.6, 0.42], TapHz = [900, 520, 300];
    readonly double[] _ring = new double[1 << 16];
    readonly double[] _tapLp = new double[3];
    readonly Hall _hall = new();
    int _at;
    double _tail, _presence, _air, _breathing;
    Band _air1, _air2;
    readonly Noise _wind = new(9137);

    public double Volume = 0.6;
    /// <summary>La presencia buscada (0..1).</summary>
    public double Presence;
    public bool Busy => _voices.Count > 0 || _tail > 0 || _air > 1e-4 || Presence > 0;

    double Between(double a, double b) => a + (b - a) * _rng.NextDouble();

    public void Play(TitanNote n)
    {
        if (!n.Heard) return;
        // Muchas a la vez no suman nada: se va la más vieja.
        if (_voices.Count >= 12) _voices.RemoveAt(0);
        var v = new Voice { Note = n, T = -n.Delay, Noise = new Noise(_rng.Next(1, int.MaxValue)), LpK = SynthLib._lpCoef(n.AirHz), Gain = n.Loud };
        var pitch = 1 / M.Pow(n.Size, 0.3);
        switch (n.Say)
        {
            case TitanSay.Step:
                v.Long = 3.2;
                v.F0 = pitch * Between(0.9, 1.1);
                v.Roll = Between(0.11, 0.19) * M.Pow(n.Size, 0.25);
                v.Grains = new Grain[(int)(30 * n.Around)];
                for (var i = 0; i < v.Grains.Length; i++)
                {
                    // Muchas al principio y cada vez menos, como algo que rueda.
                    var at = 0.12 + 2.2 * M.Pow(_rng.NextDouble(), 1.8);
                    v.Grains[i] = new() { At = at, Hz = Between(300, 1400), Amp = Between(0.02, 0.1) * M.Exp(-at * 0.7) * n.Around, Pan = _rng.NextDouble(), Fade = Between(0.012, 0.04) };
                }
                break;
            case TitanSay.Call:
                v.Long = 5 + 3 * Gene(n.Voice, 1);
                v.F0 = pitch * (n.Realm switch { 0 => 46 + 16 * n.Voice, 1 => 70 + 25 * n.Voice, _ => 92 + 38 * n.Voice }) * Between(0.97, 1.03);
                v.Rough = n.Realm == 0 ? 0.35 + 0.35 * Gene(n.Voice, 2) : 0.06;
                v.End = Gene(n.Voice, 3) < 0.5 ? 0.62 : 1.5;
                break;
            case TitanSay.Creak:
                v.Long = Between(1.3, 2.4);
                var list = new List<Grain>();
                // Se traba y se suelta: arranca lento, se apura y vuelve a frenar.
                for (var t = 0.0; t < v.Long;)
                {
                    var x = t / v.Long;
                    list.Add(new() { At = t, Amp = Between(0.35, 1) * M.Sin(M.PI * M.Min(1, x + 0.12)) });
                    t += Between(0.6, 1.5) / (8 + 26 * M.Sin(M.PI * x));
                }
                v.Grains = [.. list];
                v.F0 = Between(0.85, 1.2) * pitch;
                break;
            default:
                v.Long = 4.6;
                v.F0 = pitch * (0.9 + 0.3 * n.Voice);
                break;
        }
        _voices.Add(v);
    }

    static double Gene(double voice, int n) { var x = M.Sin((voice * 97 + n) * 12.9898) * 43758.5453; return x - M.Floor(x); }
    static double Ease(double x) { x = M.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>Suma [n] muestras a lo que ya hay.</summary>
    public void Render(double[] l, double[] r, int n)
    {
        if (!Busy) return;
        double level = 0;
        for (var i = 0; i < n; i++)
        {
            double dryL = 0, dryR = 0, sendAll = 0, sendTaps = 0;
            for (var k = _voices.Count - 1; k >= 0; k--)
            {
                var v = _voices[k];
                v.T += 1 / Rate;
                if (v.T < 0) continue;
                if (v.T > v.Long) { _voices.RemoveAt(k); continue; }
                double aroundL = 0, aroundR = 0;
                var x = v.Note.Say switch
                {
                    TitanSay.Step => Step(v, ref aroundL, ref aroundR),
                    TitanSay.Call => Call(v),
                    TitanSay.Creak => Creak(v),
                    _ => Breath(v),
                };
                v.Lp += (x - v.Lp) * v.LpK;
                x = v.Lp * v.Gain;
                var wet = v.Note.Wet;
                double dry = x * (1 - 0.6 * wet), pan = v.Note.Pan;
                dryL += dry * M.Sqrt(1 - pan) * 1.414 + aroundL;
                dryR += dry * M.Sqrt(pan) * 1.414 + aroundR;
                var send = x * wet;
                sendAll += send + (aroundL + aroundR) * 0.12;
                // Los pasos se repiten: con los tres rebotes cada uno suena a loop. Dejan cola, casi sin rebote.
                sendTaps += v.Note.Say == TitanSay.Step ? send * 0.15 : send;
            }

            // El valle: cada rebote más oscuro y del otro lado.
            _ring[_at] = sendTaps;
            double eL = 0, eR = 0;
            for (var k = 0; k < 3; k++)
            {
                _tapLp[k] += (_ring[(_at - (int)(Taps[k] * Rate)) & 0xffff] - _tapLp[k]) * _tapK[k];
                var y = _tapLp[k] * TapGain[k];
                if (k == 1) { eL += y * 0.35; eR += y; } else { eL += y; eR += y * 0.35; }
            }
            _at = (_at + 1) & 0xffff;
            var (hL, hR) = _hall.Next(sendAll * 0.5 + eL * 0.6, sendAll * 0.5 + eR * 0.6);

            // La presencia: aire muy bajo que respira.
            _presence += (Presence - _presence) * 1.5e-5;
            double air = 0;
            if (_presence > 1e-3)
            {
                _breathing += 0.09 / Rate;
                var w = _wind.Next() * _presence * (0.55 + 0.45 * SynthLib._sin(_breathing));
                air = (_air1.Run(w, 92, 0.05) + _air2.Run(w, 138, 0.04) * 0.6) * 0.5;
            }
            double outL = dryL + eL + hL * 2.4 + air, outR = dryR + eR + hR * 2.4 + air;
            level = M.Max(level, M.Abs(outL) + M.Abs(outR));
            l[i] += outL * Volume;
            r[i] += outR * Volume;
        }
        _air = _presence;
        // Se deja de calcular cuando el eco ya no se oye.
        _tail = level > 2e-5 ? 2.0 : M.Max(0, _tail - n / Rate);
        if (_presence <= 1e-3 && Presence <= 0) _air = 0;
    }

    static readonly double[] _tapK = System.Array.ConvertAll(TapHz, SynthLib._lpCoef);

    /// <summary>Un apoyo del pie que empieza en [t] = 0: entra blando (es tierra) y se apaga en [fade].</summary>
    static double Press(double t, double rise, double fade) => t <= 0 ? 0 : Ease(t / rise) * M.Exp(-t / fade);

    /// <summary>
    /// Una pisada: el peso cae con el talón y rueda a la punta ([Voice.Roll] después). Antes era
    /// un tono que bajaba, apretado: sonaba a bombo electrónico (el dueño, 2027-01-01). Ahora el
    /// golpe es ruido en tres modos del suelo que no son múltiplos, y la tierra cruje a montoncitos.
    /// </summary>
    double Step(Voice v, ref double aroundL, ref double aroundR)
    {
        double t = v.T, w = v.Noise.Next(), dt = 1 / Rate, toe = t - v.Roll;
        double blow = Press(t, 0.022, 0.07) + 0.6 * Press(toe, 0.04, 0.09);
        // El suelo entero: un empujón grave que casi no cambia de nota.
        v.Phase[0] += (41 + 9 * M.Exp(-t * 16)) * v.F0 * dt;
        var push = SynthLib._sin(v.Phase[0]) * (Press(t, 0.02, 0.17) + 0.45 * Press(toe, 0.03, 0.15)) * 0.85;
        var ground = v.A.Run(w * blow, 57 * v.F0, 0.5) * 5.5 + v.B.Run(w * blow, 97 * v.F0, 0.6) * 4.2 + v.C.Run(w * blow, 171 * v.F0, 0.8) * 2.4;
        // Lo que rueda: a empujones, nunca parejo.
        if ((v.Tick++ & 255) == 0) v.Want = M.Pow(_rng.NextDouble(), 2.2) * 2.4;
        v.Crumb += (v.Want - v.Crumb) * 0.012;
        var earth = v.D.Run(w, 128 * v.F0, 0.9) * Press(t, 0.06, 0.55) * (0.45 + 0.55 * v.Crumb) * 1.7;
        var soil = (v.E.Run(w, 430, 1.2) * 0.7 + v.F.Run(w, 1150, 1.3) * 0.28) * (Press(t, 0.012, 0.13) + 0.8 * Press(toe, 0.03, 0.22)) * v.Crumb * 0.8;
        if (v.Note.Around > 0)
        {
            // Las hojas de alrededor tiemblan un momento después.
            var shiver = Ease((t - 0.1) / 0.25) * M.Exp(-M.Max(0, t - 0.35) / 0.5) * v.Note.Around * 0.07 * (0.5 + 0.5 * v.Crumb);
            if (shiver > 1e-5) { aroundL += v.Leaf.Run(w, 3400, 0.9) * shiver; aroundR += v.Leaf2.Run(v.Noise.Next(), 4300, 0.9) * shiver; }
            for (var i = 0; i < v.Grains.Length; i++)
            {
                ref var g = ref v.Grains[i];
                var age = t - g.At;
                if (age < 0 || age > g.Fade * 7) continue;
                // Un terrón: un soplo de ruido, no una nota.
                var y = g.Body.Run(v.Noise.Next(), g.Hz, 0.9) * M.Exp(-age / g.Fade) * M.Min(1, age / 0.002) * g.Amp * 1.6;
                aroundL += y * (1 - g.Pan); aroundR += y * g.Pan;
            }
        }
        return (push + ground + earth + soil) * 0.5 * Ease((v.Long - t) / 0.6);
    }

    double Call(Voice v)
    {
        double t = v.T, x = t / v.Long, w = v.Noise.Next();
        // Sube hasta su nota, se queda, y al final cae o salta una quinta y cae.
        double glide = 0.8 + 0.2 * Ease(x / 0.22);
        glide *= v.End < 1 ? 1 + (v.End - 1) * Ease((x - 0.6) / 0.4) : 1 + 0.5 * Ease((x - 0.42) / 0.14) - 0.45 * Ease((x - 0.7) / 0.3);
        glide *= 1 + 0.012 * SynthLib._sin(t * 3.1) * Ease((x - 0.2) / 0.3);
        var hz = v.F0 * glide;
        v.Phase[0] += hz / Rate;
        v.Phase[1] += hz * 1.006 / Rate;
        if ((v.Tick++ & 63) == 0)
        {
            // La garganta se abre en el medio y se cierra: dos formantes que se corren.
            double open = M.Sin(M.PI * M.Clamp(x * 1.05, 0, 1)), f1 = 170 + 230 * open, f2 = 480 + 420 * open, sum = 0;
            for (var k = 0; k < 20; k++)
            {
                double h = hz * (k + 1), a = 1 / M.Pow(k + 1, 0.75);
                a *= 0.12 + M.Exp(-M.Pow((h - f1) / 120, 2)) + 0.45 * M.Exp(-M.Pow((h - f2) / 170, 2));
                if (h > 1500) a = 0;
                v.Weight[k] = a; sum += a * a;
            }
            sum = 1 / M.Sqrt(M.Max(sum, 1e-6));
            for (var k = 0; k < 20; k++) v.Weight[k] *= sum;
        }
        double y = 0;
        for (var k = 0; k < 20; k++)
            if (v.Weight[k] > 0.01) y += v.Weight[k] * (SynthLib._sin(v.Phase[0] * (k + 1)) + 0.6 * SynthLib._sin(v.Phase[1] * (k + 1) + 0.3));
        // El raspado: vibra a media altura, más al empezar y al soltar.
        var rough = v.Rough * (0.35 + 0.65 * M.Abs(2 * x - 1));
        y *= 1 - rough * (0.5 + 0.5 * SynthLib._sin(v.Phase[0] * 0.5));
        var breath = v.A.Run(w, 420, 0.8) * 0.35;
        return (y * 0.42 + breath) * Ease(x / 0.14) * Ease((1 - x) / 0.35) * 0.22;
    }

    double Creak(Voice v)
    {
        double hit = 0;
        while (v.Tick < v.Grains.Length && v.Grains[v.Tick].At <= v.T) hit += v.Grains[v.Tick++].Amp * 9;
        hit += v.Noise.Next() * 0.01;
        return (v.A.Run(hit, 135 * v.F0, 0.12) * 3 + v.B.Run(hit, 310 * v.F0, 0.09) * 2.2 + v.C.Run(hit, 640 * v.F0, 0.1)) * 0.5 * Ease((v.Long - v.T) / 0.2);
    }

    double Breath(Voice v)
    {
        double t = v.T, w = v.Noise.Next();
        // Entra más agudo y corto; sale grave y largo.
        double inn = Ease(t / 0.9) * Ease((1.7 - t) / 0.6), @out = Ease((t - 1.9) / 0.5) * Ease((v.Long - t) / 1.9);
        return (v.A.Run(w, 430 * v.F0, 0.7) * inn * 0.5 + v.B.Run(w, (300 - 40 * t) * v.F0, 0.5) * @out + v.C.Run(w, 110 * v.F0, 0.3) * @out * 0.8) * 0.8;
    }
}
