#nullable disable
using System.Collections.Generic;
using System.Linq;
using Worldloom.Features.Audio.Data;
namespace Worldloom.Test;

/// <summary>La voz de los titanes (`audio.md` §13).</summary>
public static class TitanVoiceTestLib
{
    const int Rate = (int)SynthLib.MusicRate;
    static void True(bool ok, string why) => Comprobar.Expect(ok, true, reason: why);

    static (double[] L, double[] R) Play(double seconds, params TitanNote[] notes)
    {
        var s = new TitanSynth { Volume = 1 };
        foreach (var n in notes) s.Play(n);
        double[] l = new double[(int)(seconds * Rate)], r = new double[l.Length], bl = new double[1024], br = new double[1024];
        for (var at = 0; at < l.Length; at += 1024)
        {
            System.Array.Clear(bl); System.Array.Clear(br);
            s.Render(bl, br, 1024);
            var k = System.Math.Min(1024, l.Length - at);
            System.Array.Copy(bl, 0, l, at, k); System.Array.Copy(br, 0, r, at, k);
        }
        return (l, r);
    }

    static double Peak(double[] x) => x.Max(System.Math.Abs);
    static double Rms(double[] x, double from, double to)
    {
        double sum = 0; int a = (int)(from * Rate), b = System.Math.Min(x.Length, (int)(to * Rate));
        for (var i = a; i < b; i++) sum += x[i] * x[i];
        return System.Math.Sqrt(sum / System.Math.Max(1, b - a));
    }
    static double Db(double v) => 20 * System.Math.Log10(System.Math.Max(v, 1e-9));
    /// <summary>Energía entre dos frecuencias (Goertzel cada 7 Hz).</summary>
    static double Energy(double[] x, double lo, double hi)
    {
        double all = 0; var n = System.Math.Min(x.Length, Rate);
        for (var hz = lo; hz < hi; hz += 7)
        {
            double c = 2 * System.Math.Cos(2 * System.Math.PI * hz / Rate), a = 0, b = 0;
            for (var i = 0; i < n; i++) { var y = x[i] + c * a - b; b = a; a = y; }
            all += a * a + b * b - c * a * b;
        }
        return all;
    }

    static TitanNote Note(TitanSay s, double d, double voice = 0.4, int realm = 0, double size = 1) => new(s, d, 0.5, size, voice, realm);

