// Traducido de features/voxels/domain/voxel_world.dart.
#nullable disable
namespace Worldloom.Features.Voxels.Domain;


/// <summary>
/// Un trozo de 32³ voxels. Si todo es del mismo material (aire o roca
/// maciza, lo más común) no guarda arreglo: solo [fill].
/// </summary>
public partial class VoxelChunk
{
    /// <summary>Material de todo el trozo, o −1 si cada voxel tiene el suyo.</summary>
    public long Fill;
    public byte[] Materials;
    /// <summary>Cuánta agua hay en cada celda (0 a 255), o null si no hay nada.</summary>
    public byte[] Water;

    public struct CtorUniform { }
    public VoxelChunk(CtorUniform _, long fill)
    {
        this.Fill = fill;
    }

    public struct CtorData { }
    public VoxelChunk(CtorData _, byte[] materials)
    {
        this.Materials = materials;
        this.Fill = -1L;
    }

    public bool IsUniform
    {
        get => Materials is null;
    }

    public static long Index(long x, long y, long z)
    {
        return (x * VoxelWorldLib.ChunkSize + y) * VoxelWorldLib.ChunkSize + z;
    }

    public long Material(long x, long y, long z)
    {
        return (Materials is null) ? Fill : (long)Materials[Index(x, y, z)];
    }

    public void SetMaterial(long x, long y, long z, long m)
    {
        if (Materials is null)
        {
            if (m == Fill)
            {
                return;
            }
            var o1_ = new byte[VoxelWorldLib._chunkVolume];
            o1_.FillRange(0L, VoxelWorldLib._chunkVolume, Fill);
            Materials = o1_;
            Fill = -1L;
        }
        Materials[Index(x, y, z)] = (byte)(m);
    }

    public long WaterAt(long x, long y, long z)
    {
        return (Water is null) ? 0L : (long)Water[Index(x, y, z)];
    }

    public void SetWater(long x, long y, long z, long amount)
    {
        if (Water is null)
        {
            if (amount == 0)
            {
                return;
            }
            Water = new byte[VoxelWorldLib._chunkVolume];
        }
        Water[Index(x, y, z)] = (byte)(amount);
    }
}

/// <summary>
/// Una caja de voxels partida en trozos de 32³ (la parcela de prueba,
/// `micro_voxels.md` §7.1). Coordenadas en voxels: x, z de 0 a [sizeX] y
/// [sizeZ]; y hacia arriba de 0 a [sizeY].
///
/// Fuera de la caja no hay nada: [material] da −1 y cada quien decide
/// (la física lo trata como pared; el dibujo, como aire).
/// </summary>
public partial class VoxelWorld
{
    public readonly long ChunksX;
    public readonly long ChunksY;
    public readonly long ChunksZ;
    public readonly DartList<VoxelChunk> Chunks;
    /// <summary>Trozos que cambiaron y hay que volver a dibujar.</summary>
    public readonly DartSet<long> Dirty = new DartSet<long>();

    public VoxelWorld(long chunksX, long chunksY, long chunksZ)
    {
        this.ChunksX = chunksX;
        this.ChunksY = chunksY;
        this.ChunksZ = chunksZ;
        this.Chunks = DartList<VoxelChunk>.Generate(chunksX * chunksY * chunksZ, (long _1) => new VoxelChunk(default(VoxelChunk.CtorUniform), VoxelMaterial.Air));
    }

    public long SizeX
    {
        get => ChunksX * VoxelWorldLib.ChunkSize;
    }

    public long SizeY
    {
        get => ChunksY * VoxelWorldLib.ChunkSize;
    }

    public long SizeZ
    {
        get => ChunksZ * VoxelWorldLib.ChunkSize;
    }

    public long ChunkIndex(long cx, long cy, long cz)
    {
        return (cx * ChunksY + cy) * ChunksZ + cz;
    }

