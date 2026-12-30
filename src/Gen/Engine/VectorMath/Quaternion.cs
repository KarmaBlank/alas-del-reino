// Traducido de src/vector_math/quaternion.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>
/// Defines a [Quaternion] (a four-dimensional vector) for efficient rotation
/// calculations.
///
/// Quaternion are better for interpolating between rotations and avoid the
/// [gimbal lock](http://de.wikipedia.org/wiki/Gimbal_Lock) problem compared to
/// euler rotations.
/// </summary>
public partial class Quaternion
{
    public readonly float[] _qStorage;

    public struct CtorPrivate { }
    public Quaternion(CtorPrivate _)
    {
        this._qStorage = new float[4L];
    }

    /// <summary>Constructs a quaternion with given Float32List as [storage].</summary>
    public struct CtorFromFloat32List { }
    public Quaternion(CtorFromFloat32List _, float[] _qStorage)
    {
        this._qStorage = _qStorage;
    }

    /// <summary>
    /// Constructs a quaternion with a [storage] that views given [buffer]
    /// starting at [offset]. [offset] has to be multiple of
    /// [Float32List.bytesPerElement].
    /// </summary>
    public struct CtorFromBuffer { }
    public Quaternion(CtorFromBuffer _, DartBuffer buffer, long offset)
    {
        this._qStorage = DartTyped.Float32ListView(buffer, offset, 4L);
    }

    /// <summary>Constructs a quaternion using the raw values [x], [y], [z], and [w].</summary>
    public static Quaternion Create(double x, double y, double z, double w)
    {
        var o1_ = new Quaternion(default(Quaternion.CtorPrivate));
        o1_.SetValues(x, y, z, w);
        return o1_;
    }

    /// <summary>Constructs a quaternion from a rotation matrix [rotationMatrix].</summary>
    public static Quaternion FromRotation(Matrix3 rotationMatrix)
    {
        var o2_ = new Quaternion(default(Quaternion.CtorPrivate));
        o2_.SetFromRotation(rotationMatrix);
        return o2_;
    }

    /// <summary>Constructs a quaternion from a rotation of [angle] around [axis].</summary>
    public static Quaternion AxisAngle(Vector3 axis, double angle)
    {
        var o3_ = new Quaternion(default(Quaternion.CtorPrivate));
        o3_.SetAxisAngle(axis, angle);
        return o3_;
    }

    /// <summary>Constructs a quaternion to be the rotation that rotates vector [a] to [b].</summary>
    public static Quaternion FromTwoVectors(Vector3 a, Vector3 b)
    {
        var o4_ = new Quaternion(default(Quaternion.CtorPrivate));
        o4_.SetFromTwoVectors(a, b);
        return o4_;
    }

    /// <summary>Constructs a quaternion as a copy of [original].</summary>
    public static Quaternion Copy(Quaternion original)
    {
        var o5_ = new Quaternion(default(Quaternion.CtorPrivate));
        o5_.SetFrom(original);
        return o5_;
    }

    /// <summary>
    /// Constructs a quaternion with a random rotation. The random number
    /// generator [rn] is used to generate the random numbers for the rotation.
    /// </summary>
    public static Quaternion Random(DartRandom rn)
    {
        var o6_ = new Quaternion(default(Quaternion.CtorPrivate));
        o6_.SetRandom(rn);
        return o6_;
    }

    /// <summary>Constructs a quaternion set to the identity quaternion.</summary>
    public static Quaternion Identity()
    {
        var o7_ = new Quaternion(default(Quaternion.CtorPrivate));
        o7_._qStorage[3] = (float)(1.0);
        return o7_;
    }

    /// <summary>
    /// Constructs a quaternion from time derivative of [q] with angular
    /// velocity [omega].
    /// </summary>
    public static Quaternion Dq(Quaternion q, Vector3 omega)
    {
        var o8_ = new Quaternion(default(Quaternion.CtorPrivate));
        o8_.SetDQ(q, omega);
        return o8_;
    }

    /// <summary>Constructs a quaternion from [yaw], [pitch] and [roll].</summary>
    public static Quaternion Euler(double yaw, double pitch, double roll)
    {
        var o9_ = new Quaternion(default(Quaternion.CtorPrivate));
        o9_.SetEuler(yaw, pitch, roll);
        return o9_;
    }

