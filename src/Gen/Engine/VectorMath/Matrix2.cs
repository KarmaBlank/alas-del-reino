// Traducido de src/vector_math/matrix2.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>
/// 2D Matrix.
/// Values are stored in column major order.
/// </summary>
public partial class Matrix2
{
    public readonly float[] _m2storage;

    /// <summary>Zero matrix.</summary>
    public struct CtorZero { }
    public Matrix2(CtorZero _)
    {
        this._m2storage = new float[4L];
    }

    /// <summary>New matrix with specified values.</summary>
    public static Matrix2 Create(double arg0, double arg1, double arg2, double arg3)
    {
        var o1_ = new Matrix2(default(Matrix2.CtorZero));
        o1_.SetValues(arg0, arg1, arg2, arg3);
        return o1_;
    }

    /// <summary>New matrix from [values].</summary>
    public static Matrix2 FromList(DartList<double> values)
    {
        var o2_ = new Matrix2(default(Matrix2.CtorZero));
        o2_.SetValues(values[0], values[1], values[2], values[3]);
        return o2_;
    }

    /// <summary>Identity matrix.</summary>
    public static Matrix2 Identity()
    {
        var o3_ = new Matrix2(default(Matrix2.CtorZero));
        o3_._m2storage[0] = (float)(1.0);
        o3_._m2storage[3] = (float)(1.0);
        return o3_;
    }

    /// <summary>Copies values from [other].</summary>
    public static Matrix2 Copy(Matrix2 other)
    {
        var o4_ = new Matrix2(default(Matrix2.CtorZero));
        o4_.SetFrom(other);
        return o4_;
    }

    /// <summary>Matrix with values from column arguments.</summary>
    public static Matrix2 Columns(Vector2 arg0, Vector2 arg1)
    {
        var o5_ = new Matrix2(default(Matrix2.CtorZero));
        o5_.SetColumns(arg0, arg1);
        return o5_;
    }

    /// <summary>Outer product of [u] and [v].</summary>
    public static Matrix2 Outer(Vector2 u, Vector2 v)
    {
        var o6_ = new Matrix2(default(Matrix2.CtorZero));
        o6_.SetOuter(u, v);
        return o6_;
    }

    /// <summary>Rotation of [radians].</summary>
    public static Matrix2 Rotation(double radians)
    {
        var o7_ = new Matrix2(default(Matrix2.CtorZero));
        o7_.SetRotation(radians);
        return o7_;
    }

    /// <summary>The components of the matrix.</summary>
    public float[] Storage
    {
        get => _m2storage;
    }

    /// <summary>Solve [A] * [x] = [b].</summary>
    public static void Solve(Matrix2 A, Vector2 x, Vector2 b)
    {
        double a11 = A.Entry(0L, 0L);
        double a12 = A.Entry(0L, 1L);
        double a21 = A.Entry(1L, 0L);
        double a22 = A.Entry(1L, 1L);
        double bx = b.X;
        double by = b.Y;
        double det = a11 * a22 - a12 * a21;
        if (det != 0.0)
        {
            det = 1.0 / det;
        }
        var o8_ = x;
        o8_.X = det * (a22 * bx - a12 * by);
        o8_.Y = det * (a11 * by - a21 * bx);
    }

    /// <summary>Return index in storage for [row], [col] value.</summary>
    public long Index(long row, long col)
    {
        return (col * 2) + row;
    }

    /// <summary>Value at [row], [col].</summary>
    public double Entry(long row, long col)
    {
        return (double)_m2storage[Index(row, col)];
    }

    /// <summary>Set value at [row], [col] to be [v].</summary>
    public void SetEntry(long row, long col, double v)
    {
        _m2storage[Index(row, col)] = (float)(v);
    }

