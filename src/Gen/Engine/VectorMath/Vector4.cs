// Traducido de src/vector_math/vector4.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>4D column vector.</summary>
public partial class Vector4
{
    public readonly float[] _v4storage;

    /// <summary>Zero vector.</summary>
    public struct CtorZero { }
    public Vector4(CtorZero _)
    {
        this._v4storage = new float[4L];
    }

    /// <summary>Constructs Vector4 with given Float32List as [storage].</summary>
    public struct CtorFromFloat32List { }
    public Vector4(CtorFromFloat32List _, float[] _v4storage)
    {
        this._v4storage = _v4storage;
    }

    /// <summary>
    /// Constructs Vector4 with a [storage] that views given [buffer] starting at
    /// [offset]. [offset] has to be multiple of [Float32List.bytesPerElement].
    /// </summary>
    public struct CtorFromBuffer { }
    public Vector4(CtorFromBuffer _, DartBuffer buffer, long offset)
    {
        this._v4storage = DartTyped.Float32ListView(buffer, offset, 4L);
    }

    /// <summary>Construct a new vector with the specified values.</summary>
    public static Vector4 Create(double x, double y, double z, double w)
    {
        var o1_ = new Vector4(default(Vector4.CtorZero));
        o1_.SetValues(x, y, z, w);
        return o1_;
    }

    /// <summary>Initialized with values from [array] starting at [offset].</summary>
    public static Vector4 Array(DartList<double> array, long offset = 0)
    {
        var o2_ = new Vector4(default(Vector4.CtorZero));
        o2_.CopyFromArray(array, offset);
        return o2_;
    }

    /// <summary>Constructs the identity vector.</summary>
    public static Vector4 Identity()
    {
        var o3_ = new Vector4(default(Vector4.CtorZero));
        o3_.SetIdentity();
        return o3_;
    }

    /// <summary>Splat [value] into all lanes of the vector.</summary>
    public static Vector4 All(double value)
    {
        var o4_ = new Vector4(default(Vector4.CtorZero));
        o4_.Splat(value);
        return o4_;
    }

    /// <summary>Copy of [other].</summary>
    public static Vector4 Copy(Vector4 other)
    {
        var o5_ = new Vector4(default(Vector4.CtorZero));
        o5_.SetFrom(other);
        return o5_;
    }

    /// <summary>
    /// Generate random vector in the range (0, 0, 0, 0) to (1, 1, 1, 1). You can
    /// optionally pass your own random number generator.
    /// </summary>
    public static Vector4 Random(DartRandom rng = null)
    {
        rng ??= new DartRandom();
        return Vector4.Create(rng.NextDouble(), rng.NextDouble(), rng.NextDouble(), rng.NextDouble());
    }

    /// <summary>Set the values of [result] to the minimum of [a] and [b] for each line.</summary>
    public static void Min(Vector4 a, Vector4 b, Vector4 result)
    {
        var o6_ = result;
        o6_.X = System.Math.Min(a.X, b.X);
        o6_.Y = System.Math.Min(a.Y, b.Y);
        o6_.Z = System.Math.Min(a.Z, b.Z);
        o6_.W = System.Math.Min(a.W, b.W);
    }

    /// <summary>Set the values of [result] to the maximum of [a] and [b] for each line.</summary>
    public static void Max(Vector4 a, Vector4 b, Vector4 result)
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
    public static void Mix(Vector4 min, Vector4 max, double a, Vector4 result)
    {
        var o8_ = result;
        o8_.X = min.X + a * (max.X - min.X);
        o8_.Y = min.Y + a * (max.Y - min.Y);
        o8_.Z = min.Z + a * (max.Z - min.Z);
        o8_.W = min.W + a * (max.W - min.W);
    }

    /// <summary>The components of the vector.</summary>
    public float[] Storage
    {
        get => _v4storage;
    }

    /// <summary>Set the values of the vector.</summary>
    public void SetValues(double x, double y, double z, double w)
    {
        _v4storage[3] = (float)(w);
        _v4storage[2] = (float)(z);
        _v4storage[1] = (float)(y);
        _v4storage[0] = (float)(x);
    }

    /// <summary>Zero the vector.</summary>
    public void SetZero()
    {
        _v4storage[3] = (float)(0.0);
        _v4storage[2] = (float)(0.0);
        _v4storage[1] = (float)(0.0);
        _v4storage[0] = (float)(0.0);
    }

    /// <summary>Set to the identity vector.</summary>
    public void SetIdentity()
    {
        _v4storage[3] = (float)(1.0);
        _v4storage[2] = (float)(0.0);
        _v4storage[1] = (float)(0.0);
        _v4storage[0] = (float)(0.0);
    }

    /// <summary>Set the values by copying them from [other].</summary>
    public void SetFrom(Vector4 other)
    {
        float[] otherStorage = other._v4storage;
        _v4storage[3] = (float)((double)otherStorage[3]);
        _v4storage[2] = (float)((double)otherStorage[2]);
        _v4storage[1] = (float)((double)otherStorage[1]);
        _v4storage[0] = (float)((double)otherStorage[0]);
    }

    /// <summary>Splat [arg] into all lanes of the vector.</summary>
    public void Splat(double arg)
    {
        _v4storage[3] = (float)(arg);
        _v4storage[2] = (float)(arg);
        _v4storage[1] = (float)(arg);
        _v4storage[0] = (float)(arg);
    }

    /// <summary>Returns a printable string</summary>
    public override string ToString()
    {
        return ($"[{D.S((double)_v4storage[0])},{D.S((double)_v4storage[1])}," + $"{D.S((double)_v4storage[2])},{D.S((double)_v4storage[3])}]");
    }

