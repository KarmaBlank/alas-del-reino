// Traducido de core/save/save_fence.dart.
#nullable disable
namespace Worldloom.Core.Save;


/// <summary>
/// Los guardados que todavía escriben (`mundos.md` §8.3). La mayoría de los
/// guardados son sincrónicos, pero alguno arma la ruta después de un
/// `await` (el mapa espera a su hilo); si en medio se cambia de mundo, el
/// archivo del mundo viejo caería en la carpeta del nuevo. El cambio de
/// mundo espera a [drain] antes de apuntar [SavePaths] a otra carpeta.
/// </summary>
public static partial class SaveFence
{
    public static readonly DartSet<Task> _pending = new DartSet<Task>();

    /// <summary>Anota [save] hasta que termine (con error o sin él).</summary>
    public static Task Track(Task save)
    {
        _pending.Add(save);
        save.WhenComplete(() => _pending.Remove(save)).Ignore();
        return save;
    }

    /// <summary>Cuántos guardados siguen escribiendo.</summary>
    public static long Pending
    {
        get => _pending.Length;
    }

    /// <summary>
    /// Espera a que terminen todos los que están escribiendo (los que se
    /// anoten mientras tanto también), hasta [limit] como mucho.
    /// </summary>
    public static async Task Drain(DartDuration limit = null)
    {
        limit ??= new DartDuration(seconds: 10L);
        var until = DartDateTime.Now().Add(limit);
        while (_pending.IsNotEmpty && DartDateTime.Now().IsBefore(until))
        {
            try
            {
                await DartFuture.Wait(_pending.ToList()).Timeout(until.Difference(DartDateTime.Now()));
            }
            catch (System.Exception _)
            {
            }
        }
    }
}
