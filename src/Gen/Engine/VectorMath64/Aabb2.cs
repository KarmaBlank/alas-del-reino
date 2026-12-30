// Traducido de src/vector_math_64/aabb2.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>
/// Defines a 2-dimensional axis-aligned bounding box between a [min] and a
/// [max] position.
/// </summary>
public partial class Aabb2OfAabb2
{
    public static readonly Vector2OfVector2 _center = new Vector2OfVector2(default(Vector2OfVector2.CtorZero));
    public static readonly Vector2OfVector2 _halfExtents = new Vector2OfVector2(default(Vector2OfVector2.CtorZero));
    public readonly Vector2OfVector2 _min;
    public readonly Vector2OfVector2 _max;

    /// <summary>Create a new AABB with [min] and [max] set to the origin.</summary>
    public Aabb2OfAabb2()
    {
        this._min = new Vector2OfVector2(default(Vector2OfVector2.CtorZero));
        this._max = new Vector2OfVector2(default(Vector2OfVector2.CtorZero));
    }

    /// <summary>Create a new AABB as a copy of [other].</summary>
    public struct CtorCopy { }
    public Aabb2OfAabb2(CtorCopy _, Aabb2OfAabb2 other)
    {
        this._min = Vector2OfVector2.Copy(other._min);
        this._max = Vector2OfVector2.Copy(other._max);
    }

    /// <summary>Create a new AABB with a [min] and [max].</summary>
    public struct CtorMinMax { }
    public Aabb2OfAabb2(CtorMinMax _, Vector2OfVector2 min, Vector2OfVector2 max)
    {
        this._min = Vector2OfVector2.Copy(min);
        this._max = Vector2OfVector2.Copy(max);
    }

    /// <summary>
    /// Constructs [Aabb2] with a min/max storage that views given [buffer]
    /// starting at [offset]. [offset] has to be multiple of
    /// [Float64List.bytesPerElement].
    /// </summary>
    public struct CtorFromBuffer { }
    public Aabb2OfAabb2(CtorFromBuffer _, DartBuffer buffer, long offset)
    {
        this._min = new Vector2OfVector2(default(Vector2OfVector2.CtorFromBuffer), buffer, offset);
        this._max = new Vector2OfVector2(default(Vector2OfVector2.CtorFromBuffer), buffer, offset + 8L * 2);
    }

    /// <summary>Create a new AABB with a [center] and [halfExtents].</summary>
    public static Aabb2OfAabb2 CenterAndHalfExtents(Vector2OfVector2 center, Vector2OfVector2 halfExtents)
    {
        var o1_ = new Aabb2OfAabb2();
        o1_.SetCenterAndHalfExtents(center, halfExtents);
        return o1_;
    }

    /// <summary>The minimum point defining the AABB.</summary>
    public Vector2OfVector2 Min
    {
        get => _min;
    }

    /// <summary>The maximum point defining the AABB.</summary>
    public Vector2OfVector2 Max
    {
        get => _max;
    }

    /// <summary>The center of the AABB.</summary>
    public Vector2OfVector2 Center
    {
        get
        {
            var o2_ = _min.Clone();
            o2_.Add(_max);
            o2_.Scale(0.5);
            return o2_;
        }
    }

    /// <summary>Set the AABB by a [center] and [halfExtents].</summary>
    public void SetCenterAndHalfExtents(Vector2OfVector2 center, Vector2OfVector2 halfExtents)
    {
        var o3_ = _min;
        o3_.SetFrom(center);
        o3_.Sub(halfExtents);
        var o4_ = _max;
        o4_.SetFrom(center);
        o4_.Add(halfExtents);
    }

    /// <summary>Copy the [center] and the [halfExtents] of this.</summary>
    public void CopyCenterAndHalfExtents(Vector2OfVector2 center, Vector2OfVector2 halfExtents)
    {
        var o5_ = center;
        o5_.SetFrom(_min);
        o5_.Add(_max);
        o5_.Scale(0.5);
        var o6_ = halfExtents;
        o6_.SetFrom(_max);
        o6_.Sub(_min);
        o6_.Scale(0.5);
    }