    /// <summary>Check if two vectors are the same.</summary>
    public override bool Equals(object other)
    {
        return (other is Vector4) && ((double)_v4storage[3] == (double)((Vector4)other)._v4storage[3]) && ((double)_v4storage[2] == (double)((Vector4)other)._v4storage[2]) && ((double)_v4storage[1] == (double)((Vector4)other)._v4storage[1]) && ((double)_v4storage[0] == (double)((Vector4)other)._v4storage[0]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_v4storage));
    }

    /// <summary>Negate.</summary>
    public static Vector4 operator -(Vector4 a) => a.OpNegate();
    public Vector4 OpNegate()
    {
        var o9_ = Clone();
        o9_.Negate();
        return o9_;
    }

    /// <summary>Subtract two vectors.</summary>
    public static Vector4 operator -(Vector4 a, Vector4 b) => a.OpSubtract(b);
    public Vector4 OpSubtract(Vector4 other)
    {
        var o10_ = Clone();
        o10_.Sub(other);
        return o10_;
    }

    /// <summary>Add two vectors.</summary>
    public static Vector4 operator +(Vector4 a, Vector4 b) => a.OpAdd(b);
    public Vector4 OpAdd(Vector4 other)
    {
        var o11_ = Clone();
        o11_.Add(other);
        return o11_;
    }

    /// <summary>Scale.</summary>
    public static Vector4 operator /(Vector4 a, double b) => a.OpDivide(b);
    public Vector4 OpDivide(double scale)
    {
        var o12_ = Clone();
        o12_.Scale(1.0 / scale);
        return o12_;
    }

    /// <summary>Scale.</summary>
    public static Vector4 operator *(Vector4 a, double b) => a.OpMultiply(b);
    public Vector4 OpMultiply(double scale)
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
                _v4storage[3] = (float)((double)_v4storage[3] * l);
                _v4storage[2] = (float)((double)_v4storage[2] * l);
                _v4storage[1] = (float)((double)_v4storage[1] * l);
                _v4storage[0] = (float)((double)_v4storage[0] * l);
            }
        }
    }

    /// <summary>The squared length of the vector.</summary>
    public double Length2
    {
        get => (double)_v4storage[3] * (double)_v4storage[3] + (double)_v4storage[2] * (double)_v4storage[2] + (double)_v4storage[1] * (double)_v4storage[1] + (double)_v4storage[0] * (double)_v4storage[0];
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
        _v4storage[3] = (float)((double)_v4storage[3] * d);
        _v4storage[2] = (float)((double)_v4storage[2] * d);
        _v4storage[1] = (float)((double)_v4storage[1] * d);
        _v4storage[0] = (float)((double)_v4storage[0] * d);
        return l;
    }

    /// <summary>Normalizes this. Returns length of vector before normalization.</summary>
    public double NormalizeLength()
    {
        return Normalize();
    }

    /// <summary>Normalizes copy of this.</summary>
    public Vector4 Normalized()
    {
        var o14_ = Clone();
        o14_.Normalize();
        return o14_;
    }

    /// <summary>Normalize vector into [out].</summary>
    public Vector4 NormalizeInto(Vector4 @out)
    {
        var o15_ = @out;
        o15_.SetFrom(this);
        o15_.Normalize();
        return @out;
    }

    /// <summary>Distance from this to [arg]</summary>
    public double DistanceTo(Vector4 arg)
    {
        return System.Math.Sqrt(DistanceToSquared(arg));
    }

    /// <summary>Squared distance from this to [arg]</summary>
    public double DistanceToSquared(Vector4 arg)
    {
        float[] argStorage = arg._v4storage;
        double dw = (double)_v4storage[3] - (double)argStorage[3];
        double dz = (double)_v4storage[2] - (double)argStorage[2];
        double dy = (double)_v4storage[1] - (double)argStorage[1];
        double dx = (double)_v4storage[0] - (double)argStorage[0];
        return dx * dx + dy * dy + dz * dz + dw * dw;
    }

    /// <summary>Inner product.</summary>
    public double Dot(Vector4 other)
    {
        float[] otherStorage = other._v4storage;
        return (double)_v4storage[3] * (double)otherStorage[3] + (double)_v4storage[2] * (double)otherStorage[2] + (double)_v4storage[1] * (double)otherStorage[1] + (double)_v4storage[0] * (double)otherStorage[0];
    }

    /// <summary>Multiplies this by [arg].</summary>
    public void ApplyMatrix4(Matrix4 arg)
    {
        double v4 = (double)_v4storage[3];
        double v3 = (double)_v4storage[2];
        double v2 = (double)_v4storage[1];
        double v1 = (double)_v4storage[0];
        float[] argStorage = arg._m4storage;
        _v4storage[3] = (float)((double)argStorage[3] * v1 + (double)argStorage[7] * v2 + (double)argStorage[11] * v3 + (double)argStorage[15] * v4);
        _v4storage[2] = (float)((double)argStorage[2] * v1 + (double)argStorage[6] * v2 + (double)argStorage[10] * v3 + (double)argStorage[14] * v4);
        _v4storage[1] = (float)((double)argStorage[1] * v1 + (double)argStorage[5] * v2 + (double)argStorage[9] * v3 + (double)argStorage[13] * v4);
        _v4storage[0] = (float)((double)argStorage[0] * v1 + (double)argStorage[4] * v2 + (double)argStorage[8] * v3 + (double)argStorage[12] * v4);
    }

    /// <summary>Relative error between this and [correct]</summary>
    public double RelativeError(Vector4 correct)
    {
        return (this - correct).Length / correct.Length;
    }

    /// <summary>Absolute error between this and [correct]</summary>
    public double AbsoluteError(Vector4 correct)
    {
        double wDiff = (double)_v4storage[3] - (double)correct._v4storage[3];
        double zDiff = (double)_v4storage[2] - (double)correct._v4storage[2];
        double yDiff = (double)_v4storage[1] - (double)correct._v4storage[1];
        double xDiff = (double)_v4storage[0] - (double)correct._v4storage[0];
        return System.Math.Sqrt(xDiff * xDiff + yDiff * yDiff + zDiff * zDiff + wDiff * wDiff);
    }

    /// <summary>True if any component is infinite.</summary>
    public bool IsInfinite
    {
        get => double.IsInfinity((double)_v4storage[3]) || double.IsInfinity((double)_v4storage[2]) || double.IsInfinity((double)_v4storage[1]) || double.IsInfinity((double)_v4storage[0]);
    }

    /// <summary>True if any component is NaN.</summary>
    public bool IsNaN
    {
        get => double.IsNaN((double)_v4storage[3]) || double.IsNaN((double)_v4storage[2]) || double.IsNaN((double)_v4storage[1]) || double.IsNaN((double)_v4storage[0]);
    }

    public void Add(Vector4 arg)
    {
        float[] argStorage = arg._v4storage;
        _v4storage[3] = (float)((double)_v4storage[3] + (double)argStorage[3]);
        _v4storage[2] = (float)((double)_v4storage[2] + (double)argStorage[2]);
        _v4storage[1] = (float)((double)_v4storage[1] + (double)argStorage[1]);
        _v4storage[0] = (float)((double)_v4storage[0] + (double)argStorage[0]);
    }

    /// <summary>Add [arg] scaled by [factor] to this.</summary>
    public void AddScaled(Vector4 arg, double factor)
    {
        float[] argStorage = arg._v4storage;
        _v4storage[3] = (float)((double)_v4storage[3] + ((double)argStorage[3] * factor));
        _v4storage[2] = (float)((double)_v4storage[2] + ((double)argStorage[2] * factor));
        _v4storage[1] = (float)((double)_v4storage[1] + ((double)argStorage[1] * factor));
        _v4storage[0] = (float)((double)_v4storage[0] + ((double)argStorage[0] * factor));
    }

    /// <summary>Subtract [arg] from this.</summary>
    public void Sub(Vector4 arg)
    {
        float[] argStorage = arg._v4storage;
        _v4storage[3] = (float)((double)_v4storage[3] - (double)argStorage[3]);
        _v4storage[2] = (float)((double)_v4storage[2] - (double)argStorage[2]);
        _v4storage[1] = (float)((double)_v4storage[1] - (double)argStorage[1]);
        _v4storage[0] = (float)((double)_v4storage[0] - (double)argStorage[0]);
    }

    /// <summary>Multiply this by [arg].</summary>
    public void Multiply(Vector4 arg)
    {
        float[] argStorage = arg._v4storage;
        _v4storage[3] = (float)((double)_v4storage[3] * (double)argStorage[3]);
        _v4storage[2] = (float)((double)_v4storage[2] * (double)argStorage[2]);
        _v4storage[1] = (float)((double)_v4storage[1] * (double)argStorage[1]);
        _v4storage[0] = (float)((double)_v4storage[0] * (double)argStorage[0]);
    }

    /// <summary>Divide this by [arg].</summary>
    public void Div(Vector4 arg)
    {
        float[] argStorage = arg._v4storage;
        _v4storage[3] = (float)((double)_v4storage[3] / (double)argStorage[3]);
        _v4storage[2] = (float)((double)_v4storage[2] / (double)argStorage[2]);
        _v4storage[1] = (float)((double)_v4storage[1] / (double)argStorage[1]);
        _v4storage[0] = (float)((double)_v4storage[0] / (double)argStorage[0]);
    }

    /// <summary>Scale this by [arg].</summary>
    public void Scale(double arg)
    {
        _v4storage[3] = (float)((double)_v4storage[3] * arg);
        _v4storage[2] = (float)((double)_v4storage[2] * arg);
        _v4storage[1] = (float)((double)_v4storage[1] * arg);
        _v4storage[0] = (float)((double)_v4storage[0] * arg);
    }

    /// <summary>Create a copy of this scaled by [arg].</summary>
    public Vector4 Scaled(double arg)
    {
        var o16_ = Clone();
        o16_.Scale(arg);
        return o16_;
    }

    /// <summary>Negate this.</summary>
    public void Negate()
    {
        _v4storage[3] = (float)(-(double)_v4storage[3]);
        _v4storage[2] = (float)(-(double)_v4storage[2]);
        _v4storage[1] = (float)(-(double)_v4storage[1]);
        _v4storage[0] = (float)(-(double)_v4storage[0]);
    }

    /// <summary>Set this to the absolute.</summary>
    public void Absolute()
    {
        _v4storage[3] = (float)(System.Math.Abs((double)_v4storage[3]));
        _v4storage[2] = (float)(System.Math.Abs((double)_v4storage[2]));
        _v4storage[1] = (float)(System.Math.Abs((double)_v4storage[1]));
        _v4storage[0] = (float)(System.Math.Abs((double)_v4storage[0]));
    }

    /// <summary>Clamp each entry `n` in this in the range `[min[n]]-[max[n]]`.</summary>
    public void Clamp(Vector4 min, Vector4 max)
    {
        float[] minStorage = min.Storage;
        float[] maxStorage = max.Storage;
        _v4storage[3] = (float)(D.Clamp((double)(double)_v4storage[3], (double)minStorage[3], (double)maxStorage[3]));
        _v4storage[2] = (float)(D.Clamp((double)(double)_v4storage[2], (double)minStorage[2], (double)maxStorage[2]));
        _v4storage[1] = (float)(D.Clamp((double)(double)_v4storage[1], (double)minStorage[1], (double)maxStorage[1]));
        _v4storage[0] = (float)(D.Clamp((double)(double)_v4storage[0], (double)minStorage[0], (double)maxStorage[0]));
    }

    /// <summary>Clamp entries in this in the range [min]-[max].</summary>
    public void ClampScalar(double min, double max)
    {
        _v4storage[3] = (float)(D.Clamp((double)(double)_v4storage[3], min, max));
        _v4storage[2] = (float)(D.Clamp((double)(double)_v4storage[2], min, max));
        _v4storage[1] = (float)(D.Clamp((double)(double)_v4storage[1], min, max));
        _v4storage[0] = (float)(D.Clamp((double)(double)_v4storage[0], min, max));
    }

    /// <summary>Floor entries in this.</summary>
    public void Floor()
    {
        _v4storage[3] = (float)(System.Math.Floor((double)(double)_v4storage[3]));
        _v4storage[2] = (float)(System.Math.Floor((double)(double)_v4storage[2]));
        _v4storage[1] = (float)(System.Math.Floor((double)(double)_v4storage[1]));
        _v4storage[0] = (float)(System.Math.Floor((double)(double)_v4storage[0]));
    }

    /// <summary>Ceil entries in this.</summary>
    public void Ceil()
    {
        _v4storage[3] = (float)(System.Math.Ceiling((double)(double)_v4storage[3]));
        _v4storage[2] = (float)(System.Math.Ceiling((double)(double)_v4storage[2]));
        _v4storage[1] = (float)(System.Math.Ceiling((double)(double)_v4storage[1]));
        _v4storage[0] = (float)(System.Math.Ceiling((double)(double)_v4storage[0]));
    }

    /// <summary>Round entries in this.</summary>
    public void Round()
    {
        _v4storage[3] = (float)(D.RoundToDouble((double)_v4storage[3]));
        _v4storage[2] = (float)(D.RoundToDouble((double)_v4storage[2]));
        _v4storage[1] = (float)(D.RoundToDouble((double)_v4storage[1]));
        _v4storage[0] = (float)(D.RoundToDouble((double)_v4storage[0]));
    }

    /// <summary>Round entries in this towards zero.</summary>
    public void RoundToZero()
    {
        _v4storage[3] = (float)(((double)_v4storage[3] < 0.0) ? System.Math.Ceiling((double)(double)_v4storage[3]) : System.Math.Floor((double)(double)_v4storage[3]));
        _v4storage[2] = (float)(((double)_v4storage[2] < 0.0) ? System.Math.Ceiling((double)(double)_v4storage[2]) : System.Math.Floor((double)(double)_v4storage[2]));
        _v4storage[1] = (float)(((double)_v4storage[1] < 0.0) ? System.Math.Ceiling((double)(double)_v4storage[1]) : System.Math.Floor((double)(double)_v4storage[1]));
        _v4storage[0] = (float)(((double)_v4storage[0] < 0.0) ? System.Math.Ceiling((double)(double)_v4storage[0]) : System.Math.Floor((double)(double)_v4storage[0]));
    }

    /// <summary>Create a copy of this.</summary>
    public Vector4 Clone()
    {
        return Vector4.Copy(this);
    }

    /// <summary>Copy this</summary>
    public Vector4 CopyInto(Vector4 arg)
    {
        float[] argStorage = arg._v4storage;
        argStorage[3] = (float)((double)_v4storage[3]);
        argStorage[2] = (float)((double)_v4storage[2]);
        argStorage[1] = (float)((double)_v4storage[1]);
        argStorage[0] = (float)((double)_v4storage[0]);
        return arg;
    }

    /// <summary>Copies this into [array] starting at [offset].</summary>
    public void CopyIntoArray(DartList<double> array, long offset = 0)
    {
        array[offset + 3] = (double)_v4storage[3];
        array[offset + 2] = (double)_v4storage[2];
        array[offset + 1] = (double)_v4storage[1];
        array[offset + 0] = (double)_v4storage[0];
    }

    /// <summary>Copies elements from [array] into this starting at [offset].</summary>
    public void CopyFromArray(DartList<double> array, long offset = 0)
    {
        _v4storage[3] = (float)(array[offset + 3]);
        _v4storage[2] = (float)(array[offset + 2]);
        _v4storage[1] = (float)(array[offset + 1]);
        _v4storage[0] = (float)(array[offset + 0]);
    }

    public Vector2 Xx
    {
        get => Vector2.Create((double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector2 Xy
    {
        get => Vector2.Create((double)_v4storage[0], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[1] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector2 Xz
    {
        get => Vector2.Create((double)_v4storage[0], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[2] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector2 Xw
    {
        get => Vector2.Create((double)_v4storage[0], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector2 Yx
    {
        get => Vector2.Create((double)_v4storage[1], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[1] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector2 Yy
    {
        get => Vector2.Create((double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector2 Yz
    {
        get => Vector2.Create((double)_v4storage[1], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[2] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[0]);
        }
    }

    public Vector2 Yw
    {
        get => Vector2.Create((double)_v4storage[1], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[0]);
        }
    }

    public Vector2 Zx
    {
        get => Vector2.Create((double)_v4storage[2], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector2 Zy
    {
        get => Vector2.Create((double)_v4storage[2], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[1]);
        }
    }

    public Vector2 Zz
    {
        get => Vector2.Create((double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector2 Zw
    {
        get => Vector2.Create((double)_v4storage[2], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[3] = (float)((double)argStorage[1]);
        }
    }

    public Vector2 Wx
    {
        get => Vector2.Create((double)_v4storage[3], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector2 Wy
    {
        get => Vector2.Create((double)_v4storage[3], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[1]);
        }
    }

    public Vector2 Wz
    {
        get => Vector2.Create((double)_v4storage[3], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[2] = (float)((double)argStorage[1]);
        }
    }

    public Vector2 Ww
    {
        get => Vector2.Create((double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector3 Xxx
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector3 Xxy
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector3 Xxz
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector3 Xxw
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector3 Xyx
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector3 Xyy
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector3 Xyz
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector3 Xyw
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector3 Xzx
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector3 Xzy
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[2] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[2]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector3 Xzz
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector3 Xzw
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[2] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector3 Xwx
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector3 Xwy
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[2]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector3 Xwz
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector3 Xww
    {
        get => Vector3.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector3 Yxx
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector3 Yxy
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector3 Yxz
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector3 Yxw
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector3 Yyx
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector3 Yyy
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector3 Yyz
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector3 Yyw
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector3 Yzx
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[1] = (float)((double)argStorage[0]);
            _v4storage[2] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector3 Yzy
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector3 Yzz
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector3 Yzw
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[2] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[0]);
        }
    }

    public Vector3 Ywx
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector3 Ywy
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector3 Ywz
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[0]);
        }
    }

    public Vector3 Yww
    {
        get => Vector3.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector3 Zxx
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector3 Zxy
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[2]);
        }
    }

    public Vector3 Zxz
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector3 Zxw
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector3 Zyx
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector3 Zyy
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector3 Zyz
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector3 Zyw
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[1]);
        }
    }

    public Vector3 Zzx
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector3 Zzy
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector3 Zzz
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector3 Zzw
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector3 Zwx
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector3 Zwy
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[2]);
        }
    }

    public Vector3 Zwz
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector3 Zww
    {
        get => Vector3.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector3 Wxx
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector3 Wxy
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[2]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector3 Wxz
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector3 Wxw
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector3 Wyx
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[1]);
        }
    }

    public Vector3 Wyy
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector3 Wyz
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[1]);
        }
    }

    public Vector3 Wyw
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector3 Wzx
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[2]);
            _v4storage[2] = (float)((double)argStorage[1]);
        }
    }

    public Vector3 Wzy
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v3storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[2]);
            _v4storage[2] = (float)((double)argStorage[1]);
        }
    }

    public Vector3 Wzz
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector3 Wzw
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector3 Wwx
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector3 Wwy
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector3 Wwz
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector3 Www
    {
        get => Vector3.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Xxxx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Xxxy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Xxxz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Xxxw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Xxyx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Xxyy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Xxyz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Xxyw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Xxzx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Xxzy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Xxzz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Xxzw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Xxwx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Xxwy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Xxwz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Xxww
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Xyxx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Xyxy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Xyxz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Xyxw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Xyyx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Xyyy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Xyyz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Xyyw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Xyzx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Xyzy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Xyzz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Xyzw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector4 Xywx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Xywy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Xywz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[2] = (float)((double)argStorage[3]);
            _v4storage[1] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector4 Xyww
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Xzxx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Xzxy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Xzxz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Xzxw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Xzyx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Xzyy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Xzyz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Xzyw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[2]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector4 Xzzx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Xzzy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Xzzz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Xzzw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Xzwx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Xzwy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[2] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[3]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector4 Xzwz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Xzww
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Xwxx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Xwxy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Xwxz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Xwxw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Xwyx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Xwyy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Xwyz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[2] = (float)((double)argStorage[3]);
            _v4storage[1] = (float)((double)argStorage[2]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector4 Xwyw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Xwzx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Xwzy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[3]);
            _v4storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector4 Xwzz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Xwzw
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Xwwx
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Xwwy
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Xwwz
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Xwww
    {
        get => Vector4.Create((double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Yxxx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Yxxy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Yxxz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Yxxw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Yxyx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Yxyy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Yxyz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Yxyw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Yxzx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Yxzy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Yxzz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Yxzw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector4 Yxwx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Yxwy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Yxwz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[2] = (float)((double)argStorage[3]);
            _v4storage[1] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector4 Yxww
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Yyxx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Yyxy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Yyxz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Yyxw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Yyyx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Yyyy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Yyyz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Yyyw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Yyzx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Yyzy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Yyzz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Yyzw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Yywx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Yywy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Yywz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Yyww
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Yzxx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Yzxy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Yzxz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Yzxw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector4 Yzyx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Yzyy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Yzyz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Yzyw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Yzzx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Yzzy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Yzzz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Yzzw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Yzwx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[2] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[3]);
        }
    }

    public Vector4 Yzwy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Yzwz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Yzww
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Ywxx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Ywxy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Ywxz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[2] = (float)((double)argStorage[3]);
            _v4storage[1] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector4 Ywxw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Ywyx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Ywyy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Ywyz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Ywyw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Ywzx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[0]);
        }
    }

    public Vector4 Ywzy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Ywzz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Ywzw
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Ywwx
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Ywwy
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Ywwz
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Ywww
    {
        get => Vector4.Create((double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Zxxx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Zxxy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Zxxz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Zxxw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Zxyx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Zxyy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Zxyz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Zxyw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[2]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector4 Zxzx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Zxzy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Zxzz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Zxzw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Zxwx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Zxwy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector4 Zxwz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Zxww
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Zyxx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Zyxy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Zyxz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Zyxw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[3]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector4 Zyyx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Zyyy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Zyyz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Zyyw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Zyzx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Zyzy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Zyzz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Zyzw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Zywx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[2]);
            _v4storage[0] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[1]);
        }
    }

    public Vector4 Zywy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Zywz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Zyww
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Zzxx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Zzxy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Zzxz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Zzxw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Zzyx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Zzyy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Zzyz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Zzyw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Zzzx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Zzzy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Zzzz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Zzzw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Zzwx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Zzwy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Zzwz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Zzww
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Zwxx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Zwxy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[1] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector4 Zwxz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Zwxw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Zwyx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[2]);
        }
    }

    public Vector4 Zwyy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Zwyz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Zwyw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Zwzx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Zwzy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Zwzz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Zwzw
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Zwwx
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Zwwy
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Zwwz
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Zwww
    {
        get => Vector4.Create((double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Wxxx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Wxxy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Wxxz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Wxxw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Wxyx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Wxyy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Wxyz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[2] = (float)((double)argStorage[3]);
            _v4storage[1] = (float)((double)argStorage[2]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector4 Wxyw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Wxzx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Wxzy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector4 Wxzz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Wxzw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Wxwx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Wxwy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Wxwz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Wxww
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Wyxx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Wyxy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Wyxz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[2]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[2] = (float)((double)argStorage[3]);
            _v4storage[1] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector4 Wyxw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Wyyx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Wyyy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Wyyz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Wyyw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Wyzx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[2]);
            _v4storage[1] = (float)((double)argStorage[1]);
        }
    }

    public Vector4 Wyzy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Wyzz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Wyzw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Wywx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Wywy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Wywz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Wyww
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Wzxx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Wzxy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[1]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[1] = (float)((double)argStorage[3]);
            _v4storage[2] = (float)((double)argStorage[1]);
            _v4storage[0] = (float)((double)argStorage[2]);
        }
    }

    public Vector4 Wzxz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Wzxw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Wzyx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[0]);
        set
        {
            float[] argStorage = @value._v4storage;
            _v4storage[3] = (float)((double)argStorage[0]);
            _v4storage[0] = (float)((double)argStorage[3]);
            _v4storage[1] = (float)((double)argStorage[2]);
            _v4storage[2] = (float)((double)argStorage[1]);
        }
    }

    public Vector4 Wzyy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Wzyz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Wzyw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Wzzx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Wzzy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Wzzz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Wzzw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Wzwx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Wzwy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Wzwz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Wzww
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[3], (double)_v4storage[3]);
    }

    public Vector4 Wwxx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[0]);
    }

    public Vector4 Wwxy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[1]);
    }

    public Vector4 Wwxz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[2]);
    }

    public Vector4 Wwxw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[0], (double)_v4storage[3]);
    }

    public Vector4 Wwyx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[0]);
    }

    public Vector4 Wwyy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[1]);
    }

    public Vector4 Wwyz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[2]);
    }

    public Vector4 Wwyw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[1], (double)_v4storage[3]);
    }

    public Vector4 Wwzx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[0]);
    }

    public Vector4 Wwzy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[1]);
    }

    public Vector4 Wwzz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[2]);
    }

    public Vector4 Wwzw
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[2], (double)_v4storage[3]);
    }

    public Vector4 Wwwx
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[0]);
    }

    public Vector4 Wwwy
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[1]);
    }

    public Vector4 Wwwz
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[2]);
    }

    public Vector4 Wwww
    {
        get => Vector4.Create((double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[3], (double)_v4storage[3]);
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
        get => (double)_v4storage[0];
        set
        {
            _v4storage[0] = (float)(@value);
        }
    }

    public double Y
    {
        get => (double)_v4storage[1];
        set
        {
            _v4storage[1] = (float)(@value);
        }
    }

    public double Z
    {
        get => (double)_v4storage[2];
        set
        {
            _v4storage[2] = (float)(@value);
        }
    }

    public double W
    {
        get => (double)_v4storage[3];
        set
        {
            _v4storage[3] = (float)(@value);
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

    public Vector2 Ra
    {
        get => Xw;
        set
        {
            Xw = @value;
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

    public Vector2 Ga
    {
        get => Yw;
        set
        {
            Yw = @value;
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

    public Vector2 Ba
    {
        get => Zw;
        set
        {
            Zw = @value;
        }
    }

    public Vector2 Ar
    {
        get => Wx;
        set
        {
            Wx = @value;
        }
    }

    public Vector2 Ag
    {
        get => Wy;
        set
        {
            Wy = @value;
        }
    }

    public Vector2 Ab
    {
        get => Wz;
        set
        {
            Wz = @value;
        }
    }

    public Vector2 Aa
    {
        get => Ww;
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

    public Vector3 Rra
    {
        get => Xxw;
    }

    public Vector3 Rgr
    {
        get => Xyx;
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

    public Vector3 Rga
    {
        get => Xyw;
        set
        {
            Xyw = @value;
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

    public Vector3 Rba
    {
        get => Xzw;
        set
        {
            Xzw = @value;
        }
    }

    public Vector3 Rar
    {
        get => Xwx;
    }

    public Vector3 Rag
    {
        get => Xwy;
        set
        {
            Xwy = @value;
        }
    }

    public Vector3 Rab
    {
        get => Xwz;
        set
        {
            Xwz = @value;
        }
    }

    public Vector3 Raa
    {
        get => Xww;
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

    public Vector3 Gra
    {
        get => Yxw;
        set
        {
            Yxw = @value;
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

    public Vector3 Gga
    {
        get => Yyw;
    }

    public Vector3 Gbr
    {
        get => Yzx;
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

    public Vector3 Gba
    {
        get => Yzw;
        set
        {
            Yzw = @value;
        }
    }

    public Vector3 Gar
    {
        get => Ywx;
        set
        {
            Ywx = @value;
        }
    }

    public Vector3 Gag
    {
        get => Ywy;
    }

    public Vector3 Gab
    {
        get => Ywz;
        set
        {
            Ywz = @value;
        }
    }

    public Vector3 Gaa
    {
        get => Yww;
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

    public Vector3 Bra
    {
        get => Zxw;
        set
        {
            Zxw = @value;
        }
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

    public Vector3 Bga
    {
        get => Zyw;
        set
        {
            Zyw = @value;
        }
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

    public Vector3 Bba
    {
        get => Zzw;
    }

    public Vector3 Bar
    {
        get => Zwx;
        set
        {
            Zwx = @value;
        }
    }

    public Vector3 Bag
    {
        get => Zwy;
        set
        {
            Zwy = @value;
        }
    }

    public Vector3 Bab
    {
        get => Zwz;
    }

    public Vector3 Baa
    {
        get => Zww;
    }

    public Vector3 Arr
    {
        get => Wxx;
    }

    public Vector3 Arg
    {
        get => Wxy;
        set
        {
            Wxy = @value;
        }
    }

    public Vector3 Arb
    {
        get => Wxz;
        set
        {
            Wxz = @value;
        }
    }

    public Vector3 Ara
    {
        get => Wxw;
    }

    public Vector3 Agr
    {
        get => Wyx;
        set
        {
            Wyx = @value;
        }
    }

    public Vector3 Agg
    {
        get => Wyy;
    }

    public Vector3 Agb
    {
        get => Wyz;
        set
        {
            Wyz = @value;
        }
    }

    public Vector3 Aga
    {
        get => Wyw;
    }

    public Vector3 Abr
    {
        get => Wzx;
        set
        {
            Wzx = @value;
        }
    }

    public Vector3 Abg
    {
        get => Wzy;
        set
        {
            Wzy = @value;
        }
    }

    public Vector3 Abb
    {
        get => Wzz;
    }

    public Vector3 Aba
    {
        get => Wzw;
    }

    public Vector3 Aar
    {
        get => Wwx;
    }

    public Vector3 Aag
    {
        get => Wwy;
    }

    public Vector3 Aab
    {
        get => Wwz;
    }

    public Vector3 Aaa
    {
        get => Www;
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

    public Vector4 Rrra
    {
        get => Xxxw;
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

    public Vector4 Rrga
    {
        get => Xxyw;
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

    public Vector4 Rrba
    {
        get => Xxzw;
    }

    public Vector4 Rrar
    {
        get => Xxwx;
    }

    public Vector4 Rrag
    {
        get => Xxwy;
    }

    public Vector4 Rrab
    {
        get => Xxwz;
    }

    public Vector4 Rraa
    {
        get => Xxww;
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

    public Vector4 Rgra
    {
        get => Xyxw;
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

    public Vector4 Rgga
    {
        get => Xyyw;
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

    public Vector4 Rgba
    {
        get => Xyzw;
        set
        {
            Xyzw = @value;
        }
    }

    public Vector4 Rgar
    {
        get => Xywx;
    }

    public Vector4 Rgag
    {
        get => Xywy;
    }

    public Vector4 Rgab
    {
        get => Xywz;
        set
        {
            Xywz = @value;
        }
    }

    public Vector4 Rgaa
    {
        get => Xyww;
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

    public Vector4 Rbra
    {
        get => Xzxw;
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

    public Vector4 Rbga
    {
        get => Xzyw;
        set
        {
            Xzyw = @value;
        }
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

    public Vector4 Rbba
    {
        get => Xzzw;
    }

    public Vector4 Rbar
    {
        get => Xzwx;
    }

    public Vector4 Rbag
    {
        get => Xzwy;
        set
        {
            Xzwy = @value;
        }
    }

    public Vector4 Rbab
    {
        get => Xzwz;
    }

    public Vector4 Rbaa
    {
        get => Xzww;
    }

    public Vector4 Rarr
    {
        get => Xwxx;
    }

    public Vector4 Rarg
    {
        get => Xwxy;
    }

    public Vector4 Rarb
    {
        get => Xwxz;
    }

    public Vector4 Rara
    {
        get => Xwxw;
    }

    public Vector4 Ragr
    {
        get => Xwyx;
    }

    public Vector4 Ragg
    {
        get => Xwyy;
    }

    public Vector4 Ragb
    {
        get => Xwyz;
        set
        {
            Xwyz = @value;
        }
    }

    public Vector4 Raga
    {
        get => Xwyw;
    }

    public Vector4 Rabr
    {
        get => Xwzx;
    }

    public Vector4 Rabg
    {
        get => Xwzy;
        set
        {
            Xwzy = @value;
        }
    }

    public Vector4 Rabb
    {
        get => Xwzz;
    }

    public Vector4 Raba
    {
        get => Xwzw;
    }

    public Vector4 Raar
    {
        get => Xwwx;
    }

    public Vector4 Raag
    {
        get => Xwwy;
    }

    public Vector4 Raab
    {
        get => Xwwz;
    }

    public Vector4 Raaa
    {
        get => Xwww;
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

    public Vector4 Grra
    {
        get => Yxxw;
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

    public Vector4 Grga
    {
        get => Yxyw;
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

    public Vector4 Grba
    {
        get => Yxzw;
        set
        {
            Yxzw = @value;
        }
    }

    public Vector4 Grar
    {
        get => Yxwx;
    }

    public Vector4 Grag
    {
        get => Yxwy;
    }

    public Vector4 Grab
    {
        get => Yxwz;
        set
        {
            Yxwz = @value;
        }
    }

    public Vector4 Graa
    {
        get => Yxww;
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

    public Vector4 Ggra
    {
        get => Yyxw;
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

    public Vector4 Ggga
    {
        get => Yyyw;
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

    public Vector4 Ggba
    {
        get => Yyzw;
    }

    public Vector4 Ggar
    {
        get => Yywx;
    }

    public Vector4 Ggag
    {
        get => Yywy;
    }

    public Vector4 Ggab
    {
        get => Yywz;
    }

    public Vector4 Ggaa
    {
        get => Yyww;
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

    public Vector4 Gbra
    {
        get => Yzxw;
        set
        {
            Yzxw = @value;
        }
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

    public Vector4 Gbga
    {
        get => Yzyw;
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

    public Vector4 Gbba
    {
        get => Yzzw;
    }

    public Vector4 Gbar
    {
        get => Yzwx;
        set
        {
            Yzwx = @value;
        }
    }

    public Vector4 Gbag
    {
        get => Yzwy;
    }

    public Vector4 Gbab
    {
        get => Yzwz;
    }

    public Vector4 Gbaa
    {
        get => Yzww;
    }

    public Vector4 Garr
    {
        get => Ywxx;
    }

    public Vector4 Garg
    {
        get => Ywxy;
    }

    public Vector4 Garb
    {
        get => Ywxz;
        set
        {
            Ywxz = @value;
        }
    }

    public Vector4 Gara
    {
        get => Ywxw;
    }

    public Vector4 Gagr
    {
        get => Ywyx;
    }

    public Vector4 Gagg
    {
        get => Ywyy;
    }

    public Vector4 Gagb
    {
        get => Ywyz;
    }

    public Vector4 Gaga
    {
        get => Ywyw;
    }

    public Vector4 Gabr
    {
        get => Ywzx;
        set
        {
            Ywzx = @value;
        }
    }

    public Vector4 Gabg
    {
        get => Ywzy;
    }

    public Vector4 Gabb
    {
        get => Ywzz;
    }

    public Vector4 Gaba
    {
        get => Ywzw;
    }

    public Vector4 Gaar
    {
        get => Ywwx;
    }

    public Vector4 Gaag
    {
        get => Ywwy;
    }

    public Vector4 Gaab
    {
        get => Ywwz;
    }

    public Vector4 Gaaa
    {
        get => Ywww;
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

    public Vector4 Brra
    {
        get => Zxxw;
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

    public Vector4 Brga
    {
        get => Zxyw;
        set
        {
            Zxyw = @value;
        }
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

    public Vector4 Brba
    {
        get => Zxzw;
    }

    public Vector4 Brar
    {
        get => Zxwx;
    }

    public Vector4 Brag
    {
        get => Zxwy;
        set
        {
            Zxwy = @value;
        }
    }

    public Vector4 Brab
    {
        get => Zxwz;
    }

    public Vector4 Braa
    {
        get => Zxww;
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

    public Vector4 Bgra
    {
        get => Zyxw;
        set
        {
            Zyxw = @value;
        }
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

    public Vector4 Bgga
    {
        get => Zyyw;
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

    public Vector4 Bgba
    {
        get => Zyzw;
    }

    public Vector4 Bgar
    {
        get => Zywx;
        set
        {
            Zywx = @value;
        }
    }

    public Vector4 Bgag
    {
        get => Zywy;
    }

    public Vector4 Bgab
    {
        get => Zywz;
    }

    public Vector4 Bgaa
    {
        get => Zyww;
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

    public Vector4 Bbra
    {
        get => Zzxw;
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

    public Vector4 Bbga
    {
        get => Zzyw;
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

    public Vector4 Bbba
    {
        get => Zzzw;
    }

    public Vector4 Bbar
    {
        get => Zzwx;
    }

    public Vector4 Bbag
    {
        get => Zzwy;
    }

    public Vector4 Bbab
    {
        get => Zzwz;
    }

    public Vector4 Bbaa
    {
        get => Zzww;
    }

    public Vector4 Barr
    {
        get => Zwxx;
    }

    public Vector4 Barg
    {
        get => Zwxy;
        set
        {
            Zwxy = @value;
        }
    }

    public Vector4 Barb
    {
        get => Zwxz;
    }

    public Vector4 Bara
    {
        get => Zwxw;
    }

    public Vector4 Bagr
    {
        get => Zwyx;
        set
        {
            Zwyx = @value;
        }
    }

    public Vector4 Bagg
    {
        get => Zwyy;
    }

    public Vector4 Bagb
    {
        get => Zwyz;
    }

    public Vector4 Baga
    {
        get => Zwyw;
    }

    public Vector4 Babr
    {
        get => Zwzx;
    }

    public Vector4 Babg
    {
        get => Zwzy;
    }

    public Vector4 Babb
    {
        get => Zwzz;
    }

    public Vector4 Baba
    {
        get => Zwzw;
    }

    public Vector4 Baar
    {
        get => Zwwx;
    }

    public Vector4 Baag
    {
        get => Zwwy;
    }

    public Vector4 Baab
    {
        get => Zwwz;
    }

    public Vector4 Baaa
    {
        get => Zwww;
    }

    public Vector4 Arrr
    {
        get => Wxxx;
    }

    public Vector4 Arrg
    {
        get => Wxxy;
    }

    public Vector4 Arrb
    {
        get => Wxxz;
    }

    public Vector4 Arra
    {
        get => Wxxw;
    }

    public Vector4 Argr
    {
        get => Wxyx;
    }

    public Vector4 Argg
    {
        get => Wxyy;
    }

    public Vector4 Argb
    {
        get => Wxyz;
        set
        {
            Wxyz = @value;
        }
    }

    public Vector4 Arga
    {
        get => Wxyw;
    }

    public Vector4 Arbr
    {
        get => Wxzx;
    }

    public Vector4 Arbg
    {
        get => Wxzy;
        set
        {
            Wxzy = @value;
        }
    }

    public Vector4 Arbb
    {
        get => Wxzz;
    }

    public Vector4 Arba
    {
        get => Wxzw;
    }

    public Vector4 Arar
    {
        get => Wxwx;
    }

    public Vector4 Arag
    {
        get => Wxwy;
    }

    public Vector4 Arab
    {
        get => Wxwz;
    }

    public Vector4 Araa
    {
        get => Wxww;
    }

    public Vector4 Agrr
    {
        get => Wyxx;
    }

    public Vector4 Agrg
    {
        get => Wyxy;
    }

    public Vector4 Agrb
    {
        get => Wyxz;
        set
        {
            Wyxz = @value;
        }
    }

    public Vector4 Agra
    {
        get => Wyxw;
    }

    public Vector4 Aggr
    {
        get => Wyyx;
    }

    public Vector4 Aggg
    {
        get => Wyyy;
    }

    public Vector4 Aggb
    {
        get => Wyyz;
    }

    public Vector4 Agga
    {
        get => Wyyw;
    }

    public Vector4 Agbr
    {
        get => Wyzx;
        set
        {
            Wyzx = @value;
        }
    }

    public Vector4 Agbg
    {
        get => Wyzy;
    }

    public Vector4 Agbb
    {
        get => Wyzz;
    }

    public Vector4 Agba
    {
        get => Wyzw;
    }

    public Vector4 Agar
    {
        get => Wywx;
    }

    public Vector4 Agag
    {
        get => Wywy;
    }

    public Vector4 Agab
    {
        get => Wywz;
    }

    public Vector4 Agaa
    {
        get => Wyww;
    }

    public Vector4 Abrr
    {
        get => Wzxx;
    }

    public Vector4 Abrg
    {
        get => Wzxy;
        set
        {
            Wzxy = @value;
        }
    }

    public Vector4 Abrb
    {
        get => Wzxz;
    }

    public Vector4 Abra
    {
        get => Wzxw;
    }

    public Vector4 Abgr
    {
        get => Wzyx;
        set
        {
            Wzyx = @value;
        }
    }

    public Vector4 Abgg
    {
        get => Wzyy;
    }

    public Vector4 Abgb
    {
        get => Wzyz;
    }

    public Vector4 Abga
    {
        get => Wzyw;
    }

    public Vector4 Abbr
    {
        get => Wzzx;
    }

    public Vector4 Abbg
    {
        get => Wzzy;
    }

    public Vector4 Abbb
    {
        get => Wzzz;
    }

    public Vector4 Abba
    {
        get => Wzzw;
    }

    public Vector4 Abar
    {
        get => Wzwx;
    }

    public Vector4 Abag
    {
        get => Wzwy;
    }

    public Vector4 Abab
    {
        get => Wzwz;
    }

    public Vector4 Abaa
    {
        get => Wzww;
    }

    public Vector4 Aarr
    {
        get => Wwxx;
    }

    public Vector4 Aarg
    {
        get => Wwxy;
    }

    public Vector4 Aarb
    {
        get => Wwxz;
    }

    public Vector4 Aara
    {
        get => Wwxw;
    }

    public Vector4 Aagr
    {
        get => Wwyx;
    }

    public Vector4 Aagg
    {
        get => Wwyy;
    }

    public Vector4 Aagb
    {
        get => Wwyz;
    }

    public Vector4 Aaga
    {
        get => Wwyw;
    }

    public Vector4 Aabr
    {
        get => Wwzx;
    }

    public Vector4 Aabg
    {
        get => Wwzy;
    }

    public Vector4 Aabb
    {
        get => Wwzz;
    }

    public Vector4 Aaba
    {
        get => Wwzw;
    }

    public Vector4 Aaar
    {
        get => Wwwx;
    }

    public Vector4 Aaag
    {
        get => Wwwy;
    }

    public Vector4 Aaab
    {
        get => Wwwz;
    }

    public Vector4 Aaaa
    {
        get => Wwww;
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

    public Vector2 Sq
    {
        get => Xw;
        set
        {
            Xw = @value;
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

    public Vector2 Tq
    {
        get => Yw;
        set
        {
            Yw = @value;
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

    public Vector2 Pq
    {
        get => Zw;
        set
        {
            Zw = @value;
        }
    }

    public Vector2 Qs
    {
        get => Wx;
        set
        {
            Wx = @value;
        }
    }

    public Vector2 Qt
    {
        get => Wy;
        set
        {
            Wy = @value;
        }
    }

    public Vector2 Qp
    {
        get => Wz;
        set
        {
            Wz = @value;
        }
    }

    public Vector2 Qq
    {
        get => Ww;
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

    public Vector3 Ssq
    {
        get => Xxw;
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

    public Vector3 Stq
    {
        get => Xyw;
        set
        {
            Xyw = @value;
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

    public Vector3 Spq
    {
        get => Xzw;
        set
        {
            Xzw = @value;
        }
    }

    public Vector3 Sqs
    {
        get => Xwx;
    }

    public Vector3 Sqt
    {
        get => Xwy;
        set
        {
            Xwy = @value;
        }
    }

    public Vector3 Sqp
    {
        get => Xwz;
        set
        {
            Xwz = @value;
        }
    }

    public Vector3 Sqq
    {
        get => Xww;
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

    public Vector3 Tsq
    {
        get => Yxw;
        set
        {
            Yxw = @value;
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

    public Vector3 Ttq
    {
        get => Yyw;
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

    public Vector3 Tpq
    {
        get => Yzw;
        set
        {
            Yzw = @value;
        }
    }

    public Vector3 Tqs
    {
        get => Ywx;
        set
        {
            Ywx = @value;
        }
    }

    public Vector3 Tqt
    {
        get => Ywy;
    }

    public Vector3 Tqp
    {
        get => Ywz;
        set
        {
            Ywz = @value;
        }
    }

    public Vector3 Tqq
    {
        get => Yww;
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

    public Vector3 Psq
    {
        get => Zxw;
        set
        {
            Zxw = @value;
        }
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

    public Vector3 Ptq
    {
        get => Zyw;
        set
        {
            Zyw = @value;
        }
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

    public Vector3 Ppq
    {
        get => Zzw;
    }

    public Vector3 Pqs
    {
        get => Zwx;
        set
        {
            Zwx = @value;
        }
    }

    public Vector3 Pqt
    {
        get => Zwy;
        set
        {
            Zwy = @value;
        }
    }

    public Vector3 Pqp
    {
        get => Zwz;
    }

    public Vector3 Pqq
    {
        get => Zww;
    }

    public Vector3 Qss
    {
        get => Wxx;
    }

    public Vector3 Qst
    {
        get => Wxy;
        set
        {
            Wxy = @value;
        }
    }

    public Vector3 Qsp
    {
        get => Wxz;
        set
        {
            Wxz = @value;
        }
    }

    public Vector3 Qsq
    {
        get => Wxw;
    }

    public Vector3 Qts
    {
        get => Wyx;
        set
        {
            Wyx = @value;
        }
    }

    public Vector3 Qtt
    {
        get => Wyy;
    }

    public Vector3 Qtp
    {
        get => Wyz;
        set
        {
            Wyz = @value;
        }
    }

    public Vector3 Qtq
    {
        get => Wyw;
    }

    public Vector3 Qps
    {
        get => Wzx;
        set
        {
            Wzx = @value;
        }
    }

    public Vector3 Qpt
    {
        get => Wzy;
        set
        {
            Wzy = @value;
        }
    }

    public Vector3 Qpp
    {
        get => Wzz;
    }

    public Vector3 Qpq
    {
        get => Wzw;
    }

    public Vector3 Qqs
    {
        get => Wwx;
    }

    public Vector3 Qqt
    {
        get => Wwy;
    }

    public Vector3 Qqp
    {
        get => Wwz;
    }

    public Vector3 Qqq
    {
        get => Www;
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

    public Vector4 Sssq
    {
        get => Xxxw;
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

    public Vector4 Sstq
    {
        get => Xxyw;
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

    public Vector4 Sspq
    {
        get => Xxzw;
    }

    public Vector4 Ssqs
    {
        get => Xxwx;
    }

    public Vector4 Ssqt
    {
        get => Xxwy;
    }

    public Vector4 Ssqp
    {
        get => Xxwz;
    }

    public Vector4 Ssqq
    {
        get => Xxww;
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

    public Vector4 Stsq
    {
        get => Xyxw;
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

    public Vector4 Sttq
    {
        get => Xyyw;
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

    public Vector4 Stpq
    {
        get => Xyzw;
        set
        {
            Xyzw = @value;
        }
    }

    public Vector4 Stqs
    {
        get => Xywx;
    }

    public Vector4 Stqt
    {
        get => Xywy;
    }

    public Vector4 Stqp
    {
        get => Xywz;
        set
        {
            Xywz = @value;
        }
    }

    public Vector4 Stqq
    {
        get => Xyww;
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

    public Vector4 Spsq
    {
        get => Xzxw;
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

    public Vector4 Sptq
    {
        get => Xzyw;
        set
        {
            Xzyw = @value;
        }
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

    public Vector4 Sppq
    {
        get => Xzzw;
    }

    public Vector4 Spqs
    {
        get => Xzwx;
    }

    public Vector4 Spqt
    {
        get => Xzwy;
        set
        {
            Xzwy = @value;
        }
    }

    public Vector4 Spqp
    {
        get => Xzwz;
    }

    public Vector4 Spqq
    {
        get => Xzww;
    }

    public Vector4 Sqss
    {
        get => Xwxx;
    }

    public Vector4 Sqst
    {
        get => Xwxy;
    }

    public Vector4 Sqsp
    {
        get => Xwxz;
    }

    public Vector4 Sqsq
    {
        get => Xwxw;
    }

    public Vector4 Sqts
    {
        get => Xwyx;
    }

    public Vector4 Sqtt
    {
        get => Xwyy;
    }

    public Vector4 Sqtp
    {
        get => Xwyz;
        set
        {
            Xwyz = @value;
        }
    }

    public Vector4 Sqtq
    {
        get => Xwyw;
    }

    public Vector4 Sqps
    {
        get => Xwzx;
    }

    public Vector4 Sqpt
    {
        get => Xwzy;
        set
        {
            Xwzy = @value;
        }
    }

    public Vector4 Sqpp
    {
        get => Xwzz;
    }

    public Vector4 Sqpq
    {
        get => Xwzw;
    }

    public Vector4 Sqqs
    {
        get => Xwwx;
    }

    public Vector4 Sqqt
    {
        get => Xwwy;
    }

    public Vector4 Sqqp
    {
        get => Xwwz;
    }

    public Vector4 Sqqq
    {
        get => Xwww;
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

    public Vector4 Tssq
    {
        get => Yxxw;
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

    public Vector4 Tstq
    {
        get => Yxyw;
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

    public Vector4 Tspq
    {
        get => Yxzw;
        set
        {
            Yxzw = @value;
        }
    }

    public Vector4 Tsqs
    {
        get => Yxwx;
    }

    public Vector4 Tsqt
    {
        get => Yxwy;
    }

    public Vector4 Tsqp
    {
        get => Yxwz;
        set
        {
            Yxwz = @value;
        }
    }

    public Vector4 Tsqq
    {
        get => Yxww;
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

    public Vector4 Ttsq
    {
        get => Yyxw;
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

    public Vector4 Tttq
    {
        get => Yyyw;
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

    public Vector4 Ttpq
    {
        get => Yyzw;
    }

    public Vector4 Ttqs
    {
        get => Yywx;
    }

    public Vector4 Ttqt
    {
        get => Yywy;
    }

    public Vector4 Ttqp
    {
        get => Yywz;
    }

    public Vector4 Ttqq
    {
        get => Yyww;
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

    public Vector4 Tpsq
    {
        get => Yzxw;
        set
        {
            Yzxw = @value;
        }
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

    public Vector4 Tptq
    {
        get => Yzyw;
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

    public Vector4 Tppq
    {
        get => Yzzw;
    }

    public Vector4 Tpqs
    {
        get => Yzwx;
        set
        {
            Yzwx = @value;
        }
    }

    public Vector4 Tpqt
    {
        get => Yzwy;
    }

    public Vector4 Tpqp
    {
        get => Yzwz;
    }

    public Vector4 Tpqq
    {
        get => Yzww;
    }

    public Vector4 Tqss
    {
        get => Ywxx;
    }

    public Vector4 Tqst
    {
        get => Ywxy;
    }

    public Vector4 Tqsp
    {
        get => Ywxz;
        set
        {
            Ywxz = @value;
        }
    }

    public Vector4 Tqsq
    {
        get => Ywxw;
    }

    public Vector4 Tqts
    {
        get => Ywyx;
    }

    public Vector4 Tqtt
    {
        get => Ywyy;
    }

    public Vector4 Tqtp
    {
        get => Ywyz;
    }

    public Vector4 Tqtq
    {
        get => Ywyw;
    }

    public Vector4 Tqps
    {
        get => Ywzx;
        set
        {
            Ywzx = @value;
        }
    }

    public Vector4 Tqpt
    {
        get => Ywzy;
    }

    public Vector4 Tqpp
    {
        get => Ywzz;
    }

    public Vector4 Tqpq
    {
        get => Ywzw;
    }

    public Vector4 Tqqs
    {
        get => Ywwx;
    }

    public Vector4 Tqqt
    {
        get => Ywwy;
    }

    public Vector4 Tqqp
    {
        get => Ywwz;
    }

    public Vector4 Tqqq
    {
        get => Ywww;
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

    public Vector4 Pssq
    {
        get => Zxxw;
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

    public Vector4 Pstq
    {
        get => Zxyw;
        set
        {
            Zxyw = @value;
        }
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

    public Vector4 Pspq
    {
        get => Zxzw;
    }

    public Vector4 Psqs
    {
        get => Zxwx;
    }

    public Vector4 Psqt
    {
        get => Zxwy;
        set
        {
            Zxwy = @value;
        }
    }

    public Vector4 Psqp
    {
        get => Zxwz;
    }

    public Vector4 Psqq
    {
        get => Zxww;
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

    public Vector4 Ptsq
    {
        get => Zyxw;
        set
        {
            Zyxw = @value;
        }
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

    public Vector4 Pttq
    {
        get => Zyyw;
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

    public Vector4 Ptpq
    {
        get => Zyzw;
    }

    public Vector4 Ptqs
    {
        get => Zywx;
        set
        {
            Zywx = @value;
        }
    }

    public Vector4 Ptqt
    {
        get => Zywy;
    }

    public Vector4 Ptqp
    {
        get => Zywz;
    }

    public Vector4 Ptqq
    {
        get => Zyww;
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

    public Vector4 Ppsq
    {
        get => Zzxw;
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

    public Vector4 Pptq
    {
        get => Zzyw;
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

    public Vector4 Pppq
    {
        get => Zzzw;
    }

    public Vector4 Ppqs
    {
        get => Zzwx;
    }

    public Vector4 Ppqt
    {
        get => Zzwy;
    }

    public Vector4 Ppqp
    {
        get => Zzwz;
    }

    public Vector4 Ppqq
    {
        get => Zzww;
    }

    public Vector4 Pqss
    {
        get => Zwxx;
    }

    public Vector4 Pqst
    {
        get => Zwxy;
        set
        {
            Zwxy = @value;
        }
    }

    public Vector4 Pqsp
    {
        get => Zwxz;
    }

    public Vector4 Pqsq
    {
        get => Zwxw;
    }

    public Vector4 Pqts
    {
        get => Zwyx;
        set
        {
            Zwyx = @value;
        }
    }

    public Vector4 Pqtt
    {
        get => Zwyy;
    }

    public Vector4 Pqtp
    {
        get => Zwyz;
    }

    public Vector4 Pqtq
    {
        get => Zwyw;
    }

    public Vector4 Pqps
    {
        get => Zwzx;
    }

    public Vector4 Pqpt
    {
        get => Zwzy;
    }

    public Vector4 Pqpp
    {
        get => Zwzz;
    }

    public Vector4 Pqpq
    {
        get => Zwzw;
    }

    public Vector4 Pqqs
    {
        get => Zwwx;
    }

    public Vector4 Pqqt
    {
        get => Zwwy;
    }

    public Vector4 Pqqp
    {
        get => Zwwz;
    }

    public Vector4 Pqqq
    {
        get => Zwww;
    }

    public Vector4 Qsss
    {
        get => Wxxx;
    }

    public Vector4 Qsst
    {
        get => Wxxy;
    }

    public Vector4 Qssp
    {
        get => Wxxz;
    }

    public Vector4 Qssq
    {
        get => Wxxw;
    }

    public Vector4 Qsts
    {
        get => Wxyx;
    }

    public Vector4 Qstt
    {
        get => Wxyy;
    }

    public Vector4 Qstp
    {
        get => Wxyz;
        set
        {
            Wxyz = @value;
        }
    }

    public Vector4 Qstq
    {
        get => Wxyw;
    }

    public Vector4 Qsps
    {
        get => Wxzx;
    }

    public Vector4 Qspt
    {
        get => Wxzy;
        set
        {
            Wxzy = @value;
        }
    }

    public Vector4 Qspp
    {
        get => Wxzz;
    }

    public Vector4 Qspq
    {
        get => Wxzw;
    }

    public Vector4 Qsqs
    {
        get => Wxwx;
    }

    public Vector4 Qsqt
    {
        get => Wxwy;
    }

    public Vector4 Qsqp
    {
        get => Wxwz;
    }

    public Vector4 Qsqq
    {
        get => Wxww;
    }

    public Vector4 Qtss
    {
        get => Wyxx;
    }

    public Vector4 Qtst
    {
        get => Wyxy;
    }

    public Vector4 Qtsp
    {
        get => Wyxz;
        set
        {
            Wyxz = @value;
        }
    }

    public Vector4 Qtsq
    {
        get => Wyxw;
    }

    public Vector4 Qtts
    {
        get => Wyyx;
    }

    public Vector4 Qttt
    {
        get => Wyyy;
    }

    public Vector4 Qttp
    {
        get => Wyyz;
    }

    public Vector4 Qttq
    {
        get => Wyyw;
    }

    public Vector4 Qtps
    {
        get => Wyzx;
        set
        {
            Wyzx = @value;
        }
    }

    public Vector4 Qtpt
    {
        get => Wyzy;
    }

    public Vector4 Qtpp
    {
        get => Wyzz;
    }

    public Vector4 Qtpq
    {
        get => Wyzw;
    }

    public Vector4 Qtqs
    {
        get => Wywx;
    }

    public Vector4 Qtqt
    {
        get => Wywy;
    }

    public Vector4 Qtqp
    {
        get => Wywz;
    }

    public Vector4 Qtqq
    {
        get => Wyww;
    }

    public Vector4 Qpss
    {
        get => Wzxx;
    }

    public Vector4 Qpst
    {
        get => Wzxy;
        set
        {
            Wzxy = @value;
        }
    }

    public Vector4 Qpsp
    {
        get => Wzxz;
    }

    public Vector4 Qpsq
    {
        get => Wzxw;
    }

    public Vector4 Qpts
    {
        get => Wzyx;
        set
        {
            Wzyx = @value;
        }
    }

    public Vector4 Qptt
    {
        get => Wzyy;
    }

    public Vector4 Qptp
    {
        get => Wzyz;
    }

    public Vector4 Qptq
    {
        get => Wzyw;
    }

    public Vector4 Qpps
    {
        get => Wzzx;
    }

    public Vector4 Qppt
    {
        get => Wzzy;
    }

    public Vector4 Qppp
    {
        get => Wzzz;
    }

    public Vector4 Qppq
    {
        get => Wzzw;
    }

    public Vector4 Qpqs
    {
        get => Wzwx;
    }

    public Vector4 Qpqt
    {
        get => Wzwy;
    }

    public Vector4 Qpqp
    {
        get => Wzwz;
    }

    public Vector4 Qpqq
    {
        get => Wzww;
    }

    public Vector4 Qqss
    {
        get => Wwxx;
    }

    public Vector4 Qqst
    {
        get => Wwxy;
    }

    public Vector4 Qqsp
    {
        get => Wwxz;
    }

    public Vector4 Qqsq
    {
        get => Wwxw;
    }

    public Vector4 Qqts
    {
        get => Wwyx;
    }

    public Vector4 Qqtt
    {
        get => Wwyy;
    }

    public Vector4 Qqtp
    {
        get => Wwyz;
    }

    public Vector4 Qqtq
    {
        get => Wwyw;
    }

    public Vector4 Qqps
    {
        get => Wwzx;
    }

    public Vector4 Qqpt
    {
        get => Wwzy;
    }

    public Vector4 Qqpp
    {
        get => Wwzz;
    }

    public Vector4 Qqpq
    {
        get => Wwzw;
    }

    public Vector4 Qqqs
    {
        get => Wwwx;
    }

    public Vector4 Qqqt
    {
        get => Wwwy;
    }

    public Vector4 Qqqp
    {
        get => Wwwz;
    }

    public Vector4 Qqqq
    {
        get => Wwww;
    }

    /// <summary>Access the component of the vector at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return (double)_v4storage[i];
        }
        set
        {
            _v4storage[i] = (float)(@value);
        }
    }

    public static bool operator ==(Vector4 a, Vector4 b) => D.Eq(a, b);
    public static bool operator !=(Vector4 a, Vector4 b) => !D.Eq(a, b);
}
