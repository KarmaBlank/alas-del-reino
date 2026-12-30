// Traducido de test/features/combat/arrow_pose_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class ArrowPoseTestLib
{

    /// <summary>
    /// Dueño, 2026-12-15: «a veces queda clavada pero girada en vertical».
    /// 20 tiros desde varios ángulos a una diana: la clavada apunta siempre
    /// como la velocidad del impacto y las plumas (+Y) quedan del lado de
    /// arriba del planeta, sin giro al azar.
    /// </summary>
    public static void MainOf()
    {
        const double r = 1000.0;
        var center = Vector3.Create(0.0, r + 0.5, 0.0);
        Comprobar.Test("20 tiros: la clavada mira como la velocidad del impacto, sin voltearse", () =>
        {
            var f = new ArrowFlight();
            var rand = new DartRandom(3L);
            long shots = 0;
            for (long i = 0; i < 20; i++)
            {
                double yaw = ((double)i / 20) * 2L * System.Math.PI;
                double dist = 3L + rand.NextDouble() * 15L;
                double lift = rand.NextDouble() * 2.5 - 0.3;
                var from = center + Vector3.Create(System.Math.Cos(yaw) * dist, lift, System.Math.Sin(yaw) * dist);
                double draw = 0.85 + ((0.15 * (D.Mod(i, 3))) / 2L);
                f.Shoot(from, ArrowFlight.AimFor(from, center, draw), draw);
                (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)? hit = default;
                for (long k = 0; k < 600 && (hit is null); k++)
                {
                    var hits = f.Step((double)1L / 60L, ground: (Vector3 _1) => r, targets: DartList<(Vector3 Center, string Key, double Radius)>.Of(new (Vector3 Center, string Key, double Radius)[]
                    {
                        (Center: center, Key: "diana", Radius: 0.3),
                    }));
                    if (hits.IsNotEmpty)
                    {
                        hit = (((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface))(object)hits.First);
                    }
                }
                Comprobar.Expect(hit, Comprobar.IsNotNull, reason: $"tiro {i}");
                Comprobar.Expect(hit.Value.Key, "diana", reason: $"tiro {i}: {D.S(hit.Value.At)} draw {D.S(draw)} dist {D.S(dist)} lift {D.S(lift)}");
                shots++;
                var a = hit.Value.Arrow;
                var v = a.Velocity.Normalized();
                var q = ArrowPose.Rotation(a.Velocity, a.Position);
                var m = q.AsRotationMatrix();
                var z = m.Transformed(Vector3.Create(0.0, 0.0, 1.0));
                var y = m.Transformed(Vector3.Create(0.0, 1.0, 0.0));
                Comprobar.Expect(z.Dot(v), Comprobar.CloseTo(1L, 1e-6), reason: $"tiro {i}: la punta");
                // Las plumas, del lado de arriba (nunca volteadas).
                var up = a.Position.Normalized();
                Comprobar.Expect(y.Dot(up), Comprobar.GreaterThanOrEqualTo(-1e-9), reason: $"tiro {i}");
                Comprobar.Expect(y.Dot(z), Comprobar.CloseTo(0L, 1e-6));
                // Siempre igual para la misma entrada (no se recalcula distinto).
                var again = ArrowPose.Rotation(a.Velocity.Clone(), a.Position.Clone());
                Comprobar.Expect(again.AsRotationMatrix().Transformed(Vector3.Create(0.0, 1.0, 0.0)).DistanceTo(y), Comprobar.LessThan(1e-9));
                // Clavada no cambia: otro paso la deja igual.
                var before = a.Velocity.Clone();
                f.Step((double)1L / 60L, ground: (Vector3 _1) => r);
                Comprobar.Expect(a.Velocity, before);
            }
            Comprobar.Expect(shots, 20L);
        });
        Comprobar.Test("vertical (hacia abajo) no se rompe", () =>
        {
            var at = Vector3.Create(0.0, r, 0.0);
            var q = ArrowPose.Rotation(Vector3.Create(0.0, -1.0, 0.0), at);
            Comprobar.Expect(q.AsRotationMatrix().Transformed(Vector3.Create(0.0, 0.0, 1.0)).Y, Comprobar.CloseTo(-1L, 1e-6));
        });
    }
}
