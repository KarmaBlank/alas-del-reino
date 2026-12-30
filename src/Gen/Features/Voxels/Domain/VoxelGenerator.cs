// Traducido de features/voxels/domain/voxel_generator.dart.
#nullable disable
namespace Worldloom.Features.Voxels.Domain;


/// <summary>
/// Arma la parcela de prueba (`micro_voxels.md` §7.1): lomas de pasto,
/// un lago alto en una cuenca cerrada, una hondonada seca más abajo (para
/// abrirle paso al agua), rocas, árboles y briznas de cubitos.
///
/// Corre en un isolate: son decenas de millones de voxels.
/// </summary>
public partial class VoxelGenerator
{
    public readonly long Seed;
    public readonly long ChunksX;
    public readonly long ChunksY;
    public readonly long ChunksZ;
    /// <summary>Dónde quedó el lago (para poner la cámara mirándolo).</summary>
    public double LakeLevel;

    public VoxelGenerator(long seed = 7, long chunksX = 20, long chunksY = 7, long chunksZ = 20)
    {
        this.Seed = seed;
        this.ChunksX = chunksX;
        this.ChunksY = chunksY;
        this.ChunksZ = chunksZ;
    }

    public VoxelWorld Build()
    {
        var world = new VoxelWorld(chunksX: ChunksX, chunksY: ChunksY, chunksZ: ChunksZ);
        long sx = world.SizeX;
        long sz = world.SizeZ;
        // El paisaje se diseñó para una parcela de 16 u; [k] lo escala al
        // tamaño real (con voxels de 0,0125 u la parcela mide 8 u): mismas
        // formas, más finas.
        double k = (sx * VoxelWorldLib.VoxelSize) / 16L;
        const double widthU = 16.0;
        const double depthU = 16.0;
        var hills = new FastNoiseLite(seed: Seed);
        hills.NoiseType = NoiseType.OpenSimplex2;
        hills.FractalType = FractalType.Fbm;
        hills.Octaves = 3L;
        hills.Frequency = (double)1L / 7L;
        var bumps = new FastNoiseLite(seed: Seed + 1);
        bumps.NoiseType = NoiseType.OpenSimplex2;
        bumps.FractalType = FractalType.Fbm;
        bumps.Octaves = 2L;
        bumps.Frequency = 1L / 1.1;
        var rocky = new FastNoiseLite(seed: Seed + 2);
        rocky.NoiseType = NoiseType.OpenSimplex2;
        rocky.Frequency = 1L / 3.5;
        var soil = new FastNoiseLite(seed: Seed + 3);
        soil.NoiseType = NoiseType.OpenSimplex2;
        soil.Frequency = (double)1L / 2L;
        // Cuencas: el lago alto y la hondonada seca, del otro lado de una loma.
        (double, double) lakeC = (widthU * 0.32, depthU * 0.34);
        (double, double) dryC = (widthU * 0.72, depthU * 0.7);
        double basin(double x, double z, (double, double) c, double r, double deep)
        {
            double d = System.Math.Sqrt(D.Pow(x - c.Item1, 2L) + D.Pow(z - c.Item2, 2L));
            double t = D.Clamp((double)((r - d) / r), 0.0, 1.0);
            return (-deep) * t * t * (3L - 2L * t);
        }
        // Alto del suelo (en voxels) por columna.
        int[] top = new int[sx * sz];
        for (long x = 0; x < sx; x++)
        {
            for (long z = 0; z < sz; z++)
            {
                double ux = (x * VoxelWorldLib.VoxelSize) / k;
                double uz = (z * VoxelWorldLib.VoxelSize) / k;
                double h = 2.4 + hills.GetNoise2(ux, uz) * 0.8 + bumps.GetNoise2(ux, uz) * 0.08 + basin(ux, uz, lakeC, 3.4, 1.5) + basin(ux, uz, dryC, 3.0, 1.9);
                // Una loma entre las dos cuencas: hace de dique natural.
                double along = ((ux - lakeC.Item1) + (uz - lakeC.Item2)) / D.Sqrt2;
                double ridge = System.Math.Exp(-D.Pow((along - 3.9) / 0.9, 2L));
                h += ridge * 0.55;
                top[x * sz + z] = (int)(D.Clamp(D.Round(((h * k) / VoxelWorldLib.VoxelSize)), 4L, world.SizeY - 40));
            }
        }
        // Nivel del lago: el más alto que no se desborda de su cuenca.
        var lakeCells = _fillLake(top, sx, sz, (lakeC.Item1 * k, lakeC.Item2 * k), 4.6 * k);
        // Material de cada columna: superficie, capa de tierra, roca abajo.
        byte[] surface = new byte[sx * sz];
        byte[] soilDepth = new byte[sx * sz];
        long level = D.Round((LakeLevel / VoxelWorldLib.VoxelSize));
        for (long x = 0; x < sx; x++)
        {
            for (long z = 0; z < sz; z++)
            {
                long i = x * sz + z;
                double ux = (x * VoxelWorldLib.VoxelSize) / k;
                double uz = (z * VoxelWorldLib.VoxelSize) / k;
                long t = (long)top[i];
                // Pendiente: donde cambia mucho de alto, piedra a la vista.
                long slope = 0;
                if (x > 0 && x < sx - 1 && z > 0 && z < sz - 1)
                {
                    slope = System.Math.Max(System.Math.Abs(((long)top[i + sz] - (long)top[i - sz])), System.Math.Abs(((long)top[i + 1] - (long)top[i - 1])));
                }
                double rock = rocky.GetNoise2(ux, uz);
                long m = default;
                if (slope > 5 || rock > 0.62)
                {
                    m = VoxelMaterial.Stone;
                }
                else if (t < level + 5 && lakeCells.Contains(i) || (t < level + 7 && _near(lakeCells, x, z, sz, 10L)))
                {
                    m = VoxelMaterial.Sand;
                }
                else if (basin(ux, uz, dryC, 2.2, 1.0) < (-0.6))
                {
                    m = VoxelMaterial.Gravel;
                }
                else
                {
                    m = VoxelMaterial.Grass;
                }
                surface[i] = (byte)(m);
                soilDepth[i] = (byte)(D.Clamp(D.Round((14L + soil.GetNoise2(ux, uz) * 8L)), 4L, 30L));
            }
        }
        // Llenar los trozos directo (mucho más rápido que voxel por voxel).
        for (long cx = 0; cx < ChunksX; cx++)
        {
            for (long cz = 0; cz < ChunksZ; cz++)
            {
                for (long cy = 0; cy < ChunksY; cy++)
                {
                    byte[] data = new byte[VoxelWorldLib.ChunkSize * VoxelWorldLib.ChunkSize * VoxelWorldLib.ChunkSize];
                    long first = -1;
                    bool uniform = true;
                    for (long lx = 0; lx < VoxelWorldLib.ChunkSize; lx++)
                    {
                        long x = cx * VoxelWorldLib.ChunkSize + lx;
                        for (long lz = 0; lz < VoxelWorldLib.ChunkSize; lz++)
                        {
                            long z = cz * VoxelWorldLib.ChunkSize + lz;
                            long i = x * sz + z;
                            long t = (long)top[i];
                            long s = (long)surface[i];
                            long d = (long)soilDepth[i];
                            long under = (s == VoxelMaterial.Grass) ? VoxelMaterial.Dirt : s;
                            for (long ly = 0; ly < VoxelWorldLib.ChunkSize; ly++)
                            {
                                long y = cy * VoxelWorldLib.ChunkSize + ly;
                                long m = default;
                                if (y >= t)
                                {
                                    m = VoxelMaterial.Air;
                                }
                                else if (y == (t - 1))
                                {
                                    m = s;
                                }
                                else if (y >= t - d)
                                {
                                    m = (s == VoxelMaterial.Stone) ? VoxelMaterial.Stone : under;
                                }
                                else
                                {
                                    m = VoxelMaterial.Stone;
                                }
                                data[VoxelChunk.Index(lx, ly, lz)] = (byte)(m);
                                if (first < 0)
                                {
                                    first = m;
                                }
                                if (m != first)
                                {
                                    uniform = false;
                                }
                            }
                        }
                    }
                    world.Chunks[world.ChunkIndex(cx, cy, cz)] = uniform ? new VoxelChunk(default(VoxelChunk.CtorUniform), first) : new VoxelChunk(default(VoxelChunk.CtorData), data);
                }
            }
        }
        // Agua del lago, celdas llenas hasta su nivel.
        foreach (long i in lakeCells)
        {
            long x = D.DivInt(i, sz);
            long z = D.Mod(i, sz);
            for (long y = (long)top[i]; y < level; y++)
            {
                world.SetWater(x, y, z, 255L);
            }
        }
        var rng = new DartRandom(Seed);
        _boulders(world, top, surface, rng, lakeCells);
        _trees(world, top, surface, rng, lakeCells);
        _grassTufts(world, top, surface, rng);
        world.Dirty.Clear();
        return world;
    }

