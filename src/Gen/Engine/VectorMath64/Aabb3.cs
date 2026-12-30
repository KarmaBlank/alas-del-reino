// Traducido de src/vector_math_64/aabb3.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>
/// Defines a 3-dimensional axis-aligned bounding box between a [min] and a
/// [max] position.
/// </summary>
public partial class Aabb3OfAabb3
{
    [System.ThreadStatic] static Vector3OfVector3 _centerOwn; [System.ThreadStatic] static bool _centerHas;
    public static Vector3OfVector3 _center
    {
        get { if (!_centerHas) { _centerOwn = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _centerHas = true; } return _centerOwn; }
        set { _centerOwn = value; _centerHas = true; }
    }
    [System.ThreadStatic] static Vector3OfVector3 _halfExtentsOwn; [System.ThreadStatic] static bool _halfExtentsHas;
    public static Vector3OfVector3 _halfExtents
    {
        get { if (!_halfExtentsHas) { _halfExtentsOwn = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _halfExtentsHas = true; } return _halfExtentsOwn; }
        set { _halfExtentsOwn = value; _halfExtentsHas = true; }
    }
    // Avoid allocating these instance on every call to intersectsWithTriangle
    [System.ThreadStatic] static Vector3OfVector3 _aabbCenterOwn; [System.ThreadStatic] static bool _aabbCenterHas;
    public static Vector3OfVector3 _aabbCenter
    {
        get { if (!_aabbCenterHas) { _aabbCenterOwn = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _aabbCenterHas = true; } return _aabbCenterOwn; }
        set { _aabbCenterOwn = value; _aabbCenterHas = true; }
    }
    [System.ThreadStatic] static Vector3OfVector3 _aabbHalfExtentsOwn; [System.ThreadStatic] static bool _aabbHalfExtentsHas;
    public static Vector3OfVector3 _aabbHalfExtents
    {
        get { if (!_aabbHalfExtentsHas) { _aabbHalfExtentsOwn = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _aabbHalfExtentsHas = true; } return _aabbHalfExtentsOwn; }
        set { _aabbHalfExtentsOwn = value; _aabbHalfExtentsHas = true; }
    }
    [System.ThreadStatic] static Vector3OfVector3 _v0Own; [System.ThreadStatic] static bool _v0Has;
    public static Vector3OfVector3 _v0
    {
        get { if (!_v0Has) { _v0Own = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _v0Has = true; } return _v0Own; }
        set { _v0Own = value; _v0Has = true; }
    }
    [System.ThreadStatic] static Vector3OfVector3 _v1Own; [System.ThreadStatic] static bool _v1Has;
    public static Vector3OfVector3 _v1
    {
        get { if (!_v1Has) { _v1Own = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _v1Has = true; } return _v1Own; }
        set { _v1Own = value; _v1Has = true; }
    }
    [System.ThreadStatic] static Vector3OfVector3 _v2Own; [System.ThreadStatic] static bool _v2Has;
    public static Vector3OfVector3 _v2
    {
        get { if (!_v2Has) { _v2Own = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _v2Has = true; } return _v2Own; }
        set { _v2Own = value; _v2Has = true; }
    }
    [System.ThreadStatic] static Vector3OfVector3 _f0Own; [System.ThreadStatic] static bool _f0Has;
    public static Vector3OfVector3 _f0
    {
        get { if (!_f0Has) { _f0Own = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _f0Has = true; } return _f0Own; }
        set { _f0Own = value; _f0Has = true; }
    }
    [System.ThreadStatic] static Vector3OfVector3 _f1Own; [System.ThreadStatic] static bool _f1Has;
    public static Vector3OfVector3 _f1
    {
        get { if (!_f1Has) { _f1Own = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _f1Has = true; } return _f1Own; }
        set { _f1Own = value; _f1Has = true; }
    }
    [System.ThreadStatic] static Vector3OfVector3 _f2Own; [System.ThreadStatic] static bool _f2Has;
    public static Vector3OfVector3 _f2
    {
        get { if (!_f2Has) { _f2Own = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _f2Has = true; } return _f2Own; }
        set { _f2Own = value; _f2Has = true; }
    }
    [System.ThreadStatic] static PlaneOfPlane2 _trianglePlaneOwn; [System.ThreadStatic] static bool _trianglePlaneHas;
    public static PlaneOfPlane2 _trianglePlane
    {
        get { if (!_trianglePlaneHas) { _trianglePlaneOwn = new PlaneOfPlane2(); _trianglePlaneHas = true; } return _trianglePlaneOwn; }
        set { _trianglePlaneOwn = value; _trianglePlaneHas = true; }
    }
    public static readonly Vector3OfVector3 _u0 = Vector3OfVector3.Create(1.0, 0.0, 0.0);
    public static readonly Vector3OfVector3 _u1 = Vector3OfVector3.Create(0.0, 1.0, 0.0);
    public static readonly Vector3OfVector3 _u2 = Vector3OfVector3.Create(0.0, 0.0, 1.0);
    // Avoid allocating these instance on every call to intersectsWithTriangle
    [System.ThreadStatic] static TriangleOfTriangle _quadTriangle0Own; [System.ThreadStatic] static bool _quadTriangle0Has;
    public static TriangleOfTriangle _quadTriangle0
    {
        get { if (!_quadTriangle0Has) { _quadTriangle0Own = new TriangleOfTriangle(); _quadTriangle0Has = true; } return _quadTriangle0Own; }
        set { _quadTriangle0Own = value; _quadTriangle0Has = true; }
    }
    [System.ThreadStatic] static TriangleOfTriangle _quadTriangle1Own; [System.ThreadStatic] static bool _quadTriangle1Has;
    public static TriangleOfTriangle _quadTriangle1
    {
        get { if (!_quadTriangle1Has) { _quadTriangle1Own = new TriangleOfTriangle(); _quadTriangle1Has = true; } return _quadTriangle1Own; }
        set { _quadTriangle1Own = value; _quadTriangle1Has = true; }
    }
    public readonly Vector3OfVector3 _min;
    public readonly Vector3OfVector3 _max;

