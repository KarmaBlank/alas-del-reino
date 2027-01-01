// Traducido de features/resources/data/small_node_field.dart.
#nullable disable
namespace Worldloom.Features.Resources.Data;


/// <summary>
/// Ramas sueltas, guijarros y matas de pasto alto (`recursos.md` §2):
/// repartidos por semilla en una rejilla propia sobre el planeta (cubo
/// equiangular, celdas de ~3,2 u), igual en todas las PCs.
///
/// Se arman por trozos de 16 × 16 celdas en un isolate; [near] solo
/// devuelve lo ya armado (lo que falta se pide y llega en un cuadro o dos).
/// </summary>
public partial class SmallNodeField : ResourceNodeSource
{
    public const double CellSize = 3.2;
    public const long Chunk = 16;
    /// <summary>
    /// Marca de "capa" de los ids de esta rejilla (la escenografía usa
    /// niveles de parche &lt; 31).
    /// </summary>
    public const long Level = 31;
    public readonly TerrainSampler Sampler;
    public readonly long _cells;
    public readonly DartMap<long, DartList<ResourceNode>> _chunks = new DartMap<long, DartList<ResourceNode>>();
    public readonly DartSet<long> _pending = new DartSet<long>();
    /// <summary>Sube cuando llega un trozo nuevo (para rearmar lo que se dibuja).</summary>
    public long Revision = 0;

    public SmallNodeField(TerrainSampler sampler)
    {
        this.Sampler = sampler;
        this._cells = _cellsFor(sampler.Config.Radius);
    }

    public static long _cellsFor(double radius)
    {
        return D.Round((((System.Math.PI / 2L) * radius) / CellSize));
    }

    public IEnumerable<ResourceNode> Near(Vector3 p, double radius)
    {
        double r2 = radius * radius;
        foreach (long key in _chunkKeysAround(p, radius))
        {
            var list = _chunks[key];
            if (list is null)
            {
                _request(key);
                continue;
            }
            foreach (var n in list)
            {
                if (n.Base.DistanceToSquared(p) <= r2)
                {
                    yield return n;
                }
            }
        }
    }

    /// <summary>Olvida los trozos lejos de [p] (memoria).</summary>
    public void ForgetFar(Vector3 p, double keep)
    {
        var keepKeys = _chunkKeysAround(p, keep).ToSet();
        _chunks.RemoveWhere((long k, DartList<ResourceNode> _1) => !keepKeys.Contains(k));
    }

    /// <summary>
    /// Los trozos de la rejilla alrededor de [p] (otras capas que usan la
    /// misma rejilla, como los nenúfares de `water.md` §13).
    /// </summary>
    public IEnumerable<long> ChunkKeysAround(Vector3 p, double radius)
    {
        return _chunkKeysAround(p, radius);
    }

    /// <summary>Celdas por lado de cada cara del cubo.</summary>
    public long Cells
    {
        get => _cells;
    }

    /// <summary>Cara y coordenadas (−1..1) de la dirección [d], y al revés.</summary>
    public static (long, double, double) FaceOf(Vector3 d)
    {
        return SmallNodeFieldLib._toFace(d);
    }

    public static Vector3 FacePoint(long face, double u, double v)
    {
        return SmallNodeFieldLib._fromFace(face, u, v);
    }

    public IEnumerable<long> _chunkKeysAround(Vector3 p, double radius)
    {
        var dir = p.Normalized();
        var (face, u, v) = SmallNodeFieldLib._toFace(dir);
        long n = _cells;
        long ci = D.Floor((((u + 1L) / 2L) * n));
        long cj = D.Floor((((v + 1L) / 2L) * n));
        long reach = D.Ceil((radius / CellSize)) + 1;
        long nChunks = D.Ceil(((double)n / Chunk));
        long i0 = D.Floor(((double)(ci - reach) / Chunk));
        long i1 = D.Floor(((double)(ci + reach) / Chunk));
        long j0 = D.Floor(((double)(cj - reach) / Chunk));
        long j1 = D.Floor(((double)(cj + reach) / Chunk));
        for (long j = j0; j <= j1; j++)
        {
            for (long i = i0; i <= i1; i++)
            {
                // En el borde de una cara no se cruza a la otra (se pierde una
                // franja angosta, sin importancia).
                if (i < 0 || j < 0 || i >= nChunks || j >= nChunks)
                {
                    continue;
                }
                yield return ((D.Shl(face, 24)) | (D.Shl(i, 12))) | j;
            }
        }
    }

    public void _request(long key)
    {
        if (_pending.Contains(key))
        {
            return;
        }
        _pending.Add(key);
        (long Cells, long Key, TerrainSampler Sampler) job = (Cells: _cells, Key: key, Sampler: Sampler);
        D.Unawaited(WorkerPool.Shared.Run<(long Cells, long Key, TerrainSampler Sampler), DartList<ResourceNode>>((a0) => SmallNodeFieldLib._buildChunkJob(a0), job).Then((DartList<ResourceNode> list) =>
        {
            _pending.Remove(key);
            _chunks[key] = list;
            Revision++;
        }, onError: (object _1) => _pending.Remove(key)));
    }