    public bool Inside(long x, long y, long z)
    {
        return x >= 0 && y >= 0 && z >= 0 && x < SizeX && y < SizeY && z < SizeZ;
    }

    public VoxelChunk _chunkOf(long x, long y, long z)
    {
        return Chunks[ChunkIndex(D.DivInt(x, VoxelWorldLib.ChunkSize), D.DivInt(y, VoxelWorldLib.ChunkSize), D.DivInt(z, VoxelWorldLib.ChunkSize))];
    }

    public long Material(long x, long y, long z)
    {
        if (!Inside(x, y, z))
        {
            return -1;
        }
        return _chunkOf(x, y, z).Material(D.Mod(x, VoxelWorldLib.ChunkSize), D.Mod(y, VoxelWorldLib.ChunkSize), D.Mod(z, VoxelWorldLib.ChunkSize));
    }

    public long Water(long x, long y, long z)
    {
        if (!Inside(x, y, z))
        {
            return 0;
        }
        return _chunkOf(x, y, z).WaterAt(D.Mod(x, VoxelWorldLib.ChunkSize), D.Mod(y, VoxelWorldLib.ChunkSize), D.Mod(z, VoxelWorldLib.ChunkSize));
    }

    public void SetMaterial(long x, long y, long z, long m)
    {
        if (!Inside(x, y, z))
        {
            return;
        }
        _chunkOf(x, y, z).SetMaterial(D.Mod(x, VoxelWorldLib.ChunkSize), D.Mod(y, VoxelWorldLib.ChunkSize), D.Mod(z, VoxelWorldLib.ChunkSize), m);
        _touch(x, y, z);
    }

    public void SetWater(long x, long y, long z, long amount)
    {
        if (!Inside(x, y, z))
        {
            return;
        }
        _chunkOf(x, y, z).SetWater(D.Mod(x, VoxelWorldLib.ChunkSize), D.Mod(y, VoxelWorldLib.ChunkSize), D.Mod(z, VoxelWorldLib.ChunkSize), amount);
        _touch(x, y, z);
    }

    /// <summary>
    /// Marca el trozo (y el vecino, si el voxel está en el borde: su cara
    /// compartida puede aparecer o desaparecer) para volver a dibujarlo.
    /// </summary>
    public void _touch(long x, long y, long z)
    {
        long cx = D.DivInt(x, VoxelWorldLib.ChunkSize);
        long cy = D.DivInt(y, VoxelWorldLib.ChunkSize);
        long cz = D.DivInt(z, VoxelWorldLib.ChunkSize);
        Dirty.Add(ChunkIndex(cx, cy, cz));
        long lx = D.Mod(x, VoxelWorldLib.ChunkSize);
        long ly = D.Mod(y, VoxelWorldLib.ChunkSize);
        long lz = D.Mod(z, VoxelWorldLib.ChunkSize);
        void near(long dx, long dy, long dz)
        {
            long nx = cx + dx;
            long ny = cy + dy;
            long nz = cz + dz;
            if (nx < 0 || ny < 0 || nz < 0)
            {
                return;
            }
            if (nx >= ChunksX || ny >= ChunksY || nz >= ChunksZ)
            {
                return;
            }
            Dirty.Add(ChunkIndex(nx, ny, nz));
        }
        if (lx == 0)
        {
            near(-1L, 0L, 0L);
        }
        if (lx == (VoxelWorldLib.ChunkSize - 1))
        {
            near(1L, 0L, 0L);
        }
        if (ly == 0)
        {
            near(0L, -1L, 0L);
        }
        if (ly == (VoxelWorldLib.ChunkSize - 1))
        {
            near(0L, 1L, 0L);
        }
        if (lz == 0)
        {
            near(0L, 0L, -1L);
        }
        if (lz == (VoxelWorldLib.ChunkSize - 1))
        {
            near(0L, 0L, 1L);
        }
    }

