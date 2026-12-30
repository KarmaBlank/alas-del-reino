// Traducido de src/vector_math_64/matrix4.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>
/// 4D Matrix.
/// Values are stored in column major order.
/// </summary>
public partial class Matrix4OfMatrix4
{
    [System.ThreadStatic] public static Vector3OfVector3 _decomposeV;
    [System.ThreadStatic] public static Matrix4OfMatrix4 _decomposeM;
    [System.ThreadStatic] public static Matrix3OfMatrix3 _decomposeR;
    public readonly double[] _m4storage;

    /// <summary>Zero matrix.</summary>
    public struct CtorZero { }
    public Matrix4OfMatrix4(CtorZero _)
    {
        this._m4storage = new double[16L];
    }

    /// <summary>Constructs Matrix4 with given [Float64List] as [storage].</summary>
    public struct CtorFromFloat64List { }
    public Matrix4OfMatrix4(CtorFromFloat64List _, double[] _m4storage)
    {
        this._m4storage = _m4storage;
    }

    /// <summary>
    /// Constructs Matrix4 with a [storage] that views given [buffer] starting at
    /// [offset]. [offset] has to be multiple of [Float64List.bytesPerElement].
    /// </summary>
    public struct CtorFromBuffer { }
    public Matrix4OfMatrix4(CtorFromBuffer _, DartBuffer buffer, long offset)
    {
        this._m4storage = DartTyped.Float64ListView(buffer, offset, 16L);
    }

    /// <summary>Constructs a new mat4.</summary>
    public static Matrix4OfMatrix4 Create(double arg0, double arg1, double arg2, double arg3, double arg4, double arg5, double arg6, double arg7, double arg8, double arg9, double arg10, double arg11, double arg12, double arg13, double arg14, double arg15)
    {
        var o1_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o1_.SetValues(arg0, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10, arg11, arg12, arg13, arg14, arg15);
        return o1_;
    }

    /// <summary>New matrix from [values].</summary>
    public static Matrix4OfMatrix4 FromList(DartList<double> values)
    {
        var o2_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o2_.SetValues(values[0], values[1], values[2], values[3], values[4], values[5], values[6], values[7], values[8], values[9], values[10], values[11], values[12], values[13], values[14], values[15]);
        return o2_;
    }

    /// <summary>Identity matrix.</summary>
    public static Matrix4OfMatrix4 Identity()
    {
        var o3_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o3_._m4storage[0] = 1.0;
        o3_._m4storage[5] = 1.0;
        o3_._m4storage[10] = 1.0;
        o3_._m4storage[15] = 1.0;
        return o3_;
    }

    /// <summary>Copies values from [other].</summary>
    public static Matrix4OfMatrix4 Copy(Matrix4OfMatrix4 other)
    {
        var o4_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o4_.SetFrom(other);
        return o4_;
    }

    /// <summary>Constructs a matrix that is the inverse of [other].</summary>
    public static Matrix4OfMatrix4 Inverted(Matrix4OfMatrix4 other)
    {
        var r = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        double determinant = r.CopyInverse(other);
        if (determinant == 0.0)
        {
            throw DartArgumentError.Value(other, "other", "Matrix cannot be inverted");
        }
        return r;
    }

    /// <summary>Constructs a new mat4 from columns.</summary>
    public static Matrix4OfMatrix4 Columns(Vector4OfVector4 arg0, Vector4OfVector4 arg1, Vector4OfVector4 arg2, Vector4OfVector4 arg3)
    {
        var o5_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o5_.SetColumns(arg0, arg1, arg2, arg3);
        return o5_;
    }

    /// <summary>Outer product of [u] and [v].</summary>
    public static Matrix4OfMatrix4 Outer(Vector4OfVector4 u, Vector4OfVector4 v)
    {
        var o6_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o6_.SetOuter(u, v);
        return o6_;
    }

    /// <summary>Rotation of [radians] around X.</summary>
    public static Matrix4OfMatrix4 RotationX(double radians)
    {
        var o7_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o7_._m4storage[15] = 1.0;
        o7_.SetRotationX(radians);
        return o7_;
    }

    /// <summary>Rotation of [radians] around Y.</summary>
    public static Matrix4OfMatrix4 RotationY(double radians)
    {
        var o8_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o8_._m4storage[15] = 1.0;
        o8_.SetRotationY(radians);
        return o8_;
    }

    /// <summary>Rotation of [radians] around Z.</summary>
    public static Matrix4OfMatrix4 RotationZ(double radians)
    {
        var o9_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o9_._m4storage[15] = 1.0;
        o9_.SetRotationZ(radians);
        return o9_;
    }

    /// <summary>Translation matrix.</summary>
    public static Matrix4OfMatrix4 Translation(Vector3OfVector3 translation)
    {
        var o10_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o10_.SetIdentity();
        o10_.SetTranslation(translation);
        return o10_;
    }

    /// <summary>Translation matrix.</summary>
    public static Matrix4OfMatrix4 TranslationValues(double x, double y, double z)
    {
        var o11_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o11_.SetIdentity();
        o11_.SetTranslationRaw(x, y, z);
        return o11_;
    }

    /// <summary>Scale matrix.</summary>
    public static Matrix4OfMatrix4 Diagonal3(Vector3OfVector3 scale)
    {
        var m = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        double[] mStorage = m._m4storage;
        double[] scaleStorage = scale._v3storage;
        mStorage[15] = 1.0;
        mStorage[10] = scaleStorage[2];
        mStorage[5] = scaleStorage[1];
        mStorage[0] = scaleStorage[0];
        return m;
    }

    /// <summary>Scale matrix.</summary>
    public static Matrix4OfMatrix4 Diagonal3Values(double x, double y, double z)
    {
        var o12_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o12_._m4storage[15] = 1.0;
        o12_._m4storage[10] = z;
        o12_._m4storage[5] = y;
        o12_._m4storage[0] = x;
        return o12_;
    }

    /// <summary>Skew matrix around X axis</summary>
    public static Matrix4OfMatrix4 SkewX(double alpha)
    {
        var m = Matrix4OfMatrix4.Identity();
        m._m4storage[4] = System.Math.Tan(alpha);
        return m;
    }

    /// <summary>Skew matrix around Y axis.</summary>
    public static Matrix4OfMatrix4 SkewY(double beta)
    {
        var m = Matrix4OfMatrix4.Identity();
        m._m4storage[1] = System.Math.Tan(beta);
        return m;
    }

    /// <summary>Skew matrix around X axis (alpha) and Y axis (beta).</summary>
    public static Matrix4OfMatrix4 Skew(double alpha, double beta)
    {
        var m = Matrix4OfMatrix4.Identity();
        m._m4storage[1] = System.Math.Tan(beta);
        m._m4storage[4] = System.Math.Tan(alpha);
        return m;
    }

    /// <summary>Constructs Matrix4 from [translation], [rotation] and [scale].</summary>
    public static Matrix4OfMatrix4 Compose(Vector3OfVector3 translation, QuaternionOfQuaternion rotation, Vector3OfVector3 scale)
    {
        var o13_ = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        o13_.SetFromTranslationRotationScale(translation, rotation, scale);
        return o13_;
    }

    /// <summary>The components of the matrix.</summary>
    public double[] Storage
    {
        get => _m4storage;
    }

    /// <summary>Solve [A] * [x] = [b].</summary>
    public static void Solve2(Matrix4OfMatrix4 A, Vector2OfVector2 x, Vector2OfVector2 b)
    {
        double a11 = A.Entry(0L, 0L);
        double a12 = A.Entry(0L, 1L);
        double a21 = A.Entry(1L, 0L);
        double a22 = A.Entry(1L, 1L);
        double bx = b.X - A._m4storage[8];
        double by = b.Y - A._m4storage[9];
        double det = a11 * a22 - a12 * a21;
        if (det != 0.0)
        {
            det = 1.0 / det;
        }
        var o14_ = x;
        o14_.X = det * (a22 * bx - a12 * by);
        o14_.Y = det * (a11 * by - a21 * bx);
    }

    /// <summary>Solve [A] * [x] = [b].</summary>
    public static void Solve3(Matrix4OfMatrix4 A, Vector3OfVector3 x, Vector3OfVector3 b)
    {
        double a0x = A.Entry(0L, 0L);
        double a0y = A.Entry(1L, 0L);
        double a0z = A.Entry(2L, 0L);
        double a1x = A.Entry(0L, 1L);
        double a1y = A.Entry(1L, 1L);
        double a1z = A.Entry(2L, 1L);
        double a2x = A.Entry(0L, 2L);
        double a2y = A.Entry(1L, 2L);
        double a2z = A.Entry(2L, 2L);
        double bx = b.X - A._m4storage[12];
        double by = b.Y - A._m4storage[13];
        double bz = b.Z - A._m4storage[14];
        double rx = default;
        double ry = default;
        double rz = default;
        double det = default;
        // Column1 cross Column 2
        rx = a1y * a2z - a1z * a2y;
        ry = a1z * a2x - a1x * a2z;
        rz = a1x * a2y - a1y * a2x;
        // A.getColumn(0).dot(x)
        det = a0x * rx + a0y * ry + a0z * rz;
        if (det != 0.0)
        {
            det = 1.0 / det;
        }
        // b dot [Column1 cross Column 2]
        double x_ = det * (bx * rx + by * ry + bz * rz);
        // Column2 cross b
        rx = -(a2y * bz - a2z * by);
        ry = -(a2z * bx - a2x * bz);
        rz = -(a2x * by - a2y * bx);
        // Column0 dot -[Column2 cross b (Column3)]
        double y_ = det * (a0x * rx + a0y * ry + a0z * rz);
        // b cross Column 1
        rx = -(by * a1z - bz * a1y);
        ry = -(bz * a1x - bx * a1z);
        rz = -(bx * a1y - by * a1x);
        // Column0 dot -[b cross Column 1]
        double z_ = det * (a0x * rx + a0y * ry + a0z * rz);
        var o15_ = x;
        o15_.X = x_;
        o15_.Y = y_;
        o15_.Z = z_;
    }

    /// <summary>Solve [A] * [x] = [b].</summary>
    public static void Solve(Matrix4OfMatrix4 A, Vector4OfVector4 x, Vector4OfVector4 b)
    {
        double a00 = A._m4storage[0];
        double a01 = A._m4storage[1];
        double a02 = A._m4storage[2];
        double a03 = A._m4storage[3];
        double a10 = A._m4storage[4];
        double a11 = A._m4storage[5];
        double a12 = A._m4storage[6];
        double a13 = A._m4storage[7];
        double a20 = A._m4storage[8];
        double a21 = A._m4storage[9];
        double a22 = A._m4storage[10];
        double a23 = A._m4storage[11];
        double a30 = A._m4storage[12];
        double a31 = A._m4storage[13];
        double a32 = A._m4storage[14];
        double a33 = A._m4storage[15];
        double b00 = a00 * a11 - a01 * a10;
        double b01 = a00 * a12 - a02 * a10;
        double b02 = a00 * a13 - a03 * a10;
        double b03 = a01 * a12 - a02 * a11;
        double b04 = a01 * a13 - a03 * a11;
        double b05 = a02 * a13 - a03 * a12;
        double b06 = a20 * a31 - a21 * a30;
        double b07 = a20 * a32 - a22 * a30;
        double b08 = a20 * a33 - a23 * a30;
        double b09 = a21 * a32 - a22 * a31;
        double b10 = a21 * a33 - a23 * a31;
        double b11 = a22 * a33 - a23 * a32;
        double bX = b.Storage[0];
        double bY = b.Storage[1];
        double bZ = b.Storage[2];
        double bW = b.Storage[3];
        double det = b00 * b11 - b01 * b10 + b02 * b09 + b03 * b08 - b04 * b07 + b05 * b06;
        if (det != 0.0)
        {
            det = 1.0 / det;
        }
        var o16_ = x;
        o16_.X = det * ((a11 * b11 - a12 * b10 + a13 * b09) * bX - (a10 * b11 - a12 * b08 + a13 * b07) * bY + (a10 * b10 - a11 * b08 + a13 * b06) * bZ - (a10 * b09 - a11 * b07 + a12 * b06) * bW);
        o16_.Y = det * (-((a01 * b11 - a02 * b10 + a03 * b09) * bX - (a00 * b11 - a02 * b08 + a03 * b07) * bY + (a00 * b10 - a01 * b08 + a03 * b06) * bZ - (a00 * b09 - a01 * b07 + a02 * b06) * bW));
        o16_.Z = det * ((a31 * b05 - a32 * b04 + a33 * b03) * bX - (a30 * b05 - a32 * b02 + a33 * b01) * bY + (a30 * b04 - a31 * b02 + a33 * b00) * bZ - (a30 * b03 - a31 * b01 + a32 * b00) * bW);
        o16_.W = det * (-((a21 * b05 - a22 * b04 + a23 * b03) * bX - (a20 * b05 - a22 * b02 + a23 * b01) * bY + (a20 * b04 - a21 * b02 + a23 * b00) * bZ - (a20 * b03 - a21 * b01 + a22 * b00) * bW));
    }

