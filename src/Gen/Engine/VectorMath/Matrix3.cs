// Traducido de src/vector_math/matrix3.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>
/// 3D Matrix.
/// Values are stored in column major order.
/// </summary>
public partial class Matrix3
{
    public readonly float[] _m3storage;

    /// <summary>Constructs a new [Matrix3] filled with zeros.</summary>
    public struct CtorZero { }
    public Matrix3(CtorZero _)
    {
        this._m3storage = new float[9L];
    }

    /// <summary>New matrix with specified values.</summary>
    public static Matrix3 Create(double arg0, double arg1, double arg2, double arg3, double arg4, double arg5, double arg6, double arg7, double arg8)
    {
        var o1_ = new Matrix3(default(Matrix3.CtorZero));
        o1_.SetValues(arg0, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8);
        return o1_;
    }

    /// <summary>New matrix from [values].</summary>
    public static Matrix3 FromList(DartList<double> values)
    {
        var o2_ = new Matrix3(default(Matrix3.CtorZero));
        o2_.SetValues(values[0], values[1], values[2], values[3], values[4], values[5], values[6], values[7], values[8]);
        return o2_;
    }

    /// <summary>Identity matrix.</summary>
    public static Matrix3 Identity()
    {
        var o3_ = new Matrix3(default(Matrix3.CtorZero));
        o3_._m3storage[0] = (float)(1.0);
        o3_._m3storage[4] = (float)(1.0);
        o3_._m3storage[8] = (float)(1.0);
        return o3_;
    }

    /// <summary>Copes values from [other].</summary>
    public static Matrix3 Copy(Matrix3 other)
    {
        var o4_ = new Matrix3(default(Matrix3.CtorZero));
        o4_.SetFrom(other);
        return o4_;
    }

    /// <summary>Constructs a new mat3 from columns.</summary>
    public static Matrix3 Columns(Vector3 arg0, Vector3 arg1, Vector3 arg2)
    {
        var o5_ = new Matrix3(default(Matrix3.CtorZero));
        o5_.SetColumns(arg0, arg1, arg2);
        return o5_;
    }

    /// <summary>Outer product of [u] and [v].</summary>
    public static Matrix3 Outer(Vector3 u, Vector3 v)
    {
        var o6_ = new Matrix3(default(Matrix3.CtorZero));
        o6_.SetOuter(u, v);
        return o6_;
    }

    /// <summary>Rotation of [radians] around X axis.</summary>
    public static Matrix3 RotationX(double radians)
    {
        var o7_ = new Matrix3(default(Matrix3.CtorZero));
        o7_.SetRotationX(radians);
        return o7_;
    }

    /// <summary>Rotation of [radians] around Y axis.</summary>
    public static Matrix3 RotationY(double radians)
    {
        var o8_ = new Matrix3(default(Matrix3.CtorZero));
        o8_.SetRotationY(radians);
        return o8_;
    }

    /// <summary>Rotation of [radians] around Z axis.</summary>
    public static Matrix3 RotationZ(double radians)
    {
        var o9_ = new Matrix3(default(Matrix3.CtorZero));
        o9_.SetRotationZ(radians);
        return o9_;
    }

    /// <summary>The components of the matrix.</summary>
    public float[] Storage
    {
        get => _m3storage;
    }

    /// <summary>Solve [A] * [x] = [b].</summary>
    public static void Solve2(Matrix3 A, Vector2 x, Vector2 b)
    {
        double a11 = A.Entry(0L, 0L);
        double a12 = A.Entry(0L, 1L);
        double a21 = A.Entry(1L, 0L);
        double a22 = A.Entry(1L, 1L);
        double bx = b.X - (double)A.Storage[6];
        double by = b.Y - (double)A.Storage[7];
        double det = a11 * a22 - a12 * a21;
        if (det != 0.0)
        {
            det = 1.0 / det;
        }
        var o10_ = x;
        o10_.X = det * (a22 * bx - a12 * by);
        o10_.Y = det * (a11 * by - a21 * bx);
    }

