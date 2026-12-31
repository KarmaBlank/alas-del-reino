// Traducido de features/vegetation/data/grass_tile_manager.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Data;


/// <summary>Lo que cambió en los anillos de la hierba v2 desde la revisión anterior.</summary>
public partial class GrassTileChanges
{
    /// <summary>
    /// Teselas que salen de su anillo (las que solo cambian de anillo salen
    /// aquí y vuelven a entrar en [added]).
    /// </summary>
    public readonly long[] Removed;
    /// <summary>Teselas que entran, con su anillo en [rings].</summary>
    public readonly long[] Added;
    public readonly byte[] Rings;
    /// <summary>
    /// 1 si la tesela no estaba en ningún anillo (sus datos vienen en [data],
    /// en el orden de [added], [grassTileFloats] floats cada una).
    /// </summary>
    public readonly byte[] Fresh;
    public readonly float[] Data;

    public GrassTileChanges(long[] removed, long[] added, byte[] rings, byte[] fresh, float[] data)
    {
        this.Removed = removed;
        this.Added = added;
        this.Rings = rings;
        this.Fresh = fresh;
        this.Data = data;
    }
}

/// <summary>
/// Un hilo que lleva toda la cuenta de la hierba v2 (`grass_v2.md`): qué
/// teselas hay alrededor del viajero, en qué anillo va cada una y los datos
/// de las nuevas (9 alturas y bioma: ~11 µs cada una). El hilo principal
/// solo aplica los cambios.
///
/// Recorrer las ~11 000 teselas del alcance en el hilo principal costaba
/// 4–8 ms por revisión; aquí no toca el cuadro.
/// </summary>
public partial class GrassTileManager
{
    public DartSendPort _port;
    public readonly DartReceivePort _replies = new DartReceivePort();
    public DartCompleter<GrassTileChanges> _pending;

    public struct CtorPrivate { }
    public GrassTileManager(CtorPrivate _)
    {
    }

    public static async Task<GrassTileManager> Start(PlanetConfig config)
    {
        var m = new GrassTileManager(default(GrassTileManager.CtorPrivate));
        var ready = new DartCompleter<object>();
        m._replies.Listen((object msg) =>
        {
            if (msg is DartSendPort)
            {
                m._port = ((DartSendPort)msg);
                ready.Complete();
            }
            else if (msg is Reply)
            {
                if (m._pending is { } t1_) t1_.Complete(new GrassTileChanges(removed: ((Reply)msg).Removed, added: ((Reply)msg).Added, rings: ((Reply)msg).Rings, fresh: ((Reply)msg).Fresh, data: ((Reply)msg).Data.Materialize().AsFloat32List()));
                m._pending = null;
            }
        });
        await DartIsolate.Spawn(GrassTileManagerLib._main, (Config: config, Reply: m._replies.SendPort));
        await ready.Future;
        return m;
    }

    /// <summary>Si hay una revisión en curso.</summary>
    public bool Busy
    {
        get => _pending is not null;
    }

    /// <summary>
    /// Revisa alrededor de [player] ([on] = false: quita todo). Una a la vez.
    /// [scale]: la distancia de dibujado (`rendimiento.md` §9.8, etapa C):
    /// los anillos llegan [scale] veces más lejos. [stretch]: solo el último,
    /// el de las matas ralas (`grass_v2.md`, «Hasta dónde se ve»).
    /// </summary>
    public Task<GrassTileChanges> Check(Vector3 player, bool on, double scale = 1.0, double stretch = 1.0)
    {
        var done = _pending = new DartCompleter<GrassTileChanges>();
        _port.Send((On: on, Scale: scale, Stretch: stretch, X: player.X, Y: player.Y, Z: player.Z));
        return done.Future;
    }

    public void Dispose()
    {
        _port.Send(null);
        _replies.Close();
    }
}

public partial class Reply
{
    public readonly long[] Removed;
    public readonly long[] Added;
    public readonly byte[] Rings;
    public readonly byte[] Fresh;
    public readonly DartTransferableTypedData Data;