    /// <summary>Access the internal [storage] of the quaternions components.</summary>
    public float[] Storage
    {
        get => _qStorage;
    }

    /// <summary>Access the [x] component of the quaternion.</summary>
    public double X
    {
        get => (double)_qStorage[0];
        set
        {
            _qStorage[0] = (float)(@value);
        }
    }

    /// <summary>Access the [y] component of the quaternion.</summary>
    public double Y
    {
        get => (double)_qStorage[1];
        set
        {
            _qStorage[1] = (float)(@value);
        }
    }

    /// <summary>Access the [z] component of the quaternion.</summary>
    public double Z
    {
        get => (double)_qStorage[2];
        set
        {
            _qStorage[2] = (float)(@value);
        }
    }

    /// <summary>Access the [w] component of the quaternion.</summary>
    public double W
    {
        get => (double)_qStorage[3];
        set
        {
            _qStorage[3] = (float)(@value);
        }
    }

    /// <summary>Returns a new copy of this.</summary>
    public Quaternion Clone()
    {
        return Quaternion.Copy(this);
    }

    /// <summary>Copy [source] into this.</summary>
    public void SetFrom(Quaternion source)
    {
        float[] sourceStorage = source._qStorage;
        _qStorage[0] = (float)((double)sourceStorage[0]);
        _qStorage[1] = (float)((double)sourceStorage[1]);
        _qStorage[2] = (float)((double)sourceStorage[2]);
        _qStorage[3] = (float)((double)sourceStorage[3]);
    }

    /// <summary>Set the quaternion to the raw values [x], [y], [z], and [w].</summary>
    public void SetValues(double x, double y, double z, double w)
    {
        _qStorage[0] = (float)(x);
        _qStorage[1] = (float)(y);
        _qStorage[2] = (float)(z);
        _qStorage[3] = (float)(w);
    }

    /// <summary>Set the quaternion with rotation of [radians] around [axis].</summary>
    public void SetAxisAngle(Vector3 axis, double radians)
    {
        double len = axis.Length;
        if (len == 0.0)
        {
            return;
        }
        double halfSin = System.Math.Sin(radians * 0.5) / len;
        float[] axisStorage = axis.Storage;
        _qStorage[0] = (float)((double)axisStorage[0] * halfSin);
        _qStorage[1] = (float)((double)axisStorage[1] * halfSin);
        _qStorage[2] = (float)((double)axisStorage[2] * halfSin);
        _qStorage[3] = (float)(System.Math.Cos(radians * 0.5));
    }

    /// <summary>Set the quaternion with rotation from a rotation matrix [rotationMatrix].</summary>
    public void SetFromRotation(Matrix3 rotationMatrix)
    {
        float[] rotationMatrixStorage = rotationMatrix.Storage;
        double trace = rotationMatrix.Trace();
        if (trace > 0.0)
        {
            double s = System.Math.Sqrt(trace + 1.0);
            _qStorage[3] = (float)(s * 0.5);
            s = 0.5 / s;
            _qStorage[0] = (float)(((double)rotationMatrixStorage[5] - (double)rotationMatrixStorage[7]) * s);
            _qStorage[1] = (float)(((double)rotationMatrixStorage[6] - (double)rotationMatrixStorage[2]) * s);
            _qStorage[2] = (float)(((double)rotationMatrixStorage[1] - (double)rotationMatrixStorage[3]) * s);
        }
        else
        {
            long i = ((double)rotationMatrixStorage[0] < (double)rotationMatrixStorage[4]) ? (((double)rotationMatrixStorage[4] < (double)rotationMatrixStorage[8]) ? 2L : 1L) : (((double)rotationMatrixStorage[0] < (double)rotationMatrixStorage[8]) ? 2L : 0L);
            long j = D.Mod((i + 1), 3);
            long k = D.Mod((i + 2), 3);
            double s = System.Math.Sqrt((double)rotationMatrixStorage[rotationMatrix.Index(i, i)] - (double)rotationMatrixStorage[rotationMatrix.Index(j, j)] - (double)rotationMatrixStorage[rotationMatrix.Index(k, k)] + 1.0);
            _qStorage[i] = (float)(s * 0.5);
            s = 0.5 / s;
            _qStorage[3] = (float)(((double)rotationMatrixStorage[rotationMatrix.Index(k, j)] - (double)rotationMatrixStorage[rotationMatrix.Index(j, k)]) * s);
            _qStorage[j] = (float)(((double)rotationMatrixStorage[rotationMatrix.Index(j, i)] + (double)rotationMatrixStorage[rotationMatrix.Index(i, j)]) * s);
            _qStorage[k] = (float)(((double)rotationMatrixStorage[rotationMatrix.Index(k, i)] + (double)rotationMatrixStorage[rotationMatrix.Index(i, k)]) * s);
        }
    }

