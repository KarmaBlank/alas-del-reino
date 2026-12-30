#nullable disable
namespace Worldloom.Test.Features.Flight;
using Worldloom.Features.Creatures.Domain;
using Worldloom.Features.Devtools.Domain;
using Worldloom.Features.Flight.Domain;
using Worldloom.Features.Digging.Domain;

public static class EyeRoomTestLib
{
    static double Gap(Vector3 at, System.Func<Vector3, bool> rock)
    {
        for (var r = 0.0; r < 0.3; r += 0.005)
            for (var a = 0.0; a < 6.28; a += 0.3)
                for (var b = -1.5; b <= 1.5; b += 0.3)
                    if (rock(at + Vector3.Create(System.Math.Cos(a) * System.Math.Cos(b), System.Math.Sin(b), System.Math.Sin(a) * System.Math.Cos(b)) * r)) return r;
        return 0.3;
    }

    public static void MainOf()
    {
        var back = Vector3.Create(0, 0, 1);
        Comprobar.Test("los ojos quedan lejos de una pared, un rincón y un hoyo redondo", () =>
        {
            System.Func<Vector3, bool>[] rocks =
            [
                p => p.Z < -0.03,
                p => p.Z < -0.03 || p.X < -0.05 || p.Y < -0.02,
                p => p.X * p.X + p.Y * p.Y + (p.Z - 0.3) * (p.Z - 0.3) > 0.35 * 0.35,
                p => p.Z < 0.1, // ya adentro
            ];
            foreach (var rock in rocks)
            {
                var at = EyeRoom.Push(new Vector3(default(Vector3.CtorZero)), back, rock);
                Comprobar.Expect(Gap(at, rock), Comprobar.GreaterThan(0.098));
            }
        });
        Comprobar.Test("sin roca cerca no se mueve, y entre dos paredes queda al medio", () =>
        {
            Comprobar.Expect(EyeRoom.Push(back, back, p => false).Length, Comprobar.CloseTo(0, 1e-9));
            var mid = EyeRoom.Push(Vector3.Create(0.03, 0, 0), back, p => System.Math.Abs(p.X) > 0.08);
            Comprobar.Expect(0.03 + mid.X, Comprobar.CloseTo(0, 0.035));
        });
        Comprobar.Test("el pico pega en lo que toca su punta, primero en la mira", () =>
        {
            Vector3 eye = Vector3.Create(0, 1, 0), look = Vector3.Create(0, 0, -1), up = Vector3.Create(0, 1, 0);
            System.Func<Vector3, Vector3, double, Vector3> Cast(System.Func<Vector3, bool> rock) => (from, way, reach) =>
            {
                for (var t = 0.0; t <= reach; t += 0.01) if (rock(from + way * t)) return from + way * t;
                return null;
            };
            Comprobar.Expect(PickSwing.Touch(eye, look, up, 1, Cast(p => p.Z < -0.5)).Y, Comprobar.CloseTo(1, 1e-6));
            // Un escalón bajo la mira y un techo encima: antes el golpe iba al aire.
            Comprobar.Expect(PickSwing.Touch(eye, look, up, 1, Cast(p => p.Y < 0.6)) != null, Comprobar.IsTrue);
            Comprobar.Expect(PickSwing.Touch(eye, look, up, 1, Cast(p => p.Y > 1.4)) != null, Comprobar.IsTrue);
            Comprobar.Expect(PickSwing.Touch(eye, look, up, 1, Cast(p => p.Z < -1.2)) == null, Comprobar.IsTrue);
            Comprobar.Expect(PickSwing.Same(eye, [eye + look * 0.25]) != null, Comprobar.IsTrue);
            Comprobar.Expect(PickSwing.Same(eye, [eye + look * 0.4]) == null, Comprobar.IsTrue);
        });
        Comprobar.Test("los filtros de criaturas se juntan", () =>
        {
            var all = PlanetCodex.Active.Species;
            foreach (var f in DevCreatureFilter.Values)
            {
                var some = DevTools.CreatureSearch(all, "", [f]);
                Comprobar.Expect(some.Length, Comprobar.GreaterThan(0)); Comprobar.Expect(some.Length, Comprobar.LessThan(all.Length));
            }
            var both = DevTools.CreatureSearch(all, "", [DevCreatureFilter.Rides, DevCreatureFilter.Flies]);
            foreach (var s in both) Comprobar.Expect(s.Rideable, Comprobar.IsTrue);
            Comprobar.Expect(DevTools.CreatureSearch(all, "", []).Length, Comprobar.CloseTo(all.Length, 0));
        });
    }
}
