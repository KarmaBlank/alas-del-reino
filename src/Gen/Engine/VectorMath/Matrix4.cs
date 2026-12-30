// Traducido de src/vector_math/matrix4.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>
/// 4D Matrix.
/// Values are stored in column major order.
/// </summary>
public partial class Matrix4
{
    [System.ThreadStatic] public static Vector3 _decomposeV;
    [System.ThreadStatic] public static Matrix4 _decomposeM;
    [System.ThreadStatic] public static Matrix3 _decomposeR;
    public readonly float[] _m4storage;

    /// <summary>Zero matrix.</summary>
    public struct CtorZero { }
    public Matrix4(CtorZero _)
    {
        this._m4storage = new float[16L];
    }

    /// <summary>Constructs Matrix4 with given [Float32List] as [storage].</summary>
    public struct CtorFromFloat32List { }
    public Matrix4(CtorFromFloat32List _, float[] _m4storage)
    {
        this._m4storage = _m4storage;
    }

    /// <summary>
    /// Constructs Matrix4 with a [storage] that views given [buffer] starting at
    /// [offset]. [offset] has to be multiple of [Float32List.bytesPerElement].
    /// </summary>
    public struct CtorFromBuffer { }
    public Matrix4(CtorFromBuffer _, DartBuffer buffer, long offset)
    {
        this._m4storage = DartTyped.Float32ListView(buffer, offset, 16L);
    }

    /// <summary>Constructs a new mat4.</summary>
    public static Matrix4 Create(double arg0, double arg1, double arg2, double arg3, double arg4, double arg5, double arg6, double arg7, double arg8, double arg9, double arg10, double arg11, double arg12, double arg13, double arg14, double arg15)
    {
        var o1_ = new Matrix4(default(Matrix4.CtorZero));
        o1_.SetValues(arg0, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9, arg10, arg11, arg12, arg13, arg14, arg15);
        return o1_;
    }

    /// <summary>New matrix from [values].</summary>
    public static Matrix4 FromList(DartList<double> values)
    {
        var o2_ = new Matrix4(default(Matrix4.CtorZero));
        o2_.SetValues(values[0], values[1], values[2], values[3], values[4], values[5], values[6], values[7], values[8], values[9], values[10], values[11], values[12], values[13], values[14], values[15]);
        return o2_;
    }

    /// <summary>Identity matrix.</summary>
    public static Matrix4 Identity()
    {
        var o3_ = new Matrix4(default(Matrix4.CtorZero));
        o3_._m4storage[0] = (float)(1.0);
        o3_._m4storage[5] = (float)(1.0);
        o3_._m4storage[10] = (float)(1.0);
        o3_._m4storage[15] = (float)(1.0);
        return o3_;
    }

    /// <summary>Copies values from [other].</summary>
    public static Matrix4 Copy(Matrix4 other)
    {
        var o4_ = new Matrix4(default(Matrix4.CtorZero));
        o4_.SetFrom(other);
        return o4_;
    }

    /// <summary>Constructs a matrix that is the inverse of [other].</summary>
    public static Matrix4 Inverted(Matrix4 other)
    {
        var r = new Matrix4(default(Matrix4.CtorZero));
        double determinant = r.CopyInverse(other);
        if (determinant == 0.0)
        {
            throw DartArgumentError.Value(other, "other", "Matrix cannot be inverted");
        }
        return r;
    }

    /// <summary>Constructs a new mat4 from columns.</summary>
    public static Matrix4 Columns(Vector4 arg0, Vector4 arg1, Vector4 arg2, Vector4 arg3)
    {
        var o5_ = new Matrix4(default(Matrix4.CtorZero));
        o5_.SetColumns(arg0, arg1, arg2, arg3);
        return o5_;
    }

    /// <summary>Outer product of [u] and [v].</summary>
    public static Matrix4 Outer(Vector4 u, Vector4 v)
    {
        var o6_ = new Matrix4(default(Matrix4.CtorZero));
        o6_.SetOuter(u, v);
        return o6_;
    }

    /// <summary>Rotation of [radians] around X.</summary>
    public static Matrix4 RotationX(double radians)
    {
        var o7_ = new Matrix4(default(Matrix4.CtorZero));
        o7_._m4storage[15] = (float)(1.0);
        o7_.SetRotationX(radians);
        return o7_;
    }

    /// <summary>Rotation of [radians] around Y.</summary>
    public static Matrix4 RotationY(double radians)
    {
        var o8_ = new Matrix4(default(Matrix4.CtorZero));
        o8_._m4storage[15] = (float)(1.0);
        o8_.SetRotationY(radians);
        return o8_;
    }

    /// <summary>Rotation of [radians] around Z.</summary>
    public static Matrix4 RotationZ(double radians)
    {
        var o9_ = new Matrix4(default(Matrix4.CtorZero));
        o9_._m4storage[15] = (float)(1.0);
        o9_.SetRotationZ(radians);
        return o9_;
    }

    /// <summary>Translation matrix.</summary>
    public static Matrix4 Translation(Vector3 translation)
    {
        var o10_ = new Matrix4(default(Matrix4.CtorZero));
        o10_.SetIdentity();
        o10_.SetTranslation(translation);
        return o10_;
    }

    /// <summary>Translation matrix.</summary>
    public static Matrix4 TranslationValues(double x, double y, double z)
    {
        var o11_ = new Matrix4(default(Matrix4.CtorZero));
        o11_.SetIdentity();
        o11_.SetTranslationRaw(x, y, z);
        return o11_;
    }

    /// <summary>Scale matrix.</summary>
    public static Matrix4 Diagonal3(Vector3 scale)
    {
        var m = new Matrix4(default(Matrix4.CtorZero));
        float[] mStorage = m._m4storage;
        float[] scaleStorage = scale._v3storage;
        mStorage[15] = (float)(1.0);
        mStorage[10] = (float)((double)scaleStorage[2]);
        mStorage[5] = (float)((double)scaleStorage[1]);
        mStorage[0] = (float)((double)scaleStorage[0]);
        return m;
    }

    /// <summary>Scale matrix.</summary>
    public static Matrix4 Diagonal3Values(double x, double y, double z)
    {
        var o12_ = new Matrix4(default(Matrix4.CtorZero));
        o12_._m4storage[15] = (float)(1.0);
        o12_._m4storage[10] = (float)(z);
        o12_._m4storage[5] = (float)(y);
        o12_._m4storage[0] = (float)(x);
        return o12_;
    }

    /// <summary>Skew matrix around X axis</summary>
    public static Matrix4 SkewX(double alpha)
    {
        var m = Matrix4.Identity();
        m._m4storage[4] = (float)(System.Math.Tan(alpha));
        return m;
    }

    /// <summary>Skew matrix around Y axis.</summary>
    public static Matrix4 SkewY(double beta)
    {
        var m = Matrix4.Identity();
        m._m4storage[1] = (float)(System.Math.Tan(beta));
        return m;
    }

    /// <summary>Skew matrix around X axis (alpha) and Y axis (beta).</summary>
    public static Matrix4 Skew(double alpha, double beta)
    {
        var m = Matrix4.Identity();
        m._m4storage[1] = (float)(System.Math.Tan(beta));
        m._m4storage[4] = (float)(System.Math.Tan(alpha));
        return m;
    }

    /// <summary>Constructs Matrix4 from [translation], [rotation] and [scale].</summary>
    public static Matrix4 Compose(Vector3 translation, Quaternion rotation, Vector3 scale)
    {
        var o13_ = new Matrix4(default(Matrix4.CtorZero));
        o13_.SetFromTranslationRotationScale(translation, rotation, scale);
        return o13_;
    }

    /// <summary>The components of the matrix.</summary>
    public float[] Storage
    {
        get => _m4storage;
    }