    /// <summary>Arma un trozo ya (pruebas), con las bocas de [openings].</summary>
    public DartList<ResourceNode> BuildNow(long key, SurfaceOpenings openings = null)
    {
        return SmallNodeFieldLib._buildChunk((Cells: _cells, Key: key, Sampler: Sampler), openings);
    }

    public static long ChunkKeyAt(Vector3 p, double radius)
    {
        long n = _cellsFor(radius);
        var (face, u, v) = SmallNodeFieldLib._toFace(p.Normalized());
        long i = D.DivInt(D.Floor((((u + 1L) / 2L) * n)), Chunk);
        long j = D.DivInt(D.Floor((((v + 1L) / 2L) * n)), Chunk);
        return ((D.Shl(face, 24)) | (D.Shl(i, 12))) | j;
    }
}
public static partial class SmallNodeFieldLib
{
    // ── Cubo equiangular ─────────────────────────────────────────────────
    public static readonly DartList<(long, long, long)> _axes = DartList<(long, long, long)>.Unmodifiable(new (long, long, long)[]
    {
        (0L, 1L, 2L),
        (0L, 2L, 1L),
        (1L, 2L, 0L),
        (1L, 0L, 2L),
        (2L, 0L, 1L),
        (2L, 1L, 0L),
    });
    /// <summary>Probabilidades por celda: (pasto alto, guijarro, rama).</summary>
    public static readonly DartMap<Biome, (double, double, double)> _odds = new DartMap<Biome, (double, double, double)>
    {
        { Biome.Beach, (0.0, 0.12, 0.0) },
        { Biome.Meadow, (0.4, 0.05, 0.05) },
        { Biome.DryGrass, (0.5, 0.07, 0.0) },
        { Biome.Forest, (0.1, 0.06, 0.38) },
        { Biome.ColdForest, (0.06, 0.08, 0.38) },
        { Biome.Tundra, (0.0, 0.1, 0.0) },
        { Biome.Swamp, (0.25, 0.03, 0.12) },
        { Biome.Plateau, (0.16, 0.1, 0.03) },
        { Biome.Hills, (0.1, 0.18, 0.05) },
        { Biome.Rock, (0.0, 0.15, 0.0) },
        { Biome.Cliffs, (0.0, 0.1, 0.0) },
        { Biome.Snow, (0.0, 0.04, 0.0) },
    };
    /// <summary>
    /// Media huella (u) de lo chico del suelo, con margen para el borde
    /// redondeado de la roca.
    /// </summary>
    public const double _footprint = 0.4;

    public static (long, double, double) _toFace(Vector3 d)
    {
        double ax = System.Math.Abs(d.X);
        double ay = System.Math.Abs(d.Y);
        double az = System.Math.Abs(d.Z);
        long face = default;
        if (ax >= ay && ax >= az)
        {
            face = (d.X > 0L) ? 0L : 1L;
        }
        else if (ay >= az)
        {
            face = (d.Y > 0L) ? 2L : 3L;
        }
        else
        {
            face = (d.Z > 0L) ? 4L : 5L;
        }
        var (m, a, b) = SmallNodeFieldLib._axes[face];
        var c = DartList<double>.Of(new double[] { d.X, d.Y, d.Z });
        double big = System.Math.Abs(c[m]);
        return (face, (System.Math.Atan(c[a] / big) * 4L) / System.Math.PI, (System.Math.Atan(c[b] / big) * 4L) / System.Math.PI);
    }

    public static Vector3 _fromFace(long face, double u, double v)
    {
        var (m, a, b) = SmallNodeFieldLib._axes[face];
        var c = DartList<double>.Of(new double[] { 0.0, 0.0, 0.0 });
        c[m] = D.IsEven(face) ? 1.0 : -1.0;
        c[a] = System.Math.Tan((u * System.Math.PI) / 4L);
        c[b] = System.Math.Tan((v * System.Math.PI) / 4L);
        var o1_ = Vector3.Create(c[0], c[1], c[2]);
        o1_.Normalize();
        return o1_;
    }

    public static DartList<ResourceNode> _buildChunkJob((long Cells, long Key, TerrainSampler Sampler) job)
    {
        job.Sampler = new TerrainSampler(job.Sampler.Config);
        return SmallNodeFieldLib._buildChunk(job);
    }