    /// <summary>
    /// Inunda la cuenca del lago desde su centro con el nivel más alto que no
    /// se escape hacia afuera. Devuelve las columnas con agua.
    /// </summary>
    public DartSet<long> _fillLake(int[] top, long sx, long sz, (double, double) center, double maxRadius)
    {
        long cx = D.Round((center.Item1 / VoxelWorldLib.VoxelSize));
        long cz = D.Round((center.Item2 / VoxelWorldLib.VoxelSize));
        long maxR = D.Round((maxRadius / VoxelWorldLib.VoxelSize));
        long level = (long)top[cx * sz + cz] + 120;
        while (level > (long)top[cx * sz + cz])
        {
            var seen = new DartSet<long>();
            var queue = new DartQueue<long>();
            queue.Add(cx * sz + cz);
            bool escaped = false;
            while (queue.IsNotEmpty && (!escaped))
            {
                long i = queue.RemoveFirst();
                if (!seen.Add(i))
                {
                    continue;
                }
                long x = D.DivInt(i, sz);
                long z = D.Mod(i, sz);
                if (System.Math.Abs((x - cx)) > maxR || System.Math.Abs((z - cz)) > maxR || x <= 0 || z <= 0 || x >= sx - 1 || z >= sz - 1)
                {
                    escaped = true;
                    break;
                }
                foreach (long j in DartList<long>.Of(new long[] { i + sz, i - sz, i + 1, i - 1 }))
                {
                    if ((!seen.Contains(j)) && (long)top[j] < level)
                    {
                        queue.Add(j);
                    }
                }
            }
            if (!escaped)
            {
                LakeLevel = level * VoxelWorldLib.VoxelSize;
                return seen;
            }
            level -= 2L;
        }
        LakeLevel = 0.0;
        return new DartSet<long>();
    }

