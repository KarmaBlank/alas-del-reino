// Traducido de features/voxels/domain/voxel_sim.dart.
#nullable disable
namespace Worldloom.Features.Voxels.Domain;


/// <summary>
/// Física de los voxels (`micro_voxels.md` §4 y §5), por celdas:
///
/// - **Arena y grava**: caen; si no pueden, resbalan en diagonal (se
///   apilan en talud).
/// - **Tierra y pasto**: caen derecho si les quitas el piso.
/// - **Briznas y flores**: se quitan si su piso desaparece.
/// - **Agua**: cada celda guarda cuánta tiene (0–255). Baja todo lo que
///   cabe abajo y luego se reparte con las vecinas más bajas de los lados:
///   así llena pozos, corre por zanjas y se nivela sola.
///
/// Solo se revisan las celdas "despiertas" (donde algo cambió), nunca la
/// parcela entera. Fuera de la caja cuenta como pared.
/// </summary>
public partial class VoxelSim
{
    public readonly VoxelWorld World;
    public readonly DartRandom _rng;
    public DartSet<long> _active = new DartSet<long>();
    /// <summary>Lo que hizo el último paso (para el HUD).</summary>
    public long LastProcessed = 0;

    public VoxelSim(VoxelWorld world, long seed = 1)
    {
        this.World = world;
        this._rng = new DartRandom(seed);
    }

    /// <summary>Celdas por revisar en el próximo paso.</summary>
    public long Pending
    {
        get => _active.Length;
    }

    public long _key(long x, long y, long z)
    {
        return (x * World.SizeY + y) * World.SizeZ + z;
    }

    public void Wake(long x, long y, long z)
    {
        for (long dx = -1; dx <= 1; dx++)
        {
            for (long dy = -1; dy <= 1; dy++)
            {
                for (long dz = -1; dz <= 1; dz++)
                {
                    long nx = x + dx;
                    long ny = y + dy;
                    long nz = z + dz;
                    if (World.Inside(nx, ny, nz))
                    {
                        _active.Add(_key(nx, ny, nz));
                    }
                }
            }
        }
    }

    public bool _empty(long m)
    {
        return (m == VoxelMaterial.Air) || (m == VoxelMaterial.TallGrass) || (m == VoxelMaterial.Flower);
    }

    public bool _blocks(long m)
    {
        return m < 0 || VoxelMaterial.Solid(m);
    }

    /// <summary>
    /// Un paso de física. Revisa como mucho [budget] celdas y deja de
    /// revisar al pasar [maxMs] milisegundos: lo que sobra queda para el
    /// siguiente paso. Así una inundación grande se ve más lenta, pero el
    /// juego no se traba.
    /// </summary>
    public void Step(long budget = 30000, double maxMs = double.PositiveInfinity)
    {
        if (_active.IsEmpty)
        {
            LastProcessed = 0L;
            return;
        }
        long sy = World.SizeY;
        long sz = World.SizeZ;
        var cells = _active.ToList();
        _active = new DartSet<long>();
        // Lo de abajo primero (el agua y la arena caen).
        cells.Sort((long a, long b) => D.Compare((D.Mod((D.DivInt(a, sz)), sy)), D.Mod((D.DivInt(b, sz)), sy)));
        var watch = new DartStopwatch();
        watch.Start();
        double limitUs = maxMs * 1000L;
        long done = 0;
        for (; done < cells.Length && done < budget; done++)
        {
            if (((done & 255) == 0) && watch.ElapsedMicroseconds > limitUs)
            {
                break;
            }
            long k = cells[done];
            long z = D.Mod(k, sz);
            long y = D.Mod((D.DivInt(k, sz)), sy);
            long x = D.DivInt(k, (sz * sy));
            _update(x, y, z);
        }
        for (long i = done; i < cells.Length; i++)
        {
            _active.Add(cells[i]);
        }
        LastProcessed = done;
    }

    public void _update(long x, long y, long z)
    {
        long m = World.Material(x, y, z);
        if (VoxelMaterial.Loose(m) || VoxelMaterial.Falls(m))
        {
            if (_fall(x, y, z, m))
            {
                return;
            }
        }
        else if ((m == VoxelMaterial.TallGrass) || (m == VoxelMaterial.Flower))
        {
            long below = World.Material(x, y - 1, z);
            if ((!_blocks(below)) && (below != VoxelMaterial.TallGrass))
            {
                World.SetMaterial(x, y, z, VoxelMaterial.Air);
                Wake(x, y, z);
                return;
            }
        }
        if (World.Water(x, y, z) > 0)
        {
            _flow(x, y, z, m);
        }
    }