    // TODO(stuartmorgan): Remove this and add the missing docs.
    //  https://github.com/flutter/flutter/issues/186827
    public void SetFromTwoVectors(Vector3 a, Vector3 b)
    {
        var v1 = a.Normalized();
        var v2 = b.Normalized();
        double c = v1.Dot(v2);
        double angle = System.Math.Acos(c);
        var axis = v1.Cross(v2);
        if (System.Math.Abs((1.0 + c)) < 0.0005)
        {
            // c \approx -1 indicates 180 degree rotation
            angle = System.Math.PI;
            // a and b are parallel in opposite directions. We need any
            // vector as our rotation axis that is perpendicular.
            // Find one by taking the cross product of v1 with an appropriate unit
            // axis
            if (v1.X > v1.Y && v1.X > v1.Z)
            {
                // v1 points in a dominantly x direction, so don't cross with that axis
                axis = v1.Cross(Vector3.Create(0.0, 1.0, 0.0));
            }
            else
            {
                // Predominantly points in some other direction, so x-axis should be
                // safe
                axis = v1.Cross(Vector3.Create(1.0, 0.0, 0.0));
            }
        }
        else if (System.Math.Abs((1.0 - c)) < 0.0005)
        {
            // c \approx 1 is 0-degree rotation, axis is arbitrary
            angle = 0.0;
            axis = Vector3.Create(1.0, 0.0, 0.0);
        }
        SetAxisAngle(axis.Normalized(), angle);
    }

    /// <summary>
    /// Set the quaternion to a random rotation. The random number generator [rn]
    /// is used to generate the random numbers for the rotation.
    /// </summary>
    public void SetRandom(DartRandom rn)
    {
        // From: "Uniform Random Rotations", Ken Shoemake, Graphics Gems III,
        // pg. 124-132.
        double x0 = rn.NextDouble();
        double r1 = System.Math.Sqrt(1.0 - x0);
        double r2 = System.Math.Sqrt(x0);
        double t1 = System.Math.PI * 2.0 * rn.NextDouble();
        double t2 = System.Math.PI * 2.0 * rn.NextDouble();
        double c1 = System.Math.Cos(t1);
        double s1 = System.Math.Sin(t1);
        double c2 = System.Math.Cos(t2);
        double s2 = System.Math.Sin(t2);
        _qStorage[0] = (float)(s1 * r1);
        _qStorage[1] = (float)(c1 * r1);
        _qStorage[2] = (float)(s2 * r2);
        _qStorage[3] = (float)(c2 * r2);
    }

    /// <summary>
    /// Set the quaternion to the time derivative of [q] with angular velocity
    /// [omega].
    /// </summary>
    public void SetDQ(Quaternion q, Vector3 omega)
    {
        float[] qStorage = q._qStorage;
        float[] omegaStorage = omega.Storage;
        double qx = (double)qStorage[0];
        double qy = (double)qStorage[1];
        double qz = (double)qStorage[2];
        double qw = (double)qStorage[3];
        double ox = (double)omegaStorage[0];
        double oy = (double)omegaStorage[1];
        double oz = (double)omegaStorage[2];
        double x = ox * qw + oy * qz - oz * qy;
        double y = oy * qw + oz * qx - ox * qz;
        double z = oz * qw + ox * qy - oy * qx;
        double w = (-ox) * qx - oy * qy - oz * qz;
        _qStorage[0] = (float)(x * 0.5);
        _qStorage[1] = (float)(y * 0.5);
        _qStorage[2] = (float)(z * 0.5);
        _qStorage[3] = (float)(w * 0.5);
    }