    /// <summary>Create a new AABB with [min] and [max] set to the origin.</summary>
    public Aabb3OfAabb3()
    {
        this._min = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        this._max = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
    }

    /// <summary>Create a new AABB as a copy of [other].</summary>
    public struct CtorCopy { }
    public Aabb3OfAabb3(CtorCopy _, Aabb3OfAabb3 other)
    {
        this._min = Vector3OfVector3.Copy(other._min);
        this._max = Vector3OfVector3.Copy(other._max);
    }

    /// <summary>Create a new AABB with a [min] and [max].</summary>
    public struct CtorMinMax { }
    public Aabb3OfAabb3(CtorMinMax _, Vector3OfVector3 min, Vector3OfVector3 max)
    {
        this._min = Vector3OfVector3.Copy(min);
        this._max = Vector3OfVector3.Copy(max);
    }

    /// <summary>
    /// Constructs [Aabb3] with a min/max storage that views given [buffer]
    /// starting at [offset]. [offset] has to be multiple of
    /// [Float64List.bytesPerElement].
    /// </summary>
    public struct CtorFromBuffer { }
    public Aabb3OfAabb3(CtorFromBuffer _, DartBuffer buffer, long offset)
    {
        this._min = new Vector3OfVector3(default(Vector3OfVector3.CtorFromBuffer), buffer, offset);
        this._max = new Vector3OfVector3(default(Vector3OfVector3.CtorFromBuffer), buffer, offset + 8L * 3);
    }

    /// <summary>Create a new AABB that encloses a [sphere].</summary>
    public static Aabb3OfAabb3 FromSphere(SphereOfSphere sphere)
    {
        var o1_ = new Aabb3OfAabb3();
        o1_.SetSphere(sphere);
        return o1_;
    }

    /// <summary>Create a new AABB that encloses a [triangle].</summary>
    public static Aabb3OfAabb3 FromTriangle(TriangleOfTriangle triangle)
    {
        var o2_ = new Aabb3OfAabb3();
        o2_.SetTriangle(triangle);
        return o2_;
    }

    /// <summary>Create a new AABB that encloses a [quad].</summary>
    public static Aabb3OfAabb3 FromQuad(QuadOfQuad quad)
    {
        var o3_ = new Aabb3OfAabb3();
        o3_.SetQuad(quad);
        return o3_;
    }

    /// <summary>Create a new AABB that encloses a [obb].</summary>
    public static Aabb3OfAabb3 FromObb3(Obb3OfObb3 obb)
    {
        var o4_ = new Aabb3OfAabb3();
        o4_.SetObb3(obb);
        return o4_;
    }

