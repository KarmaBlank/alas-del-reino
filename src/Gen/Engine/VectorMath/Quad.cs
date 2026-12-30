// Traducido de src/vector_math/quad.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>Defines a quad by four points.</summary>
public partial class Quad
{
    public readonly Vector3 _point0;
    public readonly Vector3 _point1;
    public readonly Vector3 _point2;
    public readonly Vector3 _point3;

    /// <summary>Create a new, uninitialized quad.</summary>
    public Quad()
    {
        this._point0 = new Vector3(default(Vector3.CtorZero));
        this._point1 = new Vector3(default(Vector3.CtorZero));
        this._point2 = new Vector3(default(Vector3.CtorZero));
        this._point3 = new Vector3(default(Vector3.CtorZero));
    }

    /// <summary>Create a quad as a copy of [other].</summary>
    public struct CtorCopy { }
    public Quad(CtorCopy _, Quad other)
    {
        this._point0 = Vector3.Copy(other._point0);
        this._point1 = Vector3.Copy(other._point1);
        this._point2 = Vector3.Copy(other._point2);
        this._point3 = Vector3.Copy(other._point3);
    }

    /// <summary>Create a quad by four points.</summary>
    public struct CtorPoints { }
    public Quad(CtorPoints _, Vector3 point0, Vector3 point1, Vector3 point2, Vector3 point3)
    {
        this._point0 = Vector3.Copy(point0);
        this._point1 = Vector3.Copy(point1);
        this._point2 = Vector3.Copy(point2);
        this._point3 = Vector3.Copy(point3);
    }

    /// <summary>The first point of the quad.</summary>
    public Vector3 Point0
    {
        get => _point0;
    }

    /// <summary>The second point of the quad.</summary>
    public Vector3 Point1
    {
        get => _point1;
    }

    /// <summary>The third point of the quad.</summary>
    public Vector3 Point2
    {
        get => _point2;
    }

    /// <summary>The fourth point of the quad.</summary>
    public Vector3 Point3
    {
        get => _point3;
    }

    /// <summary>Copy the quad from [other] into this.</summary>
    public void CopyFrom(Quad other)
    {
        _point0.SetFrom(other._point0);
        _point1.SetFrom(other._point1);
        _point2.SetFrom(other._point2);
        _point3.SetFrom(other._point3);
    }

    /// <summary>Copy the normal of this into [normal].</summary>
    public void CopyNormalInto(Vector3 normal)
    {
        var v0 = _point0.Clone();
        v0.Sub(_point1);
        var o1_ = normal;
        o1_.SetFrom(_point2);
        o1_.Sub(_point1);
        o1_.CrossInto(v0, normal);
        o1_.Normalize();
    }

    /// <summary>Copies the two triangles that define this.</summary>
    public void CopyTriangles(Triangle triangle0, Triangle triangle1)
    {
        triangle0._point0.SetFrom(_point0);
        triangle0._point1.SetFrom(_point1);
        triangle0._point2.SetFrom(_point2);
        triangle1._point0.SetFrom(_point0);
        triangle1._point1.SetFrom(_point3);
        triangle1._point2.SetFrom(_point2);
    }

    /// <summary>Transform this by the transform [t].</summary>
    public void Transform(Matrix4 t)
    {
        var o2_ = t;
        o2_.Transform3(_point0);
        o2_.Transform3(_point1);
        o2_.Transform3(_point2);
        o2_.Transform3(_point3);
    }

    /// <summary>Translate this by [offset].</summary>
    public void Translate(Vector3 offset)
    {
        _point0.Add(offset);
        _point1.Add(offset);
        _point2.Add(offset);
        _point3.Add(offset);
    }

    /// <summary>Returns a printable string</summary>
    public override string ToString()
    {
        return ($"[0] {D.S(_point0)}\n[1] {D.S(_point1)}\n" + $"[2] {D.S(_point2)}\n[3] {D.S(_point3)}\n");
    }

    /// <summary>Check if two quad are the same.</summary>
    public override bool Equals(object other)
    {
        return (other is Quad) && (D.Eq(_point3, ((Quad)other)._point3)) && (D.Eq(_point2, ((Quad)other)._point2)) && (D.Eq(_point1, ((Quad)other)._point1)) && (D.Eq(_point0, ((Quad)other)._point0));
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(_point0, _point1, _point2, _point3));
    }

    public static bool operator ==(Quad a, Quad b) => D.Eq(a, b);
    public static bool operator !=(Quad a, Quad b) => !D.Eq(a, b);
}