    /// <summary>Set quaternion with rotation of [yaw], [pitch] and [roll].</summary>
    public void SetEuler(double yaw, double pitch, double roll)
    {
        double halfYaw = yaw * 0.5;
        double halfPitch = pitch * 0.5;
        double halfRoll = roll * 0.5;
        double cosYaw = System.Math.Cos(halfYaw);
        double sinYaw = System.Math.Sin(halfYaw);
        double cosPitch = System.Math.Cos(halfPitch);
        double sinPitch = System.Math.Sin(halfPitch);
        double cosRoll = System.Math.Cos(halfRoll);
        double sinRoll = System.Math.Sin(halfRoll);
        _qStorage[0] = (float)(cosRoll * sinPitch * cosYaw + sinRoll * cosPitch * sinYaw);
        _qStorage[1] = (float)(cosRoll * cosPitch * sinYaw - sinRoll * sinPitch * cosYaw);
        _qStorage[2] = (float)(sinRoll * cosPitch * cosYaw - cosRoll * sinPitch * sinYaw);
        _qStorage[3] = (float)(cosRoll * cosPitch * cosYaw + sinRoll * sinPitch * sinYaw);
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
        _qStorage[0] = (float)((double)_qStorage[0] * d);
        _qStorage[1] = (float)((double)_qStorage[1] * d);
        _qStorage[2] = (float)((double)_qStorage[2] * d);
        _qStorage[3] = (float)((double)_qStorage[3] * d);
        return l;
    }

    /// <summary>Negate this.</summary>
    public void Negate()
    {
        _qStorage[3] = (float)(-(double)_qStorage[3]);
        Conjugate();
    }

    /// <summary>Conjugate this.</summary>
    public void Conjugate()
    {
        _qStorage[2] = (float)(-(double)_qStorage[2]);
        _qStorage[1] = (float)(-(double)_qStorage[1]);
        _qStorage[0] = (float)(-(double)_qStorage[0]);
    }

    /// <summary>Invert this.</summary>
    public void Inverse()
    {
        double l = 1.0 / Length2;
        _qStorage[3] = (float)((double)_qStorage[3] * l);
        _qStorage[2] = (float)((-(double)_qStorage[2]) * l);
        _qStorage[1] = (float)((-(double)_qStorage[1]) * l);
        _qStorage[0] = (float)((-(double)_qStorage[0]) * l);
    }

    /// <summary>Normalized copy of this.</summary>
    public Quaternion Normalized()
    {
        var o10_ = Clone();
        o10_.Normalize();
        return o10_;
    }

    /// <summary>Negated copy of this.</summary>
    public Quaternion Negated()
    {
        var o11_ = Clone();
        o11_.Negate();
        return o11_;
    }

    /// <summary>Conjugated copy of this.</summary>
    public Quaternion Conjugated()
    {
        var o12_ = Clone();
        o12_.Conjugate();
        return o12_;
    }

    /// <summary>Inverted copy of this.</summary>
    public Quaternion Inverted()
    {
        var o13_ = Clone();
        o13_.Inverse();
        return o13_;
    }

    /// <summary>[radians] of rotation around the [axis] of the rotation.</summary>
    public double Radians
    {
        get => 2.0 * System.Math.Acos((double)_qStorage[3]);
    }

    /// <summary>[axis] of rotation.</summary>
    public Vector3 Axis
    {
        get
        {
            double den = 1.0 - ((double)_qStorage[3] * (double)_qStorage[3]);
            if (den < 0.00002)
            {
                // 0-angle rotation, so axis does not matter
                return new Vector3(default(Vector3.CtorZero));
            }
            double scale = 1.0 / System.Math.Sqrt(den);
            return Vector3.Create((double)_qStorage[0] * scale, (double)_qStorage[1] * scale, (double)_qStorage[2] * scale);
        }
    }

    /// <summary>Length squared.</summary>
    public double Length2
    {
        get
        {
            double x = (double)_qStorage[0];
            double y = (double)_qStorage[1];
            double z = (double)_qStorage[2];
            double w = (double)_qStorage[3];
            return (x * x) + (y * y) + (z * z) + (w * w);
        }
    }