    public static void MainOf()
    {
        Comprobar.Test("lejos: más suave, más tarde, más oscuro y más eco; se calla sin escalón", () =>
        {
            TitanNote near = Note(TitanSay.Step, 60), far = Note(TitanSay.Step, 700);
            True(near.Loud > 0.85 && far.Loud is > 0.03 and < 0.12, $"{near.Loud} {far.Loud}");
            True(far.Delay > near.Delay && far.Delay <= 3 && far.AirHz < near.AirHz && far.Wet > near.Wet, "retraso, aire y eco");
            True(near.Around > 0.5 && far.Around == 0, "alrededor solo cerca");
            True(Note(TitanSay.Step, 1590).Loud < 0.001 && !Note(TitanSay.Step, 1601).Heard && Note(TitanSay.Step, 1601, size: 2).Heard, "alcance por tamaño");
        });
        Comprobar.Test("mensajes: ida y vuelta, y basura descartada", () =>
        {
            var n = new TitanNote(TitanSay.Call, 321, 0.2, 1.4, 0.7, 2);
            Comprobar.Expect(TitanNote.FromList(n.ToList().Cast<object>()).Value, n);
            True(TitanNote.FromList(DartList<object>.Of(new object[] { 9.0, 1.0, 0.0, 1.0, 0.0, 0.0 })) is null, "tipo que no existe");
            True(TitanNote.FromList(DartList<object>.Of(new object[] { 1.0, "x" })) is null, "corto");
        });
        Comprobar.Test("la pisada pesa en cualquier parlante y deja eco", () =>
        {
            var (l, r) = Play(7, Note(TitanSay.Step, 60));
            var peak = Db(System.Math.Max(Peak(l), Peak(r)));
            var low = Energy(l, 25, 90); var mid = Energy(l, 90, 400);
            D.Print($"pisada: pico {peak:0.0} dBFS, 90–400 Hz {mid / (low + mid):0.00}, cola {Db(Rms(l, 4, 5)):0} dBFS");
            True(peak is > -12 and < -4, $"pico {peak}");
            True(mid > 0.12 * (low + mid), "armónicos que se oyen en parlantes chicos");
            True(Db(Rms(l, 4, 5)) > -62 && Rms(l, 6, 7) < Rms(l, 4, 5), "el valle sigue sonando y se apaga");
            True(l.Zip(r).Max(p => System.Math.Abs(p.First - p.Second)) > 0.01, "lo de alrededor, a los dos lados");
        });
        Comprobar.Test("cada uno tiene su voz, siempre la misma, sin saturar", () =>
        {
            True(TitanVoices.VoiceOf("ciervo@1") == TitanVoices.VoiceOf("ciervo@1") && TitanVoices.VoiceOf("ciervo@1") != TitanVoices.VoiceOf("ciervo@2"), "por nombre");
            foreach (var (realm, voice) in new[] { (0, 0.1), (0, 0.9), (1, 0.4), (2, 0.7) })
            {
                var (l, r) = Play(12, Note(TitanSay.Call, 150, voice, realm));
                var peak = Db(System.Math.Max(Peak(l), Peak(r)));
                D.Print($"llamada {realm}/{voice}: pico {peak:0.0} dBFS, a los 10 s {Db(Rms(l, 10, 11)):0}");
                True(peak is > -20 and < -8, $"pico {peak}");
                True(l.All(double.IsFinite), "finito");
                for (var i = 1; i < l.Length; i++) if (System.Math.Abs(l[i] - l[i - 1]) > 0.12) { True(false, $"salto en {i}"); break; }
            }
            foreach (var s in new[] { TitanSay.Creak, TitanSay.Breath })
            {
                var peak = Db(Peak(Play(6, Note(s, 50)).L));
                D.Print($"{s}: pico {peak:0.0} dBFS");
                True(peak is > -36 and < -12, $"{s} {peak}");
            }
        });
        Comprobar.Test("cuándo hablan: espaciado, y el otro contesta", () =>
        {
            var v = new TitanVoices(3);
            TitanNear a = new("a", 900, 900, 0.5, 1, 0), b = new("b", 2000, 2000, 0.5, 1, 0);
            List<(double At, double D)> one = [], two = [];
            for (var t = 0.0; t < 1200; t += 0.05) foreach (var n in v.Advance(0.05, [a])) one.Add((t, n.Distance));
            v = new TitanVoices(3);
            for (var t = 0.0; t < 1200; t += 0.05) foreach (var n in v.Advance(0.05, [a, b])) two.Add((t, n.Distance));
            D.Print($"en 20 min: uno solo llama {one.Count} veces; dos juntos, {two.Count}");
            True(one.Count is >= 4 and <= 8, $"{one.Count} llamadas de uno en 20 min");
            for (var i = 1; i < one.Count; i++) True(one[i].At - one[i - 1].At >= TitanVoices.CallMin - 0.1, "espaciadas");
            True(two.Count <= 16, $"{two.Count} llamadas de dos en 20 min");
            True(two.Zip(two.Skip(1)).Count(p => p.First.D != p.Second.D && p.Second.At - p.First.At is > 6 and < 12) > 0, "a veces le contesta el otro");
            for (var i = 2; i < two.Count; i++) True(two[i].At - two[i - 2].At > 100, "una respuesta no pide otra");
            True(new TitanVoices().Advance(9999, [new("c", 5000, 5000, 0.5, 1, 0)]).Count == 0, "lejos, nada");
            True(TitanVoices.Presence([a]) == 0 && TitanVoices.Presence([a with { Distance = 100 }]) == 1, "presencia");
        });
        Comprobar.Test("en el menú manda la música y el titán queda lejos", () =>
        {
            var near = Note(TitanSay.Call, 60);
            True(near.FromAfar().Heard && near.FromAfar().Loud is > 0.02 and < 0.12, $"{near.FromAfar().Loud}");
            True(Note(TitanSay.Call, 3000).FromAfar().Distance == 3000, "el que ya está lejos no se acerca");
            var m = new Soundscape(4) { Eager = true };
            var l = new double[4096]; var r = new double[4096];
            double silent = 0, longest = 0;
            for (var t = 0.0; t < 520; t += 4096.0 / Rate)
            {
                m.Render(l, r, 4096, 1);
                if (t < 3 && t > 1.5) True(m.Playing, "entra enseguida");
                silent = m.Playing ? 0 : silent + 4096.0 / Rate;
                longest = System.Math.Max(longest, silent);
            }
            True(longest <= Soundscape.RestMax + 1 && m.Passages > 1, $"silencio de {longest} s, {m.Passages} pasajes");
        });
        Comprobar.Test("costo, y nada cuando no hay titanes", () =>
        {
            var s = new TitanSynth { Volume = 1 };
            True(!s.Busy, "en silencio no calcula");
            var w = System.Diagnostics.Stopwatch.StartNew();
            Play(6, Note(TitanSay.Step, 60), Note(TitanSay.Step, 90), Note(TitanSay.Call, 90), Note(TitanSay.Breath, 60));
            D.Print($"cuatro a la vez: {w.Elapsed.TotalSeconds / 6 * 100:0.0} % de un núcleo");
            True(w.Elapsed.TotalSeconds < 1.8, "menos del 30 % hasta con la PC cargada");
            s.Play(Note(TitanSay.Step, 60));
            var l = new double[1024]; var r = new double[1024];
            for (var i = 0; i < 40 * Rate / 1024; i++) s.Render(l, r, 1024);
            True(!s.Busy, "termina el eco y se apaga");
        });
        var dir = System.Environment.GetEnvironmentVariable("WL_TITANES");
        if (string.IsNullOrEmpty(dir)) return;
        Comprobar.Test("paseo junto a un titán", () =>
        {
            // Viene de lejos, pasa al lado, llama, otro le contesta y se va.
            var m = new MusicMixer(21) { Volume = 0.6 };
            m.Ambient.Volume = m.Sfx.Volume = m.Titans.Volume = 0.6;
            m.Ambient.Target = new AmbientLevels(wind: 0.35, gust: 0.3, leaves: 0.4);
            m.Play(MusicTheme.Day); m.Music.Rest(0);
            var rec = new WavRecorder(inRate: SynthLib.MusicRate);
            var block = new short[2048];
            double foot = 1; var said = new bool[8];
            for (var t = 0.0; t < 75; t += 1024.0 / Rate)
            {
                var d = 90 + 900 * System.Math.Pow(System.Math.Abs(t - 40) / 40, 1.4);
                TitanNote N(TitanSay s) => new(s, d, System.Math.Clamp(0.5 + (t - 40) / 60, 0.1, 0.9), 1, 0.35, 0);
                m.Titans.Presence = TitanVoices.Presence([new("x", d, d, 0.5, 1, 0)]);
                if ((foot -= 1024.0 / Rate) <= 0) { foot = 2.6; m.Titans.Play(N(TitanSay.Step)); }
                void Once(int k, double at, TitanNote n) { if (!said[k] && t > at) { said[k] = true; m.Titans.Play(n); } }
                Once(0, 14, N(TitanSay.Call)); Once(1, 24, new(TitanSay.Call, 1700, 0.15, 1.2, 0.85, 0));
                Once(2, 31, N(TitanSay.Creak)); Once(3, 36, N(TitanSay.Breath)); Once(4, 45, N(TitanSay.Creak)); Once(5, 52, N(TitanSay.Call));
                Once(6, 63, new(TitanSay.Call, 1500, 0.8, 1, 0.6, 2));
                m.Render(block, 1024);
                rec.Add(block, 1024);
            }
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "titan.wav"), rec.ToWav());
        });
    }
}