    /// <summary>
    /// Create a new AABB that encloses a limited [ray] (or line segment) that has
    /// a minLimit and maxLimit.
    /// </summary>
    public static Aabb3OfAabb3 FromRay(RayOfRay ray, double limitMin, double limitMax)
    {
        var o5_ = new Aabb3OfAabb3();
        o5_.SetRay(ray, limitMin, limitMax);
        return o5_;
    }

    /// <summary>Create a new AABB with a [center] and [halfExtents].</summary>
    public static Aabb3OfAabb3 CenterAndHalfExtents(Vector3OfVector3 center, Vector3OfVector3 halfExtents)
    {
        var o6_ = new Aabb3OfAabb3();
        o6_.SetCenterAndHalfExtents(center, halfExtents);
        return o6_;
    }

    public Vector3OfVector3 Min
    {
        get => _min;
    }

    public Vector3OfVector3 Max
    {
        get => _max;
    }

    /// <summary>The center of the AABB.</summary>
    public Vector3OfVector3 Center
    {
        get
        {
            var o7_ = _min.Clone();
            o7_.Add(_max);
            o7_.Scale(0.5);
            return o7_;
        }
    }

    /// <summary>Set the AABB by a [center] and [halfExtents].</summary>
    public void SetCenterAndHalfExtents(Vector3OfVector3 center, Vector3OfVector3 halfExtents)
    {
        var o8_ = _min;
        o8_.SetFrom(center);
        o8_.Sub(halfExtents);
        var o9_ = _max;
        o9_.SetFrom(center);
        o9_.Add(halfExtents);
    }

    /// <summary>Set the AABB to enclose a [sphere].</summary>
    public void SetSphere(SphereOfSphere sphere)
    {
        var o10_ = _min;
        o10_.Splat(-sphere.Radius);
        o10_.Add(sphere._center);
        var o11_ = _max;
        o11_.Splat(sphere.Radius);
        o11_.Add(sphere._center);
    }

    /// <summary>Set the AABB to enclose a [triangle].</summary>
    public void SetTriangle(TriangleOfTriangle triangle)
    {
        _min.SetValues(System.Math.Min(triangle._point0.X, System.Math.Min(triangle._point1.X, triangle._point2.X)), System.Math.Min(triangle._point0.Y, System.Math.Min(triangle._point1.Y, triangle._point2.Y)), System.Math.Min(triangle._point0.Z, System.Math.Min(triangle._point1.Z, triangle._point2.Z)));
        _max.SetValues(System.Math.Max(triangle._point0.X, System.Math.Max(triangle._point1.X, triangle._point2.X)), System.Math.Max(triangle._point0.Y, System.Math.Max(triangle._point1.Y, triangle._point2.Y)), System.Math.Max(triangle._point0.Z, System.Math.Max(triangle._point1.Z, triangle._point2.Z)));
    }

    /// <summary>Set the AABB to enclose a [quad].</summary>
    public void SetQuad(QuadOfQuad quad)
    {
        _min.SetValues(System.Math.Min(quad._point0.X, System.Math.Min(quad._point1.X, System.Math.Min(quad._point2.X, quad._point3.X))), System.Math.Min(quad._point0.Y, System.Math.Min(quad._point1.Y, System.Math.Min(quad._point2.Y, quad._point3.Y))), System.Math.Min(quad._point0.Z, System.Math.Min(quad._point1.Z, System.Math.Min(quad._point2.Z, quad._point3.Z))));
        _max.SetValues(System.Math.Max(quad._point0.X, System.Math.Max(quad._point1.X, System.Math.Max(quad._point2.X, quad._point3.X))), System.Math.Max(quad._point0.Y, System.Math.Max(quad._point1.Y, System.Math.Max(quad._point2.Y, quad._point3.Y))), System.Math.Max(quad._point0.Z, System.Math.Max(quad._point1.Z, System.Math.Max(quad._point2.Z, quad._point3.Z))));
    }

