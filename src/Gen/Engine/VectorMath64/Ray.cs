// Traducido de src/vector_math_64/ray.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>Defines a [Ray] by an [origin] and a [direction].</summary>
public partial class RayOfRay
{
    // Some varaibles that are used for intersectsWithTriangle and
    // intersectsWithQuad. The performance is better in Dart and JS if we avoid
    // to create temporary instance over and over. Also reduce GC.
    [System.ThreadStatic] static Vector3OfVector3 _e1Own; [System.ThreadStatic] static bool _e1Has;
    public static Vector3OfVector3 _e1
    {
        get { if (!_e1Has) { _e1Own = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _e1Has = true; } return _e1Own; }
        set { _e1Own = value; _e1Has = true; }
    }
    [System.ThreadStatic] static Vector3OfVector3 _e2Own; [System.ThreadStatic] static bool _e2Has;
    public static Vector3OfVector3 _e2
    {
        get { if (!_e2Has) { _e2Own = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _e2Has = true; } return _e2Own; }
        set { _e2Own = value; _e2Has = true; }
    }
    public static readonly Vector3OfVector3 _q = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
    [System.ThreadStatic] static Vector3OfVector3 _sOwn; [System.ThreadStatic] static bool _sHas;
    public static Vector3OfVector3 _s
    {
        get { if (!_sHas) { _sOwn = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _sHas = true; } return _sOwn; }
        set { _sOwn = value; _sHas = true; }
    }
    public static readonly Vector3OfVector3 _r = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
    public readonly Vector3OfVector3 _origin;
    public readonly Vector3OfVector3 _direction;

    /// <summary>Create a new, uninitialized ray.</summary>
    public RayOfRay()
    {
        this._origin = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        this._direction = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
    }

    /// <summary>Create a ray as a copy of [other].</summary>
    public struct CtorCopy { }
    public RayOfRay(CtorCopy _, RayOfRay other)
    {
        this._origin = Vector3OfVector3.Copy(other._origin);
        this._direction = Vector3OfVector3.Copy(other._direction);
    }

    /// <summary>Create a ray with an [origin] and a [direction].</summary>
    public struct CtorOriginDirection { }
    public RayOfRay(CtorOriginDirection _, Vector3OfVector3 origin, Vector3OfVector3 direction)
    {
        this._origin = Vector3OfVector3.Copy(origin);
        this._direction = Vector3OfVector3.Copy(direction);
    }

    /// <summary>The [origin] of the ray.</summary>
    public Vector3OfVector3 Origin
    {
        get => _origin;
    }

    /// <summary>The [direction] of the ray.</summary>
    public Vector3OfVector3 Direction
    {
        get => _direction;
    }

    /// <summary>Copy the [origin] and [direction] from [other] into this.</summary>
    public void CopyFrom(RayOfRay other)
    {
        _origin.SetFrom(other._origin);
        _direction.SetFrom(other._direction);
    }

    /// <summary>Returns the position on this with a distance of [t] from [origin].</summary>
    public Vector3OfVector3 At(double t)
    {
        var o1_ = _direction.Scaled(t);
        o1_.Add(_origin);
        return o1_;
    }

    /// <summary>
    /// Copy the position on this with a distance of [t] from [origin] into
    /// [other].
    /// </summary>
    public void CopyAt(Vector3OfVector3 other, double t)
    {
        var o2_ = other;
        o2_.SetFrom(_direction);
        o2_.Scale(t);
        o2_.Add(_origin);
    }

    /// <summary>
    /// Return the distance from the origin of this to the intersection with
    /// [other] if this intersects with [other], or null if the don't intersect.
    /// </summary>
    public double? IntersectsWithSphere(SphereOfSphere other)
    {
        double r = other.Radius;
        double r2 = r * r;
        var l = other._center.Clone();
        l.Sub(_origin);
        double s = l.Dot(_direction);
        double l2 = l.Dot(l);
        if (s < 0L && l2 > r2)
        {
            return null;
        }
        double m2 = l2 - s * s;
        if (m2 > r2)
        {
            return null;
        }
        double q = System.Math.Sqrt(r2 - m2);
        return (l2 > r2) ? s - q : s + q;
    }

