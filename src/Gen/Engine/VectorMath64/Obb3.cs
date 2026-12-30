// Traducido de src/vector_math_64/obb3.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>
/// Defines a 3-dimensional oriented bounding box defined with a [center],
/// [halfExtents] and axes.
/// </summary>
public partial class Obb3OfObb3
{
    // Avoid allocating these instance on every call to intersectsWithObb3
    [System.ThreadStatic] static Matrix3OfMatrix3 _rOwn; [System.ThreadStatic] static bool _rHas;
    public static Matrix3OfMatrix3 _r
    {
        get { if (!_rHas) { _rOwn = new Matrix3OfMatrix3(default(Matrix3OfMatrix3.CtorZero)); _rHas = true; } return _rOwn; }
        set { _rOwn = value; _rHas = true; }
    }
    [System.ThreadStatic] static Matrix3OfMatrix3 _absROwn; [System.ThreadStatic] static bool _absRHas;
    public static Matrix3OfMatrix3 _absR
    {
        get { if (!_absRHas) { _absROwn = new Matrix3OfMatrix3(default(Matrix3OfMatrix3.CtorZero)); _absRHas = true; } return _absROwn; }
        set { _absROwn = value; _absRHas = true; }
    }
    [System.ThreadStatic] static Vector3OfVector3 _tOwn; [System.ThreadStatic] static bool _tHas;
    public static Vector3OfVector3 _t
    {
        get { if (!_tHas) { _tOwn = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _tHas = true; } return _tOwn; }
        set { _tOwn = value; _tHas = true; }
    }
    // Avoid allocating these instance on every call to intersectsWithTriangle
    [System.ThreadStatic] static TriangleOfTriangle _triangleOwn; [System.ThreadStatic] static bool _triangleHas;
    public static TriangleOfTriangle _triangle
    {
        get { if (!_triangleHas) { _triangleOwn = new TriangleOfTriangle(); _triangleHas = true; } return _triangleOwn; }
        set { _triangleOwn = value; _triangleHas = true; }
    }
    [System.ThreadStatic] static Aabb3OfAabb3 _aabb3Own; [System.ThreadStatic] static bool _aabb3Has;
    public static Aabb3OfAabb3 _aabb3
    {
        get { if (!_aabb3Has) { _aabb3Own = new Aabb3OfAabb3(); _aabb3Has = true; } return _aabb3Own; }
        set { _aabb3Own = value; _aabb3Has = true; }
    }
    [System.ThreadStatic] static Vector3OfVector3 _zeroVectorOwn; [System.ThreadStatic] static bool _zeroVectorHas;
    public static Vector3OfVector3 _zeroVector
    {
        get { if (!_zeroVectorHas) { _zeroVectorOwn = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _zeroVectorHas = true; } return _zeroVectorOwn; }
        set { _zeroVectorOwn = value; _zeroVectorHas = true; }
    }
    // Avoid allocating these instance on every call to intersectsWithVector3
    [System.ThreadStatic] static Vector3OfVector3 _vectorOwn; [System.ThreadStatic] static bool _vectorHas;
    public static Vector3OfVector3 _vector
    {
        get { if (!_vectorHas) { _vectorOwn = new Vector3OfVector3(default(Vector3OfVector3.CtorZero)); _vectorHas = true; } return _vectorOwn; }
        set { _vectorOwn = value; _vectorHas = true; }
    }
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
    public readonly Vector3OfVector3 _center;
    public readonly Vector3OfVector3 _halfExtents;
    public readonly Vector3OfVector3 _axis0;
    public readonly Vector3OfVector3 _axis1;
    public readonly Vector3OfVector3 _axis2;

    /// <summary>Create a new OBB with erverything set to zero.</summary>
    public Obb3OfObb3()
    {
        this._center = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        this._halfExtents = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        this._axis0 = Vector3OfVector3.Create(1.0, 0.0, 0.0);
        this._axis1 = Vector3OfVector3.Create(0.0, 1.0, 0.0);
        this._axis2 = Vector3OfVector3.Create(0.0, 0.0, 1.0);
    }

