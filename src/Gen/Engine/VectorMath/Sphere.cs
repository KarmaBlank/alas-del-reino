// Traducido de src/vector_math/sphere.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>Defines a sphere with a [center] and a [radius].</summary>
public partial class Sphere
{
    public readonly Vector3 _center;
    /// <summary>The [radius] of the sphere.</summary>
    public double Radius;

    /// <summary>Create a new, uninitialized sphere.</summary>
    public Sphere()
    {
        this._center = new Vector3(default(Vector3.CtorZero));
        this.Radius = 0.0;
    }

    /// <summary>Create a sphere as a copy of [other].</summary>
    public struct CtorCopy { }
    public Sphere(CtorCopy _, Sphere other)
    {
        this._center = Vector3.Copy(other._center);
        this.Radius = other.Radius;
    }

    /// <summary>Create a sphere from a [center] and a [radius].</summary>
    public struct CtorCenterRadius { }
    public Sphere(CtorCenterRadius _, Vector3 center, double radius)
    {
        this.Radius = radius;
        this._center = Vector3.Copy(center);
    }

    /// <summary>The [center] of the sphere.</summary>
    public Vector3 Center
    {
        get => _center;
    }

    /// <summary>Copy the sphere from [other] into this.</summary>
    public void CopyFrom(Sphere other)
    {
        _center.SetFrom(other._center);
        Radius = other.Radius;
    }

    /// <summary>Return if this contains [other].</summary>
    public bool ContainsVector3(Vector3 other)
    {
        return other.DistanceToSquared(Center) < Radius * Radius;
    }

    /// <summary>Return if this intersects with [other].</summary>
    public bool IntersectsWithVector3(Vector3 other)
    {
        return other.DistanceToSquared(Center) <= Radius * Radius;
    }

    /// <summary>Return if this intersects with [other].</summary>
    public bool IntersectsWithSphere(Sphere other)
    {
        double radiusSum = Radius + other.Radius;
        return other.Center.DistanceToSquared(Center) <= (radiusSum * radiusSum);
    }
}
