// Traducido de test/features/weather/lightning_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Weather;

public static partial class LightningTestLib
{

    public static void MainOf()
    {
        const double sea = 12500.0;
        var viewer = Vector3.Create(0.0, sea + 10L, 0.0);
        DartList<LightningStrike> collect(LightningField f, double seconds)
        {
            DartList<LightningStrike> @out = new DartList<LightningStrike>();
            for (long n = 0; n < (seconds / f.Slot); n++)
            {
                @out.AddAll(f.StrikesInSlot(n, viewer, sea));
            }
            return @out;
        }
        Comprobar.Test("sin tormenta no hay rayos", () =>
        {
            var f = new LightningField((Vector3 p, double t) => 0.5);
            Comprobar.Expect(collect(f, 600.0), Comprobar.IsEmpty);
        });
        Comprobar.Test("en plena tormenta, un rayo cada pocos segundos", () =>
        {
            var f = new LightningField((Vector3 p, double t) => 1.0);
            var s = collect(f, 600.0);
            // Entre uno cada 3 s y uno cada 20 s.
            Comprobar.Expect(s.Length, Comprobar.InInclusiveRange(30L, 200L));
            foreach (var x in s)
            {
                Comprobar.Expect(x.Ground.Length, Comprobar.CloseTo(sea, 0.01));
                Comprobar.Expect((x.Ground - viewer).Length, Comprobar.LessThanOrEqualTo(LightningField.Reach + 20L));
            }
        });
        Comprobar.Test("deterministas: dos jugadores ven el mismo rayo", () =>
        {
            var a = new LightningField((Vector3 p, double t) => 1.0);
            var b = new LightningField((Vector3 p, double t) => 1.0);
            Comprobar.Expect(a.StrikesInSlot(17L, viewer, sea), b.StrikesInSlot(17L, viewer, sea));
        });
        Comprobar.Test("el trueno llega después, más tarde cuanto más lejos", () =>
        {
            Comprobar.Expect(LightningField.ThunderDelay(1500.0), Comprobar.CloseTo(10L, 1e-9));
            Comprobar.Expect(LightningField.ThunderLoudness(100.0), Comprobar.GreaterThan(LightningField.ThunderLoudness(2000.0)));
        });
        Comprobar.Test("la agenda destella al caer y entrega el trueno con retraso", () =>
        {
            var sched = new LightningSchedule(new LightningField((Vector3 p, double t2) => 1.0), sea);
            long flashes = 0;
            long thunders = 0;
            double t = 0.0;
            const double dt = 0.03333333333333333;
            for (long k = 0; k < 30L * 120L; k++)
            {
                var started = sched.Update(viewer, t, t + dt);
                t += dt;
                if (started.IsNotEmpty)
                {
                    flashes += started.Length;
                }
                thunders += sched.TakeThunder().Length;
            }
            Comprobar.Expect(flashes, Comprobar.GreaterThan(3L));
            // Los que cayeron en los últimos ~19 s aún no se oyen.
            Comprobar.Expect(thunders, Comprobar.InInclusiveRange(1L, flashes));
        });
        Comprobar.Test("un aviso cercano alumbra fuerte", () =>
        {
            var sched = new LightningSchedule(new LightningField((Vector3 p, double t) => 0.0), sea);
            sched.AddLocal(new LightningStrike(ground: viewer.Normalized() * sea, time: 5.0, seed: 1L, warning: true));
            Comprobar.Expect(sched.Flash(viewer, 5.02), Comprobar.GreaterThan(0.6));
            Comprobar.Expect(sched.Flash(viewer, 5L + LightningField.FlashTime + 0.1), 0L);
        });
        Comprobar.Group("peligro en la tormenta", () =>
        {
            Comprobar.Test("en el suelo nunca pasa nada", () =>
            {
                var h = new StormHazard();
                for (long k = 0; k < 6000; k++)
                {
                    Comprobar.Expect(h.Step(0.05, altitude: 5.0, cloudBase: 32.0, storm: 1.0), StormEvent.None);
                }
            });
            Comprobar.Test("sobre las nubes: dos avisos y después el golpe", () =>
            {
                var h = new StormHazard();
                DartList<(double, StormEvent)> events = new DartList<(double, StormEvent)>();
                for (long k = 0; k < 400; k++)
                {
                    var e = h.Step(0.05, altitude: 60.0, cloudBase: 32.0, storm: 1.0);
                    if (e != StormEvent.None)
                    {
                        events.Add((k * 0.05, e));
                    }
                }
                Comprobar.Expect(events.Map((System.Func<(double, StormEvent), StormEvent>)(((double, StormEvent) e) => e.Item2)).Take(3L).ToList(), DartList<StormEvent>.Of(new StormEvent[] { StormEvent.Warning, StormEvent.Warning, StormEvent.Hit }));
                Comprobar.Expect(events[2].Item1, Comprobar.CloseTo(StormHazard.HitAt, 0.1));
            });
            Comprobar.Test("bajar tras el aviso evita el golpe", () =>
            {
                var h = new StormHazard();
                for (long k = 0; k < 140; k++)
                {
                    h.Step(0.05, altitude: 60.0, cloudBase: 32.0, storm: 1.0);
                    // 7 s
                }
                for (long k = 0; k < 200; k++)
                {
                    Comprobar.Expect(h.Step(0.05, altitude: 10.0, cloudBase: 32.0, storm: 1.0), StormEvent.None);
                }
                Comprobar.Expect(h.Exposed, 0L);
            });
        });
    }
}