    /// <summary>
    /// Return the distance from the origin of this to the intersection with
    /// [other] if this intersects with [other], or null if the don't intersect.
    /// </summary>
    public double? IntersectsWithTriangle(TriangleOfTriangle other)
    {
        const double epsilon = 0.00001;
        var point0 = other._point0;
        var point1 = other._point1;
        var point2 = other._point2;
        var o3_ = _e1;
        o3_.SetFrom(point1);
        o3_.Sub(point0);
        var o4_ = _e2;
        o4_.SetFrom(point2);
        o4_.Sub(point0);
        _direction.CrossInto(_e2, _q);
        double a = _e1.Dot(_q);
        if (a > (-epsilon) && a < epsilon)
        {
            return null;
        }
        double f = 1L / a;
        var o5_ = _s;
        o5_.SetFrom(_origin);
        o5_.Sub(point0);
        double u = f * (_s.Dot(_q));
        if (u < 0.0)
        {
            return null;
        }
        _s.CrossInto(_e1, _r);
        double v = f * (_direction.Dot(_r));
        if (v < (-epsilon) || u + v > 1.0 + epsilon)
        {
            return null;
        }
        double t = f * (_e2.Dot(_r));
        return t;
    }

    /// <summary>
    /// Return the distance from the origin of this to the intersection with
    /// [other] if this intersects with [other], or null if the don't intersect.
    /// </summary>
    public double? IntersectsWithQuad(QuadOfQuad other)
    {
        const double epsilon = 0.00001;
        // First triangle
        var point0 = other._point0;
        var point1 = other._point1;
        var point2 = other._point2;
        var o6_ = _e1;
        o6_.SetFrom(point1);
        o6_.Sub(point0);
        var o7_ = _e2;
        o7_.SetFrom(point2);
        o7_.Sub(point0);
        _direction.CrossInto(_e2, _q);
        double a0 = _e1.Dot(_q);
        if (!(a0 > (-epsilon) && a0 < epsilon))
        {
            double f = 1L / a0;
            var o8_ = _s;
            o8_.SetFrom(_origin);
            o8_.Sub(point0);
            double u = f * (_s.Dot(_q));
            if (u >= 0.0)
            {
                _s.CrossInto(_e1, _r);
                double v = f * (_direction.Dot(_r));
                if (!(v < (-epsilon) || u + v > 1.0 + epsilon))
                {
                    double t = f * (_e2.Dot(_r));
                    return t;
                }
            }
        }
        // Second triangle
        point0 = other._point3;
        point1 = other._point0;
        point2 = other._point2;
        var o9_ = _e1;
        o9_.SetFrom(point1);
        o9_.Sub(point0);
        var o10_ = _e2;
        o10_.SetFrom(point2);
        o10_.Sub(point0);
        _direction.CrossInto(_e2, _q);
        double a1 = _e1.Dot(_q);
        if (!(a1 > (-epsilon) && a1 < epsilon))
        {
            double f = 1L / a1;
            var o11_ = _s;
            o11_.SetFrom(_origin);
            o11_.Sub(point0);
            double u = f * (_s.Dot(_q));
            if (u >= 0.0)
            {
                _s.CrossInto(_e1, _r);
                double v = f * (_direction.Dot(_r));
                if (!(v < (-epsilon) || u + v > 1.0 + epsilon))
                {
                    double t = f * (_e2.Dot(_r));
                    return t;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Return the distance from the origin of this to the intersection with
    /// [other] if this intersects with [other], or null if the don't intersect.
    /// </summary>
    public double? IntersectsWithAabb3(Aabb3OfAabb3 other)
    {
        var otherMin = other.Min;
        var otherMax = other.Max;
        double tNear = -DartDouble.MaxFinite;
        double tFar = DartDouble.MaxFinite;
        for (long i = 0; i < 3; ++i)
        {
            if (_direction[i] == 0.0)
            {
                if (_origin[i] < otherMin[i] || _origin[i] > otherMax[i])
                {
                    return null;
                }
            }
            else
            {
                double t1 = (otherMin[i] - _origin[i]) / _direction[i];
                double t2 = (otherMax[i] - _origin[i]) / _direction[i];
                if (t1 > t2)
                {
                    double temp = t1;
                    t1 = t2;
                    t2 = temp;
                }
                if (t1 > tNear)
                {
                    tNear = t1;
                }
                if (t2 < tFar)
                {
                    tFar = t2;
                }
                if (tNear > tFar || tFar < 0L)
                {
                    return null;
                }
            }
        }
        return tNear;
    }
}
