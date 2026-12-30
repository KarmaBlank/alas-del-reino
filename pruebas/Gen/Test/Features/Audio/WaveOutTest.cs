// Traducido de test/features/audio/wave_out_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Audio;

public static partial class WaveOutTestLib
{

    /// <summary>
    /// La salida de Windows por `waveOut` (`audio.md` §8.1): abre, toca dos
    /// búferes de **silencio**, la placa los devuelve y cierra. Sin placa de
    /// sonido (o fuera de Windows) `open` da null y no hay nada que probar.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("waveOut: abre, devuelve los búferes y cierra", async () =>
        {
            var @out = WaveOut.Open(frames: 1024L, buffers: 2L);
            if (@out is null)
            {
                Comprobar.Expect(DartPlatform.IsWindows, Comprobar.AnyOf(Comprobar.IsTrue, Comprobar.IsFalse));
                return;
            }
            for (long k = 0; k < 2; k++)
            {
                short[] b = @out.FreeBuffer();
                Comprobar.Expect(b, Comprobar.IsNotNull);
                Comprobar.Expect(b.Length, 2048L);
                b.FillRange(0L, b.Length, 0L);
                @out.Submit();
            }
            Comprobar.Expect(@out.FreeBuffer(), Comprobar.IsNull);
            // Dos búferes de ~23 ms: en medio segundo ya volvieron.
            var until = DartDateTime.Now().Add(new DartDuration(seconds: 2L));
            while ((@out.FreeBuffer() is null) && DartDateTime.Now().IsBefore(until))
            {
                await DartFuture.Delayed(new DartDuration(milliseconds: 20L));
            }
            Comprobar.Expect(@out.FreeBuffer(), Comprobar.IsNotNull);
            @out.Close();
        });
    }
}
