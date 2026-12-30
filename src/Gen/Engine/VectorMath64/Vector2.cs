// Traducido de src/vector_math_64/vector2.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>2D column vector.</summary>
public partial class Vector2OfVector2
{
    public readonly double[] _v2storage;

    /// <summary>Zero vector.</summary>
    public struct CtorZero { }
    public Vector2OfVector2(CtorZero _)
    {
        this._v2storage = new double[2L];
    }

    /// <summary>Constructs Vector2 with a given [Float64List] as [storage].</summary>
    public struct CtorFromFloat64List { }
    public Vector2OfVector2(CtorFromFloat64List _, double[] _v2storage)
    {
        this._v2storage = _v2storage;
    }

    /// <summary>
    /// Constructs Vector2 with a [storage] that views given [buffer] starting at
    /// [offset]. [offset] has to be multiple of [Float64List.bytesPerElement].
    /// </summary>
    public struct CtorFromBuffer { }
    public Vector2OfVector2(CtorFromBuffer _, DartBuffer buffer, long offset)
    {
        this._v2storage = DartTyped.Float64ListView(buffer, offset, 2L);
    }

    /// <summary>Construct a new vector with the specified values.</summary>
    public static Vector2OfVector2 Create(double x, double y)
    {
        var o1_ = new Vector2OfVector2(default(Vector2OfVector2.CtorZero));
        o1_.SetValues(x, y);
        return o1_;
    }

    /// <summary>Initialized with values from [array] starting at [offset].</summary>
    public static Vector2OfVector2 Array(DartList<double> array, long offset = 0)
    {
        var o2_ = new Vector2OfVector2(default(Vector2OfVector2.CtorZero));
        o2_.CopyFromArray(array, offset);
        return o2_;
    }

    /// <summary>Splat [value] into all lanes of the vector.</summary>
    public static Vector2OfVector2 All(double value)
    {
        var o3_ = new Vector2OfVector2(default(Vector2OfVector2.CtorZero));
        o3_.Splat(value);
        return o3_;
    }

    /// <summary>Copy of [other].</summary>
    public static Vector2OfVector2 Copy(Vector2OfVector2 other)
    {
        var o4_ = new Vector2OfVector2(default(Vector2OfVector2.CtorZero));
        o4_.SetFrom(other);
        return o4_;
    }

    /// <summary>
    /// Generate random vector in the range (0, 0) to (1, 1). You can
    /// optionally pass your own random number generator.
    /// </summary>
    public static Vector2OfVector2 Random(DartRandom rng = null)
    {
        rng ??= new DartRandom();
        return Vector2OfVector2.Create(rng.NextDouble(), rng.NextDouble());
    }

    /// <summary>The components of the vector.</summary>
    public double[] Storage
    {
        get => _v2storage;
    }

    /// <summary>Set the values of [result] to the minimum of [a] and [b] for each line.</summary>
    public static void Min(Vector2OfVector2 a, Vector2OfVector2 b, Vector2OfVector2 result)
    {
        var o5_ = result;
        o5_.X = System.Math.Min(a.X, b.X);
        o5_.Y = System.Math.Min(a.Y, b.Y);
    }

    /// <summary>Set the values of [result] to the maximum of [a] and [b] for each line.</summary>
    public static void Max(Vector2OfVector2 a, Vector2OfVector2 b, Vector2OfVector2 result)
    {
        var o6_ = result;
        o6_.X = System.Math.Max(a.X, b.X);
        o6_.Y = System.Math.Max(a.Y, b.Y);
    }

    /// <summary>
    /// Interpolate between [min] and [max] with the amount of [a] using a linear
    /// interpolation and store the values in [result].
    /// </summary>
    public static void Mix(Vector2OfVector2 min, Vector2OfVector2 max, double a, Vector2OfVector2 result)
    {
        var o7_ = result;
        o7_.X = min.X + a * (max.X - min.X);
        o7_.Y = min.Y + a * (max.Y - min.Y);
    }

    /// <summary>Set the values of the vector.</summary>
    public void SetValues(double x_, double y_)
    {
        _v2storage[1] = y_;
        _v2storage[0] = x_;
    }

    /// <summary>Zero the vector.</summary>
    public void SetZero()
    {
        _v2storage[1] = 0.0;
        _v2storage[0] = 0.0;
    }

    /// <summary>Set the values by copying them from [other].</summary>
    public void SetFrom(Vector2OfVector2 other)
    {
        double[] otherStorage = other._v2storage;
        _v2storage[1] = otherStorage[1];
        _v2storage[0] = otherStorage[0];
    }

