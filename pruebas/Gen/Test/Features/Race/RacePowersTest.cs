// Traducido de test/features/race/race_powers_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Race;

public static partial class RacePowersTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("una fila de tres plumas entre cada par de aros", () =>
        {
            var c = RaceCourse.Around(position: Vector3.Create(0.0, 2500.0, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0), groundRadius: (Vector3 _1) => 2500.0);
            var f = RacePowers.FeathersOf(c);
            Comprobar.Expect(f.Length, (c.Rings.Length - 1) * 3);
            for (long i = 0; i < c.Rings.Length - 1; i++)
            {
                var mid = (c.Rings[i].Center + c.Rings[i + 1].Center) * 0.5;
                Comprobar.Expect(f[i * 3 + 1].DistanceTo(mid), Comprobar.CloseTo(0L, 0.01));
                Comprobar.Expect(f[i * 3].DistanceTo(mid), Comprobar.CloseTo(RacePowers.FeatherGap, 0.01));
                Comprobar.Expect(f[i * 3 + 2].DistanceTo(mid), Comprobar.CloseTo(RacePowers.FeatherGap, 0.01));
            }
        });
        Comprobar.Test("el primero saca más escudos y el último más impulsos", () =>
        {
            long count(long place, RacePower p)
            {
                long n = 0;
                for (long k = 0; k < 1000; k++)
                {
                    if (RacePowers.Draw(place: place, racers: 4L, roll: (double)k / 1000) == p)
                    {
                        n++;
                    }
                }
                return n;
            }
            Comprobar.Expect(count(1L, RacePower.Shield), Comprobar.GreaterThan(count(4L, RacePower.Shield)));
            Comprobar.Expect(count(4L, RacePower.Tailwind), Comprobar.GreaterThan(count(1L, RacePower.Tailwind)));
            // Todos los poderes pueden salir.
            var seen = D.Build(new DartSet<RacePower>(), l1_ =>
            {
                for (long k = 0; k < 1000; k++)
                {
                    l1_.Add(RacePowers.Draw(place: 2L, racers: 3L, roll: (double)k / 1000));
                }
            });
            Comprobar.Expect(seen, RacePower.Values.ToSet());
        });
        Comprobar.Test("ráfaga solo adelante; aletazo solo pegado; empujón de lado", () =>
        {
            var me = Vector3.Create(0.0, 2500.0, 0.0);
            var f = Vector3.Create(0.0, 0.0, 1.0);
            var others = DartList<(long, Vector3)>.Of(new (long, Vector3)[]
            {
                (1L, Vector3.Create(0.0, 2500.0, 20.0)),
                (2L, Vector3.Create(0.0, 2500.0, -10.0)),
                (3L, Vector3.Create(3.0, 2500.0, 0.0)),
            });
            Comprobar.Expect(RacePowers.GustTarget(me, f, others), 1L);
            Comprobar.Expect(RacePowers.GustTarget(me, f, DartList<(long, Vector3)>.Of(new (long, Vector3)[] { (2L, Vector3.Create(0.0, 2500.0, -10.0)) })), Comprobar.IsNull);
            Comprobar.Expect(RacePowers.SlapTarget(me, others), 3L);
            var push = RacePowers.PushDirection(me, Vector3.Create(3.0, 2500.0, 0.0));
            Comprobar.Expect(push.X, Comprobar.CloseTo(1L, 1e-6));
            Comprobar.Expect(System.Math.Abs(push.Y), Comprobar.LessThan(0.01));
        });
        Comprobar.Test("a toda velocidad igual tomas la pluma que cruzaste", () =>
        {
            var at = Vector3.Create(0.0, 0.0, 10.0);
            // Un cuadro que salta de antes a después de la pluma.
            Comprobar.Expect(RacePowers.Passes(at, Vector3.Create(0.0, 0.0, 0.0), Vector3.Create(0.0, 0.0, 20.0)), Comprobar.IsTrue);
            Comprobar.Expect(RacePowers.Passes(at, Vector3.Create(10.0, 0.0, 0.0), Vector3.Create(10.0, 0.0, 20.0)), Comprobar.IsFalse);
        });
    }
}