    /// <summary>Solve [A] * [x] = [b].</summary>
    public static void Solve(Matrix3 A, Vector3 x, Vector3 b)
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
        double x_ = det * (b.X * rx + b.Y * ry + b.Z * rz);
        // Column2 cross b
        rx = -(a2y * b.Z - a2z * b.Y);
        ry = -(a2z * b.X - a2x * b.Z);
        rz = -(a2x * b.Y - a2y * b.X);
        // Column0 dot -[Column2 cross b (Column3)]
        double y_ = det * (a0x * rx + a0y * ry + a0z * rz);
        // b cross Column 1
        rx = -(b.Y * a1z - b.Z * a1y);
        ry = -(b.Z * a1x - b.X * a1z);
        rz = -(b.X * a1y - b.Y * a1x);
        // Column0 dot -[b cross Column 1]
        double z_ = det * (a0x * rx + a0y * ry + a0z * rz);
        var o11_ = x;
        o11_.X = x_;
        o11_.Y = y_;
        o11_.Z = z_;
    }

    /// <summary>Return index in storage for [row], [col] value.</summary>
    public long Index(long row, long col)
    {
        return (col * 3) + row;
    }

    /// <summary>Value at [row], [col].</summary>
    public double Entry(long row, long col)
    {
        return (double)_m3storage[Index(row, col)];
    }

    /// <summary>Set value at [row], [col] to be [v].</summary>
    public void SetEntry(long row, long col, double v)
    {
        _m3storage[Index(row, col)] = (float)(v);
    }

    /// <summary>Sets the matrix with specified values.</summary>
    public void SetValues(double arg0, double arg1, double arg2, double arg3, double arg4, double arg5, double arg6, double arg7, double arg8)
    {
        _m3storage[8] = (float)(arg8);
        _m3storage[7] = (float)(arg7);
        _m3storage[6] = (float)(arg6);
        _m3storage[5] = (float)(arg5);
        _m3storage[4] = (float)(arg4);
        _m3storage[3] = (float)(arg3);
        _m3storage[2] = (float)(arg2);
        _m3storage[1] = (float)(arg1);
        _m3storage[0] = (float)(arg0);
    }

    /// <summary>Sets the entire matrix to the column values.</summary>
    public void SetColumns(Vector3 arg0, Vector3 arg1, Vector3 arg2)
    {
        float[] arg0Storage = arg0._v3storage;
        float[] arg1Storage = arg1._v3storage;
        float[] arg2Storage = arg2._v3storage;
        _m3storage[0] = (float)((double)arg0Storage[0]);
        _m3storage[1] = (float)((double)arg0Storage[1]);
        _m3storage[2] = (float)((double)arg0Storage[2]);
        _m3storage[3] = (float)((double)arg1Storage[0]);
        _m3storage[4] = (float)((double)arg1Storage[1]);
        _m3storage[5] = (float)((double)arg1Storage[2]);
        _m3storage[6] = (float)((double)arg2Storage[0]);
        _m3storage[7] = (float)((double)arg2Storage[1]);
        _m3storage[8] = (float)((double)arg2Storage[2]);
    }

    /// <summary>Sets the entire matrix to the matrix in [arg].</summary>
    public void SetFrom(Matrix3 arg)
    {
        float[] argStorage = arg._m3storage;
        _m3storage[8] = (float)((double)argStorage[8]);
        _m3storage[7] = (float)((double)argStorage[7]);
        _m3storage[6] = (float)((double)argStorage[6]);
        _m3storage[5] = (float)((double)argStorage[5]);
        _m3storage[4] = (float)((double)argStorage[4]);
        _m3storage[3] = (float)((double)argStorage[3]);
        _m3storage[2] = (float)((double)argStorage[2]);
        _m3storage[1] = (float)((double)argStorage[1]);
        _m3storage[0] = (float)((double)argStorage[0]);
    }

    /// <summary>Set this to the outer product of [u] and [v].</summary>
    public void SetOuter(Vector3 u, Vector3 v)
    {
        float[] uStorage = u._v3storage;
        float[] vStorage = v._v3storage;
        _m3storage[0] = (float)((double)uStorage[0] * (double)vStorage[0]);
        _m3storage[1] = (float)((double)uStorage[0] * (double)vStorage[1]);
        _m3storage[2] = (float)((double)uStorage[0] * (double)vStorage[2]);
        _m3storage[3] = (float)((double)uStorage[1] * (double)vStorage[0]);
        _m3storage[4] = (float)((double)uStorage[1] * (double)vStorage[1]);
        _m3storage[5] = (float)((double)uStorage[1] * (double)vStorage[2]);
        _m3storage[6] = (float)((double)uStorage[2] * (double)vStorage[0]);
        _m3storage[7] = (float)((double)uStorage[2] * (double)vStorage[1]);
        _m3storage[8] = (float)((double)uStorage[2] * (double)vStorage[2]);
    }

    /// <summary>Set the diagonal of the matrix.</summary>
    public void SplatDiagonal(double arg)
    {
        _m3storage[0] = (float)(arg);
        _m3storage[4] = (float)(arg);
        _m3storage[8] = (float)(arg);
    }

    /// <summary>Set the diagonal of the matrix.</summary>
    public void SetDiagonal(Vector3 arg)
    {
        _m3storage[0] = (float)((double)arg.Storage[0]);
        _m3storage[4] = (float)((double)arg.Storage[1]);
        _m3storage[8] = (float)((double)arg.Storage[2]);
    }

    /// <summary>Sets the upper 2x2 of the matrix to be [arg].</summary>
    public void SetUpper2x2(Matrix2 arg)
    {
        float[] argStorage = arg._m2storage;
        _m3storage[0] = (float)((double)argStorage[0]);
        _m3storage[1] = (float)((double)argStorage[1]);
        _m3storage[3] = (float)((double)argStorage[2]);
        _m3storage[4] = (float)((double)argStorage[3]);
    }

    /// <summary>Returns a printable string</summary>
    public override string ToString()
    {
        return $"[0] {D.S(GetRow(0L))}\n[1] {D.S(GetRow(1L))}\n[2] {D.S(GetRow(2L))}\n";
    }

    /// <summary>Dimension of the matrix.</summary>
    public long Dimension
    {
        get => 3;
    }

    /// <summary>Check if two matrices are the same.</summary>
    public override bool Equals(object other)
    {
        return (other is Matrix3) && ((double)_m3storage[0] == (double)((Matrix3)other)._m3storage[0]) && ((double)_m3storage[1] == (double)((Matrix3)other)._m3storage[1]) && ((double)_m3storage[2] == (double)((Matrix3)other)._m3storage[2]) && ((double)_m3storage[3] == (double)((Matrix3)other)._m3storage[3]) && ((double)_m3storage[4] == (double)((Matrix3)other)._m3storage[4]) && ((double)_m3storage[5] == (double)((Matrix3)other)._m3storage[5]) && ((double)_m3storage[6] == (double)((Matrix3)other)._m3storage[6]) && ((double)_m3storage[7] == (double)((Matrix3)other)._m3storage[7]) && ((double)_m3storage[8] == (double)((Matrix3)other)._m3storage[8]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_m3storage));
    }

    /// <summary>Returns row 0</summary>
    public Vector3 Row0
    {
        get => GetRow(0L);
        set
        {
            SetRow(0L, @value);
        }
    }

    /// <summary>Returns row 1</summary>
    public Vector3 Row1
    {
        get => GetRow(1L);
        set
        {
            SetRow(1L, @value);
        }
    }

    /// <summary>Returns row 2</summary>
    public Vector3 Row2
    {
        get => GetRow(2L);
        set
        {
            SetRow(2L, @value);
        }
    }

    /// <summary>Assigns the [row] of to [arg].</summary>
    public void SetRow(long row, Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        _m3storage[Index(row, 0L)] = (float)((double)argStorage[0]);
        _m3storage[Index(row, 1L)] = (float)((double)argStorage[1]);
        _m3storage[Index(row, 2L)] = (float)((double)argStorage[2]);
    }

    /// <summary>Gets the [row] of the matrix</summary>
    public Vector3 GetRow(long row)
    {
        var r = new Vector3(default(Vector3.CtorZero));
        float[] rStorage = r._v3storage;
        rStorage[0] = (float)((double)_m3storage[Index(row, 0L)]);
        rStorage[1] = (float)((double)_m3storage[Index(row, 1L)]);
        rStorage[2] = (float)((double)_m3storage[Index(row, 2L)]);
        return r;
    }

    /// <summary>Assigns the [column] of the matrix [arg]</summary>
    public void SetColumn(long column, Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        long entry = column * 3;
        _m3storage[entry + 2] = (float)((double)argStorage[2]);
        _m3storage[entry + 1] = (float)((double)argStorage[1]);
        _m3storage[entry + 0] = (float)((double)argStorage[0]);
    }

    /// <summary>Gets the [column] of the matrix</summary>
    public Vector3 GetColumn(long column)
    {
        var r = new Vector3(default(Vector3.CtorZero));
        float[] rStorage = r._v3storage;
        long entry = column * 3;
        rStorage[2] = (float)((double)_m3storage[entry + 2]);
        rStorage[1] = (float)((double)_m3storage[entry + 1]);
        rStorage[0] = (float)((double)_m3storage[entry + 0]);
        return r;
    }

    /// <summary>Clone of this.</summary>
    public Matrix3 Clone()
    {
        return Matrix3.Copy(this);
    }

    /// <summary>Copy this into [arg].</summary>
    public Matrix3 CopyInto(Matrix3 arg)
    {
        float[] argStorage = arg._m3storage;
        argStorage[0] = (float)((double)_m3storage[0]);
        argStorage[1] = (float)((double)_m3storage[1]);
        argStorage[2] = (float)((double)_m3storage[2]);
        argStorage[3] = (float)((double)_m3storage[3]);
        argStorage[4] = (float)((double)_m3storage[4]);
        argStorage[5] = (float)((double)_m3storage[5]);
        argStorage[6] = (float)((double)_m3storage[6]);
        argStorage[7] = (float)((double)_m3storage[7]);
        argStorage[8] = (float)((double)_m3storage[8]);
        return arg;
    }

    /// <summary>Returns a new vector or matrix by multiplying this with [arg].</summary>
    public static object operator *(Matrix3 a, object b) => a.OpMultiply(b);
    public object OpMultiply(object arg)
    {
        object result = default;
        if (arg is double)
        {
            result = Scaled(((double)arg));
        }
        else if (arg is Vector3)
        {
            result = Transformed(((Vector3)arg));
        }
        else if (arg is Matrix3)
        {
            result = Multiplied(((Matrix3)arg));
        }
        else
        {
            throw new DartArgumentError(arg);
        }
        return result;
    }

    /// <summary>Returns new matrix after component wise this + [arg]</summary>
    public static Matrix3 operator +(Matrix3 a, Matrix3 b) => a.OpAdd(b);
    public Matrix3 OpAdd(Matrix3 arg)
    {
        var o12_ = Clone();
        o12_.Add(arg);
        return o12_;
    }

    /// <summary>Returns new matrix after component wise this - [arg]</summary>
    public static Matrix3 operator -(Matrix3 a, Matrix3 b) => a.OpSubtract(b);
    public Matrix3 OpSubtract(Matrix3 arg)
    {
        var o13_ = Clone();
        o13_.Sub(arg);
        return o13_;
    }

    /// <summary>Returns new matrix -this</summary>
    public static Matrix3 operator -(Matrix3 a) => a.OpNegate();
    public Matrix3 OpNegate()
    {
        var o14_ = Clone();
        o14_.Negate();
        return o14_;
    }

    /// <summary>Zeros this.</summary>
    public void SetZero()
    {
        _m3storage[0] = (float)(0.0);
        _m3storage[1] = (float)(0.0);
        _m3storage[2] = (float)(0.0);
        _m3storage[3] = (float)(0.0);
        _m3storage[4] = (float)(0.0);
        _m3storage[5] = (float)(0.0);
        _m3storage[6] = (float)(0.0);
        _m3storage[7] = (float)(0.0);
        _m3storage[8] = (float)(0.0);
    }

    /// <summary>Makes this into the identity matrix.</summary>
    public void SetIdentity()
    {
        _m3storage[0] = (float)(1.0);
        _m3storage[1] = (float)(0.0);
        _m3storage[2] = (float)(0.0);
        _m3storage[3] = (float)(0.0);
        _m3storage[4] = (float)(1.0);
        _m3storage[5] = (float)(0.0);
        _m3storage[6] = (float)(0.0);
        _m3storage[7] = (float)(0.0);
        _m3storage[8] = (float)(1.0);
    }

    /// <summary>Returns the tranpose of this.</summary>
    public Matrix3 Transposed()
    {
        var o15_ = Clone();
        o15_.Transpose();
        return o15_;
    }

    /// <summary>Transpose this.</summary>
    public void Transpose()
    {
        double temp = default;
        temp = (double)_m3storage[3];
        _m3storage[3] = (float)((double)_m3storage[1]);
        _m3storage[1] = (float)(temp);
        temp = (double)_m3storage[6];
        _m3storage[6] = (float)((double)_m3storage[2]);
        _m3storage[2] = (float)(temp);
        temp = (double)_m3storage[7];
        _m3storage[7] = (float)((double)_m3storage[5]);
        _m3storage[5] = (float)(temp);
    }

    /// <summary>Returns the component wise absolute value of this.</summary>
    public Matrix3 Absolute()
    {
        var r = new Matrix3(default(Matrix3.CtorZero));
        float[] rStorage = r._m3storage;
        rStorage[0] = (float)(System.Math.Abs((double)_m3storage[0]));
        rStorage[1] = (float)(System.Math.Abs((double)_m3storage[1]));
        rStorage[2] = (float)(System.Math.Abs((double)_m3storage[2]));
        rStorage[3] = (float)(System.Math.Abs((double)_m3storage[3]));
        rStorage[4] = (float)(System.Math.Abs((double)_m3storage[4]));
        rStorage[5] = (float)(System.Math.Abs((double)_m3storage[5]));
        rStorage[6] = (float)(System.Math.Abs((double)_m3storage[6]));
        rStorage[7] = (float)(System.Math.Abs((double)_m3storage[7]));
        rStorage[8] = (float)(System.Math.Abs((double)_m3storage[8]));
        return r;
    }

    /// <summary>Returns the determinant of this matrix.</summary>
    public double Determinant()
    {
        double x = (double)_m3storage[0] * (((double)_m3storage[4] * (double)_m3storage[8]) - ((double)_m3storage[5] * (double)_m3storage[7]));
        double y = (double)_m3storage[1] * (((double)_m3storage[3] * (double)_m3storage[8]) - ((double)_m3storage[5] * (double)_m3storage[6]));
        double z = (double)_m3storage[2] * (((double)_m3storage[3] * (double)_m3storage[7]) - ((double)_m3storage[4] * (double)_m3storage[6]));
        return x - y + z;
    }

    /// <summary>Returns the dot product of row [i] and [v].</summary>
    public double DotRow(long i, Vector3 v)
    {
        float[] vStorage = v._v3storage;
        return (double)_m3storage[i] * (double)vStorage[0] + (double)_m3storage[3 + i] * (double)vStorage[1] + (double)_m3storage[6 + i] * (double)vStorage[2];
    }

    /// <summary>Returns the dot product of column [j] and [v].</summary>
    public double DotColumn(long j, Vector3 v)
    {
        float[] vStorage = v._v3storage;
        return (double)_m3storage[j * 3] * (double)vStorage[0] + (double)_m3storage[j * 3 + 1] * (double)vStorage[1] + (double)_m3storage[j * 3 + 2] * (double)vStorage[2];
    }

    /// <summary>
    /// Returns the trace of the matrix. The trace of a matrix is the sum of
    /// the diagonal entries.
    /// </summary>
    public double Trace()
    {
        double t = 0.0;
        t += (double)_m3storage[0];
        t += (double)_m3storage[4];
        t += (double)_m3storage[8];
        return t;
    }

    /// <summary>Returns infinity norm of the matrix. Used for numerical analysis.</summary>
    public double InfinityNorm()
    {
        double norm = 0.0;
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs((double)_m3storage[0]);
            rowNorm += System.Math.Abs((double)_m3storage[1]);
            rowNorm += System.Math.Abs((double)_m3storage[2]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs((double)_m3storage[3]);
            rowNorm += System.Math.Abs((double)_m3storage[4]);
            rowNorm += System.Math.Abs((double)_m3storage[5]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs((double)_m3storage[6]);
            rowNorm += System.Math.Abs((double)_m3storage[7]);
            rowNorm += System.Math.Abs((double)_m3storage[8]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        return norm;
    }

    /// <summary>Returns relative error between this and [correct]</summary>
    public double RelativeError(Matrix3 correct)
    {
        var diff = correct - this;
        double correctNorm = correct.InfinityNorm();
        double diffNorm = diff.InfinityNorm();
        return diffNorm / correctNorm;
    }

    /// <summary>Returns absolute error between this and [correct]</summary>
    public double AbsoluteError(Matrix3 correct)
    {
        double thisNorm = InfinityNorm();
        double correctNorm = correct.InfinityNorm();
        double diffNorm = System.Math.Abs((thisNorm - correctNorm));
        return diffNorm;
    }

    /// <summary>Invert the matrix. Returns the determinant.</summary>
    public double Invert()
    {
        return CopyInverse(this);
    }

    /// <summary>Set this matrix to be the inverse of [arg]</summary>
    public double CopyInverse(Matrix3 arg)
    {
        double det = arg.Determinant();
        if (det == 0.0)
        {
            SetFrom(arg);
            return 0.0;
        }
        double invDet = 1.0 / det;
        float[] argStorage = arg._m3storage;
        double ix = invDet * ((double)argStorage[4] * (double)argStorage[8] - (double)argStorage[5] * (double)argStorage[7]);
        double iy = invDet * ((double)argStorage[2] * (double)argStorage[7] - (double)argStorage[1] * (double)argStorage[8]);
        double iz = invDet * ((double)argStorage[1] * (double)argStorage[5] - (double)argStorage[2] * (double)argStorage[4]);
        double jx = invDet * ((double)argStorage[5] * (double)argStorage[6] - (double)argStorage[3] * (double)argStorage[8]);
        double jy = invDet * ((double)argStorage[0] * (double)argStorage[8] - (double)argStorage[2] * (double)argStorage[6]);
        double jz = invDet * ((double)argStorage[2] * (double)argStorage[3] - (double)argStorage[0] * (double)argStorage[5]);
        double kx = invDet * ((double)argStorage[3] * (double)argStorage[7] - (double)argStorage[4] * (double)argStorage[6]);
        double ky = invDet * ((double)argStorage[1] * (double)argStorage[6] - (double)argStorage[0] * (double)argStorage[7]);
        double kz = invDet * ((double)argStorage[0] * (double)argStorage[4] - (double)argStorage[1] * (double)argStorage[3]);
        _m3storage[0] = (float)(ix);
        _m3storage[1] = (float)(iy);
        _m3storage[2] = (float)(iz);
        _m3storage[3] = (float)(jx);
        _m3storage[4] = (float)(jy);
        _m3storage[5] = (float)(jz);
        _m3storage[6] = (float)(kx);
        _m3storage[7] = (float)(ky);
        _m3storage[8] = (float)(kz);
        return det;
    }

    /// <summary>Set this matrix to be the normal matrix of [arg].</summary>
    public void CopyNormalMatrix(Matrix4 arg)
    {
        CopyInverse(arg.GetRotation());
        Transpose();
    }

    /// <summary>Turns the matrix into a rotation of [radians] around X</summary>
    public void SetRotationX(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        _m3storage[0] = (float)(1.0);
        _m3storage[1] = (float)(0.0);
        _m3storage[2] = (float)(0.0);
        _m3storage[3] = (float)(0.0);
        _m3storage[4] = (float)(c);
        _m3storage[5] = (float)(s);
        _m3storage[6] = (float)(0.0);
        _m3storage[7] = (float)(-s);
        _m3storage[8] = (float)(c);
    }

    /// <summary>Turns the matrix into a rotation of [radians] around Y</summary>
    public void SetRotationY(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        _m3storage[0] = (float)(c);
        _m3storage[1] = (float)(0.0);
        _m3storage[2] = (float)(-s);
        _m3storage[3] = (float)(0.0);
        _m3storage[4] = (float)(1.0);
        _m3storage[5] = (float)(0.0);
        _m3storage[6] = (float)(s);
        _m3storage[7] = (float)(0.0);
        _m3storage[8] = (float)(c);
    }

    /// <summary>Turns the matrix into a rotation of [radians] around Z</summary>
    public void SetRotationZ(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        _m3storage[0] = (float)(c);
        _m3storage[1] = (float)(s);
        _m3storage[2] = (float)(0.0);
        _m3storage[3] = (float)(-s);
        _m3storage[4] = (float)(c);
        _m3storage[5] = (float)(0.0);
        _m3storage[6] = (float)(0.0);
        _m3storage[7] = (float)(0.0);
        _m3storage[8] = (float)(1.0);
    }

    /// <summary>Converts into Adjugate matrix and scales by [scale]</summary>
    public void ScaleAdjoint(double scale)
    {
        double m00 = (double)_m3storage[0];
        double m01 = (double)_m3storage[3];
        double m02 = (double)_m3storage[6];
        double m10 = (double)_m3storage[1];
        double m11 = (double)_m3storage[4];
        double m12 = (double)_m3storage[7];
        double m20 = (double)_m3storage[2];
        double m21 = (double)_m3storage[5];
        double m22 = (double)_m3storage[8];
        _m3storage[0] = (float)((m11 * m22 - m12 * m21) * scale);
        _m3storage[1] = (float)((m12 * m20 - m10 * m22) * scale);
        _m3storage[2] = (float)((m10 * m21 - m11 * m20) * scale);
        _m3storage[3] = (float)((m02 * m21 - m01 * m22) * scale);
        _m3storage[4] = (float)((m00 * m22 - m02 * m20) * scale);
        _m3storage[5] = (float)((m01 * m20 - m00 * m21) * scale);
        _m3storage[6] = (float)((m01 * m12 - m02 * m11) * scale);
        _m3storage[7] = (float)((m02 * m10 - m00 * m12) * scale);
        _m3storage[8] = (float)((m00 * m11 - m01 * m10) * scale);
    }

    /// <summary>
    /// Rotates [arg] by the absolute rotation of this
    /// Returns [arg].
    /// Primarily used by AABB transformation code.
    /// </summary>
    public Vector3 AbsoluteRotate(Vector3 arg)
    {
        double m00 = System.Math.Abs((double)_m3storage[0]);
        double m01 = System.Math.Abs((double)_m3storage[3]);
        double m02 = System.Math.Abs((double)_m3storage[6]);
        double m10 = System.Math.Abs((double)_m3storage[1]);
        double m11 = System.Math.Abs((double)_m3storage[4]);
        double m12 = System.Math.Abs((double)_m3storage[7]);
        double m20 = System.Math.Abs((double)_m3storage[2]);
        double m21 = System.Math.Abs((double)_m3storage[5]);
        double m22 = System.Math.Abs((double)_m3storage[8]);
        float[] argStorage = arg._v3storage;
        double x = (double)argStorage[0];
        double y = (double)argStorage[1];
        double z = (double)argStorage[2];
        argStorage[0] = (float)(x * m00 + y * m01 + z * m02);
        argStorage[1] = (float)(x * m10 + y * m11 + z * m12);
        argStorage[2] = (float)(x * m20 + y * m21 + z * m22);
        return arg;
    }

    /// <summary>
    /// Rotates [arg] by the absolute rotation of this
    /// Returns [arg].
    /// Primarily used by AABB transformation code.
    /// </summary>
    public Vector2 AbsoluteRotate2(Vector2 arg)
    {
        double m00 = System.Math.Abs((double)_m3storage[0]);
        double m01 = System.Math.Abs((double)_m3storage[3]);
        double m10 = System.Math.Abs((double)_m3storage[1]);
        double m11 = System.Math.Abs((double)_m3storage[4]);
        float[] argStorage = arg._v2storage;
        double x = (double)argStorage[0];
        double y = (double)argStorage[1];
        argStorage[0] = (float)(x * m00 + y * m01);
        argStorage[1] = (float)(x * m10 + y * m11);
        return arg;
    }

    /// <summary>Transforms [arg] with this.</summary>
    public Vector2 Transform2(Vector2 arg)
    {
        float[] argStorage = arg._v2storage;
        double x_ = ((double)_m3storage[0] * (double)argStorage[0]) + ((double)_m3storage[3] * (double)argStorage[1]) + (double)_m3storage[6];
        double y_ = ((double)_m3storage[1] * (double)argStorage[0]) + ((double)_m3storage[4] * (double)argStorage[1]) + (double)_m3storage[7];
        argStorage[0] = (float)(x_);
        argStorage[1] = (float)(y_);
        return arg;
    }

    /// <summary>Scales this by [scale].</summary>
    public void Scale(double scale)
    {
        _m3storage[0] = (float)((double)_m3storage[0] * scale);
        _m3storage[1] = (float)((double)_m3storage[1] * scale);
        _m3storage[2] = (float)((double)_m3storage[2] * scale);
        _m3storage[3] = (float)((double)_m3storage[3] * scale);
        _m3storage[4] = (float)((double)_m3storage[4] * scale);
        _m3storage[5] = (float)((double)_m3storage[5] * scale);
        _m3storage[6] = (float)((double)_m3storage[6] * scale);
        _m3storage[7] = (float)((double)_m3storage[7] * scale);
        _m3storage[8] = (float)((double)_m3storage[8] * scale);
    }

    /// <summary>Create a copy of this and scale it by [scale].</summary>
    public Matrix3 Scaled(double scale)
    {
        var o16_ = Clone();
        o16_.Scale(scale);
        return o16_;
    }

    /// <summary>Add [o] to this.</summary>
    public void Add(Matrix3 o)
    {
        float[] oStorage = o._m3storage;
        _m3storage[0] = (float)((double)_m3storage[0] + (double)oStorage[0]);
        _m3storage[1] = (float)((double)_m3storage[1] + (double)oStorage[1]);
        _m3storage[2] = (float)((double)_m3storage[2] + (double)oStorage[2]);
        _m3storage[3] = (float)((double)_m3storage[3] + (double)oStorage[3]);
        _m3storage[4] = (float)((double)_m3storage[4] + (double)oStorage[4]);
        _m3storage[5] = (float)((double)_m3storage[5] + (double)oStorage[5]);
        _m3storage[6] = (float)((double)_m3storage[6] + (double)oStorage[6]);
        _m3storage[7] = (float)((double)_m3storage[7] + (double)oStorage[7]);
        _m3storage[8] = (float)((double)_m3storage[8] + (double)oStorage[8]);
    }

    /// <summary>Subtract [o] from this.</summary>
    public void Sub(Matrix3 o)
    {
        float[] oStorage = o._m3storage;
        _m3storage[0] = (float)((double)_m3storage[0] - (double)oStorage[0]);
        _m3storage[1] = (float)((double)_m3storage[1] - (double)oStorage[1]);
        _m3storage[2] = (float)((double)_m3storage[2] - (double)oStorage[2]);
        _m3storage[3] = (float)((double)_m3storage[3] - (double)oStorage[3]);
        _m3storage[4] = (float)((double)_m3storage[4] - (double)oStorage[4]);
        _m3storage[5] = (float)((double)_m3storage[5] - (double)oStorage[5]);
        _m3storage[6] = (float)((double)_m3storage[6] - (double)oStorage[6]);
        _m3storage[7] = (float)((double)_m3storage[7] - (double)oStorage[7]);
        _m3storage[8] = (float)((double)_m3storage[8] - (double)oStorage[8]);
    }

    /// <summary>Negate this.</summary>
    public void Negate()
    {
        _m3storage[0] = (float)(-(double)_m3storage[0]);
        _m3storage[1] = (float)(-(double)_m3storage[1]);
        _m3storage[2] = (float)(-(double)_m3storage[2]);
        _m3storage[3] = (float)(-(double)_m3storage[3]);
        _m3storage[4] = (float)(-(double)_m3storage[4]);
        _m3storage[5] = (float)(-(double)_m3storage[5]);
        _m3storage[6] = (float)(-(double)_m3storage[6]);
        _m3storage[7] = (float)(-(double)_m3storage[7]);
        _m3storage[8] = (float)(-(double)_m3storage[8]);
    }

    /// <summary>Multiply this by [arg].</summary>
    public void Multiply(Matrix3 arg)
    {
        double m00 = (double)_m3storage[0];
        double m01 = (double)_m3storage[3];
        double m02 = (double)_m3storage[6];
        double m10 = (double)_m3storage[1];
        double m11 = (double)_m3storage[4];
        double m12 = (double)_m3storage[7];
        double m20 = (double)_m3storage[2];
        double m21 = (double)_m3storage[5];
        double m22 = (double)_m3storage[8];
        float[] argStorage = arg._m3storage;
        double n00 = (double)argStorage[0];
        double n01 = (double)argStorage[3];
        double n02 = (double)argStorage[6];
        double n10 = (double)argStorage[1];
        double n11 = (double)argStorage[4];
        double n12 = (double)argStorage[7];
        double n20 = (double)argStorage[2];
        double n21 = (double)argStorage[5];
        double n22 = (double)argStorage[8];
        _m3storage[0] = (float)((m00 * n00) + (m01 * n10) + (m02 * n20));
        _m3storage[3] = (float)((m00 * n01) + (m01 * n11) + (m02 * n21));
        _m3storage[6] = (float)((m00 * n02) + (m01 * n12) + (m02 * n22));
        _m3storage[1] = (float)((m10 * n00) + (m11 * n10) + (m12 * n20));
        _m3storage[4] = (float)((m10 * n01) + (m11 * n11) + (m12 * n21));
        _m3storage[7] = (float)((m10 * n02) + (m11 * n12) + (m12 * n22));
        _m3storage[2] = (float)((m20 * n00) + (m21 * n10) + (m22 * n20));
        _m3storage[5] = (float)((m20 * n01) + (m21 * n11) + (m22 * n21));
        _m3storage[8] = (float)((m20 * n02) + (m21 * n12) + (m22 * n22));
    }

    /// <summary>Create a copy of this and multiply it by [arg].</summary>
    public Matrix3 Multiplied(Matrix3 arg)
    {
        var o17_ = Clone();
        o17_.Multiply(arg);
        return o17_;
    }

    public void TransposeMultiply(Matrix3 arg)
    {
        double m00 = (double)_m3storage[0];
        double m01 = (double)_m3storage[1];
        double m02 = (double)_m3storage[2];
        double m10 = (double)_m3storage[3];
        double m11 = (double)_m3storage[4];
        double m12 = (double)_m3storage[5];
        double m20 = (double)_m3storage[6];
        double m21 = (double)_m3storage[7];
        double m22 = (double)_m3storage[8];
        float[] argStorage = arg._m3storage;
        _m3storage[0] = (float)((m00 * (double)argStorage[0]) + (m01 * (double)argStorage[1]) + (m02 * (double)argStorage[2]));
        _m3storage[3] = (float)((m00 * (double)argStorage[3]) + (m01 * (double)argStorage[4]) + (m02 * (double)argStorage[5]));
        _m3storage[6] = (float)((m00 * (double)argStorage[6]) + (m01 * (double)argStorage[7]) + (m02 * (double)argStorage[8]));
        _m3storage[1] = (float)((m10 * (double)argStorage[0]) + (m11 * (double)argStorage[1]) + (m12 * (double)argStorage[2]));
        _m3storage[4] = (float)((m10 * (double)argStorage[3]) + (m11 * (double)argStorage[4]) + (m12 * (double)argStorage[5]));
        _m3storage[7] = (float)((m10 * (double)argStorage[6]) + (m11 * (double)argStorage[7]) + (m12 * (double)argStorage[8]));
        _m3storage[2] = (float)((m20 * (double)argStorage[0]) + (m21 * (double)argStorage[1]) + (m22 * (double)argStorage[2]));
        _m3storage[5] = (float)((m20 * (double)argStorage[3]) + (m21 * (double)argStorage[4]) + (m22 * (double)argStorage[5]));
        _m3storage[8] = (float)((m20 * (double)argStorage[6]) + (m21 * (double)argStorage[7]) + (m22 * (double)argStorage[8]));
    }

    public void MultiplyTranspose(Matrix3 arg)
    {
        double m00 = (double)_m3storage[0];
        double m01 = (double)_m3storage[3];
        double m02 = (double)_m3storage[6];
        double m10 = (double)_m3storage[1];
        double m11 = (double)_m3storage[4];
        double m12 = (double)_m3storage[7];
        double m20 = (double)_m3storage[2];
        double m21 = (double)_m3storage[5];
        double m22 = (double)_m3storage[8];
        float[] argStorage = arg._m3storage;
        _m3storage[0] = (float)((m00 * (double)argStorage[0]) + (m01 * (double)argStorage[3]) + (m02 * (double)argStorage[6]));
        _m3storage[3] = (float)((m00 * (double)argStorage[1]) + (m01 * (double)argStorage[4]) + (m02 * (double)argStorage[7]));
        _m3storage[6] = (float)((m00 * (double)argStorage[2]) + (m01 * (double)argStorage[5]) + (m02 * (double)argStorage[8]));
        _m3storage[1] = (float)((m10 * (double)argStorage[0]) + (m11 * (double)argStorage[3]) + (m12 * (double)argStorage[6]));
        _m3storage[4] = (float)((m10 * (double)argStorage[1]) + (m11 * (double)argStorage[4]) + (m12 * (double)argStorage[7]));
        _m3storage[7] = (float)((m10 * (double)argStorage[2]) + (m11 * (double)argStorage[5]) + (m12 * (double)argStorage[8]));
        _m3storage[2] = (float)((m20 * (double)argStorage[0]) + (m21 * (double)argStorage[3]) + (m22 * (double)argStorage[6]));
        _m3storage[5] = (float)((m20 * (double)argStorage[1]) + (m21 * (double)argStorage[4]) + (m22 * (double)argStorage[7]));
        _m3storage[8] = (float)((m20 * (double)argStorage[2]) + (m21 * (double)argStorage[5]) + (m22 * (double)argStorage[8]));
    }

    /// <summary>
    /// Transform [arg] of type [Vector3] using the transformation defined by
    /// this.
    /// </summary>
    public Vector3 Transform(Vector3 arg)
    {
        float[] argStorage = arg._v3storage;
        double x_ = ((double)_m3storage[0] * (double)argStorage[0]) + ((double)_m3storage[3] * (double)argStorage[1]) + ((double)_m3storage[6] * (double)argStorage[2]);
        double y_ = ((double)_m3storage[1] * (double)argStorage[0]) + ((double)_m3storage[4] * (double)argStorage[1]) + ((double)_m3storage[7] * (double)argStorage[2]);
        double z_ = ((double)_m3storage[2] * (double)argStorage[0]) + ((double)_m3storage[5] * (double)argStorage[1]) + ((double)_m3storage[8] * (double)argStorage[2]);
        var o18_ = arg;
        o18_.X = x_;
        o18_.Y = y_;
        o18_.Z = z_;
        return arg;
    }

    /// <summary>
    /// Transform a copy of [arg] of type [Vector3] using the transformation
    /// defined by this. If a [out] parameter is supplied, the copy is stored in
    /// [out].
    /// </summary>
    public Vector3 Transformed(Vector3 arg, Vector3 @out = null)
    {
        if (@out is null)
        {
            @out = Vector3.Copy(arg);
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
        array[i + 8] = (double)_m3storage[8];
        array[i + 7] = (double)_m3storage[7];
        array[i + 6] = (double)_m3storage[6];
        array[i + 5] = (double)_m3storage[5];
        array[i + 4] = (double)_m3storage[4];
        array[i + 3] = (double)_m3storage[3];
        array[i + 2] = (double)_m3storage[2];
        array[i + 1] = (double)_m3storage[1];
        array[i + 0] = (double)_m3storage[0];
    }

    /// <summary>Copies elements from [array] into this starting at [offset].</summary>
    public void CopyFromArray(DartList<double> array, long offset = 0)
    {
        long i = offset;
        _m3storage[8] = (float)(array[i + 8]);
        _m3storage[7] = (float)(array[i + 7]);
        _m3storage[6] = (float)(array[i + 6]);
        _m3storage[5] = (float)(array[i + 5]);
        _m3storage[4] = (float)(array[i + 4]);
        _m3storage[3] = (float)(array[i + 3]);
        _m3storage[2] = (float)(array[i + 2]);
        _m3storage[1] = (float)(array[i + 1]);
        _m3storage[0] = (float)(array[i + 0]);
    }

    /// <summary>Multiply this to each set of xyz values in [array] starting at [offset].</summary>
    public DartList<double> ApplyToVector3Array(DartList<double> array, long offset = 0)
    {
        for (long i = 0, j = offset; i < array.Length; i += 3L, j += 3L)
        {
            var v = Vector3.Array(array, j);
            v.ApplyMatrix3(this);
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
            double x = (double)_m3storage[0];
            double y = (double)_m3storage[1];
            double z = (double)_m3storage[2];
            return Vector3.Create(x, y, z);
        }
    }

    public Vector3 Up
    {
        get
        {
            double x = (double)_m3storage[3];
            double y = (double)_m3storage[4];
            double z = (double)_m3storage[5];
            return Vector3.Create(x, y, z);
        }
    }

    public Vector3 Forward
    {
        get
        {
            double x = (double)_m3storage[6];
            double y = (double)_m3storage[7];
            double z = (double)_m3storage[8];
            return Vector3.Create(x, y, z);
        }
    }

    /// <summary>Is this the identity matrix?</summary>
    public bool IsIdentity()
    {
        return ((double)_m3storage[0] == 1.0) && ((double)_m3storage[1] == 0.0) && ((double)_m3storage[2] == 0.0) && ((double)_m3storage[3] == 0.0) && ((double)_m3storage[4] == 1.0) && ((double)_m3storage[5] == 0.0) && ((double)_m3storage[6] == 0.0) && ((double)_m3storage[7] == 0.0) && ((double)_m3storage[8] == 1.0);
    }

    /// <summary>Is this the zero matrix?</summary>
    public bool IsZero()
    {
        return ((double)_m3storage[0] == 0.0) && ((double)_m3storage[1] == 0.0) && ((double)_m3storage[2] == 0.0) && ((double)_m3storage[3] == 0.0) && ((double)_m3storage[4] == 0.0) && ((double)_m3storage[5] == 0.0) && ((double)_m3storage[6] == 0.0) && ((double)_m3storage[7] == 0.0) && ((double)_m3storage[8] == 0.0);
    }

    /// <summary>Access the element of the matrix at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return (double)_m3storage[i];
        }
        set
        {
            _m3storage[i] = (float)(@value);
        }
    }

    public static bool operator ==(Matrix3 a, Matrix3 b) => D.Eq(a, b);
    public static bool operator !=(Matrix3 a, Matrix3 b) => !D.Eq(a, b);
}
