// Traducido de src/vector_math/vector3.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>3D column vector.</summary>
public partial class Vector3
{
    public readonly float[] _v3storage;

    /// <summary>Zero vector.</summary>
    public struct CtorZero { }
    public Vector3(CtorZero _)
    {
        this._v3storage = new float[3L];
    }

    /// <summary>Constructs Vector3 with given Float32List as [storage].</summary>
    public struct CtorFromFloat32List { }
    public Vector3(CtorFromFloat32List _, float[] _v3storage)
    {
        this._v3storage = _v3storage;
    }

    /// <summary>
    /// Constructs Vector3 with a [storage] that views given [buffer] starting at
    /// [offset]. [offset] has to be multiple of [Float32List.bytesPerElement].
    /// </summary>
    public struct CtorFromBuffer { }
    public Vector3(CtorFromBuffer _, DartBuffer buffer, long offset)
    {
        this._v3storage = DartTyped.Float32ListView(buffer, offset, 3L);
    }

    /// <summary>Construct a new vector with the specified values.</summary>
    public static Vector3 Create(double x, double y, double z)
    {
        var o1_ = new Vector3(default(Vector3.CtorZero));
        o1_.SetValues(x, y, z);
        return o1_;
    }

    /// <summary>Initialized with values from [array] starting at [offset].</summary>
    public static Vector3 Array(DartList<double> array, long offset = 0)
    {
        var o2_ = new Vector3(default(Vector3.CtorZero));
        o2_.CopyFromArray(array, offset);
        return o2_;
    }

    /// <summary>Splat [value] into all lanes of the vector.</summary>
    public static Vector3 All(double value)
    {
        var o3_ = new Vector3(default(Vector3.CtorZero));
        o3_.Splat(value);
        return o3_;
    }

    /// <summary>Copy of [other].</summary>
    public static Vector3 Copy(Vector3 other)
    {
        var o4_ = new Vector3(default(Vector3.CtorZero));
        o4_.SetFrom(other);
        return o4_;
    }

    /// <summary>
    /// Generate random vector in the range (0, 0, 0) to (1, 1, 1). You can
    /// optionally pass your own random number generator.
    /// </summary>
    public static Vector3 Random(DartRandom rng = null)
    {
        rng ??= new DartRandom();
        return Vector3.Create(rng.NextDouble(), rng.NextDouble(), rng.NextDouble());
    }

    /// <summary>The components of the vector.</summary>
    public float[] Storage
    {
        get => _v3storage;
    }

    /// <summary>Set the values of [result] to the minimum of [a] and [b] for each line.</summary>
    public static void Min(Vector3 a, Vector3 b, Vector3 result)
    {
        var o5_ = result;
        o5_.X = System.Math.Min(a.X, b.X);
        o5_.Y = System.Math.Min(a.Y, b.Y);
        o5_.Z = System.Math.Min(a.Z, b.Z);
    }

    /// <summary>Set the values of [result] to the maximum of [a] and [b] for each line.</summary>
    public static void Max(Vector3 a, Vector3 b, Vector3 result)
    {
        var o6_ = result;
        o6_.X = System.Math.Max(a.X, b.X);
        o6_.Y = System.Math.Max(a.Y, b.Y);
        o6_.Z = System.Math.Max(a.Z, b.Z);
    }

    /// <summary>
    /// Interpolate between [min] and [max] with the amount of [a] using a linear
    /// interpolation and store the values in [result].
    /// </summary>
    public static void Mix(Vector3 min, Vector3 max, double a, Vector3 result)
    {
        var o7_ = result;
        o7_.X = min.X + a * (max.X - min.X);
        o7_.Y = min.Y + a * (max.Y - min.Y);
        o7_.Z = min.Z + a * (max.Z - min.Z);
    }

    /// <summary>Set the values of the vector.</summary>
    public void SetValues(double x, double y, double z)
    {
        _v3storage[2] = (float)(z);
        _v3storage[1] = (float)(y);
        _v3storage[0] = (float)(x);
    }

    /// <summary>Zero vector.</summary>
    public void SetZero()
    {
        _v3storage[2] = (float)(0.0);
        _v3storage[1] = (float)(0.0);
        _v3storage[0] = (float)(0.0);
    }

    /// <summary>Set the values by copying them from [other].</summary>
    public void SetFrom(Vector3 other)
    {
        float[] otherStorage = other._v3storage;
        _v3storage[2] = (float)((double)otherStorage[2]);
        _v3storage[1] = (float)((double)otherStorage[1]);
        _v3storage[0] = (float)((double)otherStorage[0]);
    }

    /// <summary>Splat [arg] into all lanes of the vector.</summary>
    public void Splat(double arg)
    {
        _v3storage[2] = (float)(arg);
        _v3storage[1] = (float)(arg);
        _v3storage[0] = (float)(arg);
    }

    /// <summary>Returns a printable string</summary>
    public override string ToString()
    {
        return $"[{D.S((double)Storage[0])},{D.S((double)Storage[1])},{D.S((double)Storage[2])}]";
    }

