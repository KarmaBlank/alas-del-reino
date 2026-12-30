// Traducido de test/features/resources/log_body_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;


public partial class LogBodyTestFlat : LogGround
{
    public readonly double R;

    public LogBodyTestFlat(double r)
    {
        this.R = r;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return R;
    }

    public Vector3 ObstaclePush(Vector3 p, double radius)
    {
        return null;
    }
}
public static partial class LogBodyTestLib
{

    /// <summary>
    /// `recursos.md` §5.15: los troncos caídos y la leña atajan el cuerpo del
    /// viajero y se dejan empujar un poco al caminar contra ellos.
    /// </summary>
    public static void MainOf()
    {
        const double r = 1000.0;
        const double body = 0.15;
        const double dt = 0.008333333333333333;
        // Suelo liso del planeta de prueba, sin obstáculos.
        var ground = new LogBodyTestFlat(r);
        // Un trozo de leña (0,9 × 0,3, como el del juego) acostado a lo largo
        // de x, apoyado en el suelo.
        FallingLog firewood()
        {
            return new FallingLog(default(FallingLog.CtorLying), center: Vector3.Create(0.0, r + 0.3, 0.0), axis: Vector3.Create(1.0, 0.0, 0.0), length: 0.9, radius: 0.3, asleep: true);
        }
        // Un tronco entero (2,9 × 0,36, medido en el juego).
        FallingLog trunk()
        {
            return new FallingLog(default(FallingLog.CtorLying), center: Vector3.Create(0.0, r + 0.36, 0.0), axis: Vector3.Create(1.0, 0.0, 0.0), length: 3.0, radius: 0.36, asleep: true);
        }
        Comprobar.Test("el cuerpo no lo atraviesa: lo saca por el costado", () =>
        {
            var w = firewood();
            // El cuerpo metido 0,1 u en el tronco, de costado (z).
            var p = Vector3.Create(0.1, r + 0.12, 0.14);
            var push = FallingLog.CapsulePush(p, body, w.Center, w.Axis, w.Length, w.Radius);
            var @out = p + push;
            var again = FallingLog.CapsulePush(@out, body, w.Center, w.Axis, w.Length, w.Radius);
            Comprobar.Expect((again is null) || again.Length < 1e-6, Comprobar.IsTrue, reason: "después del empuje ya no lo toca");
            Comprobar.Expect(push.Z, Comprobar.GreaterThan(0L), reason: "hacia el lado del cuerpo");
            // Lejos o más allá de la punta, nada.
            Comprobar.Expect(FallingLog.CapsulePush(Vector3.Create(0.0, r + 0.12, 0.5), body, w.Center, w.Axis, w.Length, w.Radius), Comprobar.IsNull);
            Comprobar.Expect(FallingLog.CapsulePush(Vector3.Create(1.0, r + 0.12, 0.0), body, w.Center, w.Axis, w.Length, w.Radius), Comprobar.IsNull);
        });
        // El cuerpo camina a 1,8 u/s hacia −z contra el tronco durante [secs]:
        // cuánto se mueve el tronco.
        double walkInto(FallingLog log, double secs)
        {
            var start = log.Center.Clone();
            var body0 = Vector3.Create(0.0, r + 0.12, log.Radius + body);
            var vel = Vector3.Create(0.0, 0.0, -1.8);
            for (long i = 0; i < (secs / dt); i++)
            {
                // El cuerpo se queda pegado al tronco (lo ataja) y sigue empujando.
                var c = log.Center;
                var at = Vector3.Create(c.X, c.Y, c.Z);
                var n = (body0 - at);
                n.Y = 0.0;
                if (n.Length2 > 1e-10)
                {
                    n.Normalize();
                    body0.SetFrom(D.Also(at + (n * (log.Radius + body)), o1_ => { o1_.Y = r + 0.12; }));
                    log.Shove(at, n, vel);
                }
                log.Step(dt, ground);
            }
            return (log.Center - start).Length;
        }
        Comprobar.Test("la leña se empuja caminando contra ella", () =>
        {
            double moved = walkInto(firewood(), 1.0);
            Comprobar.Expect(moved, Comprobar.GreaterThan(0.3));
            Comprobar.Expect(moved, Comprobar.LessThan(1.8), reason: "un poco: más lento que el paso");
        });
        Comprobar.Test("un tronco entero se mueve poco, mucho menos que la leña", () =>
        {
            double moved = walkInto(trunk(), 1.0);
            Comprobar.Expect(moved, Comprobar.LessThan(0.3));
            Comprobar.Expect(moved, Comprobar.LessThan(walkInto(firewood(), 1.0) / 2L));
        });
        Comprobar.Test("si el cuerpo va para otro lado no lo empuja ni lo despierta", () =>
        {
            var w = firewood();
            w.Shove(w.Center.Clone(), Vector3.Create(0.0, 0.0, 1.0), Vector3.Create(0.0, 0.0, 1.8));
            Comprobar.Expect(w.Asleep, Comprobar.IsTrue);
            Comprobar.Expect(w.Velocity.Length, 0L);
        });
        Comprobar.Test("empujado, se vuelve a dormir quieto en el suelo", () =>
        {
            var w = firewood();
            walkInto(w, 0.5);
            // De costado rueda: el giro se apaga en unos segundos.
            for (long i = 0; i < 10L * 120L && (!w.Asleep); i++)
            {
                w.Step(dt, ground);
            }
            Comprobar.Expect(w.Asleep, Comprobar.IsTrue);
            Comprobar.Expect(w.Center.Length - r, Comprobar.CloseTo(0.3, 0.03));
        });
    }
}
