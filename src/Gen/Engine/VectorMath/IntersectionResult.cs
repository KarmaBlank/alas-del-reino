// Traducido de src/vector_math/intersection_result.dart.
#nullable disable
namespace Worldloom.Engine.VectorMath;


/// <summary>Defines a result of an intersection test.</summary>
public partial class IntersectionResult
{
    public double? _depth;
    /// <summary>The [axis] of the intersection.</summary>
    public readonly Vector3 Axis = new Vector3(default(Vector3.CtorZero));

    /// <summary>Creates a new mutable result instance, with no initial values.</summary>
    public IntersectionResult()
    {
    }

    /// <summary>The penetration depth of the intersection.</summary>
    public double? Depth
    {
        get => _depth;
    }
}