    /// <summary>Create a new OBB as a copy of [other].</summary>
    public struct CtorCopy { }
    public Obb3OfObb3(CtorCopy _, Obb3OfObb3 other)
    {
        this._center = Vector3OfVector3.Copy(other._center);
        this._halfExtents = Vector3OfVector3.Copy(other._halfExtents);
        this._axis0 = Vector3OfVector3.Copy(other._axis0);
        this._axis1 = Vector3OfVector3.Copy(other._axis1);
        this._axis2 = Vector3OfVector3.Copy(other._axis2);
    }

    /// <summary>Create a new OBB using [center], [halfExtents] and axis.</summary>
    public struct CtorCenterExtentsAxes { }
    public Obb3OfObb3(CtorCenterExtentsAxes _, Vector3OfVector3 center, Vector3OfVector3 halfExtents, Vector3OfVector3 axis0, Vector3OfVector3 axis1, Vector3OfVector3 axis2)
    {
        this._center = Vector3OfVector3.Copy(center);
        this._halfExtents = Vector3OfVector3.Copy(halfExtents);
        this._axis0 = Vector3OfVector3.Copy(axis0);
        this._axis1 = Vector3OfVector3.Copy(axis1);
        this._axis2 = Vector3OfVector3.Copy(axis2);
    }

    /// <summary>The center of the OBB.</summary>
    public Vector3OfVector3 Center
    {
        get => _center;
    }

    /// <summary>The half extends of the OBB.</summary>
    public Vector3OfVector3 HalfExtents
    {
        get => _halfExtents;
    }

    /// <summary>The first axis of the OBB.</summary>
    public Vector3OfVector3 Axis0
    {
        get => _axis0;
    }

    /// <summary>The second axis of the OBB.</summary>
    public Vector3OfVector3 Axis1
    {
        get => _axis1;
    }

    /// <summary>The third axis of the OBB.</summary>
    public Vector3OfVector3 Axis2
    {
        get => _axis2;
    }

    /// <summary>Copy from [other] into this.</summary>
    public void CopyFrom(Obb3OfObb3 other)
    {
        _center.SetFrom(other._center);
        _halfExtents.SetFrom(other._halfExtents);
        _axis0.SetFrom(other._axis0);
        _axis1.SetFrom(other._axis1);
        _axis2.SetFrom(other._axis2);
    }

    /// <summary>Copy from this into [other].</summary>
    public void CopyInto(Obb3OfObb3 other)
    {
        other._center.SetFrom(_center);
        other._halfExtents.SetFrom(_halfExtents);
        other._axis0.SetFrom(_axis0);
        other._axis1.SetFrom(_axis1);
        other._axis2.SetFrom(_axis2);
    }

    /// <summary>Reset the rotation of this.</summary>
    public void ResetRotation()
    {
        _axis0.SetValues(1.0, 0.0, 0.0);
        _axis1.SetValues(0.0, 1.0, 0.0);
        _axis2.SetValues(0.0, 0.0, 1.0);
    }

    /// <summary>Translate this by [offset].</summary>
    public void Translate(Vector3OfVector3 offset)
    {
        _center.Add(offset);
    }

    /// <summary>Rotate this by the rotation matrix [t].</summary>
    public void Rotate(Matrix3OfMatrix3 t)
    {
        var o1_ = t;
        o1_.Transform(D.Also(_axis0, o2_ => { o2_.Scale(_halfExtents.X); }));
        o1_.Transform(D.Also(_axis1, o3_ => { o3_.Scale(_halfExtents.Y); }));
        o1_.Transform(D.Also(_axis2, o4_ => { o4_.Scale(_halfExtents.Z); }));
        var o5_ = _halfExtents;
        o5_.X = _axis0.Normalize();
        o5_.Y = _axis1.Normalize();
        o5_.Z = _axis2.Normalize();
    }

    /// <summary>Transform this by the transform [t].</summary>
    public void Transform(Matrix4OfMatrix4 t)
    {
        var o6_ = t;
        o6_.Transform3(_center);
        o6_.Rotate3(D.Also(_axis0, o7_ => { o7_.Scale(_halfExtents.X); }));
        o6_.Rotate3(D.Also(_axis1, o8_ => { o8_.Scale(_halfExtents.Y); }));
        o6_.Rotate3(D.Also(_axis2, o9_ => { o9_.Scale(_halfExtents.Z); }));
        var o10_ = _halfExtents;
        o10_.X = _axis0.Normalize();
        o10_.Y = _axis1.Normalize();
        o10_.Z = _axis2.Normalize();
    }

