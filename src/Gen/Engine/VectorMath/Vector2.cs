// Traducido de src/vector_math/vector2.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>2D column vector.</summary>
public partial class Vector2
{
    public readonly float[] _v2storage;

    /// <summary>Zero vector.</summary>
    public struct CtorZero { }
    public Vector2(CtorZero _)
    {
        this._v2storage = new float[2L];
    }

    /// <summary>Constructs Vector2 with a given [Float32List] as [storage].</summary>
    public struct CtorFromFloat32List { }
    public Vector2(CtorFromFloat32List _, float[] _v2storage)
    {
        this._v2storage = _v2storage;
    }

    /// <summary>
    /// Constructs Vector2 with a [storage] that views given [buffer] starting at
    /// [offset]. [offset] has to be multiple of [Float32List.bytesPerElement].
    /// </summary>
    public struct CtorFromBuffer { }
    public Vector2(CtorFromBuffer _, DartBuffer buffer, long offset)
    {
        this._v2storage = DartTyped.Float32ListView(buffer, offset, 2L);
    }

    /// <summary>Construct a new vector with the specified values.</summary>
    public static Vector2 Create(double x, double y)
    {
        var o1_ = new Vector2(default(Vector2.CtorZero));
        o1_.SetValues(x, y);
        return o1_;
    }

    /// <summary>Initialized with values from [array] starting at [offset].</summary>
    public static Vector2 Array(DartList<double> array, long offset = 0)
    {
        var o2_ = new Vector2(default(Vector2.CtorZero));
        o2_.CopyFromArray(array, offset);
        return o2_;
    }

    /// <summary>Splat [value] into all lanes of the vector.</summary>
    public static Vector2 All(double value)
    {
        var o3_ = new Vector2(default(Vector2.CtorZero));
        o3_.Splat(value);
        return o3_;
    }

    /// <summary>Copy of [other].</summary>
    public static Vector2 Copy(Vector2 other)
    {
        var o4_ = new Vector2(default(Vector2.CtorZero));
        o4_.SetFrom(other);
        return o4_;
    }

    /// <summary>
    /// Generate random vector in the range (0, 0) to (1, 1). You can
    /// optionally pass your own random number generator.
    /// </summary>
    public static Vector2 Random(DartRandom rng = null)
    {
        rng ??= new DartRandom();
        return Vector2.Create(rng.NextDouble(), rng.NextDouble());
    }

    /// <summary>The components of the vector.</summary>
    public float[] Storage
    {
        get => _v2storage;
    }

    /// <summary>Set the values of [result] to the minimum of [a] and [b] for each line.</summary>
    public static void Min(Vector2 a, Vector2 b, Vector2 result)
    {
        var o5_ = result;
        o5_.X = System.Math.Min(a.X, b.X);
        o5_.Y = System.Math.Min(a.Y, b.Y);
    }

    /// <summary>Set the values of [result] to the maximum of [a] and [b] for each line.</summary>
    public static void Max(Vector2 a, Vector2 b, Vector2 result)
    {
        var o6_ = result;
        o6_.X = System.Math.Max(a.X, b.X);
        o6_.Y = System.Math.Max(a.Y, b.Y);
    }

    /// <summary>
    /// Interpolate between [min] and [max] with the amount of [a] using a linear
    /// interpolation and store the values in [result].
    /// </summary>
    public static void Mix(Vector2 min, Vector2 max, double a, Vector2 result)
    {
        var o7_ = result;
        o7_.X = min.X + a * (max.X - min.X);
        o7_.Y = min.Y + a * (max.Y - min.Y);
    }

    /// <summary>Set the values of the vector.</summary>
    public void SetValues(double x_, double y_)
    {
        _v2storage[1] = (float)(y_);
        _v2storage[0] = (float)(x_);
    }

    /// <summary>Zero the vector.</summary>
    public void SetZero()
    {
        _v2storage[1] = (float)(0.0);
        _v2storage[0] = (float)(0.0);
    }

