// Traducido de test/features/flight/swim_dive_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;

public static partial class SwimDiveTestLib
{

    /// <summary>Nadar y bucear a pie (`pesca_y_cocina.md` §5.4 y §5.5).</summary>
    public static void MainOf()
    {
        const double dt = 0.016666666666666666;
        var t = FlightTuning.Traveler;
        FlightPhysics physics(double ground, FlightTuning tuning = null)
        {
            tuning ??= t;
            return new FlightPhysics(world: new FakeWorld(ground: ground), tuning: tuning, canFly: false);
        }
        FlightState onWater()
        {
            return new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + t.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
        }
        void run(FlightPhysics p, FlightState s, FlightInput input, double sec)
        {
            for (long i = 0; i < D.Round((sec / dt)); i++)
            {
                p.Step(s, input, dt);
            }
        }
        double feetBelowSurface(FlightState s)
        {
            return FlightPhysicsTestLib.RadiusOf - (s.Position.Length - t.GroundOffset);
        }
        Comprobar.Test("en agua honda flota hundido hasta el pecho, no encima", () =>
        {
            var p = physics(-5.0);
            var s = onWater();
            run(p, s, FlightInput.None, 2.0);
            Comprobar.Expect(s.IsGrounded, Comprobar.IsTrue);
            Comprobar.Expect(s.InWater, Comprobar.IsTrue);
            Comprobar.Expect(s.Afloat, Comprobar.IsTrue);
            Comprobar.Expect(feetBelowSurface(s), Comprobar.CloseTo(t.SwimDepth, 1e-3));
        });
        Comprobar.Test("en agua baja camina por el fondo (vadea)", () =>
        {
            var p = physics(-0.15);
            var s = onWater();
            run(p, s, FlightInput.None, 2.0);
            Comprobar.Expect(s.InWater, Comprobar.IsTrue);
            Comprobar.Expect(s.Afloat, Comprobar.IsFalse);
            Comprobar.Expect(s.Position.Length, Comprobar.CloseTo(FlightPhysicsTestLib.RadiusOf - 0.15 + t.GroundOffset, 1e-3));
        });
        Comprobar.Test("C se sumerge y baja; sin teclas sube despacio y vuelve a flotar", () =>
        {
            var p = physics(-5.0);
            var s = onWater();
            run(p, s, FlightInput.None, 2.0);
            run(p, s, new FlightInput(descend: true), 1.5);
            Comprobar.Expect(s.IsDiving, Comprobar.IsTrue);
            double deep = feetBelowSurface(s);
            Comprobar.Expect(deep, Comprobar.GreaterThan(t.SwimDepth + 0.5));
            // Suelta: sube a 0,15 u/s, y al llegar flota sin salir disparado.
            run(p, s, FlightInput.None, 2.0);
            Comprobar.Expect(s.Climb, Comprobar.CloseTo(t.SwimFloat, 0.02));
            run(p, s, FlightInput.None, 40.0);
            Comprobar.Expect(s.IsGrounded, Comprobar.IsTrue);
            Comprobar.Expect(s.Afloat, Comprobar.IsTrue);
            Comprobar.Expect(feetBelowSurface(s), Comprobar.CloseTo(t.SwimDepth, 1e-3));
        });
        Comprobar.Test("no se sumerge en agua poco honda", () =>
        {
            var p = physics(-0.6);
            var s = onWater();
            run(p, s, FlightInput.None, 2.0);
            run(p, s, new FlightInput(descend: true), 1.0);
            Comprobar.Expect(s.IsDiving, Comprobar.IsFalse);
        });
        Comprobar.Test("W mirando abajo baja, mirando arriba sube; Espacio sube", () =>
        {
            var p = physics(-8.0);
            var s = onWater();
            run(p, s, FlightInput.None, 2.0);
            run(p, s, new FlightInput(descend: true), 2.0);
            Comprobar.Expect(s.IsDiving, Comprobar.IsTrue);
            var down = (D.Also(Vector3.Create(1.0, -1.0, 0.0), o1_ => { o1_.Normalize(); }));
            double r0 = s.Position.Length;
            run(p, s, new FlightInput(walk: down), 1.5);
            Comprobar.Expect(s.Position.Length, Comprobar.LessThan(r0 - 0.6));
            Comprobar.Expect(s.Speed, Comprobar.GreaterThan(0.5));
            double r1 = s.Position.Length;
            var upward = (D.Also(Vector3.Create(1.0, 1.0, 0.0), o2_ => { o2_.Normalize(); }));
            run(p, s, new FlightInput(walk: upward), 1.0);
            Comprobar.Expect(s.Position.Length, Comprobar.GreaterThan(r1));
            double r2 = s.Position.Length;
            run(p, s, new FlightInput(action: true), 0.5);
            Comprobar.Expect(s.Position.Length, Comprobar.GreaterThan(r2 + 0.2));
            // La cámara no se inclina con el nado: sin cabeceo.
            Comprobar.Expect(System.Math.Abs(s.PitchAngle), Comprobar.LessThan(0.05));
        });
        Comprobar.Test("subiendo rápido a la superficie, flota (no sale volando)", () =>
        {
            var p = physics(-8.0);
            var s = onWater();
            run(p, s, FlightInput.None, 2.0);
            run(p, s, new FlightInput(descend: true), 2.0);
            bool left = false;
            for (long i = 0; i < 600; i++)
            {
                p.Step(s, new FlightInput(walk: Vector3.Create(0.0, 1.0, 0.0), action: true, boost: true), dt);
                if (s.IsFalling || (s.Mode == MotionMode.Airborne))
                {
                    left = true;
                }
            }
            Comprobar.Expect(left, Comprobar.IsFalse);
            Comprobar.Expect(s.Afloat, Comprobar.IsTrue);
        });
        Comprobar.Test("no atraviesa el fondo", () =>
        {
            var p = physics(-2.0);
            var s = onWater();
            run(p, s, FlightInput.None, 2.0);
            run(p, s, new FlightInput(descend: true), 10.0);
            Comprobar.Expect(s.IsDiving, Comprobar.IsTrue);
            Comprobar.Expect(s.Position.Length, Comprobar.GreaterThanOrEqualTo(FlightPhysicsTestLib.RadiusOf - 2L + t.GroundOffset - 1e-6));
        });
        Comprobar.Test("las monturas (sin freeSwim) nadan como antes, encima", () =>
        {
            var mount = new FlightTuning();
            var p = physics(-5.0, tuning: mount);
            var s = onWater();
            run(p, s, new FlightInput(descend: true), 2.0);
            Comprobar.Expect(s.IsDiving, Comprobar.IsFalse);
            Comprobar.Expect(s.Afloat, Comprobar.IsFalse);
            Comprobar.Expect(s.Position.Length, Comprobar.CloseTo(FlightPhysicsTestLib.RadiusOf + mount.GroundOffset, 1e-4));
        });
    }
}