    /// <summary>
    /// Returns a matrix that is the inverse of [other] if [other] is invertible,
    /// otherwise `null`.
    /// </summary>
    public static Matrix4OfMatrix4 TryInvert(Matrix4OfMatrix4 other)
    {
        var r = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        double determinant = r.CopyInverse(other);
        if (determinant == 0.0)
        {
            return null;
        }
        return r;
    }

    /// <summary>Return index in storage for [row], [col] value.</summary>
    public long Index(long row, long col)
    {
        return (col * 4) + row;
    }

    /// <summary>Value at [row], [col].</summary>
    public double Entry(long row, long col)
    {
        return _m4storage[Index(row, col)];
    }

    /// <summary>Set value at [row], [col] to be [v].</summary>
    public void SetEntry(long row, long col, double v)
    {
        _m4storage[Index(row, col)] = v;
    }

    /// <summary>Sets the diagonal to [arg].</summary>
    public void SplatDiagonal(double arg)
    {
        _m4storage[0] = arg;
        _m4storage[5] = arg;
        _m4storage[10] = arg;
        _m4storage[15] = arg;
    }

    /// <summary>Sets the matrix with specified values.</summary>
    public void SetValues(double arg0, double arg1, double arg2, double arg3, double arg4, double arg5, double arg6, double arg7, double arg8, double arg9, double arg10, double arg11, double arg12, double arg13, double arg14, double arg15)
    {
        _m4storage[15] = arg15;
        _m4storage[14] = arg14;
        _m4storage[13] = arg13;
        _m4storage[12] = arg12;
        _m4storage[11] = arg11;
        _m4storage[10] = arg10;
        _m4storage[9] = arg9;
        _m4storage[8] = arg8;
        _m4storage[7] = arg7;
        _m4storage[6] = arg6;
        _m4storage[5] = arg5;
        _m4storage[4] = arg4;
        _m4storage[3] = arg3;
        _m4storage[2] = arg2;
        _m4storage[1] = arg1;
        _m4storage[0] = arg0;
    }

    /// <summary>Sets the entire matrix to the column values.</summary>
    public void SetColumns(Vector4OfVector4 arg0, Vector4OfVector4 arg1, Vector4OfVector4 arg2, Vector4OfVector4 arg3)
    {
        double[] arg0Storage = arg0._v4storage;
        double[] arg1Storage = arg1._v4storage;
        double[] arg2Storage = arg2._v4storage;
        double[] arg3Storage = arg3._v4storage;
        _m4storage[0] = arg0Storage[0];
        _m4storage[1] = arg0Storage[1];
        _m4storage[2] = arg0Storage[2];
        _m4storage[3] = arg0Storage[3];
        _m4storage[4] = arg1Storage[0];
        _m4storage[5] = arg1Storage[1];
        _m4storage[6] = arg1Storage[2];
        _m4storage[7] = arg1Storage[3];
        _m4storage[8] = arg2Storage[0];
        _m4storage[9] = arg2Storage[1];
        _m4storage[10] = arg2Storage[2];
        _m4storage[11] = arg2Storage[3];
        _m4storage[12] = arg3Storage[0];
        _m4storage[13] = arg3Storage[1];
        _m4storage[14] = arg3Storage[2];
        _m4storage[15] = arg3Storage[3];
    }

    /// <summary>Sets the entire matrix to the matrix in [arg].</summary>
    public void SetFrom(Matrix4OfMatrix4 arg)
    {
        double[] argStorage = arg._m4storage;
        _m4storage[15] = argStorage[15];
        _m4storage[14] = argStorage[14];
        _m4storage[13] = argStorage[13];
        _m4storage[12] = argStorage[12];
        _m4storage[11] = argStorage[11];
        _m4storage[10] = argStorage[10];
        _m4storage[9] = argStorage[9];
        _m4storage[8] = argStorage[8];
        _m4storage[7] = argStorage[7];
        _m4storage[6] = argStorage[6];
        _m4storage[5] = argStorage[5];
        _m4storage[4] = argStorage[4];
        _m4storage[3] = argStorage[3];
        _m4storage[2] = argStorage[2];
        _m4storage[1] = argStorage[1];
        _m4storage[0] = argStorage[0];
    }

    /// <summary>Sets the matrix from translation [arg0] and rotation [arg1].</summary>
    public void SetFromTranslationRotation(Vector3OfVector3 arg0, QuaternionOfQuaternion arg1)
    {
        double[] arg1Storage = arg1._qStorage;
        double x = arg1Storage[0];
        double y = arg1Storage[1];
        double z = arg1Storage[2];
        double w = arg1Storage[3];
        double x2 = x + x;
        double y2 = y + y;
        double z2 = z + z;
        double xx = x * x2;
        double xy = x * y2;
        double xz = x * z2;
        double yy = y * y2;
        double yz = y * z2;
        double zz = z * z2;
        double wx = w * x2;
        double wy = w * y2;
        double wz = w * z2;
        double[] arg0Storage = arg0._v3storage;
        _m4storage[0] = 1.0 - (yy + zz);
        _m4storage[1] = xy + wz;
        _m4storage[2] = xz - wy;
        _m4storage[3] = 0.0;
        _m4storage[4] = xy - wz;
        _m4storage[5] = 1.0 - (xx + zz);
        _m4storage[6] = yz + wx;
        _m4storage[7] = 0.0;
        _m4storage[8] = xz + wy;
        _m4storage[9] = yz - wx;
        _m4storage[10] = 1.0 - (xx + yy);
        _m4storage[11] = 0.0;
        _m4storage[12] = arg0Storage[0];
        _m4storage[13] = arg0Storage[1];
        _m4storage[14] = arg0Storage[2];
        _m4storage[15] = 1.0;
    }

    /// <summary>Sets the matrix from [translation], [rotation] and [scale].</summary>
    public void SetFromTranslationRotationScale(Vector3OfVector3 translation, QuaternionOfQuaternion rotation, Vector3OfVector3 scale)
    {
        SetFromTranslationRotation(translation, rotation);
        ScaleByVector3(scale);
    }

    /// <summary>Sets the upper 2x2 of the matrix to be [arg].</summary>
    public void SetUpper2x2(Matrix2OfMatrix2 arg)
    {
        double[] argStorage = arg._m2storage;
        _m4storage[0] = argStorage[0];
        _m4storage[1] = argStorage[1];
        _m4storage[4] = argStorage[2];
        _m4storage[5] = argStorage[3];
    }

    /// <summary>Sets the diagonal of the matrix to be [arg].</summary>
    public void SetDiagonal(Vector4OfVector4 arg)
    {
        double[] argStorage = arg._v4storage;
        _m4storage[0] = argStorage[0];
        _m4storage[5] = argStorage[1];
        _m4storage[10] = argStorage[2];
        _m4storage[15] = argStorage[3];
    }

    public void SetOuter(Vector4OfVector4 u, Vector4OfVector4 v)
    {
        double[] uStorage = u._v4storage;
        double[] vStorage = v._v4storage;
        _m4storage[0] = uStorage[0] * vStorage[0];
        _m4storage[1] = uStorage[0] * vStorage[1];
        _m4storage[2] = uStorage[0] * vStorage[2];
        _m4storage[3] = uStorage[0] * vStorage[3];
        _m4storage[4] = uStorage[1] * vStorage[0];
        _m4storage[5] = uStorage[1] * vStorage[1];
        _m4storage[6] = uStorage[1] * vStorage[2];
        _m4storage[7] = uStorage[1] * vStorage[3];
        _m4storage[8] = uStorage[2] * vStorage[0];
        _m4storage[9] = uStorage[2] * vStorage[1];
        _m4storage[10] = uStorage[2] * vStorage[2];
        _m4storage[11] = uStorage[2] * vStorage[3];
        _m4storage[12] = uStorage[3] * vStorage[0];
        _m4storage[13] = uStorage[3] * vStorage[1];
        _m4storage[14] = uStorage[3] * vStorage[2];
        _m4storage[15] = uStorage[3] * vStorage[3];
    }

    /// <summary>Returns a printable string</summary>
    public override string ToString()
    {
        return ($"[0] {D.S(GetRow(0L))}\n[1] {D.S(GetRow(1L))}\n" + $"[2] {D.S(GetRow(2L))}\n[3] {D.S(GetRow(3L))}\n");
    }

    /// <summary>Dimension of the matrix.</summary>
    public long Dimension
    {
        get => 4;
    }