    /// <summary>Splat [arg] into all lanes of the vector.</summary>
    public void Splat(double arg)
    {
        _v2storage[1] = arg;
        _v2storage[0] = arg;
    }

    /// <summary>Returns a printable string</summary>
    public override string ToString()
    {
        return $"[{D.S(_v2storage[0])},{D.S(_v2storage[1])}]";
    }

    /// <summary>Check if two vectors are the same.</summary>
    public override bool Equals(object other)
    {
        return (other is Vector2OfVector2) && (_v2storage[1] == ((Vector2OfVector2)other)._v2storage[1]) && (_v2storage[0] == ((Vector2OfVector2)other)._v2storage[0]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_v2storage));
    }

    /// <summary>Negate.</summary>
    public static Vector2OfVector2 operator -(Vector2OfVector2 a) => a.OpNegate();
    public Vector2OfVector2 OpNegate()
    {
        var o8_ = Clone();
        o8_.Negate();
        return o8_;
    }

    /// <summary>Subtract two vectors.</summary>
    public static Vector2OfVector2 operator -(Vector2OfVector2 a, Vector2OfVector2 b) => a.OpSubtract(b);
    public Vector2OfVector2 OpSubtract(Vector2OfVector2 other)
    {
        var o9_ = Clone();
        o9_.Sub(other);
        return o9_;
    }

    /// <summary>Add two vectors.</summary>
    public static Vector2OfVector2 operator +(Vector2OfVector2 a, Vector2OfVector2 b) => a.OpAdd(b);
    public Vector2OfVector2 OpAdd(Vector2OfVector2 other)
    {
        var o10_ = Clone();
        o10_.Add(other);
        return o10_;
    }

    /// <summary>Scale.</summary>
    public static Vector2OfVector2 operator /(Vector2OfVector2 a, double b) => a.OpDivide(b);
    public Vector2OfVector2 OpDivide(double scale)
    {
        var o11_ = Clone();
        o11_.Scale(1.0 / scale);
        return o11_;
    }

    /// <summary>Scale.</summary>
    public static Vector2OfVector2 operator *(Vector2OfVector2 a, double b) => a.OpMultiply(b);
    public Vector2OfVector2 OpMultiply(double scale)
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
                _v2storage[1] *= l;
                _v2storage[0] *= l;
            }
        }
    }

    /// <summary>The squared length of the vector.</summary>
    public double Length2
    {
        get => _v2storage[1] * _v2storage[1] + _v2storage[0] * _v2storage[0];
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
        _v2storage[1] *= d;
        _v2storage[0] *= d;
        return l;
    }

    /// <summary>Normalize this. Returns length of vector before normalization.</summary>
    public double NormalizeLength()
    {
        return Normalize();
    }

    /// <summary>Normalized copy of this.</summary>
    public Vector2OfVector2 Normalized()
    {
        var o13_ = Clone();
        o13_.Normalize();
        return o13_;
    }

    /// <summary>Normalize vector into [out].</summary>
    public Vector2OfVector2 NormalizeInto(Vector2OfVector2 @out)
    {
        var o14_ = @out;
        o14_.SetFrom(this);
        o14_.Normalize();
        return @out;
    }

    /// <summary>Distance from this to [arg]</summary>
    public double DistanceTo(Vector2OfVector2 arg)
    {
        return System.Math.Sqrt(DistanceToSquared(arg));
    }

    /// <summary>Squared distance from this to [arg]</summary>
    public double DistanceToSquared(Vector2OfVector2 arg)
    {
        double dx = X - arg.X;
        double dy = Y - arg.Y;
        return dx * dx + dy * dy;
    }

    /// <summary>Returns the angle between this vector and [other] in radians.</summary>
    public double AngleTo(Vector2OfVector2 other)
    {
        double[] otherStorage = other._v2storage;
        if ((_v2storage[1] == otherStorage[1]) && (_v2storage[0] == otherStorage[0]))
        {
            return 0.0;
        }
        double d = Dot(other) / (Length * other.Length);
        return System.Math.Acos(D.Clamp((double)d, -1.0, 1.0));
    }

    /// <summary>Returns the signed angle between this and [other] in radians.</summary>
    public double AngleToSigned(Vector2OfVector2 other)
    {
        double[] otherStorage = other._v2storage;
        if ((_v2storage[1] == otherStorage[1]) && (_v2storage[0] == otherStorage[0]))
        {
            return 0.0;
        }
        double s = Cross(other);
        double c = Dot(other);
        return System.Math.Atan2(s, c);
    }

    /// <summary>Inner product.</summary>
    public double Dot(Vector2OfVector2 other)
    {
        double[] otherStorage = other._v2storage;
        return _v2storage[1] * otherStorage[1] + _v2storage[0] * otherStorage[0];
    }

    /// <summary>
    /// Transforms this into the product of this as a row vector,
    /// postmultiplied by matrix, [arg].
    /// If [arg] is a rotation matrix, this is a computational shortcut for
    /// applying, the inverse of the transformation.
    ///
    /// </summary>
    public void Postmultiply(Matrix2OfMatrix2 arg)
    {
        double[] argStorage = arg.Storage;
        double v1 = _v2storage[1];
        double v0 = _v2storage[0];
        _v2storage[1] = v0 * argStorage[2] + v1 * argStorage[3];
        _v2storage[0] = v0 * argStorage[0] + v1 * argStorage[1];
    }

    /// <summary>Cross product.</summary>
    public double Cross(Vector2OfVector2 other)
    {
        double[] otherStorage = other._v2storage;
        return _v2storage[0] * otherStorage[1] - _v2storage[1] * otherStorage[0];
    }

    /// <summary>
    /// Rotate this by 90 degrees then scale it.
    ///
    /// Store result in [out]. Return [out].
    /// </summary>
    public Vector2OfVector2 ScaleOrthogonalInto(double scale, Vector2OfVector2 @out)
    {
        @out.SetValues((-scale) * _v2storage[1], scale * _v2storage[0]);
        return @out;
    }

    /// <summary>Reflect this.</summary>
    public void Reflect(Vector2OfVector2 normal)
    {
        double dotProduct = normal.Dot(this) * 2L;
        _v2storage[1] -= normal._v2storage[1] * dotProduct;
        _v2storage[0] -= normal._v2storage[0] * dotProduct;
    }

    /// <summary>Reflected copy of this.</summary>
    public Vector2OfVector2 Reflected(Vector2OfVector2 normal)
    {
        var o15_ = Clone();
        o15_.Reflect(normal);
        return o15_;
    }

    /// <summary>Relative error between this and [correct]</summary>
    public double RelativeError(Vector2OfVector2 correct)
    {
        return AbsoluteError(correct) / correct.Length;
    }

    /// <summary>Absolute error between this and [correct]</summary>
    public double AbsoluteError(Vector2OfVector2 correct)
    {
        double yDiff = _v2storage[1] - correct._v2storage[1];
        double xDiff = _v2storage[0] - correct._v2storage[0];
        return System.Math.Sqrt(xDiff * xDiff + yDiff * yDiff);
    }

    /// <summary>True if any component is infinite.</summary>
    public bool IsInfinite
    {
        get => double.IsInfinity(_v2storage[1]) || double.IsInfinity(_v2storage[0]);
    }

    /// <summary>True if any component is NaN.</summary>
    public bool IsNaN
    {
        get => double.IsNaN(_v2storage[1]) || double.IsNaN(_v2storage[0]);
    }

    /// <summary>Add [arg] to this.</summary>
    public void Add(Vector2OfVector2 arg)
    {
        double[] argStorage = arg._v2storage;
        _v2storage[1] += argStorage[1];
        _v2storage[0] += argStorage[0];
    }

    /// <summary>Add [arg] scaled by [factor] to this.</summary>
    public void AddScaled(Vector2OfVector2 arg, double factor)
    {
        double[] argStorage = arg._v2storage;
        _v2storage[1] += argStorage[1] * factor;
        _v2storage[0] += argStorage[0] * factor;
    }

    /// <summary>Subtract [arg] from this.</summary>
    public void Sub(Vector2OfVector2 arg)
    {
        double[] argStorage = arg._v2storage;
        _v2storage[1] -= argStorage[1];
        _v2storage[0] -= argStorage[0];
    }

    /// <summary>Multiply entries in this with entries in [arg].</summary>
    public void Multiply(Vector2OfVector2 arg)
    {
        double[] argStorage = arg._v2storage;
        _v2storage[1] *= argStorage[1];
        _v2storage[0] *= argStorage[0];
    }

    /// <summary>Divide entries in this with entries in [arg].</summary>
    public void Divide(Vector2OfVector2 arg)
    {
        double[] argStorage = arg._v2storage;
        _v2storage[1] /= argStorage[1];
        _v2storage[0] /= argStorage[0];
    }

    /// <summary>Scale this by [arg].</summary>
    public void Scale(double arg)
    {
        _v2storage[1] *= arg;
        _v2storage[0] *= arg;
    }

    /// <summary>Return a copy of this scaled by [arg].</summary>
    public Vector2OfVector2 Scaled(double arg)
    {
        var o16_ = Clone();
        o16_.Scale(arg);
        return o16_;
    }

    /// <summary>Negate.</summary>
    public void Negate()
    {
        _v2storage[1] = -_v2storage[1];
        _v2storage[0] = -_v2storage[0];
    }

    /// <summary>Absolute value.</summary>
    public void Absolute()
    {
        _v2storage[1] = System.Math.Abs(_v2storage[1]);
        _v2storage[0] = System.Math.Abs(_v2storage[0]);
    }

    /// <summary>Clamp each entry `n` in this in the range `[min[n]]-[max[n]]`.</summary>
    public void Clamp(Vector2OfVector2 min, Vector2OfVector2 max)
    {
        double[] minStorage = min._v2storage;
        double[] maxStorage = max._v2storage;
        _v2storage[1] = D.Clamp((double)_v2storage[1], minStorage[1], maxStorage[1]);
        _v2storage[0] = D.Clamp((double)_v2storage[0], minStorage[0], maxStorage[0]);
    }

    /// <summary>Clamp entries this in the range [min]-[max].</summary>
    public void ClampScalar(double min, double max)
    {
        _v2storage[1] = D.Clamp((double)_v2storage[1], min, max);
        _v2storage[0] = D.Clamp((double)_v2storage[0], min, max);
    }

    /// <summary>Floor entries in this.</summary>
    public void Floor()
    {
        _v2storage[1] = System.Math.Floor((double)_v2storage[1]);
        _v2storage[0] = System.Math.Floor((double)_v2storage[0]);
    }

    /// <summary>Ceil entries in this.</summary>
    public void Ceil()
    {
        _v2storage[1] = System.Math.Ceiling((double)_v2storage[1]);
        _v2storage[0] = System.Math.Ceiling((double)_v2storage[0]);
    }

    /// <summary>Round entries in this.</summary>
    public void Round()
    {
        _v2storage[1] = D.RoundToDouble(_v2storage[1]);
        _v2storage[0] = D.RoundToDouble(_v2storage[0]);
    }

    /// <summary>Round entries in this towards zero.</summary>
    public void RoundToZero()
    {
        _v2storage[1] = (_v2storage[1] < 0.0) ? System.Math.Ceiling((double)_v2storage[1]) : System.Math.Floor((double)_v2storage[1]);
        _v2storage[0] = (_v2storage[0] < 0.0) ? System.Math.Ceiling((double)_v2storage[0]) : System.Math.Floor((double)_v2storage[0]);
    }

    /// <summary>Clone of this.</summary>
    public Vector2OfVector2 Clone()
    {
        return Vector2OfVector2.Copy(this);
    }

    /// <summary>Copy this into [arg]. Returns [arg].</summary>
    public Vector2OfVector2 CopyInto(Vector2OfVector2 arg)
    {
        double[] argStorage = arg._v2storage;
        argStorage[1] = _v2storage[1];
        argStorage[0] = _v2storage[0];
        return arg;
    }

    /// <summary>Copies this into [array] starting at [offset].</summary>
    public void CopyIntoArray(DartList<double> array, long offset = 0)
    {
        array[offset + 1] = _v2storage[1];
        array[offset + 0] = _v2storage[0];
    }

    /// <summary>Copies elements from [array] into this starting at [offset].</summary>
    public void CopyFromArray(DartList<double> array, long offset = 0)
    {
        _v2storage[1] = array[offset + 1];
        _v2storage[0] = array[offset + 0];
    }

    public Vector2OfVector2 Xx
    {
        get => Vector2OfVector2.Create(_v2storage[0], _v2storage[0]);
    }

    public Vector2OfVector2 Xy
    {
        get => Vector2OfVector2.Create(_v2storage[0], _v2storage[1]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v2storage[1] = argStorage[1];
            _v2storage[0] = argStorage[0];
        }
    }

    public Vector2OfVector2 Yx
    {
        get => Vector2OfVector2.Create(_v2storage[1], _v2storage[0]);
        set
        {
            double[] argStorage = @value._v2storage;
            _v2storage[1] = argStorage[0];
            _v2storage[0] = argStorage[1];
        }
    }

    public Vector2OfVector2 Yy
    {
        get => Vector2OfVector2.Create(_v2storage[1], _v2storage[1]);
    }

    public Vector3OfVector3 Xxx
    {
        get => Vector3OfVector3.Create(_v2storage[0], _v2storage[0], _v2storage[0]);
    }

    public Vector3OfVector3 Xxy
    {
        get => Vector3OfVector3.Create(_v2storage[0], _v2storage[0], _v2storage[1]);
    }

    public Vector3OfVector3 Xyx
    {
        get => Vector3OfVector3.Create(_v2storage[0], _v2storage[1], _v2storage[0]);
    }

    public Vector3OfVector3 Xyy
    {
        get => Vector3OfVector3.Create(_v2storage[0], _v2storage[1], _v2storage[1]);
    }

    public Vector3OfVector3 Yxx
    {
        get => Vector3OfVector3.Create(_v2storage[1], _v2storage[0], _v2storage[0]);
    }

    public Vector3OfVector3 Yxy
    {
        get => Vector3OfVector3.Create(_v2storage[1], _v2storage[0], _v2storage[1]);
    }

    public Vector3OfVector3 Yyx
    {
        get => Vector3OfVector3.Create(_v2storage[1], _v2storage[1], _v2storage[0]);
    }

    public Vector3OfVector3 Yyy
    {
        get => Vector3OfVector3.Create(_v2storage[1], _v2storage[1], _v2storage[1]);
    }

    public Vector4OfVector4 Xxxx
    {
        get => Vector4OfVector4.Create(_v2storage[0], _v2storage[0], _v2storage[0], _v2storage[0]);
    }

    public Vector4OfVector4 Xxxy
    {
        get => Vector4OfVector4.Create(_v2storage[0], _v2storage[0], _v2storage[0], _v2storage[1]);
    }

    public Vector4OfVector4 Xxyx
    {
        get => Vector4OfVector4.Create(_v2storage[0], _v2storage[0], _v2storage[1], _v2storage[0]);
    }

    public Vector4OfVector4 Xxyy
    {
        get => Vector4OfVector4.Create(_v2storage[0], _v2storage[0], _v2storage[1], _v2storage[1]);
    }

    public Vector4OfVector4 Xyxx
    {
        get => Vector4OfVector4.Create(_v2storage[0], _v2storage[1], _v2storage[0], _v2storage[0]);
    }

    public Vector4OfVector4 Xyxy
    {
        get => Vector4OfVector4.Create(_v2storage[0], _v2storage[1], _v2storage[0], _v2storage[1]);
    }

    public Vector4OfVector4 Xyyx
    {
        get => Vector4OfVector4.Create(_v2storage[0], _v2storage[1], _v2storage[1], _v2storage[0]);
    }

    public Vector4OfVector4 Xyyy
    {
        get => Vector4OfVector4.Create(_v2storage[0], _v2storage[1], _v2storage[1], _v2storage[1]);
    }

    public Vector4OfVector4 Yxxx
    {
        get => Vector4OfVector4.Create(_v2storage[1], _v2storage[0], _v2storage[0], _v2storage[0]);
    }

    public Vector4OfVector4 Yxxy
    {
        get => Vector4OfVector4.Create(_v2storage[1], _v2storage[0], _v2storage[0], _v2storage[1]);
    }

    public Vector4OfVector4 Yxyx
    {
        get => Vector4OfVector4.Create(_v2storage[1], _v2storage[0], _v2storage[1], _v2storage[0]);
    }

    public Vector4OfVector4 Yxyy
    {
        get => Vector4OfVector4.Create(_v2storage[1], _v2storage[0], _v2storage[1], _v2storage[1]);
    }

    public Vector4OfVector4 Yyxx
    {
        get => Vector4OfVector4.Create(_v2storage[1], _v2storage[1], _v2storage[0], _v2storage[0]);
    }

    public Vector4OfVector4 Yyxy
    {
        get => Vector4OfVector4.Create(_v2storage[1], _v2storage[1], _v2storage[0], _v2storage[1]);
    }

    public Vector4OfVector4 Yyyx
    {
        get => Vector4OfVector4.Create(_v2storage[1], _v2storage[1], _v2storage[1], _v2storage[0]);
    }

    public Vector4OfVector4 Yyyy
    {
        get => Vector4OfVector4.Create(_v2storage[1], _v2storage[1], _v2storage[1], _v2storage[1]);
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
        get => _v2storage[0];
        set
        {
            _v2storage[0] = @value;
        }
    }

    public double Y
    {
        get => _v2storage[1];
        set
        {
            _v2storage[1] = @value;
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

    public Vector3OfVector3 Rrr
    {
        get => Xxx;
    }

    public Vector3OfVector3 Rrg
    {
        get => Xxy;
    }

    public Vector3OfVector3 Rgr
    {
        get => Xyx;
    }

    public Vector3OfVector3 Rgg
    {
        get => Xyy;
    }

    public Vector3OfVector3 Grr
    {
        get => Yxx;
    }

    public Vector3OfVector3 Grg
    {
        get => Yxy;
    }

    public Vector3OfVector3 Ggr
    {
        get => Yyx;
    }

    public Vector3OfVector3 Ggg
    {
        get => Yyy;
    }

    public Vector4OfVector4 Rrrr
    {
        get => Xxxx;
    }

    public Vector4OfVector4 Rrrg
    {
        get => Xxxy;
    }

    public Vector4OfVector4 Rrgr
    {
        get => Xxyx;
    }

    public Vector4OfVector4 Rrgg
    {
        get => Xxyy;
    }

    public Vector4OfVector4 Rgrr
    {
        get => Xyxx;
    }

    public Vector4OfVector4 Rgrg
    {
        get => Xyxy;
    }

    public Vector4OfVector4 Rggr
    {
        get => Xyyx;
    }

    public Vector4OfVector4 Rggg
    {
        get => Xyyy;
    }

    public Vector4OfVector4 Grrr
    {
        get => Yxxx;
    }

    public Vector4OfVector4 Grrg
    {
        get => Yxxy;
    }

    public Vector4OfVector4 Grgr
    {
        get => Yxyx;
    }

    public Vector4OfVector4 Grgg
    {
        get => Yxyy;
    }

    public Vector4OfVector4 Ggrr
    {
        get => Yyxx;
    }

    public Vector4OfVector4 Ggrg
    {
        get => Yyxy;
    }

    public Vector4OfVector4 Gggr
    {
        get => Yyyx;
    }

    public Vector4OfVector4 Gggg
    {
        get => Yyyy;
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

    public Vector3OfVector3 Sss
    {
        get => Xxx;
    }

    public Vector3OfVector3 Sst
    {
        get => Xxy;
    }

    public Vector3OfVector3 Sts
    {
        get => Xyx;
    }

    public Vector3OfVector3 Stt
    {
        get => Xyy;
    }

    public Vector3OfVector3 Tss
    {
        get => Yxx;
    }

    public Vector3OfVector3 Tst
    {
        get => Yxy;
    }

    public Vector3OfVector3 Tts
    {
        get => Yyx;
    }

    public Vector3OfVector3 Ttt
    {
        get => Yyy;
    }

    public Vector4OfVector4 Ssss
    {
        get => Xxxx;
    }

    public Vector4OfVector4 Ssst
    {
        get => Xxxy;
    }

    public Vector4OfVector4 Ssts
    {
        get => Xxyx;
    }

    public Vector4OfVector4 Sstt
    {
        get => Xxyy;
    }

    public Vector4OfVector4 Stss
    {
        get => Xyxx;
    }

    public Vector4OfVector4 Stst
    {
        get => Xyxy;
    }

    public Vector4OfVector4 Stts
    {
        get => Xyyx;
    }

    public Vector4OfVector4 Sttt
    {
        get => Xyyy;
    }

    public Vector4OfVector4 Tsss
    {
        get => Yxxx;
    }

    public Vector4OfVector4 Tsst
    {
        get => Yxxy;
    }

    public Vector4OfVector4 Tsts
    {
        get => Yxyx;
    }

    public Vector4OfVector4 Tstt
    {
        get => Yxyy;
    }

    public Vector4OfVector4 Ttss
    {
        get => Yyxx;
    }

    public Vector4OfVector4 Ttst
    {
        get => Yyxy;
    }

    public Vector4OfVector4 Ttts
    {
        get => Yyyx;
    }

    public Vector4OfVector4 Tttt
    {
        get => Yyyy;
    }

    /// <summary>Access the component of the vector at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return _v2storage[i];
        }
        set
        {
            _v2storage[i] = @value;
        }
    }

    public static bool operator ==(Vector2OfVector2 a, Vector2OfVector2 b) => D.Eq(a, b);
    public static bool operator !=(Vector2OfVector2 a, Vector2OfVector2 b) => !D.Eq(a, b);
}
