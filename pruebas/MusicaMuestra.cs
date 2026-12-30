#nullable disable
using Worldloom.Features.Audio.Data;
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
