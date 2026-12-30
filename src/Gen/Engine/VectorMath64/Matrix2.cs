// Traducido de src/vector_math_64/matrix2.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>
/// 2D Matrix.
/// Values are stored in column major order.
/// </summary>
public partial class Matrix2OfMatrix2
{
    public readonly double[] _m2storage;

    /// <summary>Zero matrix.</summary>
    public struct CtorZero { }
    public Matrix2OfMatrix2(CtorZero _)
    {
        this._m2storage = new double[4L];
    }

    /// <summary>New matrix with specified values.</summary>
    public static Matrix2OfMatrix2 Create(double arg0, double arg1, double arg2, double arg3)
    {
        var o1_ = new Matrix2OfMatrix2(default(Matrix2OfMatrix2.CtorZero));
        o1_.SetValues(arg0, arg1, arg2, arg3);
        return o1_;
    }

    /// <summary>New matrix from [values].</summary>
    public static Matrix2OfMatrix2 FromList(DartList<double> values)
    {
        var o2_ = new Matrix2OfMatrix2(default(Matrix2OfMatrix2.CtorZero));
        o2_.SetValues(values[0], values[1], values[2], values[3]);
        return o2_;
    }

    /// <summary>Identity matrix.</summary>
    public static Matrix2OfMatrix2 Identity()
    {
        var o3_ = new Matrix2OfMatrix2(default(Matrix2OfMatrix2.CtorZero));
        o3_._m2storage[0] = 1.0;
        o3_._m2storage[3] = 1.0;
        return o3_;
    }

    /// <summary>Copies values from [other].</summary>
    public static Matrix2OfMatrix2 Copy(Matrix2OfMatrix2 other)
    {
        var o4_ = new Matrix2OfMatrix2(default(Matrix2OfMatrix2.CtorZero));
        o4_.SetFrom(other);
        return o4_;
    }

    /// <summary>Matrix with values from column arguments.</summary>
    public static Matrix2OfMatrix2 Columns(Vector2OfVector2 arg0, Vector2OfVector2 arg1)
    {
        var o5_ = new Matrix2OfMatrix2(default(Matrix2OfMatrix2.CtorZero));
        o5_.SetColumns(arg0, arg1);
        return o5_;
    }

    /// <summary>Outer product of [u] and [v].</summary>
    public static Matrix2OfMatrix2 Outer(Vector2OfVector2 u, Vector2OfVector2 v)
    {
        var o6_ = new Matrix2OfMatrix2(default(Matrix2OfMatrix2.CtorZero));
        o6_.SetOuter(u, v);
        return o6_;
    }

    /// <summary>Rotation of [radians].</summary>
    public static Matrix2OfMatrix2 Rotation(double radians)
    {
        var o7_ = new Matrix2OfMatrix2(default(Matrix2OfMatrix2.CtorZero));
        o7_.SetRotation(radians);
        return o7_;
    }

    /// <summary>The components of the matrix.</summary>
    public double[] Storage
    {
        get => _m2storage;
    }

