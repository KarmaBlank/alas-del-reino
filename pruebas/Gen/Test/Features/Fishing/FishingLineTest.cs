// Traducido de test/features/fishing/fishing_line_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Fishing;

public static partial class FishingLineTestLib
{

    // El sedal como cuerda (pesca_y_cocina.md §4.2.14).
    public static void MainOf()
    {
        // Un planeta grande: el agua a radio 100, la punta 1,2 u arriba y el
        // corcho a 4 u, en el agua.
        var up = Vector3.Create(0.0, 1.0, 0.0);
        var tip = Vector3.Create(0.0, 101.2, 0.0);
        var bobber = Vector3.Create(4.0, 100.0, 0.0);
        bobber.Normalize();
        bobber.Scale(100.0);
        FishingLine settle(double taut, double secs = 3.0)
        {
            var l = new FishingLine();
            l.Reset(tip, bobber);
            for (double t = 0.0; t < secs; t += (double)1L / 60L)
            {
                l.Update((double)1L / 60L, tip, bobber, up, (Vector3 d) => 100.0, taut, t);
            }
            return l;
        }
        Comprobar.Test("floja cuelga con su curva", () =>
        {
            var l = settle(0.0);
            Comprobar.Expect(l.SagBelow(up), Comprobar.GreaterThan(0.15));
        });
        Comprobar.Test("tensa queda casi recta", () =>
        {
            double loose = settle(0.0).SagBelow(up);
            double tight = settle(1.0).SagBelow(up);
            Comprobar.Expect(tight, Comprobar.LessThan(0.02));
            Comprobar.Expect(tight, Comprobar.LessThan(loose * 0.15));
        });
        Comprobar.Test("a media tensión cuelga menos que floja", () =>
        {
            Comprobar.Expect(settle(0.6).SagBelow(up), Comprobar.LessThan(settle(0.0).SagBelow(up)));
        });
        Comprobar.Test("no se hunde: flota sobre el agua", () =>
        {
            var l = settle(0.0);
            foreach (var p in l.Points)
            {
                Comprobar.Expect(p.Length, Comprobar.GreaterThanOrEqualTo(100L - 1e-3));
            }
        });
        Comprobar.Test("flota sobre las olas: sigue la superficie, no un radio fijo", () =>
        {
            double wavy(Vector3 d)
            {
                return 100L + 0.05 * System.Math.Sin(d.X * 300L);
            }
            var l = new FishingLine();
            l.Reset(tip, bobber);
            for (double t = 0.0; t < 3L; t += (double)1L / 60L)
            {
                l.Update((double)1L / 60L, tip, bobber, up, wavy, 0.0, t);
            }
            for (long i = 1; i < l.Points.Length - 1; i++)
            {
                var p = l.Points[i];
                // El suelo se alisa un poco (facetas de la orilla): ± 1 cm.
                Comprobar.Expect(p.Length, Comprobar.GreaterThanOrEqualTo(wavy(p.Normalized()) - 0.01));
            }
        });
        Comprobar.Test("los extremos siguen a la punta y al corcho", () =>
        {
            var l = settle(0.3);
            Comprobar.Expect(((Vector3)(object)l.Points.First).DistanceTo(tip), Comprobar.LessThan(1e-4));
            Comprobar.Expect(((Vector3)(object)l.Points.Last).DistanceTo(bobber), Comprobar.LessThan(1e-4));
        });
        Comprobar.Test("vibra solo cerca del tope, y no en los extremos", () =>
        {
            var l = settle(0.5);
            Comprobar.Expect(l.HumAt(12L), 0L);
            var t = settle(1.0);
            double most = 0.0;
            for (double c = 0.0; c < 0.2; c += 0.003)
            {
                t.Update(0.0, tip, bobber, up, (Vector3 d) => 100.0, 1.0, c);
                most = (most > System.Math.Abs(t.HumAt(12L))) ? most : System.Math.Abs(t.HumAt(12L));
            }
            Comprobar.Expect(most, Comprobar.GreaterThan(FishingLine.HumAmp * 0.5));
            Comprobar.Expect(t.HumAt(0L), 0L);
            Comprobar.Expect(System.Math.Abs(t.HumAt(24L)), Comprobar.LessThan(1e-9));
        });
        Comprobar.Test("suave: sin puntas filosas aunque la punta se mueva", () =>
        {
            var l = new FishingLine();
            l.Reset(tip, bobber);
            for (double t = 0.0; t < 4L; t += (double)1L / 60L)
            {
                var from = Vector3.Create(0.3 * System.Math.Sin(t * 5L), 101.2 + 0.05 * System.Math.Sin(t * 11L), 0.4 * System.Math.Cos(t * 3L));
                l.Update((double)1L / 60L, from, bobber, up, (Vector3 d) => 100.0, 0.0, t);
            }
            double worst = 0.0;
            for (long i = 1; i < l.Points.Length - 1; i++)
            {
                var a = (l.Points[i] - l.Points[i - 1]).Normalized();
                var b = (l.Points[i + 1] - l.Points[i]).Normalized();
                worst = System.Math.Max(worst, System.Math.Acos(D.Clamp((double)a.Dot(b), -1.0, 1.0)));
            }
            Comprobar.Expect(worst, Comprobar.LessThan(0.6), reason: $"quiebre más filoso {D.S(worst)} rad");
        });
        Comprobar.Test("la física va a paso fijo: igual con 30 o 144 cuadros por segundo", () =>
        {
            FishingLine run(double fps)
            {
                var l = new FishingLine();
                l.Reset(tip, bobber);
                for (double t = 0.0; t < 2L; t += 1L / fps)
                {
                    l.Update(1L / fps, tip, bobber, up, (Vector3 d) => 100.0, 0.0, t);
                }
                return l;
            }
            Comprobar.Expect(System.Math.Abs((run(30.0).SagBelow(up) - run(144.0).SagBelow(up))), Comprobar.LessThan(0.03));
        });
    }
}
