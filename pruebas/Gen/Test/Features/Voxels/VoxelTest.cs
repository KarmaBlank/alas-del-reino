// Traducido de test/features/voxels/voxel_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Voxels;

public static partial class VoxelTestLib
{

    /// <summary>Caja de 2×2×2 trozos con piso de piedra hasta y = 10.</summary>
    public static VoxelWorld FloorWorld()
    {
        var w = new VoxelWorld(chunksX: 2L, chunksY: 2L, chunksZ: 2L);
        for (long x = 0; x < w.SizeX; x++)
        {
            for (long z = 0; z < w.SizeZ; z++)
            {
                for (long y = 0; y < 10; y++)
                {
                    w.SetMaterial(x, y, z, VoxelMaterial.Stone);
                }
            }
        }
        w.Dirty.Clear();
        return w;
    }

    public static void Run(VoxelSim sim, long steps)
    {
        for (long i = 0; i < steps; i++)
        {
            sim.Step(budget: D.Shl(1L, 30));
        }
    }

    public static void MainOf()
    {
        Comprobar.Test("la arena cae y se apila en talud", () =>
        {
            var w = VoxelTestLib.FloorWorld();
            var sim = new VoxelSim(w);
            // Una columna de 12 granos en el aire.
            for (long y = 30; y < 42; y++)
            {
                w.SetMaterial(20L, y, 20L, VoxelMaterial.Sand);
                sim.Wake(20L, y, 20L);
            }
            VoxelTestLib.Run(sim, 200L);
            long grains = 0;
            long maxY = 0;
            for (long x = 0; x < w.SizeX; x++)
            {
                for (long y = 0; y < w.SizeY; y++)
                {
                    for (long z = 0; z < w.SizeZ; z++)
                    {
                        if (w.Material(x, y, z) == VoxelMaterial.Sand)
                        {
                            grains++;
                            if (y > maxY)
                            {
                                maxY = y;
                            }
                        }
                    }
                }
            }
            Comprobar.Expect(grains, 12L, reason: "no se pierde ni se crea arena");
            Comprobar.Expect(maxY, Comprobar.LessThan(14L), reason: "se desparrama, no queda una torre");
            Comprobar.Expect(w.Material(20L, 10L, 20L), VoxelMaterial.Sand);
        });
        Comprobar.Test("el agua sale por una zanja y se nivela sin perderse", () =>
        {
            var w = VoxelTestLib.FloorWorld();
            var sim = new VoxelSim(w);
            // Un muro en x = 20 con un estanque a la izquierda.
            for (long z = 0; z < w.SizeZ; z++)
            {
                for (long y = 10; y < 20; y++)
                {
                    w.SetMaterial(20L, y, z, VoxelMaterial.Stone);
                }
            }
            long total = 0;
            for (long x = 0; x < 20; x++)
            {
                for (long z = 0; z < w.SizeZ; z++)
                {
                    for (long y = 10; y < 15; y++)
                    {
                        w.SetWater(x, y, z, 255L);
                        total += 255L;
                    }
                }
            }
            VoxelTestLib.Run(sim, 20L);
            Comprobar.Expect(w.Water(25L, 10L, 30L), 0L, reason: "el muro aguanta");
            // Se excava una zanja en el muro.
            sim.Dig(20L, 12L, 30L, 3L);
            VoxelTestLib.Run(sim, 600L);
            Comprobar.Expect(w.Water(40L, 10L, 30L), Comprobar.GreaterThan(0L), reason: "pasó al otro lado");
            long after = 0;
            for (long x = 0; x < w.SizeX; x++)
            {
                for (long y = 0; y < w.SizeY; y++)
                {
                    for (long z = 0; z < w.SizeZ; z++)
                    {
                        after += w.Water(x, y, z);
                    }
                }
            }
            // Solo se secan películas finísimas (≤ 3 por celda).
            Comprobar.Expect(after, Comprobar.GreaterThan(total * 0.9));
            Comprobar.Expect(after, Comprobar.LessThanOrEqualTo(total));
        });
        Comprobar.Test("la tierra cae derecho al quitarle el piso", () =>
        {
            var w = VoxelTestLib.FloorWorld();
            var sim = new VoxelSim(w);
            w.SetMaterial(5L, 15L, 5L, VoxelMaterial.Dirt);
            sim.Wake(5L, 15L, 5L);
            VoxelTestLib.Run(sim, 20L);
            Comprobar.Expect(w.Material(5L, 10L, 5L), VoxelMaterial.Dirt);
            Comprobar.Expect(w.Material(5L, 15L, 5L), VoxelMaterial.Air);
        });
        Comprobar.Test("el mallado une caras y mira hacia afuera", () =>
        {
            var w = VoxelTestLib.FloorWorld();
            (byte[] Materials, byte[] Water) p = w.Padded(0L, 0L, 0L);
            var m = VoxelMesherLib.MeshChunk(p.Materials, p.Water, (0L, 0L, 0L)).Solid;
            // Piso plano de piedra: la cara de arriba es un solo rectángulo; los
            // lados hacia el trozo vecino no se ven (hay piedra) salvo en el borde
            // de la caja.
            Comprobar.Expect(m.QuadCount, Comprobar.LessThan(12L));
            // Cada triángulo con la normal hacia afuera.
            for (long t = 0; t < m.Indices.Length; t += 3L)
            {
                Vector3 v(long i)
                {
                    return Vector3.Create((double)m.Positions[i * 3], (double)m.Positions[i * 3 + 1], (double)m.Positions[i * 3 + 2]);
                }
                var a = v((long)m.Indices[t]);
                var b = v((long)m.Indices[t + 1]);
                var c = v((long)m.Indices[t + 2]);
                var n = Vector3.Create((double)m.Normals[(long)m.Indices[t] * 3], (double)m.Normals[(long)m.Indices[t] * 3 + 1], (double)m.Normals[(long)m.Indices[t] * 3 + 2]);
                Comprobar.Expect((b - a).Cross(c - a).Dot(n), Comprobar.GreaterThan(0L));
            }
        });
        Comprobar.Test("el rayo pega en el piso", () =>
        {
            var w = VoxelTestLib.FloorWorld();
            (long Px, long Py, long Pz, long X, long Y, long Z) hit = VoxelRayLib.CastVoxelRay(w, Vector3.Create(0.4, 1.0, 0.4), Vector3.Create(0.0, -1.0, 0.0)).Value;
            Comprobar.Expect(hit.Y, 9L);
            Comprobar.Expect(hit.Py, 10L);
        });
        Comprobar.Test("la parcela trae lago, pasto, árboles y briznas", () =>
        {
            var g = new VoxelGenerator();
            var w = g.Build();
            Comprobar.Expect(g.LakeLevel, Comprobar.GreaterThan(0.5));
            var counts = DartList<long>.Filled(VoxelMaterial.Count, 0L);
            long water = 0;
            for (long x = 0; x < w.SizeX; x += 3L)
            {
                for (long z = 0; z < w.SizeZ; z += 3L)
                {
                    for (long y = 0; y < w.SizeY; y++)
                    {
                        counts[w.Material(x, y, z)]++;
                        if (w.Water(x, y, z) > 0)
                        {
                            water++;
                        }
                    }
                }
            }
            Comprobar.Expect(water, Comprobar.GreaterThan(1000L));
            foreach (long m in DartList<long>.Of(new long[]
            {
                VoxelMaterial.Grass,
                VoxelMaterial.Sand,
                VoxelMaterial.Stone,
                VoxelMaterial.Wood,
                VoxelMaterial.Leaves,
                VoxelMaterial.TallGrass,
            }))
            {
                Comprobar.Expect(counts[m], Comprobar.GreaterThan(0L), reason: $"material {m}");
            }
            // El lago está quieto al empezar: nada que simular.
            var sim = new VoxelSim(w);
            Comprobar.Expect(sim.Pending, 0L);
        }, timeout: new Timeout(new DartDuration(minutes: 2L)));
    }
}
