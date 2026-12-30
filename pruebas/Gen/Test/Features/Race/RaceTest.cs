// Traducido de test/features/race/race_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Race;

public static partial class RaceTestLib
{

    public static void MainOf()
    {
        // Planeta liso de radio 2500.
        double ground(Vector3 dir)
        {
            return 2500.0;
        }
        var start = Vector3.Create(0.0, 2500.0, 0.0);
        var forward = Vector3.Create(0.0, 0.0, 1.0);
        RaceCourse course()
        {
            return RaceCourse.Around(position: start, forward: forward, groundRadius: ground);
        }
        Comprobar.Test("el circuito es el mismo con los mismos datos y queda en el aire", () =>
        {
            var a = course();
            var b = course();
            Comprobar.Expect(a.Rings.Length, RaceCourse.RingCount);
            for (long i = 0; i < a.Rings.Length; i++)
            {
                Comprobar.Expect(a.Rings[i].Center, b.Rings[i].Center);
                double h = a.Rings[i].Center.Length - 2500L;
                Comprobar.Expect(h, Comprobar.InInclusiveRange(11.9, 24.1));
            }
            // Aros bien separados (~150 u, pedido del dueño).
            for (long i = 1; i < a.Rings.Length; i++)
            {
                Comprobar.Expect(a.Rings[i].Center.DistanceTo(a.Rings[i - 1].Center), Comprobar.GreaterThan(100L));
            }
            // El primer aro queda adelante de la salida (no de costado).
            var toFirst = (a.Rings[0].Center - a.Start);
            toFirst.Normalize();
            Comprobar.Expect(toFirst.Dot(forward), Comprobar.GreaterThan(0.5));
            // La meta vuelve a la salida.
            Comprobar.Expect(((RaceRing)(object)a.Rings.Last).Center.DistanceTo(a.Start), Comprobar.LessThan(15L));
        });
        Comprobar.Test("pasar por dentro cuenta (en cualquier sentido); por fuera no", () =>
        {
            var c = course();
            var ring = c.Rings[0];
            var p = new RaceProgress(c);
            var before = ring.Center - (ring.Normal * 2.0);
            var after = ring.Center + (ring.Normal * 2.0);
            var side = ring.Center.Normalized() * 10.0;
            Comprobar.Expect(p.Advance(before + side, after + side, 1.0), Comprobar.IsNull);
            // por fuera
            Comprobar.Expect(p.Advance(before, after, 3.5), 0L);
            Comprobar.Expect(p.Next, 1L);
            Comprobar.Expect(p.Splits, DartList<double>.Of(new double[] { 3.5 }));
        });
        Comprobar.Test("saltarse un aro no cuenta el siguiente", () =>
        {
            var c = course();
            var p = new RaceProgress(c);
            var r1 = c.Rings[1];
            Comprobar.Expect(p.Advance(r1.Center - r1.Normal, r1.Center + r1.Normal, 2.0), Comprobar.IsNull);
            Comprobar.Expect(p.Next, 0L);
        });
        Comprobar.Test("rebufo solo detrás y cerca; el último recibe más impulso", () =>
        {
            var me = new Vector3(default(Vector3.CtorZero));
            var f = Vector3.Create(0.0, 0.0, 1.0);
            Comprobar.Expect(RaceRules.Draft(me, f, DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.0, 0.0, 5.0) })), Comprobar.GreaterThan(1L));
            Comprobar.Expect(RaceRules.Draft(me, f, DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.0, 0.0, -5.0) })), 0L);
            Comprobar.Expect(RaceRules.Draft(me, f, DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.0, 0.0, 30.0) })), 0L);
            Comprobar.Expect(RaceRules.Draft(me, f, DartList<Vector3>.Of(new Vector3[] { Vector3.Create(5.0, 0.0, 1.0) })), 0L);
            Comprobar.Expect(RaceRules.BoostFor(place: 3L, racers: 3L), Comprobar.GreaterThan(RaceRules.BoostFor(place: 1L, racers: 3L)));
            Comprobar.Expect(RaceRules.BoostFor(place: 1L, racers: 1L), RaceRules.RingBoost);
        });
        Comprobar.Test("lugar, cuenta regresiva y formato del tiempo", () =>
        {
            Comprobar.Expect(RaceRules.PlaceOf((Dist: 10.0, Next: 3L), DartList<(double Dist, long Next)>.Of(new (double Dist, long Next)[]
            {
                (Dist: 5.0, Next: 3L),
                (Dist: 1.0, Next: 2L),
            })), 2L);
            Comprobar.Expect(RaceLib.CountdownLabel(4.0), Comprobar.IsNull);
            Comprobar.Expect(RaceLib.CountdownLabel(2.5), "3");
            Comprobar.Expect(RaceLib.CountdownLabel(0.2), "1");
            Comprobar.Expect(RaceLib.CountdownLabel(-0.5), "¡Ya!");
            Comprobar.Expect(RaceLib.CountdownLabel(-2.0), Comprobar.IsNull);
            Comprobar.Expect(RaceLib.FormatRaceTime(65.37), "1:05,3");
        });
        Comprobar.Test("con nubes el circuito sube a la capa, la cruza y baja en picada", () =>
        {
            var c = RaceCourse.Around(position: Vector3.Create(0.0, 2500.0, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0), groundRadius: (Vector3 _1) => 2500.0, cloudRadius: 2585.0);
            var h = D.Build(new DartList<double>(), l1_ =>
            {
                foreach (var r in c.Rings)
                {
                    l1_.Add(r.Center.Length - 2500L);
                }
            });
            // Aros 3-4 y 7-8 en las nubes; 5-6 y la meta abajo.
            foreach (long i in DartList<long>.Of(new long[] { 2L, 3L, 6L, 7L }))
            {
                Comprobar.Expect(h[i], Comprobar.CloseTo(85L, 0.5));
            }
            foreach (long i in DartList<long>.Of(new long[] { 4L, 5L, 9L }))
            {
                Comprobar.Expect(h[i], Comprobar.LessThan(25L));
            }
            // De las nubes al aro 5 se bajan más de 60 u: la picada.
            Comprobar.Expect(h[3] - h[4], Comprobar.GreaterThan(60L));
            Comprobar.Expect(((RaceRing)(object)c.Rings.Last).Center.DistanceTo(c.Start), Comprobar.LessThan(15L));
        });
        Comprobar.Test("al cortar, los que no llegaron quedan en el lugar que iban", () =>
        {
            var order = RaceRules.Standings(DartList<(double Dist, long Next, double? Time)>.Of(new (double Dist, long Next, double? Time)[]
            {
                (Dist: 40.0, Next: 6L, Time: (double?)(null)),
                (Dist: 0.0, Next: 10L, Time: 92.5),
                (Dist: 90.0, Next: 8L, Time: (double?)(null)),
                (Dist: 0.0, Next: 10L, Time: 80.0),
                (Dist: 10.0, Next: 6L, Time: (double?)(null)),
            }));
            Comprobar.Expect(order, DartList<long>.Of(new long[] { 3L, 1L, 2L, 4L, 0L }));
            Comprobar.Expect(RaceRules.Cutoff, 20L);
        });
    }
}
