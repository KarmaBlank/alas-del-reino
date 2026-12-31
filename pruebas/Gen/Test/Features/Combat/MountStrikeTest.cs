// Traducido de test/features/combat/mount_strike_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class MountStrikeTestLib
{

    /// <summary>`combate.md` §9.1: el golpe montado se ve y se lee en pantalla.</summary>
    public static void MainOf()
    {
        Comprobar.Test("el golpe prepara hacia atrás, pega rápido y vuelve a cero", () =>
        {
            Comprobar.Expect(MountStrike.Swing(0.0), 0L);
            Comprobar.Expect(MountStrike.Swing(MountStrike.WindupEnd), Comprobar.CloseTo(-0.3, 1e-9));
            Comprobar.Expect(MountStrike.Swing(MountStrike.StrikeEnd), Comprobar.CloseTo(1L, 1e-9));
            Comprobar.Expect(MountStrike.Swing(1.0), 0L);
            // El golpe (de −0,3 a 1) es más rápido que el preparar y el volver.
            const double strike = 0.25000000000000006;
            Comprobar.Expect(strike, Comprobar.LessThan(MountStrike.WindupEnd));
            Comprobar.Expect(strike, Comprobar.LessThan(1L - MountStrike.StrikeEnd));
        });
        Comprobar.Test("cada golpe mueve el cuerpo a su modo y termina quieto", () =>
        {
            foreach (var k in MountStrikeKind.Values)
            {
                var s = new MountStrike(k);
                double surge = 0.0;
                double dip = 0.0;
                double bob = 0.0;
                while (!s.Done)
                {
                    s.Step((double)1L / 60L);
                    (double Bob, double Dip, double Pitch, double Surge) p = s.Pose(1.5);
                    surge = (surge > p.Surge) ? surge : p.Surge;
                    dip = (dip > p.Dip) ? dip : p.Dip;
                    bob = (bob > System.Math.Abs(p.Bob)) ? bob : System.Math.Abs(p.Bob);
                    Comprobar.Expect(System.Math.Abs(p.Pitch), Comprobar.LessThan(0.2), reason: $"{D.S(k)}");
                }
                (double Bob, double Dip, double Pitch, double Surge) end = s.Pose(1.5);
                Comprobar.Expect(System.Math.Abs(end.Surge) + end.Dip + System.Math.Abs(end.Bob), Comprobar.LessThan(1e-9));
                // Se ve: algo se mueve más de 0,2 u en una montura de tamaño 1,5.
                Comprobar.Expect(DartList<double>.Of(new double[] { surge, dip, bob }).Reduce((double a, double b) => (a > b) ? a : b), Comprobar.GreaterThan(0.2), reason: $"{D.S(k)}");
                if (k == MountStrikeKind.Ram)
                {
                    Comprobar.Expect(surge, Comprobar.GreaterThan(1.2));
                }
                if (k == MountStrikeKind.Stomp)
                {
                    Comprobar.Expect(bob, Comprobar.GreaterThan(0.3));
                }
            }
        });
        Comprobar.Test("qué golpe hace cada tecla y técnica", () =>
        {
            Comprobar.Expect(MountControls.StrikeFor(MountMove.Basic, TechniqueKind.Basic), MountStrikeKind.Bite);
            Comprobar.Expect(MountControls.StrikeFor(MountMove.Second, TechniqueKind.Area), MountStrikeKind.Stomp);
            Comprobar.Expect(MountControls.StrikeFor(MountMove.Second, TechniqueKind.Strike), MountStrikeKind.Shot);
            Comprobar.Expect(MountControls.StrikeFor(MountMove.Charged, TechniqueKind.Charge), MountStrikeKind.Ram);
            Comprobar.Expect(MountControls.StrikeFor(MountMove.Charged, TechniqueKind.Basic), MountStrikeKind.Ram);
            foreach (var k in MountStrikeKind.Values)
            {
                var (_, pitch) = MountControls.KickFor(k);
                Comprobar.Expect(pitch, Comprobar.InInclusiveRange(0.01, 0.05));
            }
        });
        Comprobar.Test("el HUD montado: la montura pega con clic, clic der. y Q", () =>
        {
            var s = MountControls.Slots(basic: "Mordisco", second: "Pisotón", charged: "Embestida", basicLeft: 0.35, basicFull: 0.7, secondLeft: 0.0, secondFull: 4.0, charge: 0.5);
            Comprobar.Expect(D.Build(new DartList<string>(), l1_ =>
            {
                foreach ((string Key, string Label, double Ready) x in s)
                {
                    l1_.Add(x.Key);
                }
            }), DartList<string>.Of(new string[] { "Clic", "Clic der.", "Z", "Ctrl" }));
            Comprobar.Expect(s[0].Label, "Mordisco");
            Comprobar.Expect(s[0].Ready, Comprobar.CloseTo(0.5, 1e-9));
            Comprobar.Expect(s[1].Ready, 1L);
            Comprobar.Expect(s[2].Ready, 0.5);
        });
        Comprobar.Test("con arco o tajo el clic es del jinete", () =>
        {
            var bow = MountControls.Slots(rider: "arco", second: "Pisotón", charged: "Embestida");
            Comprobar.Expect(bow[0].Label, "Tu arco");
            Comprobar.Expect(bow[1].Label, "Apuntar");
            var cut = MountControls.Slots(rider: "tajo", second: "Pisotón", charged: "Embestida");
            Comprobar.Expect(cut[0].Label, "Tu tajo");
            Comprobar.Expect(cut[1].Label, "Pisotón");
            // Sin segunda técnica no hay clic derecho que mostrar.
            var plain = MountControls.Slots(basic: "Mordisco");
            Comprobar.Expect(D.Build(new DartList<string>(), l2_ =>
            {
                foreach ((string Key, string Label, double Ready) x in plain)
                {
                    l2_.Add(x.Key);
                }
            }), DartList<string>.Of(new string[] { "Clic", "Ctrl" }));
        });
    }
}
