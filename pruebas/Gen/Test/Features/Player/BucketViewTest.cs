// Traducido de test/features/player/bucket_view_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class BucketViewTestLib
{

    /// <summary>
    /// `combate.md` §18.28: el balde en la vista, colgado del asa, medido en
    /// la pantalla (1456 × 819, campo vertical de 50°).
    /// </summary>
    public static void MainOf()
    {
        const double w = 1456.0;
        const double h = 819.0;
        double f = (h / 2L) / System.Math.Tan((25L * System.Math.PI) / 180L);
        Vector2 screen(Vector3 p)
        {
            return Vector2.Create((w / 2L) + ((f * p.X) / p.Z), (h / 2L) - ((f * p.Y) / p.Z));
        }
        // El punto [p] de la malla del balde en los ejes de la cámara.
        Vector3 inView((Quaternion Arm, Vector3 At, Quaternion Item) c, Vector3 p)
        {
            var s = HandView.ViewItemScale;
            var local = Vector3.Create(p.X * s.X, p.Y * s.Y, p.Z * s.Z);
            local.Scale(TravelerBody.Scale);
            var inArm = c.Item.AsRotationMatrix().Transformed(local);
            inArm.Scale(HandView.HandScale);
            return c.At + c.Arm.AsRotationMatrix().Transformed(inArm);
        }
        // Arriba del mundo en la cámara mirando [pitch] rad hacia abajo.
        Vector3 upAt(double pitch)
        {
            return Vector3.Create(0.0, System.Math.Cos(pitch), -System.Math.Sin(pitch));
        }
        const double rim = 0.03;
        var points = DartList<Vector3>.Of(new Vector3[]
        {
            new Vector3(default(Vector3.CtorZero)),
            Vector3.Create(0.0, -rim, 0.0),
            Vector3.Create(0.0, -0.065, 0.0),
            Vector3.Create(0.02, -0.065, 0.0),
            Vector3.Create(-0.02, -0.065, 0.0),
        });
        Comprobar.Test("mirando al frente: el balde entero a la vista, abajo a la derecha", () =>
        {
            (Quaternion Arm, Vector3 At, Quaternion Item) c = HandView.CarryPlace(upAt(0.0), 0.0);
            foreach (var p in points)
            {
                var s = screen(inView(c, p));
                Comprobar.Expect(s.X, Comprobar.InInclusiveRange(w * 0.55, w), reason: $"{D.S(p)} → {D.S(s)}");
                Comprobar.Expect(s.Y, Comprobar.InInclusiveRange(h * 0.45, h), reason: $"{D.S(p)} → {D.S(s)}");
            }
        });
        Comprobar.Test("la boca arriba en el mundo mire adonde mire", () =>
        {
            foreach (double pitch in DartList<double>.Of(new double[] { 0.0, 0.6, 1.1, -0.6 }))
            {
                var up = upAt(pitch);
                (Quaternion Arm, Vector3 At, Quaternion Item) c = HandView.CarryPlace(up, 0.0);
                var mouth = c.Arm.AsRotationMatrix().Transformed(c.Item.AsRotationMatrix().Transformed(Vector3.Create(0.0, 1.0, 0.0)));
                Comprobar.Expect(mouth.Dot(up), Comprobar.GreaterThan(0.999), reason: $"pitch {D.S(pitch)}");
            }
        });
        Comprobar.Test("al echar, la boca va al frente de la cámara", () =>
        {
            var up = upAt(0.0);
            (Quaternion Arm, Vector3 At, Quaternion Item) c = HandView.CarryPlace(up, HangPose.PourAngle);
            var mouth = c.Arm.AsRotationMatrix().Transformed(c.Item.AsRotationMatrix().Transformed(Vector3.Create(0.0, 1.0, 0.0)));
            Comprobar.Expect(mouth.Z, Comprobar.GreaterThan(0.9));
        });
        Comprobar.Test("mirando al suelo (63°) el fondo queda delante, no detrás del ojo", () =>
        {
            (Quaternion Arm, Vector3 At, Quaternion Item) c = HandView.CarryPlace(upAt(1.1), 0.0);
            foreach (var p in points)
            {
                Comprobar.Expect(inView(c, p).Z, Comprobar.GreaterThan(0.1), reason: $"{D.S(p)}");
            }
        });
    }
}