    /// <summary>Length.</summary>
    public double Length
    {
        get => System.Math.Sqrt(Length2);
    }

    /// <summary>Returns a copy of [v] rotated by quaternion.</summary>
    public Vector3 Rotated(Vector3 v)
    {
        var @out = v.Clone();
        Rotate(@out);
        return @out;
    }

    /// <summary>Rotates [v] by this.</summary>
    public Vector3 Rotate(Vector3 v)
    {
        // conjugate(this) * [v,0] * this
        double w = (double)_qStorage[3];
        double z = (double)_qStorage[2];
        double y = (double)_qStorage[1];
        double x = (double)_qStorage[0];
        double tiw = w;
        double tiz = -z;
        double tiy = -y;
        double tix = -x;
        double tx = tiw * v.X + tix * 0.0 + tiy * v.Z - tiz * v.Y;
        double ty = tiw * v.Y + tiy * 0.0 + tiz * v.X - tix * v.Z;
        double tz = tiw * v.Z + tiz * 0.0 + tix * v.Y - tiy * v.X;
        double tw = tiw * 0.0 - tix * v.X - tiy * v.Y - tiz * v.Z;
        double resultX = tw * x + tx * w + ty * z - tz * y;
        double resultY = tw * y + ty * w + tz * x - tx * z;
        double resultZ = tw * z + tz * w + tx * y - ty * x;
        float[] vStorage = v.Storage;
        vStorage[2] = (float)(resultZ);
        vStorage[1] = (float)(resultY);
        vStorage[0] = (float)(resultX);
        return v;
    }

    /// <summary>Add [arg] to this.</summary>
    public void Add(Quaternion arg)
    {
        float[] argStorage = arg._qStorage;
        _qStorage[0] = (float)((double)_qStorage[0] + (double)argStorage[0]);
        _qStorage[1] = (float)((double)_qStorage[1] + (double)argStorage[1]);
        _qStorage[2] = (float)((double)_qStorage[2] + (double)argStorage[2]);
        _qStorage[3] = (float)((double)_qStorage[3] + (double)argStorage[3]);
    }

    /// <summary>Subtracts [arg] from this.</summary>
    public void Sub(Quaternion arg)
    {
        float[] argStorage = arg._qStorage;
        _qStorage[0] = (float)((double)_qStorage[0] - (double)argStorage[0]);
        _qStorage[1] = (float)((double)_qStorage[1] - (double)argStorage[1]);
        _qStorage[2] = (float)((double)_qStorage[2] - (double)argStorage[2]);
        _qStorage[3] = (float)((double)_qStorage[3] - (double)argStorage[3]);
    }

    /// <summary>Scales this by [scale].</summary>
    public void Scale(double scale)
    {
        _qStorage[3] = (float)((double)_qStorage[3] * scale);
        _qStorage[2] = (float)((double)_qStorage[2] * scale);
        _qStorage[1] = (float)((double)_qStorage[1] * scale);
        _qStorage[0] = (float)((double)_qStorage[0] * scale);
    }

    /// <summary>Scaled copy of this.</summary>
    public Quaternion Scaled(double scale)
    {
        var o14_ = Clone();
        o14_.Scale(scale);
        return o14_;
    }

    /// <summary>this rotated by [other].</summary>
    public static Quaternion operator *(Quaternion a, Quaternion b) => a.OpMultiply(b);
    public Quaternion OpMultiply(Quaternion other)
    {
        double w = (double)_qStorage[3];
        double z = (double)_qStorage[2];
        double y = (double)_qStorage[1];
        double x = (double)_qStorage[0];
        float[] otherStorage = other._qStorage;
        double ow = (double)otherStorage[3];
        double oz = (double)otherStorage[2];
        double oy = (double)otherStorage[1];
        double ox = (double)otherStorage[0];
        return Quaternion.Create(w * ox + x * ow + y * oz - z * oy, w * oy + y * ow + z * ox - x * oz, w * oz + z * ow + x * oy - y * ox, w * ow - x * ox - y * oy - z * oz);
    }

