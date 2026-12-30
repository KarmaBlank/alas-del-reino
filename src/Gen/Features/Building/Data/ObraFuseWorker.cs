// Traducido de features/building/data/obra_fuse_worker.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;


/// <summary>
/// Un trozo de malla unida empacado para cruzar de hilo sin copiarse
/// (`construccion_v3.md` §10): posiciones, normales, colores, uv e índices
/// (de 16 bits: un trozo no pasa de [ObraMeshes.chunkVertices]) en un solo
/// búfer transferible, más la caja que lo encierra (así el motor no
/// recorre las posiciones al subirlo).
/// </summary>
public partial class PackedChunk
{
    public readonly bool Stone;
    public readonly long VertexCount;
    public readonly long IndexCount;
    public readonly DartTransferableTypedData _bytes;
    /// <summary>min x, y, z, max x, y, z.</summary>
    public readonly float[] Bounds;

    public struct CtorPrivate { }
    public PackedChunk(CtorPrivate _, bool stone, long vertexCount, long indexCount, DartTransferableTypedData _bytes, float[] bounds)
    {
        this.Stone = stone;
        this.VertexCount = vertexCount;
        this.IndexCount = indexCount;
        this._bytes = _bytes;
        this.Bounds = bounds;
    }

    /// <summary>Empaca [m] (en el hilo del horneado).</summary>
    public static PackedChunk Pack(MeshArraysOfMeshArrays m, bool stone)
    {
        long v = m.VertexCount;
        long n = m.Indices.Length;
        long floats = v * 12;
        byte[] bytes = new byte[floats * 4 + n * 2];
        // En C# una vista es una copia: se llena aparte y se pasan sus bytes.
        float[] f = new float[floats];
        f.SetRange(0L, v * 3, m.Positions);
        f.SetRange(v * 3, v * 6, m.Normals);
        f.SetRange(v * 6, v * 10, m.Colors);
        f.SetRange(v * 10, v * 12, m.Uvs);
        ushort[] idx = new ushort[n];
        for (long k = 0; k < n; k++)
        {
            idx[k] = (ushort)((long)m.Indices[k]);
        }
        bytes.SetRange(0L, floats * 4, f.Buffer.AsUint8List());
        bytes.SetRange(floats * 4, floats * 4 + n * 2, idx.Buffer.AsUint8List());
        float[] b = new float[6L];
        b[0] = (float)(DartDouble.Infinity);
        b[1] = (float)(DartDouble.Infinity);
        b[2] = (float)(DartDouble.Infinity);
        b[3] = (float)(-DartDouble.Infinity);
        b[4] = (float)(-DartDouble.Infinity);
        b[5] = (float)(-DartDouble.Infinity);
        for (long k = 0; k < v; k++)
        {
            for (long a = 0; a < 3; a++)
            {
                double p = (double)m.Positions[k * 3 + a];
                if (p < (double)b[a])
                {
                    b[a] = (float)(p);
                }
                if (p > (double)b[3 + a])
                {
                    b[3 + a] = (float)(p);
                }
            }
        }
        return new PackedChunk(default(PackedChunk.CtorPrivate), stone, v, n, DartTransferableTypedData.FromList(DartList<System.Array>.Of(new System.Array[] { bytes })), b);
    }

    /// <summary>Las vistas sobre el búfer (sin copiar). Se puede abrir una sola vez.</summary>
    public (float[] Colors, ushort[] Indices, float[] Normals, float[] Positions, float[] Uvs) Open()
    {
        var buf = _bytes.Materialize();
        long v = VertexCount;
        return (Colors: buf.AsFloat32List(v * 24, v * 4), Indices: buf.AsUint16List(v * 48, IndexCount), Normals: buf.AsFloat32List(v * 12, v * 3), Positions: buf.AsFloat32List(0L, v * 3), Uvs: buf.AsFloat32List(v * 40, v * 2));
    }
}

/// <summary>Una obra unida, empacada: de cerca y de lejos, en trozos.</summary>
public partial class PackedObra
{
    public readonly DartList<PackedChunk> Near;
    public readonly DartList<PackedChunk> Far;

    public PackedObra(DartList<PackedChunk> near, DartList<PackedChunk> far)
    {
        this.Near = near;
        this.Far = far;
    }

    public static PackedObra Of(FusedObra f)
    {
        return new PackedObra(D.Build(new DartList<PackedChunk>(), l1_ =>
        {
            foreach ((MeshArraysOfMeshArrays Mesh, bool Stone) c in f.Near)
            {
                l1_.Add(PackedChunk.Pack(c.Mesh, stone: c.Stone));
            }
        }), D.Build(new DartList<PackedChunk>(), l2_ =>
        {
            foreach ((MeshArraysOfMeshArrays Mesh, bool Stone) c in f.Far)
            {
                l2_.Add(PackedChunk.Pack(c.Mesh, stone: c.Stone));
            }
        }));
    }
}

