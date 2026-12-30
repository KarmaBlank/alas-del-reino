// Traducido de test/features/audio/wav_recorder_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Audio;

public static partial class WavRecorderTestLib
{

    // El audio del video por cuadros (`trailer.md` §6): de 44,1 a 48 kHz,
    // 1/60 s por cuadro, sin cortes entre bloques.
    public static void MainOf()
    {
        Comprobar.Test(("un segundo a 44,1 kHz en bloques de un cuadro da 48 000 muestras " + "y el mismo tono"), () =>
        {
            var rec = new WavRecorder(inRate: 44100L);
            const double hz = 440.0;
            long n = 0;
            for (long f = 0; f < 60; f++)
            {
                short[] block = new short[735L * 2L];
                for (long i = 0; i < 735; i++, n++)
                {
                    long v = D.Round((System.Math.Sin((2L * System.Math.PI * hz * n) / 44100L) * 20000L));
                    block[2 * i] = (short)(v);
                    block[2 * i + 1] = (short)(-v);
                }
                rec.Add(block, 735L);
            }
            Comprobar.Expect(rec.Frames, Comprobar.InInclusiveRange(47998L, 48001L));
            byte[] wav = rec.ToWav();
            var b = DartByteData.SublistView(wav);
            Comprobar.Expect(DartString.FromCharCodes(wav.Sublist(0L, 4L)), "RIFF");
            Comprobar.Expect(b.GetUint32(24L, DartEndian.Little), 48000L);
            Comprobar.Expect(b.GetUint32(40L, DartEndian.Little), rec.Frames * 4);
            // Cada muestra de salida es el seno en su tiempo (sin saltos en los
            // bordes de los bloques).
            double worst = 0.0;
            for (long k = 1; k < rec.Frames - 1; k++)
            {
                long l = b.GetInt16(44 + 4 * k, DartEndian.Little);
                long r = b.GetInt16(44 + 4 * k + 2, DartEndian.Little);
                double t = ((double)(k - 1) / 48000) + 0L;
                // la primera repite la muestra 0
                double want = System.Math.Sin(2L * System.Math.PI * hz * (t + ((double)1L / 48000L) - ((double)1L / 44100L))) * 20000L;
                worst = System.Math.Max(worst, System.Math.Abs((l - want)));
                Comprobar.Expect(r, -l);
            }
            // Interpolación lineal de un seno de 440 Hz: error chico.
            Comprobar.Expect(worst, Comprobar.LessThan(400L));
        });
    }
}
