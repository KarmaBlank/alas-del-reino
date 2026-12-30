// Traducido de src/vector_math_64/vector3.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>3D column vector.</summary>
public partial class Vector3OfVector3
{
    public readonly double[] _v3storage;

    /// <summary>Zero vector.</summary>
    public struct CtorZero { }
    public Vector3OfVector3(CtorZero _)
    {
        this._v3storage = new double[3L];
    }

    /// <summary>Constructs Vector3 with given Float64List as [storage].</summary>
    public struct CtorFromFloat64List { }
    public Vector3OfVector3(CtorFromFloat64List _, double[] _v3storage)
    {
        this._v3storage = _v3storage;
    }

    /// <summary>
    /// Constructs Vector3 with a [storage] that views given [buffer] starting at
    /// [offset]. [offset] has to be multiple of [Float64List.bytesPerElement].
    /// </summary>
    public struct CtorFromBuffer { }
    public Vector3OfVector3(CtorFromBuffer _, DartBuffer buffer, long offset)
    {
        this._v3storage = DartTyped.Float64ListView(buffer, offset, 3L);
    }

    /// <summary>Construct a new vector with the specified values.</summary>
    public static Vector3OfVector3 Create(double x, double y, double z)
    {
        var o1_ = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        o1_.SetValues(x, y, z);
        return o1_;
    }

    /// <summary>Initialized with values from [array] starting at [offset].</summary>
    public static Vector3OfVector3 Array(DartList<double> array, long offset = 0)
    {
        var o2_ = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        o2_.CopyFromArray(array, offset);
        return o2_;
    }

    /// <summary>Splat [value] into all lanes of the vector.</summary>
    public static Vector3OfVector3 All(double value)
    {
        var o3_ = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        o3_.Splat(value);
        return o3_;
    }

    /// <summary>Copy of [other].</summary>
    public static Vector3OfVector3 Copy(Vector3OfVector3 other)
    {
        var o4_ = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        o4_.SetFrom(other);
        return o4_;
    }

    /// <summary>
    /// Generate random vector in the range (0, 0, 0) to (1, 1, 1). You can
    /// optionally pass your own random number generator.
    /// </summary>
    public static Vector3OfVector3 Random(DartRandom rng = null)
    {
        rng ??= new DartRandom();
        return Vector3OfVector3.Create(rng.NextDouble(), rng.NextDouble(), rng.NextDouble());
    }

    /// <summary>The components of the vector.</summary>
    public double[] Storage
    {
        get => _v3storage;
    }

    /// <summary>Set the values of [result] to the minimum of [a] and [b] for each line.</summary>
    public static void Min(Vector3OfVector3 a, Vector3OfVector3 b, Vector3OfVector3 result)
    {
        var o5_ = result;
        o5_.X = System.Math.Min(a.X, b.X);
        o5_.Y = System.Math.Min(a.Y, b.Y);
        o5_.Z = System.Math.Min(a.Z, b.Z);
    }

    /// <summary>Set the values of [result] to the maximum of [a] and [b] for each line.</summary>
    public static void Max(Vector3OfVector3 a, Vector3OfVector3 b, Vector3OfVector3 result)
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
    public static void Mix(Vector3OfVector3 min, Vector3OfVector3 max, double a, Vector3OfVector3 result)
    {
        var o7_ = result;
        o7_.X = min.X + a * (max.X - min.X);
        o7_.Y = min.Y + a * (max.Y - min.Y);
        o7_.Z = min.Z + a * (max.Z - min.Z);
    }

    /// <summary>Set the values of the vector.</summary>
    public void SetValues(double x, double y, double z)
    {
        _v3storage[2] = z;
        _v3storage[1] = y;
        _v3storage[0] = x;
    }

    /// <summary>Zero vector.</summary>
    public void SetZero()
    {
        _v3storage[2] = 0.0;
        _v3storage[1] = 0.0;
        _v3storage[0] = 0.0;
    }

    /// <summary>Set the values by copying them from [other].</summary>
    public void SetFrom(Vector3OfVector3 other)
    {
        double[] otherStorage = other._v3storage;
        _v3storage[2] = otherStorage[2];
        _v3storage[1] = otherStorage[1];
        _v3storage[0] = otherStorage[0];
    }

    /// <summary>Splat [arg] into all lanes of the vector.</summary>
    public void Splat(double arg)
    {
        _v3storage[2] = arg;
        _v3storage[1] = arg;
        _v3storage[0] = arg;
    }

    /// <summary>Returns a printable string</summary>
    public override string ToString()
    {
        return $"[{D.S(Storage[0])},{D.S(Storage[1])},{D.S(Storage[2])}]";
    }

