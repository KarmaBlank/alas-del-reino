// Traducido de features/digging/data/dig_workers.dart.
#nullable disable
namespace Worldloom.Features.Digging.Data;


/// <summary>
/// Hilos fijos para los trabajos del picado y las cuevas (`cuevas_v3.md`
/// §6.1): mallar secciones, la ocupación, las cuevas y las redes v3.
///
/// Antes cada trabajo abría un isolate nuevo con `compute`, que volvía a
/// armar desde cero el suelo natural ([DigBase]) y, con v3, las redes de
/// cuevas de las regiones que pisaba (20–60 ms cada una): una sección
/// costaba 40–240 ms y, volando bajo tierra a 25 u/s, el mallado no
/// alcanzaba. Aquí cada hilo vive todo el juego y guarda lo que arma
/// (los cachés por isolate de `caveFieldOf`, [DigBase.shared], las
/// redes), así que solo el primer trabajo de cada región paga.
///
/// La función y su argumento viajan al hilo como con `compute` (mismo
/// grupo de isolates: las funciones de nivel superior se pueden mandar).
/// </summary>
public partial class DigWorkers
{
    /// <summary>Cuántos hilos hay: todos, solo con [Rush]. Quedan dos libres para el juego y el dibujo. Va antes que [Instance], que lo usa.</summary>
    public static readonly long Count = System.Math.Clamp(System.Environment.ProcessorCount - 2, Calm, 6);
    public static readonly DigWorkers Instance = new DigWorkers(default(DigWorkers.CtorPrivate));
    /// <summary>Cuántos trabajan mientras se juega: dos, como los trabajos a la vez de antes.</summary>
    public const long Calm = 2;
    /// <summary>Detrás de la pantalla de carga trabajan todos (`rendimiento.md` §12.2).</summary>
    public static bool Rush = false;
    public readonly DartList<DartSendPort> _ports = DartList<DartSendPort>.Filled(Count, null);
    public readonly DartList<DartList<DigWorkersJob>> _queued = DartList<DartList<DigWorkersJob>>.Generate(Count, (long _1) => new DartList<DigWorkersJob>());
    public readonly DartList<long> _busy = DartList<long>.Filled(Count, 0L);
    public readonly DartMap<long, (DartCompleter<object>, long)> _waiting = new DartMap<long, (DartCompleter<object>, long)>();
    public DartReceivePort _replies;
    public long _next = 0;

    public struct CtorPrivate { }
    public DigWorkers(CtorPrivate _)
    {
    }

    /// <summary>
    /// Corre `fn(arg)` en el hilo menos ocupado. Los hilos arrancan con el
    /// primer pedido; hasta tener su puerto, los pedidos esperan en cola.
    /// </summary>
    public Task<R> Run<A, R>(System.Func<A, R> fn, A arg)
    {
        _start();
        long best = 0;
        for (long i = 1; i < (Rush ? Count : Calm); i++)
        {
            if (_busy[i] < _busy[best])
            {
                best = i;
            }
        }
        long id = _next++;
        var done = new DartCompleter<object>();
        _waiting[id] = (done, best);
        _busy[best]++;
        var job = new DigWorkersJob(id, _wrap<A, R>(fn), arg);
        var port = _ports[best];
        if (port is null)
        {
            _queued[best].Add(job);
        }
        else
        {
            port.Send(job);
        }
        return done.Future.Then((object r) => (R)r);
    }

    /// <summary>
    /// Fuera de [run] para que el cierre no arrastre nada más (lo que no se
    /// puede mandar a otro isolate, como un [ReceivePort]).
    /// </summary>
    public static System.Func<object, object> _wrap<A, R>(System.Func<A, R> fn)
    {
        return (object a) => fn((A)a);
    }

    public void _start()
    {
        if (_replies is not null)
        {
            return;
        }
        var rx = _replies = new DartReceivePort();
        rx.Listen((object m) =>
        {
            if (m is var s1_ && s1_ is System.ValueTuple<long, DartSendPort> t2_ && t2_.Item1 is var i && t2_.Item2 is var p)
            {
                _ports[i] = p;
                foreach (var j in _queued[i])
                {
                    p.Send(j);
                }
                _queued[i].Clear();
                return;
            }
            var (id, ok, value) = ((long, bool, object))m;
            (DartCompleter<object>, long)? w = _waiting.RemoveOrNull(id);
            if (w is null)
            {
                return;
            }
            _busy[w.Value.Item2]--;
            if (ok)
            {
                w.Value.Item1.Complete(value);
            }
            else
            {
                w.Value.Item1.CompleteError(value ?? "error en un hilo del picado");
            }
        });
        for (long i = 0; i < Count; i++)
        {
            DartIsolate.Spawn(_main, (i, rx.SendPort), debugName: $"picado {i}");
        }
    }

    public static void _main((long, DartSendPort) args)
    {
        var (i, reply) = args;
        var inbox = new DartReceivePort();
        reply.Send((i, inbox.SendPort));
        inbox.Listen((object m) =>
        {
            var job = (DigWorkersJob)m;
            try
            {
                reply.Send((job.Id, true, job.Fn(job.Arg)));
            }
            catch (System.Exception e)
            {
                var s = new DartStackTrace();
                reply.Send((job.Id, false, $"{D.S(e)}\n{D.S(s)}"));
            }
        });
    }
}

public partial class DigWorkersJob
{
    public readonly long Id;
    public readonly System.Func<object, object> Fn;
    public readonly object Arg;

    public DigWorkersJob(long id, System.Func<object, object> fn, object arg)
    {
        this.Id = id;
        this.Fn = fn;
        this.Arg = arg;
    }
}
