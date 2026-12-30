// Traducido de test/features/sky/night_look_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Sky;

public static partial class NightLookTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("NightLook (lighting.md, «Noche más oscura» y «Noche como BotW»)", () =>
        {
            Comprobar.Test("de día y en el crepúsculo no toca la exposición", () => { Comprobar.Expect(NightLook.ExposureScale(0.0), 1L); });
            Comprobar.Test("con la luna alta baja a exposureKeep", () =>
            {
                Comprobar.Expect(NightLook.ExposureScale(1.0), Comprobar.CloseTo(NightLook.ExposureKeep, 1e-9));
                Comprobar.Expect(NightLook.ExposureKeep, Comprobar.InExclusiveRange(0.5, 1L));
            });
            Comprobar.Test("baja de a poco, sin salto", () =>
            {
                double last = NightLook.ExposureScale(0.0);
                for (long i = 1; i <= 20; i++)
                {
                    double now = NightLook.ExposureScale((double)i / 20);
                    Comprobar.Expect(now, Comprobar.LessThan(last));
                    Comprobar.Expect(last - now, Comprobar.LessThan(0.03));
                    last = now;
                }
            });
            Comprobar.Test("la luna alumbra menos que la de 1,7 y 0,85, más que la de 0,4", () =>
            {
                Comprobar.Expect(NightLook.MoonIntensity, Comprobar.LessThan(0.85));
                Comprobar.Expect(NightLook.MoonIntensity, Comprobar.GreaterThan(0.4));
            });
            // Verde claramente sobre el rojo y el azul sin pasar mucho al verde
            // (el azul marino de antes tenía z ≈ 2,5 × y).
            bool teal(Vector3 c)
            {
                return c.Y >= c.X * 1.6 && c.Z <= c.Y * 1.4;
            }
            Comprobar.Test("el cielo es verde azulado, no azul marino", () =>
            {
                foreach (var c in DartList<Vector3>.Of(new Vector3[] { NightLook.SkyZenith, NightLook.SkyHorizon, NightLook.SkyGround }))
                {
                    Comprobar.Expect(teal(c), Comprobar.IsTrue, reason: $"{D.S(c)}");
                    // Nunca negro.
                    Comprobar.Expect(NightLook.Luma(c), Comprobar.GreaterThan(0.02));
                }
            });
            Comprobar.Test("el horizonte, más claro que arriba y que el suelo (siluetas)", () =>
            {
                double h = NightLook.Luma(NightLook.SkyHorizon);
                Comprobar.Expect(h, Comprobar.GreaterThan(NightLook.Luma(NightLook.SkyZenith)));
                Comprobar.Expect(h, Comprobar.GreaterThan(NightLook.Luma(NightLook.SkyGround)));
            });
            Comprobar.Test("relleno, rebote y neblina verde azulados", () =>
            {
                Comprobar.Expect(teal(NightLook.Fill), Comprobar.IsTrue);
                Comprobar.Expect(teal(NightLook.Bounce), Comprobar.IsTrue);
                Comprobar.Expect(teal(NightLook.HazeColor), Comprobar.IsTrue);
            });
            Comprobar.Test("la luna, blanca fría (más verde que antes, no azul)", () =>
            {
                var m = NightLook.MoonColor;
                Comprobar.Expect(m.Z, Comprobar.GreaterThanOrEqualTo(m.Y));
                Comprobar.Expect(m.Y, Comprobar.GreaterThan(0.8));
                Comprobar.Expect(m.X, Comprobar.GreaterThan(0.6));
            });
        });
        Comprobar.Group("CloudVeil (clouds.md §14)", () =>
        {
            Comprobar.Test("entra y sale lento: más de medio segundo", () =>
            {
                // Con ritmo r, en t segundos sube 1 − e^(−r·t): a 0,2 s, poco.
                Comprobar.Expect(CloudVeil.Rate, Comprobar.LessThanOrEqualTo(2L));
            });
            Comprobar.Test("dentro de la nube, a 200 u se sigue viendo algo del paisaje", () =>
            {
                double d = CloudVeil.Density(1.0);
                Comprobar.Expect(d, Comprobar.LessThan(0.006));
                // e^(−0,005·200) ≈ 0,37.
                Comprobar.Expect(d, Comprobar.GreaterThan(CloudVeil.Density(0.0)));
                Comprobar.Expect(CloudVeil.Density(4.0), d);
            });
        });
    }
}
