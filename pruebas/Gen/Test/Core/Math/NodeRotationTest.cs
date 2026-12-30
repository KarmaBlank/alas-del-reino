// Traducido de test/core/math/node_rotation_test.dart.
#nullable disable
namespace Worldloom.Test.Core.Math;

public static partial class NodeRotationTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("rotateLikeNode gira como Matrix4.compose (rotated, al revés)", () =>
        {
            var rng = new DartRandom(11L);
            Vector3 any()
            {
                return Vector3.Create(rng.NextDouble() - 0.5, rng.NextDouble() - 0.5, rng.NextDouble() - 0.5);
            }
            for (long i = 0; i < 40; i++)
            {
                var q = Quaternion.AxisAngle(D.Also(any(), o1_ => { o1_.Normalize(); }), rng.NextDouble() * 3L);
                var v = any();
                var node = Matrix4.Compose(new Vector3(default(Vector3.CtorZero)), q, Vector3.All(1.0));
                Comprobar.Expect(NodeRotationLib.RotateLikeNode(q, v).DistanceTo(node.Transformed3(v.Clone())), Comprobar.LessThan(1e-5));
                // rotated gira con el conjugado: por eso no se mezcla con nodos.
                Comprobar.Expect(q.Rotated(v).DistanceTo(NodeRotationLib.RotateLikeNode(q.Conjugated(), v)), Comprobar.LessThan(1e-5));
            }
        });
    }
}