    /// <summary>Set the AABB to enclose a [obb].</summary>
    public void SetObb3(Obb3OfObb3 obb)
    {
        var corner = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        obb.CopyCorner(0L, corner);
        _min.SetFrom(corner);
        _max.SetFrom(corner);
        obb.CopyCorner(1L, corner);
        HullPoint(corner);
        obb.CopyCorner(2L, corner);
        HullPoint(corner);
        obb.CopyCorner(3L, corner);
        HullPoint(corner);
        obb.CopyCorner(4L, corner);
        HullPoint(corner);
        obb.CopyCorner(5L, corner);
        HullPoint(corner);
        obb.CopyCorner(6L, corner);
        HullPoint(corner);
        obb.CopyCorner(7L, corner);
        HullPoint(corner);
    }

    /// <summary>
    /// Set the AABB to enclose a limited [ray] (or line segment) that is limited
    /// by [limitMin] and [limitMax].
    /// </summary>
    public void SetRay(RayOfRay ray, double limitMin, double limitMax)
    {
        var o12_ = ray;
        o12_.CopyAt(_min, limitMin);
        o12_.CopyAt(_max, limitMax);
        if (_max.X < _min.X)
        {
            double temp = _max.X;
            _max.X = _min.X;
            _min.X = temp;
        }
        if (_max.Y < _min.Y)
        {
            double temp = _max.Y;
            _max.Y = _min.Y;
            _min.Y = temp;
        }
        if (_max.Z < _min.Z)
        {
            double temp = _max.Z;
            _max.Z = _min.Z;
            _min.Z = temp;
        }
    }

    /// <summary>Copy the [center] and the [halfExtents] of this.</summary>
    public void CopyCenterAndHalfExtents(Vector3OfVector3 center, Vector3OfVector3 halfExtents)
    {
        var o13_ = center;
        o13_.SetFrom(_min);
        o13_.Add(_max);
        o13_.Scale(0.5);
        var o14_ = halfExtents;
        o14_.SetFrom(_max);
        o14_.Sub(_min);
        o14_.Scale(0.5);
    }

    /// <summary>Copy the [center] of this.</summary>
    public void CopyCenter(Vector3OfVector3 center)
    {
        var o15_ = center;
        o15_.SetFrom(_min);
        o15_.Add(_max);
        o15_.Scale(0.5);
    }

    /// <summary>Copy the [min] and [max] from [other] into this.</summary>
    public void CopyFrom(Aabb3OfAabb3 other)
    {
        _min.SetFrom(other._min);
        _max.SetFrom(other._max);
    }

    public void _updateCenterAndHalfExtents()
    {
        CopyCenterAndHalfExtents(_center, _halfExtents);
    }

    /// <summary>Transform this by the transform [t].</summary>
    public void Transform(Matrix4OfMatrix4 t)
    {
        _updateCenterAndHalfExtents();
        var o16_ = t;
        o16_.Transform3(_center);
        o16_.AbsoluteRotate(_halfExtents);
        var o17_ = _min;
        o17_.SetFrom(_center);
        o17_.Sub(_halfExtents);
        var o18_ = _max;
        o18_.SetFrom(_center);
        o18_.Add(_halfExtents);
    }

    /// <summary>Rotate this by the rotation matrix [t].</summary>
    public void Rotate(Matrix4OfMatrix4 t)
    {
        _updateCenterAndHalfExtents();
        t.AbsoluteRotate(_halfExtents);
        var o19_ = _min;
        o19_.SetFrom(_center);
        o19_.Sub(_halfExtents);
        var o20_ = _max;
        o20_.SetFrom(_center);
        o20_.Add(_halfExtents);
    }

    /// <summary>
    /// Create a copy of this that is transformed by the transform [t] and store
    /// it in [out].
    /// </summary>
    public Aabb3OfAabb3 Transformed(Matrix4OfMatrix4 t, Aabb3OfAabb3 @out)
    {
        var o21_ = @out;
        o21_.CopyFrom(this);
        o21_.Transform(t);
        return o21_;
    }

    /// <summary>
    /// Create a copy of this that is rotated by the rotation matrix [t] and
    /// store it in [out].
    /// </summary>
    public Aabb3OfAabb3 Rotated(Matrix4OfMatrix4 t, Aabb3OfAabb3 @out)
    {
        var o22_ = @out;
        o22_.CopyFrom(this);
        o22_.Rotate(t);
        return o22_;
    }