    /// <summary>Store the corner with [cornerIndex] in [corner].</summary>
    public void CopyCorner(long cornerIndex, Vector3OfVector3 corner)
    {
        corner.SetFrom(_center);
        switch (cornerIndex)
        {
            case 0:
                var o11_ = corner;
                o11_.AddScaled(_axis0, -_halfExtents.X);
                o11_.AddScaled(_axis1, -_halfExtents.Y);
                o11_.AddScaled(_axis2, -_halfExtents.Z);
                break;
            case 1:
                var o12_ = corner;
                o12_.AddScaled(_axis0, -_halfExtents.X);
                o12_.AddScaled(_axis1, -_halfExtents.Y);
                o12_.AddScaled(_axis2, _halfExtents.Z);
                break;
            case 2:
                var o13_ = corner;
                o13_.AddScaled(_axis0, -_halfExtents.X);
                o13_.AddScaled(_axis1, _halfExtents.Y);
                o13_.AddScaled(_axis2, -_halfExtents.Z);
                break;
            case 3:
                var o14_ = corner;
                o14_.AddScaled(_axis0, -_halfExtents.X);
                o14_.AddScaled(_axis1, _halfExtents.Y);
                o14_.AddScaled(_axis2, _halfExtents.Z);
                break;
            case 4:
                var o15_ = corner;
                o15_.AddScaled(_axis0, _halfExtents.X);
                o15_.AddScaled(_axis1, -_halfExtents.Y);
                o15_.AddScaled(_axis2, -_halfExtents.Z);
                break;
            case 5:
                var o16_ = corner;
                o16_.AddScaled(_axis0, _halfExtents.X);
                o16_.AddScaled(_axis1, -_halfExtents.Y);
                o16_.AddScaled(_axis2, _halfExtents.Z);
                break;
            case 6:
                var o17_ = corner;
                o17_.AddScaled(_axis0, _halfExtents.X);
                o17_.AddScaled(_axis1, _halfExtents.Y);
                o17_.AddScaled(_axis2, -_halfExtents.Z);
                break;
            case 7:
                var o18_ = corner;
                o18_.AddScaled(_axis0, _halfExtents.X);
                o18_.AddScaled(_axis1, _halfExtents.Y);
                o18_.AddScaled(_axis2, _halfExtents.Z);
                break;
        }
    }

    /// <summary>
    /// Find the closest point [q] on the OBB to the point [p] and store it in
    /// [q].
    /// </summary>
    public void ClosestPointTo(Vector3OfVector3 p, Vector3OfVector3 q)
    {
        var d = p - _center;
        q.SetFrom(_center);
        double dist = d.Dot(_axis0);
        dist = D.Clamp((double)dist, -_halfExtents.X, _halfExtents.X);
        q.AddScaled(_axis0, dist);
        dist = d.Dot(_axis1);
        dist = D.Clamp((double)dist, -_halfExtents.Y, _halfExtents.Y);
        q.AddScaled(_axis1, dist);
        dist = d.Dot(_axis2);
        dist = D.Clamp((double)dist, -_halfExtents.Z, _halfExtents.Z);
        q.AddScaled(_axis2, dist);
    }

