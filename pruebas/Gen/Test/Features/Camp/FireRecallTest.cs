// Traducido de test/features/camp/fire_recall_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Camp;

public static partial class FireRecallTestLib
{

    /// <summary>Volver a la fogata (`volver_a_la_fogata.md`).</summary>
    public static void MainOf()
    {
        var here = Vector3.Create(0.0, 12500.0, 0.0);
        const double dt = 0.016666666666666666;
        RecallEvent run(FireRecall r, double seconds, Vector3 at = null, double health = 100.0)
        {
            var last = RecallEvent.None;
            for (double t = 0.0; t < seconds; t += dt)
            {
                last = r.Step(dt, at: at ?? here, health: health);
                if (last != RecallEvent.None)
                {
                    return last;
                }
            }
            return last;
        }
        RecallStart begin(FireRecall r, bool grounded = true, bool mounted = false)
        {
            return r.Start(at: here, health: 100.0, grounded: grounded, mounted: mounted);
        }
        Comprobar.Test("quieto 3 s, llega; después espera 4 min", () =>
        {
            var r = new FireRecall();
            Comprobar.Expect(r.Ready, Comprobar.IsTrue);
            Comprobar.Expect(begin(r), RecallStart.Ok);
            Comprobar.Expect(run(r, 2.9), RecallEvent.None);
            Comprobar.Expect(run(r, 0.2), RecallEvent.Arrive);
            Comprobar.Expect(r.CooldownLeft, FireRecall.CooldownSeconds);
            Comprobar.Expect(begin(r), RecallStart.Cooling);
            run(r, FireRecall.CooldownSeconds + 0.1);
            Comprobar.Expect(r.Ready, Comprobar.IsTrue);
        });
        Comprobar.Test("moverse la corta y no gasta la espera", () =>
        {
            var r = new FireRecall();
            r.Start(at: here, health: 100.0, grounded: true, mounted: false);
            run(r, 1.0);
            var away = here + Vector3.Create(0.5, 0.0, 0.0);
            Comprobar.Expect(run(r, 0.1, at: away), RecallEvent.MovedAway);
            Comprobar.Expect(r.Channeling, Comprobar.IsFalse);
            Comprobar.Expect(r.Ready, Comprobar.IsTrue);
        });
        Comprobar.Test("un pequeño temblor (< 0,3 u) no la corta", () =>
        {
            var r = new FireRecall();
            r.Start(at: here, health: 100.0, grounded: true, mounted: false);
            Comprobar.Expect(run(r, 3.1, at: here + Vector3.Create(0.1, 0.0, 0.1)), RecallEvent.Arrive);
        });
        Comprobar.Test("un golpe la corta; la vida que sube sola, no", () =>
        {
            var r = new FireRecall();
            r.Start(at: here, health: 60.0, grounded: true, mounted: false);
            Comprobar.Expect(run(r, 1.0, health: 70.0), RecallEvent.None);
            Comprobar.Expect(run(r, 0.1, health: 55.0), RecallEvent.Hurt);
            Comprobar.Expect(r.Ready, Comprobar.IsTrue);
        });
        Comprobar.Test("montado o en el aire no empieza", () =>
        {
            var r = new FireRecall();
            Comprobar.Expect(begin(r, mounted: true), RecallStart.Mounted);
            Comprobar.Expect(begin(r, grounded: false), RecallStart.NotGrounded);
            Comprobar.Expect(r.Channeling, Comprobar.IsFalse);
        });
        Comprobar.Test("el velo de luz sube suave hasta el pico", () =>
        {
            var r = new FireRecall();
            r.Start(at: here, health: 100.0, grounded: true, mounted: false);
            double last = 0.0;
            for (long i = 0; i < 170; i++)
            {
                r.Step(dt, at: here, health: 100.0);
                Comprobar.Expect(r.Glow, Comprobar.GreaterThanOrEqualTo(last));
                Comprobar.Expect(r.Glow - last, Comprobar.LessThan(0.02));
                last = r.Glow;
            }
            Comprobar.Expect(last, Comprobar.CloseTo(FireRecall.GlowPeak, 0.02));
        });
        Comprobar.Test("textos en español e inglés", () =>
        {
            var es = new FireRecallText("es");
            var en = new FireRecallText("en");
            Comprobar.Expect(es.Prompt, "P  Volver a la fogata");
            Comprobar.Expect(en.Prompt, "P  Return to the campfire");
            Comprobar.Expect(es.Channeling(2.14), "Volviendo a la fogata… 2,1 s");
            Comprobar.Expect(es.Cooling(200.0), "Volver a la fogata: lista en 3:20");
            Comprobar.Expect(en.Cooling(65.0), "Return to the campfire: ready in 1:05");
        });
    }
}
