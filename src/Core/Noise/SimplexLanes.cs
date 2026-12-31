using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using Worldloom.Engine.Noise;

namespace Worldloom.Core.Noise;

/// <summary>
/// Cuatro ruidos OpenSimplex2 a la vez, cada uno con su semilla y su punto. Da lo
/// mismo, bit a bit, que `FastNoiseLite` de a uno: mismas cuentas en el mismo
/// orden (`cuevas_v2.md` §15.10). Los puntos llegan ya girados ([Turn]).
/// </summary>
public static class SimplexLanes
{
    /// <summary>Si este procesador puede.</summary>
    public static readonly bool On = Avx2.IsSupported && System.Environment.GetEnvironmentVariable("WL_RUIDO") != "1";

    const int Px = 501125321, Py = 1136930381, Pz = 1720413743;

    /// <summary>El punto como lo gira `GetNoise3` antes del ruido.</summary>
    public static void Turn(ref Vector256<double> x, ref Vector256<double> y, ref Vector256<double> z)
    {
        var r = (x + y + z) * Vector256.Create(0.6666666666666666);
        (x, y, z) = (r - x, r - y, r - z);
    }

    static Vector128<int> Round(Vector256<double> v) => Avx.ConvertToVector128Int32WithTruncation(v + ((v & Vector256.Create(-0.0)) | Vector256.Create(0.5)));

    static unsafe Vector256<double> Side(Vector128<int> seed, Vector128<int> i, Vector128<int> j, Vector128<int> k, Vector256<double> x, Vector256<double> y, Vector256<double> z, double* grads)
    {
        var h = (seed ^ i ^ j ^ k) * Vector128.Create(0x27d4eb2d);
        h = (h ^ Vector128.ShiftRightArithmetic(h, 15)) & Vector128.Create(252);
        return x * Avx2.GatherVector256(grads, h, 8) + y * Avx2.GatherVector256(grads + 1, h, 8) + z * Avx2.GatherVector256(grads + 2, h, 8);
    }

    public static unsafe Vector256<double> Four(Vector128<int> seed, Vector256<double> x, Vector256<double> y, Vector256<double> z)
    {
        fixed (double* grads = FastNoiseLiteLib._gradients3D)
        {
            Vector128<int> i = Round(x), j = Round(y), k = Round(z);
            Vector256<double> x0 = x - Avx.ConvertToVector256Double(i), y0 = y - Avx.ConvertToVector256Double(j), z0 = z - Avx.ConvertToVector256Double(k);
            var one = Vector256<double>.One;
            // −1 si el resto es ≥ 0; si no, 1.
            var sx = Vector256.ConditionalSelect(Vector256.GreaterThanOrEqual(x0, Vector256<double>.Zero), -one, one);
            var sy = Vector256.ConditionalSelect(Vector256.GreaterThanOrEqual(y0, Vector256<double>.Zero), -one, one);
            var sz = Vector256.ConditionalSelect(Vector256.GreaterThanOrEqual(z0, Vector256<double>.Zero), -one, one);
            Vector256<double> ax = sx * -x0, ay = sy * -y0, az = sz * -z0;
            i *= Px; j *= Py; k *= Pz;
            var value = Vector256<double>.Zero;
            var a = (Vector256.Create(0.6) - x0 * x0) - (y0 * y0 + z0 * z0);
            for (int l = 0; ; l++)
            {
                var some = Vector256.GreaterThan(a, Vector256<double>.Zero);
                if (some != Vector256<double>.Zero) value += (a * a) * (a * a) * Side(seed, i, j, k, x0, y0, z0, grads) & some;
                // El vecino por el eje más largo.
                var onX = Vector256.GreaterThanOrEqual(ax, ay) & Vector256.GreaterThanOrEqual(ax, az);
                var onY = Vector256.AndNot(Vector256.GreaterThan(ay, ax) & Vector256.GreaterThanOrEqual(ay, az), onX);
                var onZ = ~(onX | onY);
                var most = (ax & onX) | (ay & onY) | (az & onZ);
                var b = a + most + most;
                var near = Vector256.GreaterThan(b, one);
                if (near != Vector256<double>.Zero)
                {
                    b -= one;
                    Vector256<double> mx = sx & onX, my = sy & onY, mz = sz & onZ;
                    value += (b * b) * (b * b) * Side(seed,
                        i - Avx.ConvertToVector128Int32(mx) * Px, j - Avx.ConvertToVector128Int32(my) * Py, k - Avx.ConvertToVector128Int32(mz) * Pz,
                        x0 + mx, y0 + my, z0 + mz, grads) & near;
                }
                if (l == 1) break;
                var half = Vector256.Create(0.5);
                (ax, ay, az) = (half - ax, half - ay, half - az);
                (x0, y0, z0) = (sx * ax, sy * ay, sz * az);
                a += (Vector256.Create(0.75) - ax) - (ay + az);
                i += Vector128.ShiftRightArithmetic(Avx.ConvertToVector128Int32(sx), 1) & Vector128.Create(Px);
                j += Vector128.ShiftRightArithmetic(Avx.ConvertToVector128Int32(sy), 1) & Vector128.Create(Py);
                k += Vector128.ShiftRightArithmetic(Avx.ConvertToVector128Int32(sz), 1) & Vector128.Create(Pz);
                (sx, sy, sz) = (-sx, -sy, -sz);
                seed = ~seed;
            }
            return value * Vector256.Create(32.69428253173828125);
        }
    }
}
