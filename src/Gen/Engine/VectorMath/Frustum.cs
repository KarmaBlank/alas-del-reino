// Traducido de src/vector_math/frustum.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>Defines a frustum constructed out of six [Plane]s.</summary>
public partial class Frustum
{
    public readonly PlaneOfPlane _plane0;
    public readonly PlaneOfPlane _plane1;
    public readonly PlaneOfPlane _plane2;
    public readonly PlaneOfPlane _plane3;
    public readonly PlaneOfPlane _plane4;
    public readonly PlaneOfPlane _plane5;

    /// <summary>Create a new frustum without initializing its bounds.</summary>
    public Frustum()
    {
        this._plane0 = new PlaneOfPlane();
        this._plane1 = new PlaneOfPlane();
        this._plane2 = new PlaneOfPlane();
        this._plane3 = new PlaneOfPlane();
        this._plane4 = new PlaneOfPlane();
        this._plane5 = new PlaneOfPlane();
    }

    /// <summary>Create a new frustum as a copy of [other].</summary>
    public static Frustum Copy(Frustum other)
    {
        var o1_ = new Frustum();
        o1_.CopyFrom(other);
        return o1_;
    }

    /// <summary>Create a new furstum from a [matrix].</summary>
    public static Frustum Matrix(Matrix4 matrix)
    {
        var o2_ = new Frustum();
        o2_.SetFromMatrix(matrix);
        return o2_;
    }

    /// <summary>The first plane that defines the bounds of this frustum.</summary>
    public PlaneOfPlane Plane0
    {
        get => _plane0;
    }

    /// <summary>The second plane that defines the bounds of this frustum.</summary>
    public PlaneOfPlane Plane1
    {
        get => _plane1;
    }

    /// <summary>The third plane that defines the bounds of this frustum.</summary>
    public PlaneOfPlane Plane2
    {
        get => _plane2;
    }

    /// <summary>The fourth plane that defines the bounds of this frustum.</summary>
    public PlaneOfPlane Plane3
    {
        get => _plane3;
    }

    /// <summary>The fifth plane that defines the bounds of this frustum.</summary>
    public PlaneOfPlane Plane4
    {
        get => _plane4;
    }

    /// <summary>The sixed plane that defines the bounds of this frustum.</summary>
    public PlaneOfPlane Plane5
    {
        get => _plane5;
    }

    /// <summary>Copy the [other] frustum into this.</summary>
    public void CopyFrom(Frustum other)
    {
        _plane0.CopyFrom(other._plane0);
        _plane1.CopyFrom(other._plane1);
        _plane2.CopyFrom(other._plane2);
        _plane3.CopyFrom(other._plane3);
        _plane4.CopyFrom(other._plane4);
        _plane5.CopyFrom(other._plane5);
    }

    /// <summary>Set this from [matrix].</summary>
    public void SetFromMatrix(Matrix4 matrix)
    {
        float[] me = matrix.Storage;
        double me0 = (double)me[0];
        double me1 = (double)me[1];
        double me2 = (double)me[2];
        double me3 = (double)me[3];
        double me4 = (double)me[4];
        double me5 = (double)me[5];
        double me6 = (double)me[6];
        double me7 = (double)me[7];
        double me8 = (double)me[8];
        double me9 = (double)me[9];
        double me10 = (double)me[10];
        double me11 = (double)me[11];
        double me12 = (double)me[12];
        double me13 = (double)me[13];
        double me14 = (double)me[14];
        double me15 = (double)me[15];
        var o3_ = _plane0;
        o3_.SetFromComponents(me3 - me0, me7 - me4, me11 - me8, me15 - me12);
        o3_.Normalize();
        var o4_ = _plane1;
        o4_.SetFromComponents(me3 + me0, me7 + me4, me11 + me8, me15 + me12);
        o4_.Normalize();
        var o5_ = _plane2;
        o5_.SetFromComponents(me3 + me1, me7 + me5, me11 + me9, me15 + me13);
        o5_.Normalize();
        var o6_ = _plane3;
        o6_.SetFromComponents(me3 - me1, me7 - me5, me11 - me9, me15 - me13);
        o6_.Normalize();
        var o7_ = _plane4;
        o7_.SetFromComponents(me3 - me2, me7 - me6, me11 - me10, me15 - me14);
        o7_.Normalize();
        var o8_ = _plane5;
        o8_.SetFromComponents(me3 + me2, me7 + me6, me11 + me10, me15 + me14);
        o8_.Normalize();
    }

