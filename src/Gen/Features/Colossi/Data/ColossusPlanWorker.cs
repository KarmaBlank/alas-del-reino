// Traducido de features/colossi/data/colossus_plan_worker.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Data;


/// <summary>
/// Un isolate que vive mientras dure el mundo con su copia del mapa de
/// costo: cada tramo nuevo manda solo de dónde sale (unos bytes) en vez
/// de copiar el mapa entero en el hilo principal (~0,7 ms).
/// </summary>
public partial class ColossusPlanWorker
{
    public readonly DartIsolate _isolate;
    public readonly DartReceivePort _inbox;
    public DartSendPort _out;
    public readonly DartMap<long, DartCompleter<ColossusRoute>> _pending = new DartMap<long, DartCompleter<ColossusRoute>>();
    public long _id = 0;

    public struct CtorPrivate { }
    public ColossusPlanWorker(CtorPrivate _, DartIsolate _isolate, DartReceivePort _inbox)
    {
        this._isolate = _isolate;
        this._inbox = _inbox;
    }

    public static async Task<ColossusPlanWorker> Start(TerrainCostMap map)
    {
        var inbox = new DartReceivePort();
        var ready = new DartCompleter<DartSendPort>();
        ColossusPlanWorker w = default;
        inbox.Listen((object m) =>
        {
            if (m is DartSendPort)
            {
                ready.Complete(((DartSendPort)m));
            }
            else if (m is (long, ColossusRoute))
            {
                if (w._pending.Remove((((long, ColossusRoute))m).Item1) is { } t1_) t1_.Complete((((long, ColossusRoute))m).Item2);
            }
        });
        var iso = await DartIsolate.Spawn(ColossusPlanWorkerLib._main, (inbox.SendPort, map));
        w = new ColossusPlanWorker(default(ColossusPlanWorker.CtorPrivate), iso, inbox);
        w._out = await ready.Future;
        return w;
    }

    /// <summary>El tramo siguiente por su continente ([ColossusPlan.next]).</summary>
    public Task<ColossusRoute> Next(Vector3 from, long seed, long leg, ColossusGait gait)
    {
        return _ask((ColossusPlanWorkerLib._next, from, (Vector3)(null), seed, leg, gait));
    }

    /// <summary>«Ir hacia donde miras» ([ColossusPlan.toward], §11.4).</summary>
    public Task<ColossusRoute> Toward(Vector3 from, Vector3 target, long seed, ColossusGait gait)
    {
        return _ask((ColossusPlanWorkerLib._toward, from, target, seed, 0L, gait));
    }

    /// <summary>Que lo vea pronto ([ColossusPlan.approach], §11.1).</summary>
    public Task<ColossusRoute> Approach(Vector3 from, Vector3 viewer, long seed, ColossusGait gait)
    {
        return _ask((ColossusPlanWorkerLib._approach, from, viewer, seed, 0L, gait));
    }

    public Task<ColossusRoute> _ask((long, Vector3, Vector3, long, long, ColossusGait) job)
    {
        var @out = _out;
        if (@out is null)
        {
            return DartFuture.Value<ColossusRoute>();
        }
        long id = (++_id);
        var c = new DartCompleter<ColossusRoute>();
        _pending[id] = c;
        @out.Send((id, job));
        return c.Future;
    }

    public void Dispose()
    {
        _out = null;
        _isolate.Kill(priority: DartIsolate.Immediate);
        _inbox.Close();
        foreach (var c in _pending.Values)
        {
            c.Complete(null);
        }
        _pending.Clear();
    }
}
public static partial class ColossusPlanWorkerLib
{
    public const long _next = 0;
    public const long _toward = 1;
    public const long _approach = 2;

    /// <summary>Arma el tramo de [job] con [map] (en el isolate, o en `Isolate.run`).</summary>
    public static ColossusRoute SolvePlanJob(TerrainCostMap map, (long, Vector3, Vector3, long, long, ColossusGait) job)
    {
        var (what, from, to, seed, leg, gait) = job;
        try
        {
            return ((ColossusRoute)(what switch
            {
                var c2_ when c2_ == ColossusPlanWorkerLib._toward => ColossusPlan.Toward(map, from, to, seed, gait),
                var c3_ when c3_ == ColossusPlanWorkerLib._approach => ColossusPlan.Approach(map, from, to, seed, gait),
                _ => ColossusPlan.Next(map, from, seed, leg, gait: gait),
            }));
        }
        catch (System.Exception _)
        {
            return null;
        }
    }

    public static void _main((DartSendPort, TerrainCostMap) args)
    {
        var (@out, map) = args;
        var inbox = new DartReceivePort();
        @out.Send(inbox.SendPort);
        inbox.Listen((object m) =>
        {
            var (id, job) = ((long, (long, Vector3, Vector3, long, long, ColossusGait)))m;
            @out.Send((id, ColossusPlanWorkerLib.SolvePlanJob(map, job)));
        });
    }
}
