// Traducido de features/digging/data/dig_cave_job.dart.
#nullable disable
namespace Worldloom.Features.Digging.Data;

public static partial class DigCaveJobLib
{
    /// <summary>
    /// Margen de [caveOccupancy] (u): con muestras cada 1,2 u, un hueco a
    /// menos de esto de una muestra puede asomar entre ellas (el hueco cambia
    /// a lo sumo ~1,6 u por u, por el aplastado del queso).
    /// </summary>
    public const double CaveOccupancyMargin = 1.8;

    /// <summary>
    /// Corre en un isolate: arma las cuevas de las regiones del trabajo
    /// (null donde no hay), en el mismo orden. El suelo es el natural del
    /// picado ([DigBase]); el agua (mar o lago) cuenta como el nivel del mar,
    /// así ningún túnel pasa bajo un lago.
    /// </summary>
    public static DartList<DigCave> BuildDigCaves((PlanetConfig Config, DartList<(long, long, long)> Regions, long Seed) job)
    {
        var @base = DigBase.Shared(job.Config);
        double sea = job.Config.Radius;
        double ground(Vector3 d)
        {
            (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
            (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(f.Face, f.U, f.V);
            return g.Wet ? sea : g.Radius;
        }
        // El índice por trozo, aquí y no en el hilo del juego: una red son
        // ~700 esferas (`picar.md` §16) y armarlo allá costaba ~15 ms.
        var ops = new DigOps(sea);
        var @field = CaveV3SwitchLib.CaveFieldOf(job.Config, @base);
        return D.Build(new DartList<DigCave>(), l1_ =>
        {
            foreach ((long, long, long) r in job.Regions)
            {
                if (DigCaves.CaveOf(job.Seed, r, ground, sea, @field: @field) is var s2_ && s2_ is { } t3_ && t3_ is var c)
                {
                    // Y el suelo de cada trozo: medirlo allá eran 25 muestras de ruido por
                    // cada uno de miles (`rendimiento.md` §12.2).
                    var byChunk = ops.IndexByChunk(c.Ops);
                    var grounds = new Dictionary<long, (double Low, double High)>();
                    foreach (long k in byChunk.Keys) grounds[k] = DigChunkMesherLib.GroundRangeOf(@base, k);
                    l1_.Add(c.WithIndex(byChunk, grounds));
                }
                else
                {
                    l1_.Add(null);
                }
            }
        });
    }

    /// <summary>
    /// Corre en un isolate: por cada sección, si puede tener cueva (mira la
    /// rejilla gruesa: 3 × 3 columnas cada 1,2 u y una capa cada 1,2 u).
    /// </summary>
    public static DartList<bool> CaveOccupancy((PlanetConfig Config, DartList<long> Keys) job)
    {
        var @base = DigBase.Shared(job.Config);
        var @field = CaveV3SwitchLib.CaveFieldOf(job.Config, @base);
        double radius = job.Config.Radius;
        const long n = 16;
        return D.Build(new DartList<bool>(), l4_ =>
        {
            foreach (long key in job.Keys)
            {
                l4_.Add(DigCaveJobLib._occupied(@base, @field, radius, n, key));
            }
        });
    }

    public static bool _occupied(DigBase @base, CaveField @field, double radius, long n, long key)
    {
        long chunk = VoxelGrid.ChunkOfSection(key);
        long s = VoxelGrid.SectionIndex(key);
        long face = VoxelGrid.FaceOfChunk(chunk);
        long i0 = VoxelGrid.CiOf(chunk) * n;
        long j0 = VoxelGrid.CjOf(chunk) * n;
        double lo = radius + s * VoxelGrid.SectionLayers * VoxelGrid.Layer;
        const double h = 9.6;
        // v3 (`cuevas_v3.md` §6.1): por las cotas de las piezas alrededor de la
        // caja de la sección, sin armar el campo.
        var v3 = @field.V3;
        if (v3 is not null)
        {
            var mid = VoxelGrid.Direction(face, VoxelGrid.Edge(i0 + (D.DivInt(n, 2))), VoxelGrid.Edge(j0 + (D.DivInt(n, 2)))) * (lo + (h / 2L));
            double r = 0.0;
            foreach (var it5_ in DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L), (n, 0L), (0L, n), (n, n) }))
            {
                long p = it5_.Item1;
                long q = it5_.Item2;
                var d = VoxelGrid.Direction(face, VoxelGrid.Edge(i0 + p), VoxelGrid.Edge(j0 + q));
                foreach (double rr in DartList<double>.Of(new double[] { lo, lo + h }))
                {
                    r = System.Math.Max(r, ((d * rr) - mid).Length);
                }
            }
            return v3.Reaches(mid.X, mid.Y, mid.Z, r + DigCaveJobLib.CaveOccupancyMargin);
        }
        for (long q = 0; q <= n; q += D.DivInt(n, 2))
        {
            for (long p = 0; p <= n; p += D.DivInt(n, 2))
            {
                double u = VoxelGrid.Edge(i0 + p);
                double v = VoxelGrid.Edge(j0 + q);
                var d = VoxelGrid.Direction(face, u, v);
                double g = @base.RadiusAt(face, u, v);
                for (double r = lo; r <= lo + h + 0.01; r += 1.2)
                {
                    double depth = g - r;
                    if (depth < @field.Ceiling - DigCaveJobLib.CaveOccupancyMargin || depth > @field.FloorDepth + DigCaveJobLib.CaveOccupancyMargin)
                    {
                        continue;
                    }
                    double rr = D.Clamp((double)r, g - @field.FloorDepth + 0.3, g - @field.Ceiling - 0.3);
                    if (@field.Air(d.X * rr, d.Y * rr, d.Z * rr, g) > (-DigCaveJobLib.CaveOccupancyMargin))
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }
}
