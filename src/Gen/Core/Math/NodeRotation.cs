// Traducido de core/math/node_rotation.dart.
#nullable disable
namespace Worldloom.Core.Math;

public static partial class NodeRotationLib
{

    /// <summary>
    /// Gira [v] con [q] **como gira el motor** un nodo con `Node.rotation = q`
    /// (`Matrix4.compose`).
    ///
    /// Ojo: en vector_math `Quaternion.rotated` gira al revés que su propia
    /// matriz (`asRotationMatrix`). Mezclar los dos (posición con `rotated`,
    /// giro con `Node.rotation`) pone las cosas en otro lugar: así se rompieron
    /// los aros de los santuarios (`coop_loop.md` §4.1). Para cuentas que van
    /// a un nodo, usar esto.
    /// </summary>
    public static Vector3 RotateLikeNode(Quaternion q, Vector3 v)
    {
        return q.AsRotationMatrix().Transformed(v);
    }
}
