// Traducido de src/vector_math_64/triangle.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>Defines a triangle by three points.</summary>
public partial class TriangleOfTriangle
{
    public readonly Vector3OfVector3 _point0;
    public readonly Vector3OfVector3 _point1;
    public readonly Vector3OfVector3 _point2;

    /// <summary>Create a new, uninitialized triangle.</summary>
    public TriangleOfTriangle()
    {
        this._point0 = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        this._point1 = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        this._point2 = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
    }

    /// <summary>Create a triangle as a copy of [other].</summary>
    public struct CtorCopy { }
    public TriangleOfTriangle(CtorCopy _, TriangleOfTriangle other)
    {
        this._point0 = Vector3OfVector3.Copy(other._point0);
        this._point1 = Vector3OfVector3.Copy(other._point1);
        this._point2 = Vector3OfVector3.Copy(other._point2);
    }

    /// <summary>Create a triangle by three points.</summary>
    public struct CtorPoints { }
    public TriangleOfTriangle(CtorPoints _, Vector3OfVector3 point0, Vector3OfVector3 point1, Vector3OfVector3 point2)
    {
        this._point0 = Vector3OfVector3.Copy(point0);
        this._point1 = Vector3OfVector3.Copy(point1);
        this._point2 = Vector3OfVector3.Copy(point2);
    }

    /// <summary>The first point of the triangle.</summary>
    public Vector3OfVector3 Point0
    {
        get => _point0;
    }

    /// <summary>The second point of the triangle.</summary>
    public Vector3OfVector3 Point1
    {
        get => _point1;
    }

    /// <summary>The third point of the triangle.</summary>
    public Vector3OfVector3 Point2
    {
        get => _point2;
    }

    /// <summary>Copy the triangle from [other] into this.</summary>
    public void CopyFrom(TriangleOfTriangle other)
    {
        _point0.SetFrom(other._point0);
        _point1.SetFrom(other._point1);
        _point2.SetFrom(other._point2);
    }

    /// <summary>Copy the normal of this into [normal].</summary>
    public void CopyNormalInto(Vector3OfVector3 normal)
    {
        var v0 = Point0.Clone();
        v0.Sub(Point1);
        var o1_ = normal;
        o1_.SetFrom(Point2);
        o1_.Sub(Point1);
        o1_.CrossInto(v0, normal);
        o1_.Normalize();
    }

    /// <summary>Transform this by the transform [t].</summary>
    public void Transform(Matrix4OfMatrix4 t)
    {
        var o2_ = t;
        o2_.Transform3(_point0);
        o2_.Transform3(_point1);
        o2_.Transform3(_point2);
    }

    /// <summary>Translate this by [offset].</summary>
    public void Translate(Vector3OfVector3 offset)
    {
        _point0.Add(offset);
        _point1.Add(offset);
        _point2.Add(offset);
    }
}
