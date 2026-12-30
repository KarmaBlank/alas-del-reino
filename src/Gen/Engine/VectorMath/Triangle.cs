// Traducido de src/vector_math/triangle.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>Defines a triangle by three points.</summary>
public partial class Triangle
{
    public readonly Vector3 _point0;
    public readonly Vector3 _point1;
    public readonly Vector3 _point2;

    /// <summary>Create a new, uninitialized triangle.</summary>
    public Triangle()
    {
        this._point0 = new Vector3(default(Vector3.CtorZero));
        this._point1 = new Vector3(default(Vector3.CtorZero));
        this._point2 = new Vector3(default(Vector3.CtorZero));
    }

    /// <summary>Create a triangle as a copy of [other].</summary>
    public struct CtorCopy { }
    public Triangle(CtorCopy _, Triangle other)
    {
        this._point0 = Vector3.Copy(other._point0);
        this._point1 = Vector3.Copy(other._point1);
        this._point2 = Vector3.Copy(other._point2);
    }

    /// <summary>Create a triangle by three points.</summary>
    public struct CtorPoints { }
    public Triangle(CtorPoints _, Vector3 point0, Vector3 point1, Vector3 point2)
    {
        this._point0 = Vector3.Copy(point0);
        this._point1 = Vector3.Copy(point1);
        this._point2 = Vector3.Copy(point2);
    }

    /// <summary>The first point of the triangle.</summary>
    public Vector3 Point0
    {
        get => _point0;
    }

    /// <summary>The second point of the triangle.</summary>
    public Vector3 Point1
    {
        get => _point1;
    }

    /// <summary>The third point of the triangle.</summary>
    public Vector3 Point2
    {
        get => _point2;
    }

    /// <summary>Copy the triangle from [other] into this.</summary>
    public void CopyFrom(Triangle other)
    {
        _point0.SetFrom(other._point0);
        _point1.SetFrom(other._point1);
        _point2.SetFrom(other._point2);
    }

    /// <summary>Copy the normal of this into [normal].</summary>
    public void CopyNormalInto(Vector3 normal)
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
    public void Transform(Matrix4 t)
    {
        var o2_ = t;
        o2_.Transform3(_point0);
        o2_.Transform3(_point1);
        o2_.Transform3(_point2);
    }

    /// <summary>Translate this by [offset].</summary>
    public void Translate(Vector3 offset)
    {
        _point0.Add(offset);
        _point1.Add(offset);
        _point2.Add(offset);
    }
}