    /// <summary>
    /// Mueve el grano [m] de (x, y, z) hacia abajo (o en diagonal si es
    /// suelto). El agua que estaba ahí sube a su lugar.
    /// </summary>
    public bool _fall(long x, long y, long z, long m)
    {
        long? tx = default;
        long? ty = default;
        long? tz = default;
        if (_empty(World.Material(x, y - 1, z)))
        {
            tx = x;
            ty = y - 1;
            tz = z;
        }
        else if (VoxelMaterial.Loose(m))
        {
            var dirs = DartList<(long, long)>.Of(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) });
            dirs.Shuffle(_rng);
            foreach (var it1_ in dirs)
            {
                long dx = it1_.Item1;
                long dz = it1_.Item2;
                if (_empty(World.Material(x + dx, y, z + dz)) && _empty(World.Material(x + dx, y - 1, z + dz)))
                {
                    tx = x + dx;
                    ty = y - 1;
                    tz = z + dz;
                    break;
                }
            }
        }
        if (tx is null)
        {
            return false;
        }
        long displaced = World.Water(tx.Value, ty.Value, tz.Value);
        World.SetMaterial(tx.Value, ty.Value, tz.Value, m);
        World.SetWater(tx.Value, ty.Value, tz.Value, 0L);
        World.SetMaterial(x, y, z, VoxelMaterial.Air);
        long here = World.Water(x, y, z);
        World.SetWater(x, y, z, System.Math.Min(255L, here + displaced));
        Wake(x, y, z);
        Wake(tx.Value, ty.Value, tz.Value);
        return true;
    }

    public void _flow(long x, long y, long z, long m)
    {
        long a = World.Water(x, y, z);
        if (_blocks(m))
        {
            // Agua dentro de algo sólido (le cayó arena encima): sube.
            World.SetWater(x, y, z, 0L);
            if (!_blocks(World.Material(x, y + 1, z)))
            {
                long up = World.Water(x, y + 1, z);
                World.SetWater(x, y + 1, z, System.Math.Min(255L, up + a));
            }
            Wake(x, y, z);
            return;
        }
        long start = a;
        // Abajo, todo lo que quepa.
        if (!_blocks(World.Material(x, y - 1, z)))
        {
            long wb = World.Water(x, y - 1, z);
            long f = System.Math.Min(a, 255 - wb);
            if (f > 0)
            {
                World.SetWater(x, y - 1, z, wb + f);
                a -= f;
                Wake(x, y - 1, z);
            }
        }
        // A los lados: se reparte con las vecinas más bajas (en partes
        // iguales). Un charco de menos de 6 ya no se estira más.
        if (a >= 6)
        {
            DartList<(long, long, long)> open = new DartList<(long, long, long)>();
            long total = a;
            foreach (var it2_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) }))
            {
                long dx = it2_.Item1;
                long dz = it2_.Item2;
                long nx = x + dx;
                long nz = z + dz;
                if (_blocks(World.Material(nx, y, nz)))
                {
                    continue;
                }
                long wn = World.Water(nx, y, nz);
                if (wn < a - 1)
                {
                    open.Add((nx, nz, wn));
                    total += wn;
                }
            }
            if (open.IsNotEmpty)
            {
                long share = D.DivInt(total, (open.Length + 1));
                long given = 0;
                foreach (var it3_ in open)
                {
                    long nx = it3_.Item1;
                    long nz = it3_.Item2;
                    long wn = it3_.Item3;
                    if (share > wn)
                    {
                        World.SetWater(nx, y, nz, share);
                        given += share - wn;
                        Wake(nx, y, nz);
                    }
                }
                a -= given;
            }
        }
        else if (a <= 3 && _blocks(World.Material(x, y - 1, z)))
        {
            // Película finísima sobre el suelo: se seca (si no, se estira sin
            // fin en capas de nada).
            a = 0L;
        }
        if (a != start)
        {
            World.SetWater(x, y, z, a);
            Wake(x, y, z);
        }
    }

    /// <summary>Quita todo lo sólido en una esfera de radio [r] voxels.</summary>
    public void Dig(long cx, long cy, long cz, long r)
    {
        _sphere(cx, cy, cz, r, (long x, long y, long z) =>
        {
            if (World.Material(x, y, z) > VoxelMaterial.Air)
            {
                World.SetMaterial(x, y, z, VoxelMaterial.Air);
            }
        });
    }

    /// <summary>Pone [material] donde hay aire (el agua que hubiera se va).</summary>
    public void Place(long cx, long cy, long cz, long r, long material)
    {
        _sphere(cx, cy, cz, r, (long x, long y, long z) =>
        {
            if (_empty(World.Material(x, y, z)))
            {
                World.SetMaterial(x, y, z, material);
                World.SetWater(x, y, z, 0L);
            }
        });
    }

    /// <summary>Echa agua (celdas llenas) donde hay aire.</summary>
    public void Pour(long cx, long cy, long cz, long r)
    {
        _sphere(cx, cy, cz, r, (long x, long y, long z) =>
        {
            if (!_blocks(World.Material(x, y, z)))
            {
                World.SetWater(x, y, z, 255L);
            }
        });
    }

    public void _sphere(long cx, long cy, long cz, long r, System.Action<long, long, long> f)
    {
        for (long x = cx - r; x <= cx + r; x++)
        {
            for (long y = cy - r; y <= cy + r; y++)
            {
                for (long z = cz - r; z <= cz + r; z++)
                {
                    long d = (x - cx) * (x - cx) + (y - cy) * (y - cy) + (z - cz) * (z - cz);
                    if (d > r * r || (!World.Inside(x, y, z)))
                    {
                        continue;
                    }
                    f(x, y, z);
                }
            }
        }
        for (long x = cx - r - 1; x <= cx + r + 1; x++)
        {
            for (long y = cy - r - 1; y <= cy + r + 1; y++)
            {
                for (long z = cz - r - 1; z <= cz + r + 1; z++)
                {
                    if (World.Inside(x, y, z))
                    {
                        _active.Add(_key(x, y, z));
                    }
                }
            }
        }
    }
}