    /// <summary>
    /// Copia el trozo con un voxel de borde de sus vecinos (34³), para
    /// mallarlo en otro hilo sin acceso al mundo. Fuera de la caja: aire.
    /// </summary>
    public (byte[] Materials, byte[] Water) Padded(long cx, long cy, long cz)
    {
        const long p = 34;
        byte[] mats = new byte[p * p * p];
        byte[] wat = new byte[p * p * p];
        long x0 = cx * VoxelWorldLib.ChunkSize - 1;
        long y0 = cy * VoxelWorldLib.ChunkSize - 1;
        long z0 = cz * VoxelWorldLib.ChunkSize - 1;
        // Adentro: copia directa del trozo (rápido, es casi todo).
        var c = Chunks[ChunkIndex(cx, cy, cz)];
        byte[] cm = c.Materials;
        byte[] cw = c.Water;
        for (long x = 0; x < VoxelWorldLib.ChunkSize; x++)
        {
            for (long y = 0; y < VoxelWorldLib.ChunkSize; y++)
            {
                long row = ((x + 1) * p + (y + 1)) * p + 1;
                long src = VoxelChunk.Index(x, y, 0L);
                if (cm is not null)
                {
                    mats.SetRange(row, row + VoxelWorldLib.ChunkSize, cm, src);
                }
                else if (c.Fill > 0)
                {
                    mats.FillRange(row, row + VoxelWorldLib.ChunkSize, c.Fill);
                }
                if (cw is not null)
                {
                    wat.SetRange(row, row + VoxelWorldLib.ChunkSize, cw, src);
                }
            }
        }
        // El borde de un voxel: de los trozos vecinos.
        long i = 0;
        for (long x = 0; x < p; x++)
        {
            bool bx = (x == 0) || (x == (p - 1));
            for (long y = 0; y < p; y++)
            {
                bool by = bx || (y == 0) || (y == (p - 1));
                for (long z = 0; z < p; z++, i++)
                {
                    if ((!by) && (z != 0) && (z != (p - 1)))
                    {
                        continue;
                    }
                    long m = Material(x0 + x, y0 + y, z0 + z);
                    if (m > 0)
                    {
                        mats[i] = (byte)(m);
                    }
                    long w = Water(x0 + x, y0 + y, z0 + z);
                    if (w > 0)
                    {
                        wat[i] = (byte)(w);
                    }
                }
            }
        }
        return (Materials: mats, Water: wat);
    }

    /// <summary>Si el trozo no tiene nada que dibujar (aire sin agua).</summary>
    public bool EmptyChunk(long index)
    {
        var c = Chunks[index];
        return c.IsUniform && (c.Fill == VoxelMaterial.Air) && (c.Water is null);
    }

    /// <summary>Si el trozo es roca maciza rodeada de roca maciza (no se ve).</summary>
    public bool BuriedChunk(long cx, long cy, long cz)
    {
        bool full(long x, long y, long z)
        {
            if (x < 0 || y < 0 || z < 0 || x >= ChunksX || y >= ChunksY || z >= ChunksZ)
            {
                return y < 0;
                // abajo de la caja no se ve; a los lados, sí
            }
            var c = Chunks[ChunkIndex(x, y, z)];
            return c.IsUniform && VoxelMaterial.Solid(c.Fill);
        }
        return full(cx, cy, cz) && full(cx - 1, cy, cz) && full(cx + 1, cy, cz) && full(cx, cy - 1, cz) && full(cx, cy + 1, cz) && full(cx, cy, cz - 1) && full(cx, cy, cz + 1);
    }
}
public static partial class VoxelWorldLib
{
    /// <summary>
    /// Tamaño de un voxel en unidades del mundo (`micro_voxels.md` §8: el
    /// viajero, de 0,2 u, mide 16 voxels). La superficie además dibuja
    /// granos 10 veces más chicos (solo en el shader).
    /// </summary>
    public const double VoxelSize = 0.0125;
    /// <summary>Voxels por arista de un trozo.</summary>
    public const long ChunkSize = 32;
    public const long _chunkVolume = 32768;
}