    public void GetPN(Vector3OfVector3 planeNormal, Vector3OfVector3 outP, Vector3OfVector3 outN)
    {
        if (planeNormal.X < 0.0)
        {
            outP.X = _min.X;
            outN.X = _max.X;
        }
        else
        {
            outP.X = _max.X;
            outN.X = _min.X;
        }
        if (planeNormal.Y < 0.0)
        {
            outP.Y = _min.Y;
            outN.Y = _max.Y;
        }
        else
        {
            outP.Y = _max.Y;
            outN.Y = _min.Y;
        }
        if (planeNormal.Z < 0.0)
        {
            outP.Z = _min.Z;
            outN.Z = _max.Z;
        }
        else
        {
            outP.Z = _max.Z;
            outN.Z = _min.Z;
        }
    }

    /// <summary>
    /// Set the min and max of this so that this is a hull of this and
    /// [other].
    /// </summary>
    public void Hull(Aabb3OfAabb3 other)
    {
        Vector3OfVector3.Min(_min, other._min, _min);
        Vector3OfVector3.Max(_max, other._max, _max);
    }

    /// <summary>Set the min and max of this so that this contains [point].</summary>
    public void HullPoint(Vector3OfVector3 point)
    {
        Vector3OfVector3.Min(_min, point, _min);
        Vector3OfVector3.Max(_max, point, _max);
    }

    /// <summary>Return if this contains [other].</summary>
    public bool ContainsAabb3(Aabb3OfAabb3 other)
    {
        var otherMax = other._max;
        var otherMin = other._min;
        return (_min.X < otherMin.X) && (_min.Y < otherMin.Y) && (_min.Z < otherMin.Z) && (_max.X > otherMax.X) && (_max.Y > otherMax.Y) && (_max.Z > otherMax.Z);
    }

    /// <summary>Return if this contains [other].</summary>
    public bool ContainsSphere(SphereOfSphere other)
    {
        var boxExtends = Vector3OfVector3.All(other.Radius);
        var sphereBox = Aabb3OfAabb3.CenterAndHalfExtents(other._center, boxExtends);
        return ContainsAabb3(sphereBox);
    }

    /// <summary>Return if this contains [other].</summary>
    public bool ContainsVector3(Vector3OfVector3 other)
    {
        return (_min.X < other.X) && (_min.Y < other.Y) && (_min.Z < other.Z) && (_max.X > other.X) && (_max.Y > other.Y) && (_max.Z > other.Z);
    }

    /// <summary>Return if this contains [other].</summary>
    public bool ContainsTriangle(TriangleOfTriangle other)
    {
        return ContainsVector3(other._point0) && ContainsVector3(other._point1) && ContainsVector3(other._point2);
    }

    /// <summary>Return if this intersects with [other].</summary>
    public bool IntersectsWithAabb3(Aabb3OfAabb3 other)
    {
        var otherMax = other._max;
        var otherMin = other._min;
        return (_min.X <= otherMax.X) && (_min.Y <= otherMax.Y) && (_min.Z <= otherMax.Z) && (_max.X >= otherMin.X) && (_max.Y >= otherMin.Y) && (_max.Z >= otherMin.Z);
    }

    /// <summary>Return if this intersects with [other].</summary>
    public bool IntersectsWithSphere(SphereOfSphere other)
    {
        var center = other._center;
        double radius = other.Radius;
        double d = 0.0;
        double e = 0.0;
        for (long i = 0; i < 3; ++i)
        {
            if ((e = center[i] - _min[i]) < 0.0)
            {
                if (e < (-radius))
                {
                    return false;
                }
                d = d + e * e;
            }
            else
            {
                if ((e = center[i] - _max[i]) > 0.0)
                {
                    if (e > radius)
                    {
                        return false;
                    }
                    d = d + e * e;
                }
            }
        }
        return d <= radius * radius;
    }

    /// <summary>Return if this intersects with [other].</summary>
    public bool IntersectsWithVector3(Vector3OfVector3 other)
    {
        return (_min.X <= other.X) && (_min.Y <= other.Y) && (_min.Z <= other.Z) && (_max.X >= other.X) && (_max.Y >= other.Y) && (_max.Z >= other.Z);
    }

