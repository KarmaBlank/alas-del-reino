// Traducido de test/features/creatures/chain_rotate_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class ChainRotateTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("rotateAbout lleva una normal a la otra y conserva los largos", () =>
        {
            var c = new VerletChain(segmentLengths: DartList<double>.Of(new double[] { 1.0, 1.0 }), radii: DartList<double>.Of(new double[] { 0.1, 0.1, 0.1 }));
            for (long i = 0; i < 3; i++)
            {
                c.Pos[i * 3 + 1] = (double)i;
            }
            var to = Vector3.Create(1.0, 1.0, 0.0);
            to.Normalize();
            c.RotateAbout(new Vector3(default(Vector3.CtorZero)), Quaternion.FromTwoVectors(to, Vector3.Create(0.0, 1.0, 0.0)));
            Comprobar.Expect(c.Point(2L).DistanceTo(to * 2.0), Comprobar.LessThan(1e-6));
            Comprobar.Expect(c.Point(1L).DistanceTo(to), Comprobar.LessThan(1e-6));
        });
    }
}