    /// <summary>Solve [A] * [x] = [b].</summary>
    public static void Solve2(Matrix4 A, Vector2 x, Vector2 b)
    {
        double a11 = A.Entry(0L, 0L);
        double a12 = A.Entry(0L, 1L);
        double a21 = A.Entry(1L, 0L);
        double a22 = A.Entry(1L, 1L);
        double bx = b.X - (double)A._m4storage[8];
        double by = b.Y - (double)A._m4storage[9];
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
    public static void Solve3(Matrix4 A, Vector3 x, Vector3 b)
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
        double bx = b.X - (double)A._m4storage[12];
        double by = b.Y - (double)A._m4storage[13];
        double bz = b.Z - (double)A._m4storage[14];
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
    public static void Solve(Matrix4 A, Vector4 x, Vector4 b)
    {
        double a00 = (double)A._m4storage[0];
        double a01 = (double)A._m4storage[1];
        double a02 = (double)A._m4storage[2];
        double a03 = (double)A._m4storage[3];
        double a10 = (double)A._m4storage[4];
        double a11 = (double)A._m4storage[5];
        double a12 = (double)A._m4storage[6];
        double a13 = (double)A._m4storage[7];
        double a20 = (double)A._m4storage[8];
        double a21 = (double)A._m4storage[9];
        double a22 = (double)A._m4storage[10];
        double a23 = (double)A._m4storage[11];
        double a30 = (double)A._m4storage[12];
        double a31 = (double)A._m4storage[13];
        double a32 = (double)A._m4storage[14];
        double a33 = (double)A._m4storage[15];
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
        double bX = (double)b.Storage[0];
        double bY = (double)b.Storage[1];
        double bZ = (double)b.Storage[2];
        double bW = (double)b.Storage[3];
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
    public static Matrix4 TryInvert(Matrix4 other)
    {
        var r = new Matrix4(default(Matrix4.CtorZero));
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
        return (double)_m4storage[Index(row, col)];
    }

    /// <summary>Set value at [row], [col] to be [v].</summary>
    public void SetEntry(long row, long col, double v)
    {
        _m4storage[Index(row, col)] = (float)(v);
    }

    /// <summary>Sets the diagonal to [arg].</summary>
    public void SplatDiagonal(double arg)
    {
        _m4storage[0] = (float)(arg);
        _m4storage[5] = (float)(arg);
        _m4storage[10] = (float)(arg);
        _m4storage[15] = (float)(arg);
    }

    /// <summary>Sets the matrix with specified values.</summary>
    public void SetValues(double arg0, double arg1, double arg2, double arg3, double arg4, double arg5, double arg6, double arg7, double arg8, double arg9, double arg10, double arg11, double arg12, double arg13, double arg14, double arg15)
    {
        _m4storage[15] = (float)(arg15);
        _m4storage[14] = (float)(arg14);
        _m4storage[13] = (float)(arg13);
        _m4storage[12] = (float)(arg12);
        _m4storage[11] = (float)(arg11);
        _m4storage[10] = (float)(arg10);
        _m4storage[9] = (float)(arg9);
        _m4storage[8] = (float)(arg8);
        _m4storage[7] = (float)(arg7);
        _m4storage[6] = (float)(arg6);
        _m4storage[5] = (float)(arg5);
        _m4storage[4] = (float)(arg4);
        _m4storage[3] = (float)(arg3);
        _m4storage[2] = (float)(arg2);
        _m4storage[1] = (float)(arg1);
        _m4storage[0] = (float)(arg0);
    }

    /// <summary>Sets the entire matrix to the column values.</summary>
    public void SetColumns(Vector4 arg0, Vector4 arg1, Vector4 arg2, Vector4 arg3)
    {
        float[] arg0Storage = arg0._v4storage;
        float[] arg1Storage = arg1._v4storage;
        float[] arg2Storage = arg2._v4storage;
        float[] arg3Storage = arg3._v4storage;
        _m4storage[0] = (float)((double)arg0Storage[0]);
        _m4storage[1] = (float)((double)arg0Storage[1]);
        _m4storage[2] = (float)((double)arg0Storage[2]);
        _m4storage[3] = (float)((double)arg0Storage[3]);
        _m4storage[4] = (float)((double)arg1Storage[0]);
        _m4storage[5] = (float)((double)arg1Storage[1]);
        _m4storage[6] = (float)((double)arg1Storage[2]);
        _m4storage[7] = (float)((double)arg1Storage[3]);
        _m4storage[8] = (float)((double)arg2Storage[0]);
        _m4storage[9] = (float)((double)arg2Storage[1]);
        _m4storage[10] = (float)((double)arg2Storage[2]);
        _m4storage[11] = (float)((double)arg2Storage[3]);
        _m4storage[12] = (float)((double)arg3Storage[0]);
        _m4storage[13] = (float)((double)arg3Storage[1]);
        _m4storage[14] = (float)((double)arg3Storage[2]);
        _m4storage[15] = (float)((double)arg3Storage[3]);
    }

    /// <summary>Sets the entire matrix to the matrix in [arg].</summary>
    public void SetFrom(Matrix4 arg)
    {
        float[] argStorage = arg._m4storage;
        _m4storage[15] = (float)((double)argStorage[15]);
        _m4storage[14] = (float)((double)argStorage[14]);
        _m4storage[13] = (float)((double)argStorage[13]);
        _m4storage[12] = (float)((double)argStorage[12]);
        _m4storage[11] = (float)((double)argStorage[11]);
        _m4storage[10] = (float)((double)argStorage[10]);
        _m4storage[9] = (float)((double)argStorage[9]);
        _m4storage[8] = (float)((double)argStorage[8]);
        _m4storage[7] = (float)((double)argStorage[7]);
        _m4storage[6] = (float)((double)argStorage[6]);
        _m4storage[5] = (float)((double)argStorage[5]);
        _m4storage[4] = (float)((double)argStorage[4]);
        _m4storage[3] = (float)((double)argStorage[3]);
        _m4storage[2] = (float)((double)argStorage[2]);
        _m4storage[1] = (float)((double)argStorage[1]);
        _m4storage[0] = (float)((double)argStorage[0]);
    }

    /// <summary>Sets the matrix from translation [arg0] and rotation [arg1].</summary>
    public void SetFromTranslationRotation(Vector3 arg0, Quaternion arg1)
    {
        float[] arg1Storage = arg1._qStorage;
        double x = (double)arg1Storage[0];
        double y = (double)arg1Storage[1];
        double z = (double)arg1Storage[2];
        double w = (double)arg1Storage[3];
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
        float[] arg0Storage = arg0._v3storage;
        _m4storage[0] = (float)(1.0 - (yy + zz));
        _m4storage[1] = (float)(xy + wz);
        _m4storage[2] = (float)(xz - wy);
        _m4storage[3] = (float)(0.0);
        _m4storage[4] = (float)(xy - wz);
        _m4storage[5] = (float)(1.0 - (xx + zz));
        _m4storage[6] = (float)(yz + wx);
        _m4storage[7] = (float)(0.0);
        _m4storage[8] = (float)(xz + wy);
        _m4storage[9] = (float)(yz - wx);
        _m4storage[10] = (float)(1.0 - (xx + yy));
        _m4storage[11] = (float)(0.0);
        _m4storage[12] = (float)((double)arg0Storage[0]);
        _m4storage[13] = (float)((double)arg0Storage[1]);
        _m4storage[14] = (float)((double)arg0Storage[2]);
        _m4storage[15] = (float)(1.0);
    }

    /// <summary>Sets the matrix from [translation], [rotation] and [scale].</summary>
    public void SetFromTranslationRotationScale(Vector3 translation, Quaternion rotation, Vector3 scale)
    {
        SetFromTranslationRotation(translation, rotation);
        ScaleByVector3(scale);
    }

    /// <summary>Sets the upper 2x2 of the matrix to be [arg].</summary>
    public void SetUpper2x2(Matrix2 arg)
    {
        float[] argStorage = arg._m2storage;
        _m4storage[0] = (float)((double)argStorage[0]);
        _m4storage[1] = (float)((double)argStorage[1]);
        _m4storage[4] = (float)((double)argStorage[2]);
        _m4storage[5] = (float)((double)argStorage[3]);
    }

    /// <summary>Sets the diagonal of the matrix to be [arg].</summary>
    public void SetDiagonal(Vector4 arg)
    {
        float[] argStorage = arg._v4storage;
        _m4storage[0] = (float)((double)argStorage[0]);
        _m4storage[5] = (float)((double)argStorage[1]);
        _m4storage[10] = (float)((double)argStorage[2]);
        _m4storage[15] = (float)((double)argStorage[3]);
    }

    public void SetOuter(Vector4 u, Vector4 v)
    {
        float[] uStorage = u._v4storage;
        float[] vStorage = v._v4storage;
        _m4storage[0] = (float)((double)uStorage[0] * (double)vStorage[0]);
        _m4storage[1] = (float)((double)uStorage[0] * (double)vStorage[1]);
        _m4storage[2] = (float)((double)uStorage[0] * (double)vStorage[2]);
        _m4storage[3] = (float)((double)uStorage[0] * (double)vStorage[3]);
        _m4storage[4] = (float)((double)uStorage[1] * (double)vStorage[0]);
        _m4storage[5] = (float)((double)uStorage[1] * (double)vStorage[1]);
        _m4storage[6] = (float)((double)uStorage[1] * (double)vStorage[2]);
        _m4storage[7] = (float)((double)uStorage[1] * (double)vStorage[3]);
        _m4storage[8] = (float)((double)uStorage[2] * (double)vStorage[0]);
        _m4storage[9] = (float)((double)uStorage[2] * (double)vStorage[1]);
        _m4storage[10] = (float)((double)uStorage[2] * (double)vStorage[2]);
        _m4storage[11] = (float)((double)uStorage[2] * (double)vStorage[3]);
        _m4storage[12] = (float)((double)uStorage[3] * (double)vStorage[0]);
        _m4storage[13] = (float)((double)uStorage[3] * (double)vStorage[1]);
        _m4storage[14] = (float)((double)uStorage[3] * (double)vStorage[2]);
        _m4storage[15] = (float)((double)uStorage[3] * (double)vStorage[3]);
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
        return (other is Matrix4) && ((double)_m4storage[0] == (double)((Matrix4)other)._m4storage[0]) && ((double)_m4storage[1] == (double)((Matrix4)other)._m4storage[1]) && ((double)_m4storage[2] == (double)((Matrix4)other)._m4storage[2]) && ((double)_m4storage[3] == (double)((Matrix4)other)._m4storage[3]) && ((double)_m4storage[4] == (double)((Matrix4)other)._m4storage[4]) && ((double)_m4storage[5] == (double)((Matrix4)other)._m4storage[5]) && ((double)_m4storage[6] == (double)((Matrix4)other)._m4storage[6]) && ((double)_m4storage[7] == (double)((Matrix4)other)._m4storage[7]) && ((double)_m4storage[8] == (double)((Matrix4)other)._m4storage[8]) && ((double)_m4storage[9] == (double)((Matrix4)other)._m4storage[9]) && ((double)_m4storage[10] == (double)((Matrix4)other)._m4storage[10]) && ((double)_m4storage[11] == (double)((Matrix4)other)._m4storage[11]) && ((double)_m4storage[12] == (double)((Matrix4)other)._m4storage[12]) && ((double)_m4storage[13] == (double)((Matrix4)other)._m4storage[13]) && ((double)_m4storage[14] == (double)((Matrix4)other)._m4storage[14]) && ((double)_m4storage[15] == (double)((Matrix4)other)._m4storage[15]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_m4storage));
    }

    /// <summary>Returns row 0</summary>
    public Vector4 Row0
    {
        get => GetRow(0L);
        set
        {
            SetRow(0L, @value);
        }
    }

    /// <summary>Returns row 1</summary>
    public Vector4 Row1
    {
        get => GetRow(1L);
        set
        {
            SetRow(1L, @value);
        }
    }

    /// <summary>Returns row 2</summary>
    public Vector4 Row2
    {
        get => GetRow(2L);
        set
        {
            SetRow(2L, @value);
        }
    }

    /// <summary>Returns row 3</summary>
    public Vector4 Row3
    {
        get => GetRow(3L);
        set
        {
            SetRow(3L, @value);
        }
    }

    /// <summary>Assigns the [row] of the matrix [arg]</summary>
    public void SetRow(long row, Vector4 arg)
    {
        float[] argStorage = arg._v4storage;
        _m4storage[Index(row, 0L)] = (float)((double)argStorage[0]);
        _m4storage[Index(row, 1L)] = (float)((double)argStorage[1]);
        _m4storage[Index(row, 2L)] = (float)((double)argStorage[2]);
        _m4storage[Index(row, 3L)] = (float)((double)argStorage[3]);
    }

    /// <summary>Gets the [row] of the matrix</summary>
    public Vector4 GetRow(long row)
    {
        var r = new Vector4(default(Vector4.CtorZero));
        float[] rStorage = r._v4storage;
        rStorage[0] = (float)((double)_m4storage[Index(row, 0L)]);
        rStorage[1] = (float)((double)_m4storage[Index(row, 1L)]);
        rStorage[2] = (float)((double)_m4storage[Index(row, 2L)]);
        rStorage[3] = (float)((double)_m4storage[Index(row, 3L)]);
        return r;
    }

    /// <summary>Assigns the [column] of the matrix [arg]</summary>
    public void SetColumn(long column, Vector4 arg)
    {
        long entry = column * 4;
        float[] argStorage = arg._v4storage;
        _m4storage[entry + 3] = (float)((double)argStorage[3]);
        _m4storage[entry + 2] = (float)((double)argStorage[2]);
        _m4storage[entry + 1] = (float)((double)argStorage[1]);
        _m4storage[entry + 0] = (float)((double)argStorage[0]);
    }

    /// <summary>Gets the [column] of the matrix</summary>
    public Vector4 GetColumn(long column)
    {
        var r = new Vector4(default(Vector4.CtorZero));
        float[] rStorage = r._v4storage;
        long entry = column * 4;
        rStorage[3] = (float)((double)_m4storage[entry + 3]);
        rStorage[2] = (float)((double)_m4storage[entry + 2]);
        rStorage[1] = (float)((double)_m4storage[entry + 1]);
        rStorage[0] = (float)((double)_m4storage[entry + 0]);
        return r;
    }

    /// <summary>Clone matrix.</summary>
    public Matrix4 Clone()
    {
        return Matrix4.Copy(this);
    }

    /// <summary>Copy into [arg].</summary>
    public Matrix4 CopyInto(Matrix4 arg)
    {
        float[] argStorage = arg._m4storage;
        argStorage[0] = (float)((double)_m4storage[0]);
        argStorage[1] = (float)((double)_m4storage[1]);
        argStorage[2] = (float)((double)_m4storage[2]);
        argStorage[3] = (float)((double)_m4storage[3]);
        argStorage[4] = (float)((double)_m4storage[4]);
        argStorage[5] = (float)((double)_m4storage[5]);
        argStorage[6] = (float)((double)_m4storage[6]);
        argStorage[7] = (float)((double)_m4storage[7]);
        argStorage[8] = (float)((double)_m4storage[8]);
        argStorage[9] = (float)((double)_m4storage[9]);
        argStorage[10] = (float)((double)_m4storage[10]);
        argStorage[11] = (float)((double)_m4storage[11]);
        argStorage[12] = (float)((double)_m4storage[12]);
        argStorage[13] = (float)((double)_m4storage[13]);
        argStorage[14] = (float)((double)_m4storage[14]);
        argStorage[15] = (float)((double)_m4storage[15]);
        return arg;
    }

    /// <summary>Returns new matrix -this</summary>
    public static Matrix4 operator -(Matrix4 a) => a.OpNegate();
    public Matrix4 OpNegate()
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
    public static object operator *(Matrix4 a, object b) => a.OpMultiply(b);
    public object OpMultiply(object arg)
    {
        object result = default;
        if (arg is double)
        {
            result = ScaledByDouble(((double)arg), ((double)arg), ((double)arg), 1.0);
        }
        else if (arg is Vector4)
        {
            result = Transformed(((Vector4)arg));
        }
        else if (arg is Vector3)
        {
            result = Transformed3(((Vector3)arg));
        }
        else if (arg is Matrix4)
        {
            result = Multiplied(((Matrix4)arg));
        }
        else
        {
            throw new DartArgumentError(arg);
        }
        return result;
    }

    /// <summary>Returns new matrix after component wise this + [arg]</summary>
    public static Matrix4 operator +(Matrix4 a, Matrix4 b) => a.OpAdd(b);
    public Matrix4 OpAdd(Matrix4 arg)
    {
        var o18_ = Clone();
        o18_.Add(arg);
        return o18_;
    }

    /// <summary>Returns new matrix after component wise this - [arg]</summary>
    public static Matrix4 operator -(Matrix4 a, Matrix4 b) => a.OpSubtract(b);
    public Matrix4 OpSubtract(Matrix4 arg)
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
        if (x is Vector3)
        {
            TranslateByVector3(((Vector3)x));
        }
        else if (x is Vector4)
        {
            TranslateByVector4(((Vector4)x));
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
        double t1 = (double)_m4storage[0] * tx + (double)_m4storage[4] * ty + (double)_m4storage[8] * tz + (double)_m4storage[12] * tw;
        _m4storage[12] = (float)(t1);
        double t2 = (double)_m4storage[1] * tx + (double)_m4storage[5] * ty + (double)_m4storage[9] * tz + (double)_m4storage[13] * tw;
        _m4storage[13] = (float)(t2);
        double t3 = (double)_m4storage[2] * tx + (double)_m4storage[6] * ty + (double)_m4storage[10] * tz + (double)_m4storage[14] * tw;
        _m4storage[14] = (float)(t3);
        double t4 = (double)_m4storage[3] * tx + (double)_m4storage[7] * ty + (double)_m4storage[11] * tz + (double)_m4storage[15] * tw;
        _m4storage[15] = (float)(t4);
    }

    /// <summary>Translate this matrix by a [Vector2].</summary>
    public void TranslateByVector2(Vector2 v2)
    {
        TranslateByDouble(v2.X, v2.Y, 0.0, 1.0);
    }

    /// <summary>Translate this matrix by a [Vector3].</summary>
    public void TranslateByVector3(Vector3 v3)
    {
        TranslateByDouble(v3.X, v3.Y, v3.Z, 1.0);
    }

    /// <summary>Translate this matrix by a [Vector4].</summary>
    public void TranslateByVector4(Vector4 v4)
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
        if (x is Vector3)
        {
            LeftTranslateByVector3(((Vector3)x));
        }
        else if (x is Vector4)
        {
            LeftTranslateByVector4(((Vector4)x));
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
        double r1 = (double)_m4storage[3];
        _m4storage[0] = (float)((double)_m4storage[0] + (tx * r1));
        _m4storage[1] = (float)((double)_m4storage[1] + (ty * r1));
        _m4storage[2] = (float)((double)_m4storage[2] + (tz * r1));
        _m4storage[3] = (float)(tw * r1);
        // Column 2
        double r2 = (double)_m4storage[7];
        _m4storage[4] = (float)((double)_m4storage[4] + (tx * r2));
        _m4storage[5] = (float)((double)_m4storage[5] + (ty * r2));
        _m4storage[6] = (float)((double)_m4storage[6] + (tz * r2));
        _m4storage[7] = (float)(tw * r2);
        // Column 3
        double r3 = (double)_m4storage[11];
        _m4storage[8] = (float)((double)_m4storage[8] + (tx * r3));
        _m4storage[9] = (float)((double)_m4storage[9] + (ty * r3));
        _m4storage[10] = (float)((double)_m4storage[10] + (tz * r3));
        _m4storage[11] = (float)(tw * r3);
        // Column 4
        double r4 = (double)_m4storage[15];
        _m4storage[12] = (float)((double)_m4storage[12] + (tx * r4));
        _m4storage[13] = (float)((double)_m4storage[13] + (ty * r4));
        _m4storage[14] = (float)((double)_m4storage[14] + (tz * r4));
        _m4storage[15] = (float)(tw * r4);
    }

    /// <summary>Multiply this by a translation from the left.</summary>
    public void LeftTranslateByVector2(Vector2 v2)
    {
        LeftTranslateByDouble(v2.X, v2.Y, 0.0, 1.0);
    }

    /// <summary>Multiply this by a translation from the left.</summary>
    public void LeftTranslateByVector3(Vector3 v3)
    {
        LeftTranslateByDouble(v3.X, v3.Y, v3.Z, 1.0);
    }

    /// <summary>Multiply this by a translation from the left.</summary>
    public void LeftTranslateByVector4(Vector4 v4)
    {
        LeftTranslateByDouble(v4.X, v4.Y, v4.Z, v4.W);
    }

    /// <summary>Rotate this [angle] radians around [axis]</summary>
    public void Rotate(Vector3 axis, double angle)
    {
        double len = axis.Length;
        float[] axisStorage = axis._v3storage;
        double x = (double)axisStorage[0] / len;
        double y = (double)axisStorage[1] / len;
        double z = (double)axisStorage[2] / len;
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
        double t1 = (double)_m4storage[0] * m11 + (double)_m4storage[4] * m21 + (double)_m4storage[8] * m31;
        double t2 = (double)_m4storage[1] * m11 + (double)_m4storage[5] * m21 + (double)_m4storage[9] * m31;
        double t3 = (double)_m4storage[2] * m11 + (double)_m4storage[6] * m21 + (double)_m4storage[10] * m31;
        double t4 = (double)_m4storage[3] * m11 + (double)_m4storage[7] * m21 + (double)_m4storage[11] * m31;
        double t5 = (double)_m4storage[0] * m12 + (double)_m4storage[4] * m22 + (double)_m4storage[8] * m32;
        double t6 = (double)_m4storage[1] * m12 + (double)_m4storage[5] * m22 + (double)_m4storage[9] * m32;
        double t7 = (double)_m4storage[2] * m12 + (double)_m4storage[6] * m22 + (double)_m4storage[10] * m32;
        double t8 = (double)_m4storage[3] * m12 + (double)_m4storage[7] * m22 + (double)_m4storage[11] * m32;
        double t9 = (double)_m4storage[0] * m13 + (double)_m4storage[4] * m23 + (double)_m4storage[8] * m33;
        double t10 = (double)_m4storage[1] * m13 + (double)_m4storage[5] * m23 + (double)_m4storage[9] * m33;
        double t11 = (double)_m4storage[2] * m13 + (double)_m4storage[6] * m23 + (double)_m4storage[10] * m33;
        double t12 = (double)_m4storage[3] * m13 + (double)_m4storage[7] * m23 + (double)_m4storage[11] * m33;
        _m4storage[0] = (float)(t1);
        _m4storage[1] = (float)(t2);
        _m4storage[2] = (float)(t3);
        _m4storage[3] = (float)(t4);
        _m4storage[4] = (float)(t5);
        _m4storage[5] = (float)(t6);
        _m4storage[6] = (float)(t7);
        _m4storage[7] = (float)(t8);
        _m4storage[8] = (float)(t9);
        _m4storage[9] = (float)(t10);
        _m4storage[10] = (float)(t11);
        _m4storage[11] = (float)(t12);
    }

    /// <summary>Rotate this [angle] radians around X</summary>
    public void RotateX(double angle)
    {
        double cosAngle = System.Math.Cos(angle);
        double sinAngle = System.Math.Sin(angle);
        double t1 = (double)_m4storage[4] * cosAngle + (double)_m4storage[8] * sinAngle;
        double t2 = (double)_m4storage[5] * cosAngle + (double)_m4storage[9] * sinAngle;
        double t3 = (double)_m4storage[6] * cosAngle + (double)_m4storage[10] * sinAngle;
        double t4 = (double)_m4storage[7] * cosAngle + (double)_m4storage[11] * sinAngle;
        double t5 = (double)_m4storage[4] * (-sinAngle) + (double)_m4storage[8] * cosAngle;
        double t6 = (double)_m4storage[5] * (-sinAngle) + (double)_m4storage[9] * cosAngle;
        double t7 = (double)_m4storage[6] * (-sinAngle) + (double)_m4storage[10] * cosAngle;
        double t8 = (double)_m4storage[7] * (-sinAngle) + (double)_m4storage[11] * cosAngle;
        _m4storage[4] = (float)(t1);
        _m4storage[5] = (float)(t2);
        _m4storage[6] = (float)(t3);
        _m4storage[7] = (float)(t4);
        _m4storage[8] = (float)(t5);
        _m4storage[9] = (float)(t6);
        _m4storage[10] = (float)(t7);
        _m4storage[11] = (float)(t8);
    }

    /// <summary>Rotate this matrix [angle] radians around Y</summary>
    public void RotateY(double angle)
    {
        double cosAngle = System.Math.Cos(angle);
        double sinAngle = System.Math.Sin(angle);
        double t1 = (double)_m4storage[0] * cosAngle + (double)_m4storage[8] * (-sinAngle);
        double t2 = (double)_m4storage[1] * cosAngle + (double)_m4storage[9] * (-sinAngle);
        double t3 = (double)_m4storage[2] * cosAngle + (double)_m4storage[10] * (-sinAngle);
        double t4 = (double)_m4storage[3] * cosAngle + (double)_m4storage[11] * (-sinAngle);
        double t5 = (double)_m4storage[0] * sinAngle + (double)_m4storage[8] * cosAngle;
        double t6 = (double)_m4storage[1] * sinAngle + (double)_m4storage[9] * cosAngle;
        double t7 = (double)_m4storage[2] * sinAngle + (double)_m4storage[10] * cosAngle;
        double t8 = (double)_m4storage[3] * sinAngle + (double)_m4storage[11] * cosAngle;
        _m4storage[0] = (float)(t1);
        _m4storage[1] = (float)(t2);
        _m4storage[2] = (float)(t3);
        _m4storage[3] = (float)(t4);
        _m4storage[8] = (float)(t5);
        _m4storage[9] = (float)(t6);
        _m4storage[10] = (float)(t7);
        _m4storage[11] = (float)(t8);
    }

    /// <summary>Rotate this matrix [angle] radians around Z</summary>
    public void RotateZ(double angle)
    {
        double cosAngle = System.Math.Cos(angle);
        double sinAngle = System.Math.Sin(angle);
        double t1 = (double)_m4storage[0] * cosAngle + (double)_m4storage[4] * sinAngle;
        double t2 = (double)_m4storage[1] * cosAngle + (double)_m4storage[5] * sinAngle;
        double t3 = (double)_m4storage[2] * cosAngle + (double)_m4storage[6] * sinAngle;
        double t4 = (double)_m4storage[3] * cosAngle + (double)_m4storage[7] * sinAngle;
        double t5 = (double)_m4storage[0] * (-sinAngle) + (double)_m4storage[4] * cosAngle;
        double t6 = (double)_m4storage[1] * (-sinAngle) + (double)_m4storage[5] * cosAngle;
        double t7 = (double)_m4storage[2] * (-sinAngle) + (double)_m4storage[6] * cosAngle;
        double t8 = (double)_m4storage[3] * (-sinAngle) + (double)_m4storage[7] * cosAngle;
        _m4storage[0] = (float)(t1);
        _m4storage[1] = (float)(t2);
        _m4storage[2] = (float)(t3);
        _m4storage[3] = (float)(t4);
        _m4storage[4] = (float)(t5);
        _m4storage[5] = (float)(t6);
        _m4storage[6] = (float)(t7);
        _m4storage[7] = (float)(t8);
    }

    /// <summary>
    /// Scale this matrix by a [Vector3], [Vector4], or x,y,z as [double]s.
    ///
    /// If you know the argument types in a call site, prefer [scaleByDouble],
    /// [scaleByVector3], or [scaleByVector4] for performance.
    /// </summary>
    public void Scale(object x, double? y = default, double? z = default)
    {
        if (x is Vector3)
        {
            ScaleByVector3(((Vector3)x));
        }
        else if (x is Vector4)
        {
            ScaleByVector4(((Vector4)x));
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
        _m4storage[0] = (float)((double)_m4storage[0] * sx);
        _m4storage[1] = (float)((double)_m4storage[1] * sx);
        _m4storage[2] = (float)((double)_m4storage[2] * sx);
        _m4storage[3] = (float)((double)_m4storage[3] * sx);
        _m4storage[4] = (float)((double)_m4storage[4] * sy);
        _m4storage[5] = (float)((double)_m4storage[5] * sy);
        _m4storage[6] = (float)((double)_m4storage[6] * sy);
        _m4storage[7] = (float)((double)_m4storage[7] * sy);
        _m4storage[8] = (float)((double)_m4storage[8] * sz);
        _m4storage[9] = (float)((double)_m4storage[9] * sz);
        _m4storage[10] = (float)((double)_m4storage[10] * sz);
        _m4storage[11] = (float)((double)_m4storage[11] * sz);
        _m4storage[12] = (float)((double)_m4storage[12] * sw);
        _m4storage[13] = (float)((double)_m4storage[13] * sw);
        _m4storage[14] = (float)((double)_m4storage[14] * sw);
        _m4storage[15] = (float)((double)_m4storage[15] * sw);
    }

    /// <summary>Scale this matrix.</summary>
    public void ScaleByVector3(Vector3 v3)
    {
        ScaleByDouble(v3.X, v3.Y, v3.Z, 1.0);
    }

    /// <summary>Scale this matrix.</summary>
    public void ScaleByVector4(Vector4 v4)
    {
        ScaleByDouble(v4.X, v4.Y, v4.Z, v4.W);
    }

    /// <summary>
    /// Create a copy of this scaled by a [Vector3], [Vector4] or [x],[y], and
    /// [z].
    /// </summary>
    public Matrix4 Scaled(object x, double? y = default, double? z = default)
    {
        var o20_ = Clone();
        o20_.Scale(x, y, z);
        return o20_;
    }

    /// <summary>Create a copy of this scaled by [x], [y], [z], and [t].</summary>
    public Matrix4 ScaledByDouble(double x, double y, double z, double t)
    {
        var o21_ = Clone();
        o21_.ScaleByDouble(x, y, z, t);
        return o21_;
    }

    /// <summary>Create a copy of this scaled by a [Vector3].</summary>
    public Matrix4 ScaledByVector3(Vector3 v3)
    {
        var o22_ = Clone();
        o22_.ScaleByVector3(v3);
        return o22_;
    }

    /// <summary>Create a copy of this scaled by a [Vector4].</summary>
    public Matrix4 ScaledByVector4(Vector4 v4)
    {
        var o23_ = Clone();
        o23_.ScaleByVector4(v4);
        return o23_;
    }

    /// <summary>Zeros this.</summary>
    public void SetZero()
    {
        _m4storage[0] = (float)(0.0);
        _m4storage[1] = (float)(0.0);
        _m4storage[2] = (float)(0.0);
        _m4storage[3] = (float)(0.0);
        _m4storage[4] = (float)(0.0);
        _m4storage[5] = (float)(0.0);
        _m4storage[6] = (float)(0.0);
        _m4storage[7] = (float)(0.0);
        _m4storage[8] = (float)(0.0);
        _m4storage[9] = (float)(0.0);
        _m4storage[10] = (float)(0.0);
        _m4storage[11] = (float)(0.0);
        _m4storage[12] = (float)(0.0);
        _m4storage[13] = (float)(0.0);
        _m4storage[14] = (float)(0.0);
        _m4storage[15] = (float)(0.0);
    }

    /// <summary>Makes this into the identity matrix.</summary>
    public void SetIdentity()
    {
        _m4storage[0] = (float)(1.0);
        _m4storage[1] = (float)(0.0);
        _m4storage[2] = (float)(0.0);
        _m4storage[3] = (float)(0.0);
        _m4storage[4] = (float)(0.0);
        _m4storage[5] = (float)(1.0);
        _m4storage[6] = (float)(0.0);
        _m4storage[7] = (float)(0.0);
        _m4storage[8] = (float)(0.0);
        _m4storage[9] = (float)(0.0);
        _m4storage[10] = (float)(1.0);
        _m4storage[11] = (float)(0.0);
        _m4storage[12] = (float)(0.0);
        _m4storage[13] = (float)(0.0);
        _m4storage[14] = (float)(0.0);
        _m4storage[15] = (float)(1.0);
    }

    /// <summary>Returns the tranpose of this.</summary>
    public Matrix4 Transposed()
    {
        var o24_ = Clone();
        o24_.Transpose();
        return o24_;
    }

    public void Transpose()
    {
        double temp = default;
        temp = (double)_m4storage[4];
        _m4storage[4] = (float)((double)_m4storage[1]);
        _m4storage[1] = (float)(temp);
        temp = (double)_m4storage[8];
        _m4storage[8] = (float)((double)_m4storage[2]);
        _m4storage[2] = (float)(temp);
        temp = (double)_m4storage[12];
        _m4storage[12] = (float)((double)_m4storage[3]);
        _m4storage[3] = (float)(temp);
        temp = (double)_m4storage[9];
        _m4storage[9] = (float)((double)_m4storage[6]);
        _m4storage[6] = (float)(temp);
        temp = (double)_m4storage[13];
        _m4storage[13] = (float)((double)_m4storage[7]);
        _m4storage[7] = (float)(temp);
        temp = (double)_m4storage[14];
        _m4storage[14] = (float)((double)_m4storage[11]);
        _m4storage[11] = (float)(temp);
    }

    /// <summary>Returns the component wise absolute value of this.</summary>
    public Matrix4 Absolute()
    {
        var r = new Matrix4(default(Matrix4.CtorZero));
        float[] rStorage = r._m4storage;
        rStorage[0] = (float)(System.Math.Abs((double)_m4storage[0]));
        rStorage[1] = (float)(System.Math.Abs((double)_m4storage[1]));
        rStorage[2] = (float)(System.Math.Abs((double)_m4storage[2]));
        rStorage[3] = (float)(System.Math.Abs((double)_m4storage[3]));
        rStorage[4] = (float)(System.Math.Abs((double)_m4storage[4]));
        rStorage[5] = (float)(System.Math.Abs((double)_m4storage[5]));
        rStorage[6] = (float)(System.Math.Abs((double)_m4storage[6]));
        rStorage[7] = (float)(System.Math.Abs((double)_m4storage[7]));
        rStorage[8] = (float)(System.Math.Abs((double)_m4storage[8]));
        rStorage[9] = (float)(System.Math.Abs((double)_m4storage[9]));
        rStorage[10] = (float)(System.Math.Abs((double)_m4storage[10]));
        rStorage[11] = (float)(System.Math.Abs((double)_m4storage[11]));
        rStorage[12] = (float)(System.Math.Abs((double)_m4storage[12]));
        rStorage[13] = (float)(System.Math.Abs((double)_m4storage[13]));
        rStorage[14] = (float)(System.Math.Abs((double)_m4storage[14]));
        rStorage[15] = (float)(System.Math.Abs((double)_m4storage[15]));
        return r;
    }

    /// <summary>Returns the determinant of this matrix.</summary>
    public double Determinant()
    {
        double det2_01_01 = (double)_m4storage[0] * (double)_m4storage[5] - (double)_m4storage[1] * (double)_m4storage[4];
        double det2_01_02 = (double)_m4storage[0] * (double)_m4storage[6] - (double)_m4storage[2] * (double)_m4storage[4];
        double det2_01_03 = (double)_m4storage[0] * (double)_m4storage[7] - (double)_m4storage[3] * (double)_m4storage[4];
        double det2_01_12 = (double)_m4storage[1] * (double)_m4storage[6] - (double)_m4storage[2] * (double)_m4storage[5];
        double det2_01_13 = (double)_m4storage[1] * (double)_m4storage[7] - (double)_m4storage[3] * (double)_m4storage[5];
        double det2_01_23 = (double)_m4storage[2] * (double)_m4storage[7] - (double)_m4storage[3] * (double)_m4storage[6];
        double det3_201_012 = (double)_m4storage[8] * det2_01_12 - (double)_m4storage[9] * det2_01_02 + (double)_m4storage[10] * det2_01_01;
        double det3_201_013 = (double)_m4storage[8] * det2_01_13 - (double)_m4storage[9] * det2_01_03 + (double)_m4storage[11] * det2_01_01;
        double det3_201_023 = (double)_m4storage[8] * det2_01_23 - (double)_m4storage[10] * det2_01_03 + (double)_m4storage[11] * det2_01_02;
        double det3_201_123 = (double)_m4storage[9] * det2_01_23 - (double)_m4storage[10] * det2_01_13 + (double)_m4storage[11] * det2_01_12;
        return (-det3_201_123) * (double)_m4storage[12] + det3_201_023 * (double)_m4storage[13] - det3_201_013 * (double)_m4storage[14] + det3_201_012 * (double)_m4storage[15];
    }

    /// <summary>Returns the dot product of row [i] and [v].</summary>
    public double DotRow(long i, Vector4 v)
    {
        float[] vStorage = v._v4storage;
        return (double)_m4storage[i] * (double)vStorage[0] + (double)_m4storage[4 + i] * (double)vStorage[1] + (double)_m4storage[8 + i] * (double)vStorage[2] + (double)_m4storage[12 + i] * (double)vStorage[3];
    }

    /// <summary>Returns the dot product of column [j] and [v].</summary>
    public double DotColumn(long j, Vector4 v)
    {
        float[] vStorage = v._v4storage;
        return (double)_m4storage[j * 4] * (double)vStorage[0] + (double)_m4storage[j * 4 + 1] * (double)vStorage[1] + (double)_m4storage[j * 4 + 2] * (double)vStorage[2] + (double)_m4storage[j * 4 + 3] * (double)vStorage[3];
    }

    /// <summary>
    /// Returns the trace of the matrix. The trace of a matrix is the sum of the
    /// diagonal entries.
    /// </summary>
    public double Trace()
    {
        double t = 0.0;
        t += (double)_m4storage[0];
        t += (double)_m4storage[5];
        t += (double)_m4storage[10];
        t += (double)_m4storage[15];
        return t;
    }

    /// <summary>Returns infinity norm of the matrix. Used for numerical analysis.</summary>
    public double InfinityNorm()
    {
        double norm = 0.0;
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs((double)_m4storage[0]);
            rowNorm += System.Math.Abs((double)_m4storage[1]);
            rowNorm += System.Math.Abs((double)_m4storage[2]);
            rowNorm += System.Math.Abs((double)_m4storage[3]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs((double)_m4storage[4]);
            rowNorm += System.Math.Abs((double)_m4storage[5]);
            rowNorm += System.Math.Abs((double)_m4storage[6]);
            rowNorm += System.Math.Abs((double)_m4storage[7]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs((double)_m4storage[8]);
            rowNorm += System.Math.Abs((double)_m4storage[9]);
            rowNorm += System.Math.Abs((double)_m4storage[10]);
            rowNorm += System.Math.Abs((double)_m4storage[11]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs((double)_m4storage[12]);
            rowNorm += System.Math.Abs((double)_m4storage[13]);
            rowNorm += System.Math.Abs((double)_m4storage[14]);
            rowNorm += System.Math.Abs((double)_m4storage[15]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        return norm;
    }

    /// <summary>Returns relative error between this and [correct]</summary>
    public double RelativeError(Matrix4 correct)
    {
        var diff = correct - this;
        double correctNorm = correct.InfinityNorm();
        double diffNorm = diff.InfinityNorm();
        return diffNorm / correctNorm;
    }

    /// <summary>Returns absolute error between this and [correct]</summary>
    public double AbsoluteError(Matrix4 correct)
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
    public Vector3 GetTranslation()
    {
        double z = (double)_m4storage[14];
        double y = (double)_m4storage[13];
        double x = (double)_m4storage[12];
        return Vector3.Create(x, y, z);
    }

    /// <summary>Sets the translation vector in this homogeneous transformation matrix.</summary>
    public void SetTranslation(Vector3 t)
    {
        float[] tStorage = t._v3storage;
        double z = (double)tStorage[2];
        double y = (double)tStorage[1];
        double x = (double)tStorage[0];
        _m4storage[14] = (float)(z);
        _m4storage[13] = (float)(y);
        _m4storage[12] = (float)(x);
    }

    /// <summary>Sets the translation vector in this homogeneous transformation matrix.</summary>
    public void SetTranslationRaw(double x, double y, double z)
    {
        _m4storage[14] = (float)(z);
        _m4storage[13] = (float)(y);
        _m4storage[12] = (float)(x);
    }

    /// <summary>Returns the rotation matrix from this homogeneous transformation matrix.</summary>
    public Matrix3 GetRotation()
    {
        var r = new Matrix3(default(Matrix3.CtorZero));
        CopyRotation(r);
        return r;
    }

    /// <summary>
    /// Copies the rotation matrix from this homogeneous transformation matrix
    /// into [rotation].
    /// </summary>
    public void CopyRotation(Matrix3 rotation)
    {
        float[] rStorage = rotation._m3storage;
        rStorage[0] = (float)((double)_m4storage[0]);
        rStorage[1] = (float)((double)_m4storage[1]);
        rStorage[2] = (float)((double)_m4storage[2]);
        rStorage[3] = (float)((double)_m4storage[4]);
        rStorage[4] = (float)((double)_m4storage[5]);
        rStorage[5] = (float)((double)_m4storage[6]);
        rStorage[6] = (float)((double)_m4storage[8]);
        rStorage[7] = (float)((double)_m4storage[9]);
        rStorage[8] = (float)((double)_m4storage[10]);
    }

    /// <summary>Sets the rotation matrix in this homogeneous transformation matrix.</summary>
    public void SetRotation(Matrix3 r)
    {
        float[] rStorage = r._m3storage;
        _m4storage[0] = (float)((double)rStorage[0]);
        _m4storage[1] = (float)((double)rStorage[1]);
        _m4storage[2] = (float)((double)rStorage[2]);
        _m4storage[4] = (float)((double)rStorage[3]);
        _m4storage[5] = (float)((double)rStorage[4]);
        _m4storage[6] = (float)((double)rStorage[5]);
        _m4storage[8] = (float)((double)rStorage[6]);
        _m4storage[9] = (float)((double)rStorage[7]);
        _m4storage[10] = (float)((double)rStorage[8]);
    }

    /// <summary>
    /// Returns the normal matrix from this homogeneous transformation matrix.
    ///
    /// The normal matrix is the transpose of the inverse of the top-left 3x3 part
    /// of this 4x4 matrix.
    /// </summary>
    public Matrix3 GetNormalMatrix()
    {
        var o25_ = Matrix3.Identity();
        o25_.CopyNormalMatrix(this);
        return o25_;
    }

    /// <summary>Returns the max scale value of the 3 axes.</summary>
    public double GetMaxScaleOnAxis()
    {
        double scaleXSq = (double)_m4storage[0] * (double)_m4storage[0] + (double)_m4storage[1] * (double)_m4storage[1] + (double)_m4storage[2] * (double)_m4storage[2];
        double scaleYSq = (double)_m4storage[4] * (double)_m4storage[4] + (double)_m4storage[5] * (double)_m4storage[5] + (double)_m4storage[6] * (double)_m4storage[6];
        double scaleZSq = (double)_m4storage[8] * (double)_m4storage[8] + (double)_m4storage[9] * (double)_m4storage[9] + (double)_m4storage[10] * (double)_m4storage[10];
        return System.Math.Sqrt(System.Math.Max(scaleXSq, System.Math.Max(scaleYSq, scaleZSq)));
    }

    /// <summary>Transposes just the upper 3x3 rotation matrix.</summary>
    public void TransposeRotation()
    {
        double temp = default;
        temp = (double)_m4storage[1];
        _m4storage[1] = (float)((double)_m4storage[4]);
        _m4storage[4] = (float)(temp);
        temp = (double)_m4storage[2];
        _m4storage[2] = (float)((double)_m4storage[8]);
        _m4storage[8] = (float)(temp);
        temp = (double)_m4storage[4];
        _m4storage[4] = (float)((double)_m4storage[1]);
        _m4storage[1] = (float)(temp);
        temp = (double)_m4storage[6];
        _m4storage[6] = (float)((double)_m4storage[9]);
        _m4storage[9] = (float)(temp);
        temp = (double)_m4storage[8];
        _m4storage[8] = (float)((double)_m4storage[2]);
        _m4storage[2] = (float)(temp);
        temp = (double)_m4storage[9];
        _m4storage[9] = (float)((double)_m4storage[6]);
        _m4storage[6] = (float)(temp);
    }

    /// <summary>Invert this.</summary>
    public double Invert()
    {
        return CopyInverse(this);
    }

    /// <summary>Set this matrix to be the inverse of [arg]</summary>
    public double CopyInverse(Matrix4 arg)
    {
        float[] argStorage = arg._m4storage;
        double a00 = (double)argStorage[0];
        double a01 = (double)argStorage[1];
        double a02 = (double)argStorage[2];
        double a03 = (double)argStorage[3];
        double a10 = (double)argStorage[4];
        double a11 = (double)argStorage[5];
        double a12 = (double)argStorage[6];
        double a13 = (double)argStorage[7];
        double a20 = (double)argStorage[8];
        double a21 = (double)argStorage[9];
        double a22 = (double)argStorage[10];
        double a23 = (double)argStorage[11];
        double a30 = (double)argStorage[12];
        double a31 = (double)argStorage[13];
        double a32 = (double)argStorage[14];
        double a33 = (double)argStorage[15];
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
        _m4storage[0] = (float)((a11 * b11 - a12 * b10 + a13 * b09) * invDet);
        _m4storage[1] = (float)(((-a01) * b11 + a02 * b10 - a03 * b09) * invDet);
        _m4storage[2] = (float)((a31 * b05 - a32 * b04 + a33 * b03) * invDet);
        _m4storage[3] = (float)(((-a21) * b05 + a22 * b04 - a23 * b03) * invDet);
        _m4storage[4] = (float)(((-a10) * b11 + a12 * b08 - a13 * b07) * invDet);
        _m4storage[5] = (float)((a00 * b11 - a02 * b08 + a03 * b07) * invDet);
        _m4storage[6] = (float)(((-a30) * b05 + a32 * b02 - a33 * b01) * invDet);
        _m4storage[7] = (float)((a20 * b05 - a22 * b02 + a23 * b01) * invDet);
        _m4storage[8] = (float)((a10 * b10 - a11 * b08 + a13 * b06) * invDet);
        _m4storage[9] = (float)(((-a00) * b10 + a01 * b08 - a03 * b06) * invDet);
        _m4storage[10] = (float)((a30 * b04 - a31 * b02 + a33 * b00) * invDet);
        _m4storage[11] = (float)(((-a20) * b04 + a21 * b02 - a23 * b00) * invDet);
        _m4storage[12] = (float)(((-a10) * b09 + a11 * b07 - a12 * b06) * invDet);
        _m4storage[13] = (float)((a00 * b09 - a01 * b07 + a02 * b06) * invDet);
        _m4storage[14] = (float)(((-a30) * b03 + a31 * b01 - a32 * b00) * invDet);
        _m4storage[15] = (float)((a20 * b03 - a21 * b01 + a22 * b00) * invDet);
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
        ix = invDet * ((double)_m4storage[5] * (double)_m4storage[10] - (double)_m4storage[6] * (double)_m4storage[9]);
        iy = invDet * ((double)_m4storage[2] * (double)_m4storage[9] - (double)_m4storage[1] * (double)_m4storage[10]);
        iz = invDet * ((double)_m4storage[1] * (double)_m4storage[6] - (double)_m4storage[2] * (double)_m4storage[5]);
        jx = invDet * ((double)_m4storage[6] * (double)_m4storage[8] - (double)_m4storage[4] * (double)_m4storage[10]);
        jy = invDet * ((double)_m4storage[0] * (double)_m4storage[10] - (double)_m4storage[2] * (double)_m4storage[8]);
        jz = invDet * ((double)_m4storage[2] * (double)_m4storage[4] - (double)_m4storage[0] * (double)_m4storage[6]);
        kx = invDet * ((double)_m4storage[4] * (double)_m4storage[9] - (double)_m4storage[5] * (double)_m4storage[8]);
        ky = invDet * ((double)_m4storage[1] * (double)_m4storage[8] - (double)_m4storage[0] * (double)_m4storage[9]);
        kz = invDet * ((double)_m4storage[0] * (double)_m4storage[5] - (double)_m4storage[1] * (double)_m4storage[4]);
        _m4storage[0] = (float)(ix);
        _m4storage[1] = (float)(iy);
        _m4storage[2] = (float)(iz);
        _m4storage[4] = (float)(jx);
        _m4storage[5] = (float)(jy);
        _m4storage[6] = (float)(jz);
        _m4storage[8] = (float)(kx);
        _m4storage[9] = (float)(ky);
        _m4storage[10] = (float)(kz);
        return det;
    }

    /// <summary>Sets the upper 3x3 to a rotation of [radians] around X</summary>
    public void SetRotationX(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        _m4storage[0] = (float)(1.0);
        _m4storage[1] = (float)(0.0);
        _m4storage[2] = (float)(0.0);
        _m4storage[4] = (float)(0.0);
        _m4storage[5] = (float)(c);
        _m4storage[6] = (float)(s);
        _m4storage[8] = (float)(0.0);
        _m4storage[9] = (float)(-s);
        _m4storage[10] = (float)(c);
        _m4storage[3] = (float)(0.0);
        _m4storage[7] = (float)(0.0);
        _m4storage[11] = (float)(0.0);
    }

    /// <summary>Sets the upper 3x3 to a rotation of [radians] around Y</summary>
    public void SetRotationY(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        _m4storage[0] = (float)(c);
        _m4storage[1] = (float)(0.0);
        _m4storage[2] = (float)(-s);
        _m4storage[4] = (float)(0.0);
        _m4storage[5] = (float)(1.0);
        _m4storage[6] = (float)(0.0);
        _m4storage[8] = (float)(s);
        _m4storage[9] = (float)(0.0);
        _m4storage[10] = (float)(c);
        _m4storage[3] = (float)(0.0);
        _m4storage[7] = (float)(0.0);
        _m4storage[11] = (float)(0.0);
    }

    /// <summary>Sets the upper 3x3 to a rotation of [radians] around Z</summary>
    public void SetRotationZ(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        _m4storage[0] = (float)(c);
        _m4storage[1] = (float)(s);
        _m4storage[2] = (float)(0.0);
        _m4storage[4] = (float)(-s);
        _m4storage[5] = (float)(c);
        _m4storage[6] = (float)(0.0);
        _m4storage[8] = (float)(0.0);
        _m4storage[9] = (float)(0.0);
        _m4storage[10] = (float)(1.0);
        _m4storage[3] = (float)(0.0);
        _m4storage[7] = (float)(0.0);
        _m4storage[11] = (float)(0.0);
    }

    /// <summary>Converts into Adjugate matrix and scales by [scale]</summary>
    public void ScaleAdjoint(double scale)
    {
        // Adapted from code by Richard Carling.
        double a1 = (double)_m4storage[0];
        double b1 = (double)_m4storage[4];
        double c1 = (double)_m4storage[8];
        double d1 = (double)_m4storage[12];
        double a2 = (double)_m4storage[1];
        double b2 = (double)_m4storage[5];
        double c2 = (double)_m4storage[9];
        double d2 = (double)_m4storage[13];
        double a3 = (double)_m4storage[2];
        double b3 = (double)_m4storage[6];
        double c3 = (double)_m4storage[10];
        double d3 = (double)_m4storage[14];
        double a4 = (double)_m4storage[3];
        double b4 = (double)_m4storage[7];
        double c4 = (double)_m4storage[11];
        double d4 = (double)_m4storage[15];
        _m4storage[0] = (float)((b2 * (c3 * d4 - c4 * d3) - c2 * (b3 * d4 - b4 * d3) + d2 * (b3 * c4 - b4 * c3)) * scale);
        _m4storage[1] = (float)((-(a2 * (c3 * d4 - c4 * d3) - c2 * (a3 * d4 - a4 * d3) + d2 * (a3 * c4 - a4 * c3))) * scale);
        _m4storage[2] = (float)((a2 * (b3 * d4 - b4 * d3) - b2 * (a3 * d4 - a4 * d3) + d2 * (a3 * b4 - a4 * b3)) * scale);
        _m4storage[3] = (float)((-(a2 * (b3 * c4 - b4 * c3) - b2 * (a3 * c4 - a4 * c3) + c2 * (a3 * b4 - a4 * b3))) * scale);
        _m4storage[4] = (float)((-(b1 * (c3 * d4 - c4 * d3) - c1 * (b3 * d4 - b4 * d3) + d1 * (b3 * c4 - b4 * c3))) * scale);
        _m4storage[5] = (float)((a1 * (c3 * d4 - c4 * d3) - c1 * (a3 * d4 - a4 * d3) + d1 * (a3 * c4 - a4 * c3)) * scale);
        _m4storage[6] = (float)((-(a1 * (b3 * d4 - b4 * d3) - b1 * (a3 * d4 - a4 * d3) + d1 * (a3 * b4 - a4 * b3))) * scale);
        _m4storage[7] = (float)((a1 * (b3 * c4 - b4 * c3) - b1 * (a3 * c4 - a4 * c3) + c1 * (a3 * b4 - a4 * b3)) * scale);
        _m4storage[8] = (float)((b1 * (c2 * d4 - c4 * d2) - c1 * (b2 * d4 - b4 * d2) + d1 * (b2 * c4 - b4 * c2)) * scale);
        _m4storage[9] = (float)((-(a1 * (c2 * d4 - c4 * d2) - c1 * (a2 * d4 - a4 * d2) + d1 * (a2 * c4 - a4 * c2))) * scale);
        _m4storage[10] = (float)((a1 * (b2 * d4 - b4 * d2) - b1 * (a2 * d4 - a4 * d2) + d1 * (a2 * b4 - a4 * b2)) * scale);
        _m4storage[11] = (float)((-(a1 * (b2 * c4 - b4 * c2) - b1 * (a2 * c4 - a4 * c2) + c1 * (a2 * b4 - a4 * b2))) * scale);
        _m4storage[12] = (float)((-(b1 * (c2 * d3 - c3 * d2) - c1 * (b2 * d3 - b3 * d2) + d1 * (b2 * c3 - b3 * c2))) * scale);
        _m4storage[13] = (float)((a1 * (c2 * d3 - c3 * d2) - c1 * (a2 * d3 - a3 * d2) + d1 * (a2 * c3 - a3 * c2)) * scale);
        _m4storage[14] = (float)((-(a1 * (b2 * d3 - b3 * d2) - b1 * (a2 * d3 - a3 * d2) + d1 * (a2 * b3 - a3 * b2))) * scale);
        _m4storage[15] = (float)((a1 * (b2 * c3 - b3 * c2) - b1 * (a2 * c3 - a3 * c2) + c1 * (a2 * b3 - a3 * b2)) * scale);
    }

    /// <summary>
    /// Rotates [arg] by the absolute rotation of this
    /// Returns [arg].
    /// Primarily used by AABB transformation code.
    /// </summary>
    public Vector3 AbsoluteRotate(Vector3 arg)
    {
        double m00 = System.Math.Abs((double)_m4storage[0]);
        double m01 = System.Math.Abs((double)_m4storage[4]);
        double m02 = System.Math.Abs((double)_m4storage[8]);
        double m10 = System.Math.Abs((double)_m4storage[1]);
        double m11 = System.Math.Abs((double)_m4storage[5]);
        double m12 = System.Math.Abs((double)_m4storage[9]);
        double m20 = System.Math.Abs((double)_m4storage[2]);
        double m21 = System.Math.Abs((double)_m4storage[6]);
        double m22 = System.Math.Abs((double)_m4storage[10]);
        float[] argStorage = arg._v3storage;
        double x = (double)argStorage[0];
        double y = (double)argStorage[1];
        double z = (double)argStorage[2];
        argStorage[0] = (float)(x * m00 + y * m01 + z * m02 + 0.0 * 0.0);
        argStorage[1] = (float)(x * m10 + y * m11 + z * m12 + 0.0 * 0.0);
        argStorage[2] = (float)(x * m20 + y * m21 + z * m22 + 0.0 * 0.0);
        return arg;
    }

    /// <summary>Adds [o] to this.</summary>
    public void Add(Matrix4 o)
    {
        float[] oStorage = o._m4storage;
        _m4storage[0] = (float)((double)_m4storage[0] + (double)oStorage[0]);
        _m4storage[1] = (float)((double)_m4storage[1] + (double)oStorage[1]);
        _m4storage[2] = (float)((double)_m4storage[2] + (double)oStorage[2]);
        _m4storage[3] = (float)((double)_m4storage[3] + (double)oStorage[3]);
        _m4storage[4] = (float)((double)_m4storage[4] + (double)oStorage[4]);
        _m4storage[5] = (float)((double)_m4storage[5] + (double)oStorage[5]);
        _m4storage[6] = (float)((double)_m4storage[6] + (double)oStorage[6]);
        _m4storage[7] = (float)((double)_m4storage[7] + (double)oStorage[7]);
        _m4storage[8] = (float)((double)_m4storage[8] + (double)oStorage[8]);
        _m4storage[9] = (float)((double)_m4storage[9] + (double)oStorage[9]);
        _m4storage[10] = (float)((double)_m4storage[10] + (double)oStorage[10]);
        _m4storage[11] = (float)((double)_m4storage[11] + (double)oStorage[11]);
        _m4storage[12] = (float)((double)_m4storage[12] + (double)oStorage[12]);
        _m4storage[13] = (float)((double)_m4storage[13] + (double)oStorage[13]);
        _m4storage[14] = (float)((double)_m4storage[14] + (double)oStorage[14]);
        _m4storage[15] = (float)((double)_m4storage[15] + (double)oStorage[15]);
    }

    /// <summary>Subtracts [o] from this.</summary>
    public void Sub(Matrix4 o)
    {
        float[] oStorage = o._m4storage;
        _m4storage[0] = (float)((double)_m4storage[0] - (double)oStorage[0]);
        _m4storage[1] = (float)((double)_m4storage[1] - (double)oStorage[1]);
        _m4storage[2] = (float)((double)_m4storage[2] - (double)oStorage[2]);
        _m4storage[3] = (float)((double)_m4storage[3] - (double)oStorage[3]);
        _m4storage[4] = (float)((double)_m4storage[4] - (double)oStorage[4]);
        _m4storage[5] = (float)((double)_m4storage[5] - (double)oStorage[5]);
        _m4storage[6] = (float)((double)_m4storage[6] - (double)oStorage[6]);
        _m4storage[7] = (float)((double)_m4storage[7] - (double)oStorage[7]);
        _m4storage[8] = (float)((double)_m4storage[8] - (double)oStorage[8]);
        _m4storage[9] = (float)((double)_m4storage[9] - (double)oStorage[9]);
        _m4storage[10] = (float)((double)_m4storage[10] - (double)oStorage[10]);
        _m4storage[11] = (float)((double)_m4storage[11] - (double)oStorage[11]);
        _m4storage[12] = (float)((double)_m4storage[12] - (double)oStorage[12]);
        _m4storage[13] = (float)((double)_m4storage[13] - (double)oStorage[13]);
        _m4storage[14] = (float)((double)_m4storage[14] - (double)oStorage[14]);
        _m4storage[15] = (float)((double)_m4storage[15] - (double)oStorage[15]);
    }

    /// <summary>Negate this.</summary>
    public void Negate()
    {
        _m4storage[0] = (float)(-(double)_m4storage[0]);
        _m4storage[1] = (float)(-(double)_m4storage[1]);
        _m4storage[2] = (float)(-(double)_m4storage[2]);
        _m4storage[3] = (float)(-(double)_m4storage[3]);
        _m4storage[4] = (float)(-(double)_m4storage[4]);
        _m4storage[5] = (float)(-(double)_m4storage[5]);
        _m4storage[6] = (float)(-(double)_m4storage[6]);
        _m4storage[7] = (float)(-(double)_m4storage[7]);
        _m4storage[8] = (float)(-(double)_m4storage[8]);
        _m4storage[9] = (float)(-(double)_m4storage[9]);
        _m4storage[10] = (float)(-(double)_m4storage[10]);
        _m4storage[11] = (float)(-(double)_m4storage[11]);
        _m4storage[12] = (float)(-(double)_m4storage[12]);
        _m4storage[13] = (float)(-(double)_m4storage[13]);
        _m4storage[14] = (float)(-(double)_m4storage[14]);
        _m4storage[15] = (float)(-(double)_m4storage[15]);
    }

    /// <summary>Multiply this by [arg].</summary>
    public void Multiply(Matrix4 arg)
    {
        double m00 = (double)_m4storage[0];
        double m01 = (double)_m4storage[4];
        double m02 = (double)_m4storage[8];
        double m03 = (double)_m4storage[12];
        double m10 = (double)_m4storage[1];
        double m11 = (double)_m4storage[5];
        double m12 = (double)_m4storage[9];
        double m13 = (double)_m4storage[13];
        double m20 = (double)_m4storage[2];
        double m21 = (double)_m4storage[6];
        double m22 = (double)_m4storage[10];
        double m23 = (double)_m4storage[14];
        double m30 = (double)_m4storage[3];
        double m31 = (double)_m4storage[7];
        double m32 = (double)_m4storage[11];
        double m33 = (double)_m4storage[15];
        float[] argStorage = arg._m4storage;
        double n00 = (double)argStorage[0];
        double n01 = (double)argStorage[4];
        double n02 = (double)argStorage[8];
        double n03 = (double)argStorage[12];
        double n10 = (double)argStorage[1];
        double n11 = (double)argStorage[5];
        double n12 = (double)argStorage[9];
        double n13 = (double)argStorage[13];
        double n20 = (double)argStorage[2];
        double n21 = (double)argStorage[6];
        double n22 = (double)argStorage[10];
        double n23 = (double)argStorage[14];
        double n30 = (double)argStorage[3];
        double n31 = (double)argStorage[7];
        double n32 = (double)argStorage[11];
        double n33 = (double)argStorage[15];
        _m4storage[0] = (float)((m00 * n00) + (m01 * n10) + (m02 * n20) + (m03 * n30));
        _m4storage[4] = (float)((m00 * n01) + (m01 * n11) + (m02 * n21) + (m03 * n31));
        _m4storage[8] = (float)((m00 * n02) + (m01 * n12) + (m02 * n22) + (m03 * n32));
        _m4storage[12] = (float)((m00 * n03) + (m01 * n13) + (m02 * n23) + (m03 * n33));
        _m4storage[1] = (float)((m10 * n00) + (m11 * n10) + (m12 * n20) + (m13 * n30));
        _m4storage[5] = (float)((m10 * n01) + (m11 * n11) + (m12 * n21) + (m13 * n31));
        _m4storage[9] = (float)((m10 * n02) + (m11 * n12) + (m12 * n22) + (m13 * n32));
        _m4storage[13] = (float)((m10 * n03) + (m11 * n13) + (m12 * n23) + (m13 * n33));
        _m4storage[2] = (float)((m20 * n00) + (m21 * n10) + (m22 * n20) + (m23 * n30));
        _m4storage[6] = (float)((m20 * n01) + (m21 * n11) + (m22 * n21) + (m23 * n31));
        _m4storage[10] = (float)((m20 * n02) + (m21 * n12) + (m22 * n22) + (m23 * n32));
        _m4storage[14] = (float)((m20 * n03) + (m21 * n13) + (m22 * n23) + (m23 * n33));
        _m4storage[3] = (float)((m30 * n00) + (m31 * n10) + (m32 * n20) + (m33 * n30));
        _m4storage[7] = (float)((m30 * n01) + (m31 * n11) + (m32 * n21) + (m33 * n31));
        _m4storage[11] = (float)((m30 * n02) + (m31 * n12) + (m32 * n22) + (m33 * n32));
        _m4storage[15] = (float)((m30 * n03) + (m31 * n13) + (m32 * n23) + (m33 * n33));
    }

    /// <summary>
    /// Computes the result of `arg x this` and stores the result in-place in
    /// `this`.
    ///
    /// This method does not alter the [Matrix4] in [arg].
    /// </summary>
    public void LeftMultiply(Matrix4 arg)
    {
        float[] argStorage = arg._m4storage;
        double m00 = (double)argStorage[0];
        double m01 = (double)argStorage[4];
        double m02 = (double)argStorage[8];
        double m03 = (double)argStorage[12];
        double m10 = (double)argStorage[1];
        double m11 = (double)argStorage[5];
        double m12 = (double)argStorage[9];
        double m13 = (double)argStorage[13];
        double m20 = (double)argStorage[2];
        double m21 = (double)argStorage[6];
        double m22 = (double)argStorage[10];
        double m23 = (double)argStorage[14];
        double m30 = (double)argStorage[3];
        double m31 = (double)argStorage[7];
        double m32 = (double)argStorage[11];
        double m33 = (double)argStorage[15];
        float[] bStorage = _m4storage;
        double n00 = (double)bStorage[0];
        double n01 = (double)bStorage[4];
        double n02 = (double)bStorage[8];
        double n03 = (double)bStorage[12];
        double n10 = (double)bStorage[1];
        double n11 = (double)bStorage[5];
        double n12 = (double)bStorage[9];
        double n13 = (double)bStorage[13];
        double n20 = (double)bStorage[2];
        double n21 = (double)bStorage[6];
        double n22 = (double)bStorage[10];
        double n23 = (double)bStorage[14];
        double n30 = (double)bStorage[3];
        double n31 = (double)bStorage[7];
        double n32 = (double)bStorage[11];
        double n33 = (double)bStorage[15];
        bStorage[0] = (float)((m00 * n00) + (m01 * n10) + (m02 * n20) + (m03 * n30));
        bStorage[4] = (float)((m00 * n01) + (m01 * n11) + (m02 * n21) + (m03 * n31));
        bStorage[8] = (float)((m00 * n02) + (m01 * n12) + (m02 * n22) + (m03 * n32));
        bStorage[12] = (float)((m00 * n03) + (m01 * n13) + (m02 * n23) + (m03 * n33));
        bStorage[1] = (float)((m10 * n00) + (m11 * n10) + (m12 * n20) + (m13 * n30));
        bStorage[5] = (float)((m10 * n01) + (m11 * n11) + (m12 * n21) + (m13 * n31));
        bStorage[9] = (float)((m10 * n02) + (m11 * n12) + (m12 * n22) + (m13 * n32));
        bStorage[13] = (float)((m10 * n03) + (m11 * n13) + (m12 * n23) + (m13 * n33));
        bStorage[2] = (float)((m20 * n00) + (m21 * n10) + (m22 * n20) + (m23 * n30));
        bStorage[6] = (float)((m20 * n01) + (m21 * n11) + (m22 * n21) + (m23 * n31));
        bStorage[10] = (float)((m20 * n02) + (m21 * n12) + (m22 * n22) + (m23 * n32));
        bStorage[14] = (float)((m20 * n03) + (m21 * n13) + (m22 * n23) + (m23 * n33));
        bStorage[3] = (float)((m30 * n00) + (m31 * n10) + (m32 * n20) + (m33 * n30));
        bStorage[7] = (float)((m30 * n01) + (m31 * n11) + (m32 * n21) + (m33 * n31));
        bStorage[11] = (float)((m30 * n02) + (m31 * n12) + (m32 * n22) + (m33 * n32));
        bStorage[15] = (float)((m30 * n03) + (m31 * n13) + (m32 * n23) + (m33 * n33));
    }

    /// <summary>Multiply a copy of this with [arg].</summary>
    public Matrix4 Multiplied(Matrix4 arg)
    {
        var o26_ = Clone();
        o26_.Multiply(arg);
        return o26_;
    }

    /// <summary>Multiply a transposed this with [arg].</summary>
    public void TransposeMultiply(Matrix4 arg)
    {
        double m00 = (double)_m4storage[0];
        double m01 = (double)_m4storage[1];
        double m02 = (double)_m4storage[2];
        double m03 = (double)_m4storage[3];
        double m10 = (double)_m4storage[4];
        double m11 = (double)_m4storage[5];
        double m12 = (double)_m4storage[6];
        double m13 = (double)_m4storage[7];
        double m20 = (double)_m4storage[8];
        double m21 = (double)_m4storage[9];
        double m22 = (double)_m4storage[10];
        double m23 = (double)_m4storage[11];
        double m30 = (double)_m4storage[12];
        double m31 = (double)_m4storage[13];
        double m32 = (double)_m4storage[14];
        double m33 = (double)_m4storage[15];
        float[] argStorage = arg._m4storage;
        _m4storage[0] = (float)((m00 * (double)argStorage[0]) + (m01 * (double)argStorage[1]) + (m02 * (double)argStorage[2]) + (m03 * (double)argStorage[3]));
        _m4storage[4] = (float)((m00 * (double)argStorage[4]) + (m01 * (double)argStorage[5]) + (m02 * (double)argStorage[6]) + (m03 * (double)argStorage[7]));
        _m4storage[8] = (float)((m00 * (double)argStorage[8]) + (m01 * (double)argStorage[9]) + (m02 * (double)argStorage[10]) + (m03 * (double)argStorage[11]));
        _m4storage[12] = (float)((m00 * (double)argStorage[12]) + (m01 * (double)argStorage[13]) + (m02 * (double)argStorage[14]) + (m03 * (double)argStorage[15]));
        _m4storage[1] = (float)((m10 * (double)argStorage[0]) + (m11 * (double)argStorage[1]) + (m12 * (double)argStorage[2]) + (m13 * (double)argStorage[3]));
        _m4storage[5] = (float)((m10 * (double)argStorage[4]) + (m11 * (double)argStorage[5]) + (m12 * (double)argStorage[6]) + (m13 * (double)argStorage[7]));
        _m4storage[9] = (float)((m10 * (double)argStorage[8]) + (m11 * (double)argStorage[9]) + (m12 * (double)argStorage[10]) + (m13 * (double)argStorage[11]));
        _m4storage[13] = (float)((m10 * (double)argStorage[12]) + (m11 * (double)argStorage[13]) + (m12 * (double)argStorage[14]) + (m13 * (double)argStorage[15]));
        _m4storage[2] = (float)((m20 * (double)argStorage[0]) + (m21 * (double)argStorage[1]) + (m22 * (double)argStorage[2]) + (m23 * (double)argStorage[3]));
        _m4storage[6] = (float)((m20 * (double)argStorage[4]) + (m21 * (double)argStorage[5]) + (m22 * (double)argStorage[6]) + (m23 * (double)argStorage[7]));
        _m4storage[10] = (float)((m20 * (double)argStorage[8]) + (m21 * (double)argStorage[9]) + (m22 * (double)argStorage[10]) + (m23 * (double)argStorage[11]));
        _m4storage[14] = (float)((m20 * (double)argStorage[12]) + (m21 * (double)argStorage[13]) + (m22 * (double)argStorage[14]) + (m23 * (double)argStorage[15]));
        _m4storage[3] = (float)((m30 * (double)argStorage[0]) + (m31 * (double)argStorage[1]) + (m32 * (double)argStorage[2]) + (m33 * (double)argStorage[3]));
        _m4storage[7] = (float)((m30 * (double)argStorage[4]) + (m31 * (double)argStorage[5]) + (m32 * (double)argStorage[6]) + (m33 * (double)argStorage[7]));
        _m4storage[11] = (float)((m30 * (double)argStorage[8]) + (m31 * (double)argStorage[9]) + (m32 * (double)argStorage[10]) + (m33 * (double)argStorage[11]));
        _m4storage[15] = (float)((m30 * (double)argStorage[12]) + (m31 * (double)argStorage[13]) + (m32 * (double)argStorage[14]) + (m33 * (double)argStorage[15]));
    }

    /// <summary>Multiply this with a transposed [arg].</summary>
    public void MultiplyTranspose(Matrix4 arg)
    {
        double m00 = (double)_m4storage[0];
        double m01 = (double)_m4storage[4];
        double m02 = (double)_m4storage[8];
        double m03 = (double)_m4storage[12];
        double m10 = (double)_m4storage[1];
        double m11 = (double)_m4storage[5];
        double m12 = (double)_m4storage[9];
        double m13 = (double)_m4storage[13];
        double m20 = (double)_m4storage[2];
        double m21 = (double)_m4storage[6];
        double m22 = (double)_m4storage[10];
        double m23 = (double)_m4storage[14];
        double m30 = (double)_m4storage[3];
        double m31 = (double)_m4storage[7];
        double m32 = (double)_m4storage[11];
        double m33 = (double)_m4storage[15];
        float[] argStorage = arg._m4storage;
        _m4storage[0] = (float)((m00 * (double)argStorage[0]) + (m01 * (double)argStorage[4]) + (m02 * (double)argStorage[8]) + (m03 * (double)argStorage[12]));
        _m4storage[4] = (float)((m00 * (double)argStorage[1]) + (m01 * (double)argStorage[5]) + (m02 * (double)argStorage[9]) + (m03 * (double)argStorage[13]));
        _m4storage[8] = (float)((m00 * (double)argStorage[2]) + (m01 * (double)argStorage[6]) + (m02 * (double)argStorage[10]) + (m03 * (double)argStorage[14]));
        _m4storage[12] = (float)((m00 * (double)argStorage[3]) + (m01 * (double)argStorage[7]) + (m02 * (double)argStorage[11]) + (m03 * (double)argStorage[15]));
        _m4storage[1] = (float)((m10 * (double)argStorage[0]) + (m11 * (double)argStorage[4]) + (m12 * (double)argStorage[8]) + (m13 * (double)argStorage[12]));
        _m4storage[5] = (float)((m10 * (double)argStorage[1]) + (m11 * (double)argStorage[5]) + (m12 * (double)argStorage[9]) + (m13 * (double)argStorage[13]));
        _m4storage[9] = (float)((m10 * (double)argStorage[2]) + (m11 * (double)argStorage[6]) + (m12 * (double)argStorage[10]) + (m13 * (double)argStorage[14]));
        _m4storage[13] = (float)((m10 * (double)argStorage[3]) + (m11 * (double)argStorage[7]) + (m12 * (double)argStorage[11]) + (m13 * (double)argStorage[15]));
        _m4storage[2] = (float)((m20 * (double)argStorage[0]) + (m21 * (double)argStorage[4]) + (m22 * (double)argStorage[8]) + (m23 * (double)argStorage[12]));
        _m4storage[6] = (float)((m20 * (double)argStorage[1]) + (m21 * (double)argStorage[5]) + (m22 * (double)argStorage[9]) + (m23 * (double)argStorage[13]));
        _m4storage[10] = (float)((m20 * (double)argStorage[2]) + (m21 * (double)argStorage[6]) + (m22 * (double)argStorage[10]) + (m23 * (double)argStorage[14]));
        _m4storage[14] = (float)((m20 * (double)argStorage[3]) + (m21 * (double)argStorage[7]) + (m22 * (double)argStorage[11]) + (m23 * (double)argStorage[15]));
        _m4storage[3] = (float)((m30 * (double)argStorage[0]) + (m31 * (double)argStorage[4]) + (m32 * (double)argStorage[8]) + (m33 * (double)argStorage[12]));
        _m4storage[7] = (float)((m30 * (double)argStorage[1]) + (m31 * (double)argStorage[5]) + (m32 * (double)argStorage[9]) + (m33 * (double)argStorage[13]));
        _m4storage[11] = (float)((m30 * (double)argStorage[2]) + (m31 * (double)argStorage[6]) + (m32 * (double)argStorage[10]) + (m33 * (double)argStorage[14]));
        _m4storage[15] = (float)((m30 * (double)argStorage[3]) + (m31 * (double)argStorage[7]) + (m32 * (double)argStorage[11]) + (m33 * (double)argStorage[15]));
    }

    /// <summary>Decomposes this into [translation], [rotation] and [scale] components.</summary>
    public void Decompose(Vector3 translation, Quaternion rotation, Vector3 scale)
    {
        var v = (_decomposeV ??= new Vector3(default(Vector3.CtorZero)));
        double sx = (D.Also(v, o27_ => { o27_.SetValues((double)_m4storage[0], (double)_m4storage[1], (double)_m4storage[2]); })).Length;
        double sy = (D.Also(v, o28_ => { o28_.SetValues((double)_m4storage[4], (double)_m4storage[5], (double)_m4storage[6]); })).Length;
        double sz = (D.Also(v, o29_ => { o29_.SetValues((double)_m4storage[8], (double)_m4storage[9], (double)_m4storage[10]); })).Length;
        if (Determinant() < 0L)
        {
            sx = -sx;
        }
        translation._v3storage[0] = (float)((double)_m4storage[12]);
        translation._v3storage[1] = (float)((double)_m4storage[13]);
        translation._v3storage[2] = (float)((double)_m4storage[14]);
        double invSX = 1.0 / sx;
        double invSY = 1.0 / sy;
        double invSZ = 1.0 / sz;
        var m = (_decomposeM ??= new Matrix4(default(Matrix4.CtorZero)));
        m.SetFrom(this);
        m._m4storage[0] = (float)((double)m._m4storage[0] * invSX);
        m._m4storage[1] = (float)((double)m._m4storage[1] * invSX);
        m._m4storage[2] = (float)((double)m._m4storage[2] * invSX);
        m._m4storage[4] = (float)((double)m._m4storage[4] * invSY);
        m._m4storage[5] = (float)((double)m._m4storage[5] * invSY);
        m._m4storage[6] = (float)((double)m._m4storage[6] * invSY);
        m._m4storage[8] = (float)((double)m._m4storage[8] * invSZ);
        m._m4storage[9] = (float)((double)m._m4storage[9] * invSZ);
        m._m4storage[10] = (float)((double)m._m4storage[10] * invSZ);
        var r = (_decomposeR ??= new Matrix3(default(Matrix3.CtorZero)));
        m.CopyRotation(r);
        rotation.SetFromRotation(r);
        scale._v3storage[0] = (float)(sx);
        scale._v3storage[1] = (float)(sy);
        scale._v3storage[2] = (float)(sz);
    }

    /// <summary>Rotate [arg] of type [Vector3] using the rotation defined by this.</summary>
    public Vector3 Rotate3(Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        double x_ = ((double)_m4storage[0] * (double)argStorage[0]) + ((double)_m4storage[4] * (double)argStorage[1]) + ((double)_m4storage[8] * (double)argStorage[2]);
        double y_ = ((double)_m4storage[1] * (double)argStorage[0]) + ((double)_m4storage[5] * (double)argStorage[1]) + ((double)_m4storage[9] * (double)argStorage[2]);
        double z_ = ((double)_m4storage[2] * (double)argStorage[0]) + ((double)_m4storage[6] * (double)argStorage[1]) + ((double)_m4storage[10] * (double)argStorage[2]);
        argStorage[0] = (float)(x_);
        argStorage[1] = (float)(y_);
        argStorage[2] = (float)(z_);
        return arg;
    }

    /// <summary>
    /// Rotate a copy of [arg] of type [Vector3] using the rotation defined by
    /// this. If a [out] parameter is supplied, the copy is stored in [out].
    /// </summary>
    public Vector3 Rotated3(Vector3 arg, Vector3 @out = null)
    {
        if (@out is null)
        {
            @out = Vector3.Copy(arg);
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
    public Vector3 Transform3(Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        double x_ = ((double)_m4storage[0] * (double)argStorage[0]) + ((double)_m4storage[4] * (double)argStorage[1]) + ((double)_m4storage[8] * (double)argStorage[2]) + (double)_m4storage[12];
        double y_ = ((double)_m4storage[1] * (double)argStorage[0]) + ((double)_m4storage[5] * (double)argStorage[1]) + ((double)_m4storage[9] * (double)argStorage[2]) + (double)_m4storage[13];
        double z_ = ((double)_m4storage[2] * (double)argStorage[0]) + ((double)_m4storage[6] * (double)argStorage[1]) + ((double)_m4storage[10] * (double)argStorage[2]) + (double)_m4storage[14];
        argStorage[0] = (float)(x_);
        argStorage[1] = (float)(y_);
        argStorage[2] = (float)(z_);
        return arg;
    }

    /// <summary>
    /// Transform a copy of [arg] of type [Vector3] using the transformation
    /// defined by this. If a [out] parameter is supplied, the copy is stored in
    /// [out].
    /// </summary>
    public Vector3 Transformed3(Vector3 arg, Vector3 @out = null)
    {
        if (@out is null)
        {
            @out = Vector3.Copy(arg);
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
    public Vector4 Transform(Vector4 arg)
    {
        float[] argStorage = arg._v4storage;
        double x_ = ((double)_m4storage[0] * (double)argStorage[0]) + ((double)_m4storage[4] * (double)argStorage[1]) + ((double)_m4storage[8] * (double)argStorage[2]) + ((double)_m4storage[12] * (double)argStorage[3]);
        double y_ = ((double)_m4storage[1] * (double)argStorage[0]) + ((double)_m4storage[5] * (double)argStorage[1]) + ((double)_m4storage[9] * (double)argStorage[2]) + ((double)_m4storage[13] * (double)argStorage[3]);
        double z_ = ((double)_m4storage[2] * (double)argStorage[0]) + ((double)_m4storage[6] * (double)argStorage[1]) + ((double)_m4storage[10] * (double)argStorage[2]) + ((double)_m4storage[14] * (double)argStorage[3]);
        double w_ = ((double)_m4storage[3] * (double)argStorage[0]) + ((double)_m4storage[7] * (double)argStorage[1]) + ((double)_m4storage[11] * (double)argStorage[2]) + ((double)_m4storage[15] * (double)argStorage[3]);
        argStorage[0] = (float)(x_);
        argStorage[1] = (float)(y_);
        argStorage[2] = (float)(z_);
        argStorage[3] = (float)(w_);
        return arg;
    }

    /// <summary>
    /// Transform [arg] of type [Vector3] using the perspective transformation
    /// defined by this.
    /// </summary>
    public Vector3 PerspectiveTransform(Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        double x_ = ((double)_m4storage[0] * (double)argStorage[0]) + ((double)_m4storage[4] * (double)argStorage[1]) + ((double)_m4storage[8] * (double)argStorage[2]) + (double)_m4storage[12];
        double y_ = ((double)_m4storage[1] * (double)argStorage[0]) + ((double)_m4storage[5] * (double)argStorage[1]) + ((double)_m4storage[9] * (double)argStorage[2]) + (double)_m4storage[13];
        double z_ = ((double)_m4storage[2] * (double)argStorage[0]) + ((double)_m4storage[6] * (double)argStorage[1]) + ((double)_m4storage[10] * (double)argStorage[2]) + (double)_m4storage[14];
        double w_ = 1.0 / (((double)_m4storage[3] * (double)argStorage[0]) + ((double)_m4storage[7] * (double)argStorage[1]) + ((double)_m4storage[11] * (double)argStorage[2]) + (double)_m4storage[15]);
        argStorage[0] = (float)(x_ * w_);
        argStorage[1] = (float)(y_ * w_);
        argStorage[2] = (float)(z_ * w_);
        return arg;
    }

    /// <summary>
    /// Transform a copy of [arg] of type [Vector4] using the transformation
    /// defined by this. If a [out] parameter is supplied, the copy is stored in
    /// [out].
    /// </summary>
    public Vector4 Transformed(Vector4 arg, Vector4 @out = null)
    {
        if (@out is null)
        {
            @out = Vector4.Copy(arg);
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
        array[i + 15] = (double)_m4storage[15];
        array[i + 14] = (double)_m4storage[14];
        array[i + 13] = (double)_m4storage[13];
        array[i + 12] = (double)_m4storage[12];
        array[i + 11] = (double)_m4storage[11];
        array[i + 10] = (double)_m4storage[10];
        array[i + 9] = (double)_m4storage[9];
        array[i + 8] = (double)_m4storage[8];
        array[i + 7] = (double)_m4storage[7];
        array[i + 6] = (double)_m4storage[6];
        array[i + 5] = (double)_m4storage[5];
        array[i + 4] = (double)_m4storage[4];
        array[i + 3] = (double)_m4storage[3];
        array[i + 2] = (double)_m4storage[2];
        array[i + 1] = (double)_m4storage[1];
        array[i + 0] = (double)_m4storage[0];
    }

    /// <summary>Copies elements from [array] into this starting at [offset].</summary>
    public void CopyFromArray(DartList<double> array, long offset = 0)
    {
        long i = offset;
        _m4storage[15] = (float)(array[i + 15]);
        _m4storage[14] = (float)(array[i + 14]);
        _m4storage[13] = (float)(array[i + 13]);
        _m4storage[12] = (float)(array[i + 12]);
        _m4storage[11] = (float)(array[i + 11]);
        _m4storage[10] = (float)(array[i + 10]);
        _m4storage[9] = (float)(array[i + 9]);
        _m4storage[8] = (float)(array[i + 8]);
        _m4storage[7] = (float)(array[i + 7]);
        _m4storage[6] = (float)(array[i + 6]);
        _m4storage[5] = (float)(array[i + 5]);
        _m4storage[4] = (float)(array[i + 4]);
        _m4storage[3] = (float)(array[i + 3]);
        _m4storage[2] = (float)(array[i + 2]);
        _m4storage[1] = (float)(array[i + 1]);
        _m4storage[0] = (float)(array[i + 0]);
    }

    /// <summary>Multiply this to each set of xyz values in [array] starting at [offset].</summary>
    public DartList<double> ApplyToVector3Array(DartList<double> array, long offset = 0)
    {
        for (long i = 0, j = offset; i < array.Length; i += 3L, j += 3L)
        {
            var v = Vector3.Array(array, j);
            v.ApplyMatrix4(this);
            array[j] = (double)v.Storage[0];
            array[j + 1] = (double)v.Storage[1];
            array[j + 2] = (double)v.Storage[2];
        }
        return array;
    }

    public Vector3 Right
    {
        get
        {
            double x = (double)_m4storage[0];
            double y = (double)_m4storage[1];
            double z = (double)_m4storage[2];
            return Vector3.Create(x, y, z);
        }
    }

    public Vector3 Up
    {
        get
        {
            double x = (double)_m4storage[4];
            double y = (double)_m4storage[5];
            double z = (double)_m4storage[6];
            return Vector3.Create(x, y, z);
        }
    }

    public Vector3 Forward
    {
        get
        {
            double x = (double)_m4storage[8];
            double y = (double)_m4storage[9];
            double z = (double)_m4storage[10];
            return Vector3.Create(x, y, z);
        }
    }

    /// <summary>Is this the identity matrix?</summary>
    public bool IsIdentity()
    {
        return ((double)_m4storage[0] == 1.0) && ((double)_m4storage[1] == 0.0) && ((double)_m4storage[2] == 0.0) && ((double)_m4storage[3] == 0.0) && ((double)_m4storage[4] == 0.0) && ((double)_m4storage[5] == 1.0) && ((double)_m4storage[6] == 0.0) && ((double)_m4storage[7] == 0.0) && ((double)_m4storage[8] == 0.0) && ((double)_m4storage[9] == 0.0) && ((double)_m4storage[10] == 1.0) && ((double)_m4storage[11] == 0.0) && ((double)_m4storage[12] == 0.0) && ((double)_m4storage[13] == 0.0) && ((double)_m4storage[14] == 0.0) && ((double)_m4storage[15] == 1.0);
    }

    /// <summary>Is this the zero matrix?</summary>
    public bool IsZero()
    {
        return ((double)_m4storage[0] == 0.0) && ((double)_m4storage[1] == 0.0) && ((double)_m4storage[2] == 0.0) && ((double)_m4storage[3] == 0.0) && ((double)_m4storage[4] == 0.0) && ((double)_m4storage[5] == 0.0) && ((double)_m4storage[6] == 0.0) && ((double)_m4storage[7] == 0.0) && ((double)_m4storage[8] == 0.0) && ((double)_m4storage[9] == 0.0) && ((double)_m4storage[10] == 0.0) && ((double)_m4storage[11] == 0.0) && ((double)_m4storage[12] == 0.0) && ((double)_m4storage[13] == 0.0) && ((double)_m4storage[14] == 0.0) && ((double)_m4storage[15] == 0.0);
    }

    /// <summary>Access the element of the matrix at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return (double)_m4storage[i];
        }
        set
        {
            _m4storage[i] = (float)(@value);
        }
    }

    public static bool operator ==(Matrix4 a, Matrix4 b) => D.Eq(a, b);
    public static bool operator !=(Matrix4 a, Matrix4 b) => !D.Eq(a, b);
}
