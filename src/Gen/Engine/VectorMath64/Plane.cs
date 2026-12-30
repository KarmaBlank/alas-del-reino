// Traducido de src/vector_math_64/plane.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>Defines a plane with a [normal] vector and a [constant].</summary>
public partial class PlaneOfPlane2
{
    public readonly Vector3OfVector3 _normal;
    /// <summary>The constant term in the plane equation.</summary>
    public double Constant;

    /// <summary>Create a plane with a zero [normal] and zero [constant].</summary>
    public PlaneOfPlane2()
    {
        this._normal = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        this.Constant = 0.0;
    }

    /// <summary>Create a plane as a copy of [other].</summary>
    public struct CtorCopy { }
    public PlaneOfPlane2(CtorCopy _, PlaneOfPlane2 other)
    {
        this._normal = Vector3OfVector3.Copy(other._normal);
        this.Constant = other.Constant;
    }

    /// <summary>Create a plane from normal components and a [constant].</summary>
    public struct CtorComponents { }
    public PlaneOfPlane2(CtorComponents _, double x, double y, double z, double constant)
    {
        this.Constant = constant;
        this._normal = Vector3OfVector3.Create(x, y, z);
    }

    /// <summary>Create a plane from a normal vector and a [constant].</summary>
    public struct CtorNormalconstant { }
    public PlaneOfPlane2(CtorNormalconstant _, Vector3OfVector3 normal_, double constant)
    {
        this.Constant = constant;
        this._normal = Vector3OfVector3.Copy(normal_);
    }

    /// <summary>
    /// Find the intersection point between the three planes [a], [b] and [c] and
    /// copy it into [result].
    /// </summary>
    public static void Intersection(PlaneOfPlane2 a, PlaneOfPlane2 b, PlaneOfPlane2 c, Vector3OfVector3 result)
    {
        var cross = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
        b.Normal.CrossInto(c.Normal, cross);
        double f = -a.Normal.Dot(cross);
        var v1 = cross.Scaled(a.Constant);
        c.Normal.CrossInto(a.Normal, cross);
        var v2 = cross.Scaled(b.Constant);
        a.Normal.CrossInto(b.Normal, cross);
        var v3 = cross.Scaled(c.Constant);
        var o1_ = result;
        o1_.X = (v1.X + v2.X + v3.X) / f;
        o1_.Y = (v1.Y + v2.Y + v3.Y) / f;
        o1_.Z = (v1.Z + v2.Z + v3.Z) / f;
    }

    /// <summary>The normal vector of the plane.</summary>
    public Vector3OfVector3 Normal
    {
        get => _normal;
    }

    /// <summary>Copy the [normal] and [constant] from [o] into this.</summary>
    public void CopyFrom(PlaneOfPlane2 o)
    {
        _normal.SetFrom(o._normal);
        Constant = o.Constant;
    }

    /// <summary>Set the normal components and constant term of this plane.</summary>
    public void SetFromComponents(double x, double y, double z, double w)
    {
        _normal.SetValues(x, y, z);
        Constant = w;
    }

    /// <summary>Normalize this plane so that [normal] has unit length.</summary>
    public void Normalize()
    {
        double inverseLength = 1.0 / Normal.Length;
        _normal.Scale(inverseLength);
        Constant *= inverseLength;
    }

    /// <summary>Return the signed distance from [point] to this plane.</summary>
    public double DistanceToVector3(Vector3OfVector3 point)
    {
        return _normal.Dot(point) + Constant;
    }
}
