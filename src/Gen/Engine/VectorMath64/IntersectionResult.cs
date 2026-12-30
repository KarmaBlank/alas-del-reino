// Traducido de src/vector_math_64/intersection_result.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath64;


/// <summary>Defines a result of an intersection test.</summary>
public partial class IntersectionResultOfIntersectionResult
{
    public double? _depth;
    /// <summary>The [axis] of the intersection.</summary>
    public readonly Vector3OfVector3 Axis = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));

    /// <summary>Creates a new mutable result instance, with no initial values.</summary>
    public IntersectionResultOfIntersectionResult()
    {
    }

    /// <summary>The penetration depth of the intersection.</summary>
    public double? Depth
    {
        get => _depth;
    }
}