    /// <summary>
    /// Si algo puesto en [base] quedaría sobre el hueco de una cueva: el
    /// centro y 8 puntos de su huella (`recursos.md` §2).
    /// </summary>
    public static bool _overOpening(SurfaceOpenings open, TerrainSampler s, Vector3 @base)
    {
        if (!open.AnyNear(@base.X, @base.Y, @base.Z, SmallNodeFieldLib._footprint))
        {
            return false;
        }
        var up = @base.Normalized();
        var x = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        x.Normalize();
        var z = up.Cross(x);
        for (long k = 0; k <= 8; k++)
        {
            double a = (k * System.Math.PI) / 4L;
            Vector3 d = (k == 8) ? up : (@base + (((x * System.Math.Cos(a)) + (z * System.Math.Sin(a))) * SmallNodeFieldLib._footprint));
            d.Normalize();
            double g = s.Config.Radius + s.Sample(d.X, d.Y, d.Z).Elevation * s.Config.MaxElevation;
            if (open.OpenAt(d.X, d.Y, d.Z, g))
            {
                return true;
            }
        }
        return false;
    }

    public static DartList<ResourceNode> _buildChunk((long Cells, long Key, TerrainSampler Sampler) job, SurfaceOpenings openings = null)
    {
        // Nada sobre las bocas de las cuevas, como la escenografía y el pasto
        // (el dueño vio matas colgando del borde, 2026-12-28).
        var open = openings ?? CaveSurfaceOpeningsLib.CaveOpeningsOf(job.Sampler.Config);
        var s = job.Sampler;
        long face = D.Shr(job.Key, 24);
        long ci = (D.Shr(job.Key, 12)) & 0xFFF;
        long cj = job.Key & 0xFFF;
        long n = job.Cells;
        double r = s.Config.Radius;
        double top = s.Config.MaxElevation;
        DartList<ResourceNode> @out = new DartList<ResourceNode>();
        for (long dj = 0; dj < SmallNodeField.Chunk; dj++)
        {
            for (long di = 0; di < SmallNodeField.Chunk; di++)
            {
                long i = ci * SmallNodeField.Chunk + di;
                long j = cj * SmallNodeField.Chunk + dj;
                if (i >= n || j >= n)
                {
                    continue;
                }
                long id0 = NodeIds.Pack(face, SmallNodeField.Level, i, j, 0L, 0L);
                var rng = new DartRandom(id0 ^ (s.Config.Seed * 0x2545F491));
                double ju = rng.NextDouble();
                double jv = rng.NextDouble();
                double roll = rng.NextDouble();
                double size = rng.NextDouble();
                double u = ((i + ju) / n) * 2L - 1L;
                double v = ((j + jv) / n) * 2L - 1L;
                var dir = SmallNodeFieldLib._fromFace(face, u, v);
                var t = s.Sample(dir.X, dir.Y, dir.Z);
                if (t.Elevation * top <= 0.1)
                {
                    continue;
                }
                bool shore = t.Elevation * top <= 0.8;
                var (grass, pebble, branch) = SmallNodeFieldLib._odds.Get(t.Biome) ?? (0.0, 0.0, 0.0);
                if (shore)
                {
                    _ = (grass, pebble, branch) = (0.0, 0.15, 0.0);
                }
                NodeKind kind = default;
                if (roll < grass)
                {
                    kind = NodeKind.TallGrass;
                }
                else if (roll < grass + pebble)
                {
                    kind = NodeKind.Pebble;
                }
                else if (roll < grass + pebble + branch)
                {
                    kind = NodeKind.Branch;
                }
                else
                {
                    // Plantas que brillan (`scenery_v2.md` §21.1): en lo que queda de
                    // la celda, con una tirada propia (las de antes no cambian).
                    double glow = rng.NextDouble();
                    double pick = rng.NextDouble();
                    double odds = shore ? GlowPlants.ShoreOdds : (GlowPlants.Odds.Get(t.Biome) ?? 0.0);
                    if (glow >= odds)
                    {
                        continue;
                    }
                    var g = GlowPlants.SpeciesFor(t.Biome, pick, shore: shore);
                    if (SmallNodeFieldLib._overOpening(open, s, dir * (r + t.Elevation * top)))
                    {
                        continue;
                    }
                    @out.Add(new ResourceNode(id: NodeIds.Pack(face, SmallNodeField.Level, i, j, 0L, NodeKind.GlowPlant.Index), kind: NodeKind.GlowPlant, @base: dir * (r + t.Elevation * top), up: dir, species: g.Index, height: 0.2, scale: 0.8 + size * 0.5));
                    continue;
                }
                var @base = dir * (r + t.Elevation * top);
                if (SmallNodeFieldLib._overOpening(open, s, @base))
                {
                    continue;
                }
                @out.Add(new ResourceNode(id: NodeIds.Pack(face, SmallNodeField.Level, i, j, 0L, kind.Index), kind: kind, @base: @base, up: dir, species: D.Floor((size * 1000L)), height: ((double)(kind switch
                {
                    var c2_ when c2_ == NodeKind.TallGrass => 0.34,
                    var c3_ when c3_ == NodeKind.Pebble => 0.04 + size * 0.03,
                    _ => 0.02,
                })), scale: 0.8 + size * 0.5));
            }
        }
        return @out;
    }
}