    /// <summary>
    /// Return if this intersects with [other].
    /// [epsilon] allows the caller to specify a custum eplsilon value that should
    /// be used for the test. If [result] is specified and an intersection is
    /// found, result is modified to contain more details about the type of
    /// intersection.
    /// </summary>
    public bool IntersectsWithTriangle(TriangleOfTriangle other, double epsilon = 0.001, IntersectionResultOfIntersectionResult result = null)
    {
        double p0 = default;
        double p1 = default;
        double p2 = default;
        double r = default;
        double len = default;
        double a = default;
        // This line isn't required if we are using center and half extents to
        // define a aabb
        CopyCenterAndHalfExtents(_aabbCenter, _aabbHalfExtents);
        // Translate triangle as conceptually moving AABB to origin
        var o23_ = _v0;
        o23_.SetFrom(other.Point0);
        o23_.Sub(_aabbCenter);
        var o24_ = _v1;
        o24_.SetFrom(other.Point1);
        o24_.Sub(_aabbCenter);
        var o25_ = _v2;
        o25_.SetFrom(other.Point2);
        o25_.Sub(_aabbCenter);
        // Translate triangle as conceptually moving AABB to origin
        var o26_ = _f0;
        o26_.SetFrom(_v1);
        o26_.Sub(_v0);
        var o27_ = _f1;
        o27_.SetFrom(_v2);
        o27_.Sub(_v1);
        var o28_ = _f2;
        o28_.SetFrom(_v0);
        o28_.Sub(_v2);
        // Test axes a00..a22 (category 3)
        // Test axis a00
        len = _f0.Y * _f0.Y + _f0.Z * _f0.Z;
        if (len > epsilon)
        {
            // Ignore tests on degenerate axes.
            p0 = _v0.Z * _f0.Y - _v0.Y * _f0.Z;
            p2 = _v2.Z * _f0.Y - _v2.Y * _f0.Z;
            r = _aabbHalfExtents[1L] * System.Math.Abs(_f0.Z) + _aabbHalfExtents[2L] * System.Math.Abs(_f0.Y);
            if (System.Math.Max(-System.Math.Max(p0, p2), System.Math.Min(p0, p2)) > r + epsilon)
            {
                return false;
                // Axis is a separating axis
            }
            a = System.Math.Min(p0, p2) - r;
            if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
            {
                result._depth = a;
                _u0.CrossInto(_f0, result.Axis);
            }
        }
        // Test axis a01
        len = _f1.Y * _f1.Y + _f1.Z * _f1.Z;
        if (len > epsilon)
        {
            // Ignore tests on degenerate axes.
            p0 = _v0.Z * _f1.Y - _v0.Y * _f1.Z;
            p1 = _v1.Z * _f1.Y - _v1.Y * _f1.Z;
            r = _aabbHalfExtents[1L] * System.Math.Abs(_f1.Z) + _aabbHalfExtents[2L] * System.Math.Abs(_f1.Y);
            if (System.Math.Max(-System.Math.Max(p0, p1), System.Math.Min(p0, p1)) > r + epsilon)
            {
                return false;
                // Axis is a separating axis
            }
            a = System.Math.Min(p0, p1) - r;
            if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
            {
                result._depth = a;
                _u0.CrossInto(_f1, result.Axis);
            }
        }
        // Test axis a02
        len = _f2.Y * _f2.Y + _f2.Z * _f2.Z;
        if (len > epsilon)
        {
            // Ignore tests on degenerate axes.
            p0 = _v0.Z * _f2.Y - _v0.Y * _f2.Z;
            p1 = _v1.Z * _f2.Y - _v1.Y * _f2.Z;
            r = _aabbHalfExtents[1L] * System.Math.Abs(_f2.Z) + _aabbHalfExtents[2L] * System.Math.Abs(_f2.Y);
            if (System.Math.Max(-System.Math.Max(p0, p1), System.Math.Min(p0, p1)) > r + epsilon)
            {
                return false;
                // Axis is a separating axis
            }
            a = System.Math.Min(p0, p1) - r;
            if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
            {
                result._depth = a;
                _u0.CrossInto(_f2, result.Axis);
            }
        }
        // Test axis a10
        len = _f0.X * _f0.X + _f0.Z * _f0.Z;
        if (len > epsilon)
        {
            // Ignore tests on degenerate axes.
            p0 = _v0.X * _f0.Z - _v0.Z * _f0.X;
            p2 = _v2.X * _f0.Z - _v2.Z * _f0.X;
            r = _aabbHalfExtents[0L] * System.Math.Abs(_f0.Z) + _aabbHalfExtents[2L] * System.Math.Abs(_f0.X);
            if (System.Math.Max(-System.Math.Max(p0, p2), System.Math.Min(p0, p2)) > r + epsilon)
            {
                return false;
                // Axis is a separating axis
            }
            a = System.Math.Min(p0, p2) - r;
            if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
            {
                result._depth = a;
                _u1.CrossInto(_f0, result.Axis);
            }
        }
        // Test axis a11
        len = _f1.X * _f1.X + _f1.Z * _f1.Z;
        if (len > epsilon)
        {
            // Ignore tests on degenerate axes.
            p0 = _v0.X * _f1.Z - _v0.Z * _f1.X;
            p1 = _v1.X * _f1.Z - _v1.Z * _f1.X;
            r = _aabbHalfExtents[0L] * System.Math.Abs(_f1.Z) + _aabbHalfExtents[2L] * System.Math.Abs(_f1.X);
            if (System.Math.Max(-System.Math.Max(p0, p1), System.Math.Min(p0, p1)) > r + epsilon)
            {
                return false;
                // Axis is a separating axis
            }
            a = System.Math.Min(p0, p1) - r;
            if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
            {
                result._depth = a;
                _u1.CrossInto(_f1, result.Axis);
            }
        }
        // Test axis a12
        len = _f2.X * _f2.X + _f2.Z * _f2.Z;
        if (len > epsilon)
        {
            // Ignore tests on degenerate axes.
            p0 = _v0.X * _f2.Z - _v0.Z * _f2.X;
            p1 = _v1.X * _f2.Z - _v1.Z * _f2.X;
            r = _aabbHalfExtents[0L] * System.Math.Abs(_f2.Z) + _aabbHalfExtents[2L] * System.Math.Abs(_f2.X);
            if (System.Math.Max(-System.Math.Max(p0, p1), System.Math.Min(p0, p1)) > r + epsilon)
            {
                return false;
                // Axis is a separating axis
            }
            a = System.Math.Min(p0, p1) - r;
            if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
            {
                result._depth = a;
                _u1.CrossInto(_f2, result.Axis);
            }
        }
        // Test axis a20
        len = _f0.X * _f0.X + _f0.Y * _f0.Y;
        if (len > epsilon)
        {
            // Ignore tests on degenerate axes.
            p0 = _v0.Y * _f0.X - _v0.X * _f0.Y;
            p2 = _v2.Y * _f0.X - _v2.X * _f0.Y;
            r = _aabbHalfExtents[0L] * System.Math.Abs(_f0.Y) + _aabbHalfExtents[1L] * System.Math.Abs(_f0.X);
            if (System.Math.Max(-System.Math.Max(p0, p2), System.Math.Min(p0, p2)) > r + epsilon)
            {
                return false;
                // Axis is a separating axis
            }
            a = System.Math.Min(p0, p2) - r;
            if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
            {
                result._depth = a;
                _u2.CrossInto(_f0, result.Axis);
            }
        }
        // Test axis a21
        len = _f1.X * _f1.X + _f1.Y * _f1.Y;
        if (len > epsilon)
        {
            // Ignore tests on degenerate axes.
            p0 = _v0.Y * _f1.X - _v0.X * _f1.Y;
            p1 = _v1.Y * _f1.X - _v1.X * _f1.Y;
            r = _aabbHalfExtents[0L] * System.Math.Abs(_f1.Y) + _aabbHalfExtents[1L] * System.Math.Abs(_f1.X);
            if (System.Math.Max(-System.Math.Max(p0, p1), System.Math.Min(p0, p1)) > r + epsilon)
            {
                return false;
                // Axis is a separating axis
            }
            a = System.Math.Min(p0, p1) - r;
            if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
            {
                result._depth = a;
                _u2.CrossInto(_f1, result.Axis);
            }
        }
        // Test axis a22
        len = _f2.X * _f2.X + _f2.Y * _f2.Y;
        if (len > epsilon)
        {
            // Ignore tests on degenerate axes.
            p0 = _v0.Y * _f2.X - _v0.X * _f2.Y;
            p1 = _v1.Y * _f2.X - _v1.X * _f2.Y;
            r = _aabbHalfExtents[0L] * System.Math.Abs(_f2.Y) + _aabbHalfExtents[1L] * System.Math.Abs(_f2.X);
            if (System.Math.Max(-System.Math.Max(p0, p1), System.Math.Min(p0, p1)) > r + epsilon)
            {
                return false;
                // Axis is a separating axis
            }
            a = System.Math.Min(p0, p1) - r;
            if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
            {
                result._depth = a;
                _u2.CrossInto(_f2, result.Axis);
            }
        }
        // Test the three axes corresponding to the face normals of AABB b
        // (category 1).
        // Exit if [-e0, e0] and [min(v0.x,v1.x,v2.x), max(v0.x,v1.x,v2.x)] do not
        // overlap
        if (System.Math.Max(_v0.X, System.Math.Max(_v1.X, _v2.X)) < (-_aabbHalfExtents[0L]) || System.Math.Min(_v0.X, System.Math.Min(_v1.X, _v2.X)) > _aabbHalfExtents[0L])
        {
            return false;
        }
        a = System.Math.Min(_v0.X, System.Math.Min(_v1.X, _v2.X)) - _aabbHalfExtents[0L];
        if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
        {
            result._depth = a;
            result.Axis.SetFrom(_u0);
        }
        // ... [-e1, e1] and [min(v0.y,v1.y,v2.y), max(v0.y,v1.y,v2.y)] do not
        // overlap
        if (System.Math.Max(_v0.Y, System.Math.Max(_v1.Y, _v2.Y)) < (-_aabbHalfExtents[1L]) || System.Math.Min(_v0.Y, System.Math.Min(_v1.Y, _v2.Y)) > _aabbHalfExtents[1L])
        {
            return false;
        }
        a = System.Math.Min(_v0.Y, System.Math.Min(_v1.Y, _v2.Y)) - _aabbHalfExtents[1L];
        if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
        {
            result._depth = a;
            result.Axis.SetFrom(_u1);
        }
        // ... [-e2, e2] and [min(v0.z,v1.z,v2.z), max(v0.z,v1.z,v2.z)] do not
        // overlap
        if (System.Math.Max(_v0.Z, System.Math.Max(_v1.Z, _v2.Z)) < (-_aabbHalfExtents[2L]) || System.Math.Min(_v0.Z, System.Math.Min(_v1.Z, _v2.Z)) > _aabbHalfExtents[2L])
        {
            return false;
        }
        a = System.Math.Min(_v0.Z, System.Math.Min(_v1.Z, _v2.Z)) - _aabbHalfExtents[2L];
        if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
        {
            result._depth = a;
            result.Axis.SetFrom(_u2);
        }
        // It seems like that wee need to move the edges before creating the
        // plane
        _v0.Add(_aabbCenter);
        // Test separating axis corresponding to triangle face normal (category 2)
        _f0.CrossInto(_f1, _trianglePlane.Normal);
        _trianglePlane.Constant = _trianglePlane.Normal.Dot(_v0);
        return IntersectsWithPlane(_trianglePlane, result: result);
    }