    /// <summary>Check if two matrices are the same.</summary>
    public override bool Equals(object other)
    {
        return (other is Matrix4OfMatrix4) && (_m4storage[0] == ((Matrix4OfMatrix4)other)._m4storage[0]) && (_m4storage[1] == ((Matrix4OfMatrix4)other)._m4storage[1]) && (_m4storage[2] == ((Matrix4OfMatrix4)other)._m4storage[2]) && (_m4storage[3] == ((Matrix4OfMatrix4)other)._m4storage[3]) && (_m4storage[4] == ((Matrix4OfMatrix4)other)._m4storage[4]) && (_m4storage[5] == ((Matrix4OfMatrix4)other)._m4storage[5]) && (_m4storage[6] == ((Matrix4OfMatrix4)other)._m4storage[6]) && (_m4storage[7] == ((Matrix4OfMatrix4)other)._m4storage[7]) && (_m4storage[8] == ((Matrix4OfMatrix4)other)._m4storage[8]) && (_m4storage[9] == ((Matrix4OfMatrix4)other)._m4storage[9]) && (_m4storage[10] == ((Matrix4OfMatrix4)other)._m4storage[10]) && (_m4storage[11] == ((Matrix4OfMatrix4)other)._m4storage[11]) && (_m4storage[12] == ((Matrix4OfMatrix4)other)._m4storage[12]) && (_m4storage[13] == ((Matrix4OfMatrix4)other)._m4storage[13]) && (_m4storage[14] == ((Matrix4OfMatrix4)other)._m4storage[14]) && (_m4storage[15] == ((Matrix4OfMatrix4)other)._m4storage[15]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_m4storage));
    }

    /// <summary>Returns row 0</summary>
    public Vector4OfVector4 Row0
    {
        get => GetRow(0L);
        set
        {
            SetRow(0L, @value);
        }
    }

    /// <summary>Returns row 1</summary>
    public Vector4OfVector4 Row1
    {
        get => GetRow(1L);
        set
        {
            SetRow(1L, @value);
        }
    }

    /// <summary>Returns row 2</summary>
    public Vector4OfVector4 Row2
    {
        get => GetRow(2L);
        set
        {
            SetRow(2L, @value);
        }
    }

    /// <summary>Returns row 3</summary>
    public Vector4OfVector4 Row3
    {
        get => GetRow(3L);
        set
        {
            SetRow(3L, @value);
        }
    }

    /// <summary>Assigns the [row] of the matrix [arg]</summary>
    public void SetRow(long row, Vector4OfVector4 arg)
    {
        double[] argStorage = arg._v4storage;
        _m4storage[Index(row, 0L)] = argStorage[0];
        _m4storage[Index(row, 1L)] = argStorage[1];
        _m4storage[Index(row, 2L)] = argStorage[2];
        _m4storage[Index(row, 3L)] = argStorage[3];
    }

    /// <summary>Gets the [row] of the matrix</summary>
    public Vector4OfVector4 GetRow(long row)
    {
        var r = new Vector4OfVector4(default(Vector4OfVector4.CtorZero));
        double[] rStorage = r._v4storage;
        rStorage[0] = _m4storage[Index(row, 0L)];
        rStorage[1] = _m4storage[Index(row, 1L)];
        rStorage[2] = _m4storage[Index(row, 2L)];
        rStorage[3] = _m4storage[Index(row, 3L)];
        return r;
    }

    /// <summary>Assigns the [column] of the matrix [arg]</summary>
    public void SetColumn(long column, Vector4OfVector4 arg)
    {
        long entry = column * 4;
        double[] argStorage = arg._v4storage;
        _m4storage[entry + 3] = argStorage[3];
        _m4storage[entry + 2] = argStorage[2];
        _m4storage[entry + 1] = argStorage[1];
        _m4storage[entry + 0] = argStorage[0];
    }

    /// <summary>Gets the [column] of the matrix</summary>
    public Vector4OfVector4 GetColumn(long column)
    {
        var r = new Vector4OfVector4(default(Vector4OfVector4.CtorZero));
        double[] rStorage = r._v4storage;
        long entry = column * 4;
        rStorage[3] = _m4storage[entry + 3];
        rStorage[2] = _m4storage[entry + 2];
        rStorage[1] = _m4storage[entry + 1];
        rStorage[0] = _m4storage[entry + 0];
        return r;
    }

    /// <summary>Clone matrix.</summary>
    public Matrix4OfMatrix4 Clone()
    {
        return Matrix4OfMatrix4.Copy(this);
    }

    /// <summary>Copy into [arg].</summary>
    public Matrix4OfMatrix4 CopyInto(Matrix4OfMatrix4 arg)
    {
        double[] argStorage = arg._m4storage;
        argStorage[0] = _m4storage[0];
        argStorage[1] = _m4storage[1];
        argStorage[2] = _m4storage[2];
        argStorage[3] = _m4storage[3];
        argStorage[4] = _m4storage[4];
        argStorage[5] = _m4storage[5];
        argStorage[6] = _m4storage[6];
        argStorage[7] = _m4storage[7];
        argStorage[8] = _m4storage[8];
        argStorage[9] = _m4storage[9];
        argStorage[10] = _m4storage[10];
        argStorage[11] = _m4storage[11];
        argStorage[12] = _m4storage[12];
        argStorage[13] = _m4storage[13];
        argStorage[14] = _m4storage[14];
        argStorage[15] = _m4storage[15];
        return arg;
    }

    /// <summary>Returns new matrix -this</summary>
    public static Matrix4OfMatrix4 operator -(Matrix4OfMatrix4 a) => a.OpNegate();
    public Matrix4OfMatrix4 OpNegate()
    {
        var o17_ = Clone();
        o17_.Negate();
        return o17_;
    }

    /// <summary>
    /// Returns a new vector or matrix by multiplying this with [arg].
    ///
    /// [arg] should be a [double] (to scale), [Vector4] (to transform), [Vector3]
    /// (to transform), or [Matrix4] (to multiply).
    ///
    /// If you know the argument type in a call site, prefer [scaledByDouble],
    /// [transformed], [transformed3], or [multiplied] for performance.
    /// </summary>
    public static object operator *(Matrix4OfMatrix4 a, object b) => a.OpMultiply(b);
    public object OpMultiply(object arg)
    {
        object result = default;
        if (arg is double)
        {
            result = ScaledByDouble(((double)arg), ((double)arg), ((double)arg), 1.0);
        }
        else if (arg is Vector4OfVector4)
        {
            result = Transformed(((Vector4OfVector4)arg));
        }
        else if (arg is Vector3OfVector3)
        {
            result = Transformed3(((Vector3OfVector3)arg));
        }
        else if (arg is Matrix4OfMatrix4)
        {
            result = Multiplied(((Matrix4OfMatrix4)arg));
        }
        else
        {
            throw new DartArgumentError(arg);
        }
        return result;
    }

    /// <summary>Returns new matrix after component wise this + [arg]</summary>
    public static Matrix4OfMatrix4 operator +(Matrix4OfMatrix4 a, Matrix4OfMatrix4 b) => a.OpAdd(b);
    public Matrix4OfMatrix4 OpAdd(Matrix4OfMatrix4 arg)
    {
        var o18_ = Clone();
        o18_.Add(arg);
        return o18_;
    }

    /// <summary>Returns new matrix after component wise this - [arg]</summary>
    public static Matrix4OfMatrix4 operator -(Matrix4OfMatrix4 a, Matrix4OfMatrix4 b) => a.OpSubtract(b);
    public Matrix4OfMatrix4 OpSubtract(Matrix4OfMatrix4 arg)
    {
        var o19_ = Clone();
        o19_.Sub(arg);
        return o19_;
    }

    /// <summary>
    /// Translate this matrix by a [Vector3], [Vector4], or x,y,z as [double]s.
    ///
    /// If you know the argument types in a call site, prefer [translateByDouble],
    /// [translateByVector3], or [translateByVector4] for performance.
    /// </summary>
    public void Translate(object x, double y = 0.0, double z = 0.0)
    {
        if (x is Vector3OfVector3)
        {
            TranslateByVector3(((Vector3OfVector3)x));
        }
        else if (x is Vector4OfVector4)
        {
            TranslateByVector4(((Vector4OfVector4)x));
        }
        else if (x is double)
        {
            TranslateByDouble(((double)x), y, z, 1.0);
        }
        else
        {
            throw new DartUnimplementedError();
        }
    }

    /// <summary>Translate this matrix by x, y, z, w.</summary>
    public void TranslateByDouble(double tx, double ty, double tz, double tw)
    {
        double t1 = _m4storage[0] * tx + _m4storage[4] * ty + _m4storage[8] * tz + _m4storage[12] * tw;
        _m4storage[12] = t1;
        double t2 = _m4storage[1] * tx + _m4storage[5] * ty + _m4storage[9] * tz + _m4storage[13] * tw;
        _m4storage[13] = t2;
        double t3 = _m4storage[2] * tx + _m4storage[6] * ty + _m4storage[10] * tz + _m4storage[14] * tw;
        _m4storage[14] = t3;
        double t4 = _m4storage[3] * tx + _m4storage[7] * ty + _m4storage[11] * tz + _m4storage[15] * tw;
        _m4storage[15] = t4;
    }

    /// <summary>Translate this matrix by a [Vector2].</summary>
    public void TranslateByVector2(Vector2OfVector2 v2)
    {
        TranslateByDouble(v2.X, v2.Y, 0.0, 1.0);
    }

    /// <summary>Translate this matrix by a [Vector3].</summary>
    public void TranslateByVector3(Vector3OfVector3 v3)
    {
        TranslateByDouble(v3.X, v3.Y, v3.Z, 1.0);
    }

    /// <summary>Translate this matrix by a [Vector4].</summary>
    public void TranslateByVector4(Vector4OfVector4 v4)
    {
        TranslateByDouble(v4.X, v4.Y, v4.Z, v4.W);
    }

    /// <summary>
    /// Multiply this by a translation from the left.
    ///
    /// The translation can be specified with a [Vector3], [Vector4], or x, y, z
    /// as [double]s.
    ///
    /// If you know the argument types in a call site, prefer
    /// [leftTranslateByDouble], [leftTranslateByVector3], or
    /// [leftTranslateByVector4] for performance.
    /// </summary>
    public void LeftTranslate(object x, double y = 0.0, double z = 0.0)
    {
        if (x is Vector3OfVector3)
        {
            LeftTranslateByVector3(((Vector3OfVector3)x));
        }
        else if (x is Vector4OfVector4)
        {
            LeftTranslateByVector4(((Vector4OfVector4)x));
        }
        else if (x is double)
        {
            LeftTranslateByDouble(((double)x), y, z, 1.0);
        }
        else
        {
            throw new DartUnimplementedError();
        }
    }

    /// <summary>Multiply this by a translation from the left.</summary>
    public void LeftTranslateByDouble(double tx, double ty, double tz, double tw)
    {
        // Column 1
        double r1 = _m4storage[3];
        _m4storage[0] += tx * r1;
        _m4storage[1] += ty * r1;
        _m4storage[2] += tz * r1;
        _m4storage[3] = tw * r1;
        // Column 2
        double r2 = _m4storage[7];
        _m4storage[4] += tx * r2;
        _m4storage[5] += ty * r2;
        _m4storage[6] += tz * r2;
        _m4storage[7] = tw * r2;
        // Column 3
        double r3 = _m4storage[11];
        _m4storage[8] += tx * r3;
        _m4storage[9] += ty * r3;
        _m4storage[10] += tz * r3;
        _m4storage[11] = tw * r3;
        // Column 4
        double r4 = _m4storage[15];
        _m4storage[12] += tx * r4;
        _m4storage[13] += ty * r4;
        _m4storage[14] += tz * r4;
        _m4storage[15] = tw * r4;
    }

    /// <summary>Multiply this by a translation from the left.</summary>
    public void LeftTranslateByVector2(Vector2OfVector2 v2)
    {
        LeftTranslateByDouble(v2.X, v2.Y, 0.0, 1.0);
    }

    /// <summary>Multiply this by a translation from the left.</summary>
    public void LeftTranslateByVector3(Vector3OfVector3 v3)
    {
        LeftTranslateByDouble(v3.X, v3.Y, v3.Z, 1.0);
    }

    /// <summary>Multiply this by a translation from the left.</summary>
    public void LeftTranslateByVector4(Vector4OfVector4 v4)
    {
        LeftTranslateByDouble(v4.X, v4.Y, v4.Z, v4.W);
    }

    /// <summary>Rotate this [angle] radians around [axis]</summary>
    public void Rotate(Vector3OfVector3 axis, double angle)
    {
        double len = axis.Length;
        double[] axisStorage = axis._v3storage;
        double x = axisStorage[0] / len;
        double y = axisStorage[1] / len;
        double z = axisStorage[2] / len;
        double c = System.Math.Cos(angle);
        double s = System.Math.Sin(angle);
        double C = 1.0 - c;
        double m11 = x * x * C + c;
        double m12 = x * y * C - z * s;
        double m13 = x * z * C + y * s;
        double m21 = y * x * C + z * s;
        double m22 = y * y * C + c;
        double m23 = y * z * C - x * s;
        double m31 = z * x * C - y * s;
        double m32 = z * y * C + x * s;
        double m33 = z * z * C + c;
        double t1 = _m4storage[0] * m11 + _m4storage[4] * m21 + _m4storage[8] * m31;
        double t2 = _m4storage[1] * m11 + _m4storage[5] * m21 + _m4storage[9] * m31;
        double t3 = _m4storage[2] * m11 + _m4storage[6] * m21 + _m4storage[10] * m31;
        double t4 = _m4storage[3] * m11 + _m4storage[7] * m21 + _m4storage[11] * m31;
        double t5 = _m4storage[0] * m12 + _m4storage[4] * m22 + _m4storage[8] * m32;
        double t6 = _m4storage[1] * m12 + _m4storage[5] * m22 + _m4storage[9] * m32;
        double t7 = _m4storage[2] * m12 + _m4storage[6] * m22 + _m4storage[10] * m32;
        double t8 = _m4storage[3] * m12 + _m4storage[7] * m22 + _m4storage[11] * m32;
        double t9 = _m4storage[0] * m13 + _m4storage[4] * m23 + _m4storage[8] * m33;
        double t10 = _m4storage[1] * m13 + _m4storage[5] * m23 + _m4storage[9] * m33;
        double t11 = _m4storage[2] * m13 + _m4storage[6] * m23 + _m4storage[10] * m33;
        double t12 = _m4storage[3] * m13 + _m4storage[7] * m23 + _m4storage[11] * m33;
        _m4storage[0] = t1;
        _m4storage[1] = t2;
        _m4storage[2] = t3;
        _m4storage[3] = t4;
        _m4storage[4] = t5;
        _m4storage[5] = t6;
        _m4storage[6] = t7;
        _m4storage[7] = t8;
        _m4storage[8] = t9;
        _m4storage[9] = t10;
        _m4storage[10] = t11;
        _m4storage[11] = t12;
    }

    /// <summary>Rotate this [angle] radians around X</summary>
    public void RotateX(double angle)
    {
        double cosAngle = System.Math.Cos(angle);
        double sinAngle = System.Math.Sin(angle);
        double t1 = _m4storage[4] * cosAngle + _m4storage[8] * sinAngle;
        double t2 = _m4storage[5] * cosAngle + _m4storage[9] * sinAngle;
        double t3 = _m4storage[6] * cosAngle + _m4storage[10] * sinAngle;
        double t4 = _m4storage[7] * cosAngle + _m4storage[11] * sinAngle;
        double t5 = _m4storage[4] * (-sinAngle) + _m4storage[8] * cosAngle;
        double t6 = _m4storage[5] * (-sinAngle) + _m4storage[9] * cosAngle;
        double t7 = _m4storage[6] * (-sinAngle) + _m4storage[10] * cosAngle;
        double t8 = _m4storage[7] * (-sinAngle) + _m4storage[11] * cosAngle;
        _m4storage[4] = t1;
        _m4storage[5] = t2;
        _m4storage[6] = t3;
        _m4storage[7] = t4;
        _m4storage[8] = t5;
        _m4storage[9] = t6;
        _m4storage[10] = t7;
        _m4storage[11] = t8;
    }

    /// <summary>Rotate this matrix [angle] radians around Y</summary>
    public void RotateY(double angle)
    {
        double cosAngle = System.Math.Cos(angle);
        double sinAngle = System.Math.Sin(angle);
        double t1 = _m4storage[0] * cosAngle + _m4storage[8] * (-sinAngle);
        double t2 = _m4storage[1] * cosAngle + _m4storage[9] * (-sinAngle);
        double t3 = _m4storage[2] * cosAngle + _m4storage[10] * (-sinAngle);
        double t4 = _m4storage[3] * cosAngle + _m4storage[11] * (-sinAngle);
        double t5 = _m4storage[0] * sinAngle + _m4storage[8] * cosAngle;
        double t6 = _m4storage[1] * sinAngle + _m4storage[9] * cosAngle;
        double t7 = _m4storage[2] * sinAngle + _m4storage[10] * cosAngle;
        double t8 = _m4storage[3] * sinAngle + _m4storage[11] * cosAngle;
        _m4storage[0] = t1;
        _m4storage[1] = t2;
        _m4storage[2] = t3;
        _m4storage[3] = t4;
        _m4storage[8] = t5;
        _m4storage[9] = t6;
        _m4storage[10] = t7;
        _m4storage[11] = t8;
    }

    /// <summary>Rotate this matrix [angle] radians around Z</summary>
    public void RotateZ(double angle)
    {
        double cosAngle = System.Math.Cos(angle);
        double sinAngle = System.Math.Sin(angle);
        double t1 = _m4storage[0] * cosAngle + _m4storage[4] * sinAngle;
        double t2 = _m4storage[1] * cosAngle + _m4storage[5] * sinAngle;
        double t3 = _m4storage[2] * cosAngle + _m4storage[6] * sinAngle;
        double t4 = _m4storage[3] * cosAngle + _m4storage[7] * sinAngle;
        double t5 = _m4storage[0] * (-sinAngle) + _m4storage[4] * cosAngle;
        double t6 = _m4storage[1] * (-sinAngle) + _m4storage[5] * cosAngle;
        double t7 = _m4storage[2] * (-sinAngle) + _m4storage[6] * cosAngle;
        double t8 = _m4storage[3] * (-sinAngle) + _m4storage[7] * cosAngle;
        _m4storage[0] = t1;
        _m4storage[1] = t2;
        _m4storage[2] = t3;
        _m4storage[3] = t4;
        _m4storage[4] = t5;
        _m4storage[5] = t6;
        _m4storage[6] = t7;
        _m4storage[7] = t8;
    }

    /// <summary>
    /// Scale this matrix by a [Vector3], [Vector4], or x,y,z as [double]s.
    ///
    /// If you know the argument types in a call site, prefer [scaleByDouble],
    /// [scaleByVector3], or [scaleByVector4] for performance.
    /// </summary>
    public void Scale(object x, double? y = default, double? z = default)
    {
        if (x is Vector3OfVector3)
        {
            ScaleByVector3(((Vector3OfVector3)x));
        }
        else if (x is Vector4OfVector4)
        {
            ScaleByVector4(((Vector4OfVector4)x));
        }
        else if (x is double)
        {
            ScaleByDouble(((double)x), y ?? ((double)x), z ?? ((double)x), 1.0);
        }
        else
        {
            throw new DartUnimplementedError();
        }
    }

    /// <summary>Scale this matrix.</summary>
    public void ScaleByDouble(double sx, double sy, double sz, double sw)
    {
        _m4storage[0] *= sx;
        _m4storage[1] *= sx;
        _m4storage[2] *= sx;
        _m4storage[3] *= sx;
        _m4storage[4] *= sy;
        _m4storage[5] *= sy;
        _m4storage[6] *= sy;
        _m4storage[7] *= sy;
        _m4storage[8] *= sz;
        _m4storage[9] *= sz;
        _m4storage[10] *= sz;
        _m4storage[11] *= sz;
        _m4storage[12] *= sw;
        _m4storage[13] *= sw;
        _m4storage[14] *= sw;
        _m4storage[15] *= sw;
    }

    /// <summary>Scale this matrix.</summary>
    public void ScaleByVector3(Vector3OfVector3 v3)
    {
        ScaleByDouble(v3.X, v3.Y, v3.Z, 1.0);
    }

    /// <summary>Scale this matrix.</summary>
    public void ScaleByVector4(Vector4OfVector4 v4)
    {
        ScaleByDouble(v4.X, v4.Y, v4.Z, v4.W);
    }

    /// <summary>
    /// Create a copy of this scaled by a [Vector3], [Vector4] or [x],[y], and
    /// [z].
    /// </summary>
    public Matrix4OfMatrix4 Scaled(object x, double? y = default, double? z = default)
    {
        var o20_ = Clone();
        o20_.Scale(x, y, z);
        return o20_;
    }

    /// <summary>Create a copy of this scaled by [x], [y], [z], and [t].</summary>
    public Matrix4OfMatrix4 ScaledByDouble(double x, double y, double z, double t)
    {
        var o21_ = Clone();
        o21_.ScaleByDouble(x, y, z, t);
        return o21_;
    }

    /// <summary>Create a copy of this scaled by a [Vector3].</summary>
    public Matrix4OfMatrix4 ScaledByVector3(Vector3OfVector3 v3)
    {
        var o22_ = Clone();
        o22_.ScaleByVector3(v3);
        return o22_;
    }

    /// <summary>Create a copy of this scaled by a [Vector4].</summary>
    public Matrix4OfMatrix4 ScaledByVector4(Vector4OfVector4 v4)
    {
        var o23_ = Clone();
        o23_.ScaleByVector4(v4);
        return o23_;
    }

    /// <summary>Zeros this.</summary>
    public void SetZero()
    {
        _m4storage[0] = 0.0;
        _m4storage[1] = 0.0;
        _m4storage[2] = 0.0;
        _m4storage[3] = 0.0;
        _m4storage[4] = 0.0;
        _m4storage[5] = 0.0;
        _m4storage[6] = 0.0;
        _m4storage[7] = 0.0;
        _m4storage[8] = 0.0;
        _m4storage[9] = 0.0;
        _m4storage[10] = 0.0;
        _m4storage[11] = 0.0;
        _m4storage[12] = 0.0;
        _m4storage[13] = 0.0;
        _m4storage[14] = 0.0;
        _m4storage[15] = 0.0;
    }

    /// <summary>Makes this into the identity matrix.</summary>
    public void SetIdentity()
    {
        _m4storage[0] = 1.0;
        _m4storage[1] = 0.0;
        _m4storage[2] = 0.0;
        _m4storage[3] = 0.0;
        _m4storage[4] = 0.0;
        _m4storage[5] = 1.0;
        _m4storage[6] = 0.0;
        _m4storage[7] = 0.0;
        _m4storage[8] = 0.0;
        _m4storage[9] = 0.0;
        _m4storage[10] = 1.0;
        _m4storage[11] = 0.0;
        _m4storage[12] = 0.0;
        _m4storage[13] = 0.0;
        _m4storage[14] = 0.0;
        _m4storage[15] = 1.0;
    }

    /// <summary>Returns the tranpose of this.</summary>
    public Matrix4OfMatrix4 Transposed()
    {
        var o24_ = Clone();
        o24_.Transpose();
        return o24_;
    }

    public void Transpose()
    {
        double temp = default;
        temp = _m4storage[4];
        _m4storage[4] = _m4storage[1];
        _m4storage[1] = temp;
        temp = _m4storage[8];
        _m4storage[8] = _m4storage[2];
        _m4storage[2] = temp;
        temp = _m4storage[12];
        _m4storage[12] = _m4storage[3];
        _m4storage[3] = temp;
        temp = _m4storage[9];
        _m4storage[9] = _m4storage[6];
        _m4storage[6] = temp;
        temp = _m4storage[13];
        _m4storage[13] = _m4storage[7];
        _m4storage[7] = temp;
        temp = _m4storage[14];
        _m4storage[14] = _m4storage[11];
        _m4storage[11] = temp;
    }

    /// <summary>Returns the component wise absolute value of this.</summary>
    public Matrix4OfMatrix4 Absolute()
    {
        var r = new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero));
        double[] rStorage = r._m4storage;
        rStorage[0] = System.Math.Abs(_m4storage[0]);
        rStorage[1] = System.Math.Abs(_m4storage[1]);
        rStorage[2] = System.Math.Abs(_m4storage[2]);
        rStorage[3] = System.Math.Abs(_m4storage[3]);
        rStorage[4] = System.Math.Abs(_m4storage[4]);
        rStorage[5] = System.Math.Abs(_m4storage[5]);
        rStorage[6] = System.Math.Abs(_m4storage[6]);
        rStorage[7] = System.Math.Abs(_m4storage[7]);
        rStorage[8] = System.Math.Abs(_m4storage[8]);
        rStorage[9] = System.Math.Abs(_m4storage[9]);
        rStorage[10] = System.Math.Abs(_m4storage[10]);
        rStorage[11] = System.Math.Abs(_m4storage[11]);
        rStorage[12] = System.Math.Abs(_m4storage[12]);
        rStorage[13] = System.Math.Abs(_m4storage[13]);
        rStorage[14] = System.Math.Abs(_m4storage[14]);
        rStorage[15] = System.Math.Abs(_m4storage[15]);
        return r;
    }

    /// <summary>Returns the determinant of this matrix.</summary>
    public double Determinant()
    {
        double det2_01_01 = _m4storage[0] * _m4storage[5] - _m4storage[1] * _m4storage[4];
        double det2_01_02 = _m4storage[0] * _m4storage[6] - _m4storage[2] * _m4storage[4];
        double det2_01_03 = _m4storage[0] * _m4storage[7] - _m4storage[3] * _m4storage[4];
        double det2_01_12 = _m4storage[1] * _m4storage[6] - _m4storage[2] * _m4storage[5];
        double det2_01_13 = _m4storage[1] * _m4storage[7] - _m4storage[3] * _m4storage[5];
        double det2_01_23 = _m4storage[2] * _m4storage[7] - _m4storage[3] * _m4storage[6];
        double det3_201_012 = _m4storage[8] * det2_01_12 - _m4storage[9] * det2_01_02 + _m4storage[10] * det2_01_01;
        double det3_201_013 = _m4storage[8] * det2_01_13 - _m4storage[9] * det2_01_03 + _m4storage[11] * det2_01_01;
        double det3_201_023 = _m4storage[8] * det2_01_23 - _m4storage[10] * det2_01_03 + _m4storage[11] * det2_01_02;
        double det3_201_123 = _m4storage[9] * det2_01_23 - _m4storage[10] * det2_01_13 + _m4storage[11] * det2_01_12;
        return (-det3_201_123) * _m4storage[12] + det3_201_023 * _m4storage[13] - det3_201_013 * _m4storage[14] + det3_201_012 * _m4storage[15];
    }

    /// <summary>Returns the dot product of row [i] and [v].</summary>
    public double DotRow(long i, Vector4OfVector4 v)
    {
        double[] vStorage = v._v4storage;
        return _m4storage[i] * vStorage[0] + _m4storage[4 + i] * vStorage[1] + _m4storage[8 + i] * vStorage[2] + _m4storage[12 + i] * vStorage[3];
    }

    /// <summary>Returns the dot product of column [j] and [v].</summary>
    public double DotColumn(long j, Vector4OfVector4 v)
    {
        double[] vStorage = v._v4storage;
        return _m4storage[j * 4] * vStorage[0] + _m4storage[j * 4 + 1] * vStorage[1] + _m4storage[j * 4 + 2] * vStorage[2] + _m4storage[j * 4 + 3] * vStorage[3];
    }

    /// <summary>
    /// Returns the trace of the matrix. The trace of a matrix is the sum of the
    /// diagonal entries.
    /// </summary>
    public double Trace()
    {
        double t = 0.0;
        t += _m4storage[0];
        t += _m4storage[5];
        t += _m4storage[10];
        t += _m4storage[15];
        return t;
    }

    /// <summary>Returns infinity norm of the matrix. Used for numerical analysis.</summary>
    public double InfinityNorm()
    {
        double norm = 0.0;
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs(_m4storage[0]);
            rowNorm += System.Math.Abs(_m4storage[1]);
            rowNorm += System.Math.Abs(_m4storage[2]);
            rowNorm += System.Math.Abs(_m4storage[3]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs(_m4storage[4]);
            rowNorm += System.Math.Abs(_m4storage[5]);
            rowNorm += System.Math.Abs(_m4storage[6]);
            rowNorm += System.Math.Abs(_m4storage[7]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs(_m4storage[8]);
            rowNorm += System.Math.Abs(_m4storage[9]);
            rowNorm += System.Math.Abs(_m4storage[10]);
            rowNorm += System.Math.Abs(_m4storage[11]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs(_m4storage[12]);
            rowNorm += System.Math.Abs(_m4storage[13]);
            rowNorm += System.Math.Abs(_m4storage[14]);
            rowNorm += System.Math.Abs(_m4storage[15]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        return norm;
    }

    /// <summary>Returns relative error between this and [correct]</summary>
    public double RelativeError(Matrix4OfMatrix4 correct)
    {
        var diff = correct - this;
        double correctNorm = correct.InfinityNorm();
        double diffNorm = diff.InfinityNorm();
        return diffNorm / correctNorm;
    }

    /// <summary>Returns absolute error between this and [correct]</summary>
    public double AbsoluteError(Matrix4OfMatrix4 correct)
    {
        double thisNorm = InfinityNorm();
        double correctNorm = correct.InfinityNorm();
        double diffNorm = System.Math.Abs((thisNorm - correctNorm));
        return diffNorm;
    }

    /// <summary>
    /// Returns the translation vector from this homogeneous transformation
    /// matrix.
    /// </summary>
    public Vector3OfVector3 GetTranslation()
    {
        double z = _m4storage[14];
        double y = _m4storage[13];
        double x = _m4storage[12];
        return Vector3OfVector3.Create(x, y, z);
    }

    /// <summary>Sets the translation vector in this homogeneous transformation matrix.</summary>
    public void SetTranslation(Vector3OfVector3 t)
    {
        double[] tStorage = t._v3storage;
        double z = tStorage[2];
        double y = tStorage[1];
        double x = tStorage[0];
        _m4storage[14] = z;
        _m4storage[13] = y;
        _m4storage[12] = x;
    }

    /// <summary>Sets the translation vector in this homogeneous transformation matrix.</summary>
    public void SetTranslationRaw(double x, double y, double z)
    {
        _m4storage[14] = z;
        _m4storage[13] = y;
        _m4storage[12] = x;
    }

    /// <summary>Returns the rotation matrix from this homogeneous transformation matrix.</summary>
    public Matrix3OfMatrix3 GetRotation()
    {
        var r = new Matrix3OfMatrix3(default(Matrix3OfMatrix3.CtorZero));
        CopyRotation(r);
        return r;
    }

    /// <summary>
    /// Copies the rotation matrix from this homogeneous transformation matrix
    /// into [rotation].
    /// </summary>
    public void CopyRotation(Matrix3OfMatrix3 rotation)
    {
        double[] rStorage = rotation._m3storage;
        rStorage[0] = _m4storage[0];
        rStorage[1] = _m4storage[1];
        rStorage[2] = _m4storage[2];
        rStorage[3] = _m4storage[4];
        rStorage[4] = _m4storage[5];
        rStorage[5] = _m4storage[6];
        rStorage[6] = _m4storage[8];
        rStorage[7] = _m4storage[9];
        rStorage[8] = _m4storage[10];
    }

    /// <summary>Sets the rotation matrix in this homogeneous transformation matrix.</summary>
    public void SetRotation(Matrix3OfMatrix3 r)
    {
        double[] rStorage = r._m3storage;
        _m4storage[0] = rStorage[0];
        _m4storage[1] = rStorage[1];
        _m4storage[2] = rStorage[2];
        _m4storage[4] = rStorage[3];
        _m4storage[5] = rStorage[4];
        _m4storage[6] = rStorage[5];
        _m4storage[8] = rStorage[6];
        _m4storage[9] = rStorage[7];
        _m4storage[10] = rStorage[8];
    }

    /// <summary>
    /// Returns the normal matrix from this homogeneous transformation matrix.
    ///
    /// The normal matrix is the transpose of the inverse of the top-left 3x3 part
    /// of this 4x4 matrix.
    /// </summary>
    public Matrix3OfMatrix3 GetNormalMatrix()
    {
        var o25_ = Matrix3OfMatrix3.Identity();
        o25_.CopyNormalMatrix(this);
        return o25_;
    }

    /// <summary>Returns the max scale value of the 3 axes.</summary>
    public double GetMaxScaleOnAxis()
    {
        double scaleXSq = _m4storage[0] * _m4storage[0] + _m4storage[1] * _m4storage[1] + _m4storage[2] * _m4storage[2];
        double scaleYSq = _m4storage[4] * _m4storage[4] + _m4storage[5] * _m4storage[5] + _m4storage[6] * _m4storage[6];
        double scaleZSq = _m4storage[8] * _m4storage[8] + _m4storage[9] * _m4storage[9] + _m4storage[10] * _m4storage[10];
        return System.Math.Sqrt(System.Math.Max(scaleXSq, System.Math.Max(scaleYSq, scaleZSq)));
    }

    /// <summary>Transposes just the upper 3x3 rotation matrix.</summary>
    public void TransposeRotation()
    {
        double temp = default;
        temp = _m4storage[1];
        _m4storage[1] = _m4storage[4];
        _m4storage[4] = temp;
        temp = _m4storage[2];
        _m4storage[2] = _m4storage[8];
        _m4storage[8] = temp;
        temp = _m4storage[4];
        _m4storage[4] = _m4storage[1];
        _m4storage[1] = temp;
        temp = _m4storage[6];
        _m4storage[6] = _m4storage[9];
        _m4storage[9] = temp;
        temp = _m4storage[8];
        _m4storage[8] = _m4storage[2];
        _m4storage[2] = temp;
        temp = _m4storage[9];
        _m4storage[9] = _m4storage[6];
        _m4storage[6] = temp;
    }

    /// <summary>Invert this.</summary>
    public double Invert()
    {
        return CopyInverse(this);
    }

    /// <summary>Set this matrix to be the inverse of [arg]</summary>
    public double CopyInverse(Matrix4OfMatrix4 arg)
    {
        double[] argStorage = arg._m4storage;
        double a00 = argStorage[0];
        double a01 = argStorage[1];
        double a02 = argStorage[2];
        double a03 = argStorage[3];
        double a10 = argStorage[4];
        double a11 = argStorage[5];
        double a12 = argStorage[6];
        double a13 = argStorage[7];
        double a20 = argStorage[8];
        double a21 = argStorage[9];
        double a22 = argStorage[10];
        double a23 = argStorage[11];
        double a30 = argStorage[12];
        double a31 = argStorage[13];
        double a32 = argStorage[14];
        double a33 = argStorage[15];
        double b00 = a00 * a11 - a01 * a10;
        double b01 = a00 * a12 - a02 * a10;
        double b02 = a00 * a13 - a03 * a10;
        double b03 = a01 * a12 - a02 * a11;
        double b04 = a01 * a13 - a03 * a11;
        double b05 = a02 * a13 - a03 * a12;
        double b06 = a20 * a31 - a21 * a30;
        double b07 = a20 * a32 - a22 * a30;
        double b08 = a20 * a33 - a23 * a30;
        double b09 = a21 * a32 - a22 * a31;
        double b10 = a21 * a33 - a23 * a31;
        double b11 = a22 * a33 - a23 * a32;
        double det = b00 * b11 - b01 * b10 + b02 * b09 + b03 * b08 - b04 * b07 + b05 * b06;
        if (det == 0.0)
        {
            SetFrom(arg);
            return 0.0;
        }
        double invDet = 1.0 / det;
        _m4storage[0] = (a11 * b11 - a12 * b10 + a13 * b09) * invDet;
        _m4storage[1] = ((-a01) * b11 + a02 * b10 - a03 * b09) * invDet;
        _m4storage[2] = (a31 * b05 - a32 * b04 + a33 * b03) * invDet;
        _m4storage[3] = ((-a21) * b05 + a22 * b04 - a23 * b03) * invDet;
        _m4storage[4] = ((-a10) * b11 + a12 * b08 - a13 * b07) * invDet;
        _m4storage[5] = (a00 * b11 - a02 * b08 + a03 * b07) * invDet;
        _m4storage[6] = ((-a30) * b05 + a32 * b02 - a33 * b01) * invDet;
        _m4storage[7] = (a20 * b05 - a22 * b02 + a23 * b01) * invDet;
        _m4storage[8] = (a10 * b10 - a11 * b08 + a13 * b06) * invDet;
        _m4storage[9] = ((-a00) * b10 + a01 * b08 - a03 * b06) * invDet;
        _m4storage[10] = (a30 * b04 - a31 * b02 + a33 * b00) * invDet;
        _m4storage[11] = ((-a20) * b04 + a21 * b02 - a23 * b00) * invDet;
        _m4storage[12] = ((-a10) * b09 + a11 * b07 - a12 * b06) * invDet;
        _m4storage[13] = (a00 * b09 - a01 * b07 + a02 * b06) * invDet;
        _m4storage[14] = ((-a30) * b03 + a31 * b01 - a32 * b00) * invDet;
        _m4storage[15] = (a20 * b03 - a21 * b01 + a22 * b00) * invDet;
        return det;
    }

    public double InvertRotation()
    {
        double det = Determinant();
        if (det == 0.0)
        {
            return 0.0;
        }
        double invDet = 1.0 / det;
        double ix = default;
        double iy = default;
        double iz = default;
        double jx = default;
        double jy = default;
        double jz = default;
        double kx = default;
        double ky = default;
        double kz = default;
        ix = invDet * (_m4storage[5] * _m4storage[10] - _m4storage[6] * _m4storage[9]);
        iy = invDet * (_m4storage[2] * _m4storage[9] - _m4storage[1] * _m4storage[10]);
        iz = invDet * (_m4storage[1] * _m4storage[6] - _m4storage[2] * _m4storage[5]);
        jx = invDet * (_m4storage[6] * _m4storage[8] - _m4storage[4] * _m4storage[10]);
        jy = invDet * (_m4storage[0] * _m4storage[10] - _m4storage[2] * _m4storage[8]);
        jz = invDet * (_m4storage[2] * _m4storage[4] - _m4storage[0] * _m4storage[6]);
        kx = invDet * (_m4storage[4] * _m4storage[9] - _m4storage[5] * _m4storage[8]);
        ky = invDet * (_m4storage[1] * _m4storage[8] - _m4storage[0] * _m4storage[9]);
        kz = invDet * (_m4storage[0] * _m4storage[5] - _m4storage[1] * _m4storage[4]);
        _m4storage[0] = ix;
        _m4storage[1] = iy;
        _m4storage[2] = iz;
        _m4storage[4] = jx;
        _m4storage[5] = jy;
        _m4storage[6] = jz;
        _m4storage[8] = kx;
        _m4storage[9] = ky;
        _m4storage[10] = kz;
        return det;
    }

    /// <summary>Sets the upper 3x3 to a rotation of [radians] around X</summary>
    public void SetRotationX(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        _m4storage[0] = 1.0;
        _m4storage[1] = 0.0;
        _m4storage[2] = 0.0;
        _m4storage[4] = 0.0;
        _m4storage[5] = c;
        _m4storage[6] = s;
        _m4storage[8] = 0.0;
        _m4storage[9] = -s;
        _m4storage[10] = c;
        _m4storage[3] = 0.0;
        _m4storage[7] = 0.0;
        _m4storage[11] = 0.0;
    }

    /// <summary>Sets the upper 3x3 to a rotation of [radians] around Y</summary>
    public void SetRotationY(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        _m4storage[0] = c;
        _m4storage[1] = 0.0;
        _m4storage[2] = -s;
        _m4storage[4] = 0.0;
        _m4storage[5] = 1.0;
        _m4storage[6] = 0.0;
        _m4storage[8] = s;
        _m4storage[9] = 0.0;
        _m4storage[10] = c;
        _m4storage[3] = 0.0;
        _m4storage[7] = 0.0;
        _m4storage[11] = 0.0;
    }

    /// <summary>Sets the upper 3x3 to a rotation of [radians] around Z</summary>
    public void SetRotationZ(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        _m4storage[0] = c;
        _m4storage[1] = s;
        _m4storage[2] = 0.0;
        _m4storage[4] = -s;
        _m4storage[5] = c;
        _m4storage[6] = 0.0;
        _m4storage[8] = 0.0;
        _m4storage[9] = 0.0;
        _m4storage[10] = 1.0;
        _m4storage[3] = 0.0;
        _m4storage[7] = 0.0;
        _m4storage[11] = 0.0;
    }

    /// <summary>Converts into Adjugate matrix and scales by [scale]</summary>
    public void ScaleAdjoint(double scale)
    {
        // Adapted from code by Richard Carling.
        double a1 = _m4storage[0];
        double b1 = _m4storage[4];
        double c1 = _m4storage[8];
        double d1 = _m4storage[12];
        double a2 = _m4storage[1];
        double b2 = _m4storage[5];
        double c2 = _m4storage[9];
        double d2 = _m4storage[13];
        double a3 = _m4storage[2];
        double b3 = _m4storage[6];
        double c3 = _m4storage[10];
        double d3 = _m4storage[14];
        double a4 = _m4storage[3];
        double b4 = _m4storage[7];
        double c4 = _m4storage[11];
        double d4 = _m4storage[15];
        _m4storage[0] = (b2 * (c3 * d4 - c4 * d3) - c2 * (b3 * d4 - b4 * d3) + d2 * (b3 * c4 - b4 * c3)) * scale;
        _m4storage[1] = (-(a2 * (c3 * d4 - c4 * d3) - c2 * (a3 * d4 - a4 * d3) + d2 * (a3 * c4 - a4 * c3))) * scale;
        _m4storage[2] = (a2 * (b3 * d4 - b4 * d3) - b2 * (a3 * d4 - a4 * d3) + d2 * (a3 * b4 - a4 * b3)) * scale;
        _m4storage[3] = (-(a2 * (b3 * c4 - b4 * c3) - b2 * (a3 * c4 - a4 * c3) + c2 * (a3 * b4 - a4 * b3))) * scale;
        _m4storage[4] = (-(b1 * (c3 * d4 - c4 * d3) - c1 * (b3 * d4 - b4 * d3) + d1 * (b3 * c4 - b4 * c3))) * scale;
        _m4storage[5] = (a1 * (c3 * d4 - c4 * d3) - c1 * (a3 * d4 - a4 * d3) + d1 * (a3 * c4 - a4 * c3)) * scale;
        _m4storage[6] = (-(a1 * (b3 * d4 - b4 * d3) - b1 * (a3 * d4 - a4 * d3) + d1 * (a3 * b4 - a4 * b3))) * scale;
        _m4storage[7] = (a1 * (b3 * c4 - b4 * c3) - b1 * (a3 * c4 - a4 * c3) + c1 * (a3 * b4 - a4 * b3)) * scale;
        _m4storage[8] = (b1 * (c2 * d4 - c4 * d2) - c1 * (b2 * d4 - b4 * d2) + d1 * (b2 * c4 - b4 * c2)) * scale;
        _m4storage[9] = (-(a1 * (c2 * d4 - c4 * d2) - c1 * (a2 * d4 - a4 * d2) + d1 * (a2 * c4 - a4 * c2))) * scale;
        _m4storage[10] = (a1 * (b2 * d4 - b4 * d2) - b1 * (a2 * d4 - a4 * d2) + d1 * (a2 * b4 - a4 * b2)) * scale;
        _m4storage[11] = (-(a1 * (b2 * c4 - b4 * c2) - b1 * (a2 * c4 - a4 * c2) + c1 * (a2 * b4 - a4 * b2))) * scale;
        _m4storage[12] = (-(b1 * (c2 * d3 - c3 * d2) - c1 * (b2 * d3 - b3 * d2) + d1 * (b2 * c3 - b3 * c2))) * scale;
        _m4storage[13] = (a1 * (c2 * d3 - c3 * d2) - c1 * (a2 * d3 - a3 * d2) + d1 * (a2 * c3 - a3 * c2)) * scale;
        _m4storage[14] = (-(a1 * (b2 * d3 - b3 * d2) - b1 * (a2 * d3 - a3 * d2) + d1 * (a2 * b3 - a3 * b2))) * scale;
        _m4storage[15] = (a1 * (b2 * c3 - b3 * c2) - b1 * (a2 * c3 - a3 * c2) + c1 * (a2 * b3 - a3 * b2)) * scale;
    }

    /// <summary>
    /// Rotates [arg] by the absolute rotation of this
    /// Returns [arg].
    /// Primarily used by AABB transformation code.
    /// </summary>
    public Vector3OfVector3 AbsoluteRotate(Vector3OfVector3 arg)
    {
        double m00 = System.Math.Abs(_m4storage[0]);
        double m01 = System.Math.Abs(_m4storage[4]);
        double m02 = System.Math.Abs(_m4storage[8]);
        double m10 = System.Math.Abs(_m4storage[1]);
        double m11 = System.Math.Abs(_m4storage[5]);
        double m12 = System.Math.Abs(_m4storage[9]);
        double m20 = System.Math.Abs(_m4storage[2]);
        double m21 = System.Math.Abs(_m4storage[6]);
        double m22 = System.Math.Abs(_m4storage[10]);
        double[] argStorage = arg._v3storage;
        double x = argStorage[0];
        double y = argStorage[1];
        double z = argStorage[2];
        argStorage[0] = x * m00 + y * m01 + z * m02 + 0.0 * 0.0;
        argStorage[1] = x * m10 + y * m11 + z * m12 + 0.0 * 0.0;
        argStorage[2] = x * m20 + y * m21 + z * m22 + 0.0 * 0.0;
        return arg;
    }

    /// <summary>Adds [o] to this.</summary>
    public void Add(Matrix4OfMatrix4 o)
    {
        double[] oStorage = o._m4storage;
        _m4storage[0] = _m4storage[0] + oStorage[0];
        _m4storage[1] = _m4storage[1] + oStorage[1];
        _m4storage[2] = _m4storage[2] + oStorage[2];
        _m4storage[3] = _m4storage[3] + oStorage[3];
        _m4storage[4] = _m4storage[4] + oStorage[4];
        _m4storage[5] = _m4storage[5] + oStorage[5];
        _m4storage[6] = _m4storage[6] + oStorage[6];
        _m4storage[7] = _m4storage[7] + oStorage[7];
        _m4storage[8] = _m4storage[8] + oStorage[8];
        _m4storage[9] = _m4storage[9] + oStorage[9];
        _m4storage[10] = _m4storage[10] + oStorage[10];
        _m4storage[11] = _m4storage[11] + oStorage[11];
        _m4storage[12] = _m4storage[12] + oStorage[12];
        _m4storage[13] = _m4storage[13] + oStorage[13];
        _m4storage[14] = _m4storage[14] + oStorage[14];
        _m4storage[15] = _m4storage[15] + oStorage[15];
    }

    /// <summary>Subtracts [o] from this.</summary>
    public void Sub(Matrix4OfMatrix4 o)
    {
        double[] oStorage = o._m4storage;
        _m4storage[0] = _m4storage[0] - oStorage[0];
        _m4storage[1] = _m4storage[1] - oStorage[1];
        _m4storage[2] = _m4storage[2] - oStorage[2];
        _m4storage[3] = _m4storage[3] - oStorage[3];
        _m4storage[4] = _m4storage[4] - oStorage[4];
        _m4storage[5] = _m4storage[5] - oStorage[5];
        _m4storage[6] = _m4storage[6] - oStorage[6];
        _m4storage[7] = _m4storage[7] - oStorage[7];
        _m4storage[8] = _m4storage[8] - oStorage[8];
        _m4storage[9] = _m4storage[9] - oStorage[9];
        _m4storage[10] = _m4storage[10] - oStorage[10];
        _m4storage[11] = _m4storage[11] - oStorage[11];
        _m4storage[12] = _m4storage[12] - oStorage[12];
        _m4storage[13] = _m4storage[13] - oStorage[13];
        _m4storage[14] = _m4storage[14] - oStorage[14];
        _m4storage[15] = _m4storage[15] - oStorage[15];
    }

    /// <summary>Negate this.</summary>
    public void Negate()
    {
        _m4storage[0] = -_m4storage[0];
        _m4storage[1] = -_m4storage[1];
        _m4storage[2] = -_m4storage[2];
        _m4storage[3] = -_m4storage[3];
        _m4storage[4] = -_m4storage[4];
        _m4storage[5] = -_m4storage[5];
        _m4storage[6] = -_m4storage[6];
        _m4storage[7] = -_m4storage[7];
        _m4storage[8] = -_m4storage[8];
        _m4storage[9] = -_m4storage[9];
        _m4storage[10] = -_m4storage[10];
        _m4storage[11] = -_m4storage[11];
        _m4storage[12] = -_m4storage[12];
        _m4storage[13] = -_m4storage[13];
        _m4storage[14] = -_m4storage[14];
        _m4storage[15] = -_m4storage[15];
    }

    /// <summary>Multiply this by [arg].</summary>
    public void Multiply(Matrix4OfMatrix4 arg)
    {
        double m00 = _m4storage[0];
        double m01 = _m4storage[4];
        double m02 = _m4storage[8];
        double m03 = _m4storage[12];
        double m10 = _m4storage[1];
        double m11 = _m4storage[5];
        double m12 = _m4storage[9];
        double m13 = _m4storage[13];
        double m20 = _m4storage[2];
        double m21 = _m4storage[6];
        double m22 = _m4storage[10];
        double m23 = _m4storage[14];
        double m30 = _m4storage[3];
        double m31 = _m4storage[7];
        double m32 = _m4storage[11];
        double m33 = _m4storage[15];
        double[] argStorage = arg._m4storage;
        double n00 = argStorage[0];
        double n01 = argStorage[4];
        double n02 = argStorage[8];
        double n03 = argStorage[12];
        double n10 = argStorage[1];
        double n11 = argStorage[5];
        double n12 = argStorage[9];
        double n13 = argStorage[13];
        double n20 = argStorage[2];
        double n21 = argStorage[6];
        double n22 = argStorage[10];
        double n23 = argStorage[14];
        double n30 = argStorage[3];
        double n31 = argStorage[7];
        double n32 = argStorage[11];
        double n33 = argStorage[15];
        _m4storage[0] = (m00 * n00) + (m01 * n10) + (m02 * n20) + (m03 * n30);
        _m4storage[4] = (m00 * n01) + (m01 * n11) + (m02 * n21) + (m03 * n31);
        _m4storage[8] = (m00 * n02) + (m01 * n12) + (m02 * n22) + (m03 * n32);
        _m4storage[12] = (m00 * n03) + (m01 * n13) + (m02 * n23) + (m03 * n33);
        _m4storage[1] = (m10 * n00) + (m11 * n10) + (m12 * n20) + (m13 * n30);
        _m4storage[5] = (m10 * n01) + (m11 * n11) + (m12 * n21) + (m13 * n31);
        _m4storage[9] = (m10 * n02) + (m11 * n12) + (m12 * n22) + (m13 * n32);
        _m4storage[13] = (m10 * n03) + (m11 * n13) + (m12 * n23) + (m13 * n33);
        _m4storage[2] = (m20 * n00) + (m21 * n10) + (m22 * n20) + (m23 * n30);
        _m4storage[6] = (m20 * n01) + (m21 * n11) + (m22 * n21) + (m23 * n31);
        _m4storage[10] = (m20 * n02) + (m21 * n12) + (m22 * n22) + (m23 * n32);
        _m4storage[14] = (m20 * n03) + (m21 * n13) + (m22 * n23) + (m23 * n33);
        _m4storage[3] = (m30 * n00) + (m31 * n10) + (m32 * n20) + (m33 * n30);
        _m4storage[7] = (m30 * n01) + (m31 * n11) + (m32 * n21) + (m33 * n31);
        _m4storage[11] = (m30 * n02) + (m31 * n12) + (m32 * n22) + (m33 * n32);
        _m4storage[15] = (m30 * n03) + (m31 * n13) + (m32 * n23) + (m33 * n33);
    }

    /// <summary>
    /// Computes the result of `arg x this` and stores the result in-place in
    /// `this`.
    ///
    /// This method does not alter the [Matrix4] in [arg].
    /// </summary>
    public void LeftMultiply(Matrix4OfMatrix4 arg)
    {
        double[] argStorage = arg._m4storage;
        double m00 = argStorage[0];
        double m01 = argStorage[4];
        double m02 = argStorage[8];
        double m03 = argStorage[12];
        double m10 = argStorage[1];
        double m11 = argStorage[5];
        double m12 = argStorage[9];
        double m13 = argStorage[13];
        double m20 = argStorage[2];
        double m21 = argStorage[6];
        double m22 = argStorage[10];
        double m23 = argStorage[14];
        double m30 = argStorage[3];
        double m31 = argStorage[7];
        double m32 = argStorage[11];
        double m33 = argStorage[15];
        double[] bStorage = _m4storage;
        double n00 = bStorage[0];
        double n01 = bStorage[4];
        double n02 = bStorage[8];
        double n03 = bStorage[12];
        double n10 = bStorage[1];
        double n11 = bStorage[5];
        double n12 = bStorage[9];
        double n13 = bStorage[13];
        double n20 = bStorage[2];
        double n21 = bStorage[6];
        double n22 = bStorage[10];
        double n23 = bStorage[14];
        double n30 = bStorage[3];
        double n31 = bStorage[7];
        double n32 = bStorage[11];
        double n33 = bStorage[15];
        bStorage[0] = (m00 * n00) + (m01 * n10) + (m02 * n20) + (m03 * n30);
        bStorage[4] = (m00 * n01) + (m01 * n11) + (m02 * n21) + (m03 * n31);
        bStorage[8] = (m00 * n02) + (m01 * n12) + (m02 * n22) + (m03 * n32);
        bStorage[12] = (m00 * n03) + (m01 * n13) + (m02 * n23) + (m03 * n33);
        bStorage[1] = (m10 * n00) + (m11 * n10) + (m12 * n20) + (m13 * n30);
        bStorage[5] = (m10 * n01) + (m11 * n11) + (m12 * n21) + (m13 * n31);
        bStorage[9] = (m10 * n02) + (m11 * n12) + (m12 * n22) + (m13 * n32);
        bStorage[13] = (m10 * n03) + (m11 * n13) + (m12 * n23) + (m13 * n33);
        bStorage[2] = (m20 * n00) + (m21 * n10) + (m22 * n20) + (m23 * n30);
        bStorage[6] = (m20 * n01) + (m21 * n11) + (m22 * n21) + (m23 * n31);
        bStorage[10] = (m20 * n02) + (m21 * n12) + (m22 * n22) + (m23 * n32);
        bStorage[14] = (m20 * n03) + (m21 * n13) + (m22 * n23) + (m23 * n33);
        bStorage[3] = (m30 * n00) + (m31 * n10) + (m32 * n20) + (m33 * n30);
        bStorage[7] = (m30 * n01) + (m31 * n11) + (m32 * n21) + (m33 * n31);
        bStorage[11] = (m30 * n02) + (m31 * n12) + (m32 * n22) + (m33 * n32);
        bStorage[15] = (m30 * n03) + (m31 * n13) + (m32 * n23) + (m33 * n33);
    }

    /// <summary>Multiply a copy of this with [arg].</summary>
    public Matrix4OfMatrix4 Multiplied(Matrix4OfMatrix4 arg)
    {
        var o26_ = Clone();
        o26_.Multiply(arg);
        return o26_;
    }

    /// <summary>Multiply a transposed this with [arg].</summary>
    public void TransposeMultiply(Matrix4OfMatrix4 arg)
    {
        double m00 = _m4storage[0];
        double m01 = _m4storage[1];
        double m02 = _m4storage[2];
        double m03 = _m4storage[3];
        double m10 = _m4storage[4];
        double m11 = _m4storage[5];
        double m12 = _m4storage[6];
        double m13 = _m4storage[7];
        double m20 = _m4storage[8];
        double m21 = _m4storage[9];
        double m22 = _m4storage[10];
        double m23 = _m4storage[11];
        double m30 = _m4storage[12];
        double m31 = _m4storage[13];
        double m32 = _m4storage[14];
        double m33 = _m4storage[15];
        double[] argStorage = arg._m4storage;
        _m4storage[0] = (m00 * argStorage[0]) + (m01 * argStorage[1]) + (m02 * argStorage[2]) + (m03 * argStorage[3]);
        _m4storage[4] = (m00 * argStorage[4]) + (m01 * argStorage[5]) + (m02 * argStorage[6]) + (m03 * argStorage[7]);
        _m4storage[8] = (m00 * argStorage[8]) + (m01 * argStorage[9]) + (m02 * argStorage[10]) + (m03 * argStorage[11]);
        _m4storage[12] = (m00 * argStorage[12]) + (m01 * argStorage[13]) + (m02 * argStorage[14]) + (m03 * argStorage[15]);
        _m4storage[1] = (m10 * argStorage[0]) + (m11 * argStorage[1]) + (m12 * argStorage[2]) + (m13 * argStorage[3]);
        _m4storage[5] = (m10 * argStorage[4]) + (m11 * argStorage[5]) + (m12 * argStorage[6]) + (m13 * argStorage[7]);
        _m4storage[9] = (m10 * argStorage[8]) + (m11 * argStorage[9]) + (m12 * argStorage[10]) + (m13 * argStorage[11]);
        _m4storage[13] = (m10 * argStorage[12]) + (m11 * argStorage[13]) + (m12 * argStorage[14]) + (m13 * argStorage[15]);
        _m4storage[2] = (m20 * argStorage[0]) + (m21 * argStorage[1]) + (m22 * argStorage[2]) + (m23 * argStorage[3]);
        _m4storage[6] = (m20 * argStorage[4]) + (m21 * argStorage[5]) + (m22 * argStorage[6]) + (m23 * argStorage[7]);
        _m4storage[10] = (m20 * argStorage[8]) + (m21 * argStorage[9]) + (m22 * argStorage[10]) + (m23 * argStorage[11]);
        _m4storage[14] = (m20 * argStorage[12]) + (m21 * argStorage[13]) + (m22 * argStorage[14]) + (m23 * argStorage[15]);
        _m4storage[3] = (m30 * argStorage[0]) + (m31 * argStorage[1]) + (m32 * argStorage[2]) + (m33 * argStorage[3]);
        _m4storage[7] = (m30 * argStorage[4]) + (m31 * argStorage[5]) + (m32 * argStorage[6]) + (m33 * argStorage[7]);
        _m4storage[11] = (m30 * argStorage[8]) + (m31 * argStorage[9]) + (m32 * argStorage[10]) + (m33 * argStorage[11]);
        _m4storage[15] = (m30 * argStorage[12]) + (m31 * argStorage[13]) + (m32 * argStorage[14]) + (m33 * argStorage[15]);
    }

    /// <summary>Multiply this with a transposed [arg].</summary>
    public void MultiplyTranspose(Matrix4OfMatrix4 arg)
    {
        double m00 = _m4storage[0];
        double m01 = _m4storage[4];
        double m02 = _m4storage[8];
        double m03 = _m4storage[12];
        double m10 = _m4storage[1];
        double m11 = _m4storage[5];
        double m12 = _m4storage[9];
        double m13 = _m4storage[13];
        double m20 = _m4storage[2];
        double m21 = _m4storage[6];
        double m22 = _m4storage[10];
        double m23 = _m4storage[14];
        double m30 = _m4storage[3];
        double m31 = _m4storage[7];
        double m32 = _m4storage[11];
        double m33 = _m4storage[15];
        double[] argStorage = arg._m4storage;
        _m4storage[0] = (m00 * argStorage[0]) + (m01 * argStorage[4]) + (m02 * argStorage[8]) + (m03 * argStorage[12]);
        _m4storage[4] = (m00 * argStorage[1]) + (m01 * argStorage[5]) + (m02 * argStorage[9]) + (m03 * argStorage[13]);
        _m4storage[8] = (m00 * argStorage[2]) + (m01 * argStorage[6]) + (m02 * argStorage[10]) + (m03 * argStorage[14]);
        _m4storage[12] = (m00 * argStorage[3]) + (m01 * argStorage[7]) + (m02 * argStorage[11]) + (m03 * argStorage[15]);
        _m4storage[1] = (m10 * argStorage[0]) + (m11 * argStorage[4]) + (m12 * argStorage[8]) + (m13 * argStorage[12]);
        _m4storage[5] = (m10 * argStorage[1]) + (m11 * argStorage[5]) + (m12 * argStorage[9]) + (m13 * argStorage[13]);
        _m4storage[9] = (m10 * argStorage[2]) + (m11 * argStorage[6]) + (m12 * argStorage[10]) + (m13 * argStorage[14]);
        _m4storage[13] = (m10 * argStorage[3]) + (m11 * argStorage[7]) + (m12 * argStorage[11]) + (m13 * argStorage[15]);
        _m4storage[2] = (m20 * argStorage[0]) + (m21 * argStorage[4]) + (m22 * argStorage[8]) + (m23 * argStorage[12]);
        _m4storage[6] = (m20 * argStorage[1]) + (m21 * argStorage[5]) + (m22 * argStorage[9]) + (m23 * argStorage[13]);
        _m4storage[10] = (m20 * argStorage[2]) + (m21 * argStorage[6]) + (m22 * argStorage[10]) + (m23 * argStorage[14]);
        _m4storage[14] = (m20 * argStorage[3]) + (m21 * argStorage[7]) + (m22 * argStorage[11]) + (m23 * argStorage[15]);
        _m4storage[3] = (m30 * argStorage[0]) + (m31 * argStorage[4]) + (m32 * argStorage[8]) + (m33 * argStorage[12]);
        _m4storage[7] = (m30 * argStorage[1]) + (m31 * argStorage[5]) + (m32 * argStorage[9]) + (m33 * argStorage[13]);
        _m4storage[11] = (m30 * argStorage[2]) + (m31 * argStorage[6]) + (m32 * argStorage[10]) + (m33 * argStorage[14]);
        _m4storage[15] = (m30 * argStorage[3]) + (m31 * argStorage[7]) + (m32 * argStorage[11]) + (m33 * argStorage[15]);
    }

    /// <summary>Decomposes this into [translation], [rotation] and [scale] components.</summary>
    public void Decompose(Vector3OfVector3 translation, QuaternionOfQuaternion rotation, Vector3OfVector3 scale)
    {
        var v = (_decomposeV ??= new Vector3OfVector3(default(Vector3OfVector3.CtorZero)));
        double sx = (D.Also(v, o27_ => { o27_.SetValues(_m4storage[0], _m4storage[1], _m4storage[2]); })).Length;
        double sy = (D.Also(v, o28_ => { o28_.SetValues(_m4storage[4], _m4storage[5], _m4storage[6]); })).Length;
        double sz = (D.Also(v, o29_ => { o29_.SetValues(_m4storage[8], _m4storage[9], _m4storage[10]); })).Length;
        if (Determinant() < 0L)
        {
            sx = -sx;
        }
        translation._v3storage[0] = _m4storage[12];
        translation._v3storage[1] = _m4storage[13];
        translation._v3storage[2] = _m4storage[14];
        double invSX = 1.0 / sx;
        double invSY = 1.0 / sy;
        double invSZ = 1.0 / sz;
        var m = (_decomposeM ??= new Matrix4OfMatrix4(default(Matrix4OfMatrix4.CtorZero)));
        m.SetFrom(this);
        m._m4storage[0] *= invSX;
        m._m4storage[1] *= invSX;
        m._m4storage[2] *= invSX;
        m._m4storage[4] *= invSY;
        m._m4storage[5] *= invSY;
        m._m4storage[6] *= invSY;
        m._m4storage[8] *= invSZ;
        m._m4storage[9] *= invSZ;
        m._m4storage[10] *= invSZ;
        var r = (_decomposeR ??= new Matrix3OfMatrix3(default(Matrix3OfMatrix3.CtorZero)));
        m.CopyRotation(r);
        rotation.SetFromRotation(r);
        scale._v3storage[0] = sx;
        scale._v3storage[1] = sy;
        scale._v3storage[2] = sz;
    }

    /// <summary>Rotate [arg] of type [Vector3] using the rotation defined by this.</summary>
    public Vector3OfVector3 Rotate3(Vector3OfVector3 arg)
    {
        double[] argStorage = arg._v3storage;
        double x_ = (_m4storage[0] * argStorage[0]) + (_m4storage[4] * argStorage[1]) + (_m4storage[8] * argStorage[2]);
        double y_ = (_m4storage[1] * argStorage[0]) + (_m4storage[5] * argStorage[1]) + (_m4storage[9] * argStorage[2]);
        double z_ = (_m4storage[2] * argStorage[0]) + (_m4storage[6] * argStorage[1]) + (_m4storage[10] * argStorage[2]);
        argStorage[0] = x_;
        argStorage[1] = y_;
        argStorage[2] = z_;
        return arg;
    }

    /// <summary>
    /// Rotate a copy of [arg] of type [Vector3] using the rotation defined by
    /// this. If a [out] parameter is supplied, the copy is stored in [out].
    /// </summary>
    public Vector3OfVector3 Rotated3(Vector3OfVector3 arg, Vector3OfVector3 @out = null)
    {
        if (@out is null)
        {
            @out = Vector3OfVector3.Copy(arg);
        }
        else
        {
            @out.SetFrom(arg);
        }
        return Rotate3(@out);
    }

    /// <summary>
    /// Transform [arg] of type [Vector3] using the transformation defined by
    /// this.
    /// </summary>
    public Vector3OfVector3 Transform3(Vector3OfVector3 arg)
    {
        double[] argStorage = arg._v3storage;
        double x_ = (_m4storage[0] * argStorage[0]) + (_m4storage[4] * argStorage[1]) + (_m4storage[8] * argStorage[2]) + _m4storage[12];
        double y_ = (_m4storage[1] * argStorage[0]) + (_m4storage[5] * argStorage[1]) + (_m4storage[9] * argStorage[2]) + _m4storage[13];
        double z_ = (_m4storage[2] * argStorage[0]) + (_m4storage[6] * argStorage[1]) + (_m4storage[10] * argStorage[2]) + _m4storage[14];
        argStorage[0] = x_;
        argStorage[1] = y_;
        argStorage[2] = z_;
        return arg;
    }

    /// <summary>
    /// Transform a copy of [arg] of type [Vector3] using the transformation
    /// defined by this. If a [out] parameter is supplied, the copy is stored in
    /// [out].
    /// </summary>
    public Vector3OfVector3 Transformed3(Vector3OfVector3 arg, Vector3OfVector3 @out = null)
    {
        if (@out is null)
        {
            @out = Vector3OfVector3.Copy(arg);
        }
        else
        {
            @out.SetFrom(arg);
        }
        return Transform3(@out);
    }

    /// <summary>
    /// Transform [arg] of type [Vector4] using the transformation defined by
    /// this.
    /// </summary>
    public Vector4OfVector4 Transform(Vector4OfVector4 arg)
    {
        double[] argStorage = arg._v4storage;
        double x_ = (_m4storage[0] * argStorage[0]) + (_m4storage[4] * argStorage[1]) + (_m4storage[8] * argStorage[2]) + (_m4storage[12] * argStorage[3]);
        double y_ = (_m4storage[1] * argStorage[0]) + (_m4storage[5] * argStorage[1]) + (_m4storage[9] * argStorage[2]) + (_m4storage[13] * argStorage[3]);
        double z_ = (_m4storage[2] * argStorage[0]) + (_m4storage[6] * argStorage[1]) + (_m4storage[10] * argStorage[2]) + (_m4storage[14] * argStorage[3]);
        double w_ = (_m4storage[3] * argStorage[0]) + (_m4storage[7] * argStorage[1]) + (_m4storage[11] * argStorage[2]) + (_m4storage[15] * argStorage[3]);
        argStorage[0] = x_;
        argStorage[1] = y_;
        argStorage[2] = z_;
        argStorage[3] = w_;
        return arg;
    }

    /// <summary>
    /// Transform [arg] of type [Vector3] using the perspective transformation
    /// defined by this.
    /// </summary>
    public Vector3OfVector3 PerspectiveTransform(Vector3OfVector3 arg)
    {
        double[] argStorage = arg._v3storage;
        double x_ = (_m4storage[0] * argStorage[0]) + (_m4storage[4] * argStorage[1]) + (_m4storage[8] * argStorage[2]) + _m4storage[12];
        double y_ = (_m4storage[1] * argStorage[0]) + (_m4storage[5] * argStorage[1]) + (_m4storage[9] * argStorage[2]) + _m4storage[13];
        double z_ = (_m4storage[2] * argStorage[0]) + (_m4storage[6] * argStorage[1]) + (_m4storage[10] * argStorage[2]) + _m4storage[14];
        double w_ = 1.0 / ((_m4storage[3] * argStorage[0]) + (_m4storage[7] * argStorage[1]) + (_m4storage[11] * argStorage[2]) + _m4storage[15]);
        argStorage[0] = x_ * w_;
        argStorage[1] = y_ * w_;
        argStorage[2] = z_ * w_;
        return arg;
    }

    /// <summary>
    /// Transform a copy of [arg] of type [Vector4] using the transformation
    /// defined by this. If a [out] parameter is supplied, the copy is stored in
    /// [out].
    /// </summary>
    public Vector4OfVector4 Transformed(Vector4OfVector4 arg, Vector4OfVector4 @out = null)
    {
        if (@out is null)
        {
            @out = Vector4OfVector4.Copy(arg);
        }
        else
        {
            @out.SetFrom(arg);
        }
        return Transform(@out);
    }

    /// <summary>Copies this into [array] starting at [offset].</summary>
    public void CopyIntoArray(DartList<double> array, long offset = 0)
    {
        long i = offset;
        array[i + 15] = _m4storage[15];
        array[i + 14] = _m4storage[14];
        array[i + 13] = _m4storage[13];
        array[i + 12] = _m4storage[12];
        array[i + 11] = _m4storage[11];
        array[i + 10] = _m4storage[10];
        array[i + 9] = _m4storage[9];
        array[i + 8] = _m4storage[8];
        array[i + 7] = _m4storage[7];
        array[i + 6] = _m4storage[6];
        array[i + 5] = _m4storage[5];
        array[i + 4] = _m4storage[4];
        array[i + 3] = _m4storage[3];
        array[i + 2] = _m4storage[2];
        array[i + 1] = _m4storage[1];
        array[i + 0] = _m4storage[0];
    }

    /// <summary>Copies elements from [array] into this starting at [offset].</summary>
    public void CopyFromArray(DartList<double> array, long offset = 0)
    {
        long i = offset;
        _m4storage[15] = array[i + 15];
        _m4storage[14] = array[i + 14];
        _m4storage[13] = array[i + 13];
        _m4storage[12] = array[i + 12];
        _m4storage[11] = array[i + 11];
        _m4storage[10] = array[i + 10];
        _m4storage[9] = array[i + 9];
        _m4storage[8] = array[i + 8];
        _m4storage[7] = array[i + 7];
        _m4storage[6] = array[i + 6];
        _m4storage[5] = array[i + 5];
        _m4storage[4] = array[i + 4];
        _m4storage[3] = array[i + 3];
        _m4storage[2] = array[i + 2];
        _m4storage[1] = array[i + 1];
        _m4storage[0] = array[i + 0];
    }

    /// <summary>Multiply this to each set of xyz values in [array] starting at [offset].</summary>
    public DartList<double> ApplyToVector3Array(DartList<double> array, long offset = 0)
    {
        for (long i = 0, j = offset; i < array.Length; i += 3L, j += 3L)
        {
            var v = Vector3OfVector3.Array(array, j);
            v.ApplyMatrix4(this);
            array[j] = v.Storage[0];
            array[j + 1] = v.Storage[1];
            array[j + 2] = v.Storage[2];
        }
        return array;
    }

    public Vector3OfVector3 Right
    {
        get
        {
            double x = _m4storage[0];
            double y = _m4storage[1];
            double z = _m4storage[2];
            return Vector3OfVector3.Create(x, y, z);
        }
    }

    public Vector3OfVector3 Up
    {
        get
        {
            double x = _m4storage[4];
            double y = _m4storage[5];
            double z = _m4storage[6];
            return Vector3OfVector3.Create(x, y, z);
        }
    }

    public Vector3OfVector3 Forward
    {
        get
        {
            double x = _m4storage[8];
            double y = _m4storage[9];
            double z = _m4storage[10];
            return Vector3OfVector3.Create(x, y, z);
        }
    }

    /// <summary>Is this the identity matrix?</summary>
    public bool IsIdentity()
    {
        return (_m4storage[0] == 1.0) && (_m4storage[1] == 0.0) && (_m4storage[2] == 0.0) && (_m4storage[3] == 0.0) && (_m4storage[4] == 0.0) && (_m4storage[5] == 1.0) && (_m4storage[6] == 0.0) && (_m4storage[7] == 0.0) && (_m4storage[8] == 0.0) && (_m4storage[9] == 0.0) && (_m4storage[10] == 1.0) && (_m4storage[11] == 0.0) && (_m4storage[12] == 0.0) && (_m4storage[13] == 0.0) && (_m4storage[14] == 0.0) && (_m4storage[15] == 1.0);
    }

    /// <summary>Is this the zero matrix?</summary>
    public bool IsZero()
    {
        return (_m4storage[0] == 0.0) && (_m4storage[1] == 0.0) && (_m4storage[2] == 0.0) && (_m4storage[3] == 0.0) && (_m4storage[4] == 0.0) && (_m4storage[5] == 0.0) && (_m4storage[6] == 0.0) && (_m4storage[7] == 0.0) && (_m4storage[8] == 0.0) && (_m4storage[9] == 0.0) && (_m4storage[10] == 0.0) && (_m4storage[11] == 0.0) && (_m4storage[12] == 0.0) && (_m4storage[13] == 0.0) && (_m4storage[14] == 0.0) && (_m4storage[15] == 0.0);
    }

    /// <summary>Access the element of the matrix at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return _m4storage[i];
        }
        set
        {
            _m4storage[i] = @value;
        }
    }

    public static bool operator ==(Matrix4OfMatrix4 a, Matrix4OfMatrix4 b) => D.Eq(a, b);
    public static bool operator !=(Matrix4OfMatrix4 a, Matrix4OfMatrix4 b) => !D.Eq(a, b);
}
