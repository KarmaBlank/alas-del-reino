#nullable disable
using Worldloom.Features.Audio.Data;
using Worldloom.Features.Audio.Domain;
namespace Worldloom.Test;

/// <summary>
/// `WL_MUSICA=carpeta`: deja un `.wav` de un pasaje de cada lugar para
/// escucharlo sin abrir el juego (`audio.md` §12.6). Sin eso, no hace nada.
/// </summary>
public static class MusicaMuestraTestLib
{
    public static void MainOf()
    {
        var dir = System.Environment.GetEnvironmentVariable("WL_MUSICA");
        if (string.IsNullOrEmpty(dir)) return;
        // Un paseo de dos minutos y medio: del día a la noche, un santuario y a volar.
        Comprobar.Test("paseo", () =>
        {
            var m = new Soundscape(21);
            m.Rest(0);
            var rec = new WavRecorder(inRate: SynthLib.MusicRate);
            double[] l = new double[4410], r = new double[4410];
            var block = new short[8820];
            for (var at = 0; at < 1500; at++)
            {
                if (at == 400) m.Go(Mood.Of(MusicTheme.Night));
                if (at == 750) m.Go(Mood.Of(MusicTheme.Shrine));
                if (at == 1100) m.Go(Mood.Of(MusicTheme.Flight));
                System.Array.Clear(l);
                System.Array.Clear(r);
                m.Render(l, r, 4410, 1.6);
                for (var i = 0; i < 4410; i++)
                    (block[2 * i], block[2 * i + 1]) = ((short)(System.Math.Clamp(l[i], -1, 1) * 32767), (short)(System.Math.Clamp(r[i], -1, 1) * 32767));
                rec.Add(block, 4410);
            }
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "paseo.wav"), rec.ToWav());
        });
        // Los titanes solos (`audio.md` §13): uno de tierra que se acerca y pasa,
        // uno de mar y uno de cielo, cada uno con su voz; al final, muy lejos.
        Comprobar.Test("titanes", () =>
        {
            var y = new TitanSynth();
            var rec = new WavRecorder(inRate: SynthLib.MusicRate);
            var notes = new System.Collections.Generic.List<(double At, TitanNote Note)>();
            for (int i = 0; i < 12; i++) notes.Add((1 + i * 2.6, new TitanNote(TitanSay.Step, 20 + 45 * System.Math.Abs(i - 7), 0.3 + 0.4 * (i % 2), 1.2, 0.3, 0)));
            notes.Add((9, new TitanNote(TitanSay.Creak, 60, 0.6, 1.2, 0.3, 0)));
            notes.Add((17, new TitanNote(TitanSay.Call, 80, 0.45, 1.2, 0.3, 0)));
            notes.Add((29, new TitanNote(TitanSay.Breath, 25, 0.5, 1.2, 0.3, 0)));
            notes.Add((39, new TitanNote(TitanSay.Call, 150, 0.7, 1.4, 0.75, 1)));
            notes.Add((55, new TitanNote(TitanSay.Call, 150, 0.3, 1.0, 0.55, 2)));
            notes.Add((71, new TitanNote(TitanSay.Call, 1500, 0.5, 1.2, 0.3, 0)));
            double[] l = new double[4410], r = new double[4410];
            var block = new short[8820];
            int next = 0;
            notes.Sort((x, z) => x.At.CompareTo(z.At));
            for (var at = 0; at < 900; at++)
            {
                for (; next < notes.Count && notes[next].At <= at * 0.1; next++) y.Play(notes[next].Note);
                System.Array.Clear(l);
                System.Array.Clear(r);
                y.Render(l, r, 4410);
                for (var i = 0; i < 4410; i++)
                    (block[2 * i], block[2 * i + 1]) = ((short)(System.Math.Clamp(l[i], -1, 1) * 32767), (short)(System.Math.Clamp(r[i], -1, 1) * 32767));
                rec.Add(block, 4410);
            }
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "titanes.wav"), rec.ToWav());
        });
        Comprobar.Test("muestras de música", () => System.Threading.Tasks.Parallel.ForEach(MusicTheme.Values, new() { MaxDegreeOfParallelism = 5 }, t =>
        {
            var m = new Soundscape(21, Mood.Of(t));
            m.Rest(0);
            var rec = new WavRecorder(inRate: SynthLib.MusicRate);
            double[] l = new double[4410], r = new double[4410];
            var block = new short[8820];
            for (var at = 0; at < 1000; at++)
            {
                System.Array.Clear(l);
                System.Array.Clear(r);
                m.Render(l, r, 4410, 1);
                for (var i = 0; i < 4410; i++)
                    (block[2 * i], block[2 * i + 1]) = ((short)(System.Math.Clamp(l[i], -1, 1) * 32767), (short)(System.Math.Clamp(r[i], -1, 1) * 32767));
                rec.Add(block, 4410);
            }
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, t.EnumName + ".wav"), rec.ToWav());
        }));
    }
}