    /// <summary>Return if this intersects with [other]</summary>
    public bool IntersectsWithPlane(PlaneOfPlane2 other, IntersectionResultOfIntersectionResult result = null)
    {
        // This line is not necessary with a (center, extents) AABB representation
        CopyCenterAndHalfExtents(_aabbCenter, _aabbHalfExtents);
        // Compute the projection interval radius of b onto L(t) = b.c + t * p.n
        double r = _aabbHalfExtents[0L] * System.Math.Abs(other.Normal[0L]) + _aabbHalfExtents[1L] * System.Math.Abs(other.Normal[1L]) + _aabbHalfExtents[2L] * System.Math.Abs(other.Normal[2L]);
        // Compute distance of box center from plane
        double s = other.Normal.Dot(_aabbCenter) - other.Constant;
        // Intersection occurs when distance s falls within [-r,+r] interval
        if (System.Math.Abs(s) <= r)
        {
            double a = s - r;
            if ((result is not null) && ((result._depth is null) || (result._depth.Value) < a))
            {
                result._depth = a;
                result.Axis.SetFrom(other.Normal);
            }
            return true;
        }
        return false;
    }

    /// <summary>
    /// Return `true` if this intersects with [other].
    ///
    /// If [result] is specified and an intersection is
    /// found, result is modified to contain more details about the type of
    /// intersection.
    /// </summary>
    public bool IntersectsWithQuad(QuadOfQuad other, IntersectionResultOfIntersectionResult result = null)
    {
        other.CopyTriangles(_quadTriangle0, _quadTriangle1);
        return IntersectsWithTriangle(_quadTriangle0, result: result) || IntersectsWithTriangle(_quadTriangle1, result: result);
    }
}
