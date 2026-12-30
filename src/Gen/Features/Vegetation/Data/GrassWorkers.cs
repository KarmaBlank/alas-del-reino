// Traducido de features/vegetation/data/grass_workers.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Data;


/// <summary>
/// Hilos fijos que arman la hierba (`grass.md`, "Carga suave").
///
/// Antes cada tanda abría un isolate nuevo con `compute` (y rehacía el
/// muestreador del terreno), armaba 8 parches juntos y los devolvía todos
/// a la vez: al volar rápido no alcanzaba y luego aparecían de golpe. Aquí
/// cada hilo vive todo el juego, arma de a un parche y lo devuelve apenas
/// está, sin copiar los arreglos ([TransferableTypedData]).
/// </summary>
public partial class GrassWorkers
{
    public readonly DartList<DartSendPort> _ports = new DartList<DartSendPort>();
    public readonly DartReceivePort _replies = new DartReceivePort();
    public readonly DartMap<long, DartCompleter<DartList<GrassMesh>>> _waiting = new DartMap<long, DartCompleter<DartList<GrassMesh>>>();
    public readonly DartList<long> _busy = DartList<long>.Of(new long[] { 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L });
    public readonly DartMap<long, long> _workerOf = new DartMap<long, long>();
    public long _next = 0;

    public struct CtorPrivate { }
    public GrassWorkers(CtorPrivate _)
    {
    }

    public static async Task<GrassWorkers> Start(PlanetConfig config, long count = 2)
    {
        var w = new GrassWorkers(default(GrassWorkers.CtorPrivate));
        var ready = new DartCompleter<object>();
        // Cada hilo primero manda su puerto; después, parches.
        w._replies.Listen((object m) =>
        {
            if (m is DartSendPort)
            {
                w._ports.Add(((DartSendPort)m));
                if (w._ports.Length == count)
                {
                    ready.Complete();
                }
            }
            else
            {
                w._onReply(m);
            }
        });
        for (long i = 0; i < count; i++)
        {
            await DartIsolate.Spawn(GrassWorkersLib._main, (Config: config, Reply: w._replies.SendPort));
        }
        await ready.Future;
        return w;
    }

    public long Workers
    {
        get => _ports.Length;
    }

    /// <summary>Pedidos en curso en total.</summary>
    public long InFlight
    {
        get => _waiting.Length;
    }

    /// <summary>
    /// Pide un parche al hilo menos ocupado. Llega en pedazos (los vacíos
    /// no vienen; sin hierba, la lista está vacía).
    /// </summary>
    public Task<DartList<GrassMesh>> Build(PatchKey key, bool far)
    {
        long best = 0;
        for (long i = 1; i < _ports.Length; i++)
        {
            if (_busy[i] < _busy[best])
            {
                best = i;
            }
        }
        long id = _next++;
        var done = new DartCompleter<DartList<GrassMesh>>();
        _waiting[id] = done;
        _workerOf[id] = best;
        _busy[best]++;
        _ports[best].Send((Far: far, Id: id, Key: key));
        return done.Future;
    }

    public void _onReply(object m)
    {
        if (!(m is GrassWorkersReply))
        {
            return;
        }
        var done = _waiting.Remove(((GrassWorkersReply)m).Id);
        long? w = _workerOf.RemoveOrNull(((GrassWorkersReply)m).Id);
        if (w is not null)
        {
            _busy[w.Value]--;
        }
        if (done is null)
        {
            return;
        }
        done.Complete(D.Build(new DartList<GrassMesh>(), l1_ =>
        {
            foreach ((float[] Bounds, DartTransferableTypedData Colors, DartTransferableTypedData Indices, DartTransferableTypedData Normals, DartTransferableTypedData Positions, DartTransferableTypedData Uvs) d in ((GrassWorkersReply)m).Parts)
            {
                l1_.Add(new GrassMesh(positions: d.Positions.Materialize().AsFloat32List(), normals: d.Normals.Materialize().AsFloat32List(), uvs: d.Uvs.Materialize().AsFloat32List(), colors: d.Colors.Materialize().AsFloat32List(), indices: d.Indices.Materialize().AsUint32List(), bounds: d.Bounds));
            }
        }));
    }

    public void Dispose()
    {
        foreach (var p in _ports)
        {
            p.Send(null);
        }
        _replies.Close();
    }
}

public partial class GrassWorkersReply
{
    public readonly long Id;
    public readonly DartList<(float[] Bounds, DartTransferableTypedData Colors, DartTransferableTypedData Indices, DartTransferableTypedData Normals, DartTransferableTypedData Positions, DartTransferableTypedData Uvs)> Parts;

    public GrassWorkersReply(long id, DartList<(float[] Bounds, DartTransferableTypedData Colors, DartTransferableTypedData Indices, DartTransferableTypedData Normals, DartTransferableTypedData Positions, DartTransferableTypedData Uvs)> parts)
    {
        this.Id = id;
        this.Parts = parts;
    }
}
public static partial class GrassWorkersLib
{

    public static void _main((PlanetConfig Config, DartSendPort Reply) start)
    {
        var sampler = new TerrainSampler(start.Config);
        long res = start.Config.PatchResolution;
        var inbox = new DartReceivePort();
        start.Reply.Send(inbox.SendPort);
        inbox.Listen((object m) =>
        {
            if (m is null)
            {
                inbox.Close();
                return;
            }
            (bool Far, long Id, PatchKey Key) r = ((bool Far, long Id, PatchKey Key))m;
            var parts = GrassPatchBuilderLib.BuildGrassPatchParts(sampler, r.Key, res, maxRank: r.Far ? GrassPatchBuilderLib.GrassFarRank : 1.0, split: r.Far ? 1L : 2L);
            DartTransferableTypedData t(System.Array d)
            {
                return DartTransferableTypedData.FromList(DartList<System.Array>.Of(new System.Array[] { d }));
            }
            start.Reply.Send(new GrassWorkersReply(r.Id, D.Build(new DartList<(float[] Bounds, DartTransferableTypedData Colors, DartTransferableTypedData Indices, DartTransferableTypedData Normals, DartTransferableTypedData Positions, DartTransferableTypedData Uvs)>(), l2_ =>
            {
                foreach (var mesh in parts)
                {
                    if (!mesh.IsEmpty)
                    {
                        l2_.Add(D.Let<(DartTransferableTypedData, DartTransferableTypedData, DartTransferableTypedData, DartTransferableTypedData, DartTransferableTypedData, float[]), (float[] Bounds, DartTransferableTypedData Colors, DartTransferableTypedData Indices, DartTransferableTypedData Normals, DartTransferableTypedData Positions, DartTransferableTypedData Uvs)>((t(mesh.Positions), t(mesh.Normals), t(mesh.Uvs), t(mesh.Colors), t(mesh.Indices), GrassMesh.Measure(mesh.Positions)), static r_ => (Bounds: r_.Item6, Colors: r_.Item4, Indices: r_.Item5, Normals: r_.Item2, Positions: r_.Item1, Uvs: r_.Item3)));
                    }
                }
            })));
        });
    }
}
