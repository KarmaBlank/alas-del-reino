// Traducido de src/vector_math_64/utilities.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;

public static partial class Aabb2Lib2
{

    /// <summary>Convert [radians] to degrees.</summary>
    public static double Degrees(double radians)
    {
        return radians * Aabb2Lib2.Radians2Degrees;
    }

    /// <summary>Convert [degrees] to radians.</summary>
    public static double Radians(double degrees)
    {
        return degrees * Aabb2Lib2.Degrees2Radians;
    }

    /// <summary>
    /// Interpolate between [min] and [max] with the amount of [a] using a linear
    /// interpolation. The computation is equivalent to the GLSL function mix.
    /// </summary>
    public static double Mix(double min, double max, double a)
    {
        return min + a * (max - min);
    }

    /// <summary>
    /// Do a smooth step (hermite interpolation) interpolation with [edge0] and
    /// [edge1] by [amount]. The computation is equivalent to the GLSL function
    /// smoothstep.
    /// </summary>
    public static double SmoothStep(double edge0, double edge1, double amount)
    {
        double t = D.Clamp((double)((amount - edge0) / (edge1 - edge0)), 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }

    /// <summary>
    /// Do a catmull rom spline interpolation with [edge0], [edge1], [edge2] and
    /// [edge3] by [amount].
    /// </summary>
    public static double CatmullRom(double edge0, double edge1, double edge2, double edge3, double amount)
    {
        return 0.5 * ((2.0 * edge1) + ((-edge0) + edge2) * amount + (2.0 * edge0 - 5.0 * edge1 + 4.0 * edge2 - edge3) * (amount * amount) + ((-edge0) + 3.0 * edge1 - 3.0 * edge2 + edge3) * (amount * amount * amount));
    }
}
