// Traducido de test/features/creatures/air_legs_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class AirLegsTestLib
{
    public const double _dt = 0.016666666666666666;

    /// <summary>
    /// Patas en el aire (`criaturas.md` §4.3.3): no hacen el paso, se
    /// recogen al despegar, solo se balancean unos grados en vuelo y se
    /// estiran al bajar.
    /// </summary>
    public static void MainOf()
    {
        // Una pesada, una que vuela en la pelea y una que salta lejos.
        foreach (long n in DartList<long>.Unmodifiable(new long[] { 68L, 70L, 135L, 69L, 20L, 67L }))
        {
            var sp = CreatureFamilyLib.SpeciesByNumber(n);
            Comprobar.Test($"{sp.Name}: en vuelo las patas se mueven ≤ 5°", () =>
            {
                var g = CreatureGenome.Create(sp, 1L);
                var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                for (long i = 0; i < 60; i++)
                {
                    b.DesiredVelocity.SetValues(2.0, 0.0, 0.0);
                    b.Step(AirLegsTestLib._dt);
                }
                b.Teleport(b.Center + Vector3.Create(0.0, 8L * g.Size + 6L, 0.0));
                b.Airborne = true;
                var lo = DartList<double>.Filled(b.Feet.Length, DartDouble.Infinity);
                var hi = DartList<double>.Filled(b.Feet.Length, -DartDouble.Infinity);
                // 8 s: acelera, aletea (sube y baja a 1 Hz) y gira en círculo.
                for (long i = 0; i < 480; i++)
                {
                    double t = i * AirLegsTestLib._dt;
                    double v = 4L + 4L * System.Math.Min(1.0, t / 2L);
                    double yaw = (t > 3L) ? (t - 3L) * 0.8 : 0.0;
                    b.DesiredVelocity.SetValues(v * System.Math.Cos(yaw), 1.5 * System.Math.Sin(2L * System.Math.PI * t), v * System.Math.Sin(yaw));
                    b.Step(AirLegsTestLib._dt);
                    // Pasado el recogido (0,3 s, con margen).
                    if (t < 1L)
                    {
                        continue;
                    }
                    Comprobar.Expect(b.ReachingGround, Comprobar.IsFalse);
                    for (long l = 0; l < b.Feet.Length; l++)
                    {
                        double a = b.LegPitch(l);
                        lo[l] = System.Math.Min(lo[l], a);
                        hi[l] = System.Math.Max(hi[l], a);
                    }
                }
                for (long l = 0; l < b.Feet.Length; l++)
                {
                    double amp = ((hi[l] - lo[l]) * 180L) / System.Math.PI;
                    Comprobar.Expect(amp, Comprobar.LessThanOrEqualTo(5L), reason: $"pata {l}: {D.S(amp)}°");
                }
                // Dobladas y sueltas bajo el cuerpo (dueño, 2026-12-23: estiradas
                // hacia atrás se veían «super raras»).
                long hind = b.Feet.Length - 1;
                Comprobar.Expect((b.LegPitch(hind) * 180L) / System.Math.PI, Comprobar.InInclusiveRange(-30L, -5L));
                foreach (var f in b.Feet)
                {
                    Comprobar.Expect(f.Position.DistanceTo(b.Center), Comprobar.LessThan(3L * g.Size));
                }
            });
        }
        Comprobar.Test("al bajar se estiran hacia el suelo antes de tocar", () =>
        {
            var g = CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(68L), 1L);
            var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
            for (long i = 0; i < 30; i++)
            {
                b.Step(AirLegsTestLib._dt);
            }
            b.Teleport(b.Center + Vector3.Create(0.0, 6.0, 0.0));
            b.Airborne = true;
            double reachedAt = -1.0;
            double t = 0.0;
            while (t < 10L)
            {
                b.DesiredVelocity.SetValues(4.0, -2.0, 0.0);
                b.Step(AirLegsTestLib._dt);
                t += AirLegsTestLib._dt;
                if (reachedAt < 0L && b.ReachingGround)
                {
                    reachedAt = t;
                }
                double h = b.Center.Y;
                if (h < g.LegLength * 0.9)
                {
                    break;
                }
            }
            Comprobar.Expect(reachedAt, Comprobar.GreaterThan(0L));
            // Estiradas: la trasera ya no va hacia atrás.
            Comprobar.Expect((b.LegPitch(b.Feet.Length - 1) * 180L) / System.Math.PI, Comprobar.GreaterThan(-10L));
        });
    }
}