    /// <summary>Check for intersection between this and [other].</summary>
    public bool IntersectsWithObb3(Obb3OfObb3 other, double epsilon = 0.001)
    {
        // Compute rotation matrix expressing other in this's coordinate frame
        var o19_ = _r;
        o19_.SetEntry(0L, 0L, _axis0.Dot(other._axis0));
        o19_.SetEntry(1L, 0L, _axis1.Dot(other._axis0));
        o19_.SetEntry(2L, 0L, _axis2.Dot(other._axis0));
        o19_.SetEntry(0L, 1L, _axis0.Dot(other._axis1));
        o19_.SetEntry(1L, 1L, _axis1.Dot(other._axis1));
        o19_.SetEntry(2L, 1L, _axis2.Dot(other._axis1));
        o19_.SetEntry(0L, 2L, _axis0.Dot(other._axis2));
        o19_.SetEntry(1L, 2L, _axis1.Dot(other._axis2));
        o19_.SetEntry(2L, 2L, _axis2.Dot(other._axis2));
        // Compute translation vector t
        var o20_ = _t;
        o20_.SetFrom(other._center);
        o20_.Sub(_center);
        // Bring translation into this's coordinate frame
        _t.SetValues(_t.Dot(_axis0), _t.Dot(_axis1), _t.Dot(_axis2));
        // Compute common subexpressions. Add in an epsilon term to
        // counteract arithmetic errors when two edges are parallel and
        // their cross product is (near) null.
        for (long i = 0; i < 3; i++)
        {
            for (long j = 0; j < 3; j++)
            {
                _absR.SetEntry(i, j, System.Math.Abs(_r.Entry(i, j)) + epsilon);
            }
        }
        double ra = default;
        double rb = default;
        // Test axes L = A0, L = A1, L = A2
        for (long i = 0; i < 3; i++)
        {
            ra = _halfExtents[i];
            rb = other._halfExtents[0L] * _absR.Entry(i, 0L) + other._halfExtents[1L] * _absR.Entry(i, 1L) + other._halfExtents[2L] * _absR.Entry(i, 2L);
            if (System.Math.Abs(_t[i]) > ra + rb)
            {
                return false;
            }
        }
        // Test axes L = B0, L = B1, L = B2
        for (long i = 0; i < 3; i++)
        {
            ra = _halfExtents[0L] * _absR.Entry(0L, i) + _halfExtents[1L] * _absR.Entry(1L, i) + _halfExtents[2L] * _absR.Entry(2L, i);
            rb = other._halfExtents[i];
            if (System.Math.Abs((_t[0L] * _r.Entry(0L, i) + _t[1L] * _r.Entry(1L, i) + _t[2L] * _r.Entry(2L, i))) > ra + rb)
            {
                return false;
            }
        }
        // Test axis L = A0 x B0
        ra = _halfExtents[1L] * _absR.Entry(2L, 0L) + _halfExtents[2L] * _absR.Entry(1L, 0L);
        rb = other._halfExtents[1L] * _absR.Entry(0L, 2L) + other._halfExtents[2L] * _absR.Entry(0L, 1L);
        if (System.Math.Abs((_t[2L] * _r.Entry(1L, 0L) - _t[1L] * _r.Entry(2L, 0L))) > ra + rb)
        {
            return false;
        }
        // Test axis L = A0 x B1
        ra = _halfExtents[1L] * _absR.Entry(2L, 1L) + _halfExtents[2L] * _absR.Entry(1L, 1L);
        rb = other._halfExtents[0L] * _absR.Entry(0L, 2L) + other._halfExtents[2L] * _absR.Entry(0L, 0L);
        if (System.Math.Abs((_t[2L] * _r.Entry(1L, 1L) - _t[1L] * _r.Entry(2L, 1L))) > ra + rb)
        {
            return false;
        }
        // Test axis L = A0 x B2
        ra = _halfExtents[1L] * _absR.Entry(2L, 2L) + _halfExtents[2L] * _absR.Entry(1L, 2L);
        rb = other._halfExtents[0L] * _absR.Entry(0L, 1L) + other._halfExtents[1L] * _absR.Entry(0L, 0L);
        if (System.Math.Abs((_t[2L] * _r.Entry(1L, 2L) - _t[1L] * _r.Entry(2L, 2L))) > ra + rb)
        {
            return false;
        }
        // Test axis L = A1 x B0
        ra = _halfExtents[0L] * _absR.Entry(2L, 0L) + _halfExtents[2L] * _absR.Entry(0L, 0L);
        rb = other._halfExtents[1L] * _absR.Entry(1L, 2L) + other._halfExtents[2L] * _absR.Entry(1L, 1L);
        if (System.Math.Abs((_t[0L] * _r.Entry(2L, 0L) - _t[2L] * _r.Entry(0L, 0L))) > ra + rb)
        {
            return false;
        }
        // Test axis L = A1 x B1
        ra = _halfExtents[0L] * _absR.Entry(2L, 1L) + _halfExtents[2L] * _absR.Entry(0L, 1L);
        rb = other._halfExtents[0L] * _absR.Entry(1L, 2L) + other._halfExtents[2L] * _absR.Entry(1L, 0L);
        if (System.Math.Abs((_t[0L] * _r.Entry(2L, 1L) - _t[2L] * _r.Entry(0L, 1L))) > ra + rb)
        {
            return false;
        }
        // Test axis L = A1 x B2
        ra = _halfExtents[0L] * _absR.Entry(2L, 2L) + _halfExtents[2L] * _absR.Entry(0L, 2L);
        rb = other._halfExtents[0L] * _absR.Entry(1L, 1L) + other._halfExtents[1L] * _absR.Entry(1L, 0L);
        if (System.Math.Abs((_t[0L] * _r.Entry(2L, 2L) - _t[2L] * _r.Entry(0L, 2L))) > ra + rb)
        {
            return false;
        }
        // Test axis L = A2 x B0
        ra = _halfExtents[0L] * _absR.Entry(1L, 0L) + _halfExtents[1L] * _absR.Entry(0L, 0L);
        rb = other._halfExtents[1L] * _absR.Entry(2L, 2L) + other._halfExtents[2L] * _absR.Entry(2L, 1L);
        if (System.Math.Abs((_t[1L] * _r.Entry(0L, 0L) - _t[0L] * _r.Entry(1L, 0L))) > ra + rb)
        {
            return false;
        }
        // Test axis L = A2 x B1
        ra = _halfExtents[0L] * _absR.Entry(1L, 1L) + _halfExtents[1L] * _absR.Entry(0L, 1L);
        rb = other._halfExtents[0L] * _absR.Entry(2L, 2L) + other._halfExtents[2L] * _absR.Entry(2L, 0L);
        if (System.Math.Abs((_t[1L] * _r.Entry(0L, 1L) - _t[0L] * _r.Entry(1L, 1L))) > ra + rb)
        {
            return false;
        }
        // Test axis L = A2 x B2
        ra = _halfExtents[0L] * _absR.Entry(1L, 2L) + _halfExtents[1L] * _absR.Entry(0L, 2L);
        rb = other._halfExtents[0L] * _absR.Entry(2L, 1L) + other._halfExtents[1L] * _absR.Entry(2L, 0L);
        if (System.Math.Abs((_t[1L] * _r.Entry(0L, 2L) - _t[0L] * _r.Entry(1L, 2L))) > ra + rb)
        {
            return false;
        }
        // Since no separating axis is found, the OBBs must be intersecting
        return true;
    }

