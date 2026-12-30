// Traducido de test/features/player/weapon_view_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class WeaponViewTestLib
{

    /// <summary>
    /// `combate.md` §18.23: las armas en la vista con su propio campo de
    /// visión (65°), medidas en la pantalla (1456 × 819).
    /// </summary>
    public static void MainOf()
    {
        const double w = 1456.0;
        const double h = 819.0;
        double f = (h / 2L) / System.Math.Tan(HandView.ViewFov / 2L);
        Vector2 screen(Vector3 p)
        {
            return Vector2.Create((w / 2L) + ((f * p.X) / p.Z), (h / 2L) - ((f * p.Y) / p.Z));
        }
        const double s = 1.8;
        Comprobar.Test("las manos se ven como con 65° sea cual sea el campo del mundo", () =>
        {
            Comprobar.Expect(HandView.ViewStretch(HandView.ViewFov), Comprobar.CloseTo(1L, 1e-9));
            // Con 100° se estiran ~1,87 (antes todo se veía a menos de la mitad).
            Comprobar.Expect(HandView.ViewStretch((100L * System.Math.PI) / 180L), Comprobar.CloseTo(1.87, 0.01));
            // Un punto estirado con 100° cae donde caía con 65°.
            var p = Vector3.Create(0.1, -0.08, 0.2);
            double k = HandView.ViewStretch(1.745329);
            double t100 = System.Math.Tan((50L * System.Math.PI) / 180L);
            Comprobar.Expect((p.X * k) / (p.Z * t100), Comprobar.CloseTo(p.X / (p.Z * System.Math.Tan(HandView.ViewFov / 2L)), 1e-3));
        });
        Comprobar.Test(("en reposo (§18.25): el puño casi en la esquina, la punta a la " + "derecha de la mira y el círculo de la mira libre"), () =>
        {
            (Quaternion Arm, Vector3 At, Quaternion Item) r = HandView.RightPlace(WeaponPose.Rest);
            var fist = screen(r.At);
            Comprobar.Expect(fist.X, Comprobar.InInclusiveRange(w * 0.72, w * 0.88));
            Comprobar.Expect(fist.Y, Comprobar.InInclusiveRange(h * 0.88, h * 1.02));
            // La espada: 0,112 de malla por −Y del arma.
            double len = 0.112 * s * HandView.HandScale * HandView.ViewItemScale.Y;
            var dir = Vector3.Create(0.0, -1.0, 0.0);
            dir.ApplyQuaternion(r.Arm * r.Item);
            var tip = screen(r.At + (dir * len));
            Comprobar.Expect(tip.X, Comprobar.InInclusiveRange(w * 0.58, w * 0.72));
            Comprobar.Expect(tip.Y, Comprobar.InInclusiveRange(h * 0.35, h * 0.55));
            // Toda la hoja fuera del círculo de la mira (15 % del alto).
            for (long i = 0; i <= 10; i++)
            {
                var p = screen(r.At + (dir * ((len * i) / 10L)));
                Comprobar.Expect(p.DistanceTo(Vector2.Create(w / 2L, h / 2L)), Comprobar.GreaterThan(0.15 * h), reason: $"tramo {i}");
            }
            // Inclinada 25–45° hacia el centro y con la punta algo adelante.
            double lean = (System.Math.Atan2(fist.X - tip.X, fist.Y - tip.Y) * 180L) / System.Math.PI;
            Comprobar.Expect(lean, Comprobar.InInclusiveRange(25L, 45L));
            Comprobar.Expect(dir.Z, Comprobar.InInclusiveRange(0.2, 0.6));
            // La cara plana de la hoja (su Z) mira a la cámara, no el filo.
            var face = Vector3.Create(0.0, 0.0, 1.0);
            face.ApplyQuaternion(r.Arm * r.Item);
            Comprobar.Expect(System.Math.Abs(face.Z), Comprobar.GreaterThan(0.6));
            // El antebrazo sale por el borde (corto, no cruza la pantalla).
            var elbow = Vector3.Create(0.0, 0.0, -1.0);
            elbow.ApplyQuaternion(r.Arm);
            var @out = screen(r.At + (elbow * 0.12));
            Comprobar.Expect(@out.X > w || @out.Y > h, Comprobar.IsTrue);
        });
        Comprobar.Test("lo de la derecha es más grueso que en el cuerpo", () =>
        {
            var g = HandView.ViewItemScale;
            Comprobar.Expect(g.Y, Comprobar.GreaterThanOrEqualTo(1L));
            Comprobar.Expect(g.X, Comprobar.GreaterThanOrEqualTo(g.Y));
            Comprobar.Expect(g.Z, Comprobar.GreaterThan(g.Y));
            // Lo largo se acorta para no pasar por la mira.
            Comprobar.Expect(HandView.ViewFit.Get("vista-mandoble"), Comprobar.LessThan(1L));
        });
        Comprobar.Test(("el escudo: en guardia abajo a la izquierda; al bloquear al centro, " + "tapando la mitad de abajo con el borde bajo la mira"), () =>
        {
            double r = 0.05 * s * HandView.HandScale;
            (Quaternion Arm, Vector3 At, Quaternion Item) rest = HandView.ShieldPlace(0.0, 0.0);
            (Quaternion Arm, Vector3 At, Quaternion Item) up = HandView.ShieldPlace(1.0, 0.0);
            var a = screen(rest.At);
            Comprobar.Expect(a.X, Comprobar.LessThan(w * 0.3));
            Comprobar.Expect(a.Y, Comprobar.GreaterThan(h * 0.65));
            var b = screen(up.At);
            Comprobar.Expect(b.X, Comprobar.InInclusiveRange(w * 0.3, w * 0.6));
            var top = screen(up.At + Vector3.Create(0.0, r, 0.0));
            Comprobar.Expect(top.Y, Comprobar.InInclusiveRange(h / 2L, h * 0.75));
            // Ancho: más de un cuarto de la pantalla.
            var side = screen(up.At + Vector3.Create(r, 0.0, 0.0));
            Comprobar.Expect(((side.X - b.X) * 2L) / w, Comprobar.GreaterThan(0.25));
        });
        Comprobar.Test("a dos manos la izquierda va pegada a la derecha en el mango", () =>
        {
            (Quaternion Arm, Vector3 At, Quaternion Item) r = HandView.RightPlace(WeaponPose.Rest);
            (Quaternion Arm, Vector3 At, Quaternion Item) l = HandView.TwoHandLeft(r.At, r.Arm, r.Item);
            double d = l.At.DistanceTo(r.At);
            Comprobar.Expect(d, Comprobar.InInclusiveRange(0.03, 0.12));
            // Más abajo en el mango (hacia el pomo).
            Comprobar.Expect(l.At.Y, Comprobar.LessThan(r.At.Y));
        });
    }
}