    /// <summary>Sets the matrix with specified values.</summary>
    public void SetValues(double arg0, double arg1, double arg2, double arg3)
    {
        _m2storage[3] = (float)(arg3);
        _m2storage[2] = (float)(arg2);
        _m2storage[1] = (float)(arg1);
        _m2storage[0] = (float)(arg0);
    }

    /// <summary>Sets the entire matrix to the column values.</summary>
    public void SetColumns(Vector2 arg0, Vector2 arg1)
    {
        float[] arg0Storage = arg0._v2storage;
        float[] arg1Storage = arg1._v2storage;
        _m2storage[0] = (float)((double)arg0Storage[0]);
        _m2storage[1] = (float)((double)arg0Storage[1]);
        _m2storage[2] = (float)((double)arg1Storage[0]);
        _m2storage[3] = (float)((double)arg1Storage[1]);
    }

    /// <summary>Sets the entire matrix to the matrix in [arg].</summary>
    public void SetFrom(Matrix2 arg)
    {
        float[] argStorage = arg._m2storage;
        _m2storage[3] = (float)((double)argStorage[3]);
        _m2storage[2] = (float)((double)argStorage[2]);
        _m2storage[1] = (float)((double)argStorage[1]);
        _m2storage[0] = (float)((double)argStorage[0]);
    }

    /// <summary>Set this to the outer product of [u] and [v].</summary>
    public void SetOuter(Vector2 u, Vector2 v)
    {
        float[] uStorage = u._v2storage;
        float[] vStorage = v._v2storage;
        _m2storage[0] = (float)((double)uStorage[0] * (double)vStorage[0]);
        _m2storage[1] = (float)((double)uStorage[0] * (double)vStorage[1]);
        _m2storage[2] = (float)((double)uStorage[1] * (double)vStorage[0]);
        _m2storage[3] = (float)((double)uStorage[1] * (double)vStorage[1]);
    }

    /// <summary>Sets the diagonal to [arg].</summary>
    public void SplatDiagonal(double arg)
    {
        _m2storage[0] = (float)(arg);
        _m2storage[3] = (float)(arg);
    }

    /// <summary>Sets the diagonal of the matrix to be [arg].</summary>
    public void SetDiagonal(Vector2 arg)
    {
        float[] argStorage = arg._v2storage;
        _m2storage[0] = (float)((double)argStorage[0]);
        _m2storage[3] = (float)((double)argStorage[1]);
    }

    /// <summary>Returns a printable string</summary>
    public override string ToString()
    {
        return $"[0] {D.S(GetRow(0L))}\n[1] {D.S(GetRow(1L))}\n";
    }

    /// <summary>Dimension of the matrix.</summary>
    public long Dimension
    {
        get => 2;
    }