    /// <summary>Solve [A] * [x] = [b].</summary>
    public static void Solve(Matrix2OfMatrix2 A, Vector2OfVector2 x, Vector2OfVector2 b)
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
        return _m2storage[Index(row, col)];
    }

    /// <summary>Set value at [row], [col] to be [v].</summary>
    public void SetEntry(long row, long col, double v)
    {
        _m2storage[Index(row, col)] = v;
    }

    /// <summary>Sets the matrix with specified values.</summary>
    public void SetValues(double arg0, double arg1, double arg2, double arg3)
    {
        _m2storage[3] = arg3;
        _m2storage[2] = arg2;
        _m2storage[1] = arg1;
        _m2storage[0] = arg0;
    }

    /// <summary>Sets the entire matrix to the column values.</summary>
    public void SetColumns(Vector2OfVector2 arg0, Vector2OfVector2 arg1)
    {
        double[] arg0Storage = arg0._v2storage;
        double[] arg1Storage = arg1._v2storage;
        _m2storage[0] = arg0Storage[0];
        _m2storage[1] = arg0Storage[1];
        _m2storage[2] = arg1Storage[0];
        _m2storage[3] = arg1Storage[1];
    }

    /// <summary>Sets the entire matrix to the matrix in [arg].</summary>
    public void SetFrom(Matrix2OfMatrix2 arg)
    {
        double[] argStorage = arg._m2storage;
        _m2storage[3] = argStorage[3];
        _m2storage[2] = argStorage[2];
        _m2storage[1] = argStorage[1];
        _m2storage[0] = argStorage[0];
    }

    /// <summary>Set this to the outer product of [u] and [v].</summary>
    public void SetOuter(Vector2OfVector2 u, Vector2OfVector2 v)
    {
        double[] uStorage = u._v2storage;
        double[] vStorage = v._v2storage;
        _m2storage[0] = uStorage[0] * vStorage[0];
        _m2storage[1] = uStorage[0] * vStorage[1];
        _m2storage[2] = uStorage[1] * vStorage[0];
        _m2storage[3] = uStorage[1] * vStorage[1];
    }

    /// <summary>Sets the diagonal to [arg].</summary>
    public void SplatDiagonal(double arg)
    {
        _m2storage[0] = arg;
        _m2storage[3] = arg;
    }

    /// <summary>Sets the diagonal of the matrix to be [arg].</summary>
    public void SetDiagonal(Vector2OfVector2 arg)
    {
        double[] argStorage = arg._v2storage;
        _m2storage[0] = argStorage[0];
        _m2storage[3] = argStorage[1];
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
        return (other is Matrix2OfMatrix2) && (_m2storage[0] == ((Matrix2OfMatrix2)other)._m2storage[0]) && (_m2storage[1] == ((Matrix2OfMatrix2)other)._m2storage[1]) && (_m2storage[2] == ((Matrix2OfMatrix2)other)._m2storage[2]) && (_m2storage[3] == ((Matrix2OfMatrix2)other)._m2storage[3]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_m2storage));
    }

    /// <summary>Returns row 0</summary>
    public Vector2OfVector2 Row0
    {
        get => GetRow(0L);
        set
        {
            SetRow(0L, @value);
        }
    }

    /// <summary>Returns row 1</summary>
    public Vector2OfVector2 Row1
    {
        get => GetRow(1L);
        set
        {
            SetRow(1L, @value);
        }
    }

    /// <summary>Sets [row] of the matrix to values in [arg]</summary>
    public void SetRow(long row, Vector2OfVector2 arg)
    {
        double[] argStorage = arg._v2storage;
        _m2storage[Index(row, 0L)] = argStorage[0];
        _m2storage[Index(row, 1L)] = argStorage[1];
    }

    /// <summary>Gets the [row] of the matrix</summary>
    public Vector2OfVector2 GetRow(long row)
    {
        var r = new Vector2OfVector2(default(Vector2OfVector2.CtorZero));
        double[] rStorage = r._v2storage;
        rStorage[0] = _m2storage[Index(row, 0L)];
        rStorage[1] = _m2storage[Index(row, 1L)];
        return r;
    }

    /// <summary>Assigns the [column] of the matrix [arg]</summary>
    public void SetColumn(long column, Vector2OfVector2 arg)
    {
        double[] argStorage = arg._v2storage;
        long entry = column * 2;
        _m2storage[entry + 1] = argStorage[1];
        _m2storage[entry + 0] = argStorage[0];
    }

    /// <summary>Gets the [column] of the matrix</summary>
    public Vector2OfVector2 GetColumn(long column)
    {
        var r = new Vector2OfVector2(default(Vector2OfVector2.CtorZero));
        long entry = column * 2;
        double[] rStorage = r._v2storage;
        rStorage[1] = _m2storage[entry + 1];
        rStorage[0] = _m2storage[entry + 0];
        return r;
    }

    /// <summary>Create a copy of this.</summary>
    public Matrix2OfMatrix2 Clone()
    {
        return Matrix2OfMatrix2.Copy(this);
    }

    /// <summary>Copy this into [arg].</summary>
    public Matrix2OfMatrix2 CopyInto(Matrix2OfMatrix2 arg)
    {
        double[] argStorage = arg._m2storage;
        argStorage[0] = _m2storage[0];
        argStorage[1] = _m2storage[1];
        argStorage[2] = _m2storage[2];
        argStorage[3] = _m2storage[3];
        return arg;
    }

    /// <summary>Returns a new vector or matrix by multiplying this with [arg].</summary>
    public static object operator *(Matrix2OfMatrix2 a, object b) => a.OpMultiply(b);
    public object OpMultiply(object arg)
    {
        object result = default;
        if (arg is double)
        {
            result = Scaled(((double)arg));
        }
        else if (arg is Vector2OfVector2)
        {
            result = Transformed(((Vector2OfVector2)arg));
        }
        else if (arg is Matrix2OfMatrix2)
        {
            result = Multiplied(((Matrix2OfMatrix2)arg));
        }
        else
        {
            throw new DartArgumentError(arg);
        }
        return result;
    }

    /// <summary>Returns new matrix after component wise this + [arg]</summary>
    public static Matrix2OfMatrix2 operator +(Matrix2OfMatrix2 a, Matrix2OfMatrix2 b) => a.OpAdd(b);
    public Matrix2OfMatrix2 OpAdd(Matrix2OfMatrix2 arg)
    {
        var o9_ = Clone();
        o9_.Add(arg);
        return o9_;
    }

    /// <summary>Returns new matrix after component wise this - [arg]</summary>
    public static Matrix2OfMatrix2 operator -(Matrix2OfMatrix2 a, Matrix2OfMatrix2 b) => a.OpSubtract(b);
    public Matrix2OfMatrix2 OpSubtract(Matrix2OfMatrix2 arg)
    {
        var o10_ = Clone();
        o10_.Sub(arg);
        return o10_;
    }

    /// <summary>Returns new matrix -this</summary>
    public static Matrix2OfMatrix2 operator -(Matrix2OfMatrix2 a) => a.OpNegate();
    public Matrix2OfMatrix2 OpNegate()
    {
        var o11_ = Clone();
        o11_.Negate();
        return o11_;
    }

    /// <summary>Zeros this.</summary>
    public void SetZero()
    {
        _m2storage[0] = 0.0;
        _m2storage[1] = 0.0;
        _m2storage[2] = 0.0;
        _m2storage[3] = 0.0;
    }

    /// <summary>Makes this into the identity matrix.</summary>
    public void SetIdentity()
    {
        _m2storage[0] = 1.0;
        _m2storage[1] = 0.0;
        _m2storage[2] = 0.0;
        _m2storage[3] = 1.0;
    }

    /// <summary>Returns the tranpose of this.</summary>
    public Matrix2OfMatrix2 Transposed()
    {
        var o12_ = Clone();
        o12_.Transpose();
        return o12_;
    }

    /// <summary>Transposes this matrix in place.</summary>
    public void Transpose()
    {
        double temp = _m2storage[2];
        _m2storage[2] = _m2storage[1];
        _m2storage[1] = temp;
    }

    /// <summary>Returns the component wise absolute value of this.</summary>
    public Matrix2OfMatrix2 Absolute()
    {
        var r = new Matrix2OfMatrix2(default(Matrix2OfMatrix2.CtorZero));
        double[] rStorage = r._m2storage;
        rStorage[0] = System.Math.Abs(_m2storage[0]);
        rStorage[1] = System.Math.Abs(_m2storage[1]);
        rStorage[2] = System.Math.Abs(_m2storage[2]);
        rStorage[3] = System.Math.Abs(_m2storage[3]);
        return r;
    }

    /// <summary>Returns the determinant of this matrix.</summary>
    public double Determinant()
    {
        return (_m2storage[0] * _m2storage[3]) - (_m2storage[1] * _m2storage[2]);
    }

    /// <summary>Returns the dot product of row [i] and [v].</summary>
    public double DotRow(long i, Vector2OfVector2 v)
    {
        double[] vStorage = v._v2storage;
        return _m2storage[i] * vStorage[0] + _m2storage[2 + i] * vStorage[1];
    }

    /// <summary>Returns the dot product of column [j] and [v].</summary>
    public double DotColumn(long j, Vector2OfVector2 v)
    {
        double[] vStorage = v._v2storage;
        return _m2storage[j * 2] * vStorage[0] + _m2storage[(j * 2) + 1] * vStorage[1];
    }

    /// <summary>Trace of the matrix.</summary>
    public double Trace()
    {
        double t = 0.0;
        t += _m2storage[0];
        t += _m2storage[3];
        return t;
    }

    /// <summary>Returns infinity norm of the matrix. Used for numerical analysis.</summary>
    public double InfinityNorm()
    {
        double norm = 0.0;
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs(_m2storage[0]);
            rowNorm += System.Math.Abs(_m2storage[1]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        {
            double rowNorm = 0.0;
            rowNorm += System.Math.Abs(_m2storage[2]);
            rowNorm += System.Math.Abs(_m2storage[3]);
            norm = (rowNorm > norm) ? rowNorm : norm;
        }
        return norm;
    }

    /// <summary>Returns relative error between this and [correct]</summary>
    public double RelativeError(Matrix2OfMatrix2 correct)
    {
        var diff = correct - this;
        double correctNorm = correct.InfinityNorm();
        double diffNorm = diff.InfinityNorm();
        return diffNorm / correctNorm;
    }

    /// <summary>Returns absolute error between this and [correct]</summary>
    public double AbsoluteError(Matrix2OfMatrix2 correct)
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
        double temp = _m2storage[0];
        _m2storage[0] = _m2storage[3] * invDet;
        _m2storage[1] = (-_m2storage[1]) * invDet;
        _m2storage[2] = (-_m2storage[2]) * invDet;
        _m2storage[3] = temp * invDet;
        return det;
    }

    /// <summary>Set this matrix to be the inverse of [arg]</summary>
    public double CopyInverse(Matrix2OfMatrix2 arg)
    {
        double det = arg.Determinant();
        if (det == 0.0)
        {
            SetFrom(arg);
            return 0.0;
        }
        double invDet = 1.0 / det;
        double[] argStorage = arg._m2storage;
        _m2storage[0] = argStorage[3] * invDet;
        _m2storage[1] = (-argStorage[1]) * invDet;
        _m2storage[2] = (-argStorage[2]) * invDet;
        _m2storage[3] = argStorage[0] * invDet;
        return det;
    }

    /// <summary>Turns the matrix into a rotation of [radians]</summary>
    public void SetRotation(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        _m2storage[0] = c;
        _m2storage[1] = s;
        _m2storage[2] = -s;
        _m2storage[3] = c;
    }

    /// <summary>Converts into Adjugate matrix and scales by [scale]</summary>
    public void ScaleAdjoint(double scale)
    {
        double temp = _m2storage[0];
        _m2storage[0] = _m2storage[3] * scale;
        _m2storage[2] = (-_m2storage[2]) * scale;
        _m2storage[1] = (-_m2storage[1]) * scale;
        _m2storage[3] = temp * scale;
    }

    /// <summary>Scale this by [scale].</summary>
    public void Scale(double scale)
    {
        _m2storage[0] = _m2storage[0] * scale;
        _m2storage[1] = _m2storage[1] * scale;
        _m2storage[2] = _m2storage[2] * scale;
        _m2storage[3] = _m2storage[3] * scale;
    }

    /// <summary>Create a copy of this scaled by [scale].</summary>
    public Matrix2OfMatrix2 Scaled(double scale)
    {
        var o13_ = Clone();
        o13_.Scale(scale);
        return o13_;
    }

    /// <summary>Add [o] to this.</summary>
    public void Add(Matrix2OfMatrix2 o)
    {
        double[] oStorage = o._m2storage;
        _m2storage[0] = _m2storage[0] + oStorage[0];
        _m2storage[1] = _m2storage[1] + oStorage[1];
        _m2storage[2] = _m2storage[2] + oStorage[2];
        _m2storage[3] = _m2storage[3] + oStorage[3];
    }

    /// <summary>Subtract [o] from this.</summary>
    public void Sub(Matrix2OfMatrix2 o)
    {
        double[] oStorage = o._m2storage;
        _m2storage[0] = _m2storage[0] - oStorage[0];
        _m2storage[1] = _m2storage[1] - oStorage[1];
        _m2storage[2] = _m2storage[2] - oStorage[2];
        _m2storage[3] = _m2storage[3] - oStorage[3];
    }

    /// <summary>Negate this.</summary>
    public void Negate()
    {
        _m2storage[0] = -_m2storage[0];
        _m2storage[1] = -_m2storage[1];
        _m2storage[2] = -_m2storage[2];
        _m2storage[3] = -_m2storage[3];
    }

    /// <summary>Multiply this with [arg] and store it in this.</summary>
    public void Multiply(Matrix2OfMatrix2 arg)
    {
        double m00 = _m2storage[0];
        double m01 = _m2storage[2];
        double m10 = _m2storage[1];
        double m11 = _m2storage[3];
        double[] argStorage = arg._m2storage;
        double n00 = argStorage[0];
        double n01 = argStorage[2];
        double n10 = argStorage[1];
        double n11 = argStorage[3];
        _m2storage[0] = (m00 * n00) + (m01 * n10);
        _m2storage[2] = (m00 * n01) + (m01 * n11);
        _m2storage[1] = (m10 * n00) + (m11 * n10);
        _m2storage[3] = (m10 * n01) + (m11 * n11);
    }

    /// <summary>Multiply this with [arg] and return the product.</summary>
    public Matrix2OfMatrix2 Multiplied(Matrix2OfMatrix2 arg)
    {
        var o14_ = Clone();
        o14_.Multiply(arg);
        return o14_;
    }

    /// <summary>Multiply a transposed this with [arg].</summary>
    public void TransposeMultiply(Matrix2OfMatrix2 arg)
    {
        double m00 = _m2storage[0];
        double m01 = _m2storage[1];
        double m10 = _m2storage[2];
        double m11 = _m2storage[3];
        double[] argStorage = arg._m2storage;
        _m2storage[0] = (m00 * argStorage[0]) + (m01 * argStorage[1]);
        _m2storage[2] = (m00 * argStorage[2]) + (m01 * argStorage[3]);
        _m2storage[1] = (m10 * argStorage[0]) + (m11 * argStorage[1]);
        _m2storage[3] = (m10 * argStorage[2]) + (m11 * argStorage[3]);
    }

    /// <summary>Multiply this with a transposed [arg].</summary>
    public void MultiplyTranspose(Matrix2OfMatrix2 arg)
    {
        double m00 = _m2storage[0];
        double m01 = _m2storage[2];
        double m10 = _m2storage[1];
        double m11 = _m2storage[3];
        double[] argStorage = arg._m2storage;
        _m2storage[0] = (m00 * argStorage[0]) + (m01 * argStorage[2]);
        _m2storage[2] = (m00 * argStorage[1]) + (m01 * argStorage[3]);
        _m2storage[1] = (m10 * argStorage[0]) + (m11 * argStorage[2]);
        _m2storage[3] = (m10 * argStorage[1]) + (m11 * argStorage[3]);
    }

    /// <summary>
    /// Transform [arg] of type [Vector2] using the transformation defined by
    /// this.
    /// </summary>
    public Vector2OfVector2 Transform(Vector2OfVector2 arg)
    {
        double[] argStorage = arg._v2storage;
        double x = (_m2storage[0] * argStorage[0]) + (_m2storage[2] * argStorage[1]);
        double y = (_m2storage[1] * argStorage[0]) + (_m2storage[3] * argStorage[1]);
        argStorage[0] = x;
        argStorage[1] = y;
        return arg;
    }

    /// <summary>
    /// Transform a copy of [arg] of type [Vector2] using the transformation
    /// defined by this. If a [out] parameter is supplied, the copy is stored in
    /// [out].
    /// </summary>
    public Vector2OfVector2 Transformed(Vector2OfVector2 arg, Vector2OfVector2 @out = null)
    {
        if (@out is null)
        {
            @out = Vector2OfVector2.Copy(arg);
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
        array[i + 3] = _m2storage[3];
        array[i + 2] = _m2storage[2];
        array[i + 1] = _m2storage[1];
        array[i + 0] = _m2storage[0];
    }

    /// <summary>Copies elements from [array] into this starting at [offset].</summary>
    public void CopyFromArray(DartList<double> array, long offset = 0)
    {
        long i = offset;
        _m2storage[3] = array[i + 3];
        _m2storage[2] = array[i + 2];
        _m2storage[1] = array[i + 1];
        _m2storage[0] = array[i + 0];
    }

    /// <summary>Access the element of the matrix at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return _m2storage[i];
        }
        set
        {
            _m2storage[i] = @value;
        }
    }

    public static bool operator ==(Matrix2OfMatrix2 a, Matrix2OfMatrix2 b) => D.Eq(a, b);
    public static bool operator !=(Matrix2OfMatrix2 a, Matrix2OfMatrix2 b) => !D.Eq(a, b);
}