    public static bool _near(DartSet<long> cells, long x, long z, long sz, long r)
    {
        for (long dx = -r; dx <= r; dx += r)
        {
            for (long dz = -r; dz <= r; dz += r)
            {
                if (cells.Contains((x + dx) * sz + z + dz))
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>Rocas: bultos de piedra apoyados en el suelo, algo hundidos.</summary>
    public void _boulders(VoxelWorld w, int[] top, byte[] surface, DartRandom rng, DartSet<long> lake)
    {
        long sz = w.SizeZ;
        var lumps = new FastNoiseLite(seed: Seed + 9);
        lumps.NoiseType = NoiseType.OpenSimplex2;
        lumps.Frequency = 1L / 6.0;
        // en voxels: bordes mordidos
        for (long n = 0; n < 9; n++)
        {
            long x = 40 + rng.NextInt(w.SizeX - 80);
            long z = 40 + rng.NextInt(sz - 80);
            if (lake.Contains(x * sz + z))
            {
                continue;
            }
            long rx = 10 + rng.NextInt(18L);
            long ry = 7 + rng.NextInt(12L);
            long rz = 10 + rng.NextInt(18L);
            long @base = (long)top[x * sz + z] - (D.DivInt(ry, 3));
            for (long dx = (-rx) - 3; dx <= rx + 3; dx++)
            {
                for (long dy = (-ry) - 3; dy <= ry + 3; dy++)
                {
                    for (long dz = (-rz) - 3; dz <= rz + 3; dz++)
                    {
                        double e = D.Pow((double)dx / rx, 2L) + D.Pow((double)dy / ry, 2L) + D.Pow((double)dz / rz, 2L);
                        double edge = lumps.GetNoise3((double)(x + dx), (double)(@base + dy), (double)(z + dz)) * 0.25;
                        // La cara de arriba casi plana (losa, como la referencia).
                        if (e < 1L + edge && dy < ry * 0.7)
                        {
                            w.SetMaterial(x + dx, @base + dy, z + dz, VoxelMaterial.Stone);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Árboles de cubitos: tronco de madera, unas ramas y copas de hojas con
    /// huecos (se ve a través, como follaje, no una bola).
    /// </summary>
    public void _trees(VoxelWorld w, int[] top, byte[] surface, DartRandom rng, DartSet<long> lake)
    {
        long sz = w.SizeZ;
        var holes = new FastNoiseLite(seed: Seed + 11);
        holes.NoiseType = NoiseType.OpenSimplex2;
        holes.Frequency = 1L / 4.0;
        long placed = 0;
        for (long tries = 0; tries < 200 && placed < 7; tries++)
        {
            long x = 50 + rng.NextInt(w.SizeX - 100);
            long z = 50 + rng.NextInt(sz - 100);
            if ((long)surface[x * sz + z] != VoxelMaterial.Grass)
            {
                continue;
            }
            if (_near(lake, x, z, sz, 40L))
            {
                continue;
            }
            placed++;
            long ground = (long)top[x * sz + z];
            long height = 60 + rng.NextInt(30L);
            // 1,5–2,25 u
            double radius = 2.2 + rng.NextDouble();
            // Tronco que se afina, con raíces anchas abajo.
            for (long y = -6; y < height; y++)
            {
                double r = radius * (1L - ((0.35 * y) / height)) + ((y < 4) ? (double)(1.5) : (double)(0L));
                long ri = D.Ceil(r);
                for (long dx = -ri; dx <= ri; dx++)
                {
                    for (long dz = -ri; dz <= ri; dz++)
                    {
                        if (dx * dx + dz * dz <= r * r)
                        {
                            w.SetMaterial(x + dx, ground + y, z + dz, VoxelMaterial.Wood);
                        }
                    }
                }
            }
            // Copas: varias bolas de hojas alrededor de la punta, con ramas.
            long crowns = 4 + rng.NextInt(3L);
            for (long k = 0; k < crowns; k++)
            {
                double a = rng.NextDouble() * 2L * System.Math.PI;
                double @out = (k == 0) ? 0.0 : 8L + rng.NextDouble() * 10L;
                long cx = x + D.Round((System.Math.Cos(a) * @out));
                long cz = z + D.Round((System.Math.Sin(a) * @out));
                long cy = ground + height - 6 + rng.NextInt(14L) - ((k == 0) ? -6L : 0L);
                long cr = 11 + rng.NextInt(8L);
                // Rama del tronco a la copa.
                long from = ground + D.Round((height * 0.65));
                const long steps = 24;
                for (long s = 0; s <= steps; s++)
                {
                    double t = (double)s / steps;
                    long bx = D.Round((x + (cx - x) * t));
                    long by = D.Round((from + (cy - from) * t));
                    long bz = D.Round((z + (cz - z) * t));
                    for (long d = 0; d < 2; d++)
                    {
                        w.SetMaterial(bx + d, by, bz, VoxelMaterial.Wood);
                        w.SetMaterial(bx, by + d, bz, VoxelMaterial.Wood);
                    }
                }
                for (long dx = -cr; dx <= cr; dx++)
                {
                    for (long dy = -cr; dy <= cr; dy++)
                    {
                        for (long dz = -cr; dz <= cr; dz++)
                        {
                            double d2 = (dx * dx + dy * dy * 1.6 + dz * dz) / (cr * cr);
                            if (d2 > 1L)
                            {
                                continue;
                            }
                            // Huecos hacia el borde: follaje ralo afuera, lleno adentro.
                            double n = holes.GetNoise3((double)(cx + dx), (double)(cy + dy), (double)(cz + dz));
                            if (n < (-0.55) + 0.9 * d2 * d2)
                            {
                                continue;
                            }
                            if (w.Material(cx + dx, cy + dy, cz + dz) == VoxelMaterial.Air)
                            {
                                w.SetMaterial(cx + dx, cy + dy, cz + dz, VoxelMaterial.Leaves);
                            }
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Briznas: cubitos de pasto de 1 a 3 voxels de alto sobre el pasto, y
    /// alguna flor.
    /// </summary>
    public void _grassTufts(VoxelWorld w, int[] top, byte[] surface, DartRandom rng)
    {
        long sz = w.SizeZ;
        for (long x = 0; x < w.SizeX; x++)
        {
            for (long z = 0; z < sz; z++)
            {
                long i = x * sz + z;
                if ((long)surface[i] != VoxelMaterial.Grass)
                {
                    continue;
                }
                double r = rng.NextDouble();
                if (r > 0.22)
                {
                    continue;
                }
                long t = (long)top[i];
                if (w.Material(x, t, z) != VoxelMaterial.Air)
                {
                    continue;
                }
                if (r < 0.004)
                {
                    w.SetMaterial(x, t, z, VoxelMaterial.TallGrass);
                    w.SetMaterial(x, t + 1, z, VoxelMaterial.TallGrass);
                    w.SetMaterial(x, t + 2, z, VoxelMaterial.Flower);
                    continue;
                }
                // Casi todas de 1 cubito; pocas de 2 y 3 (si no, se ve un erizo).
                long h = (r < 0.03) ? 3L : ((r < 0.08) ? 2L : 1L);
                for (long y = 0; y < h; y++)
                {
                    w.SetMaterial(x, t + y, z, VoxelMaterial.TallGrass);
                }
            }
        }
    }
}