    /// <summary>Check if two vectors are the same.</summary>
    public override bool Equals(object other)
    {
        return (other is Vector3OfVector3) && (_v3storage[2] == ((Vector3OfVector3)other)._v3storage[2]) && (_v3storage[1] == ((Vector3OfVector3)other)._v3storage[1]) && (_v3storage[0] == ((Vector3OfVector3)other)._v3storage[0]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_v3storage));
    }

    /// <summary>Negate</summary>
    public static Vector3OfVector3 operator -(Vector3OfVector3 a) => a.OpNegate();
    public Vector3OfVector3 OpNegate()
    {
        var o8_ = Clone();
        o8_.Negate();
        return o8_;
    }

    /// <summary>Subtract two vectors.</summary>
    public static Vector3OfVector3 operator -(Vector3OfVector3 a, Vector3OfVector3 b) => a.OpSubtract(b);
    public Vector3OfVector3 OpSubtract(Vector3OfVector3 other)
    {
        var o9_ = Clone();
        o9_.Sub(other);
        return o9_;
    }

    /// <summary>Add two vectors.</summary>
    public static Vector3OfVector3 operator +(Vector3OfVector3 a, Vector3OfVector3 b) => a.OpAdd(b);
    public Vector3OfVector3 OpAdd(Vector3OfVector3 other)
    {
        var o10_ = Clone();
        o10_.Add(other);
        return o10_;
    }

    /// <summary>Scale.</summary>
    public static Vector3OfVector3 operator /(Vector3OfVector3 a, double b) => a.OpDivide(b);
    public Vector3OfVector3 OpDivide(double scale)
    {
        return Scaled(1.0 / scale);
    }

    /// <summary>Scale by [scale].</summary>
    public static Vector3OfVector3 operator *(Vector3OfVector3 a, double b) => a.OpMultiply(b);
    public Vector3OfVector3 OpMultiply(double scale)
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
                _v3storage[0] *= l;
                _v3storage[1] *= l;
                _v3storage[2] *= l;
            }
        }
    }

    /// <summary>The squared length of the vector.</summary>
    public double Length2
    {
        get
        {
            double sum = default;
            sum = _v3storage[2] * _v3storage[2];
            sum += _v3storage[1] * _v3storage[1];
            sum += _v3storage[0] * _v3storage[0];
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
        _v3storage[2] *= d;
        _v3storage[1] *= d;
        _v3storage[0] *= d;
        return l;
    }

    /// <summary>Normalize this. Returns length of vector before normalization.</summary>
    public double NormalizeLength()
    {
        return Normalize();
    }

    /// <summary>Normalizes copy of this.</summary>
    public Vector3OfVector3 Normalized()
    {
        var o11_ = Vector3OfVector3.Copy(this);
        o11_.Normalize();
        return o11_;
    }

    /// <summary>Normalize vector into [out].</summary>
    public Vector3OfVector3 NormalizeInto(Vector3OfVector3 @out)
    {
        var o12_ = @out;
        o12_.SetFrom(this);
        o12_.Normalize();
        return @out;
    }

    /// <summary>Distance from this to [arg]</summary>
    public double DistanceTo(Vector3OfVector3 arg)
    {
        return System.Math.Sqrt(DistanceToSquared(arg));
    }

    /// <summary>Squared distance from this to [arg]</summary>
    public double DistanceToSquared(Vector3OfVector3 arg)
    {
        double[] argStorage = arg._v3storage;
        double dz = _v3storage[2] - argStorage[2];
        double dy = _v3storage[1] - argStorage[1];
        double dx = _v3storage[0] - argStorage[0];
        return dx * dx + dy * dy + dz * dz;
    }

    /// <summary>Returns the angle between this vector and [other] in radians.</summary>
    public double AngleTo(Vector3OfVector3 other)
    {
        double[] otherStorage = other._v3storage;
        if ((_v3storage[2] == otherStorage[2]) && (_v3storage[1] == otherStorage[1]) && (_v3storage[0] == otherStorage[0]))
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
    public double AngleToSigned(Vector3OfVector3 other, Vector3OfVector3 normal)
    {
        double angle = AngleTo(other);
        var c = Cross(other);
        double d = c.Dot(normal);
        return (d < 0.0) ? -angle : angle;
    }

    /// <summary>Inner product.</summary>
    public double Dot(Vector3OfVector3 other)
    {
        double[] otherStorage = other._v3storage;
        return _v3storage[2] * otherStorage[2] + _v3storage[1] * otherStorage[1] + _v3storage[0] * otherStorage[0];
    }

    /// <summary>
    /// Transforms this into the product of this as a row vector, postmultiplied
    /// by matrix, [arg].
    ///
    /// If [arg] is a rotation matrix, this is a computational shortcut for
    /// applying, the inverse of the transformation.
    /// </summary>
    public void Postmultiply(Matrix3OfMatrix3 arg)
    {
        double[] argStorage = arg._m3storage;
        double v2 = _v3storage[2];
        double v1 = _v3storage[1];
        double v0 = _v3storage[0];
        _v3storage[2] = v0 * argStorage[6] + v1 * argStorage[7] + v2 * argStorage[8];
        _v3storage[1] = v0 * argStorage[3] + v1 * argStorage[4] + v2 * argStorage[5];
        _v3storage[0] = v0 * argStorage[0] + v1 * argStorage[1] + v2 * argStorage[2];
    }

    /// <summary>Cross product.</summary>
    public Vector3OfVector3 Cross(Vector3OfVector3 other)
    {
        double z = _v3storage[2];
        double y = _v3storage[1];
        double x = _v3storage[0];
        double[] otherStorage = other._v3storage;
        double oz = otherStorage[2];
        double oy = otherStorage[1];
        double ox = otherStorage[0];
        return Vector3OfVector3.Create(y * oz - z * oy, z * ox - x * oz, x * oy - y * ox);
    }

    /// <summary>Cross product. Stores result in [out].</summary>
    public Vector3OfVector3 CrossInto(Vector3OfVector3 other, Vector3OfVector3 @out)
    {
        double z = _v3storage[2];
        double y = _v3storage[1];
        double x = _v3storage[0];
        double[] otherStorage = other._v3storage;
        double oz = otherStorage[2];
        double oy = otherStorage[1];
        double ox = otherStorage[0];
        double[] outStorage = @out._v3storage;
        outStorage[2] = x * oy - y * ox;
        outStorage[1] = z * ox - x * oz;
        outStorage[0] = y * oz - z * oy;
        return @out;
    }

    /// <summary>Reflect this.</summary>
    public void Reflect(Vector3OfVector3 normal)
    {
        double dotProduct = 2.0 * normal.Dot(this);
        _v3storage[2] -= normal._v3storage[2] * dotProduct;
        _v3storage[1] -= normal._v3storage[1] * dotProduct;
        _v3storage[0] -= normal._v3storage[0] * dotProduct;
    }

    /// <summary>Reflected copy of this.</summary>
    public Vector3OfVector3 Reflected(Vector3OfVector3 normal)
    {
        var o13_ = Clone();
        o13_.Reflect(normal);
        return o13_;
    }

    /// <summary>Projects this using the projection matrix [arg]</summary>
    public void ApplyProjection(Matrix4OfMatrix4 arg)
    {
        double[] argStorage = arg._m4storage;
        double z = _v3storage[2];
        double y = _v3storage[1];
        double x = _v3storage[0];
        double d = 1.0 / (argStorage[15] + argStorage[11] * z + argStorage[7] * y + argStorage[3] * x);
        _v3storage[0] = (argStorage[12] + argStorage[8] * z + argStorage[4] * y + argStorage[0] * x) * d;
        _v3storage[1] = (argStorage[13] + argStorage[9] * z + argStorage[5] * y + argStorage[1] * x) * d;
        _v3storage[2] = (argStorage[14] + argStorage[10] * z + argStorage[6] * y + argStorage[2] * x) * d;
    }

    /// <summary>Applies a rotation specified by [axis] and [angle].</summary>
    public void ApplyAxisAngle(Vector3OfVector3 axis, double angle)
    {
        ApplyQuaternion(QuaternionOfQuaternion.AxisAngle(axis, angle));
    }

    /// <summary>Applies a quaternion transform.</summary>
    public void ApplyQuaternion(QuaternionOfQuaternion arg)
    {
        double[] argStorage = arg._qStorage;
        double v2 = _v3storage[2];
        double v1 = _v3storage[1];
        double v0 = _v3storage[0];
        double qw = argStorage[3];
        double qz = argStorage[2];
        double qy = argStorage[1];
        double qx = argStorage[0];
        double ix = qw * v0 + qy * v2 - qz * v1;
        double iy = qw * v1 + qz * v0 - qx * v2;
        double iz = qw * v2 + qx * v1 - qy * v0;
        double iw = (-qx) * v0 - qy * v1 - qz * v2;
        _v3storage[2] = iz * qw + iw * (-qz) + ix * (-qy) - iy * (-qx);
        _v3storage[1] = iy * qw + iw * (-qy) + iz * (-qx) - ix * (-qz);
        _v3storage[0] = ix * qw + iw * (-qx) + iy * (-qz) - iz * (-qy);
    }

    /// <summary>Multiplies this by [arg].</summary>
    public void ApplyMatrix3(Matrix3OfMatrix3 arg)
    {
        double[] argStorage = arg._m3storage;
        double v2 = _v3storage[2];
        double v1 = _v3storage[1];
        double v0 = _v3storage[0];
        _v3storage[2] = argStorage[2] * v0 + argStorage[5] * v1 + argStorage[8] * v2;
        _v3storage[1] = argStorage[1] * v0 + argStorage[4] * v1 + argStorage[7] * v2;
        _v3storage[0] = argStorage[0] * v0 + argStorage[3] * v1 + argStorage[6] * v2;
    }

    /// <summary>
    /// Multiplies this by a 4x3 subset of [arg]. Expects [arg] to be an affine
    /// transformation matrix.
    /// </summary>
    public void ApplyMatrix4(Matrix4OfMatrix4 arg)
    {
        double[] argStorage = arg._m4storage;
        double v2 = _v3storage[2];
        double v1 = _v3storage[1];
        double v0 = _v3storage[0];
        _v3storage[2] = argStorage[2] * v0 + argStorage[6] * v1 + argStorage[10] * v2 + argStorage[14];
        _v3storage[1] = argStorage[1] * v0 + argStorage[5] * v1 + argStorage[9] * v2 + argStorage[13];
        _v3storage[0] = argStorage[0] * v0 + argStorage[4] * v1 + argStorage[8] * v2 + argStorage[12];
    }

    /// <summary>Relative error between this and [correct]</summary>
    public double RelativeError(Vector3OfVector3 correct)
    {
        return AbsoluteError(correct) / correct.Length;
    }

    /// <summary>Absolute error between this and [correct]</summary>
    public double AbsoluteError(Vector3OfVector3 correct)
    {
        double zDiff = _v3storage[2] - correct._v3storage[2];
        double yDiff = _v3storage[1] - correct._v3storage[1];
        double xDiff = _v3storage[0] - correct._v3storage[0];
        return System.Math.Sqrt(xDiff * xDiff + yDiff * yDiff + zDiff * zDiff);
    }

    /// <summary>True if any component is infinite.</summary>
    public bool IsInfinite
    {
        get => double.IsInfinity(_v3storage[2]) || double.IsInfinity(_v3storage[1]) || double.IsInfinity(_v3storage[0]);
    }

    /// <summary>True if any component is NaN.</summary>
    public bool IsNaN
    {
        get => double.IsNaN(_v3storage[2]) || double.IsNaN(_v3storage[1]) || double.IsNaN(_v3storage[0]);
    }

    /// <summary>Add [arg] to this.</summary>
    public void Add(Vector3OfVector3 arg)
    {
        double[] argStorage = arg._v3storage;
        _v3storage[2] += argStorage[2];
        _v3storage[1] += argStorage[1];
        _v3storage[0] += argStorage[0];
    }

    /// <summary>Add [arg] scaled by [factor] to this.</summary>
    public void AddScaled(Vector3OfVector3 arg, double factor)
    {
        double[] argStorage = arg._v3storage;
        _v3storage[2] += argStorage[2] * factor;
        _v3storage[1] += argStorage[1] * factor;
        _v3storage[0] += argStorage[0] * factor;
    }

    /// <summary>Subtract [arg] from this.</summary>
    public void Sub(Vector3OfVector3 arg)
    {
        double[] argStorage = arg._v3storage;
        _v3storage[2] -= argStorage[2];
        _v3storage[1] -= argStorage[1];
        _v3storage[0] -= argStorage[0];
    }

    /// <summary>Multiply entries in this with entries in [arg].</summary>
    public void Multiply(Vector3OfVector3 arg)
    {
        double[] argStorage = arg._v3storage;
        _v3storage[2] *= argStorage[2];
        _v3storage[1] *= argStorage[1];
        _v3storage[0] *= argStorage[0];
    }

    /// <summary>Divide entries in this with entries in [arg].</summary>
    public void Divide(Vector3OfVector3 arg)
    {
        double[] argStorage = arg._v3storage;
        _v3storage[2] /= argStorage[2];
        _v3storage[1] /= argStorage[1];
        _v3storage[0] /= argStorage[0];
    }

    /// <summary>Scale this.</summary>
    public void Scale(double arg)
    {
        _v3storage[2] *= arg;
        _v3storage[1] *= arg;
        _v3storage[0] *= arg;
    }

    /// <summary>Create a copy of this and scale it by [arg].</summary>
    public Vector3OfVector3 Scaled(double arg)
    {
        var o14_ = Clone();
        o14_.Scale(arg);
        return o14_;
    }

    /// <summary>Negate this.</summary>
    public void Negate()
    {
        _v3storage[2] = -_v3storage[2];
        _v3storage[1] = -_v3storage[1];
        _v3storage[0] = -_v3storage[0];
    }

    /// <summary>Absolute value.</summary>
    public void Absolute()
    {
        _v3storage[2] = System.Math.Abs(_v3storage[2]);
        _v3storage[1] = System.Math.Abs(_v3storage[1]);
        _v3storage[0] = System.Math.Abs(_v3storage[0]);
    }

    /// <summary>Clamp each entry `n` in this in the range `[min[n]]-[max[n]]`.</summary>
    public void Clamp(Vector3OfVector3 min, Vector3OfVector3 max)
    {
        double[] minStorage = min.Storage;
        double[] maxStorage = max.Storage;
        _v3storage[2] = D.Clamp((double)_v3storage[2], minStorage[2], maxStorage[2]);
        _v3storage[1] = D.Clamp((double)_v3storage[1], minStorage[1], maxStorage[1]);
        _v3storage[0] = D.Clamp((double)_v3storage[0], minStorage[0], maxStorage[0]);
    }

    /// <summary>Clamp entries in this in the range [min]-[max].</summary>
    public void ClampScalar(double min, double max)
    {
        _v3storage[2] = D.Clamp((double)_v3storage[2], min, max);
        _v3storage[1] = D.Clamp((double)_v3storage[1], min, max);
        _v3storage[0] = D.Clamp((double)_v3storage[0], min, max);
    }

    /// <summary>Floor entries in this.</summary>
    public void Floor()
    {
        _v3storage[2] = System.Math.Floor((double)_v3storage[2]);
        _v3storage[1] = System.Math.Floor((double)_v3storage[1]);
        _v3storage[0] = System.Math.Floor((double)_v3storage[0]);
    }

    /// <summary>Ceil entries in this.</summary>
    public void Ceil()
    {
        _v3storage[2] = System.Math.Ceiling((double)_v3storage[2]);
        _v3storage[1] = System.Math.Ceiling((double)_v3storage[1]);
        _v3storage[0] = System.Math.Ceiling((double)_v3storage[0]);
    }

    /// <summary>Round entries in this.</summary>
    public void Round()
    {
        _v3storage[2] = D.RoundToDouble(_v3storage[2]);
        _v3storage[1] = D.RoundToDouble(_v3storage[1]);
        _v3storage[0] = D.RoundToDouble(_v3storage[0]);
    }

    /// <summary>Round entries in this towards zero.</summary>
    public void RoundToZero()
    {
        _v3storage[2] = (_v3storage[2] < 0.0) ? System.Math.Ceiling((double)_v3storage[2]) : System.Math.Floor((double)_v3storage[2]);
        _v3storage[1] = (_v3storage[1] < 0.0) ? System.Math.Ceiling((double)_v3storage[1]) : System.Math.Floor((double)_v3storage[1]);
        _v3storage[0] = (_v3storage[0] < 0.0) ? System.Math.Ceiling((double)_v3storage[0]) : System.Math.Floor((double)_v3storage[0]);
    }

    /// <summary>Clone of this.</summary>
    public Vector3OfVector3 Clone()
    {
        return Vector3OfVector3.Copy(this);
    }

    /// <summary>Copy this into [arg].</summary>
    public Vector3OfVector3 CopyInto(Vector3OfVector3 arg)
    {
        double[] argStorage = arg._v3storage;
        argStorage[2] = _v3storage[2];
        argStorage[1] = _v3storage[1];
        argStorage[0] = _v3storage[0];
        return arg;
    }

    /// <summary>Copies this into [array] starting at [offset].</summary>
    public void CopyIntoArray(DartList<double> array, long offset = 0)
    {
        array[offset + 2] = _v3storage[2];
        array[offset + 1] = _v3storage[1];
        array[offset + 0] = _v3storage[0];
    }

    /// <summary>Copies elements from [array] into this starting at [offset].</summary>
    public void CopyFromArray(DartList<double> array, long offset = 0)
    {
        _v3storage[2] = array[offset + 2];
        _v3storage[1] = array[offset + 1];
        _v3storage[0] = array[offset + 0];
    }

    public Vector2OfVector2 Xx
    {
        get => Vector2OfVector2.Create(_v3storage[0], _v3storage[0]);
    }

    public Vector2OfVector2 Xy
    {
        get => Vector2OfVector2.Create(_v3storage[0], _v3storage[1]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v3storage[1] = argStorage[1];
            _v3storage[0] = argStorage[0];
        }
    }

    public Vector2OfVector2 Xz
    {
        get => Vector2OfVector2.Create(_v3storage[0], _v3storage[2]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v3storage[2] = argStorage[1];
            _v3storage[0] = argStorage[0];
        }
    }

    public Vector2OfVector2 Yx
    {
        get => Vector2OfVector2.Create(_v3storage[1], _v3storage[0]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v3storage[1] = argStorage[0];
            _v3storage[0] = argStorage[1];
        }
    }

    public Vector2OfVector2 Yy
    {
        get => Vector2OfVector2.Create(_v3storage[1], _v3storage[1]);
    }

    public Vector2OfVector2 Yz
    {
        get => Vector2OfVector2.Create(_v3storage[1], _v3storage[2]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v3storage[2] = argStorage[1];
            _v3storage[1] = argStorage[0];
        }
    }

    public Vector2OfVector2 Zx
    {
        get => Vector2OfVector2.Create(_v3storage[2], _v3storage[0]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v3storage[2] = argStorage[0];
            _v3storage[0] = argStorage[1];
        }
    }

    public Vector2OfVector2 Zy
    {
        get => Vector2OfVector2.Create(_v3storage[2], _v3storage[1]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v3storage[2] = argStorage[0];
            _v3storage[1] = argStorage[1];
        }
    }

    public Vector2OfVector2 Zz
    {
        get => Vector2OfVector2.Create(_v3storage[2], _v3storage[2]);
    }

    public Vector3OfVector3 Xxx
    {
        get => Vector3OfVector3.Create(_v3storage[0], _v3storage[0], _v3storage[0]);
    }

    public Vector3OfVector3 Xxy
    {
        get => Vector3OfVector3.Create(_v3storage[0], _v3storage[0], _v3storage[1]);
    }

    public Vector3OfVector3 Xxz
    {
        get => Vector3OfVector3.Create(_v3storage[0], _v3storage[0], _v3storage[2]);
    }

    public Vector3OfVector3 Xyx
    {
        get => Vector3OfVector3.Create(_v3storage[0], _v3storage[1], _v3storage[0]);
    }

    public Vector3OfVector3 Xyy
    {
        get => Vector3OfVector3.Create(_v3storage[0], _v3storage[1], _v3storage[1]);
    }

    public Vector3OfVector3 Xyz
    {
        get => Vector3OfVector3.Create(_v3storage[0], _v3storage[1], _v3storage[2]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v3storage[2] = argStorage[2];
            _v3storage[1] = argStorage[1];
            _v3storage[0] = argStorage[0];
        }
    }

    public Vector3OfVector3 Xzx
    {
        get => Vector3OfVector3.Create(_v3storage[0], _v3storage[2], _v3storage[0]);
    }

    public Vector3OfVector3 Xzy
    {
        get => Vector3OfVector3.Create(_v3storage[0], _v3storage[2], _v3storage[1]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v3storage[0] = argStorage[0];
            _v3storage[2] = argStorage[1];
            _v3storage[1] = argStorage[2];
        }
    }

    public Vector3OfVector3 Xzz
    {
        get => Vector3OfVector3.Create(_v3storage[0], _v3storage[2], _v3storage[2]);
    }

    public Vector3OfVector3 Yxx
    {
        get => Vector3OfVector3.Create(_v3storage[1], _v3storage[0], _v3storage[0]);
    }

    public Vector3OfVector3 Yxy
    {
        get => Vector3OfVector3.Create(_v3storage[1], _v3storage[0], _v3storage[1]);
    }

    public Vector3OfVector3 Yxz
    {
        get => Vector3OfVector3.Create(_v3storage[1], _v3storage[0], _v3storage[2]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v3storage[2] = argStorage[2];
            _v3storage[1] = argStorage[0];
            _v3storage[0] = argStorage[1];
        }
    }

    public Vector3OfVector3 Yyx
    {
        get => Vector3OfVector3.Create(_v3storage[1], _v3storage[1], _v3storage[0]);
    }

    public Vector3OfVector3 Yyy
    {
        get => Vector3OfVector3.Create(_v3storage[1], _v3storage[1], _v3storage[1]);
    }

    public Vector3OfVector3 Yyz
    {
        get => Vector3OfVector3.Create(_v3storage[1], _v3storage[1], _v3storage[2]);
    }

    public Vector3OfVector3 Yzx
    {
        get => Vector3OfVector3.Create(_v3storage[1], _v3storage[2], _v3storage[0]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v3storage[2] = argStorage[1];
            _v3storage[1] = argStorage[0];
            _v3storage[0] = argStorage[2];
        }
    }

    public Vector3OfVector3 Yzy
    {
        get => Vector3OfVector3.Create(_v3storage[1], _v3storage[2], _v3storage[1]);
    }

    public Vector3OfVector3 Yzz
    {
        get => Vector3OfVector3.Create(_v3storage[1], _v3storage[2], _v3storage[2]);
    }

    public Vector3OfVector3 Zxx
    {
        get => Vector3OfVector3.Create(_v3storage[2], _v3storage[0], _v3storage[0]);
    }

    public Vector3OfVector3 Zxy
    {
        get => Vector3OfVector3.Create(_v3storage[2], _v3storage[0], _v3storage[1]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v3storage[2] = argStorage[0];
            _v3storage[0] = argStorage[1];
            _v3storage[1] = argStorage[2];
        }
    }

    public Vector3OfVector3 Zxz
    {
        get => Vector3OfVector3.Create(_v3storage[2], _v3storage[0], _v3storage[2]);
    }

    public Vector3OfVector3 Zyx
    {
        get => Vector3OfVector3.Create(_v3storage[2], _v3storage[1], _v3storage[0]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v3storage[2] = argStorage[0];
            _v3storage[1] = argStorage[1];
            _v3storage[0] = argStorage[2];
        }
    }

    public Vector3OfVector3 Zyy
    {
        get => Vector3OfVector3.Create(_v3storage[2], _v3storage[1], _v3storage[1]);
    }

    public Vector3OfVector3 Zyz
    {
        get => Vector3OfVector3.Create(_v3storage[2], _v3storage[1], _v3storage[2]);
    }

    public Vector3OfVector3 Zzx
    {
        get => Vector3OfVector3.Create(_v3storage[2], _v3storage[2], _v3storage[0]);
    }

    public Vector3OfVector3 Zzy
    {
        get => Vector3OfVector3.Create(_v3storage[2], _v3storage[2], _v3storage[1]);
    }

    public Vector3OfVector3 Zzz
    {
        get => Vector3OfVector3.Create(_v3storage[2], _v3storage[2], _v3storage[2]);
    }

    public Vector4OfVector4 Xxxx
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[0], _v3storage[0], _v3storage[0]);
    }

    public Vector4OfVector4 Xxxy
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[0], _v3storage[0], _v3storage[1]);
    }

    public Vector4OfVector4 Xxxz
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[0], _v3storage[0], _v3storage[2]);
    }

    public Vector4OfVector4 Xxyx
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[0], _v3storage[1], _v3storage[0]);
    }

    public Vector4OfVector4 Xxyy
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[0], _v3storage[1], _v3storage[1]);
    }

    public Vector4OfVector4 Xxyz
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[0], _v3storage[1], _v3storage[2]);
    }

    public Vector4OfVector4 Xxzx
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[0], _v3storage[2], _v3storage[0]);
    }

    public Vector4OfVector4 Xxzy
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[0], _v3storage[2], _v3storage[1]);
    }

    public Vector4OfVector4 Xxzz
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[0], _v3storage[2], _v3storage[2]);
    }

    public Vector4OfVector4 Xyxx
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[1], _v3storage[0], _v3storage[0]);
    }

    public Vector4OfVector4 Xyxy
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[1], _v3storage[0], _v3storage[1]);
    }

    public Vector4OfVector4 Xyxz
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[1], _v3storage[0], _v3storage[2]);
    }

    public Vector4OfVector4 Xyyx
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[1], _v3storage[1], _v3storage[0]);
    }

    public Vector4OfVector4 Xyyy
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[1], _v3storage[1], _v3storage[1]);
    }

    public Vector4OfVector4 Xyyz
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[1], _v3storage[1], _v3storage[2]);
    }

    public Vector4OfVector4 Xyzx
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[1], _v3storage[2], _v3storage[0]);
    }

    public Vector4OfVector4 Xyzy
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[1], _v3storage[2], _v3storage[1]);
    }

    public Vector4OfVector4 Xyzz
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[1], _v3storage[2], _v3storage[2]);
    }

    public Vector4OfVector4 Xzxx
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[2], _v3storage[0], _v3storage[0]);
    }

    public Vector4OfVector4 Xzxy
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[2], _v3storage[0], _v3storage[1]);
    }

    public Vector4OfVector4 Xzxz
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[2], _v3storage[0], _v3storage[2]);
    }

    public Vector4OfVector4 Xzyx
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[2], _v3storage[1], _v3storage[0]);
    }

    public Vector4OfVector4 Xzyy
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[2], _v3storage[1], _v3storage[1]);
    }

    public Vector4OfVector4 Xzyz
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[2], _v3storage[1], _v3storage[2]);
    }

    public Vector4OfVector4 Xzzx
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[2], _v3storage[2], _v3storage[0]);
    }

    public Vector4OfVector4 Xzzy
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[2], _v3storage[2], _v3storage[1]);
    }

    public Vector4OfVector4 Xzzz
    {
        get => Vector4OfVector4.Create(_v3storage[0], _v3storage[2], _v3storage[2], _v3storage[2]);
    }

    public Vector4OfVector4 Yxxx
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[0], _v3storage[0], _v3storage[0]);
    }

    public Vector4OfVector4 Yxxy
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[0], _v3storage[0], _v3storage[1]);
    }

    public Vector4OfVector4 Yxxz
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[0], _v3storage[0], _v3storage[2]);
    }

    public Vector4OfVector4 Yxyx
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[0], _v3storage[1], _v3storage[0]);
    }

    public Vector4OfVector4 Yxyy
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[0], _v3storage[1], _v3storage[1]);
    }

    public Vector4OfVector4 Yxyz
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[0], _v3storage[1], _v3storage[2]);
    }

    public Vector4OfVector4 Yxzx
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[0], _v3storage[2], _v3storage[0]);
    }

    public Vector4OfVector4 Yxzy
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[0], _v3storage[2], _v3storage[1]);
    }

    public Vector4OfVector4 Yxzz
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[0], _v3storage[2], _v3storage[2]);
    }

    public Vector4OfVector4 Yyxx
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[1], _v3storage[0], _v3storage[0]);
    }

    public Vector4OfVector4 Yyxy
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[1], _v3storage[0], _v3storage[1]);
    }

    public Vector4OfVector4 Yyxz
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[1], _v3storage[0], _v3storage[2]);
    }

    public Vector4OfVector4 Yyyx
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[1], _v3storage[1], _v3storage[0]);
    }

    public Vector4OfVector4 Yyyy
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[1], _v3storage[1], _v3storage[1]);
    }

    public Vector4OfVector4 Yyyz
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[1], _v3storage[1], _v3storage[2]);
    }

    public Vector4OfVector4 Yyzx
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[1], _v3storage[2], _v3storage[0]);
    }

    public Vector4OfVector4 Yyzy
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[1], _v3storage[2], _v3storage[1]);
    }

    public Vector4OfVector4 Yyzz
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[1], _v3storage[2], _v3storage[2]);
    }

    public Vector4OfVector4 Yzxx
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[2], _v3storage[0], _v3storage[0]);
    }

    public Vector4OfVector4 Yzxy
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[2], _v3storage[0], _v3storage[1]);
    }

    public Vector4OfVector4 Yzxz
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[2], _v3storage[0], _v3storage[2]);
    }

    public Vector4OfVector4 Yzyx
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[2], _v3storage[1], _v3storage[0]);
    }

    public Vector4OfVector4 Yzyy
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[2], _v3storage[1], _v3storage[1]);
    }

    public Vector4OfVector4 Yzyz
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[2], _v3storage[1], _v3storage[2]);
    }

    public Vector4OfVector4 Yzzx
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[2], _v3storage[2], _v3storage[0]);
    }

    public Vector4OfVector4 Yzzy
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[2], _v3storage[2], _v3storage[1]);
    }

    public Vector4OfVector4 Yzzz
    {
        get => Vector4OfVector4.Create(_v3storage[1], _v3storage[2], _v3storage[2], _v3storage[2]);
    }

    public Vector4OfVector4 Zxxx
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[0], _v3storage[0], _v3storage[0]);
    }

    public Vector4OfVector4 Zxxy
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[0], _v3storage[0], _v3storage[1]);
    }

    public Vector4OfVector4 Zxxz
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[0], _v3storage[0], _v3storage[2]);
    }

    public Vector4OfVector4 Zxyx
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[0], _v3storage[1], _v3storage[0]);
    }

    public Vector4OfVector4 Zxyy
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[0], _v3storage[1], _v3storage[1]);
    }

    public Vector4OfVector4 Zxyz
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[0], _v3storage[1], _v3storage[2]);
    }

    public Vector4OfVector4 Zxzx
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[0], _v3storage[2], _v3storage[0]);
    }

    public Vector4OfVector4 Zxzy
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[0], _v3storage[2], _v3storage[1]);
    }

    public Vector4OfVector4 Zxzz
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[0], _v3storage[2], _v3storage[2]);
    }

    public Vector4OfVector4 Zyxx
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[1], _v3storage[0], _v3storage[0]);
    }

    public Vector4OfVector4 Zyxy
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[1], _v3storage[0], _v3storage[1]);
    }

    public Vector4OfVector4 Zyxz
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[1], _v3storage[0], _v3storage[2]);
    }

    public Vector4OfVector4 Zyyx
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[1], _v3storage[1], _v3storage[0]);
    }

    public Vector4OfVector4 Zyyy
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[1], _v3storage[1], _v3storage[1]);
    }

    public Vector4OfVector4 Zyyz
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[1], _v3storage[1], _v3storage[2]);
    }

    public Vector4OfVector4 Zyzx
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[1], _v3storage[2], _v3storage[0]);
    }

    public Vector4OfVector4 Zyzy
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[1], _v3storage[2], _v3storage[1]);
    }

    public Vector4OfVector4 Zyzz
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[1], _v3storage[2], _v3storage[2]);
    }

    public Vector4OfVector4 Zzxx
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[2], _v3storage[0], _v3storage[0]);
    }

    public Vector4OfVector4 Zzxy
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[2], _v3storage[0], _v3storage[1]);
    }

    public Vector4OfVector4 Zzxz
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[2], _v3storage[0], _v3storage[2]);
    }

    public Vector4OfVector4 Zzyx
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[2], _v3storage[1], _v3storage[0]);
    }

    public Vector4OfVector4 Zzyy
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[2], _v3storage[1], _v3storage[1]);
    }

    public Vector4OfVector4 Zzyz
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[2], _v3storage[1], _v3storage[2]);
    }

    public Vector4OfVector4 Zzzx
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[2], _v3storage[2], _v3storage[0]);
    }

    public Vector4OfVector4 Zzzy
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[2], _v3storage[2], _v3storage[1]);
    }

    public Vector4OfVector4 Zzzz
    {
        get => Vector4OfVector4.Create(_v3storage[2], _v3storage[2], _v3storage[2], _v3storage[2]);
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
        get => _v3storage[0];
        set
        {
            _v3storage[0] = @value;
        }
    }

    public double Y
    {
        get => _v3storage[1];
        set
        {
            _v3storage[1] = @value;
        }
    }

    public double Z
    {
        get => _v3storage[2];
        set
        {
            _v3storage[2] = @value;
        }
    }

    public Vector2OfVector2 Rr
    {
        get => Xx;
    }

    public Vector2OfVector2 Rg
    {
        get => Xy;
        set
        {
            Xy = @value;
        }
    }

    public Vector2OfVector2 Rb
    {
        get => Xz;
        set
        {
            Xz = @value;
        }
    }

    public Vector2OfVector2 Gr
    {
        get => Yx;
        set
        {
            Yx = @value;
        }
    }

    public Vector2OfVector2 Gg
    {
        get => Yy;
    }

    public Vector2OfVector2 Gb
    {
        get => Yz;
        set
        {
            Yz = @value;
        }
    }

    public Vector2OfVector2 Br
    {
        get => Zx;
        set
        {
            Zx = @value;
        }
    }

    public Vector2OfVector2 Bg
    {
        get => Zy;
        set
        {
            Zy = @value;
        }
    }

    public Vector2OfVector2 Bb
    {
        get => Zz;
    }

    public Vector3OfVector3 Rrr
    {
        get => Xxx;
    }

    public Vector3OfVector3 Rrg
    {
        get => Xxy;
    }

    public Vector3OfVector3 Rrb
    {
        get => Xxz;
    }

    public Vector3OfVector3 Rgr
    {
        get => Xzx;
    }

    public Vector3OfVector3 Rgg
    {
        get => Xyy;
    }

    public Vector3OfVector3 Rgb
    {
        get => Xyz;
        set
        {
            Xyz = @value;
        }
    }

    public Vector3OfVector3 Rbr
    {
        get => Xzx;
    }

    public Vector3OfVector3 Rbg
    {
        get => Xzy;
        set
        {
            Xzy = @value;
        }
    }

    public Vector3OfVector3 Rbb
    {
        get => Xzz;
    }

    public Vector3OfVector3 Grr
    {
        get => Yxx;
    }

    public Vector3OfVector3 Grg
    {
        get => Yxy;
    }

    public Vector3OfVector3 Grb
    {
        get => Yxz;
        set
        {
            Yxz = @value;
        }
    }

    public Vector3OfVector3 Ggr
    {
        get => Yyx;
    }

    public Vector3OfVector3 Ggg
    {
        get => Yyy;
    }

    public Vector3OfVector3 Ggb
    {
        get => Yyz;
    }

    public Vector3OfVector3 Gbr
    {
        get => Yxz;
        set
        {
            Yzx = @value;
        }
    }

    public Vector3OfVector3 Gbg
    {
        get => Yzy;
    }

    public Vector3OfVector3 Gbb
    {
        get => Yzz;
    }

    public Vector3OfVector3 Brr
    {
        get => Zxx;
    }

    public Vector3OfVector3 Brg
    {
        get => Zxy;
        set
        {
            Zxy = @value;
        }
    }

    public Vector3OfVector3 Brb
    {
        get => Zxz;
    }

    public Vector3OfVector3 Bgr
    {
        get => Zyx;
        set
        {
            Zyx = @value;
        }
    }

    public Vector3OfVector3 Bgg
    {
        get => Zyy;
    }

    public Vector3OfVector3 Bgb
    {
        get => Zyz;
    }

    public Vector3OfVector3 Bbr
    {
        get => Zzx;
    }

    public Vector3OfVector3 Bbg
    {
        get => Zzy;
    }

    public Vector3OfVector3 Bbb
    {
        get => Zzz;
    }

    public Vector4OfVector4 Rrrr
    {
        get => Xxxx;
    }

    public Vector4OfVector4 Rrrg
    {
        get => Xxxy;
    }

    public Vector4OfVector4 Rrrb
    {
        get => Xxxz;
    }

    public Vector4OfVector4 Rrgr
    {
        get => Xxyx;
    }

    public Vector4OfVector4 Rrgg
    {
        get => Xxyy;
    }

    public Vector4OfVector4 Rrgb
    {
        get => Xxyz;
    }

    public Vector4OfVector4 Rrbr
    {
        get => Xxzx;
    }

    public Vector4OfVector4 Rrbg
    {
        get => Xxzy;
    }

    public Vector4OfVector4 Rrbb
    {
        get => Xxzz;
    }

    public Vector4OfVector4 Rgrr
    {
        get => Xyxx;
    }

    public Vector4OfVector4 Rgrg
    {
        get => Xyxy;
    }

    public Vector4OfVector4 Rgrb
    {
        get => Xyxz;
    }

    public Vector4OfVector4 Rggr
    {
        get => Xyyx;
    }

    public Vector4OfVector4 Rggg
    {
        get => Xyyy;
    }

    public Vector4OfVector4 Rggb
    {
        get => Xyyz;
    }

    public Vector4OfVector4 Rgbr
    {
        get => Xyzx;
    }

    public Vector4OfVector4 Rgbg
    {
        get => Xyzy;
    }

    public Vector4OfVector4 Rgbb
    {
        get => Xyzz;
    }

    public Vector4OfVector4 Rbrr
    {
        get => Xzxx;
    }

    public Vector4OfVector4 Rbrg
    {
        get => Xzxy;
    }

    public Vector4OfVector4 Rbrb
    {
        get => Xzxz;
    }

    public Vector4OfVector4 Rbgr
    {
        get => Xzyx;
    }

    public Vector4OfVector4 Rbgg
    {
        get => Xzyy;
    }

    public Vector4OfVector4 Rbgb
    {
        get => Xzyz;
    }

    public Vector4OfVector4 Rbbr
    {
        get => Xzzx;
    }

    public Vector4OfVector4 Rbbg
    {
        get => Xzzy;
    }

    public Vector4OfVector4 Rbbb
    {
        get => Xzzz;
    }

    public Vector4OfVector4 Grrr
    {
        get => Yxxx;
    }

    public Vector4OfVector4 Grrg
    {
        get => Yxxy;
    }

    public Vector4OfVector4 Grrb
    {
        get => Yxxz;
    }

    public Vector4OfVector4 Grgr
    {
        get => Yxyx;
    }

    public Vector4OfVector4 Grgg
    {
        get => Yxyy;
    }

    public Vector4OfVector4 Grgb
    {
        get => Yxyz;
    }

    public Vector4OfVector4 Grbr
    {
        get => Yxzx;
    }

    public Vector4OfVector4 Grbg
    {
        get => Yxzy;
    }

    public Vector4OfVector4 Grbb
    {
        get => Yxzz;
    }

    public Vector4OfVector4 Ggrr
    {
        get => Yyxx;
    }

    public Vector4OfVector4 Ggrg
    {
        get => Yyxy;
    }

    public Vector4OfVector4 Ggrb
    {
        get => Yyxz;
    }

    public Vector4OfVector4 Gggr
    {
        get => Yyyx;
    }

    public Vector4OfVector4 Gggg
    {
        get => Yyyy;
    }

    public Vector4OfVector4 Gggb
    {
        get => Yyyz;
    }

    public Vector4OfVector4 Ggbr
    {
        get => Yyzx;
    }

    public Vector4OfVector4 Ggbg
    {
        get => Yyzy;
    }

    public Vector4OfVector4 Ggbb
    {
        get => Yyzz;
    }

    public Vector4OfVector4 Gbrr
    {
        get => Yzxx;
    }

    public Vector4OfVector4 Gbrg
    {
        get => Yzxy;
    }

    public Vector4OfVector4 Gbrb
    {
        get => Yzxz;
    }

    public Vector4OfVector4 Gbgr
    {
        get => Yzyx;
    }

    public Vector4OfVector4 Gbgg
    {
        get => Yzyy;
    }

    public Vector4OfVector4 Gbgb
    {
        get => Yzyz;
    }

    public Vector4OfVector4 Gbbr
    {
        get => Yzzx;
    }

    public Vector4OfVector4 Gbbg
    {
        get => Yzzy;
    }

    public Vector4OfVector4 Gbbb
    {
        get => Yzzz;
    }

    public Vector4OfVector4 Brrr
    {
        get => Zxxx;
    }

    public Vector4OfVector4 Brrg
    {
        get => Zxxy;
    }

    public Vector4OfVector4 Brrb
    {
        get => Zxxz;
    }

    public Vector4OfVector4 Brgr
    {
        get => Zxyx;
    }

    public Vector4OfVector4 Brgg
    {
        get => Zxyy;
    }

    public Vector4OfVector4 Brgb
    {
        get => Zxyz;
    }

    public Vector4OfVector4 Brbr
    {
        get => Zxzx;
    }

    public Vector4OfVector4 Brbg
    {
        get => Zxzy;
    }

    public Vector4OfVector4 Brbb
    {
        get => Zxzz;
    }

    public Vector4OfVector4 Bgrr
    {
        get => Zyxx;
    }

    public Vector4OfVector4 Bgrg
    {
        get => Zyxy;
    }

    public Vector4OfVector4 Bgrb
    {
        get => Zyxz;
    }

    public Vector4OfVector4 Bggr
    {
        get => Zyyx;
    }

    public Vector4OfVector4 Bggg
    {
        get => Zyyy;
    }

    public Vector4OfVector4 Bggb
    {
        get => Zyyz;
    }

    public Vector4OfVector4 Bgbr
    {
        get => Zyzx;
    }

    public Vector4OfVector4 Bgbg
    {
        get => Zyzy;
    }

    public Vector4OfVector4 Bgbb
    {
        get => Zyzz;
    }

    public Vector4OfVector4 Bbrr
    {
        get => Zzxx;
    }

    public Vector4OfVector4 Bbrg
    {
        get => Zzxy;
    }

    public Vector4OfVector4 Bbrb
    {
        get => Zzxz;
    }

    public Vector4OfVector4 Bbgr
    {
        get => Zzyx;
    }

    public Vector4OfVector4 Bbgg
    {
        get => Zzyy;
    }

    public Vector4OfVector4 Bbgb
    {
        get => Zzyz;
    }

    public Vector4OfVector4 Bbbr
    {
        get => Zzzx;
    }

    public Vector4OfVector4 Bbbg
    {
        get => Zzzy;
    }

    public Vector4OfVector4 Bbbb
    {
        get => Zzzz;
    }

    public Vector2OfVector2 Ss
    {
        get => Xx;
    }

    public Vector2OfVector2 St
    {
        get => Xy;
        set
        {
            Xy = @value;
        }
    }

    public Vector2OfVector2 Sp
    {
        get => Xz;
        set
        {
            Xz = @value;
        }
    }

    public Vector2OfVector2 Ts
    {
        get => Yx;
        set
        {
            Yx = @value;
        }
    }

    public Vector2OfVector2 Tt
    {
        get => Yy;
    }

    public Vector2OfVector2 Tp
    {
        get => Yz;
        set
        {
            Yz = @value;
        }
    }

    public Vector2OfVector2 Ps
    {
        get => Zx;
        set
        {
            Zx = @value;
        }
    }

    public Vector2OfVector2 Pt
    {
        get => Zy;
        set
        {
            Zy = @value;
        }
    }

    public Vector2OfVector2 Pp
    {
        get => Zz;
    }

    public Vector3OfVector3 Sss
    {
        get => Xxx;
    }

    public Vector3OfVector3 Sst
    {
        get => Xxy;
    }

    public Vector3OfVector3 Ssp
    {
        get => Xxz;
    }

    public Vector3OfVector3 Sts
    {
        get => Xyx;
    }

    public Vector3OfVector3 Stt
    {
        get => Xyy;
    }

    public Vector3OfVector3 Stp
    {
        get => Xyz;
        set
        {
            Xyz = @value;
        }
    }

    public Vector3OfVector3 Sps
    {
        get => Xzx;
    }

    public Vector3OfVector3 Spt
    {
        get => Xzy;
        set
        {
            Xzy = @value;
        }
    }

    public Vector3OfVector3 Spp
    {
        get => Xzz;
    }

    public Vector3OfVector3 Tss
    {
        get => Yxx;
    }

    public Vector3OfVector3 Tst
    {
        get => Yxy;
    }

    public Vector3OfVector3 Tsp
    {
        get => Yxz;
        set
        {
            Yxz = @value;
        }
    }

    public Vector3OfVector3 Tts
    {
        get => Yyx;
    }

    public Vector3OfVector3 Ttt
    {
        get => Yyy;
    }

    public Vector3OfVector3 Ttp
    {
        get => Yyz;
    }

    public Vector3OfVector3 Tps
    {
        get => Yzx;
        set
        {
            Yzx = @value;
        }
    }

    public Vector3OfVector3 Tpt
    {
        get => Yzy;
    }

    public Vector3OfVector3 Tpp
    {
        get => Yzz;
    }

    public Vector3OfVector3 Pss
    {
        get => Zxx;
    }

    public Vector3OfVector3 Pst
    {
        get => Zxy;
        set
        {
            Zxy = @value;
        }
    }

    public Vector3OfVector3 Psp
    {
        get => Zxz;
    }

    public Vector3OfVector3 Pts
    {
        get => Zyx;
        set
        {
            Zyx = @value;
        }
    }

    public Vector3OfVector3 Ptt
    {
        get => Zyy;
    }

    public Vector3OfVector3 Ptp
    {
        get => Zyz;
    }

    public Vector3OfVector3 Pps
    {
        get => Zzx;
    }

    public Vector3OfVector3 Ppt
    {
        get => Zzy;
    }

    public Vector3OfVector3 Ppp
    {
        get => Zzz;
    }

    public Vector4OfVector4 Ssss
    {
        get => Xxxx;
    }

    public Vector4OfVector4 Ssst
    {
        get => Xxxy;
    }

    public Vector4OfVector4 Sssp
    {
        get => Xxxz;
    }

    public Vector4OfVector4 Ssts
    {
        get => Xxyx;
    }

    public Vector4OfVector4 Sstt
    {
        get => Xxyy;
    }

    public Vector4OfVector4 Sstp
    {
        get => Xxyz;
    }

    public Vector4OfVector4 Ssps
    {
        get => Xxzx;
    }

    public Vector4OfVector4 Sspt
    {
        get => Xxzy;
    }

    public Vector4OfVector4 Sspp
    {
        get => Xxzz;
    }

    public Vector4OfVector4 Stss
    {
        get => Xyxx;
    }

    public Vector4OfVector4 Stst
    {
        get => Xyxy;
    }

    public Vector4OfVector4 Stsp
    {
        get => Xyxz;
    }

    public Vector4OfVector4 Stts
    {
        get => Xyyx;
    }

    public Vector4OfVector4 Sttt
    {
        get => Xyyy;
    }

    public Vector4OfVector4 Sttp
    {
        get => Xyyz;
    }

    public Vector4OfVector4 Stps
    {
        get => Xyzx;
    }

    public Vector4OfVector4 Stpt
    {
        get => Xyzy;
    }

    public Vector4OfVector4 Stpp
    {
        get => Xyzz;
    }

    public Vector4OfVector4 Spss
    {
        get => Xzxx;
    }

    public Vector4OfVector4 Spst
    {
        get => Xzxy;
    }

    public Vector4OfVector4 Spsp
    {
        get => Xzxz;
    }

    public Vector4OfVector4 Spts
    {
        get => Xzyx;
    }

    public Vector4OfVector4 Sptt
    {
        get => Xzyy;
    }

    public Vector4OfVector4 Sptp
    {
        get => Xzyz;
    }

    public Vector4OfVector4 Spps
    {
        get => Xzzx;
    }

    public Vector4OfVector4 Sppt
    {
        get => Xzzy;
    }

    public Vector4OfVector4 Sppp
    {
        get => Xzzz;
    }

    public Vector4OfVector4 Tsss
    {
        get => Yxxx;
    }

    public Vector4OfVector4 Tsst
    {
        get => Yxxy;
    }

    public Vector4OfVector4 Tssp
    {
        get => Yxxz;
    }

    public Vector4OfVector4 Tsts
    {
        get => Yxyx;
    }

    public Vector4OfVector4 Tstt
    {
        get => Yxyy;
    }

    public Vector4OfVector4 Tstp
    {
        get => Yxyz;
    }

    public Vector4OfVector4 Tsps
    {
        get => Yxzx;
    }

    public Vector4OfVector4 Tspt
    {
        get => Yxzy;
    }

    public Vector4OfVector4 Tspp
    {
        get => Yxzz;
    }

    public Vector4OfVector4 Ttss
    {
        get => Yyxx;
    }

    public Vector4OfVector4 Ttst
    {
        get => Yyxy;
    }

    public Vector4OfVector4 Ttsp
    {
        get => Yyxz;
    }

    public Vector4OfVector4 Ttts
    {
        get => Yyyx;
    }

    public Vector4OfVector4 Tttt
    {
        get => Yyyy;
    }

    public Vector4OfVector4 Tttp
    {
        get => Yyyz;
    }

    public Vector4OfVector4 Ttps
    {
        get => Yyzx;
    }

    public Vector4OfVector4 Ttpt
    {
        get => Yyzy;
    }

    public Vector4OfVector4 Ttpp
    {
        get => Yyzz;
    }

    public Vector4OfVector4 Tpss
    {
        get => Yzxx;
    }

    public Vector4OfVector4 Tpst
    {
        get => Yzxy;
    }

    public Vector4OfVector4 Tpsp
    {
        get => Yzxz;
    }

    public Vector4OfVector4 Tpts
    {
        get => Yzyx;
    }

    public Vector4OfVector4 Tptt
    {
        get => Yzyy;
    }

    public Vector4OfVector4 Tptp
    {
        get => Yzyz;
    }

    public Vector4OfVector4 Tpps
    {
        get => Yzzx;
    }

    public Vector4OfVector4 Tppt
    {
        get => Yzzy;
    }

    public Vector4OfVector4 Tppp
    {
        get => Yzzz;
    }

    public Vector4OfVector4 Psss
    {
        get => Zxxx;
    }

    public Vector4OfVector4 Psst
    {
        get => Zxxy;
    }

    public Vector4OfVector4 Pssp
    {
        get => Zxxz;
    }

    public Vector4OfVector4 Psts
    {
        get => Zxyx;
    }

    public Vector4OfVector4 Pstt
    {
        get => Zxyy;
    }

    public Vector4OfVector4 Pstp
    {
        get => Zxyz;
    }

    public Vector4OfVector4 Psps
    {
        get => Zxzx;
    }

    public Vector4OfVector4 Pspt
    {
        get => Zxzy;
    }

    public Vector4OfVector4 Pspp
    {
        get => Zxzz;
    }

    public Vector4OfVector4 Ptss
    {
        get => Zyxx;
    }

    public Vector4OfVector4 Ptst
    {
        get => Zyxy;
    }

    public Vector4OfVector4 Ptsp
    {
        get => Zyxz;
    }

    public Vector4OfVector4 Ptts
    {
        get => Zyyx;
    }

    public Vector4OfVector4 Pttt
    {
        get => Zyyy;
    }

    public Vector4OfVector4 Pttp
    {
        get => Zyyz;
    }

    public Vector4OfVector4 Ptps
    {
        get => Zyzx;
    }

    public Vector4OfVector4 Ptpt
    {
        get => Zyzy;
    }

    public Vector4OfVector4 Ptpp
    {
        get => Zyzz;
    }

    public Vector4OfVector4 Ppss
    {
        get => Zzxx;
    }

    public Vector4OfVector4 Ppst
    {
        get => Zzxy;
    }

    public Vector4OfVector4 Ppsp
    {
        get => Zzxz;
    }

    public Vector4OfVector4 Ppts
    {
        get => Zzyx;
    }

    public Vector4OfVector4 Pptt
    {
        get => Zzyy;
    }

    public Vector4OfVector4 Pptp
    {
        get => Zzyz;
    }

    public Vector4OfVector4 Ppps
    {
        get => Zzzx;
    }

    public Vector4OfVector4 Pppt
    {
        get => Zzzy;
    }

    public Vector4OfVector4 Pppp
    {
        get => Zzzz;
    }

    /// <summary>Access the component of the vector at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return _v3storage[i];
        }
        set
        {
            _v3storage[i] = @value;
        }
    }

    public static bool operator ==(Vector3OfVector3 a, Vector3OfVector3 b) => D.Eq(a, b);
    public static bool operator !=(Vector3OfVector3 a, Vector3OfVector3 b) => !D.Eq(a, b);
}
