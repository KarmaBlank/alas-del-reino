// Traducido de src/vector_math_64/vector4.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>4D column vector.</summary>
public partial class Vector4OfVector4
{
    public readonly double[] _v4storage;

    /// <summary>Zero vector.</summary>
    public struct CtorZero { }
    public Vector4OfVector4(CtorZero _)
    {
        this._v4storage = new double[4L];
    }

    /// <summary>Constructs Vector4 with given Float64List as [storage].</summary>
    public struct CtorFromFloat64List { }
    public Vector4OfVector4(CtorFromFloat64List _, double[] _v4storage)
    {
        this._v4storage = _v4storage;
    }

    /// <summary>
    /// Constructs Vector4 with a [storage] that views given [buffer] starting at
    /// [offset]. [offset] has to be multiple of [Float64List.bytesPerElement].
    /// </summary>
    public struct CtorFromBuffer { }
    public Vector4OfVector4(CtorFromBuffer _, DartBuffer buffer, long offset)
    {
        this._v4storage = DartTyped.Float64ListView(buffer, offset, 4L);
    }

    /// <summary>Construct a new vector with the specified values.</summary>
    public static Vector4OfVector4 Create(double x, double y, double z, double w)
    {
        var o1_ = new Vector4OfVector4(default(Vector4OfVector4.CtorZero));
        o1_.SetValues(x, y, z, w);
        return o1_;
    }

    /// <summary>Initialized with values from [array] starting at [offset].</summary>
    public static Vector4OfVector4 Array(DartList<double> array, long offset = 0)
    {
        var o2_ = new Vector4OfVector4(default(Vector4OfVector4.CtorZero));
        o2_.CopyFromArray(array, offset);
        return o2_;
    }

    /// <summary>Constructs the identity vector.</summary>
    public static Vector4OfVector4 Identity()
    {
        var o3_ = new Vector4OfVector4(default(Vector4OfVector4.CtorZero));
        o3_.SetIdentity();
        return o3_;
    }

    /// <summary>Splat [value] into all lanes of the vector.</summary>
    public static Vector4OfVector4 All(double value)
    {
        var o4_ = new Vector4OfVector4(default(Vector4OfVector4.CtorZero));
        o4_.Splat(value);
        return o4_;
    }

    /// <summary>Copy of [other].</summary>
    public static Vector4OfVector4 Copy(Vector4OfVector4 other)
    {
        var o5_ = new Vector4OfVector4(default(Vector4OfVector4.CtorZero));
        o5_.SetFrom(other);
        return o5_;
    }

    /// <summary>
    /// Generate random vector in the range (0, 0, 0, 0) to (1, 1, 1, 1). You can
    /// optionally pass your own random number generator.
    /// </summary>
    public static Vector4OfVector4 Random(DartRandom rng = null)
    {
        rng ??= new DartRandom();
        return Vector4OfVector4.Create(rng.NextDouble(), rng.NextDouble(), rng.NextDouble(), rng.NextDouble());
    }

    /// <summary>Set the values of [result] to the minimum of [a] and [b] for each line.</summary>
    public static void Min(Vector4OfVector4 a, Vector4OfVector4 b, Vector4OfVector4 result)
    {
        var o6_ = result;
        o6_.X = System.Math.Min(a.X, b.X);
        o6_.Y = System.Math.Min(a.Y, b.Y);
        o6_.Z = System.Math.Min(a.Z, b.Z);
        o6_.W = System.Math.Min(a.W, b.W);
    }

    /// <summary>Set the values of [result] to the maximum of [a] and [b] for each line.</summary>
    public static void Max(Vector4OfVector4 a, Vector4OfVector4 b, Vector4OfVector4 result)
    {
        var o7_ = result;
        o7_.X = System.Math.Max(a.X, b.X);
        o7_.Y = System.Math.Max(a.Y, b.Y);
        o7_.Z = System.Math.Max(a.Z, b.Z);
        o7_.W = System.Math.Max(a.W, b.W);
    }

    /// <summary>
    /// Interpolate between [min] and [max] with the amount of [a] using a linear
    /// interpolation and store the values in [result].
    /// </summary>
    public static void Mix(Vector4OfVector4 min, Vector4OfVector4 max, double a, Vector4OfVector4 result)
    {
        var o8_ = result;
        o8_.X = min.X + a * (max.X - min.X);
        o8_.Y = min.Y + a * (max.Y - min.Y);
        o8_.Z = min.Z + a * (max.Z - min.Z);
        o8_.W = min.W + a * (max.W - min.W);
    }

    /// <summary>The components of the vector.</summary>
    public double[] Storage
    {
        get => _v4storage;
    }

    /// <summary>Set the values of the vector.</summary>
    public void SetValues(double x, double y, double z, double w)
    {
        _v4storage[3] = w;
        _v4storage[2] = z;
        _v4storage[1] = y;
        _v4storage[0] = x;
    }

    /// <summary>Zero the vector.</summary>
    public void SetZero()
    {
        _v4storage[3] = 0.0;
        _v4storage[2] = 0.0;
        _v4storage[1] = 0.0;
        _v4storage[0] = 0.0;
    }

    /// <summary>Set to the identity vector.</summary>
    public void SetIdentity()
    {
        _v4storage[3] = 1.0;
        _v4storage[2] = 0.0;
        _v4storage[1] = 0.0;
        _v4storage[0] = 0.0;
    }

    /// <summary>Set the values by copying them from [other].</summary>
    public void SetFrom(Vector4OfVector4 other)
    {
        double[] otherStorage = other._v4storage;
        _v4storage[3] = otherStorage[3];
        _v4storage[2] = otherStorage[2];
        _v4storage[1] = otherStorage[1];
        _v4storage[0] = otherStorage[0];
    }

    /// <summary>Splat [arg] into all lanes of the vector.</summary>
    public void Splat(double arg)
    {
        _v4storage[3] = arg;
        _v4storage[2] = arg;
        _v4storage[1] = arg;
        _v4storage[0] = arg;
    }

    /// <summary>Returns a printable string</summary>
    public override string ToString()
    {
        return ($"[{D.S(_v4storage[0])},{D.S(_v4storage[1])}," + $"{D.S(_v4storage[2])},{D.S(_v4storage[3])}]");
    }

