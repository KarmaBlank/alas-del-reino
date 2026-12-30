#nullable disable
using System.Threading;
namespace Worldloom.Core.Workers;

/// <summary>
/// Hilos que viven toda la partida y hacen los trabajos por orden de llegada.
/// Lo lento va a <see cref="Heavy"/>, para que no demore los trozos cercanos,
/// que van a <see cref="Shared"/>.
///
/// En Dart el trabajo y el resultado se copiaban; aquí se comparten: quien
/// manda un trabajo no toca sus datos hasta que vuelve.
/// </summary>
public sealed class WorkerPool
{
    public WorkerPool(long size, string name)
    {
        Size = size;
        Name = name;
    }

    /// <summary>4 hilos con 12 núcleos o más; si no, un cuarto, entre 2 y 3, y nunca más que núcleos − 4.</summary>
    public static long SharedSizeFor(long cores)
    {
        var want = cores >= 12 ? 4 : System.Math.Max(2, System.Math.Min(3, cores / 4));
        return System.Math.Max(1, System.Math.Min(want, cores - 4));
    }

    /// <summary>Trozos del mundo alrededor del jugador: cortos y urgentes.</summary>
    public static readonly WorkerPool Shared = new(SharedSizeFor(System.Environment.ProcessorCount), "trozos");

    /// <summary>Trabajos lentos que pueden esperar (aldeas, hitos, criaturas, el mar).</summary>
    public static readonly WorkerPool Heavy = new(System.Environment.ProcessorCount >= 8 ? 2 : 1, "lento");

    public readonly long Size;
    public readonly string Name;

    readonly LinkedList<(System.Action Job, long Since)> _queue = new();
    bool _started;
    long _maxWait, _over250;

    /// <summary>Espera más larga en la cola (ms) y cuántos esperaron más de 250 ms.</summary>
    public long MaxWaitMs => _maxWait;
    public long WaitsOver250 => _over250;

    /// <summary>Trabajos en cola, sin contar los que corren.</summary>
    public long Queued { get { lock (_queue) return _queue.Count; } }

    public Task Start()
    {
        lock (_queue)
        {
            if (_started) return Task.CompletedTask;
            _started = true;
        }
        for (var i = 0; i < Size; i++)
            new Thread(Loop, 16 << 20) { IsBackground = true, Name = $"{Name} {i}", Priority = ThreadPriority.BelowNormal }.Start();
        return Task.CompletedTask;
    }

    /// <summary>Corre <c>fn(arg)</c> en un hilo. <paramref name="first"/>: pasa delante de los que esperan.</summary>
    public Task<R> Run<Q, R>(System.Func<Q, R> fn, Q arg, bool first = false)
    {
        var done = new TaskCompletionSource<R>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Job()
        {
            try { done.SetResult(fn(arg)); }
            catch (System.Exception e) { done.SetException(e); }
        }
        lock (_queue)
        {
            var item = ((System.Action)Job, System.Environment.TickCount64);
            if (first) _queue.AddFirst(item); else _queue.AddLast(item);
            Monitor.Pulse(_queue);
        }
        Start();
        return done.Task;
    }

    /// <summary>Lo mismo con un trabajo que espera a otros: el hilo se queda con él hasta que termina.</summary>
    public Task<R> Run<Q, R>(System.Func<Q, Task<R>> fn, Q arg, bool first = false) =>
        Run<Q, R>(q => fn(q).GetAwaiter().GetResult(), arg, first);

    void Loop()
    {
        while (true)
        {
            System.Action job;
            lock (_queue)
            {
                while (_queue.Count == 0) Monitor.Wait(_queue);
                var (j, since) = _queue.First.Value;
                _queue.RemoveFirst();
                var wait = System.Environment.TickCount64 - since;
                if (wait > _maxWait) _maxWait = wait;
                if (wait > 250) _over250++;
                job = j;
            }
            job();
        }
    }
}