    /// <summary>Check if this contains a [point].</summary>
    public bool ContainsVector3(Vector3 point)
    {
        if (_plane0.DistanceToVector3(point) < 0.0)
        {
            return false;
        }
        if (_plane1.DistanceToVector3(point) < 0.0)
        {
            return false;
        }
        if (_plane2.DistanceToVector3(point) < 0.0)
        {
            return false;
        }
        if (_plane3.DistanceToVector3(point) < 0.0)
        {
            return false;
        }
        if (_plane4.DistanceToVector3(point) < 0.0)
        {
            return false;
        }
        if (_plane5.DistanceToVector3(point) < 0.0)
        {
            return false;
        }
        return true;
    }

    /// <summary>Check if this intersects with [aabb].</summary>
    public bool IntersectsWithAabb3(Aabb3 aabb)
    {
        if (_intersectsWithAabb3CheckPlane(aabb, _plane0))
        {
            return false;
        }
        if (_intersectsWithAabb3CheckPlane(aabb, _plane1))
        {
            return false;
        }
        if (_intersectsWithAabb3CheckPlane(aabb, _plane2))
        {
            return false;
        }
        if (_intersectsWithAabb3CheckPlane(aabb, _plane3))
        {
            return false;
        }
        if (_intersectsWithAabb3CheckPlane(aabb, _plane4))
        {
            return false;
        }
        if (_intersectsWithAabb3CheckPlane(aabb, _plane5))
        {
            return false;
        }
        return true;
    }

    /// <summary>Check if this intersects with [sphere].</summary>
    public bool IntersectsWithSphere(Sphere sphere)
    {
        double negativeRadius = -sphere.Radius;
        var center = sphere.Center;
        if (_plane0.DistanceToVector3(center) < negativeRadius)
        {
            return false;
        }
        if (_plane1.DistanceToVector3(center) < negativeRadius)
        {
            return false;
        }
        if (_plane2.DistanceToVector3(center) < negativeRadius)
        {
            return false;
        }
        if (_plane3.DistanceToVector3(center) < negativeRadius)
        {
            return false;
        }
        if (_plane4.DistanceToVector3(center) < negativeRadius)
        {
            return false;
        }
        if (_plane5.DistanceToVector3(center) < negativeRadius)
        {
            return false;
        }
        return true;
    }

    /// <summary>Calculate the corners of this and write them into [corner0] to</summary>
    public void CalculateCorners(Vector3 corner0, Vector3 corner1, Vector3 corner2, Vector3 corner3, Vector3 corner4, Vector3 corner5, Vector3 corner6, Vector3 corner7)
    {
        PlaneOfPlane.Intersection(_plane0, _plane2, _plane4, corner0);
        PlaneOfPlane.Intersection(_plane0, _plane3, _plane4, corner1);
        PlaneOfPlane.Intersection(_plane0, _plane3, _plane5, corner2);
        PlaneOfPlane.Intersection(_plane0, _plane2, _plane5, corner3);
        PlaneOfPlane.Intersection(_plane1, _plane2, _plane4, corner4);
        PlaneOfPlane.Intersection(_plane1, _plane3, _plane4, corner5);
        PlaneOfPlane.Intersection(_plane1, _plane3, _plane5, corner6);
        PlaneOfPlane.Intersection(_plane1, _plane2, _plane5, corner7);
    }

    public bool _intersectsWithAabb3CheckPlane(Aabb3 aabb, PlaneOfPlane plane)
    {
        double outPx = default;
        double outPy = default;
        double outPz = default;
        double outNx = default;
        double outNy = default;
        double outNz = default;
        if (plane._normal.X < 0.0)
        {
            outPx = aabb.Min.X;
            outNx = aabb.Max.X;
        }
        else
        {
            outPx = aabb.Max.X;
            outNx = aabb.Min.X;
        }
        if (plane._normal.Y < 0.0)
        {
            outPy = aabb.Min.Y;
            outNy = aabb.Max.Y;
        }
        else
        {
            outPy = aabb.Max.Y;
            outNy = aabb.Min.Y;
        }
        if (plane._normal.Z < 0.0)
        {
            outPz = aabb.Min.Z;
            outNz = aabb.Max.Z;
        }
        else
        {
            outPz = aabb.Max.Z;
            outNz = aabb.Min.Z;
        }
        double d1 = plane._normal.X * outPx + plane._normal.Y * outPy + plane._normal.Z * outPz + plane.Constant;
        double d2 = plane._normal.X * outNx + plane._normal.Y * outNy + plane._normal.Z * outNz + plane.Constant;
        return d1 < 0L && d2 < 0L;
    }
}