    /// <summary>Set the values by copying them from [other].</summary>
    public void SetFrom(Vector2 other)
    {
        float[] otherStorage = other._v2storage;
        _v2storage[1] = (float)((double)otherStorage[1]);
        _v2storage[0] = (float)((double)otherStorage[0]);
    }

    /// <summary>Splat [arg] into all lanes of the vector.</summary>
    public void Splat(double arg)
    {
        _v2storage[1] = (float)(arg);
        _v2storage[0] = (float)(arg);
    }

    /// <summary>Returns a printable string</summary>
    public override string ToString()
    {
        return $"[{D.S((double)_v2storage[0])},{D.S((double)_v2storage[1])}]";
    }

    /// <summary>Check if two vectors are the same.</summary>
    public override bool Equals(object other)
    {
        return (other is Vector2) && ((double)_v2storage[1] == (double)((Vector2)other)._v2storage[1]) && ((double)_v2storage[0] == (double)((Vector2)other)._v2storage[0]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_v2storage));
    }

    /// <summary>Negate.</summary>
    public static Vector2 operator -(Vector2 a) => a.OpNegate();
    public Vector2 OpNegate()
    {
        var o8_ = Clone();
        o8_.Negate();
        return o8_;
    }

    /// <summary>Subtract two vectors.</summary>
    public static Vector2 operator -(Vector2 a, Vector2 b) => a.OpSubtract(b);
    public Vector2 OpSubtract(Vector2 other)
    {
        var o9_ = Clone();
        o9_.Sub(other);
        return o9_;
    }

    /// <summary>Add two vectors.</summary>
    public static Vector2 operator +(Vector2 a, Vector2 b) => a.OpAdd(b);
    public Vector2 OpAdd(Vector2 other)
    {
        var o10_ = Clone();
        o10_.Add(other);
        return o10_;
    }

    /// <summary>Scale.</summary>
    public static Vector2 operator /(Vector2 a, double b) => a.OpDivide(b);
    public Vector2 OpDivide(double scale)
    {
        var o11_ = Clone();
        o11_.Scale(1.0 / scale);
        return o11_;
    }

    /// <summary>Scale.</summary>
    public static Vector2 operator *(Vector2 a, double b) => a.OpMultiply(b);
    public Vector2 OpMultiply(double scale)
    {
        var o12_ = Clone();
        o12_.Scale(scale);
        return o12_;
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
                _v2storage[1] = (float)((double)_v2storage[1] * l);
                _v2storage[0] = (float)((double)_v2storage[0] * l);
            }
        }
    }

    /// <summary>The squared length of the vector.</summary>
    public double Length2
    {
        get => (double)_v2storage[1] * (double)_v2storage[1] + (double)_v2storage[0] * (double)_v2storage[0];
    }

    /// <summary>Normalize this.</summary>
    public double Normalize()
    {
        double l = Length;
        if (l == 0.0)
        {
            return 0.0;
        }
        double d = 1.0 / l;
        _v2storage[1] = (float)((double)_v2storage[1] * d);
        _v2storage[0] = (float)((double)_v2storage[0] * d);
        return l;
    }

    /// <summary>Normalize this. Returns length of vector before normalization.</summary>
    public double NormalizeLength()
    {
        return Normalize();
    }

    /// <summary>Normalized copy of this.</summary>
    public Vector2 Normalized()
    {
        var o13_ = Clone();
        o13_.Normalize();
        return o13_;
    }

    /// <summary>Normalize vector into [out].</summary>
    public Vector2 NormalizeInto(Vector2 @out)
    {
        var o14_ = @out;
        o14_.SetFrom(this);
        o14_.Normalize();
        return @out;
    }

    /// <summary>Distance from this to [arg]</summary>
    public double DistanceTo(Vector2 arg)
    {
        return System.Math.Sqrt(DistanceToSquared(arg));
    }

    /// <summary>Squared distance from this to [arg]</summary>
    public double DistanceToSquared(Vector2 arg)
    {
        double dx = X - arg.X;
        double dy = Y - arg.Y;
        return dx * dx + dy * dy;
    }

    /// <summary>Returns the angle between this vector and [other] in radians.</summary>
    public double AngleTo(Vector2 other)
    {
        float[] otherStorage = other._v2storage;
        if (((double)_v2storage[1] == (double)otherStorage[1]) && ((double)_v2storage[0] == (double)otherStorage[0]))
        {
            return 0.0;
        }
        double d = Dot(other) / (Length * other.Length);
        return System.Math.Acos(D.Clamp((double)d, -1.0, 1.0));
    }

    /// <summary>Returns the signed angle between this and [other] in radians.</summary>
    public double AngleToSigned(Vector2 other)
    {
        float[] otherStorage = other._v2storage;
        if (((double)_v2storage[1] == (double)otherStorage[1]) && ((double)_v2storage[0] == (double)otherStorage[0]))
        {
            return 0.0;
        }
        double s = Cross(other);
        double c = Dot(other);
        return System.Math.Atan2(s, c);
    }

    /// <summary>Inner product.</summary>
    public double Dot(Vector2 other)
    {
        float[] otherStorage = other._v2storage;
        return (double)_v2storage[1] * (double)otherStorage[1] + (double)_v2storage[0] * (double)otherStorage[0];
    }

    /// <summary>
    /// Transforms this into the product of this as a row vector,
    /// postmultiplied by matrix, [arg].
    /// If [arg] is a rotation matrix, this is a computational shortcut for
    /// applying, the inverse of the transformation.
    ///
    /// </summary>
    public void Postmultiply(Matrix2 arg)
    {
        float[] argStorage = arg.Storage;
        double v1 = (double)_v2storage[1];
        double v0 = (double)_v2storage[0];
        _v2storage[1] = (float)(v0 * (double)argStorage[2] + v1 * (double)argStorage[3]);
        _v2storage[0] = (float)(v0 * (double)argStorage[0] + v1 * (double)argStorage[1]);
    }

    /// <summary>Cross product.</summary>
    public double Cross(Vector2 other)
    {
        float[] otherStorage = other._v2storage;
        return (double)_v2storage[0] * (double)otherStorage[1] - (double)_v2storage[1] * (double)otherStorage[0];
    }

    /// <summary>
    /// Rotate this by 90 degrees then scale it.
    ///
    /// Store result in [out]. Return [out].
    /// </summary>
    public Vector2 ScaleOrthogonalInto(double scale, Vector2 @out)
    {
        @out.SetValues((-scale) * (double)_v2storage[1], scale * (double)_v2storage[0]);
        return @out;
    }

    /// <summary>Reflect this.</summary>
    public void Reflect(Vector2 normal)
    {
        double dotProduct = normal.Dot(this) * 2L;
        _v2storage[1] = (float)((double)_v2storage[1] - ((double)normal._v2storage[1] * dotProduct));
        _v2storage[0] = (float)((double)_v2storage[0] - ((double)normal._v2storage[0] * dotProduct));
    }

    /// <summary>Reflected copy of this.</summary>
    public Vector2 Reflected(Vector2 normal)
    {
        var o15_ = Clone();
        o15_.Reflect(normal);
        return o15_;
    }

    /// <summary>Relative error between this and [correct]</summary>
    public double RelativeError(Vector2 correct)
    {
        return AbsoluteError(correct) / correct.Length;
    }

    /// <summary>Absolute error between this and [correct]</summary>
    public double AbsoluteError(Vector2 correct)
    {
        double yDiff = (double)_v2storage[1] - (double)correct._v2storage[1];
        double xDiff = (double)_v2storage[0] - (double)correct._v2storage[0];
        return System.Math.Sqrt(xDiff * xDiff + yDiff * yDiff);
    }

    /// <summary>True if any component is infinite.</summary>
    public bool IsInfinite
    {
        get => double.IsInfinity((double)_v2storage[1]) || double.IsInfinity((double)_v2storage[0]);
    }

    /// <summary>True if any component is NaN.</summary>
    public bool IsNaN
    {
        get => double.IsNaN((double)_v2storage[1]) || double.IsNaN((double)_v2storage[0]);
    }

    /// <summary>Add [arg] to this.</summary>
    public void Add(Vector2 arg)
    {
        float[] argStorage = arg._v2storage;
        _v2storage[1] = (float)((double)_v2storage[1] + (double)argStorage[1]);
        _v2storage[0] = (float)((double)_v2storage[0] + (double)argStorage[0]);
    }

    /// <summary>Add [arg] scaled by [factor] to this.</summary>
    public void AddScaled(Vector2 arg, double factor)
    {
        float[] argStorage = arg._v2storage;
        _v2storage[1] = (float)((double)_v2storage[1] + ((double)argStorage[1] * factor));
        _v2storage[0] = (float)((double)_v2storage[0] + ((double)argStorage[0] * factor));
    }

    /// <summary>Subtract [arg] from this.</summary>
    public void Sub(Vector2 arg)
    {
        float[] argStorage = arg._v2storage;
        _v2storage[1] = (float)((double)_v2storage[1] - (double)argStorage[1]);
        _v2storage[0] = (float)((double)_v2storage[0] - (double)argStorage[0]);
    }

    /// <summary>Multiply entries in this with entries in [arg].</summary>
    public void Multiply(Vector2 arg)
    {
        float[] argStorage = arg._v2storage;
        _v2storage[1] = (float)((double)_v2storage[1] * (double)argStorage[1]);
        _v2storage[0] = (float)((double)_v2storage[0] * (double)argStorage[0]);
    }

    /// <summary>Divide entries in this with entries in [arg].</summary>
    public void Divide(Vector2 arg)
    {
        float[] argStorage = arg._v2storage;
        _v2storage[1] = (float)((double)_v2storage[1] / (double)argStorage[1]);
        _v2storage[0] = (float)((double)_v2storage[0] / (double)argStorage[0]);
    }

    /// <summary>Scale this by [arg].</summary>
    public void Scale(double arg)
    {
        _v2storage[1] = (float)((double)_v2storage[1] * arg);
        _v2storage[0] = (float)((double)_v2storage[0] * arg);
    }

    /// <summary>Return a copy of this scaled by [arg].</summary>
    public Vector2 Scaled(double arg)
    {
        var o16_ = Clone();
        o16_.Scale(arg);
        return o16_;
    }

    /// <summary>Negate.</summary>
    public void Negate()
    {
        _v2storage[1] = (float)(-(double)_v2storage[1]);
        _v2storage[0] = (float)(-(double)_v2storage[0]);
    }

    /// <summary>Absolute value.</summary>
    public void Absolute()
    {
        _v2storage[1] = (float)(System.Math.Abs((double)_v2storage[1]));
        _v2storage[0] = (float)(System.Math.Abs((double)_v2storage[0]));
    }

    /// <summary>Clamp each entry `n` in this in the range `[min[n]]-[max[n]]`.</summary>
    public void Clamp(Vector2 min, Vector2 max)
    {
        float[] minStorage = min._v2storage;
        float[] maxStorage = max._v2storage;
        _v2storage[1] = (float)(D.Clamp((double)(double)_v2storage[1], (double)minStorage[1], (double)maxStorage[1]));
        _v2storage[0] = (float)(D.Clamp((double)(double)_v2storage[0], (double)minStorage[0], (double)maxStorage[0]));
    }

    /// <summary>Clamp entries this in the range [min]-[max].</summary>
    public void ClampScalar(double min, double max)
    {
        _v2storage[1] = (float)(D.Clamp((double)(double)_v2storage[1], min, max));
        _v2storage[0] = (float)(D.Clamp((double)(double)_v2storage[0], min, max));
    }

    /// <summary>Floor entries in this.</summary>
    public void Floor()
    {
        _v2storage[1] = (float)(System.Math.Floor((double)(double)_v2storage[1]));
        _v2storage[0] = (float)(System.Math.Floor((double)(double)_v2storage[0]));
    }

    /// <summary>Ceil entries in this.</summary>
    public void Ceil()
    {
        _v2storage[1] = (float)(System.Math.Ceiling((double)(double)_v2storage[1]));
        _v2storage[0] = (float)(System.Math.Ceiling((double)(double)_v2storage[0]));
    }

    /// <summary>Round entries in this.</summary>
    public void Round()
    {
        _v2storage[1] = (float)(D.RoundToDouble((double)_v2storage[1]));
        _v2storage[0] = (float)(D.RoundToDouble((double)_v2storage[0]));
    }

    /// <summary>Round entries in this towards zero.</summary>
    public void RoundToZero()
    {
        _v2storage[1] = (float)(((double)_v2storage[1] < 0.0) ? System.Math.Ceiling((double)(double)_v2storage[1]) : System.Math.Floor((double)(double)_v2storage[1]));
        _v2storage[0] = (float)(((double)_v2storage[0] < 0.0) ? System.Math.Ceiling((double)(double)_v2storage[0]) : System.Math.Floor((double)(double)_v2storage[0]));
    }

    /// <summary>Clone of this.</summary>
    public Vector2 Clone()
    {
        return Vector2.Copy(this);
    }

    /// <summary>Copy this into [arg]. Returns [arg].</summary>
    public Vector2 CopyInto(Vector2 arg)
    {
        float[] argStorage = arg._v2storage;
        argStorage[1] = (float)((double)_v2storage[1]);
        argStorage[0] = (float)((double)_v2storage[0]);
        return arg;
    }

    /// <summary>Copies this into [array] starting at [offset].</summary>
    public void CopyIntoArray(DartList<double> array, long offset = 0)
    {
        array[offset + 1] = (double)_v2storage[1];
        array[offset + 0] = (double)_v2storage[0];
    }

    /// <summary>Copies elements from [array] into this starting at [offset].</summary>
    public void CopyFromArray(DartList<double> array, long offset = 0)
    {
        _v2storage[1] = (float)(array[offset + 1]);
        _v2storage[0] = (float)(array[offset + 0]);
    }

    public Vector2 Xx
    {
        get => Vector2.Create((double)_v2storage[0], (double)_v2storage[0]);
    }

    public Vector2 Xy
    {
        get => Vector2.Create((double)_v2storage[0], (double)_v2storage[1]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v2storage[1] = (float)((double)argStorage[1]);
            _v2storage[0] = (float)((double)argStorage[0]);
        }
    }

    public Vector2 Yx
    {
        get => Vector2.Create((double)_v2storage[1], (double)_v2storage[0]);
        set
        {
            float[] argStorage = @value._v2storage;
            _v2storage[1] = (float)((double)argStorage[0]);
            _v2storage[0] = (float)((double)argStorage[1]);
        }
    }

    public Vector2 Yy
    {
        get => Vector2.Create((double)_v2storage[1], (double)_v2storage[1]);
    }

    public Vector3 Xxx
    {
        get => Vector3.Create((double)_v2storage[0], (double)_v2storage[0], (double)_v2storage[0]);
    }

    public Vector3 Xxy
    {
        get => Vector3.Create((double)_v2storage[0], (double)_v2storage[0], (double)_v2storage[1]);
    }

    public Vector3 Xyx
    {
        get => Vector3.Create((double)_v2storage[0], (double)_v2storage[1], (double)_v2storage[0]);
    }

    public Vector3 Xyy
    {
        get => Vector3.Create((double)_v2storage[0], (double)_v2storage[1], (double)_v2storage[1]);
    }

    public Vector3 Yxx
    {
        get => Vector3.Create((double)_v2storage[1], (double)_v2storage[0], (double)_v2storage[0]);
    }

    public Vector3 Yxy
    {
        get => Vector3.Create((double)_v2storage[1], (double)_v2storage[0], (double)_v2storage[1]);
    }

    public Vector3 Yyx
    {
        get => Vector3.Create((double)_v2storage[1], (double)_v2storage[1], (double)_v2storage[0]);
    }

    public Vector3 Yyy
    {
        get => Vector3.Create((double)_v2storage[1], (double)_v2storage[1], (double)_v2storage[1]);
    }

    public Vector4 Xxxx
    {
        get => Vector4.Create((double)_v2storage[0], (double)_v2storage[0], (double)_v2storage[0], (double)_v2storage[0]);
    }

    public Vector4 Xxxy
    {
        get => Vector4.Create((double)_v2storage[0], (double)_v2storage[0], (double)_v2storage[0], (double)_v2storage[1]);
    }

    public Vector4 Xxyx
    {
        get => Vector4.Create((double)_v2storage[0], (double)_v2storage[0], (double)_v2storage[1], (double)_v2storage[0]);
    }

    public Vector4 Xxyy
    {
        get => Vector4.Create((double)_v2storage[0], (double)_v2storage[0], (double)_v2storage[1], (double)_v2storage[1]);
    }

    public Vector4 Xyxx
    {
        get => Vector4.Create((double)_v2storage[0], (double)_v2storage[1], (double)_v2storage[0], (double)_v2storage[0]);
    }

    public Vector4 Xyxy
    {
        get => Vector4.Create((double)_v2storage[0], (double)_v2storage[1], (double)_v2storage[0], (double)_v2storage[1]);
    }

    public Vector4 Xyyx
    {
        get => Vector4.Create((double)_v2storage[0], (double)_v2storage[1], (double)_v2storage[1], (double)_v2storage[0]);
    }

    public Vector4 Xyyy
    {
        get => Vector4.Create((double)_v2storage[0], (double)_v2storage[1], (double)_v2storage[1], (double)_v2storage[1]);
    }

    public Vector4 Yxxx
    {
        get => Vector4.Create((double)_v2storage[1], (double)_v2storage[0], (double)_v2storage[0], (double)_v2storage[0]);
    }

    public Vector4 Yxxy
    {
        get => Vector4.Create((double)_v2storage[1], (double)_v2storage[0], (double)_v2storage[0], (double)_v2storage[1]);
    }

    public Vector4 Yxyx
    {
        get => Vector4.Create((double)_v2storage[1], (double)_v2storage[0], (double)_v2storage[1], (double)_v2storage[0]);
    }

    public Vector4 Yxyy
    {
        get => Vector4.Create((double)_v2storage[1], (double)_v2storage[0], (double)_v2storage[1], (double)_v2storage[1]);
    }

    public Vector4 Yyxx
    {
        get => Vector4.Create((double)_v2storage[1], (double)_v2storage[1], (double)_v2storage[0], (double)_v2storage[0]);
    }

    public Vector4 Yyxy
    {
        get => Vector4.Create((double)_v2storage[1], (double)_v2storage[1], (double)_v2storage[0], (double)_v2storage[1]);
    }

    public Vector4 Yyyx
    {
        get => Vector4.Create((double)_v2storage[1], (double)_v2storage[1], (double)_v2storage[1], (double)_v2storage[0]);
    }

    public Vector4 Yyyy
    {
        get => Vector4.Create((double)_v2storage[1], (double)_v2storage[1], (double)_v2storage[1], (double)_v2storage[1]);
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

    public double X
    {
        get => (double)_v2storage[0];
        set
        {
            _v2storage[0] = (float)(@value);
        }
    }

    public double Y
    {
        get => (double)_v2storage[1];
        set
        {
            _v2storage[1] = (float)(@value);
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

    public Vector3 Rrr
    {
        get => Xxx;
    }

    public Vector3 Rrg
    {
        get => Xxy;
    }

    public Vector3 Rgr
    {
        get => Xyx;
    }

    public Vector3 Rgg
    {
        get => Xyy;
    }

    public Vector3 Grr
    {
        get => Yxx;
    }

    public Vector3 Grg
    {
        get => Yxy;
    }

    public Vector3 Ggr
    {
        get => Yyx;
    }

    public Vector3 Ggg
    {
        get => Yyy;
    }

    public Vector4 Rrrr
    {
        get => Xxxx;
    }

    public Vector4 Rrrg
    {
        get => Xxxy;
    }

    public Vector4 Rrgr
    {
        get => Xxyx;
    }

    public Vector4 Rrgg
    {
        get => Xxyy;
    }

    public Vector4 Rgrr
    {
        get => Xyxx;
    }

    public Vector4 Rgrg
    {
        get => Xyxy;
    }

    public Vector4 Rggr
    {
        get => Xyyx;
    }

    public Vector4 Rggg
    {
        get => Xyyy;
    }

    public Vector4 Grrr
    {
        get => Yxxx;
    }

    public Vector4 Grrg
    {
        get => Yxxy;
    }

    public Vector4 Grgr
    {
        get => Yxyx;
    }

    public Vector4 Grgg
    {
        get => Yxyy;
    }

    public Vector4 Ggrr
    {
        get => Yyxx;
    }

    public Vector4 Ggrg
    {
        get => Yyxy;
    }

    public Vector4 Gggr
    {
        get => Yyyx;
    }

    public Vector4 Gggg
    {
        get => Yyyy;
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

    public Vector3 Sss
    {
        get => Xxx;
    }

    public Vector3 Sst
    {
        get => Xxy;
    }

    public Vector3 Sts
    {
        get => Xyx;
    }

    public Vector3 Stt
    {
        get => Xyy;
    }

    public Vector3 Tss
    {
        get => Yxx;
    }

    public Vector3 Tst
    {
        get => Yxy;
    }

    public Vector3 Tts
    {
        get => Yyx;
    }

    public Vector3 Ttt
    {
        get => Yyy;
    }

    public Vector4 Ssss
    {
        get => Xxxx;
    }

    public Vector4 Ssst
    {
        get => Xxxy;
    }

    public Vector4 Ssts
    {
        get => Xxyx;
    }

    public Vector4 Sstt
    {
        get => Xxyy;
    }

    public Vector4 Stss
    {
        get => Xyxx;
    }

    public Vector4 Stst
    {
        get => Xyxy;
    }

    public Vector4 Stts
    {
        get => Xyyx;
    }

    public Vector4 Sttt
    {
        get => Xyyy;
    }

    public Vector4 Tsss
    {
        get => Yxxx;
    }

    public Vector4 Tsst
    {
        get => Yxxy;
    }

    public Vector4 Tsts
    {
        get => Yxyx;
    }

    public Vector4 Tstt
    {
        get => Yxyy;
    }

    public Vector4 Ttss
    {
        get => Yyxx;
    }

    public Vector4 Ttst
    {
        get => Yyxy;
    }

    public Vector4 Ttts
    {
        get => Yyyx;
    }

    public Vector4 Tttt
    {
        get => Yyyy;
    }

    /// <summary>Access the component of the vector at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return (double)_v2storage[i];
        }
        set
        {
            _v2storage[i] = (float)(@value);
        }
    }

    public static bool operator ==(Vector2 a, Vector2 b) => D.Eq(a, b);
    public static bool operator !=(Vector2 a, Vector2 b) => !D.Eq(a, b);
}
