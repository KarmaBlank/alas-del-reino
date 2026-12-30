// Traducido de test/features/digging/face_uv_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class FaceUvTestLib
{

    /// <summary>
    /// La cuenta de antes, con vectores (`rendimiento.md` §10.13): la de ahora
    /// tiene que dar exactamente lo mismo, bit a bit.
    /// </summary>
    public static (long Face, double U, double V) _reference(Vector3 d)
    {
        double ax = System.Math.Abs(d.X);
        double ay = System.Math.Abs(d.Y);
        double az = System.Math.Abs(d.Z);
        long face = (ax >= ay && ax >= az) ? ((d.X > 0L) ? 0L : 1L) : (ay >= az) ? ((d.Y > 0L) ? 2L : 3L) : ((d.Z > 0L) ? 4L : 5L);
        (Vector3 A, Vector3 B, Vector3 N) f = TerrainLodLib.CubeFaces[face];
        double dn = d.Dot(f.N);
        double u = D.Clamp((double)(d.Dot(f.A) / dn), -1.0, 1.0);
        double v = D.Clamp((double)(d.Dot(f.B) / dn), -1.0, 1.0);
        const double h = 0.000001;
        for (long k = 0; k < 4; k++)
        {
            var p = VoxelGrid.Direction(face, u, v);
            double eu = p.Dot(f.A) - d.Dot(f.A);
            double ev = p.Dot(f.B) - d.Dot(f.B);
            if (System.Math.Abs(eu) < 1e-12 && System.Math.Abs(ev) < 1e-12)
            {
                break;
            }
            var pu = VoxelGrid.Direction(face, u + h, v);
            var pv = VoxelGrid.Direction(face, u, v + h);
            double a11 = (pu.Dot(f.A) - p.Dot(f.A)) / h;
            double a21 = (pu.Dot(f.B) - p.Dot(f.B)) / h;
            double a12 = (pv.Dot(f.A) - p.Dot(f.A)) / h;
            double a22 = (pv.Dot(f.B) - p.Dot(f.B)) / h;
            double det = a11 * a22 - a12 * a21;
            if (System.Math.Abs(det) < 1e-15)
            {
                break;
            }
            u -= (eu * a22 - ev * a12) / det;
            v -= (ev * a11 - eu * a21) / det;
            u = D.Clamp((double)u, -1.0, 1.0);
            v = D.Clamp((double)v, -1.0, 1.0);
        }
        return (Face: face, U: u, V: v);
    }

    public static void MainOf()
    {
        Comprobar.Test("faceUv sin vectores da exactamente lo mismo", () =>
        {
            var r = new DartRandom(4L);
            for (long i = 0; i < 60000; i++)
            {
                var d = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5);
                d.Normalize();
                Comprobar.Expect(VoxelGrid.FaceUv(d), FaceUvTestLib._reference(d));
            }
        });
    }
}