    /// <summary>Check if two quaternions are the same.</summary>
    public override bool Equals(object other)
    {
        return (other is Quaternion) && ((double)_qStorage[3] == (double)((Quaternion)other)._qStorage[3]) && ((double)_qStorage[2] == (double)((Quaternion)other)._qStorage[2]) && ((double)_qStorage[1] == (double)((Quaternion)other)._qStorage[1]) && ((double)_qStorage[0] == (double)((Quaternion)other)._qStorage[0]);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.HashAll(_qStorage));
    }

    /// <summary>Returns copy of this + [other].</summary>
    public static Quaternion operator +(Quaternion a, Quaternion b) => a.OpAdd(b);
    public Quaternion OpAdd(Quaternion other)
    {
        var o15_ = Clone();
        o15_.Add(other);
        return o15_;
    }

    /// <summary>Returns copy of this - [other].</summary>
    public static Quaternion operator -(Quaternion a, Quaternion b) => a.OpSubtract(b);
    public Quaternion OpSubtract(Quaternion other)
    {
        var o16_ = Clone();
        o16_.Sub(other);
        return o16_;
    }

    /// <summary>Returns negated copy of this.</summary>
    public static Quaternion operator -(Quaternion a) => a.OpNegate();
    public Quaternion OpNegate()
    {
        return Negated();
    }

    /// <summary>Returns a rotation matrix containing the same rotation as this.</summary>
    public Matrix3 AsRotationMatrix()
    {
        return CopyRotationInto(new Matrix3(default(Matrix3.CtorZero)));
    }

    /// <summary>
    /// Set [rotationMatrix] to a rotation matrix containing the same rotation as
    /// this.
    /// </summary>
    public Matrix3 CopyRotationInto(Matrix3 rotationMatrix)
    {
        double d = Length2;
        double s = 2.0 / d;
        double x = (double)_qStorage[0];
        double y = (double)_qStorage[1];
        double z = (double)_qStorage[2];
        double w = (double)_qStorage[3];
        double xs = x * s;
        double ys = y * s;
        double zs = z * s;
        double wx = w * xs;
        double wy = w * ys;
        double wz = w * zs;
        double xx = x * xs;
        double xy = x * ys;
        double xz = x * zs;
        double yy = y * ys;
        double yz = y * zs;
        double zz = z * zs;
        float[] rotationMatrixStorage = rotationMatrix.Storage;
        rotationMatrixStorage[0] = (float)(1.0 - (yy + zz));
        // column 0
        rotationMatrixStorage[1] = (float)(xy + wz);
        rotationMatrixStorage[2] = (float)(xz - wy);
        rotationMatrixStorage[3] = (float)(xy - wz);
        // column 1
        rotationMatrixStorage[4] = (float)(1.0 - (xx + zz));
        rotationMatrixStorage[5] = (float)(yz + wx);
        rotationMatrixStorage[6] = (float)(xz + wy);
        // column 2
        rotationMatrixStorage[7] = (float)(yz - wx);
        rotationMatrixStorage[8] = (float)(1.0 - (xx + yy));
        return rotationMatrix;
    }

    /// <summary>Printable string.</summary>
    public override string ToString()
    {
        return ($"{D.S((double)_qStorage[0])}, {D.S((double)_qStorage[1])}," + $" {D.S((double)_qStorage[2])} @ {D.S((double)_qStorage[3])}");
    }

    /// <summary>Relative error between this and [correct].</summary>
    public double RelativeError(Quaternion correct)
    {
        var diff = correct - this;
        double normDiff = diff.Length;
        double correctNorm = correct.Length;
        return normDiff / correctNorm;
    }

    /// <summary>Absolute error between this and [correct].</summary>
    public double AbsoluteError(Quaternion correct)
    {
        double thisNorm = Length;
        double correctNorm = correct.Length;
        double normDiff = System.Math.Abs((thisNorm - correctNorm));
        return normDiff;
    }

    /// <summary>Access the component of the quaternion at the index [i].</summary>
    public double this[long i]
    {
        get
        {
            return (double)_qStorage[i];
        }
        set
        {
            _qStorage[i] = (float)(@value);
        }
    }

    public static bool operator ==(Quaternion a, Quaternion b) => D.Eq(a, b);
    public static bool operator !=(Quaternion a, Quaternion b) => !D.Eq(a, b);
}