    /// <summary>Check if two vectors are the same.</summary>
    public override bool Equals(object other)
    {
        return (other is Vector3) && ((double)_v3storage[2] == (double)((Vector3)other)._v3storage[2]) && ((double)_v3storage[1] == (double)((Vector3)other)._v3storage[1]) && ((double)_v3storage[0] == (double)((Vector3)other)._v3storage[0]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_v3storage));
    }

    /// <summary>Negate</summary>
    public static Vector3 operator -(Vector3 a) => a.OpNegate();
    public Vector3 OpNegate()
    {
        var o8_ = Clone();
        o8_.Negate();
        return o8_;
    }

    /// <summary>Subtract two vectors.</summary>
    public static Vector3 operator -(Vector3 a, Vector3 b) => a.OpSubtract(b);
    public Vector3 OpSubtract(Vector3 other)
    {
        var o9_ = Clone();
        o9_.Sub(other);
        return o9_;
    }

    /// <summary>Add two vectors.</summary>
    public static Vector3 operator +(Vector3 a, Vector3 b) => a.OpAdd(b);
    public Vector3 OpAdd(Vector3 other)
    {
        var o10_ = Clone();
        o10_.Add(other);
        return o10_;
    }

    /// <summary>Scale.</summary>
    public static Vector3 operator /(Vector3 a, double b) => a.OpDivide(b);
    public Vector3 OpDivide(double scale)
    {
        return Scaled(1.0 / scale);
    }

    /// <summary>Scale by [scale].</summary>
    public static Vector3 operator *(Vector3 a, double b) => a.OpMultiply(b);
    public Vector3 OpMultiply(double scale)
    {
        return Scaled(scale);
    }

    /// <summary>The length of the vector.</summary>
    public double Length
    {
        get => System.Math.Sqrt(Length2);
        set
        {
            if (@value == 0.0)
            {
                SetZero();
            }
            else
            {
                double l = Length;
                if (l == 0.0)
                {
                    return;
                }
                l = @value / l;
                _v3storage[0] = (float)((double)_v3storage[0] * l);
                _v3storage[1] = (float)((double)_v3storage[1] * l);
                _v3storage[2] = (float)((double)_v3storage[2] * l);
            }
        }
    }

    /// <summary>The squared length of the vector.</summary>
    public double Length2
    {
        get
        {
            double sum = default;
            sum = (double)_v3storage[2] * (double)_v3storage[2];
            sum += (double)_v3storage[1] * (double)_v3storage[1];
            sum += (double)_v3storage[0] * (double)_v3storage[0];
            return sum;
        }
    }

    /// <summary>Normalizes this.</summary>
    public double Normalize()
    {
        double l = Length;
        if (l == 0.0)
        {
            return 0.0;
        }
        double d = 1.0 / l;
        _v3storage[2] = (float)((double)_v3storage[2] * d);
        _v3storage[1] = (float)((double)_v3storage[1] * d);
        _v3storage[0] = (float)((double)_v3storage[0] * d);
        return l;
    }

    /// <summary>Normalize this. Returns length of vector before normalization.</summary>
    public double NormalizeLength()
    {
        return Normalize();
    }

    /// <summary>Normalizes copy of this.</summary>
    public Vector3 Normalized()
    {
        var o11_ = Vector3.Copy(this);
        o11_.Normalize();
        return o11_;
    }

    /// <summary>Normalize vector into [out].</summary>
    public Vector3 NormalizeInto(Vector3 @out)
    {
        var o12_ = @out;
        o12_.SetFrom(this);
        o12_.Normalize();
        return @out;
    }

    /// <summary>Distance from this to [arg]</summary>
    public double DistanceTo(Vector3 arg)
    {
        return System.Math.Sqrt(DistanceToSquared(arg));
    }

    /// <summary>Squared distance from this to [arg]</summary>
    public double DistanceToSquared(Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        double dz = (double)_v3storage[2] - (double)argStorage[2];
        double dy = (double)_v3storage[1] - (double)argStorage[1];
        double dx = (double)_v3storage[0] - (double)argStorage[0];
        return dx * dx + dy * dy + dz * dz;
    }

    /// <summary>Returns the angle between this vector and [other] in radians.</summary>
    public double AngleTo(Vector3 other)
    {
        float[] otherStorage = other._v3storage;
        if (((double)_v3storage[2] == (double)otherStorage[2]) && ((double)_v3storage[1] == (double)otherStorage[1]) && ((double)_v3storage[0] == (double)otherStorage[0]))
        {
            return 0.0;
        }
        double d = Dot(other) / (Length * other.Length);
        return System.Math.Acos(D.Clamp((double)d, -1.0, 1.0));
    }

    /// <summary>
    /// Returns the signed angle between this and [other] around [normal]
    /// in radians.
    /// </summary>
    public double AngleToSigned(Vector3 other, Vector3 normal)
    {
        double angle = AngleTo(other);
        var c = Cross(other);
        double d = c.Dot(normal);
        return (d < 0.0) ? -angle : angle;
    }

    /// <summary>Inner product.</summary>
    public double Dot(Vector3 other)
    {
        float[] otherStorage = other._v3storage;
        return (double)_v3storage[2] * (double)otherStorage[2] + (double)_v3storage[1] * (double)otherStorage[1] + (double)_v3storage[0] * (double)otherStorage[0];
    }

    /// <summary>
    /// Transforms this into the product of this as a row vector, postmultiplied
    /// by matrix, [arg].
    ///
    /// If [arg] is a rotation matrix, this is a computational shortcut for
    /// applying, the inverse of the transformation.
    /// </summary>
    public void Postmultiply(Matrix3 arg)
    {
        float[] argStorage = arg._m3storage;
        double v2 = (double)_v3storage[2];
        double v1 = (double)_v3storage[1];
        double v0 = (double)_v3storage[0];
        _v3storage[2] = (float)(v0 * (double)argStorage[6] + v1 * (double)argStorage[7] + v2 * (double)argStorage[8]);
        _v3storage[1] = (float)(v0 * (double)argStorage[3] + v1 * (double)argStorage[4] + v2 * (double)argStorage[5]);
        _v3storage[0] = (float)(v0 * (double)argStorage[0] + v1 * (double)argStorage[1] + v2 * (double)argStorage[2]);
    }

    /// <summary>Cross product.</summary>
    public Vector3 Cross(Vector3 other)
    {
        double z = (double)_v3storage[2];
        double y = (double)_v3storage[1];
        double x = (double)_v3storage[0];
        float[] otherStorage = other._v3storage;
        double oz = (double)otherStorage[2];
        double oy = (double)otherStorage[1];
        double ox = (double)otherStorage[0];
        return Vector3.Create(y * oz - z * oy, z * ox - x * oz, x * oy - y * ox);
    }

    /// <summary>Cross product. Stores result in [out].</summary>
    public Vector3 CrossInto(Vector3 other, Vector3 @out)
    {
        double z = (double)_v3storage[2];
        double y = (double)_v3storage[1];
        double x = (double)_v3storage[0];
        float[] otherStorage = other._v3storage;
        double oz = (double)otherStorage[2];
        double oy = (double)otherStorage[1];
        double ox = (double)otherStorage[0];
        float[] outStorage = @out._v3storage;
        outStorage[2] = (float)(x * oy - y * ox);
        outStorage[1] = (float)(z * ox - x * oz);
        outStorage[0] = (float)(y * oz - z * oy);
        return @out;
    }

    /// <summary>Reflect this.</summary>
    public void Reflect(Vector3 normal)
    {
        double dotProduct = 2.0 * normal.Dot(this);
        _v3storage[2] = (float)((double)_v3storage[2] - ((double)normal._v3storage[2] * dotProduct));
        _v3storage[1] = (float)((double)_v3storage[1] - ((double)normal._v3storage[1] * dotProduct));
        _v3storage[0] = (float)((double)_v3storage[0] - ((double)normal._v3storage[0] * dotProduct));
    }

    /// <summary>Reflected copy of this.</summary>
    public Vector3 Reflected(Vector3 normal)
    {
        var o13_ = Clone();
        o13_.Reflect(normal);
        return o13_;
    }

    /// <summary>Projects this using the projection matrix [arg]</summary>
    public void ApplyProjection(Matrix4 arg)
    {
        float[] argStorage = arg._m4storage;
        double z = (double)_v3storage[2];
        double y = (double)_v3storage[1];
        double x = (double)_v3storage[0];
        double d = 1.0 / ((double)argStorage[15] + (double)argStorage[11] * z + (double)argStorage[7] * y + (double)argStorage[3] * x);
        _v3storage[0] = (float)(((double)argStorage[12] + (double)argStorage[8] * z + (double)argStorage[4] * y + (double)argStorage[0] * x) * d);
        _v3storage[1] = (float)(((double)argStorage[13] + (double)argStorage[9] * z + (double)argStorage[5] * y + (double)argStorage[1] * x) * d);
        _v3storage[2] = (float)(((double)argStorage[14] + (double)argStorage[10] * z + (double)argStorage[6] * y + (double)argStorage[2] * x) * d);
    }

    /// <summary>Applies a rotation specified by [axis] and [angle].</summary>
    public void ApplyAxisAngle(Vector3 axis, double angle)
    {
        ApplyQuaternion(Quaternion.AxisAngle(axis, angle));
    }

    /// <summary>Applies a quaternion transform.</summary>
    public void ApplyQuaternion(Quaternion arg)
    {
        float[] argStorage = arg._qStorage;
        double v2 = (double)_v3storage[2];
        double v1 = (double)_v3storage[1];
        double v0 = (double)_v3storage[0];
        double qw = (double)argStorage[3];
        double qz = (double)argStorage[2];
        double qy = (double)argStorage[1];
        double qx = (double)argStorage[0];
        double ix = qw * v0 + qy * v2 - qz * v1;
        double iy = qw * v1 + qz * v0 - qx * v2;
        double iz = qw * v2 + qx * v1 - qy * v0;
        double iw = (-qx) * v0 - qy * v1 - qz * v2;
        _v3storage[2] = (float)(iz * qw + iw * (-qz) + ix * (-qy) - iy * (-qx));
        _v3storage[1] = (float)(iy * qw + iw * (-qy) + iz * (-qx) - ix * (-qz));
        _v3storage[0] = (float)(ix * qw + iw * (-qx) + iy * (-qz) - iz * (-qy));
    }

    /// <summary>Multiplies this by [arg].</summary>
    public void ApplyMatrix3(Matrix3 arg)
    {
        float[] argStorage = arg._m3storage;
        double v2 = (double)_v3storage[2];
        double v1 = (double)_v3storage[1];
        double v0 = (double)_v3storage[0];
        _v3storage[2] = (float)((double)argStorage[2] * v0 + (double)argStorage[5] * v1 + (double)argStorage[8] * v2);
        _v3storage[1] = (float)((double)argStorage[1] * v0 + (double)argStorage[4] * v1 + (double)argStorage[7] * v2);
        _v3storage[0] = (float)((double)argStorage[0] * v0 + (double)argStorage[3] * v1 + (double)argStorage[6] * v2);
    }

    /// <summary>
    /// Multiplies this by a 4x3 subset of [arg]. Expects [arg] to be an affine
    /// transformation matrix.
    /// </summary>
    public void ApplyMatrix4(Matrix4 arg)
    {
        float[] argStorage = arg._m4storage;
        double v2 = (double)_v3storage[2];
        double v1 = (double)_v3storage[1];
        double v0 = (double)_v3storage[0];
        _v3storage[2] = (float)((double)argStorage[2] * v0 + (double)argStorage[6] * v1 + (double)argStorage[10] * v2 + (double)argStorage[14]);
        _v3storage[1] = (float)((double)argStorage[1] * v0 + (double)argStorage[5] * v1 + (double)argStorage[9] * v2 + (double)argStorage[13]);
        _v3storage[0] = (float)((double)argStorage[0] * v0 + (double)argStorage[4] * v1 + (double)argStorage[8] * v2 + (double)argStorage[12]);
    }

    /// <summary>Relative error between this and [correct]</summary>
    public double RelativeError(Vector3 correct)
    {
        return AbsoluteError(correct) / correct.Length;
    }

    /// <summary>Absolute error between this and [correct]</summary>
    public double AbsoluteError(Vector3 correct)
    {
        double zDiff = (double)_v3storage[2] - (double)correct._v3storage[2];
        double yDiff = (double)_v3storage[1] - (double)correct._v3storage[1];
        double xDiff = (double)_v3storage[0] - (double)correct._v3storage[0];
        return System.Math.Sqrt(xDiff * xDiff + yDiff * yDiff + zDiff * zDiff);
    }

    /// <summary>True if any component is infinite.</summary>
    public bool IsInfinite
    {
        get => double.IsInfinity((double)_v3storage[2]) || double.IsInfinity((double)_v3storage[1]) || double.IsInfinity((double)_v3storage[0]);
    }

    /// <summary>True if any component is NaN.</summary>
    public bool IsNaN
    {
        get => double.IsNaN((double)_v3storage[2]) || double.IsNaN((double)_v3storage[1]) || double.IsNaN((double)_v3storage[0]);
    }

    /// <summary>Add [arg] to this.</summary>
    public void Add(Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        _v3storage[2] = (float)((double)_v3storage[2] + (double)argStorage[2]);
        _v3storage[1] = (float)((double)_v3storage[1] + (double)argStorage[1]);
        _v3storage[0] = (float)((double)_v3storage[0] + (double)argStorage[0]);
    }

    /// <summary>Add [arg] scaled by [factor] to this.</summary>
    public void AddScaled(Vector3 arg, double factor)
    {
        float[] argStorage = arg._v3storage;
        _v3storage[2] = (float)((double)_v3storage[2] + ((double)argStorage[2] * factor));
        _v3storage[1] = (float)((double)_v3storage[1] + ((double)argStorage[1] * factor));
        _v3storage[0] = (float)((double)_v3storage[0] + ((double)argStorage[0] * factor));
    }

    /// <summary>Subtract [arg] from this.</summary>
    public void Sub(Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        _v3storage[2] = (float)((double)_v3storage[2] - (double)argStorage[2]);
        _v3storage[1] = (float)((double)_v3storage[1] - (double)argStorage[1]);
        _v3storage[0] = (float)((double)_v3storage[0] - (double)argStorage[0]);
    }

    /// <summary>Multiply entries in this with entries in [arg].</summary>
    public void Multiply(Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        _v3storage[2] = (float)((double)_v3storage[2] * (double)argStorage[2]);
        _v3storage[1] = (float)((double)_v3storage[1] * (double)argStorage[1]);
        _v3storage[0] = (float)((double)_v3storage[0] * (double)argStorage[0]);
    }

    /// <summary>Divide entries in this with entries in [arg].</summary>
    public void Divide(Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        _v3storage[2] = (float)((double)_v3storage[2] / (double)argStorage[2]);
        _v3storage[1] = (float)((double)_v3storage[1] / (double)argStorage[1]);
        _v3storage[0] = (float)((double)_v3storage[0] / (double)argStorage[0]);
    }

    /// <summary>Scale this.</summary>
    public void Scale(double arg)
    {
        _v3storage[2] = (float)((double)_v3storage[2] * arg);
        _v3storage[1] = (float)((double)_v3storage[1] * arg);
        _v3storage[0] = (float)((double)_v3storage[0] * arg);
    }

    /// <summary>Create a copy of this and scale it by [arg].</summary>
    public Vector3 Scaled(double arg)
    {
        var o14_ = Clone();
        o14_.Scale(arg);
        return o14_;
    }

    /// <summary>Negate this.</summary>
    public void Negate()
    {
        _v3storage[2] = (float)(-(double)_v3storage[2]);
        _v3storage[1] = (float)(-(double)_v3storage[1]);
        _v3storage[0] = (float)(-(double)_v3storage[0]);
    }

    /// <summary>Absolute value.</summary>
    public void Absolute()
    {
        _v3storage[2] = (float)(System.Math.Abs((double)_v3storage[2]));
        _v3storage[1] = (float)(System.Math.Abs((double)_v3storage[1]));
        _v3storage[0] = (float)(System.Math.Abs((double)_v3storage[0]));
    }

    /// <summary>Clamp each entry `n` in this in the range `[min[n]]-[max[n]]`.</summary>
    public void Clamp(Vector3 min, Vector3 max)
    {
        float[] minStorage = min.Storage;
        float[] maxStorage = max.Storage;
        _v3storage[2] = (float)(D.Clamp((double)(double)_v3storage[2], (double)minStorage[2], (double)maxStorage[2]));
        _v3storage[1] = (float)(D.Clamp((double)(double)_v3storage[1], (double)minStorage[1], (double)maxStorage[1]));
        _v3storage[0] = (float)(D.Clamp((double)(double)_v3storage[0], (double)minStorage[0], (double)maxStorage[0]));
    }

    /// <summary>Clamp entries in this in the range [min]-[max].</summary>
    public void ClampScalar(double min, double max)
    {
        _v3storage[2] = (float)(D.Clamp((double)(double)_v3storage[2], min, max));
        _v3storage[1] = (float)(D.Clamp((double)(double)_v3storage[1], min, max));
        _v3storage[0] = (float)(D.Clamp((double)(double)_v3storage[0], min, max));
    }

    /// <summary>Floor entries in this.</summary>
    public void Floor()
    {
        _v3storage[2] = (float)(System.Math.Floor((double)(double)_v3storage[2]));
        _v3storage[1] = (float)(System.Math.Floor((double)(double)_v3storage[1]));
        _v3storage[0] = (float)(System.Math.Floor((double)(double)_v3storage[0]));
    }

    /// <summary>Ceil entries in this.</summary>
    public void Ceil()
    {
        _v3storage[2] = (float)(System.Math.Ceiling((double)(double)_v3storage[2]));
        _v3storage[1] = (float)(System.Math.Ceiling((double)(double)_v3storage[1]));
        _v3storage[0] = (float)(System.Math.Ceiling((double)(double)_v3storage[0]));
    }

    /// <summary>Round entries in this.</summary>
    public void Round()
    {
        _v3storage[2] = (float)(D.RoundToDouble((double)_v3storage[2]));
        _v3storage[1] = (float)(D.RoundToDouble((double)_v3storage[1]));
        _v3storage[0] = (float)(D.RoundToDouble((double)_v3storage[0]));
    }

    /// <summary>Round entries in this towards zero.</summary>
    public void RoundToZero()
    {
        _v3storage[2] = (float)(((double)_v3storage[2] < 0.0) ? System.Math.Ceiling((double)(double)_v3storage[2]) : System.Math.Floor((double)(double)_v3storage[2]));
        _v3storage[1] = (float)(((double)_v3storage[1] < 0.0) ? System.Math.Ceiling((double)(double)_v3storage[1]) : System.Math.Floor((double)(double)_v3storage[1]));
        _v3storage[0] = (float)(((double)_v3storage[0] < 0.0) ? System.Math.Ceiling((double)(double)_v3storage[0]) : System.Math.Floor((double)(double)_v3storage[0]));
    }

    /// <summary>Clone of this.</summary>
    public Vector3 Clone()
    {
        return Vector3.Copy(this);
    }

    /// <summary>Copy this into [arg].</summary>
    public Vector3 CopyInto(Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        argStorage[2] = (float)((double)_v3storage[2]);
        argStorage[1] = (float)((double)_v3storage[1]);
        argStorage[0] = (float)((double)_v3storage[0]);
        return arg;
    }

    /// <summary>Copies this into [array] starting at [offset].</summary>
    public void CopyIntoArray(DartList<double> array, long offset = 0)
    {
        array[offset + 2] = (double)_v3storage[2];
        array[offset + 1] = (double)_v3storage[1];
        array[offset + 0] = (double)_v3storage[0];
    }

    /// <summary>Copies elements from [array] into this starting at [offset].</summary>
    public void CopyFromArray(DartList<double> array, long offset = 0)
    {
        _v3storage[2] = (float)(array[offset + 2]);
        _v3storage[1] = (float)(array[offset + 1]);
        _v3storage[0] = (float)(array[offset + 0]);
    }

    public Vector2 Xx
    {
        get => Vector2.Create((double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector2 Xy
    {
        get => Vector2.Create((double)_v3storage[0], (double)_v3storage[1]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v3storage[1] = (float)((double)argStorage[1]);
            _v3storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector2 Xz
    {
        get => Vector2.Create((double)_v3storage[0], (double)_v3storage[2]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v3storage[2] = (float)((double)argStorage[1]);
            _v3storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector2 Yx
    {
        get => Vector2.Create((double)_v3storage[1], (double)_v3storage[0]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v3storage[1] = (float)((double)argStorage[0]);
            _v3storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector2 Yy
    {
        get => Vector2.Create((double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector2 Yz
    {
        get => Vector2.Create((double)_v3storage[1], (double)_v3storage[2]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v3storage[2] = (float)((double)argStorage[1]);
            _v3storage[1] = (float)((double)argStorage[0]);
        }
    }

    public Vector2 Zx
    {
        get => Vector2.Create((double)_v3storage[2], (double)_v3storage[0]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v3storage[2] = (float)((double)argStorage[0]);
            _v3storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector2 Zy
    {
        get => Vector2.Create((double)_v3storage[2], (double)_v3storage[1]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v3storage[2] = (float)((double)argStorage[0]);
            _v3storage[1] = (float)((double)argStorage[1]);
        }
    }

    public Vector2 Zz
    {
        get => Vector2.Create((double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector3 Xxx
    {
        get => Vector3.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector3 Xxy
    {
        get => Vector3.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[1]);
    }

    public Vector3 Xxz
    {
        get => Vector3.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[2]);
    }

    public Vector3 Xyx
    {
        get => Vector3.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[0]);
    }

    public Vector3 Xyy
    {
        get => Vector3.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector3 Xyz
    {
        get => Vector3.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[2]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v3storage[2] = (float)((double)argStorage[2]);
            _v3storage[1] = (float)((double)argStorage[1]);
            _v3storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector3 Xzx
    {
        get => Vector3.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[0]);
    }

    public Vector3 Xzy
    {
        get => Vector3.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[1]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v3storage[0] = (float)((double)argStorage[0]);
            _v3storage[2] = (float)((double)argStorage[1]);
            _v3storage[1] = (float)((double)argStorage[2]);
        }
    }

    public Vector3 Xzz
    {
        get => Vector3.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector3 Yxx
    {
        get => Vector3.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector3 Yxy
    {
        get => Vector3.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[1]);
    }

    public Vector3 Yxz
    {
        get => Vector3.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[2]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v3storage[2] = (float)((double)argStorage[2]);
            _v3storage[1] = (float)((double)argStorage[0]);
            _v3storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector3 Yyx
    {
        get => Vector3.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[0]);
    }

    public Vector3 Yyy
    {
        get => Vector3.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector3 Yyz
    {
        get => Vector3.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[2]);
    }

    public Vector3 Yzx
    {
        get => Vector3.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[0]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v3storage[2] = (float)((double)argStorage[1]);
            _v3storage[1] = (float)((double)argStorage[0]);
            _v3storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector3 Yzy
    {
        get => Vector3.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[1]);
    }

    public Vector3 Yzz
    {
        get => Vector3.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector3 Zxx
    {
        get => Vector3.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector3 Zxy
    {
        get => Vector3.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[1]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v3storage[2] = (float)((double)argStorage[0]);
            _v3storage[0] = (float)((double)argStorage[1]);
            _v3storage[1] = (float)((double)argStorage[2]);
        }
    }

    public Vector3 Zxz
    {
        get => Vector3.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[2]);
    }

    public Vector3 Zyx
    {
        get => Vector3.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[0]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v3storage[2] = (float)((double)argStorage[0]);
            _v3storage[1] = (float)((double)argStorage[1]);
            _v3storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector3 Zyy
    {
        get => Vector3.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector3 Zyz
    {
        get => Vector3.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[2]);
    }

    public Vector3 Zzx
    {
        get => Vector3.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[0]);
    }

    public Vector3 Zzy
    {
        get => Vector3.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[1]);
    }

    public Vector3 Zzz
    {
        get => Vector3.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector4 Xxxx
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector4 Xxxy
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[1]);
    }

    public Vector4 Xxxz
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[2]);
    }

    public Vector4 Xxyx
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[0]);
    }

    public Vector4 Xxyy
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector4 Xxyz
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[2]);
    }

    public Vector4 Xxzx
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[0]);
    }

    public Vector4 Xxzy
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[1]);
    }

    public Vector4 Xxzz
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector4 Xyxx
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector4 Xyxy
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[1]);
    }

    public Vector4 Xyxz
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[2]);
    }

    public Vector4 Xyyx
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[0]);
    }

    public Vector4 Xyyy
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector4 Xyyz
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[2]);
    }

    public Vector4 Xyzx
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[0]);
    }

    public Vector4 Xyzy
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[1]);
    }

    public Vector4 Xyzz
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector4 Xzxx
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector4 Xzxy
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[1]);
    }

    public Vector4 Xzxz
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[2]);
    }

    public Vector4 Xzyx
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[0]);
    }

    public Vector4 Xzyy
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector4 Xzyz
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[2]);
    }

    public Vector4 Xzzx
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[0]);
    }

    public Vector4 Xzzy
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[1]);
    }

    public Vector4 Xzzz
    {
        get => Vector4.Create((double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector4 Yxxx
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector4 Yxxy
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[1]);
    }

    public Vector4 Yxxz
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[2]);
    }

    public Vector4 Yxyx
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[0]);
    }

    public Vector4 Yxyy
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector4 Yxyz
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[2]);
    }

    public Vector4 Yxzx
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[0]);
    }

    public Vector4 Yxzy
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[1]);
    }

    public Vector4 Yxzz
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector4 Yyxx
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector4 Yyxy
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[1]);
    }

    public Vector4 Yyxz
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[2]);
    }

    public Vector4 Yyyx
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[0]);
    }

    public Vector4 Yyyy
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector4 Yyyz
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[2]);
    }

    public Vector4 Yyzx
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[0]);
    }

    public Vector4 Yyzy
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[1]);
    }

    public Vector4 Yyzz
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector4 Yzxx
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector4 Yzxy
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[1]);
    }

    public Vector4 Yzxz
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[2]);
    }

    public Vector4 Yzyx
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[0]);
    }

    public Vector4 Yzyy
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector4 Yzyz
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[2]);
    }

    public Vector4 Yzzx
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[0]);
    }

    public Vector4 Yzzy
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[1]);
    }

    public Vector4 Yzzz
    {
        get => Vector4.Create((double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector4 Zxxx
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector4 Zxxy
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[1]);
    }

    public Vector4 Zxxz
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[0], (double)_v3storage[2]);
    }

    public Vector4 Zxyx
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[0]);
    }

    public Vector4 Zxyy
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector4 Zxyz
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[1], (double)_v3storage[2]);
    }

    public Vector4 Zxzx
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[0]);
    }

    public Vector4 Zxzy
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[1]);
    }

    public Vector4 Zxzz
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector4 Zyxx
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector4 Zyxy
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[1]);
    }

    public Vector4 Zyxz
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[0], (double)_v3storage[2]);
    }

    public Vector4 Zyyx
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[0]);
    }

    public Vector4 Zyyy
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector4 Zyyz
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[1], (double)_v3storage[2]);
    }

    public Vector4 Zyzx
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[0]);
    }

    public Vector4 Zyzy
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[1]);
    }

    public Vector4 Zyzz
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public Vector4 Zzxx
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[0]);
    }

    public Vector4 Zzxy
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[1]);
    }

    public Vector4 Zzxz
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[0], (double)_v3storage[2]);
    }

    public Vector4 Zzyx
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[0]);
    }

    public Vector4 Zzyy
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[1]);
    }

    public Vector4 Zzyz
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[1], (double)_v3storage[2]);
    }

    public Vector4 Zzzx
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[0]);
    }

    public Vector4 Zzzy
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[1]);
    }

    public Vector4 Zzzz
    {
        get => Vector4.Create((double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[2], (double)_v3storage[2]);
    }

    public double R
    {
        get => X;
        set
        {
            X = @value;
        }
    }

    public double G
    {
        get => Y;
        set
        {
            Y = @value;
        }
    }

    public double B
    {
        get => Z;
        set
        {
            Z = @value;
        }
    }

    public double S
    {
        get => X;
        set
        {
            X = @value;
        }
    }

    public double T
    {
        get => Y;
        set
        {
            Y = @value;
        }
    }

    public double P
    {
        get => Z;
        set
        {
            Z = @value;
        }
    }

    public double X
    {
        get => (double)_v3storage[0];
        set
        {
            _v3storage[0] = (float)(@value);
        }
    }

    public double Y
    {
        get => (double)_v3storage[1];
        set
        {
            _v3storage[1] = (float)(@value);
        }
    }

    public double Z
    {
        get => (double)_v3storage[2];
        set
        {
            _v3storage[2] = (float)(@value);
        }
    }

    public Vector2 Rr
    {
        get => Xx;
    }

    public Vector2 Rg
    {
        get => Xy;
        set
        {
            Xy = @value;
        }
    }

    public Vector2 Rb
    {
        get => Xz;
        set
        {
            Xz = @value;
        }
    }

    public Vector2 Gr
    {
        get => Yx;
        set
        {
            Yx = @value;
        }
    }

    public Vector2 Gg
    {
        get => Yy;
    }

    public Vector2 Gb
    {
        get => Yz;
        set
        {
            Yz = @value;
        }
    }

    public Vector2 Br
    {
        get => Zx;
        set
        {
            Zx = @value;
        }
    }

    public Vector2 Bg
    {
        get => Zy;
        set
        {
            Zy = @value;
        }
    }

    public Vector2 Bb
    {
        get => Zz;
    }

    public Vector3 Rrr
    {
        get => Xxx;
    }

    public Vector3 Rrg
    {
        get => Xxy;
    }

    public Vector3 Rrb
    {
        get => Xxz;
    }

    public Vector3 Rgr
    {
        get => Xzx;
    }

    public Vector3 Rgg
    {
        get => Xyy;
    }

    public Vector3 Rgb
    {
        get => Xyz;
        set
        {
            Xyz = @value;
        }
    }

    public Vector3 Rbr
    {
        get => Xzx;
    }

    public Vector3 Rbg
    {
        get => Xzy;
        set
        {
            Xzy = @value;
        }
    }

    public Vector3 Rbb
    {
        get => Xzz;
    }

    public Vector3 Grr
    {
        get => Yxx;
    }

    public Vector3 Grg
    {
        get => Yxy;
    }

    public Vector3 Grb
    {
        get => Yxz;
        set
        {
            Yxz = @value;
        }
    }

    public Vector3 Ggr
    {
        get => Yyx;
    }

    public Vector3 Ggg
    {
        get => Yyy;
    }

    public Vector3 Ggb
    {
        get => Yyz;
    }

    public Vector3 Gbr
    {
        get => Yxz;
        set
        {
            Yzx = @value;
        }
    }

    public Vector3 Gbg
    {
        get => Yzy;
    }

    public Vector3 Gbb
    {
        get => Yzz;
    }

    public Vector3 Brr
    {
        get => Zxx;
    }

    public Vector3 Brg
    {
        get => Zxy;
        set
        {
            Zxy = @value;
        }
    }

    public Vector3 Brb
    {
        get => Zxz;
    }

    public Vector3 Bgr
    {
        get => Zyx;
        set
        {
            Zyx = @value;
        }
    }

    public Vector3 Bgg
    {
        get => Zyy;
    }

    public Vector3 Bgb
    {
        get => Zyz;
    }

    public Vector3 Bbr
    {
        get => Zzx;
    }

    public Vector3 Bbg
    {
        get => Zzy;
    }

    public Vector3 Bbb
    {
        get => Zzz;
    }

    public Vector4 Rrrr
    {
        get => Xxxx;
    }

    public Vector4 Rrrg
    {
        get => Xxxy;
    }

    public Vector4 Rrrb
    {
        get => Xxxz;
    }

    public Vector4 Rrgr
    {
        get => Xxyx;
    }

    public Vector4 Rrgg
    {
        get => Xxyy;
    }

    public Vector4 Rrgb
    {
        get => Xxyz;
    }

    public Vector4 Rrbr
    {
        get => Xxzx;
    }

    public Vector4 Rrbg
    {
        get => Xxzy;
    }

    public Vector4 Rrbb
    {
        get => Xxzz;
    }

    public Vector4 Rgrr
    {
        get => Xyxx;
    }

    public Vector4 Rgrg
    {
        get => Xyxy;
    }

    public Vector4 Rgrb
    {
        get => Xyxz;
    }

    public Vector4 Rggr
    {
        get => Xyyx;
    }

    public Vector4 Rggg
    {
        get => Xyyy;
    }

    public Vector4 Rggb
    {
        get => Xyyz;
    }

    public Vector4 Rgbr
    {
        get => Xyzx;
    }

    public Vector4 Rgbg
    {
        get => Xyzy;
    }

    public Vector4 Rgbb
    {
        get => Xyzz;
    }

    public Vector4 Rbrr
    {
        get => Xzxx;
    }

    public Vector4 Rbrg
    {
        get => Xzxy;
    }

    public Vector4 Rbrb
    {
        get => Xzxz;
    }

    public Vector4 Rbgr
    {
        get => Xzyx;
    }

    public Vector4 Rbgg
    {
        get => Xzyy;
    }

    public Vector4 Rbgb
    {
        get => Xzyz;
    }

    public Vector4 Rbbr
    {
        get => Xzzx;
    }

    public Vector4 Rbbg
    {
        get => Xzzy;
    }

    public Vector4 Rbbb
    {
        get => Xzzz;
    }

    public Vector4 Grrr
    {
        get => Yxxx;
    }

    public Vector4 Grrg
    {
        get => Yxxy;
    }

    public Vector4 Grrb
    {
        get => Yxxz;
    }

    public Vector4 Grgr
    {
        get => Yxyx;
    }

    public Vector4 Grgg
    {
        get => Yxyy;
    }

    public Vector4 Grgb
    {
        get => Yxyz;
    }

    public Vector4 Grbr
    {
        get => Yxzx;
    }

    public Vector4 Grbg
    {
        get => Yxzy;
    }

    public Vector4 Grbb
    {
        get => Yxzz;
    }

    public Vector4 Ggrr
    {
        get => Yyxx;
    }

    public Vector4 Ggrg
    {
        get => Yyxy;
    }

    public Vector4 Ggrb
    {
        get => Yyxz;
    }

    public Vector4 Gggr
    {
        get => Yyyx;
    }

    public Vector4 Gggg
    {
        get => Yyyy;
    }

    public Vector4 Gggb
    {
        get => Yyyz;
    }

    public Vector4 Ggbr
    {
        get => Yyzx;
    }

    public Vector4 Ggbg
    {
        get => Yyzy;
    }

    public Vector4 Ggbb
    {
        get => Yyzz;
    }

    public Vector4 Gbrr
    {
        get => Yzxx;
    }

    public Vector4 Gbrg
    {
        get => Yzxy;
    }

    public Vector4 Gbrb
    {
        get => Yzxz;
    }

    public Vector4 Gbgr
    {
        get => Yzyx;
    }

    public Vector4 Gbgg
    {
        get => Yzyy;
    }

    public Vector4 Gbgb
    {
        get => Yzyz;
    }

    public Vector4 Gbbr
    {
        get => Yzzx;
    }

    public Vector4 Gbbg
    {
        get => Yzzy;
    }

    public Vector4 Gbbb
    {
        get => Yzzz;
    }

    public Vector4 Brrr
    {
        get => Zxxx;
    }

    public Vector4 Brrg
    {
        get => Zxxy;
    }

    public Vector4 Brrb
    {
        get => Zxxz;
    }

    public Vector4 Brgr
    {
        get => Zxyx;
    }

    public Vector4 Brgg
    {
        get => Zxyy;
    }

    public Vector4 Brgb
    {
        get => Zxyz;
    }

    public Vector4 Brbr
    {
        get => Zxzx;
    }

    public Vector4 Brbg
    {
        get => Zxzy;
    }

    public Vector4 Brbb
    {
        get => Zxzz;
    }

    public Vector4 Bgrr
    {
        get => Zyxx;
    }

    public Vector4 Bgrg
    {
        get => Zyxy;
    }

    public Vector4 Bgrb
    {
        get => Zyxz;
    }

    public Vector4 Bggr
    {
        get => Zyyx;
    }

    public Vector4 Bggg
    {
        get => Zyyy;
    }

    public Vector4 Bggb
    {
        get => Zyyz;
    }

    public Vector4 Bgbr
    {
        get => Zyzx;
    }

    public Vector4 Bgbg
    {
        get => Zyzy;
    }

    public Vector4 Bgbb
    {
        get => Zyzz;
    }

    public Vector4 Bbrr
    {
        get => Zzxx;
    }

    public Vector4 Bbrg
    {
        get => Zzxy;
    }

    public Vector4 Bbrb
    {
        get => Zzxz;
    }

    public Vector4 Bbgr
    {
        get => Zzyx;
    }

    public Vector4 Bbgg
    {
        get => Zzyy;
    }

    public Vector4 Bbgb
    {
        get => Zzyz;
    }

    public Vector4 Bbbr
    {
        get => Zzzx;
    }

    public Vector4 Bbbg
    {
        get => Zzzy;
    }

    public Vector4 Bbbb
    {
        get => Zzzz;
    }

    public Vector2 Ss
    {
        get => Xx;
    }

    public Vector2 St
    {
        get => Xy;
        set
        {
            Xy = @value;
        }
    }

    public Vector2 Sp
    {
        get => Xz;
        set
        {
            Xz = @value;
        }
    }

    public Vector2 Ts
    {
        get => Yx;
        set
        {
            Yx = @value;
        }
    }

    public Vector2 Tt
    {
        get => Yy;
    }

    public Vector2 Tp
    {
        get => Yz;
        set
        {
            Yz = @value;
        }
    }

    public Vector2 Ps
    {
        get => Zx;
        set
        {
            Zx = @value;
        }
    }

    public Vector2 Pt
    {
        get => Zy;
        set
        {
            Zy = @value;
        }
    }

    public Vector2 Pp
    {
        get => Zz;
    }

    public Vector3 Sss
    {
        get => Xxx;
    }

    public Vector3 Sst
    {
        get => Xxy;
    }

    public Vector3 Ssp
    {
        get => Xxz;
    }

    public Vector3 Sts
    {
        get => Xyx;
    }

    public Vector3 Stt
    {
        get => Xyy;
    }

    public Vector3 Stp
    {
        get => Xyz;
        set
        {
            Xyz = @value;
        }
    }

    public Vector3 Sps
    {
        get => Xzx;
    }

    public Vector3 Spt
    {
        get => Xzy;
        set
        {
            Xzy = @value;
        }
    }

    public Vector3 Spp
    {
        get => Xzz;
    }

    public Vector3 Tss
    {
        get => Yxx;
    }

    public Vector3 Tst
    {
        get => Yxy;
    }

    public Vector3 Tsp
    {
        get => Yxz;
        set
        {
            Yxz = @value;
        }
    }

    public Vector3 Tts
    {
        get => Yyx;
    }

    public Vector3 Ttt
    {
        get => Yyy;
    }

    public Vector3 Ttp
    {
        get => Yyz;
    }

    public Vector3 Tps
    {
        get => Yzx;
        set
        {
            Yzx = @value;
        }
    }

    public Vector3 Tpt
    {
        get => Yzy;
    }

    public Vector3 Tpp
    {
        get => Yzz;
    }

    public Vector3 Pss
    {
        get => Zxx;
    }

    public Vector3 Pst
    {
        get => Zxy;
        set
        {
            Zxy = @value;
        }
    }

    public Vector3 Psp
    {
        get => Zxz;
    }

    public Vector3 Pts
    {
        get => Zyx;
        set
        {
            Zyx = @value;
        }
    }

    public Vector3 Ptt
    {
        get => Zyy;
    }

    public Vector3 Ptp
    {
        get => Zyz;
    }

    public Vector3 Pps
    {
        get => Zzx;
    }

    public Vector3 Ppt
    {
        get => Zzy;
    }

    public Vector3 Ppp
    {
        get => Zzz;
    }

    public Vector4 Ssss
    {
        get => Xxxx;
    }

    public Vector4 Ssst
    {
        get => Xxxy;
    }

    public Vector4 Sssp
    {
        get => Xxxz;
    }

    public Vector4 Ssts
    {
        get => Xxyx;
    }

    public Vector4 Sstt
    {
        get => Xxyy;
    }

    public Vector4 Sstp
    {
        get => Xxyz;
    }

    public Vector4 Ssps
    {
        get => Xxzx;
    }

    public Vector4 Sspt
    {
        get => Xxzy;
    }

    public Vector4 Sspp
    {
        get => Xxzz;
    }

    public Vector4 Stss
    {
        get => Xyxx;
    }

    public Vector4 Stst
    {
        get => Xyxy;
    }

    public Vector4 Stsp
    {
        get => Xyxz;
    }

    public Vector4 Stts
    {
        get => Xyyx;
    }

    public Vector4 Sttt
    {
        get => Xyyy;
    }

    public Vector4 Sttp
    {
        get => Xyyz;
    }

    public Vector4 Stps
    {
        get => Xyzx;
    }

    public Vector4 Stpt
    {
        get => Xyzy;
    }

    public Vector4 Stpp
    {
        get => Xyzz;
    }

    public Vector4 Spss
    {
        get => Xzxx;
    }

    public Vector4 Spst
    {
        get => Xzxy;
    }

    public Vector4 Spsp
    {
        get => Xzxz;
    }

    public Vector4 Spts
    {
        get => Xzyx;
    }

    public Vector4 Sptt
    {
        get => Xzyy;
    }

    public Vector4 Sptp
    {
        get => Xzyz;
    }

    public Vector4 Spps
    {
        get => Xzzx;
    }

    public Vector4 Sppt
    {
        get => Xzzy;
    }

    public Vector4 Sppp
    {
        get => Xzzz;
    }

    public Vector4 Tsss
    {
        get => Yxxx;
    }

    public Vector4 Tsst
    {
        get => Yxxy;
    }

    public Vector4 Tssp
    {
        get => Yxxz;
    }

    public Vector4 Tsts
    {
        get => Yxyx;
    }

    public Vector4 Tstt
    {
        get => Yxyy;
    }

    public Vector4 Tstp
    {
        get => Yxyz;
    }

    public Vector4 Tsps
    {
        get => Yxzx;
    }

    public Vector4 Tspt
    {
        get => Yxzy;
    }

    public Vector4 Tspp
    {
        get => Yxzz;
    }

    public Vector4 Ttss
    {
        get => Yyxx;
    }

    public Vector4 Ttst
    {
        get => Yyxy;
    }

    public Vector4 Ttsp
    {
        get => Yyxz;
    }

    public Vector4 Ttts
    {
        get => Yyyx;
    }

    public Vector4 Tttt
    {
        get => Yyyy;
    }

    public Vector4 Tttp
    {
        get => Yyyz;
    }

    public Vector4 Ttps
    {
        get => Yyzx;
    }

    public Vector4 Ttpt
    {
        get => Yyzy;
    }

    public Vector4 Ttpp
    {
        get => Yyzz;
    }

    public Vector4 Tpss
    {
        get => Yzxx;
    }

    public Vector4 Tpst
    {
        get => Yzxy;
    }

    public Vector4 Tpsp
    {
        get => Yzxz;
    }

    public Vector4 Tpts
    {
        get => Yzyx;
    }

    public Vector4 Tptt
    {
        get => Yzyy;
    }

    public Vector4 Tptp
    {
        get => Yzyz;
    }

    public Vector4 Tpps
    {
        get => Yzzx;
    }

    public Vector4 Tppt
    {
        get => Yzzy;
    }

    public Vector4 Tppp
    {
        get => Yzzz;
    }

    public Vector4 Psss
    {
        get => Zxxx;
    }

    public Vector4 Psst
    {
        get => Zxxy;
    }

    public Vector4 Pssp
    {
        get => Zxxz;
    }

    public Vector4 Psts
    {
        get => Zxyx;
    }

    public Vector4 Pstt
    {
        get => Zxyy;
    }

    public Vector4 Pstp
    {
        get => Zxyz;
    }

    public Vector4 Psps
    {
        get => Zxzx;
    }

    public Vector4 Pspt
    {
        get => Zxzy;
    }

    public Vector4 Pspp
    {
        get => Zxzz;
    }

    public Vector4 Ptss
    {
        get => Zyxx;
    }

    public Vector4 Ptst
    {
        get => Zyxy;
    }

    public Vector4 Ptsp
    {
        get => Zyxz;
    }

    public Vector4 Ptts
    {
        get => Zyyx;
    }

    public Vector4 Pttt
    {
        get => Zyyy;
    }

    public Vector4 Pttp
    {
        get => Zyyz;
    }

    public Vector4 Ptps
    {
        get => Zyzx;
    }

    public Vector4 Ptpt
    {
        get => Zyzy;
    }

    public Vector4 Ptpp
    {
        get => Zyzz;
    }

    public Vector4 Ppss
    {
        get => Zzxx;
    }

    public Vector4 Ppst
    {
        get => Zzxy;
    }

    public Vector4 Ppsp
    {
        get => Zzxz;
    }

    public Vector4 Ppts
    {
        get => Zzyx;
    }

    public Vector4 Pptt
    {
        get => Zzyy;
    }

    public Vector4 Pptp
    {
        get => Zzyz;
    }

    public Vector4 Ppps
    {
        get => Zzzx;
    }

    public Vector4 Pppt
    {
        get => Zzzy;
    }

    public Vector4 Pppp
    {
        get => Zzzz;
    }

    /// <summary>Access the component of the vector at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return (double)_v3storage[i];
        }
        set
        {
            _v3storage[i] = (float)(@value);
        }
    }

    public static bool operator ==(Vector3 a, Vector3 b) => D.Eq(a, b);
    public static bool operator !=(Vector3 a, Vector3 b) => !D.Eq(a, b);
}
