// Traducido de features/scenery/data/scenery_place_worker.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>
/// Un hilo fijo que reparte la escenografía (`scenery_v2.md` §2.2), como
/// el del pasto. Antes cada tanda era un `compute` (un isolate nuevo):
/// el muestreador y el índice de las cuevas (`caveSurfaceOf`, ~1 s por
/// región en v3) se rearmaban en cada tanda. Aquí quedan calientes. Uno
/// por planeta: otro [PlanetConfig] cierra el anterior.
/// </summary>
public partial class SceneryPlaceWorker
{
    public static SceneryPlaceWorker _live;
    public static Task<SceneryPlaceWorker> _starting;
    public static PlanetConfig _startingFor;
    public readonly PlanetConfig Config;
    public DartSendPort _port;
    public readonly DartReceivePort _replies = new DartReceivePort();
    public readonly DartMap<long, DartCompleter<DartList<SceneryPatch>>> _waiting = new DartMap<long, DartCompleter<DartList<SceneryPatch>>>();
    public long _next = 0;

    public struct CtorPrivate { }
    public SceneryPlaceWorker(CtorPrivate _, PlanetConfig config)
    {
        this.Config = config;
    }

    /// <summary>El del planeta [config] (lo arranca la primera vez).</summary>
    public static Task<SceneryPlaceWorker> Of(PlanetConfig config)
    {
        var live = _live;
        if ((live is not null) && D.Identical(live.Config, config))
        {
            return DartFuture.Value<SceneryPlaceWorker>(live);
        }
        // El que está arrancando sirve solo si es del mismo planeta: con otra
        // semilla (cambio de mundo, `mundos.md` §8.5) se arranca otro y el
        // viejo se suelta al llegar.
        var starting = _starting;
        if ((starting is not null) && D.Identical(_startingFor, config))
        {
            return starting;
        }
        if (live is { } t1_) t1_.Dispose();
        _live = null;
        _startingFor = config;
        Task<SceneryPlaceWorker> mine = default;
        mine = _start(config).Then((SceneryPlaceWorker w) =>
        {
            if (!D.Identical(_starting, mine))
            {
                w.Dispose();
                return w;
            }
            _live = w;
            _starting = null;
            _startingFor = null;
            return w;
        });
        return _starting = mine;
    }

    public static async Task<SceneryPlaceWorker> _start(PlanetConfig config)
    {
        var w = new SceneryPlaceWorker(default(SceneryPlaceWorker.CtorPrivate), config);
        var ready = new DartCompleter<object>();
        w._replies.Listen((object msg) =>
        {
            if (msg is DartSendPort)
            {
                w._port = ((DartSendPort)msg);
                ready.Complete();
            }
            else if (msg is (long, DartList<SceneryPatch>))
            {
                if (w._waiting.Remove((((long, DartList<SceneryPatch>))msg).Item1) is { } t2_) t2_.Complete((((long, DartList<SceneryPatch>))msg).Item2);
            }
            else if (msg is (long, string))
            {
                if (w._waiting.Remove((((long, string))msg).Item1) is { } t3_) t3_.CompleteError(new DartStateError((((long, string))msg).Item2));
            }
        });
        await DartIsolate.Spawn(SceneryPlaceWorkerLib._main, (Config: config, Reply: w._replies.SendPort), debugName: "reparto");
        await ready.Future;
        return w;
    }

    /// <summary>Reparte [job] en el hilo (en el orden de sus piezas).</summary>
    public Task<DartList<SceneryPatch>> Place((DartList<SceneryKeepout> Keepouts, DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> Measures, DartList<(PatchKey Key, bool Near)> Pieces) job)
    {
        long id = _next++;
        var done = _waiting[id] = new DartCompleter<DartList<SceneryPatch>>();
        _port.Send((id, job));
        return done.Future;
    }

    public void Dispose()
    {
        foreach (var c in _waiting.Values)
        {
            c.CompleteError(new DartStateError("reparto cerrado"));
        }
        _waiting.Clear();
        _port.Send(null);
        _replies.Close();
    }
}
public static partial class SceneryPlaceWorkerLib
{

    public static void _main((PlanetConfig Config, DartSendPort Reply) start)
    {
        var sampler = new TerrainSampler(start.Config);
        var inbox = new DartReceivePort();
        start.Reply.Send(inbox.SendPort);
        inbox.Listen((object m) =>
        {
            if (m is null)
            {
                inbox.Close();
                return;
            }
            var (id, job) = ((long, (DartList<SceneryKeepout> Keepouts, DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> Measures, DartList<(PatchKey Key, bool Near)> Pieces)))m;
            try
            {
                start.Reply.Send((id, D.Build(new DartList<SceneryPatch>(), l4_ =>
                {
                    foreach ((PatchKey Key, bool Near) p in job.Pieces)
                    {
                        l4_.Add(SceneryPlacementLib.PlaceScenery(sampler, p.Key, near: p.Near, measures: job.Measures, keepouts: job.Keepouts));
                    }
                })));
            }
            catch (System.Exception e)
            {
                // Un parche que falla no tumba el hilo: se avisa y sigue.
                start.Reply.Send((id, $"{D.S(e)}"));
            }
        });
    }
}