    /// <summary>Check if two vectors are the same.</summary>
    public override bool Equals(object other)
    {
        return (other is Vector4OfVector4) && (_v4storage[3] == ((Vector4OfVector4)other)._v4storage[3]) && (_v4storage[2] == ((Vector4OfVector4)other)._v4storage[2]) && (_v4storage[1] == ((Vector4OfVector4)other)._v4storage[1]) && (_v4storage[0] == ((Vector4OfVector4)other)._v4storage[0]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_v4storage));
    }

    /// <summary>Negate.</summary>
    public static Vector4OfVector4 operator -(Vector4OfVector4 a) => a.OpNegate();
    public Vector4OfVector4 OpNegate()
    {
        var o9_ = Clone();
        o9_.Negate();
        return o9_;
    }

    /// <summary>Subtract two vectors.</summary>
    public static Vector4OfVector4 operator -(Vector4OfVector4 a, Vector4OfVector4 b) => a.OpSubtract(b);
    public Vector4OfVector4 OpSubtract(Vector4OfVector4 other)
    {
        var o10_ = Clone();
        o10_.Sub(other);
        return o10_;
    }

    /// <summary>Add two vectors.</summary>
    public static Vector4OfVector4 operator +(Vector4OfVector4 a, Vector4OfVector4 b) => a.OpAdd(b);
    public Vector4OfVector4 OpAdd(Vector4OfVector4 other)
    {
        var o11_ = Clone();
        o11_.Add(other);
        return o11_;
    }

    /// <summary>Scale.</summary>
    public static Vector4OfVector4 operator /(Vector4OfVector4 a, double b) => a.OpDivide(b);
    public Vector4OfVector4 OpDivide(double scale)
    {
        var o12_ = Clone();
        o12_.Scale(1.0 / scale);
        return o12_;
    }

    /// <summary>Scale.</summary>
    public static Vector4OfVector4 operator *(Vector4OfVector4 a, double b) => a.OpMultiply(b);
    public Vector4OfVector4 OpMultiply(double scale)
    {
        var o13_ = Clone();
        o13_.Scale(scale);
        return o13_;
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
                _v4storage[3] *= l;
                _v4storage[2] *= l;
                _v4storage[1] *= l;
                _v4storage[0] *= l;
            }
        }
    }

    /// <summary>The squared length of the vector.</summary>
    public double Length2
    {
        get => _v4storage[3] * _v4storage[3] + _v4storage[2] * _v4storage[2] + _v4storage[1] * _v4storage[1] + _v4storage[0] * _v4storage[0];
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
        _v4storage[3] *= d;
        _v4storage[2] *= d;
        _v4storage[1] *= d;
        _v4storage[0] *= d;
        return l;
    }

    /// <summary>Normalizes this. Returns length of vector before normalization.</summary>
    public double NormalizeLength()
    {
        return Normalize();
    }

    /// <summary>Normalizes copy of this.</summary>
    public Vector4OfVector4 Normalized()
    {
        var o14_ = Clone();
        o14_.Normalize();
        return o14_;
    }

    /// <summary>Normalize vector into [out].</summary>
    public Vector4OfVector4 NormalizeInto(Vector4OfVector4 @out)
    {
        var o15_ = @out;
        o15_.SetFrom(this);
        o15_.Normalize();
        return @out;
    }

    /// <summary>Distance from this to [arg]</summary>
    public double DistanceTo(Vector4OfVector4 arg)
    {
        return System.Math.Sqrt(DistanceToSquared(arg));
    }

    /// <summary>Squared distance from this to [arg]</summary>
    public double DistanceToSquared(Vector4OfVector4 arg)
    {
        double[] argStorage = arg._v4storage;
        double dw = _v4storage[3] - argStorage[3];
        double dz = _v4storage[2] - argStorage[2];
        double dy = _v4storage[1] - argStorage[1];
        double dx = _v4storage[0] - argStorage[0];
        return dx * dx + dy * dy + dz * dz + dw * dw;
    }

    /// <summary>Inner product.</summary>
    public double Dot(Vector4OfVector4 other)
    {
        double[] otherStorage = other._v4storage;
        return _v4storage[3] * otherStorage[3] + _v4storage[2] * otherStorage[2] + _v4storage[1] * otherStorage[1] + _v4storage[0] * otherStorage[0];
    }

    /// <summary>Multiplies this by [arg].</summary>
    public void ApplyMatrix4(Matrix4OfMatrix4 arg)
    {
        double v4 = _v4storage[3];
        double v3 = _v4storage[2];
        double v2 = _v4storage[1];
        double v1 = _v4storage[0];
        double[] argStorage = arg._m4storage;
        _v4storage[3] = argStorage[3] * v1 + argStorage[7] * v2 + argStorage[11] * v3 + argStorage[15] * v4;
        _v4storage[2] = argStorage[2] * v1 + argStorage[6] * v2 + argStorage[10] * v3 + argStorage[14] * v4;
        _v4storage[1] = argStorage[1] * v1 + argStorage[5] * v2 + argStorage[9] * v3 + argStorage[13] * v4;
        _v4storage[0] = argStorage[0] * v1 + argStorage[4] * v2 + argStorage[8] * v3 + argStorage[12] * v4;
    }

    /// <summary>Relative error between this and [correct]</summary>
    public double RelativeError(Vector4OfVector4 correct)
    {
        return (this - correct).Length / correct.Length;
    }

    /// <summary>Absolute error between this and [correct]</summary>
    public double AbsoluteError(Vector4OfVector4 correct)
    {
        double wDiff = _v4storage[3] - correct._v4storage[3];
        double zDiff = _v4storage[2] - correct._v4storage[2];
        double yDiff = _v4storage[1] - correct._v4storage[1];
        double xDiff = _v4storage[0] - correct._v4storage[0];
        return System.Math.Sqrt(xDiff * xDiff + yDiff * yDiff + zDiff * zDiff + wDiff * wDiff);
    }

    /// <summary>True if any component is infinite.</summary>
    public bool IsInfinite
    {
        get => double.IsInfinity(_v4storage[3]) || double.IsInfinity(_v4storage[2]) || double.IsInfinity(_v4storage[1]) || double.IsInfinity(_v4storage[0]);
    }

    /// <summary>True if any component is NaN.</summary>
    public bool IsNaN
    {
        get => double.IsNaN(_v4storage[3]) || double.IsNaN(_v4storage[2]) || double.IsNaN(_v4storage[1]) || double.IsNaN(_v4storage[0]);
    }

    public void Add(Vector4OfVector4 arg)
    {
        double[] argStorage = arg._v4storage;
        _v4storage[3] += argStorage[3];
        _v4storage[2] += argStorage[2];
        _v4storage[1] += argStorage[1];
        _v4storage[0] += argStorage[0];
    }

    /// <summary>Add [arg] scaled by [factor] to this.</summary>
    public void AddScaled(Vector4OfVector4 arg, double factor)
    {
        double[] argStorage = arg._v4storage;
        _v4storage[3] += argStorage[3] * factor;
        _v4storage[2] += argStorage[2] * factor;
        _v4storage[1] += argStorage[1] * factor;
        _v4storage[0] += argStorage[0] * factor;
    }

    /// <summary>Subtract [arg] from this.</summary>
    public void Sub(Vector4OfVector4 arg)
    {
        double[] argStorage = arg._v4storage;
        _v4storage[3] -= argStorage[3];
        _v4storage[2] -= argStorage[2];
        _v4storage[1] -= argStorage[1];
        _v4storage[0] -= argStorage[0];
    }

    /// <summary>Multiply this by [arg].</summary>
    public void Multiply(Vector4OfVector4 arg)
    {
        double[] argStorage = arg._v4storage;
        _v4storage[3] *= argStorage[3];
        _v4storage[2] *= argStorage[2];
        _v4storage[1] *= argStorage[1];
        _v4storage[0] *= argStorage[0];
    }

    /// <summary>Divide this by [arg].</summary>
    public void Div(Vector4OfVector4 arg)
    {
        double[] argStorage = arg._v4storage;
        _v4storage[3] /= argStorage[3];
        _v4storage[2] /= argStorage[2];
        _v4storage[1] /= argStorage[1];
        _v4storage[0] /= argStorage[0];
    }

    /// <summary>Scale this by [arg].</summary>
    public void Scale(double arg)
    {
        _v4storage[3] *= arg;
        _v4storage[2] *= arg;
        _v4storage[1] *= arg;
        _v4storage[0] *= arg;
    }

    /// <summary>Create a copy of this scaled by [arg].</summary>
    public Vector4OfVector4 Scaled(double arg)
    {
        var o16_ = Clone();
        o16_.Scale(arg);
        return o16_;
    }

    /// <summary>Negate this.</summary>
    public void Negate()
    {
        _v4storage[3] = -_v4storage[3];
        _v4storage[2] = -_v4storage[2];
        _v4storage[1] = -_v4storage[1];
        _v4storage[0] = -_v4storage[0];
    }

    /// <summary>Set this to the absolute.</summary>
    public void Absolute()
    {
        _v4storage[3] = System.Math.Abs(_v4storage[3]);
        _v4storage[2] = System.Math.Abs(_v4storage[2]);
        _v4storage[1] = System.Math.Abs(_v4storage[1]);
        _v4storage[0] = System.Math.Abs(_v4storage[0]);
    }

    /// <summary>Clamp each entry `n` in this in the range `[min[n]]-[max[n]]`.</summary>
    public void Clamp(Vector4OfVector4 min, Vector4OfVector4 max)
    {
        double[] minStorage = min.Storage;
        double[] maxStorage = max.Storage;
        _v4storage[3] = D.Clamp((double)_v4storage[3], minStorage[3], maxStorage[3]);
        _v4storage[2] = D.Clamp((double)_v4storage[2], minStorage[2], maxStorage[2]);
        _v4storage[1] = D.Clamp((double)_v4storage[1], minStorage[1], maxStorage[1]);
        _v4storage[0] = D.Clamp((double)_v4storage[0], minStorage[0], maxStorage[0]);
    }

    /// <summary>Clamp entries in this in the range [min]-[max].</summary>
    public void ClampScalar(double min, double max)
    {
        _v4storage[3] = D.Clamp((double)_v4storage[3], min, max);
        _v4storage[2] = D.Clamp((double)_v4storage[2], min, max);
        _v4storage[1] = D.Clamp((double)_v4storage[1], min, max);
        _v4storage[0] = D.Clamp((double)_v4storage[0], min, max);
    }

    /// <summary>Floor entries in this.</summary>
    public void Floor()
    {
        _v4storage[3] = System.Math.Floor((double)_v4storage[3]);
        _v4storage[2] = System.Math.Floor((double)_v4storage[2]);
        _v4storage[1] = System.Math.Floor((double)_v4storage[1]);
        _v4storage[0] = System.Math.Floor((double)_v4storage[0]);
    }

    /// <summary>Ceil entries in this.</summary>
    public void Ceil()
    {
        _v4storage[3] = System.Math.Ceiling((double)_v4storage[3]);
        _v4storage[2] = System.Math.Ceiling((double)_v4storage[2]);
        _v4storage[1] = System.Math.Ceiling((double)_v4storage[1]);
        _v4storage[0] = System.Math.Ceiling((double)_v4storage[0]);
    }

    /// <summary>Round entries in this.</summary>
    public void Round()
    {
        _v4storage[3] = D.RoundToDouble(_v4storage[3]);
        _v4storage[2] = D.RoundToDouble(_v4storage[2]);
        _v4storage[1] = D.RoundToDouble(_v4storage[1]);
        _v4storage[0] = D.RoundToDouble(_v4storage[0]);
    }

    /// <summary>Round entries in this towards zero.</summary>
    public void RoundToZero()
    {
        _v4storage[3] = (_v4storage[3] < 0.0) ? System.Math.Ceiling((double)_v4storage[3]) : System.Math.Floor((double)_v4storage[3]);
        _v4storage[2] = (_v4storage[2] < 0.0) ? System.Math.Ceiling((double)_v4storage[2]) : System.Math.Floor((double)_v4storage[2]);
        _v4storage[1] = (_v4storage[1] < 0.0) ? System.Math.Ceiling((double)_v4storage[1]) : System.Math.Floor((double)_v4storage[1]);
        _v4storage[0] = (_v4storage[0] < 0.0) ? System.Math.Ceiling((double)_v4storage[0]) : System.Math.Floor((double)_v4storage[0]);
    }

    /// <summary>Create a copy of this.</summary>
    public Vector4OfVector4 Clone()
    {
        return Vector4OfVector4.Copy(this);
    }

    /// <summary>Copy this</summary>
    public Vector4OfVector4 CopyInto(Vector4OfVector4 arg)
    {
        double[] argStorage = arg._v4storage;
        argStorage[3] = _v4storage[3];
        argStorage[2] = _v4storage[2];
        argStorage[1] = _v4storage[1];
        argStorage[0] = _v4storage[0];
        return arg;
    }

    /// <summary>Copies this into [array] starting at [offset].</summary>
    public void CopyIntoArray(DartList<double> array, long offset = 0)
    {
        array[offset + 3] = _v4storage[3];
        array[offset + 2] = _v4storage[2];
        array[offset + 1] = _v4storage[1];
        array[offset + 0] = _v4storage[0];
    }

    /// <summary>Copies elements from [array] into this starting at [offset].</summary>
    public void CopyFromArray(DartList<double> array, long offset = 0)
    {
        _v4storage[3] = array[offset + 3];
        _v4storage[2] = array[offset + 2];
        _v4storage[1] = array[offset + 1];
        _v4storage[0] = array[offset + 0];
    }

    public Vector2OfVector2 Xx
    {
        get => Vector2OfVector2.Create(_v4storage[0], _v4storage[0]);
    }

    public Vector2OfVector2 Xy
    {
        get => Vector2OfVector2.Create(_v4storage[0], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[1] = argStorage[1];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector2OfVector2 Xz
    {
        get => Vector2OfVector2.Create(_v4storage[0], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[2] = argStorage[1];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector2OfVector2 Xw
    {
        get => Vector2OfVector2.Create(_v4storage[0], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[3] = argStorage[1];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector2OfVector2 Yx
    {
        get => Vector2OfVector2.Create(_v4storage[1], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[1] = argStorage[0];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector2OfVector2 Yy
    {
        get => Vector2OfVector2.Create(_v4storage[1], _v4storage[1]);
    }

    public Vector2OfVector2 Yz
    {
        get => Vector2OfVector2.Create(_v4storage[1], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[2] = argStorage[1];
            _v4storage[1] = argStorage[0];
        }
    }

    public Vector2OfVector2 Yw
    {
        get => Vector2OfVector2.Create(_v4storage[1], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[3] = argStorage[1];
            _v4storage[1] = argStorage[0];
        }
    }

    public Vector2OfVector2 Zx
    {
        get => Vector2OfVector2.Create(_v4storage[2], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[2] = argStorage[0];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector2OfVector2 Zy
    {
        get => Vector2OfVector2.Create(_v4storage[2], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[2] = argStorage[0];
            _v4storage[1] = argStorage[1];
        }
    }

    public Vector2OfVector2 Zz
    {
        get => Vector2OfVector2.Create(_v4storage[2], _v4storage[2]);
    }

    public Vector2OfVector2 Zw
    {
        get => Vector2OfVector2.Create(_v4storage[2], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[2] = argStorage[0];
            _v4storage[3] = argStorage[1];
        }
    }

    public Vector2OfVector2 Wx
    {
        get => Vector2OfVector2.Create(_v4storage[3], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[3] = argStorage[0];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector2OfVector2 Wy
    {
        get => Vector2OfVector2.Create(_v4storage[3], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[3] = argStorage[0];
            _v4storage[1] = argStorage[1];
        }
    }

    public Vector2OfVector2 Wz
    {
        get => Vector2OfVector2.Create(_v4storage[3], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v4storage[3] = argStorage[0];
            _v4storage[2] = argStorage[1];
        }
    }

    public Vector2OfVector2 Ww
    {
        get => Vector2OfVector2.Create(_v4storage[3], _v4storage[3]);
    }

    public Vector3OfVector3 Xxx
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[0], _v4storage[0]);
    }

    public Vector3OfVector3 Xxy
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[0], _v4storage[1]);
    }

    public Vector3OfVector3 Xxz
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[0], _v4storage[2]);
    }

    public Vector3OfVector3 Xxw
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[0], _v4storage[3]);
    }

    public Vector3OfVector3 Xyx
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[1], _v4storage[0]);
    }

    public Vector3OfVector3 Xyy
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[1], _v4storage[1]);
    }

    public Vector3OfVector3 Xyz
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[1], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[2] = argStorage[2];
            _v4storage[1] = argStorage[1];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector3OfVector3 Xyw
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[1], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[2];
            _v4storage[1] = argStorage[1];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector3OfVector3 Xzx
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[2], _v4storage[0]);
    }

    public Vector3OfVector3 Xzy
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[2], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[2] = argStorage[1];
            _v4storage[1] = argStorage[2];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector3OfVector3 Xzz
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[2], _v4storage[2]);
    }

    public Vector3OfVector3 Xzw
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[2], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[2];
            _v4storage[2] = argStorage[1];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector3OfVector3 Xwx
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[3], _v4storage[0]);
    }

    public Vector3OfVector3 Xwy
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[3], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[1];
            _v4storage[1] = argStorage[2];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector3OfVector3 Xwz
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[3], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[1];
            _v4storage[2] = argStorage[2];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector3OfVector3 Xww
    {
        get => Vector3OfVector3.Create(_v4storage[0], _v4storage[3], _v4storage[3]);
    }

    public Vector3OfVector3 Yxx
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[0], _v4storage[0]);
    }

    public Vector3OfVector3 Yxy
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[0], _v4storage[1]);
    }

    public Vector3OfVector3 Yxz
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[0], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[2] = argStorage[2];
            _v4storage[1] = argStorage[0];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector3OfVector3 Yxw
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[0], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[2];
            _v4storage[1] = argStorage[0];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector3OfVector3 Yyx
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[1], _v4storage[0]);
    }

    public Vector3OfVector3 Yyy
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[1], _v4storage[1]);
    }

    public Vector3OfVector3 Yyz
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[1], _v4storage[2]);
    }

    public Vector3OfVector3 Yyw
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[1], _v4storage[3]);
    }

    public Vector3OfVector3 Yzx
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[2], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[1] = argStorage[0];
            _v4storage[2] = argStorage[1];
            _v4storage[0] = argStorage[2];
        }
    }

    public Vector3OfVector3 Yzy
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[2], _v4storage[1]);
    }

    public Vector3OfVector3 Yzz
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[2], _v4storage[2]);
    }

    public Vector3OfVector3 Yzw
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[2], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[2];
            _v4storage[2] = argStorage[1];
            _v4storage[1] = argStorage[0];
        }
    }

    public Vector3OfVector3 Ywx
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[3], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[1];
            _v4storage[1] = argStorage[0];
            _v4storage[0] = argStorage[2];
        }
    }

    public Vector3OfVector3 Ywy
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[3], _v4storage[1]);
    }

    public Vector3OfVector3 Ywz
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[3], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[1];
            _v4storage[2] = argStorage[2];
            _v4storage[1] = argStorage[0];
        }
    }

    public Vector3OfVector3 Yww
    {
        get => Vector3OfVector3.Create(_v4storage[1], _v4storage[3], _v4storage[3]);
    }

    public Vector3OfVector3 Zxx
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[0], _v4storage[0]);
    }

    public Vector3OfVector3 Zxy
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[0], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[2] = argStorage[0];
            _v4storage[0] = argStorage[1];
            _v4storage[1] = argStorage[2];
        }
    }

    public Vector3OfVector3 Zxz
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[0], _v4storage[2]);
    }

    public Vector3OfVector3 Zxw
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[0], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[2];
            _v4storage[2] = argStorage[0];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector3OfVector3 Zyx
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[1], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[2] = argStorage[0];
            _v4storage[1] = argStorage[1];
            _v4storage[0] = argStorage[2];
        }
    }

    public Vector3OfVector3 Zyy
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[1], _v4storage[1]);
    }

    public Vector3OfVector3 Zyz
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[1], _v4storage[2]);
    }

    public Vector3OfVector3 Zyw
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[1], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[2];
            _v4storage[2] = argStorage[0];
            _v4storage[1] = argStorage[1];
        }
    }

    public Vector3OfVector3 Zzx
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[2], _v4storage[0]);
    }

    public Vector3OfVector3 Zzy
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[2], _v4storage[1]);
    }

    public Vector3OfVector3 Zzz
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[2], _v4storage[2]);
    }

    public Vector3OfVector3 Zzw
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[2], _v4storage[3]);
    }

    public Vector3OfVector3 Zwx
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[3], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[1];
            _v4storage[2] = argStorage[0];
            _v4storage[0] = argStorage[2];
        }
    }

    public Vector3OfVector3 Zwy
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[3], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[1];
            _v4storage[2] = argStorage[0];
            _v4storage[1] = argStorage[2];
        }
    }

    public Vector3OfVector3 Zwz
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[3], _v4storage[2]);
    }

    public Vector3OfVector3 Zww
    {
        get => Vector3OfVector3.Create(_v4storage[2], _v4storage[3], _v4storage[3]);
    }

    public Vector3OfVector3 Wxx
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[0], _v4storage[0]);
    }

    public Vector3OfVector3 Wxy
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[0], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[0];
            _v4storage[1] = argStorage[2];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector3OfVector3 Wxz
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[0], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[0];
            _v4storage[2] = argStorage[2];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector3OfVector3 Wxw
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[0], _v4storage[3]);
    }

    public Vector3OfVector3 Wyx
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[1], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[0];
            _v4storage[0] = argStorage[2];
            _v4storage[1] = argStorage[1];
        }
    }

    public Vector3OfVector3 Wyy
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[1], _v4storage[1]);
    }

    public Vector3OfVector3 Wyz
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[1], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[0];
            _v4storage[2] = argStorage[2];
            _v4storage[1] = argStorage[1];
        }
    }

    public Vector3OfVector3 Wyw
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[1], _v4storage[3]);
    }

    public Vector3OfVector3 Wzx
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[2], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[0];
            _v4storage[0] = argStorage[2];
            _v4storage[2] = argStorage[1];
        }
    }

    public Vector3OfVector3 Wzy
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[2], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v3storage;
            _v4storage[3] = argStorage[0];
            _v4storage[1] = argStorage[2];
            _v4storage[2] = argStorage[1];
        }
    }

    public Vector3OfVector3 Wzz
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[2], _v4storage[2]);
    }

    public Vector3OfVector3 Wzw
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[2], _v4storage[3]);
    }

    public Vector3OfVector3 Wwx
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[3], _v4storage[0]);
    }

    public Vector3OfVector3 Wwy
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[3], _v4storage[1]);
    }

    public Vector3OfVector3 Wwz
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[3], _v4storage[2]);
    }

    public Vector3OfVector3 Www
    {
        get => Vector3OfVector3.Create(_v4storage[3], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Xxxx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Xxxy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Xxxz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Xxxw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Xxyx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Xxyy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Xxyz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Xxyw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Xxzx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Xxzy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Xxzz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Xxzw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Xxwx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Xxwy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Xxwz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Xxww
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[0], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Xyxx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Xyxy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Xyxz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Xyxw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Xyyx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Xyyy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Xyyz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Xyyw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Xyzx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Xyzy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Xyzz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Xyzw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[2], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[3];
            _v4storage[2] = argStorage[2];
            _v4storage[1] = argStorage[1];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector4OfVector4 Xywx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Xywy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Xywz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[3], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[2];
            _v4storage[2] = argStorage[3];
            _v4storage[1] = argStorage[1];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector4OfVector4 Xyww
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[1], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Xzxx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Xzxy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Xzxz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Xzxw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Xzyx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Xzyy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Xzyz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Xzyw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[1], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[3];
            _v4storage[2] = argStorage[1];
            _v4storage[1] = argStorage[2];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector4OfVector4 Xzzx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Xzzy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Xzzz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Xzzw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Xzwx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Xzwy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[3], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[2];
            _v4storage[2] = argStorage[1];
            _v4storage[1] = argStorage[3];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector4OfVector4 Xzwz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Xzww
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[2], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Xwxx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Xwxy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Xwxz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Xwxw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Xwyx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Xwyy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Xwyz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[1], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[1];
            _v4storage[2] = argStorage[3];
            _v4storage[1] = argStorage[2];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector4OfVector4 Xwyw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Xwzx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Xwzy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[2], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[1];
            _v4storage[2] = argStorage[2];
            _v4storage[1] = argStorage[3];
            _v4storage[0] = argStorage[0];
        }
    }

    public Vector4OfVector4 Xwzz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Xwzw
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Xwwx
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Xwwy
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Xwwz
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Xwww
    {
        get => Vector4OfVector4.Create(_v4storage[0], _v4storage[3], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Yxxx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Yxxy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Yxxz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Yxxw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Yxyx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Yxyy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Yxyz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Yxyw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Yxzx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Yxzy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Yxzz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Yxzw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[2], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[3];
            _v4storage[2] = argStorage[2];
            _v4storage[1] = argStorage[0];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector4OfVector4 Yxwx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Yxwy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Yxwz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[3], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[2];
            _v4storage[2] = argStorage[3];
            _v4storage[1] = argStorage[0];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector4OfVector4 Yxww
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[0], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Yyxx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Yyxy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Yyxz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Yyxw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Yyyx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Yyyy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Yyyz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Yyyw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Yyzx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Yyzy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Yyzz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Yyzw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Yywx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Yywy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Yywz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Yyww
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[1], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Yzxx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Yzxy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Yzxz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Yzxw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[0], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[3];
            _v4storage[2] = argStorage[1];
            _v4storage[1] = argStorage[0];
            _v4storage[0] = argStorage[2];
        }
    }

    public Vector4OfVector4 Yzyx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Yzyy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Yzyz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Yzyw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Yzzx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Yzzy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Yzzz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Yzzw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Yzwx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[3], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[2];
            _v4storage[2] = argStorage[1];
            _v4storage[1] = argStorage[0];
            _v4storage[0] = argStorage[3];
        }
    }

    public Vector4OfVector4 Yzwy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Yzwz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Yzww
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[2], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Ywxx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Ywxy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Ywxz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[0], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[1];
            _v4storage[2] = argStorage[3];
            _v4storage[1] = argStorage[0];
            _v4storage[0] = argStorage[2];
        }
    }

    public Vector4OfVector4 Ywxw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Ywyx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Ywyy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Ywyz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Ywyw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Ywzx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[2], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[1];
            _v4storage[0] = argStorage[3];
            _v4storage[2] = argStorage[2];
            _v4storage[1] = argStorage[0];
        }
    }

    public Vector4OfVector4 Ywzy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Ywzz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Ywzw
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Ywwx
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Ywwy
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Ywwz
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Ywww
    {
        get => Vector4OfVector4.Create(_v4storage[1], _v4storage[3], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Zxxx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Zxxy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Zxxz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Zxxw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Zxyx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Zxyy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Zxyz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Zxyw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[1], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[3];
            _v4storage[2] = argStorage[0];
            _v4storage[1] = argStorage[2];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector4OfVector4 Zxzx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Zxzy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Zxzz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Zxzw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Zxwx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Zxwy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[3], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[2];
            _v4storage[1] = argStorage[3];
            _v4storage[2] = argStorage[0];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector4OfVector4 Zxwz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Zxww
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[0], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Zyxx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Zyxy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Zyxz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Zyxw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[0], _v4storage[3]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[3];
            _v4storage[2] = argStorage[0];
            _v4storage[1] = argStorage[1];
            _v4storage[0] = argStorage[2];
        }
    }

    public Vector4OfVector4 Zyyx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Zyyy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Zyyz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Zyyw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Zyzx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Zyzy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Zyzz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Zyzw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Zywx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[3], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[2];
            _v4storage[0] = argStorage[3];
            _v4storage[2] = argStorage[0];
            _v4storage[1] = argStorage[1];
        }
    }

    public Vector4OfVector4 Zywy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Zywz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Zyww
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[1], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Zzxx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Zzxy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Zzxz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Zzxw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Zzyx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Zzyy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Zzyz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Zzyw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Zzzx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Zzzy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Zzzz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Zzzw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Zzwx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Zzwy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Zzwz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Zzww
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[2], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Zwxx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Zwxy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[0], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[1];
            _v4storage[1] = argStorage[3];
            _v4storage[2] = argStorage[0];
            _v4storage[0] = argStorage[2];
        }
    }

    public Vector4OfVector4 Zwxz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Zwxw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Zwyx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[1], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[1];
            _v4storage[0] = argStorage[3];
            _v4storage[2] = argStorage[0];
            _v4storage[1] = argStorage[2];
        }
    }

    public Vector4OfVector4 Zwyy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Zwyz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Zwyw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Zwzx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Zwzy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Zwzz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Zwzw
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Zwwx
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Zwwy
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Zwwz
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Zwww
    {
        get => Vector4OfVector4.Create(_v4storage[2], _v4storage[3], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Wxxx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Wxxy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Wxxz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Wxxw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Wxyx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Wxyy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Wxyz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[1], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[0];
            _v4storage[2] = argStorage[3];
            _v4storage[1] = argStorage[2];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector4OfVector4 Wxyw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Wxzx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Wxzy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[2], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[0];
            _v4storage[1] = argStorage[3];
            _v4storage[2] = argStorage[2];
            _v4storage[0] = argStorage[1];
        }
    }

    public Vector4OfVector4 Wxzz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Wxzw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Wxwx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Wxwy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Wxwz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Wxww
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[0], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Wyxx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Wyxy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Wyxz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[0], _v4storage[2]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[0];
            _v4storage[2] = argStorage[3];
            _v4storage[1] = argStorage[1];
            _v4storage[0] = argStorage[2];
        }
    }

    public Vector4OfVector4 Wyxw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Wyyx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Wyyy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Wyyz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Wyyw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Wyzx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[2], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[0];
            _v4storage[0] = argStorage[3];
            _v4storage[2] = argStorage[2];
            _v4storage[1] = argStorage[1];
        }
    }

    public Vector4OfVector4 Wyzy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Wyzz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Wyzw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Wywx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Wywy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Wywz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Wyww
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[1], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Wzxx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Wzxy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[0], _v4storage[1]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[0];
            _v4storage[1] = argStorage[3];
            _v4storage[2] = argStorage[1];
            _v4storage[0] = argStorage[2];
        }
    }

    public Vector4OfVector4 Wzxz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Wzxw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Wzyx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[1], _v4storage[0]);
        set
        {
            double[] argStorage = @value._v4storage;
            _v4storage[3] = argStorage[0];
            _v4storage[0] = argStorage[3];
            _v4storage[1] = argStorage[2];
            _v4storage[2] = argStorage[1];
        }
    }

    public Vector4OfVector4 Wzyy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Wzyz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Wzyw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Wzzx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Wzzy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Wzzz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Wzzw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Wzwx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Wzwy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Wzwz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Wzww
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[2], _v4storage[3], _v4storage[3]);
    }

    public Vector4OfVector4 Wwxx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[0], _v4storage[0]);
    }

    public Vector4OfVector4 Wwxy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[0], _v4storage[1]);
    }

    public Vector4OfVector4 Wwxz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[0], _v4storage[2]);
    }

    public Vector4OfVector4 Wwxw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[0], _v4storage[3]);
    }

    public Vector4OfVector4 Wwyx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[1], _v4storage[0]);
    }

    public Vector4OfVector4 Wwyy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[1], _v4storage[1]);
    }

    public Vector4OfVector4 Wwyz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[1], _v4storage[2]);
    }

    public Vector4OfVector4 Wwyw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[1], _v4storage[3]);
    }

    public Vector4OfVector4 Wwzx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[2], _v4storage[0]);
    }

    public Vector4OfVector4 Wwzy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[2], _v4storage[1]);
    }

    public Vector4OfVector4 Wwzz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[2], _v4storage[2]);
    }

    public Vector4OfVector4 Wwzw
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[2], _v4storage[3]);
    }

    public Vector4OfVector4 Wwwx
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[3], _v4storage[0]);
    }

    public Vector4OfVector4 Wwwy
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[3], _v4storage[1]);
    }

    public Vector4OfVector4 Wwwz
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[3], _v4storage[2]);
    }

    public Vector4OfVector4 Wwww
    {
        get => Vector4OfVector4.Create(_v4storage[3], _v4storage[3], _v4storage[3], _v4storage[3]);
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

    public double A
    {
        get => W;
        set
        {
            W = @value;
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

    public double Q
    {
        get => W;
        set
        {
            W = @value;
        }
    }

    public double X
    {
        get => _v4storage[0];
        set
        {
            _v4storage[0] = @value;
        }
    }

    public double Y
    {
        get => _v4storage[1];
        set
        {
            _v4storage[1] = @value;
        }
    }

    public double Z
    {
        get => _v4storage[2];
        set
        {
            _v4storage[2] = @value;
        }
    }

    public double W
    {
        get => _v4storage[3];
        set
        {
            _v4storage[3] = @value;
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

    public Vector2OfVector2 Ra
    {
        get => Xw;
        set
        {
            Xw = @value;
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

    public Vector2OfVector2 Ga
    {
        get => Yw;
        set
        {
            Yw = @value;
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

    public Vector2OfVector2 Ba
    {
        get => Zw;
        set
        {
            Zw = @value;
        }
    }

    public Vector2OfVector2 Ar
    {
        get => Wx;
        set
        {
            Wx = @value;
        }
    }

    public Vector2OfVector2 Ag
    {
        get => Wy;
        set
        {
            Wy = @value;
        }
    }

    public Vector2OfVector2 Ab
    {
        get => Wz;
        set
        {
            Wz = @value;
        }
    }

    public Vector2OfVector2 Aa
    {
        get => Ww;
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

    public Vector3OfVector3 Rra
    {
        get => Xxw;
    }

    public Vector3OfVector3 Rgr
    {
        get => Xyx;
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

    public Vector3OfVector3 Rga
    {
        get => Xyw;
        set
        {
            Xyw = @value;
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

    public Vector3OfVector3 Rba
    {
        get => Xzw;
        set
        {
            Xzw = @value;
        }
    }

    public Vector3OfVector3 Rar
    {
        get => Xwx;
    }

    public Vector3OfVector3 Rag
    {
        get => Xwy;
        set
        {
            Xwy = @value;
        }
    }

    public Vector3OfVector3 Rab
    {
        get => Xwz;
        set
        {
            Xwz = @value;
        }
    }

    public Vector3OfVector3 Raa
    {
        get => Xww;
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

    public Vector3OfVector3 Gra
    {
        get => Yxw;
        set
        {
            Yxw = @value;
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

    public Vector3OfVector3 Gga
    {
        get => Yyw;
    }

    public Vector3OfVector3 Gbr
    {
        get => Yzx;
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

    public Vector3OfVector3 Gba
    {
        get => Yzw;
        set
        {
            Yzw = @value;
        }
    }

    public Vector3OfVector3 Gar
    {
        get => Ywx;
        set
        {
            Ywx = @value;
        }
    }

    public Vector3OfVector3 Gag
    {
        get => Ywy;
    }

    public Vector3OfVector3 Gab
    {
        get => Ywz;
        set
        {
            Ywz = @value;
        }
    }

    public Vector3OfVector3 Gaa
    {
        get => Yww;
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

    public Vector3OfVector3 Bra
    {
        get => Zxw;
        set
        {
            Zxw = @value;
        }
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

    public Vector3OfVector3 Bga
    {
        get => Zyw;
        set
        {
            Zyw = @value;
        }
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

    public Vector3OfVector3 Bba
    {
        get => Zzw;
    }

    public Vector3OfVector3 Bar
    {
        get => Zwx;
        set
        {
            Zwx = @value;
        }
    }

    public Vector3OfVector3 Bag
    {
        get => Zwy;
        set
        {
            Zwy = @value;
        }
    }

    public Vector3OfVector3 Bab
    {
        get => Zwz;
    }

    public Vector3OfVector3 Baa
    {
        get => Zww;
    }

    public Vector3OfVector3 Arr
    {
        get => Wxx;
    }

    public Vector3OfVector3 Arg
    {
        get => Wxy;
        set
        {
            Wxy = @value;
        }
    }

    public Vector3OfVector3 Arb
    {
        get => Wxz;
        set
        {
            Wxz = @value;
        }
    }

    public Vector3OfVector3 Ara
    {
        get => Wxw;
    }

    public Vector3OfVector3 Agr
    {
        get => Wyx;
        set
        {
            Wyx = @value;
        }
    }

    public Vector3OfVector3 Agg
    {
        get => Wyy;
    }

    public Vector3OfVector3 Agb
    {
        get => Wyz;
        set
        {
            Wyz = @value;
        }
    }

    public Vector3OfVector3 Aga
    {
        get => Wyw;
    }

    public Vector3OfVector3 Abr
    {
        get => Wzx;
        set
        {
            Wzx = @value;
        }
    }

    public Vector3OfVector3 Abg
    {
        get => Wzy;
        set
        {
            Wzy = @value;
        }
    }

    public Vector3OfVector3 Abb
    {
        get => Wzz;
    }

    public Vector3OfVector3 Aba
    {
        get => Wzw;
    }

    public Vector3OfVector3 Aar
    {
        get => Wwx;
    }

    public Vector3OfVector3 Aag
    {
        get => Wwy;
    }

    public Vector3OfVector3 Aab
    {
        get => Wwz;
    }

    public Vector3OfVector3 Aaa
    {
        get => Www;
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

    public Vector4OfVector4 Rrra
    {
        get => Xxxw;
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

    public Vector4OfVector4 Rrga
    {
        get => Xxyw;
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

    public Vector4OfVector4 Rrba
    {
        get => Xxzw;
    }

    public Vector4OfVector4 Rrar
    {
        get => Xxwx;
    }

    public Vector4OfVector4 Rrag
    {
        get => Xxwy;
    }

    public Vector4OfVector4 Rrab
    {
        get => Xxwz;
    }

    public Vector4OfVector4 Rraa
    {
        get => Xxww;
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

    public Vector4OfVector4 Rgra
    {
        get => Xyxw;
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

    public Vector4OfVector4 Rgga
    {
        get => Xyyw;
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

    public Vector4OfVector4 Rgba
    {
        get => Xyzw;
        set
        {
            Xyzw = @value;
        }
    }

    public Vector4OfVector4 Rgar
    {
        get => Xywx;
    }

    public Vector4OfVector4 Rgag
    {
        get => Xywy;
    }

    public Vector4OfVector4 Rgab
    {
        get => Xywz;
        set
        {
            Xywz = @value;
        }
    }

    public Vector4OfVector4 Rgaa
    {
        get => Xyww;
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

    public Vector4OfVector4 Rbra
    {
        get => Xzxw;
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

    public Vector4OfVector4 Rbga
    {
        get => Xzyw;
        set
        {
            Xzyw = @value;
        }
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

    public Vector4OfVector4 Rbba
    {
        get => Xzzw;
    }

    public Vector4OfVector4 Rbar
    {
        get => Xzwx;
    }

    public Vector4OfVector4 Rbag
    {
        get => Xzwy;
        set
        {
            Xzwy = @value;
        }
    }

    public Vector4OfVector4 Rbab
    {
        get => Xzwz;
    }

    public Vector4OfVector4 Rbaa
    {
        get => Xzww;
    }

    public Vector4OfVector4 Rarr
    {
        get => Xwxx;
    }

    public Vector4OfVector4 Rarg
    {
        get => Xwxy;
    }

    public Vector4OfVector4 Rarb
    {
        get => Xwxz;
    }

    public Vector4OfVector4 Rara
    {
        get => Xwxw;
    }

    public Vector4OfVector4 Ragr
    {
        get => Xwyx;
    }

    public Vector4OfVector4 Ragg
    {
        get => Xwyy;
    }

    public Vector4OfVector4 Ragb
    {
        get => Xwyz;
        set
        {
            Xwyz = @value;
        }
    }

    public Vector4OfVector4 Raga
    {
        get => Xwyw;
    }

    public Vector4OfVector4 Rabr
    {
        get => Xwzx;
    }

    public Vector4OfVector4 Rabg
    {
        get => Xwzy;
        set
        {
            Xwzy = @value;
        }
    }

    public Vector4OfVector4 Rabb
    {
        get => Xwzz;
    }

    public Vector4OfVector4 Raba
    {
        get => Xwzw;
    }

    public Vector4OfVector4 Raar
    {
        get => Xwwx;
    }

    public Vector4OfVector4 Raag
    {
        get => Xwwy;
    }

    public Vector4OfVector4 Raab
    {
        get => Xwwz;
    }

    public Vector4OfVector4 Raaa
    {
        get => Xwww;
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

    public Vector4OfVector4 Grra
    {
        get => Yxxw;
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

    public Vector4OfVector4 Grga
    {
        get => Yxyw;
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

    public Vector4OfVector4 Grba
    {
        get => Yxzw;
        set
        {
            Yxzw = @value;
        }
    }

    public Vector4OfVector4 Grar
    {
        get => Yxwx;
    }

    public Vector4OfVector4 Grag
    {
        get => Yxwy;
    }

    public Vector4OfVector4 Grab
    {
        get => Yxwz;
        set
        {
            Yxwz = @value;
        }
    }

    public Vector4OfVector4 Graa
    {
        get => Yxww;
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

    public Vector4OfVector4 Ggra
    {
        get => Yyxw;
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

    public Vector4OfVector4 Ggga
    {
        get => Yyyw;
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

    public Vector4OfVector4 Ggba
    {
        get => Yyzw;
    }

    public Vector4OfVector4 Ggar
    {
        get => Yywx;
    }

    public Vector4OfVector4 Ggag
    {
        get => Yywy;
    }

    public Vector4OfVector4 Ggab
    {
        get => Yywz;
    }

    public Vector4OfVector4 Ggaa
    {
        get => Yyww;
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

    public Vector4OfVector4 Gbra
    {
        get => Yzxw;
        set
        {
            Yzxw = @value;
        }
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

    public Vector4OfVector4 Gbga
    {
        get => Yzyw;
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

    public Vector4OfVector4 Gbba
    {
        get => Yzzw;
    }

    public Vector4OfVector4 Gbar
    {
        get => Yzwx;
        set
        {
            Yzwx = @value;
        }
    }

    public Vector4OfVector4 Gbag
    {
        get => Yzwy;
    }

    public Vector4OfVector4 Gbab
    {
        get => Yzwz;
    }

    public Vector4OfVector4 Gbaa
    {
        get => Yzww;
    }

    public Vector4OfVector4 Garr
    {
        get => Ywxx;
    }

    public Vector4OfVector4 Garg
    {
        get => Ywxy;
    }

    public Vector4OfVector4 Garb
    {
        get => Ywxz;
        set
        {
            Ywxz = @value;
        }
    }

    public Vector4OfVector4 Gara
    {
        get => Ywxw;
    }

    public Vector4OfVector4 Gagr
    {
        get => Ywyx;
    }

    public Vector4OfVector4 Gagg
    {
        get => Ywyy;
    }

    public Vector4OfVector4 Gagb
    {
        get => Ywyz;
    }

    public Vector4OfVector4 Gaga
    {
        get => Ywyw;
    }

    public Vector4OfVector4 Gabr
    {
        get => Ywzx;
        set
        {
            Ywzx = @value;
        }
    }

    public Vector4OfVector4 Gabg
    {
        get => Ywzy;
    }

    public Vector4OfVector4 Gabb
    {
        get => Ywzz;
    }

    public Vector4OfVector4 Gaba
    {
        get => Ywzw;
    }

    public Vector4OfVector4 Gaar
    {
        get => Ywwx;
    }

    public Vector4OfVector4 Gaag
    {
        get => Ywwy;
    }

    public Vector4OfVector4 Gaab
    {
        get => Ywwz;
    }

    public Vector4OfVector4 Gaaa
    {
        get => Ywww;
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

    public Vector4OfVector4 Brra
    {
        get => Zxxw;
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

    public Vector4OfVector4 Brga
    {
        get => Zxyw;
        set
        {
            Zxyw = @value;
        }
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

    public Vector4OfVector4 Brba
    {
        get => Zxzw;
    }

    public Vector4OfVector4 Brar
    {
        get => Zxwx;
    }

    public Vector4OfVector4 Brag
    {
        get => Zxwy;
        set
        {
            Zxwy = @value;
        }
    }

    public Vector4OfVector4 Brab
    {
        get => Zxwz;
    }

    public Vector4OfVector4 Braa
    {
        get => Zxww;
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

    public Vector4OfVector4 Bgra
    {
        get => Zyxw;
        set
        {
            Zyxw = @value;
        }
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

    public Vector4OfVector4 Bgga
    {
        get => Zyyw;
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

    public Vector4OfVector4 Bgba
    {
        get => Zyzw;
    }

    public Vector4OfVector4 Bgar
    {
        get => Zywx;
        set
        {
            Zywx = @value;
        }
    }

    public Vector4OfVector4 Bgag
    {
        get => Zywy;
    }

    public Vector4OfVector4 Bgab
    {
        get => Zywz;
    }

    public Vector4OfVector4 Bgaa
    {
        get => Zyww;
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

    public Vector4OfVector4 Bbra
    {
        get => Zzxw;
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

    public Vector4OfVector4 Bbga
    {
        get => Zzyw;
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

    public Vector4OfVector4 Bbba
    {
        get => Zzzw;
    }

    public Vector4OfVector4 Bbar
    {
        get => Zzwx;
    }

    public Vector4OfVector4 Bbag
    {
        get => Zzwy;
    }

    public Vector4OfVector4 Bbab
    {
        get => Zzwz;
    }

    public Vector4OfVector4 Bbaa
    {
        get => Zzww;
    }

    public Vector4OfVector4 Barr
    {
        get => Zwxx;
    }

    public Vector4OfVector4 Barg
    {
        get => Zwxy;
        set
        {
            Zwxy = @value;
        }
    }

    public Vector4OfVector4 Barb
    {
        get => Zwxz;
    }

    public Vector4OfVector4 Bara
    {
        get => Zwxw;
    }

    public Vector4OfVector4 Bagr
    {
        get => Zwyx;
        set
        {
            Zwyx = @value;
        }
    }

    public Vector4OfVector4 Bagg
    {
        get => Zwyy;
    }

    public Vector4OfVector4 Bagb
    {
        get => Zwyz;
    }

    public Vector4OfVector4 Baga
    {
        get => Zwyw;
    }

    public Vector4OfVector4 Babr
    {
        get => Zwzx;
    }

    public Vector4OfVector4 Babg
    {
        get => Zwzy;
    }

    public Vector4OfVector4 Babb
    {
        get => Zwzz;
    }

    public Vector4OfVector4 Baba
    {
        get => Zwzw;
    }

    public Vector4OfVector4 Baar
    {
        get => Zwwx;
    }

    public Vector4OfVector4 Baag
    {
        get => Zwwy;
    }

    public Vector4OfVector4 Baab
    {
        get => Zwwz;
    }

    public Vector4OfVector4 Baaa
    {
        get => Zwww;
    }

    public Vector4OfVector4 Arrr
    {
        get => Wxxx;
    }

    public Vector4OfVector4 Arrg
    {
        get => Wxxy;
    }

    public Vector4OfVector4 Arrb
    {
        get => Wxxz;
    }

    public Vector4OfVector4 Arra
    {
        get => Wxxw;
    }

    public Vector4OfVector4 Argr
    {
        get => Wxyx;
    }

    public Vector4OfVector4 Argg
    {
        get => Wxyy;
    }

    public Vector4OfVector4 Argb
    {
        get => Wxyz;
        set
        {
            Wxyz = @value;
        }
    }

    public Vector4OfVector4 Arga
    {
        get => Wxyw;
    }

    public Vector4OfVector4 Arbr
    {
        get => Wxzx;
    }

    public Vector4OfVector4 Arbg
    {
        get => Wxzy;
        set
        {
            Wxzy = @value;
        }
    }

    public Vector4OfVector4 Arbb
    {
        get => Wxzz;
    }

    public Vector4OfVector4 Arba
    {
        get => Wxzw;
    }

    public Vector4OfVector4 Arar
    {
        get => Wxwx;
    }

    public Vector4OfVector4 Arag
    {
        get => Wxwy;
    }

    public Vector4OfVector4 Arab
    {
        get => Wxwz;
    }

    public Vector4OfVector4 Araa
    {
        get => Wxww;
    }

    public Vector4OfVector4 Agrr
    {
        get => Wyxx;
    }

    public Vector4OfVector4 Agrg
    {
        get => Wyxy;
    }

    public Vector4OfVector4 Agrb
    {
        get => Wyxz;
        set
        {
            Wyxz = @value;
        }
    }

    public Vector4OfVector4 Agra
    {
        get => Wyxw;
    }

    public Vector4OfVector4 Aggr
    {
        get => Wyyx;
    }

    public Vector4OfVector4 Aggg
    {
        get => Wyyy;
    }

    public Vector4OfVector4 Aggb
    {
        get => Wyyz;
    }

    public Vector4OfVector4 Agga
    {
        get => Wyyw;
    }

    public Vector4OfVector4 Agbr
    {
        get => Wyzx;
        set
        {
            Wyzx = @value;
        }
    }

    public Vector4OfVector4 Agbg
    {
        get => Wyzy;
    }

    public Vector4OfVector4 Agbb
    {
        get => Wyzz;
    }

    public Vector4OfVector4 Agba
    {
        get => Wyzw;
    }

    public Vector4OfVector4 Agar
    {
        get => Wywx;
    }

    public Vector4OfVector4 Agag
    {
        get => Wywy;
    }

    public Vector4OfVector4 Agab
    {
        get => Wywz;
    }

    public Vector4OfVector4 Agaa
    {
        get => Wyww;
    }

    public Vector4OfVector4 Abrr
    {
        get => Wzxx;
    }

    public Vector4OfVector4 Abrg
    {
        get => Wzxy;
        set
        {
            Wzxy = @value;
        }
    }

    public Vector4OfVector4 Abrb
    {
        get => Wzxz;
    }

    public Vector4OfVector4 Abra
    {
        get => Wzxw;
    }

    public Vector4OfVector4 Abgr
    {
        get => Wzyx;
        set
        {
            Wzyx = @value;
        }
    }

    public Vector4OfVector4 Abgg
    {
        get => Wzyy;
    }

    public Vector4OfVector4 Abgb
    {
        get => Wzyz;
    }

    public Vector4OfVector4 Abga
    {
        get => Wzyw;
    }

    public Vector4OfVector4 Abbr
    {
        get => Wzzx;
    }

    public Vector4OfVector4 Abbg
    {
        get => Wzzy;
    }

    public Vector4OfVector4 Abbb
    {
        get => Wzzz;
    }

    public Vector4OfVector4 Abba
    {
        get => Wzzw;
    }

    public Vector4OfVector4 Abar
    {
        get => Wzwx;
    }

    public Vector4OfVector4 Abag
    {
        get => Wzwy;
    }

    public Vector4OfVector4 Abab
    {
        get => Wzwz;
    }

    public Vector4OfVector4 Abaa
    {
        get => Wzww;
    }

    public Vector4OfVector4 Aarr
    {
        get => Wwxx;
    }

    public Vector4OfVector4 Aarg
    {
        get => Wwxy;
    }

    public Vector4OfVector4 Aarb
    {
        get => Wwxz;
    }

    public Vector4OfVector4 Aara
    {
        get => Wwxw;
    }

    public Vector4OfVector4 Aagr
    {
        get => Wwyx;
    }

    public Vector4OfVector4 Aagg
    {
        get => Wwyy;
    }

    public Vector4OfVector4 Aagb
    {
        get => Wwyz;
    }

    public Vector4OfVector4 Aaga
    {
        get => Wwyw;
    }

    public Vector4OfVector4 Aabr
    {
        get => Wwzx;
    }

    public Vector4OfVector4 Aabg
    {
        get => Wwzy;
    }

    public Vector4OfVector4 Aabb
    {
        get => Wwzz;
    }

    public Vector4OfVector4 Aaba
    {
        get => Wwzw;
    }

    public Vector4OfVector4 Aaar
    {
        get => Wwwx;
    }

    public Vector4OfVector4 Aaag
    {
        get => Wwwy;
    }

    public Vector4OfVector4 Aaab
    {
        get => Wwwz;
    }

    public Vector4OfVector4 Aaaa
    {
        get => Wwww;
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

    public Vector2OfVector2 Sq
    {
        get => Xw;
        set
        {
            Xw = @value;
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

    public Vector2OfVector2 Tq
    {
        get => Yw;
        set
        {
            Yw = @value;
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

    public Vector2OfVector2 Pq
    {
        get => Zw;
        set
        {
            Zw = @value;
        }
    }

    public Vector2OfVector2 Qs
    {
        get => Wx;
        set
        {
            Wx = @value;
        }
    }

    public Vector2OfVector2 Qt
    {
        get => Wy;
        set
        {
            Wy = @value;
        }
    }

    public Vector2OfVector2 Qp
    {
        get => Wz;
        set
        {
            Wz = @value;
        }
    }

    public Vector2OfVector2 Qq
    {
        get => Ww;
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

    public Vector3OfVector3 Ssq
    {
        get => Xxw;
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

    public Vector3OfVector3 Stq
    {
        get => Xyw;
        set
        {
            Xyw = @value;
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

    public Vector3OfVector3 Spq
    {
        get => Xzw;
        set
        {
            Xzw = @value;
        }
    }

    public Vector3OfVector3 Sqs
    {
        get => Xwx;
    }

    public Vector3OfVector3 Sqt
    {
        get => Xwy;
        set
        {
            Xwy = @value;
        }
    }

    public Vector3OfVector3 Sqp
    {
        get => Xwz;
        set
        {
            Xwz = @value;
        }
    }

    public Vector3OfVector3 Sqq
    {
        get => Xww;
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

    public Vector3OfVector3 Tsq
    {
        get => Yxw;
        set
        {
            Yxw = @value;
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

    public Vector3OfVector3 Ttq
    {
        get => Yyw;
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

    public Vector3OfVector3 Tpq
    {
        get => Yzw;
        set
        {
            Yzw = @value;
        }
    }

    public Vector3OfVector3 Tqs
    {
        get => Ywx;
        set
        {
            Ywx = @value;
        }
    }

    public Vector3OfVector3 Tqt
    {
        get => Ywy;
    }

    public Vector3OfVector3 Tqp
    {
        get => Ywz;
        set
        {
            Ywz = @value;
        }
    }

    public Vector3OfVector3 Tqq
    {
        get => Yww;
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

    public Vector3OfVector3 Psq
    {
        get => Zxw;
        set
        {
            Zxw = @value;
        }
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

    public Vector3OfVector3 Ptq
    {
        get => Zyw;
        set
        {
            Zyw = @value;
        }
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

    public Vector3OfVector3 Ppq
    {
        get => Zzw;
    }

    public Vector3OfVector3 Pqs
    {
        get => Zwx;
        set
        {
            Zwx = @value;
        }
    }

    public Vector3OfVector3 Pqt
    {
        get => Zwy;
        set
        {
            Zwy = @value;
        }
    }

    public Vector3OfVector3 Pqp
    {
        get => Zwz;
    }

    public Vector3OfVector3 Pqq
    {
        get => Zww;
    }

    public Vector3OfVector3 Qss
    {
        get => Wxx;
    }

    public Vector3OfVector3 Qst
    {
        get => Wxy;
        set
        {
            Wxy = @value;
        }
    }

    public Vector3OfVector3 Qsp
    {
        get => Wxz;
        set
        {
            Wxz = @value;
        }
    }

    public Vector3OfVector3 Qsq
    {
        get => Wxw;
    }

    public Vector3OfVector3 Qts
    {
        get => Wyx;
        set
        {
            Wyx = @value;
        }
    }

    public Vector3OfVector3 Qtt
    {
        get => Wyy;
    }

    public Vector3OfVector3 Qtp
    {
        get => Wyz;
        set
        {
            Wyz = @value;
        }
    }

    public Vector3OfVector3 Qtq
    {
        get => Wyw;
    }

    public Vector3OfVector3 Qps
    {
        get => Wzx;
        set
        {
            Wzx = @value;
        }
    }

    public Vector3OfVector3 Qpt
    {
        get => Wzy;
        set
        {
            Wzy = @value;
        }
    }

    public Vector3OfVector3 Qpp
    {
        get => Wzz;
    }

    public Vector3OfVector3 Qpq
    {
        get => Wzw;
    }

    public Vector3OfVector3 Qqs
    {
        get => Wwx;
    }

    public Vector3OfVector3 Qqt
    {
        get => Wwy;
    }

    public Vector3OfVector3 Qqp
    {
        get => Wwz;
    }

    public Vector3OfVector3 Qqq
    {
        get => Www;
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

    public Vector4OfVector4 Sssq
    {
        get => Xxxw;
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

    public Vector4OfVector4 Sstq
    {
        get => Xxyw;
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

    public Vector4OfVector4 Sspq
    {
        get => Xxzw;
    }

    public Vector4OfVector4 Ssqs
    {
        get => Xxwx;
    }

    public Vector4OfVector4 Ssqt
    {
        get => Xxwy;
    }

    public Vector4OfVector4 Ssqp
    {
        get => Xxwz;
    }

    public Vector4OfVector4 Ssqq
    {
        get => Xxww;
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

    public Vector4OfVector4 Stsq
    {
        get => Xyxw;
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

    public Vector4OfVector4 Sttq
    {
        get => Xyyw;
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

    public Vector4OfVector4 Stpq
    {
        get => Xyzw;
        set
        {
            Xyzw = @value;
        }
    }

    public Vector4OfVector4 Stqs
    {
        get => Xywx;
    }

    public Vector4OfVector4 Stqt
    {
        get => Xywy;
    }

    public Vector4OfVector4 Stqp
    {
        get => Xywz;
        set
        {
            Xywz = @value;
        }
    }

    public Vector4OfVector4 Stqq
    {
        get => Xyww;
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

    public Vector4OfVector4 Spsq
    {
        get => Xzxw;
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

    public Vector4OfVector4 Sptq
    {
        get => Xzyw;
        set
        {
            Xzyw = @value;
        }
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

    public Vector4OfVector4 Sppq
    {
        get => Xzzw;
    }

    public Vector4OfVector4 Spqs
    {
        get => Xzwx;
    }

    public Vector4OfVector4 Spqt
    {
        get => Xzwy;
        set
        {
            Xzwy = @value;
        }
    }

    public Vector4OfVector4 Spqp
    {
        get => Xzwz;
    }

    public Vector4OfVector4 Spqq
    {
        get => Xzww;
    }

    public Vector4OfVector4 Sqss
    {
        get => Xwxx;
    }

    public Vector4OfVector4 Sqst
    {
        get => Xwxy;
    }

    public Vector4OfVector4 Sqsp
    {
        get => Xwxz;
    }

    public Vector4OfVector4 Sqsq
    {
        get => Xwxw;
    }

    public Vector4OfVector4 Sqts
    {
        get => Xwyx;
    }

    public Vector4OfVector4 Sqtt
    {
        get => Xwyy;
    }

    public Vector4OfVector4 Sqtp
    {
        get => Xwyz;
        set
        {
            Xwyz = @value;
        }
    }

    public Vector4OfVector4 Sqtq
    {
        get => Xwyw;
    }

    public Vector4OfVector4 Sqps
    {
        get => Xwzx;
    }

    public Vector4OfVector4 Sqpt
    {
        get => Xwzy;
        set
        {
            Xwzy = @value;
        }
    }

    public Vector4OfVector4 Sqpp
    {
        get => Xwzz;
    }

    public Vector4OfVector4 Sqpq
    {
        get => Xwzw;
    }

    public Vector4OfVector4 Sqqs
    {
        get => Xwwx;
    }

    public Vector4OfVector4 Sqqt
    {
        get => Xwwy;
    }

    public Vector4OfVector4 Sqqp
    {
        get => Xwwz;
    }

    public Vector4OfVector4 Sqqq
    {
        get => Xwww;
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

    public Vector4OfVector4 Tssq
    {
        get => Yxxw;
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

    public Vector4OfVector4 Tstq
    {
        get => Yxyw;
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

    public Vector4OfVector4 Tspq
    {
        get => Yxzw;
        set
        {
            Yxzw = @value;
        }
    }

    public Vector4OfVector4 Tsqs
    {
        get => Yxwx;
    }

    public Vector4OfVector4 Tsqt
    {
        get => Yxwy;
    }

    public Vector4OfVector4 Tsqp
    {
        get => Yxwz;
        set
        {
            Yxwz = @value;
        }
    }

    public Vector4OfVector4 Tsqq
    {
        get => Yxww;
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

    public Vector4OfVector4 Ttsq
    {
        get => Yyxw;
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

    public Vector4OfVector4 Tttq
    {
        get => Yyyw;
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

    public Vector4OfVector4 Ttpq
    {
        get => Yyzw;
    }

    public Vector4OfVector4 Ttqs
    {
        get => Yywx;
    }

    public Vector4OfVector4 Ttqt
    {
        get => Yywy;
    }

    public Vector4OfVector4 Ttqp
    {
        get => Yywz;
    }

    public Vector4OfVector4 Ttqq
    {
        get => Yyww;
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

    public Vector4OfVector4 Tpsq
    {
        get => Yzxw;
        set
        {
            Yzxw = @value;
        }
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

    public Vector4OfVector4 Tptq
    {
        get => Yzyw;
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

    public Vector4OfVector4 Tppq
    {
        get => Yzzw;
    }

    public Vector4OfVector4 Tpqs
    {
        get => Yzwx;
        set
        {
            Yzwx = @value;
        }
    }

    public Vector4OfVector4 Tpqt
    {
        get => Yzwy;
    }

    public Vector4OfVector4 Tpqp
    {
        get => Yzwz;
    }

    public Vector4OfVector4 Tpqq
    {
        get => Yzww;
    }

    public Vector4OfVector4 Tqss
    {
        get => Ywxx;
    }

    public Vector4OfVector4 Tqst
    {
        get => Ywxy;
    }

    public Vector4OfVector4 Tqsp
    {
        get => Ywxz;
        set
        {
            Ywxz = @value;
        }
    }

    public Vector4OfVector4 Tqsq
    {
        get => Ywxw;
    }

    public Vector4OfVector4 Tqts
    {
        get => Ywyx;
    }

    public Vector4OfVector4 Tqtt
    {
        get => Ywyy;
    }

    public Vector4OfVector4 Tqtp
    {
        get => Ywyz;
    }

    public Vector4OfVector4 Tqtq
    {
        get => Ywyw;
    }

    public Vector4OfVector4 Tqps
    {
        get => Ywzx;
        set
        {
            Ywzx = @value;
        }
    }

    public Vector4OfVector4 Tqpt
    {
        get => Ywzy;
    }

    public Vector4OfVector4 Tqpp
    {
        get => Ywzz;
    }

    public Vector4OfVector4 Tqpq
    {
        get => Ywzw;
    }

    public Vector4OfVector4 Tqqs
    {
        get => Ywwx;
    }

    public Vector4OfVector4 Tqqt
    {
        get => Ywwy;
    }

    public Vector4OfVector4 Tqqp
    {
        get => Ywwz;
    }

    public Vector4OfVector4 Tqqq
    {
        get => Ywww;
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

    public Vector4OfVector4 Pssq
    {
        get => Zxxw;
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

    public Vector4OfVector4 Pstq
    {
        get => Zxyw;
        set
        {
            Zxyw = @value;
        }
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

    public Vector4OfVector4 Pspq
    {
        get => Zxzw;
    }

    public Vector4OfVector4 Psqs
    {
        get => Zxwx;
    }

    public Vector4OfVector4 Psqt
    {
        get => Zxwy;
        set
        {
            Zxwy = @value;
        }
    }

    public Vector4OfVector4 Psqp
    {
        get => Zxwz;
    }

    public Vector4OfVector4 Psqq
    {
        get => Zxww;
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

    public Vector4OfVector4 Ptsq
    {
        get => Zyxw;
        set
        {
            Zyxw = @value;
        }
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

    public Vector4OfVector4 Pttq
    {
        get => Zyyw;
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

    public Vector4OfVector4 Ptpq
    {
        get => Zyzw;
    }

    public Vector4OfVector4 Ptqs
    {
        get => Zywx;
        set
        {
            Zywx = @value;
        }
    }

    public Vector4OfVector4 Ptqt
    {
        get => Zywy;
    }

    public Vector4OfVector4 Ptqp
    {
        get => Zywz;
    }

    public Vector4OfVector4 Ptqq
    {
        get => Zyww;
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

    public Vector4OfVector4 Ppsq
    {
        get => Zzxw;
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

    public Vector4OfVector4 Pptq
    {
        get => Zzyw;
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

    public Vector4OfVector4 Pppq
    {
        get => Zzzw;
    }

    public Vector4OfVector4 Ppqs
    {
        get => Zzwx;
    }

    public Vector4OfVector4 Ppqt
    {
        get => Zzwy;
    }

    public Vector4OfVector4 Ppqp
    {
        get => Zzwz;
    }

    public Vector4OfVector4 Ppqq
    {
        get => Zzww;
    }

    public Vector4OfVector4 Pqss
    {
        get => Zwxx;
    }

    public Vector4OfVector4 Pqst
    {
        get => Zwxy;
        set
        {
            Zwxy = @value;
        }
    }

    public Vector4OfVector4 Pqsp
    {
        get => Zwxz;
    }

    public Vector4OfVector4 Pqsq
    {
        get => Zwxw;
    }

    public Vector4OfVector4 Pqts
    {
        get => Zwyx;
        set
        {
            Zwyx = @value;
        }
    }

    public Vector4OfVector4 Pqtt
    {
        get => Zwyy;
    }

    public Vector4OfVector4 Pqtp
    {
        get => Zwyz;
    }

    public Vector4OfVector4 Pqtq
    {
        get => Zwyw;
    }

    public Vector4OfVector4 Pqps
    {
        get => Zwzx;
    }

    public Vector4OfVector4 Pqpt
    {
        get => Zwzy;
    }

    public Vector4OfVector4 Pqpp
    {
        get => Zwzz;
    }

    public Vector4OfVector4 Pqpq
    {
        get => Zwzw;
    }

    public Vector4OfVector4 Pqqs
    {
        get => Zwwx;
    }

    public Vector4OfVector4 Pqqt
    {
        get => Zwwy;
    }

    public Vector4OfVector4 Pqqp
    {
        get => Zwwz;
    }

    public Vector4OfVector4 Pqqq
    {
        get => Zwww;
    }

    public Vector4OfVector4 Qsss
    {
        get => Wxxx;
    }

    public Vector4OfVector4 Qsst
    {
        get => Wxxy;
    }

    public Vector4OfVector4 Qssp
    {
        get => Wxxz;
    }

    public Vector4OfVector4 Qssq
    {
        get => Wxxw;
    }

    public Vector4OfVector4 Qsts
    {
        get => Wxyx;
    }

    public Vector4OfVector4 Qstt
    {
        get => Wxyy;
    }

    public Vector4OfVector4 Qstp
    {
        get => Wxyz;
        set
        {
            Wxyz = @value;
        }
    }

    public Vector4OfVector4 Qstq
    {
        get => Wxyw;
    }

    public Vector4OfVector4 Qsps
    {
        get => Wxzx;
    }

    public Vector4OfVector4 Qspt
    {
        get => Wxzy;
        set
        {
            Wxzy = @value;
        }
    }

    public Vector4OfVector4 Qspp
    {
        get => Wxzz;
    }

    public Vector4OfVector4 Qspq
    {
        get => Wxzw;
    }

    public Vector4OfVector4 Qsqs
    {
        get => Wxwx;
    }

    public Vector4OfVector4 Qsqt
    {
        get => Wxwy;
    }

    public Vector4OfVector4 Qsqp
    {
        get => Wxwz;
    }

    public Vector4OfVector4 Qsqq
    {
        get => Wxww;
    }

    public Vector4OfVector4 Qtss
    {
        get => Wyxx;
    }

    public Vector4OfVector4 Qtst
    {
        get => Wyxy;
    }

    public Vector4OfVector4 Qtsp
    {
        get => Wyxz;
        set
        {
            Wyxz = @value;
        }
    }

    public Vector4OfVector4 Qtsq
    {
        get => Wyxw;
    }

    public Vector4OfVector4 Qtts
    {
        get => Wyyx;
    }

    public Vector4OfVector4 Qttt
    {
        get => Wyyy;
    }

    public Vector4OfVector4 Qttp
    {
        get => Wyyz;
    }

    public Vector4OfVector4 Qttq
    {
        get => Wyyw;
    }

    public Vector4OfVector4 Qtps
    {
        get => Wyzx;
        set
        {
            Wyzx = @value;
        }
    }

    public Vector4OfVector4 Qtpt
    {
        get => Wyzy;
    }

    public Vector4OfVector4 Qtpp
    {
        get => Wyzz;
    }

    public Vector4OfVector4 Qtpq
    {
        get => Wyzw;
    }

    public Vector4OfVector4 Qtqs
    {
        get => Wywx;
    }

    public Vector4OfVector4 Qtqt
    {
        get => Wywy;
    }

    public Vector4OfVector4 Qtqp
    {
        get => Wywz;
    }

    public Vector4OfVector4 Qtqq
    {
        get => Wyww;
    }

    public Vector4OfVector4 Qpss
    {
        get => Wzxx;
    }

    public Vector4OfVector4 Qpst
    {
        get => Wzxy;
        set
        {
            Wzxy = @value;
        }
    }

    public Vector4OfVector4 Qpsp
    {
        get => Wzxz;
    }

    public Vector4OfVector4 Qpsq
    {
        get => Wzxw;
    }

    public Vector4OfVector4 Qpts
    {
        get => Wzyx;
        set
        {
            Wzyx = @value;
        }
    }

    public Vector4OfVector4 Qptt
    {
        get => Wzyy;
    }

    public Vector4OfVector4 Qptp
    {
        get => Wzyz;
    }

    public Vector4OfVector4 Qptq
    {
        get => Wzyw;
    }

    public Vector4OfVector4 Qpps
    {
        get => Wzzx;
    }

    public Vector4OfVector4 Qppt
    {
        get => Wzzy;
    }

    public Vector4OfVector4 Qppp
    {
        get => Wzzz;
    }

    public Vector4OfVector4 Qppq
    {
        get => Wzzw;
    }

    public Vector4OfVector4 Qpqs
    {
        get => Wzwx;
    }

    public Vector4OfVector4 Qpqt
    {
        get => Wzwy;
    }

    public Vector4OfVector4 Qpqp
    {
        get => Wzwz;
    }

    public Vector4OfVector4 Qpqq
    {
        get => Wzww;
    }

    public Vector4OfVector4 Qqss
    {
        get => Wwxx;
    }

    public Vector4OfVector4 Qqst
    {
        get => Wwxy;
    }

    public Vector4OfVector4 Qqsp
    {
        get => Wwxz;
    }

    public Vector4OfVector4 Qqsq
    {
        get => Wwxw;
    }

    public Vector4OfVector4 Qqts
    {
        get => Wwyx;
    }

    public Vector4OfVector4 Qqtt
    {
        get => Wwyy;
    }

    public Vector4OfVector4 Qqtp
    {
        get => Wwyz;
    }

    public Vector4OfVector4 Qqtq
    {
        get => Wwyw;
    }

    public Vector4OfVector4 Qqps
    {
        get => Wwzx;
    }

    public Vector4OfVector4 Qqpt
    {
        get => Wwzy;
    }

    public Vector4OfVector4 Qqpp
    {
        get => Wwzz;
    }

    public Vector4OfVector4 Qqpq
    {
        get => Wwzw;
    }

    public Vector4OfVector4 Qqqs
    {
        get => Wwwx;
    }

    public Vector4OfVector4 Qqqt
    {
        get => Wwwy;
    }

    public Vector4OfVector4 Qqqp
    {
        get => Wwwz;
    }

    public Vector4OfVector4 Qqqq
    {
        get => Wwww;
    }

    /// <summary>Access the component of the vector at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return _v4storage[i];
        }
        set
        {
            _v4storage[i] = @value;
        }
    }

    public static bool operator ==(Vector4OfVector4 a, Vector4OfVector4 b) => D.Eq(a, b);
    public static bool operator !=(Vector4OfVector4 a, Vector4OfVector4 b) => !D.Eq(a, b);
}
