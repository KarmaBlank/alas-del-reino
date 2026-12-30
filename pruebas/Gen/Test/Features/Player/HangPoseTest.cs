// Traducido de test/features/player/hang_pose_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class HangPoseTestLib
{

    public static void MainOf()
    {
        // Ejes de la cámara mirando 60° abajo: el arriba del mundo queda hacia
        // arriba y atrás; el frente de la cámara es +Z.
        var upLookingDown = Vector3.Create(0.0, System.Math.Cos(1.05), -System.Math.Sin(1.05));
        var forward = Vector3.Create(0.0, 0.0, 1.0);
        // El mango del puño en guardia (`HandView._headUp`).
        var grip = Vector3.Create(-0.38, 0.8, 0.45);
        Comprobar.Test("la boca queda arriba mire adonde mire (sin echar)", () =>
        {
            foreach (var up in DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(0.0, 1.0, 0.0),
                upLookingDown,
                Vector3.Create(0.0, System.Math.Cos(-0.8), -System.Math.Sin(-0.8)),
            }))
            {
                var q = HangPose.Level(up, grip, forward);
                Comprobar.Expect(HangPose.Lean(q, up), Comprobar.LessThan(1e-3));
            }
        });
        Comprobar.Test("el asa sigue el mango del puño, nivelada", () =>
        {
            var up = Vector3.Create(0.0, 1.0, 0.0);
            var q = HangPose.Level(up, grip, forward);
            var handle = q.AsRotationMatrix().Transformed(Vector3.Create(1.0, 0.0, 0.0));
            Comprobar.Expect(System.Math.Abs(handle.Dot(up)), Comprobar.LessThan(1e-6));
            var flat = (grip - (up * grip.Dot(up)));
            flat.Normalize();
            Comprobar.Expect(handle.Dot(flat), Comprobar.GreaterThan(0.999));
        });
        Comprobar.Test("al echar, la boca va hacia adelante y un poco abajo", () =>
        {
            var up = Vector3.Create(0.0, 1.0, 0.0);
            var q = HangPose.Level(up, grip, forward, tiltAngle: HangPose.PourAngle);
            var m = HangPose.Mouth(q);
            Comprobar.Expect(m.Dot(forward), Comprobar.GreaterThan(0.95));
            Comprobar.Expect(m.Dot(up), Comprobar.LessThan(0L));
        });
        Comprobar.Test("la inclinación sube, se queda y vuelve a cero", () =>
        {
            Comprobar.Expect(HangPose.Tilt(-1.0), 0L);
            Comprobar.Expect(HangPose.Tilt(0.0), 0L);
            Comprobar.Expect(HangPose.Tilt(0.4), Comprobar.CloseTo(HangPose.PourAngle, 1e-9));
            Comprobar.Expect(HangPose.Tilt(HangPose.PourTime), 0L);
            Comprobar.Expect(HangPose.Tilt(0.1), Comprobar.InExclusiveRange(0L, HangPose.PourAngle));
        });
        Comprobar.Test("solo cuelga el balde", () =>
        {
            Comprobar.Expect(HangPose.Hangs("balde"), Comprobar.IsTrue);
            Comprobar.Expect(HangPose.Hangs("balde_agua"), Comprobar.IsTrue);
            Comprobar.Expect(HangPose.Hangs("espada"), Comprobar.IsFalse);
            Comprobar.Expect(HangPose.Hangs(null), Comprobar.IsFalse);
        });
    }
}
