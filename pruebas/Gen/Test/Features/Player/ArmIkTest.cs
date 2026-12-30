// Traducido de test/features/player/arm_ik_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class ArmIkTestLib
{

    /// <summary>
    /// La mano según los giros, como la arma el modelo: hombro → codo a
    /// (0, −upper, 0) → mano a (0, −lower, 0).
    /// </summary>
    public static Vector3 HandOf(Vector3 shoulder, Quaternion s, Quaternion e)
    {
        var elbow = Vector3.Create(0.0, -ArmIk.Upper, 0.0);
        elbow.ApplyQuaternion(s);
        var fore = Vector3.Create(0.0, -ArmIk.Lower, 0.0);
        fore.ApplyQuaternion(s * e);
        return shoulder + elbow + fore;
    }

    public static void MainOf()
    {
        var shoulder = Vector3.Create(-0.04, 0.072, 0.0);
        Comprobar.Test("la mano llega al blanco que alcanza (§17.9)", () =>
        {
            foreach (var t in DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(-0.03, 0.06, 0.06),
                Vector3.Create(0.0, 0.1, 0.05),
                Vector3.Create(-0.07, 0.02, 0.03),
                Vector3.Create(-0.02, 0.01, 0.05),
            }))
            {
                var s = ArmIk.Solve(shoulder, t, Vector3.Create(-1.0, -1.0, -0.5));
                var h = ArmIkTestLib.HandOf(shoulder, s.Shoulder, s.Elbow);
                Comprobar.Expect(h.DistanceTo(t), Comprobar.LessThan(1e-4), reason: $"{D.S(t)}");
                Comprobar.Expect(s.Hand.DistanceTo(t), Comprobar.LessThan(1e-4));
            }
        });
        Comprobar.Test("lejos: estirado hacia el blanco", () =>
        {
            var t = shoulder + Vector3.Create(0.0, 0.0, 1.0);
            var s = ArmIk.Solve(shoulder, t, Vector3.Create(-1.0, -1.0, -0.5));
            var h = ArmIkTestLib.HandOf(shoulder, s.Shoulder, s.Elbow);
            Comprobar.Expect(h.Z, Comprobar.GreaterThan(0.085));
            Comprobar.Expect((h - shoulder).Normalized().Dot(Vector3.Create(0.0, 0.0, 1.0)), Comprobar.GreaterThan(0.999));
        });
        Comprobar.Test("el codo sale hacia el polo", () =>
        {
            var t = Vector3.Create(-0.03, 0.07, 0.05);
            var s = ArmIk.Solve(shoulder, t, Vector3.Create(-1.0, -1.0, -0.5));
            var elbow = shoulder + (D.Also(Vector3.Create(0.0, -ArmIk.Upper, 0.0), o1_ => { o1_.ApplyQuaternion(s.Shoulder); }));
            var mid = (shoulder + t) * 0.5;
            Comprobar.Expect((elbow - mid).Dot(Vector3.Create(-1.0, -1.0, -0.5)), Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("el objeto apunta por donde se pide", () =>
        {
            var s = ArmIk.Solve(shoulder, Vector3.Create(-0.03, 0.06, 0.06), Vector3.Create(-1.0, -1.0, -0.5));
            var along = Vector3.Create(0.3, 0.8, 0.5);
            along.Normalize();
            var wide = Vector3.Create(1.0, 0.0, 0.0);
            var q = ArmIk.Item(s.Forearm, along, wide);
            var down = Vector3.Create(0.0, -1.0, 0.0);
            down.ApplyQuaternion(s.Forearm * q);
            Comprobar.Expect(down.Dot(along), Comprobar.CloseTo(1L, 1e-6));
            var x = Vector3.Create(1.0, 0.0, 0.0);
            x.ApplyQuaternion(s.Forearm * q);
            Comprobar.Expect(System.Math.Abs(x.Dot(along)), Comprobar.LessThan(1e-6));
            Comprobar.Expect(x.X, Comprobar.GreaterThan(0L));
        });
    }
}