    /// <summary>Check if two matrices are the same.</summary>
    public override bool Equals(object other)
    {
        return (other is Matrix2) && ((double)_m2storage[0] == (double)((Matrix2)other)._m2storage[0]) && ((double)_m2storage[1] == (double)((Matrix2)other)._m2storage[1]) && ((double)_m2storage[2] == (double)((Matrix2)other)._m2storage[2]) && ((double)_m2storage[3] == (double)((Matrix2)other)._m2storage[3]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_m2storage));
    }

    /// <summary>Returns row 0</summary>
    public Vector2 Row0
    {
        get => GetRow(0L);
        set
        {
            SetRow(0L, @value);
        }
    }

    /// <summary>Returns row 1</summary>
    public Vector2 Row1
    {
        get => GetRow(1L);
        set
        {
            SetRow(1L, @value);
        }
    }

    /// <summary>Sets [row] of the matrix to values in [arg]</summary>
    public void SetRow(long row, Vector2 arg)
    {
        float[] argStorage = arg._v2storage;
        _m2storage[Index(row, 0L)] = (float)((double)argStorage[0]);
        _m2storage[Index(row, 1L)] = (float)((double)argStorage[1]);
    }

    /// <summary>Gets the [row] of the matrix</summary>
    public Vector2 GetRow(long row)
    {
        var r = new Vector2(default(Vector2.CtorZero));
        float[] rStorage = r._v2storage;
        rStorage[0] = (float)((double)_m2storage[Index(row, 0L)]);
        rStorage[1] = (float)((double)_m2storage[Index(row, 1L)]);
        return r;
    }

    /// <summary>Assigns the [column] of the matrix [arg]</summary>
    public void SetColumn(long column, Vector2 arg)
    {
        float[] argStorage = arg._v2storage;
        long entry = column * 2;
        _m2storage[entry + 1] = (float)((double)argStorage[1]);
        _m2storage[entry + 0] = (float)((double)argStorage[0]);
    }

    /// <summary>Gets the [column] of the matrix</summary>
    public Vector2 GetColumn(long column)
    {
        var r = new Vector2(default(Vector2.CtorZero));
        long entry = column * 2;
        float[] rStorage = r._v2storage;
        rStorage[1] = (float)((double)_m2storage[entry + 1]);
        rStorage[0] = (float)((double)_m2storage[entry + 0]);
        return r;
    }

    /// <summary>Create a copy of this.</summary>
    public Matrix2 Clone()
    {
        return Matrix2.Copy(this);
    }

    /// <summary>Copy this into [arg].</summary>
    public Matrix2 CopyInto(Matrix2 arg)
    {
        float[] argStorage = arg._m2storage;
        argStorage[0] = (float)((double)_m2storage[0]);
        argStorage[1] = (float)((double)_m2storage[1]);
        argStorage[2] = (float)((double)_m2storage[2]);
        argStorage[3] = (float)((double)_m2storage[3]);
        return arg;
    }

    /// <summary>Returns a new vector or matrix by multiplying this with [arg].</summary>
    public static object operator *(Matrix2 a, object b) => a.OpMultiply(b);
    public object OpMultiply(object arg)
    {
        object result = default;
        if (arg is double)
        {
            result = Scaled(((double)arg));
        }
        else if (arg is Vector2)
        {
            result = Transformed(((Vector2)arg));
        }
        else if (arg is Matrix2)
        {
            result = Multiplied(((Matrix2)arg));
        }
        else
        {
            throw new DartArgumentError(arg);
        }
        return result;
    }

    /// <summary>Returns new matrix after component wise this + [arg]</summary>
    public static Matrix2 operator +(Matrix2 a, Matrix2 b) => a.OpAdd(b);
    public Matrix2 OpAdd(Matrix2 arg)
    {
        var o9_ = Clone();
        o9_.Add(arg);
        return o9_;
    }

    /// <summary>Returns new matrix after component wise this - [arg]</summary>
    public static Matrix2 operator -(Matrix2 a, Matrix2 b) => a.OpSubtract(b);
    public Matrix2 OpSubtract(Matrix2 arg)
    {
        var o10_ = Clone();
        o10_.Sub(arg);
        return o10_;
    }

    /// <summary>Returns new matrix -this</summary>
    public static Matrix2 operator -(Matrix2 a) => a.OpNegate();
    public Matrix2 OpNegate()
    {
        var o11_ = Clone();
        o11_.Negate();
        return o11_;
    }

    /// <summary>Zeros this.</summary>
    public void SetZero()
    {
        _m2storage[0] = (float)(0.0);
        _m2storage[1] = (float)(0.0);
        _m2storage[2] = (float)(0.0);
        _m2storage[3] = (float)(0.0);
    }

    /// <summary>Makes this into the identity matrix.</summary>
    public void SetIdentity()
    {
        _m2storage[0] = (float)(1.0);
        _m2storage[1] = (float)(0.0);
        _m2storage[2] = (float)(0.0);
        _m2storage[3] = (float)(1.0);
    }

    /// <summary>Returns the tranpose of this.</summary>
    public Matrix2 Transposed()
    {
        var o12_ = Clone();
        o12_.Transpose();
        return o12_;
    }

    /// <summary>Transposes this matrix in place.</summary>
    public void Transpose()
    {
        double temp = (double)_m2storage[2];
        _m2storage[2] = (float)((double)_m2storage[1]);
        _m2storage[1] = (float)(temp);
    }

    /// <summary>Returns the component wise absolute value of this.</summary>
    public Matrix2 Absolute()
    {
        var r = new Matrix2(default(Matrix2.CtorZero));
        float[] rStorage = r._m2storage;
        rStorage[0] = (float)(System.Math.Abs((double)_m2storage[0]));
        rStorage[1] = (float)(System.Math.Abs((double)_m2storage[1]));
        rStorage[2] = (float)(System.Math.Abs((double)_m2storage[2]));
        rStorage[3] = (float)(System.Math.Abs((double)_m2storage[3]));
        return r;
    }

    /// <summary>Returns the determinant of this matrix.</summary>
    public double Determinant()
    {
        return ((double)_m2storage[0] * (double)_m2storage[3]) - ((double)_m2storage[1] * (double)_m2storage[2]);
    }

    /// <summary>Returns the dot product of row [i] and [v].</summary>
    public double DotRow(long i, Vector2 v)
    {
        float[] vStorage = v._v2storage;
        return (double)_m2storage[i] * (double)vStorage[0] + (double)_m2storage[2 + i] * (double)vStorage[1];
    }

    /// <summary>Returns the dot product of column [j] and [v].</summary>
    public double DotColumn(long j, Vector2 v)
    {
        float[] vStorage = v._v2storage;
        return (double)_m2storage[j * 2] * (double)vStorage[0] + (double)_m2storage[(j * 2) + 1] * (double)vStorage[1];
    }

    /// <summary>Trace of the matrix.</summary>
    public double Trace()
    {
        double t = 0.0;
        t += (double)_m2storage[0];
        t += (double)_m2storage[3];
        return t;
    }

    /// <summary>Returns infinity norm of the matrix. Used for numerical analysis.</summary>
    public double InfinityNorm()
    {
        double norm = 0.0;
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs((double)_m2storage[0]);
            rowNorm += System.Math.Abs((double)_m2storage[1]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs((double)_m2storage[2]);
            rowNorm += System.Math.Abs((double)_m2storage[3]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        return norm;
    }

    /// <summary>Returns relative error between this and [correct]</summary>
    public double RelativeError(Matrix2 correct)
    {
        var diff = correct - this;
        double correctNorm = correct.InfinityNorm();
        double diffNorm = diff.InfinityNorm();
        return diffNorm / correctNorm;
    }

    /// <summary>Returns absolute error between this and [correct]</summary>
    public double AbsoluteError(Matrix2 correct)
    {
        double thisNorm = InfinityNorm();
        double correctNorm = correct.InfinityNorm();
        double diffNorm = System.Math.Abs((thisNorm - correctNorm));
        return diffNorm;
    }

    /// <summary>Invert the matrix. Returns the determinant.</summary>
    public double Invert()
    {
        double det = Determinant();
        if (det == 0.0)
        {
            return 0.0;
        }
        double invDet = 1.0 / det;
        double temp = (double)_m2storage[0];
        _m2storage[0] = (float)((double)_m2storage[3] * invDet);
        _m2storage[1] = (float)((-(double)_m2storage[1]) * invDet);
        _m2storage[2] = (float)((-(double)_m2storage[2]) * invDet);
        _m2storage[3] = (float)(temp * invDet);
        return det;
    }

    /// <summary>Set this matrix to be the inverse of [arg]</summary>
    public double CopyInverse(Matrix2 arg)
    {
        double det = arg.Determinant();
        if (det == 0.0)
        {
            SetFrom(arg);
            return 0.0;
        }
        double invDet = 1.0 / det;
        float[] argStorage = arg._m2storage;
        _m2storage[0] = (float)((double)argStorage[3] * invDet);
        _m2storage[1] = (float)((-(double)argStorage[1]) * invDet);
        _m2storage[2] = (float)((-(double)argStorage[2]) * invDet);
        _m2storage[3] = (float)((double)argStorage[0] * invDet);
        return det;
    }

    /// <summary>Turns the matrix into a rotation of [radians]</summary>
    public void SetRotation(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        _m2storage[0] = (float)(c);
        _m2storage[1] = (float)(s);
        _m2storage[2] = (float)(-s);
        _m2storage[3] = (float)(c);
    }

    /// <summary>Converts into Adjugate matrix and scales by [scale]</summary>
    public void ScaleAdjoint(double scale)
    {
        double temp = (double)_m2storage[0];
        _m2storage[0] = (float)((double)_m2storage[3] * scale);
        _m2storage[2] = (float)((-(double)_m2storage[2]) * scale);
        _m2storage[1] = (float)((-(double)_m2storage[1]) * scale);
        _m2storage[3] = (float)(temp * scale);
    }

    /// <summary>Scale this by [scale].</summary>
    public void Scale(double scale)
    {
        _m2storage[0] = (float)((double)_m2storage[0] * scale);
        _m2storage[1] = (float)((double)_m2storage[1] * scale);
        _m2storage[2] = (float)((double)_m2storage[2] * scale);
        _m2storage[3] = (float)((double)_m2storage[3] * scale);
    }

    /// <summary>Create a copy of this scaled by [scale].</summary>
    public Matrix2 Scaled(double scale)
    {
        var o13_ = Clone();
        o13_.Scale(scale);
        return o13_;
    }

    /// <summary>Add [o] to this.</summary>
    public void Add(Matrix2 o)
    {
        float[] oStorage = o._m2storage;
        _m2storage[0] = (float)((double)_m2storage[0] + (double)oStorage[0]);
        _m2storage[1] = (float)((double)_m2storage[1] + (double)oStorage[1]);
        _m2storage[2] = (float)((double)_m2storage[2] + (double)oStorage[2]);
        _m2storage[3] = (float)((double)_m2storage[3] + (double)oStorage[3]);
    }

    /// <summary>Subtract [o] from this.</summary>
    public void Sub(Matrix2 o)
    {
        float[] oStorage = o._m2storage;
        _m2storage[0] = (float)((double)_m2storage[0] - (double)oStorage[0]);
        _m2storage[1] = (float)((double)_m2storage[1] - (double)oStorage[1]);
        _m2storage[2] = (float)((double)_m2storage[2] - (double)oStorage[2]);
        _m2storage[3] = (float)((double)_m2storage[3] - (double)oStorage[3]);
    }

    /// <summary>Negate this.</summary>
    public void Negate()
    {
        _m2storage[0] = (float)(-(double)_m2storage[0]);
        _m2storage[1] = (float)(-(double)_m2storage[1]);
        _m2storage[2] = (float)(-(double)_m2storage[2]);
        _m2storage[3] = (float)(-(double)_m2storage[3]);
    }

    /// <summary>Multiply this with [arg] and store it in this.</summary>
    public void Multiply(Matrix2 arg)
    {
        double m00 = (double)_m2storage[0];
        double m01 = (double)_m2storage[2];
        double m10 = (double)_m2storage[1];
        double m11 = (double)_m2storage[3];
        float[] argStorage = arg._m2storage;
        double n00 = (double)argStorage[0];
        double n01 = (double)argStorage[2];
        double n10 = (double)argStorage[1];
        double n11 = (double)argStorage[3];
        _m2storage[0] = (float)((m00 * n00) + (m01 * n10));
        _m2storage[2] = (float)((m00 * n01) + (m01 * n11));
        _m2storage[1] = (float)((m10 * n00) + (m11 * n10));
        _m2storage[3] = (float)((m10 * n01) + (m11 * n11));
    }

    /// <summary>Multiply this with [arg] and return the product.</summary>
    public Matrix2 Multiplied(Matrix2 arg)
    {
        var o14_ = Clone();
        o14_.Multiply(arg);
        return o14_;
    }

    /// <summary>Multiply a transposed this with [arg].</summary>
    public void TransposeMultiply(Matrix2 arg)
    {
        double m00 = (double)_m2storage[0];
        double m01 = (double)_m2storage[1];
        double m10 = (double)_m2storage[2];
        double m11 = (double)_m2storage[3];
        float[] argStorage = arg._m2storage;
        _m2storage[0] = (float)((m00 * (double)argStorage[0]) + (m01 * (double)argStorage[1]));
        _m2storage[2] = (float)((m00 * (double)argStorage[2]) + (m01 * (double)argStorage[3]));
        _m2storage[1] = (float)((m10 * (double)argStorage[0]) + (m11 * (double)argStorage[1]));
        _m2storage[3] = (float)((m10 * (double)argStorage[2]) + (m11 * (double)argStorage[3]));
    }

    /// <summary>Multiply this with a transposed [arg].</summary>
    public void MultiplyTranspose(Matrix2 arg)
    {
        double m00 = (double)_m2storage[0];
        double m01 = (double)_m2storage[2];
        double m10 = (double)_m2storage[1];
        double m11 = (double)_m2storage[3];
        float[] argStorage = arg._m2storage;
        _m2storage[0] = (float)((m00 * (double)argStorage[0]) + (m01 * (double)argStorage[2]));
        _m2storage[2] = (float)((m00 * (double)argStorage[1]) + (m01 * (double)argStorage[3]));
        _m2storage[1] = (float)((m10 * (double)argStorage[0]) + (m11 * (double)argStorage[2]));
        _m2storage[3] = (float)((m10 * (double)argStorage[1]) + (m11 * (double)argStorage[3]));
    }

    /// <summary>
    /// Transform [arg] of type [Vector2] using the transformation defined by
    /// this.
    /// </summary>
    public Vector2 Transform(Vector2 arg)
    {
        float[] argStorage = arg._v2storage;
        double x = ((double)_m2storage[0] * (double)argStorage[0]) + ((double)_m2storage[2] * (double)argStorage[1]);
        double y = ((double)_m2storage[1] * (double)argStorage[0]) + ((double)_m2storage[3] * (double)argStorage[1]);
        argStorage[0] = (float)(x);
        argStorage[1] = (float)(y);
        return arg;
    }

    /// <summary>
    /// Transform a copy of [arg] of type [Vector2] using the transformation
    /// defined by this. If a [out] parameter is supplied, the copy is stored in
    /// [out].
    /// </summary>
    public Vector2 Transformed(Vector2 arg, Vector2 @out = null)
    {
        if (@out is null)
        {
            @out = Vector2.Copy(arg);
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
        array[i + 3] = (double)_m2storage[3];
        array[i + 2] = (double)_m2storage[2];
        array[i + 1] = (double)_m2storage[1];
        array[i + 0] = (double)_m2storage[0];
    }

    /// <summary>Copies elements from [array] into this starting at [offset].</summary>
    public void CopyFromArray(DartList<double> array, long offset = 0)
    {
        long i = offset;
        _m2storage[3] = (float)(array[i + 3]);
        _m2storage[2] = (float)(array[i + 2]);
        _m2storage[1] = (float)(array[i + 1]);
        _m2storage[0] = (float)(array[i + 0]);
    }

    /// <summary>Access the element of the matrix at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return (double)_m2storage[i];
        }
        set
        {
            _m2storage[i] = (float)(@value);
        }
    }

    public static bool operator ==(Matrix2 a, Matrix2 b) => D.Eq(a, b);
    public static bool operator !=(Matrix2 a, Matrix2 b) => !D.Eq(a, b);
}
