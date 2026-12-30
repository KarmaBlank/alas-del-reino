// Traducido de test/features/player/agacharse_y_recoger_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class AgacharseYRecogerTestLib
{

    /// <summary>
    /// `primera_persona.md` §10–11, `recursos.md` §2.1 y §5.9,
    /// `coop_loop.md` §3.1.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Group("Crouch", () =>
        {
            Comprobar.Test("baja con resorte sin saltos y vuelve al soltar", () =>
            {
                var c = new Crouch();
                double last = 0.0;
                for (long i = 0; i < 60; i++)
                {
                    c.Step((double)1L / 60L, held: true, allowed: true);
                    Comprobar.Expect(c.Amount - last, Comprobar.LessThan(0.2));
                    Comprobar.Expect(c.Amount, Comprobar.GreaterThanOrEqualTo(last));
                    last = c.Amount;
                }
                Comprobar.Expect(c.Amount, Comprobar.CloseTo(1L, 1e-3));
                Comprobar.Expect(c.Crouched, Comprobar.IsTrue);
                for (long i = 0; i < 60; i++)
                {
                    c.Step((double)1L / 60L, held: false, allowed: true);
                }
                Comprobar.Expect(c.Amount, Comprobar.CloseTo(0L, 1e-3));
                Comprobar.Expect(c.Crouched, Comprobar.IsFalse);
            });
            Comprobar.Test("montado o en el aire no se agacha", () =>
            {
                var c = new Crouch();
                for (long i = 0; i < 60; i++)
                {
                    c.Step((double)1L / 60L, held: true, allowed: false);
                }
                Comprobar.Expect(c.Amount, 0L);
            });
            Comprobar.Test("más bajo y más lento; con Shift no corre", () =>
            {
                var c = new Crouch();
                c.Amount = 1.0;
                double eyes = (TravelerBody.EyeAboveCenter() + TravelerBody.FeetBelowCenter) * c.EyeScale;
                Comprobar.Expect(eyes, Comprobar.CloseTo(0.256, 0.01));
                const double walk = 2.2;
                const double run = 4.2;
                Comprobar.Expect(c.WalkScale(boost: false, walkSpeed: walk, runSpeed: run) * walk, Comprobar.CloseTo(Crouch.SpeedFactor * walk, 1e-9));
                Comprobar.Expect(c.WalkScale(boost: true, walkSpeed: walk, runSpeed: run) * run, Comprobar.CloseTo(Crouch.SpeedFactor * walk, 1e-9));
                // Agachado del todo, más lento que el «despacio» de las criaturas.
                Comprobar.Expect(Crouch.SpeedFactor * walk, Comprobar.LessThan(1.6));
                var up = new Crouch();
                Comprobar.Expect(up.WalkScale(boost: true, walkSpeed: walk, runSpeed: run), 1L);
                Comprobar.Expect(up.EyeScale, 1L);
            });
            Comprobar.Test("escondido solo agachado y con cubierta que llegue a los ojos", () =>
            {
                const double eyes = 0.256;
                // La mata de pasto alto más chica (0,34 × 0,8).
                Comprobar.Expect(Crouch.Hidden(crouched: true, coverHeight: 0.27, eyeAboveFeet: eyes), Comprobar.IsTrue);
                Comprobar.Expect(Crouch.Hidden(crouched: false, coverHeight: 0.27, eyeAboveFeet: eyes), Comprobar.IsFalse);
                Comprobar.Expect(Crouch.Hidden(crouched: true, coverHeight: 0.0, eyeAboveFeet: eyes), Comprobar.IsFalse);
                // Pasto bajo: no tapa.
                Comprobar.Expect(Crouch.Hidden(crouched: true, coverHeight: 0.12, eyeAboveFeet: eyes), Comprobar.IsFalse);
                // De pie (0,44) la mata no te tapa.
                Comprobar.Expect(Crouch.Hidden(crouched: true, coverHeight: 0.27, eyeAboveFeet: 0.44), Comprobar.IsFalse);
            });
        });
        Comprobar.Group("GrassWind", () =>
        {
            Comprobar.Test("la punta se corre a favor del viento, acotada y suave", () =>
            {
                var up = Vector3.Create(0.0, 1.0, 0.0);
                var wind = Vector3.Create(3.2, 0.0, 1.1);
                var @out = new Vector3(default(Vector3.CtorZero));
                var p = Vector3.Create(12.0, 0.0, -4.0);
                double maxLen = 0.0;
                Vector3 last = default;
                for (double t = 0.0; t < 20L; t += (double)1L / 30L)
                {
                    GrassWind.TipOffset(p, up, wind, t, @out);
                    Comprobar.Expect(System.Math.Abs(@out.Dot(up)), Comprobar.LessThan(1e-6));
                    Comprobar.Expect(@out.Dot(Vector3.Create(3.2, 0.0, 1.1).Normalized()), Comprobar.GreaterThan(0L));
                    maxLen = (maxLen > @out.Length) ? maxLen : @out.Length;
                    if (last is not null)
                    {
                        Comprobar.Expect((@out - last).Length, Comprobar.LessThan(0.01));
                    }
                    last = @out.Clone();
                }
                // Como el shader: 0,8·(0,018 + 0,03 + 0,006) como mucho.
                Comprobar.Expect(maxLen, Comprobar.LessThanOrEqualTo(0.8 * 0.054 + 1e-9));
            });
            Comprobar.Test("dos matas lejanas no se mecen igual (la ola recorre el prado)", () =>
            {
                var up = Vector3.Create(0.0, 1.0, 0.0);
                var wind = Vector3.Create(3.2, 0.0, 1.1);
                var a = new Vector3(default(Vector3.CtorZero));
                var b = new Vector3(default(Vector3.CtorZero));
                GrassWind.TipOffset(Vector3.Create(0.0, 0.0, 0.0), up, wind, 3.0, a);
                GrassWind.TipOffset(Vector3.Create(9.0, 0.0, 3.0), up, wind, 3.0, b);
                Comprobar.Expect((a - b).Length, Comprobar.GreaterThan(1e-4));
            });
        });
        Comprobar.Group("PickupFlight", () =>
        {
            var from = Vector3.Create(1.0, 0.0, 0.0);
            var to = Vector3.Create(0.0, 0.3, 0.2);
            var up = Vector3.Create(0.0, 1.0, 0.0);
            var @out = new Vector3(default(Vector3.CtorZero));
            Comprobar.Test("sale de donde estaba, llega a la mano y va en arco", () =>
            {
                PickupFlight.Position(0.0, from, to, up, @out);
                Comprobar.Expect((@out - from).Length, Comprobar.LessThan(1e-9));
                PickupFlight.Position(PickupFlight.Duration, from, to, up, @out);
                Comprobar.Expect((@out - to).Length, Comprobar.LessThan(1e-9));
                PickupFlight.Position(PickupFlight.Duration / 2L, from, to, up, @out);
                var straight = from + ((to - from) * 0.5);
                Comprobar.Expect(@out.Y, Comprobar.GreaterThan(straight.Y - 0.2));
                Comprobar.Expect(PickupFlight.Done(PickupFlight.Duration), Comprobar.IsTrue);
                Comprobar.Expect(PickupFlight.Done(0.1), Comprobar.IsFalse);
            });
            Comprobar.Test("crece al despegar y se achica al llegar, sin saltos", () =>
            {
                Comprobar.Expect(PickupFlight.Scale(0.0), Comprobar.CloseTo(1L, 1e-9));
                Comprobar.Expect(PickupFlight.Scale(0.05), Comprobar.GreaterThan(1L));
                Comprobar.Expect(PickupFlight.Scale(PickupFlight.Duration), Comprobar.LessThan(0.2));
                double last = PickupFlight.Scale(0.0);
                for (double t = 0.0; t <= PickupFlight.Duration; t += (double)1L / 240L)
                {
                    double s = PickupFlight.Scale(t);
                    Comprobar.Expect(System.Math.Abs((s - last)), Comprobar.LessThan(0.05), reason: $"t={D.S(t)}");
                    last = s;
                }
            });
        });
        Comprobar.Group("GrabGesture", () =>
        {
            Comprobar.Test("se estira, cierra cuando llega el objeto y vuelve", () =>
            {
                Comprobar.Expect(GrabGesture.Reach(-1.0), 0L);
                Comprobar.Expect(GrabGesture.Reach(0.0), 0L);
                Comprobar.Expect(GrabGesture.Reach(GrabGesture.CloseAt), Comprobar.CloseTo(1L, 1e-9));
                Comprobar.Expect(GrabGesture.Reach(GrabGesture.Duration), 0L);
                Comprobar.Expect(GrabGesture.Close(0.05), 0L);
                Comprobar.Expect(GrabGesture.Close(GrabGesture.CloseAt), Comprobar.GreaterThan(0.9));
                Comprobar.Expect(GrabGesture.Close(GrabGesture.Duration), 0L);
                // El objeto llega con la mano cerrándose.
                Comprobar.Expect(System.Math.Abs((PickupFlight.Duration - GrabGesture.CloseAt)), Comprobar.LessThan(0.05));
            });
        });
        Comprobar.Group("BeamGate", () =>
        {
            var @base = Vector3.Create(0.0, 100.0, 0.0);
            Comprobar.Test("cruzar el rayo volando lo larga; al lado o abajo, no", () =>
            {
                Comprobar.Expect(BeamGate.Crossed(@base, Vector3.Create(-10.0, 130.0, 0.0), Vector3.Create(10.0, 130.0, 0.0)), Comprobar.IsTrue);
                Comprobar.Expect(BeamGate.Crossed(@base, Vector3.Create(-10.0, 130.0, 8.0), Vector3.Create(10.0, 130.0, 8.0)), Comprobar.IsFalse);
                // Caminando junto al pedestal.
                Comprobar.Expect(BeamGate.Crossed(@base, Vector3.Create(-2.0, 101.0, 0.0), Vector3.Create(2.0, 101.0, 0.0)), Comprobar.IsFalse);
                // Más arriba del rayo.
                Comprobar.Expect(BeamGate.Crossed(@base, Vector3.Create(-3.0, 260.0, 0.0), Vector3.Create(3.0, 260.0, 0.0)), Comprobar.IsFalse);
            });
            Comprobar.Test("distancia al eje para rearmarlo", () =>
            {
                Comprobar.Expect(BeamGate.OffAxis(@base, Vector3.Create(3.0, 150.0, 4.0)), Comprobar.CloseTo(5L, 1e-9));
            });
        });
    }
}