    /// <summary>Copy the [min] and [max] from [other] into this.</summary>
    public void CopyFrom(Aabb2OfAabb2 other)
    {
        _min.SetFrom(other._min);
        _max.SetFrom(other._max);
    }

    public void _updateCenterAndHalfExtents()
    {
        CopyCenterAndHalfExtents(_center, _halfExtents);
    }

    /// <summary>Transform this by the transform [t].</summary>
    public void Transform(Matrix3OfMatrix3 t)
    {
        _updateCenterAndHalfExtents();
        var o7_ = t;
        o7_.Transform2(_center);
        o7_.AbsoluteRotate2(_halfExtents);
        var o8_ = _min;
        o8_.SetFrom(_center);
        o8_.Sub(_halfExtents);
        var o9_ = _max;
        o9_.SetFrom(_center);
        o9_.Add(_halfExtents);
    }

    /// <summary>Rotate this by the rotation matrix [t].</summary>
    public void Rotate(Matrix3OfMatrix3 t)
    {
        _updateCenterAndHalfExtents();
        t.AbsoluteRotate2(_halfExtents);
        var o10_ = _min;
        o10_.SetFrom(_center);
        o10_.Sub(_halfExtents);
        var o11_ = _max;
        o11_.SetFrom(_center);
        o11_.Add(_halfExtents);
    }

    /// <summary>
    /// Create a copy of this that is transformed by the transform [t] and store
    /// it in [out].
    /// </summary>
    public Aabb2OfAabb2 Transformed(Matrix3OfMatrix3 t, Aabb2OfAabb2 @out)
    {
        var o12_ = @out;
        o12_.CopyFrom(this);
        o12_.Transform(t);
        return o12_;
    }

    /// <summary>
    /// Create a copy of this that is rotated by the rotation matrix [t] and
    /// store it in [out].
    /// </summary>
    public Aabb2OfAabb2 Rotated(Matrix3OfMatrix3 t, Aabb2OfAabb2 @out)
    {
        var o13_ = @out;
        o13_.CopyFrom(this);
        o13_.Rotate(t);
        return o13_;
    }

    /// <summary>
    /// Set the min and max of this so that this is a hull of this and
    /// [other].
    /// </summary>
    public void Hull(Aabb2OfAabb2 other)
    {
        Vector2OfVector2.Min(_min, other._min, _min);
        Vector2OfVector2.Max(_max, other._max, _max);
    }

    /// <summary>Set the min and max of this so that this contains [point].</summary>
    public void HullPoint(Vector2OfVector2 point)
    {
        Vector2OfVector2.Min(_min, point, _min);
        Vector2OfVector2.Max(_max, point, _max);
    }

    /// <summary>Return if this contains [other].</summary>
    public bool ContainsAabb2(Aabb2OfAabb2 other)
    {
        var otherMax = other._max;
        var otherMin = other._min;
        return (_min.X < otherMin.X) && (_min.Y < otherMin.Y) && (_max.Y > otherMax.Y) && (_max.X > otherMax.X);
    }

    /// <summary>Return if this contains [other].</summary>
    public bool ContainsVector2(Vector2OfVector2 other)
    {
        return (_min.X < other.X) && (_min.Y < other.Y) && (_max.X > other.X) && (_max.Y > other.Y);
    }

    /// <summary>Return if this intersects with [other].</summary>
    public bool IntersectsWithAabb2(Aabb2OfAabb2 other)
    {
        var otherMax = other._max;
        var otherMin = other._min;
        return (_min.X <= otherMax.X) && (_min.Y <= otherMax.Y) && (_max.X >= otherMin.X) && (_max.Y >= otherMin.Y);
    }

    /// <summary>Return if this intersects with [other].</summary>
    public bool IntersectsWithVector2(Vector2OfVector2 other)
    {
        return (_min.X <= other.X) && (_min.Y <= other.Y) && (_max.X >= other.X) && (_max.Y >= other.Y);
    }
}
