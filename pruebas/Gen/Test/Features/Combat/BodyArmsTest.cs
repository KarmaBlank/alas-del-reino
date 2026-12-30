// Traducido de test/features/combat/body_arms_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class BodyArmsTestLib
{

    public static (Vector3 Along, Vector3 Hand, Vector3 Wide) RightFor(WeaponPose p)
    {
        var (h, b) = HandView.BladeForBody(p);
        return BodyArms.Right(h, b);
    }

    public static WeaponPose SwingAt(SwingKind k, MeleePhase ph, double t)
    {
        return WeaponPose.Of(D.Also(new Melee(Weapons.Of("espada")), o1_ =>
        {
            o1_.Swing = k;
            o1_.Phase = ph;
            o1_.T = t;
        }));
    }

    public static void MainOf()
    {
        Comprobar.Test("en guardia: la mano delante del pecho y la hoja arriba (§17.9)", () =>
        {
            (Vector3 Along, Vector3 Hand, Vector3 Wide) g = BodyArmsTestLib.RightFor(WeaponPose.Rest);
            Comprobar.Expect(g.Hand.Z, Comprobar.GreaterThan(0.03), reason: "adelante");
            Comprobar.Expect(g.Hand.X, Comprobar.LessThan(0L), reason: "a la derecha (+X es la izquierda)");
            Comprobar.Expect(g.Along.Y, Comprobar.GreaterThan(0.3), reason: "la punta arriba");
        });
        Comprobar.Test("el tajo 1 va de arriba a la derecha hacia la izquierda", () =>
        {
            (Vector3 Along, Vector3 Hand, Vector3 Wide) from = BodyArmsTestLib.RightFor(BodyArmsTestLib.SwingAt(SwingKind.Light1, MeleePhase.Windup, 1e9));
            (Vector3 Along, Vector3 Hand, Vector3 Wide) to = BodyArmsTestLib.RightFor(BodyArmsTestLib.SwingAt(SwingKind.Light1, MeleePhase.Active, 1e9));
            Comprobar.Expect(from.Hand.X, Comprobar.LessThan(to.Hand.X), reason: "de derecha a izquierda");
            // La hoja barre: cambia bastante de dirección.
            Comprobar.Expect(from.Along.Dot(to.Along), Comprobar.LessThan(0.5));
            // Y siempre al alcance (a lo más un poco más que el brazo).
            foreach ((Vector3 Along, Vector3 Hand, Vector3 Wide) g in DartList<(Vector3 Along, Vector3 Hand, Vector3 Wide)>.Of(new (Vector3 Along, Vector3 Hand, Vector3 Wide)[]
            {
                from,
                to,
            }))
            {
                Comprobar.Expect(g.Hand.DistanceTo(BodyArms.RightShoulder), Comprobar.LessThan(ArmIk.Upper + ArmIk.Lower + 0.05));
            }
        });
        Comprobar.Test("arco: la izquierda tendida a la mira, la derecha a la mejilla", () =>
        {
            double twist = BodyArms.Twist(WeaponKind.Bow, off: 1.0);
            Comprobar.Expect(twist, Comprobar.LessThan(0L), reason: "de lado, el hombro izquierdo al frente");
            var aim = BodyArms.Aim(0.0, twist);
            var (r, l) = BodyArms.Bow(aim, 1.0);
            Comprobar.Expect(r.Hand.DistanceTo(BodyArms.Cheek), Comprobar.LessThan(1e-6));
            Comprobar.Expect((l.Hand - BodyArms.LeftShoulder).Normalized().Dot(aim), Comprobar.GreaterThan(0.95));
            var (r0, _) = BodyArms.Bow(aim, 0.0);
            // Suelta, en la cuerda: detrás del agarre lo que hondo la curva
            // (§18.17).
            Comprobar.Expect(r0.Hand.DistanceTo(l.Hand - (aim * BodyArms.BowBrace)), Comprobar.LessThan(1e-6), reason: "suelta, en la cuerda");
            // Mirar abajo baja la mira.
            Comprobar.Expect(BodyArms.Aim(0.5, 0.0).Y, Comprobar.LessThan(-0.4));
        });
        Comprobar.Test("escudo arriba al cubrirse; el mandoble con las dos manos", () =>
        {
            (Vector3 Along, Vector3 Hand, Vector3 Wide) r = BodyArmsTestLib.RightFor(WeaponPose.Rest);
            (Vector3 Along, Vector3 Hand, Vector3 Wide) low = BodyArms.Left(WeaponKind.Shield, r, 0.0).Value;
            (Vector3 Along, Vector3 Hand, Vector3 Wide) high = BodyArms.Left(WeaponKind.Shield, r, 1.0).Value;
            Comprobar.Expect(high.Hand.Y, Comprobar.GreaterThan(low.Hand.Y + 0.03));
            Comprobar.Expect(high.Hand.Z, Comprobar.GreaterThan(low.Hand.Z));
            (Vector3 Along, Vector3 Hand, Vector3 Wide) two = BodyArms.Left(WeaponKind.TwoHand, r, 0.0).Value;
            Comprobar.Expect(two.Hand.DistanceTo(r.Hand), Comprobar.CloseTo(0.022, 1e-6));
            Comprobar.Expect(BodyArms.Left(WeaponKind.OneHand, r, 0.0), Comprobar.IsNull);
            (Vector3 Along, Vector3 Hand, Vector3 Wide) cast = BodyArms.Left(WeaponKind.Caster, r, 1.0).Value;
            Comprobar.Expect(cast.Hand.Z, Comprobar.GreaterThan(0.06), reason: "la palma al frente");
        });
    }
}