    /// <summary>Return if this intersects with [other]</summary>
    public bool IntersectsWithTriangle(TriangleOfTriangle other, IntersectionResultOfIntersectionResult result = null)
    {
        _triangle.CopyFrom(other);
        var o21_ = _triangle.Point0;
        o21_.Sub(_center);
        o21_.SetValues(_triangle.Point0.Dot(Axis0), _triangle.Point0.Dot(Axis1), _triangle.Point0.Dot(Axis2));
        var o22_ = _triangle.Point1;
        o22_.Sub(_center);
        o22_.SetValues(_triangle.Point1.Dot(Axis0), _triangle.Point1.Dot(Axis1), _triangle.Point1.Dot(Axis2));
        var o23_ = _triangle.Point2;
        o23_.Sub(_center);
        o23_.SetValues(_triangle.Point2.Dot(Axis0), _triangle.Point2.Dot(Axis1), _triangle.Point2.Dot(Axis2));
        _aabb3.SetCenterAndHalfExtents(_zeroVector, _halfExtents);
        return _aabb3.IntersectsWithTriangle(_triangle, result: result);
    }

    /// <summary>Return if this intersects with [other]</summary>
    public bool IntersectsWithVector3(Vector3OfVector3 other)
    {
        var o24_ = _vector;
        o24_.SetFrom(other);
        o24_.Sub(_center);
        o24_.SetValues(_vector.Dot(Axis0), _vector.Dot(Axis1), _vector.Dot(Axis2));
        _aabb3.SetCenterAndHalfExtents(_zeroVector, _halfExtents);
        return _aabb3.IntersectsWithVector3(_vector);
    }

    /// <summary>Return if this intersects with [other]</summary>
    public bool IntersectsWithQuad(QuadOfQuad other, IntersectionResultOfIntersectionResult result = null)
    {
        other.CopyTriangles(_quadTriangle0, _quadTriangle1);
        return IntersectsWithTriangle(_quadTriangle0, result: result) || IntersectsWithTriangle(_quadTriangle1, result: result);
    }
}