/// <summary>
/// El hilo fijo que hornea las obras y las casas de aldea (§10, corrida
/// 19): antes cada horneado era un `compute` (un isolate nuevo, con su
/// arranque y su basura) y quedaba un tirón de ~200 ms fuera del tick
/// cada tanto. Las mallas de las piezas quedan en su caché y el
/// resultado vuelve en búferes transferibles, sin copiarse.
/// </summary>
public partial class ObraFuseWorker
{
    public static ObraFuseWorker _live;
    public DartSendPort _port;
    public readonly DartReceivePort _replies = new DartReceivePort();
    public readonly DartMap<long, DartCompleter<PackedObra>> _waiting = new DartMap<long, DartCompleter<PackedObra>>();
    public readonly DartList<object> _early = new DartList<object>();
    public long _next = 0;

    public struct CtorPrivate { }
    public ObraFuseWorker(CtorPrivate _)
    {
    }

    /// <summary>El de todo el juego (lo arranca la primera vez).</summary>
    public static ObraFuseWorker Instance
    {
        get => (_live ??= D.Also(new ObraFuseWorker(default(ObraFuseWorker.CtorPrivate)), o3_ => { o3_._start(); }));
    }

    public void _start()
    {
        _replies.Listen((object msg) =>
        {
            if (msg is DartSendPort)
            {
                _port = ((DartSendPort)msg);
                _early.ForEach(((a0) => ((DartSendPort)msg).Send(a0)));
                _early.Clear();
            }
            else if (msg is (long, PackedObra))
            {
                if (_waiting.Remove((((long, PackedObra))msg).Item1) is { } t4_) t4_.Complete((((long, PackedObra))msg).Item2);
            }
            else if (msg is (long, string))
            {
                if (_waiting.Remove((((long, string))msg).Item1) is { } t5_) t5_.CompleteError(new DartStateError((((long, string))msg).Item2));
            }
        });
        DartIsolate.Spawn(ObraFuseWorkerLib._main, _replies.SendPort, debugName: "horneado de obras");
    }

    public void _send(object m)
    {
        var port = _port;
        if (port is null)
        {
            _early.Add(m);
        }
        else
        {
            port.Send(m);
        }
    }

    /// <summary>
    /// Une [parts] en el hilo. Con [house] (aldea, casa), el hilo guarda la
    /// malla de lejos para juntar la aldea con [fuseTown].
    /// </summary>
    public Task<PackedObra> Fuse(DartList<FusePart> parts, (long, long)? house = default)
    {
        long id = _next++;
        var done = _waiting[id] = new DartCompleter<PackedObra>();
        _send((id, parts, house));
        return done.Future;
    }

    /// <summary>
    /// Junta las casas ya unidas de la aldea [town], cada una con su matriz
    /// casa → aldea, y suelta lo guardado. Solo trae `far`.
    /// </summary>
    public Task<PackedObra> FuseTown(long town, DartMap<long, float[]> toTown)
    {
        long id = _next++;
        var done = _waiting[id] = new DartCompleter<PackedObra>();
        _send((id, town, toTown));
        return done.Future;
    }

    /// <summary>La aldea [town] se fue: suelta lo guardado.</summary>
    public void ForgetTown(long town)
    {
        _send(town);
    }
}
public static partial class ObraFuseWorkerLib
{

    public static void _main(DartSendPort reply)
    {
        var inbox = new DartReceivePort();
        reply.Send(inbox.SendPort);
        var towns = new DartMap<long, DartMap<long, DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)>>>();
        inbox.Listen((object m) =>
        {
            if (m is long)
            {
                towns.Remove(((long)m));
                return;
            }
            long id = (m is (long, long, DartMap<long, float[]>)) ? (((long, long, DartMap<long, float[]>))m).Item1 : (((long, DartList<FusePart>, (long, long)?))m).Item1;
            try
            {
                if (m is (long, long, DartMap<long, float[]>))
                {
                    var far = towns.Remove((((long, long, DartMap<long, float[]>))m).Item2);
                    if (far is null)
                    {
                        throw new DartStateError("aldea sin casas");
                    }
                    reply.Send((id, PackedObra.Of(new FusedObra(new DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)>(), ObraMeshes.JoinTown(D.Build(new DartList<(DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> Far, float[] ToTown)>(), l6_ =>
                    {
                        foreach (var e in (((long, long, DartMap<long, float[]>))m).Item3.Entries)
                        {
                            l6_.Add((Far: far[D.L(e.Key)], ToTown: ((float[])(object)e.Value)));
                        }
                    }))))));
                    return;
                }
                var (_, parts, house) = ((long, DartList<FusePart>, (long, long)?))m;
                var f = ObraMeshes.Fuse(parts);
                if (house is not null)
                {
                    (towns[house.Value.Item1] ??= new DartMap<long, DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)>>())[house.Value.Item2] = f.Far;
                }
                reply.Send((id, PackedObra.Of(f)));
            }
            catch (System.Exception e)
            {
                // Una obra que falla no tumba el hilo: se avisa y sigue.
                reply.Send((id, $"{D.S(e)}"));
            }
        });
    }
}
