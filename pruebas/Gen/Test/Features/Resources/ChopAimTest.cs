// Traducido de test/features/resources/chop_aim_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class ChopAimTestLib
{

    /// <summary>
    /// El hacha que ves es la que pega (`recursos.md` §5.18): con el blanco
    /// donde el aviso lo ofrece, el filo dibujado llega a la corteza.
    /// </summary>
    public static void MainOf()
    {
        var up = Vector3.Create(0.0, 1.0, 0.0);
        // Los pies en el origen.
        const double eyeY = 0.12;
        const double chestY = 0.12;
        Vector3 eye()
        {
            return Vector3.Create(0.0, eyeY + TravelerBody.EyeAboveCenter(), 0.0);
        }
        Vector3 chest()
        {
            return Vector3.Create(0.0, chestY + TravelerBody.ChestAboveCenter, 0.0);
        }
        // El punto del eje frente al filo en el último contacto.
        Vector3 touched = default;
        // A cuánto de la corteza queda el filo al tocar (u); null si no toca.
        double? strike(Vector3 a, Vector3 b, double radius, Vector3 aim, double fov = 100.0, double turn = 0.0, bool down = false)
        {
            var bark = ChopAim.Bark(a, b, radius, aim, eye());
            double? s = ChopAim.Step(eye(), bark, up);
            if (s is null)
            {
                return null;
            }
            var flat = Vector3.Create(bark.X, 0.0, bark.Z);
            flat.Normalize();
            var e = eye() + (flat * s.Value);
            Matrix3 frame(Vector3 look2)
            {
                var f = look2.Normalized();
                var u = (up - (f * up.Dot(f)));
                u.Normalize();
                return Matrix3.Columns(D.Also(u.Cross(f), o1_ => { o1_.Normalize(); }), u, f);
            }
            var look = aim - eye();
            var cam = frame(look);
            double k = HandView.ViewStretch((fov * System.Math.PI) / 180L);
            var v = bark - e;
            var at = cam.Transposed().Transformed(v);
            var p = new ChopPose();
            ChopSwing.Pose(ChopSwing.ImpactAt, false, p);
            var (n0, n1) = HandView.AxeEdge(p, overhead: down);
            var mid = (n0 + n1);
            mid.Scale(0.5);
            var shift = Vector3.Create((at.X / k) - mid.X, (at.Y / k) - mid.Y, at.Z - mid.Z);
            look = Matrix4.RotationY(turn).Transformed3(look);
            var seen = frame(look);
            for (long i = 0; i <= 240; i++)
            {
                double t = ChopSwing.CutFrom + (((ChopSwing.CutTo - ChopSwing.CutFrom) * i) / 240L);
                ChopSwing.Pose(t, false, p);
                var (c, d) = HandView.AxeEdge(p, shift: shift, stretch: k, overhead: down);
                var (x, y, _) = ChopBlade.ClosestSegments(seen.Transformed(c) + e, seen.Transformed(d) + e, a, b);
                double gap = x.DistanceTo(y) - radius;
                if (gap <= 0.02)
                {
                    touched = y;
                    return gap;
                }
            }
            return null;
        }
        Comprobar.Test("árbol en pie: donde el aviso lo ofrece, el filo llega", () =>
        {
            foreach (double r in DartList<double>.Of(new double[] { 0.05, 0.1, 0.22 }))
            {
                for (double side = 0.2; side <= ChopTuning.TreeReach; side += 0.1)
                {
                    foreach (double h in DartList<double>.Of(new double[] { 0.05, 0.2, 0.35, 0.5 }))
                    {
                        foreach (double fov in DartList<double>.Of(new double[] { 65.0, 100.0 }))
                        {
                            double z = side + r;
                            double? gap = strike(Vector3.Create(0.0, 0.0, z), Vector3.Create(0.0, 3.0, z), r, Vector3.Create(0.0, h, z), fov: fov);
                            Comprobar.Expect(gap, Comprobar.IsNotNull, reason: $"r {D.S(r)} a {D.S(side)} alto {D.S(h)} fov {D.S(fov)}");
                            Comprobar.Expect(System.Math.Abs(gap.Value), Comprobar.LessThanOrEqualTo(0.02));
                        }
                    }
                }
            }
        });
        Comprobar.Test("tronco caído y tocón: donde el aviso los ofrece, el filo llega", () =>
        {
            foreach (double r in DartList<double>.Of(new double[] { 0.05, 0.12, 0.2 }))
            {
                for (double z = 0.25 + r; z < 0.9; z += 0.05)
                {
                    foreach (double turn in DartList<double>.Of(new double[] { 0.0, 0.8, System.Math.PI / 2L }))
                    {
                        var c = Vector3.Create(0.0, r, z);
                        // De corrido, el extremo no pasa por encima del viajero.
                        var half = Vector3.Create(System.Math.Cos(turn), 0.0, System.Math.Sin(turn)) * ((turn == 0) ? 0.6 : 0.15);
                        if (chest().DistanceTo(c) - r > TravelerBody.Reach)
                        {
                            continue;
                        }
                        Comprobar.Expect(strike(c - half, c + half, r, c, down: true), Comprobar.IsNotNull, reason: $"tronco r {D.S(r)} a {D.S(z)} giro {D.S(turn)}");
                        // Atravesado: donde apuntas, no en la otra punta.
                        if (turn == 0)
                        {
                            Comprobar.Expect(System.Math.Abs(touched.X), Comprobar.LessThan(0.12));
                        }
                    }
                    var top = Vector3.Create(0.0, 0.2, z);
                    if (chest().DistanceTo(top) - r > TravelerBody.Reach)
                    {
                        continue;
                    }
                    Comprobar.Expect(strike(Vector3.Create(0.0, 0.0, z), top, r, Vector3.Create(0.0, 0.1, z)), Comprobar.IsNotNull, reason: $"tocón r {D.S(r)} a {D.S(z)}");
                }
            }
        });
        Comprobar.Test("lejos no llega, y girando de golpe pasa de largo", () =>
        {
            var far = Vector3.Create(0.0, 0.0, 1.6);
            Comprobar.Expect(strike(far, far + (up * 3.0), 0.1, far + (up * 0.3)), Comprobar.IsNull);
            var near = Vector3.Create(0.0, 0.0, 0.6);
            Comprobar.Expect(strike(near, near + (up * 3.0), 0.1, near + (up * 0.3)), Comprobar.IsNotNull);
            Comprobar.Expect(strike(near, near + (up * 3.0), 0.1, near + (up * 0.3), turn: 1.4), Comprobar.IsNull);
        });
        Comprobar.Test("al tocar, el filo queda clavado y después rebota", () =>
        {
            var p = new ChopPose();
            const double at = 0.31;
            double sweep = ChopSwing.SweepAt(at);
            foreach (double t in DartList<double>.Of(new double[] { at, at + 0.02, at + ChopSwing.Stuck }))
            {
                ChopSwing.Pose(t, true, p, hitAt: at);
                Comprobar.Expect(p.Sweep, Comprobar.CloseTo(sweep, 1e-9));
            }
            ChopSwing.Pose(at + 0.15, true, p, hitAt: at);
            Comprobar.Expect(System.Math.Abs((p.Sweep - sweep)), Comprobar.GreaterThan(0.01));
        });
    }
}
