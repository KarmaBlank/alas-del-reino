// Traducido de test/features/creatures/wild_run_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class WildRunTestLib
{
    public const double _r = 12500.0;
    public const double _dt = 0.016666666666666666;

    /// <summary>Corre [run] a 6 u/s hacia donde diga; [each] mira cada cuadro.</summary>
    public static Vector3 _go(WildRun run, double seconds, System.Func<Vector3, Vector3, bool> free = null, System.Action<FlightInput, Vector3> each = null)
    {
        var pos = Vector3.Create(0.0, WildRunTestLib._r, 0.0);
        for (double t = 0.0; t < seconds && (!run.Thrown); t += WildRunTestLib._dt)
        {
            var b = run.Hold.Buck;
            var @out = run.Step(WildRunTestLib._dt, new FlightInput(turn: (b is { } t1_ ? ((double?)t1_.X) : default(double?)) ?? 0.0, pitch: (b is { } t2_ ? ((double?)t2_.Y) : default(double?)) ?? 0.0), position: pos, forward: run.Heading, free: (Vector3 h) => (free is { } t3_ ? t3_(pos, h) : default(bool?)) ?? true);
            pos.Add(@out.Walk * (6L * WildRunTestLib._dt));
            pos.Scale(WildRunTestLib._r / pos.Length);
            if (each is { } t4_) t4_(@out, pos);
        }
        return pos;
    }

    public static WildRun _run(long seed = 4, bool swims = false, double? takeOffAt = default)
    {
        return new WildRun(hold: new HoldOn(seed: seed, difficulty: 1.0), position: Vector3.Create(0.0, WildRunTestLib._r, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0), swims: swims, takeOffAt: takeOffAt, seed: seed);
    }

    public static void MainOf()
    {
        Comprobar.Test("corre sola y no se aleja mucho de donde empezó", () =>
        {
            for (long s = 0; s < 20; s++)
            {
                var run = WildRunTestLib._run(seed: s);
                var home = run.Home.Clone();
                double most = 0.0;
                double moved = 0.0;
                var last = home.Clone();
                WildRunTestLib._go(run, 40.0, each: (FlightInput _1, Vector3 p) =>
                {
                    double d = p.DistanceTo(home);
                    if (d > most)
                    {
                        most = d;
                    }
                    moved += p.DistanceTo(last);
                    last = p.Clone();
                });
                Comprobar.Expect(most, Comprobar.LessThan(WildRun.Range + 20L), reason: $"{s}");
                Comprobar.Expect(moved, Comprobar.GreaterThan(30L));
            }
        });
        Comprobar.Test("no se mete al agua: dobla hacia el lado libre", () =>
        {
            for (long s = 0; s < 20; s++)
            {
                var run = WildRunTestLib._run(seed: s);
                double most = 0.0;
                // Agua desde x = 12: mira 5 u adelante.
                WildRunTestLib._go(run, 15.0, free: (Vector3 p, Vector3 h) => p.X + h.X * WildRun.Ahead < 12L, each: (FlightInput _1, Vector3 p) =>
                {
                    if (p.X > most)
                    {
                        most = p.X;
                    }
                });
                Comprobar.Expect(most, Comprobar.LessThan(13L), reason: $"{s}");
            }
        });
        Comprobar.Test("gira hacia el lado del tirón", () =>
        {
            var run = WildRunTestLib._run();
            Vector3 before = default;
            long seen = 0;
            WildRunTestLib._go(run, 20.0, each: (FlightInput @out, Vector3 pos) =>
            {
                Buck b = (run.Hold.Phase == BuckPhase.Pull) ? (Buck)(run.Hold.Buck) : (Buck)(null);
                var from = before;
                before = run.Heading.Clone();
                if ((b is null) || (b == Buck.Stop) || (from is null))
                {
                    return;
                }
                if (pos.DistanceTo(run.Home) > WildRun.Range)
                {
                    return;
                }
                double right = pos.Normalized().Cross(from).Dot(run.Heading);
                Comprobar.Expect(right * b.X, Comprobar.GreaterThan(0L));
                seen++;
            });
            Comprobar.Expect(seen, Comprobar.GreaterThan(20L));
        });
        Comprobar.Test("la de agua se hunde; la de tierra corcovea", () =>
        {
            foreach (bool swims in DartList<bool>.Of(new bool[] { true, false }))
            {
                var run = WildRunTestLib._run(swims: swims);
                long down = 0;
                long hop = 0;
                WildRunTestLib._go(run, 15.0, each: (FlightInput @out, Vector3 _1) =>
                {
                    if (@out.Descend)
                    {
                        down++;
                    }
                    if (@out.Action)
                    {
                        hop++;
                    }
                });
                Comprobar.Expect(down > 0, swims);
                Comprobar.Expect(hop > 0, !swims);
            }
        });
        Comprobar.Test("sin agarre en el aire, baja antes de tirarte", () =>
        {
            var run = WildRunTestLib._run(takeOffAt: 0.0);
            run.Hold.Grip = 0.0;
            FlightInput go(bool airborne)
            {
                return run.Step(WildRunTestLib._dt, new FlightInput(), position: Vector3.Create(0.0, WildRunTestLib._r + 20L, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0), free: (Vector3 _1) => true, altitude: 20.0, airborne: airborne);
            }
            Comprobar.Expect(go(true).Pitch, Comprobar.LessThan(0L));
            Comprobar.Expect(run.Thrown, Comprobar.IsFalse);
            go(false);
            Comprobar.Expect(run.Thrown, Comprobar.IsTrue);
        });
    }
}
