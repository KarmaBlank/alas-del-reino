// Traducido de test/core/save/save_fence_test.dart.
#nullable disable
namespace Worldloom.Test.Core.Save;

public static partial class SaveFenceTestLib
{

    /// <summary>La barrera de guardados del cambio de mundo (`mundos.md` §8.3).</summary>
    public static void MainOf()
    {
        Comprobar.Test("drain espera al guardado que sigue escribiendo", async () =>
        {
            var write = new DartCompleter<object>();
            bool written = false;
            D.Unawaited(SaveFence.Track(write.Future.Then((object _1) => written = true)));
            Comprobar.Expect(SaveFence.Pending, 1L);
            new DartTimer(new DartDuration(milliseconds: 30L), (() => write.Complete()));
            await SaveFence.Drain();
            Comprobar.Expect(written, Comprobar.IsTrue);
            Comprobar.Expect(SaveFence.Pending, 0L);
        });
        Comprobar.Test("un guardado que falla no traba el cambio", async () =>
        {
            D.Unawaited(SaveFence.Track(DartFuture.Error("disco lleno")).CatchError((object _1) =>
            {
            }));
            await SaveFence.Drain();
            Comprobar.Expect(SaveFence.Pending, 0L);
        });
        Comprobar.Test("uno que no termina se espera hasta el límite", async () =>
        {
            D.Unawaited(SaveFence.Track(new DartCompleter<object>().Future));
            var w = new DartStopwatch();
            w.Start();
            await SaveFence.Drain(limit: new DartDuration(milliseconds: 80L));
            Comprobar.Expect(w.ElapsedMilliseconds, Comprobar.LessThan(1000L));
        });
    }
}
