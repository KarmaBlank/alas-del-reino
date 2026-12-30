// Traducido de test/features/flight/fixed_step_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;

public static partial class FixedStepTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("el reloj da 120 pasos por segundo a cualquier FPS", () =>
        {
            foreach (double fps in DartList<double>.Of(new double[] { 30.0, 60.0, 144.0, 240.0, 17.0 }))
            {
                var clock = new FixedStep();
                long steps = 0;
                for (long i = 0; i < fps * 10L; i++)
                {
                    steps += clock.Advance(1L / fps);
                }
                Comprobar.Expect(steps, Comprobar.InInclusiveRange(1199L, 1200L), reason: $"{D.S(fps)} FPS");
            }
        });
        Comprobar.Test("a 144 FPS hay cuadros sin paso y el alfa interpola", () =>
        {
            var clock = new FixedStep();
            var counts = D.Build(new DartList<long>(), l1_ =>
            {
                for (long i = 0; i < 6; i++)
                {
                    l1_.Add(clock.Advance((double)1L / 144L));
                }
            });
            Comprobar.Expect(counts, Comprobar.Contains(0L));
            Comprobar.Expect(clock.Alpha, Comprobar.InInclusiveRange(0.0, 1.0));
        });
        Comprobar.Test("una pausa larga se descarta (no se simulan segundos de golpe)", () =>
        {
            var clock = new FixedStep();
            Comprobar.Expect(clock.Advance(5.0), 30L);
            // 0,25 s como mucho
        });
        Comprobar.Test("la misma entrada da el mismo vuelo a 30 y a 144 FPS", () =>
        {
            FlightState fly(double fps)
            {
                var physics = new FlightPhysics(world: new FakeWorld());
                var s = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 20L, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0), mode: MotionMode.Airborne, speed: 8.0);
                var clock = new FixedStep();
                for (long i = 0; i < fps * 3L; i++)
                {
                    long n = clock.Advance(1L / fps);
                    for (long k = 0; k < n; k++)
                    {
                        physics.Step(s, new FlightInput(turn: 0.5, pitch: -0.3), clock.Step);
                    }
                }
                return s;
            }
            var a = fly(30.0);
            var b = fly(144.0);
            Comprobar.Expect(a.Position.DistanceTo(b.Position), Comprobar.LessThan(1e-6));
            Comprobar.Expect(a.Speed, Comprobar.CloseTo(b.Speed, 1e-9));
        });
        Comprobar.Test("setLerp queda entre los dos estados", () =>
        {
            var a = new FlightState(position: Vector3.Create(0.0, 100.0, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
            var b = new FlightState(position: Vector3.Create(1.0, 100.0, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0), bank: 1.0);
            var m = a.Copy();
            m.SetLerp(a, b, 0.5);
            Comprobar.Expect(m.Position.X, Comprobar.CloseTo(0.5, 1e-9));
            Comprobar.Expect(m.Bank, Comprobar.CloseTo(0.5, 1e-9));
            Comprobar.Expect(m.Forward.Length, Comprobar.CloseTo(1L, 1e-6));
            Comprobar.Expect(m.Forward.Dot(m.Up), Comprobar.CloseTo(0L, 1e-6));
        });
    }
}
