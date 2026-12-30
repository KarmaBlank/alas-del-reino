// Traducido de features/voxels/domain/voxel_ray.dart.
#nullable disable
namespace Worldloom.Features.Voxels.Domain;

public static partial class VoxelRayLib
{

    /// <summary>
    /// Recorre la rejilla celda por celda (DDA de Amanatides y Woo) desde
    /// [origin] en dirección [dir] (unidades del mundo), hasta [maxDistance].
    /// Se detiene en lo visible (las briznas también) o en el agua si
    /// [stopAtWater].
    /// </summary>
    public static (long Px, long Py, long Pz, long X, long Y, long Z)? CastVoxelRay(VoxelWorld world, Vector3 origin, Vector3 dir, double maxDistance = 30.0, bool stopAtWater = false)
    {
        var o = origin / VoxelWorldLib.VoxelSize;
        var d = dir.Normalized();
        long x = D.Floor(o.X);
        long y = D.Floor(o.Y);
        long z = D.Floor(o.Z);
        long stepX = (d.X > 0L) ? 1L : -1L;
        long stepY = (d.Y > 0L) ? 1L : -1L;
        long stepZ = (d.Z > 0L) ? 1L : -1L;
        double next(double p, double v, long step)
        {
            if (System.Math.Abs(v) < 1e-9)
            {
                return DartDouble.Infinity;
            }
            double edge = (step > 0) ? System.Math.Floor((double)p) + 1L : System.Math.Floor((double)p);
            return (edge - p) / v;
        }
        double tMaxX = next(o.X, d.X, stepX);
        double tMaxY = next(o.Y, d.Y, stepY);
        double tMaxZ = next(o.Z, d.Z, stepZ);
        double tDeltaX = (System.Math.Abs(d.X) < 1e-9) ? DartDouble.Infinity : 1L / System.Math.Abs(d.X);
        double tDeltaY = (System.Math.Abs(d.Y) < 1e-9) ? DartDouble.Infinity : 1L / System.Math.Abs(d.Y);
        double tDeltaZ = (System.Math.Abs(d.Z) < 1e-9) ? DartDouble.Infinity : 1L / System.Math.Abs(d.Z);
        double limit = maxDistance / VoxelWorldLib.VoxelSize;
        long px = x;
        long py = y;
        long pz = z;
        double t = 0.0;
        while (t < limit)
        {
            long m = world.Material(x, y, z);
            if (m > 0 && VoxelMaterial.Visible(m))
            {
                return (Px: px, Py: py, Pz: pz, X: x, Y: y, Z: z);
            }
            if (stopAtWater && world.Water(x, y, z) > 0)
            {
                return (Px: px, Py: py, Pz: pz, X: x, Y: y, Z: z);
            }
            px = x;
            py = y;
            pz = z;
            if (tMaxX < tMaxY && tMaxX < tMaxZ)
            {
                x += stepX;
                t = tMaxX;
                tMaxX += tDeltaX;
            }
            else if (tMaxY < tMaxZ)
            {
                y += stepY;
                t = tMaxY;
                tMaxY += tDeltaY;
            }
            else
            {
                z += stepZ;
                t = tMaxZ;
                tMaxZ += tDeltaZ;
            }
        }
        return null;
    }
}