    public Reply(long[] removed, long[] added, byte[] rings, byte[] fresh, DartTransferableTypedData data)
    {
        this.Removed = removed;
        this.Added = added;
        this.Rings = rings;
        this.Fresh = fresh;
        this.Data = data;
    }
}
public static partial class GrassTileManagerLib
{
    /// <summary>Hasta dónde se piden teselas (u, sobre el suelo).</summary>
    public static readonly GrassRings GrassTileRings = new GrassRings();

    public static void _main((PlanetConfig Config, DartSendPort Reply) start)
    {
        var sampler = new TerrainSampler(start.Config);
        // Sin pasto sobre las bocas de las cuevas (`grass_v2.md`).
        var openings = CaveSurfaceOpeningsLib.CaveOpeningsOf(start.Config);
        var grid = new GrassTileGrid(radius: start.Config.Radius, maxLevel: start.Config.MaxLevel, patchResolution: start.Config.PatchResolution);
        var placed = new DartMap<long, long>();
        // Donde no crece hierba (agua, roca…): se recuerda para no recalcular.
        var empty = new DartSet<long>();
        const long maxEmpty = 80000;
        var inbox = new DartReceivePort();
        start.Reply.Send(inbox.SendPort);
        inbox.Listen((object m) =>
        {
            if (m is null)
            {
                inbox.Close();
                return;
            }
            (bool On, double Scale, double Stretch, double X, double Y, double Z) r = ((bool On, double Scale, double Stretch, double X, double Y, double Z))m;
            DartList<long> removed = new DartList<long>();
            DartList<long> added = new DartList<long>();
            DartList<long> rings = new DartList<long>();
            DartList<long> fresh = new DartList<long>();
            DartList<float[]> data = new DartList<float[]>();
            var seen = new DartSet<long>();
            if (r.On)
            {
                var around = grid.Around(Vector3.Create(r.X, r.Y, r.Z), (GrassTileManagerLib.GrassTileRings.Far * r.Stretch + GrassTileManagerLib.GrassTileRings.Margin) * r.Scale);
                foreach ((double Distance, long Id) t in around)
                {
                    if (empty.Contains(t.Id))
                    {
                        continue;
                    }
                    long current = placed.Get(t.Id) ?? (-1);
                    long ring = GrassTileManagerLib.GrassTileRings.RingFor(t.Distance / r.Scale, current, r.Stretch);
                    if (ring >= 0)
                    {
                        seen.Add(t.Id);
                    }
                    if (ring == current)
                    {
                        continue;
                    }
                    if (current >= 0)
                    {
                        // Sale de su anillo (y quizá entra en otro, con los mismos datos).
                        removed.Add(t.Id);
                        if (ring < 0)
                        {
                            placed.RemoveOrNull(t.Id);
                            continue;
                        }
                        placed[t.Id] = ring;
                        added.Add(t.Id);
                        rings.Add(ring);
                        fresh.Add(0L);
                        continue;
                    }
                    if (ring < 0)
                    {
                        continue;
                    }
                    // Nueva: se calcula aquí mismo (~11 µs).
                    float[] d = GrassTileDataLib.BuildGrassTile(sampler, grid, t.Id, openings: openings);
                    if (d is null)
                    {
                        empty.Add(t.Id);
                        if (empty.Length > maxEmpty)
                        {
                            empty.Remove(D.L(empty.First));
                        }
                        seen.Remove(t.Id);
                        continue;
                    }
                    placed[t.Id] = ring;
                    added.Add(t.Id);
                    rings.Add(ring);
                    fresh.Add(1L);
                    data.Add(d);
                }
            }
            foreach (long id in placed.Keys.Where((long id2) => !seen.Contains(id2)).ToList())
            {
                placed.RemoveOrNull(id);
                removed.Add(id);
            }
            float[] packed = new float[data.Length * GrassTileDataLib.GrassTileFloats];
            for (long k = 0; k < data.Length; k++)
            {
                packed.SetAll(k * GrassTileDataLib.GrassTileFloats, data[k]);
            }
            start.Reply.Send(new Reply(DartTyped.Int64ListFromList(removed), DartTyped.Int64ListFromList(added), DartTyped.Uint8ListFromList(rings), DartTyped.Uint8ListFromList(fresh), DartTransferableTypedData.FromList(DartList<System.Array>.Of(new System.Array[] { packed }))));
        });
    }
}
