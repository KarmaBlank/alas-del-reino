// Traducido de test/features/sky/wind_wisps_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Sky;

public static partial class WindWispsTestLib
{

    public static void MainOf()
    {
        var center = Vector3.Create(0.0, 2500.0, 0.0);
        var wind = Vector3.Create(1.0, 0.0, 0.35);
        // Un poco después de empezar la primera brisa (`Breeze`).
        var (start, length) = Breeze.Window(0L);
        double inBreeze = start + length * 0.3;
        Comprobar.Test("en la brisa, los hilos nacen cerca del viajero y no todos a la vez", () =>
        {
            var wisps = new WindWisps();
            wisps.Update(inBreeze, center, wind);
            var first = wisps.Active(inBreeze);
            Comprobar.Expect(first.Every((Vector4 w) => w.Xyz.DistanceTo(center) < 16L), Comprobar.IsTrue);
            // Escalonados: algunos todavía no se ven (edad < 0).
            Comprobar.Expect(first.Where((Vector4 w) => w.W < 0L).Length, Comprobar.GreaterThan(0L));
        });
        // Cuántos hilos empiezan a verse entre [from] y [to] (s).
        long births(double from, double to)
        {
            var wisps = new WindWisps();
            long n = 0;
            for (double t = from; t < to; t += (double)1L / 30L)
            {
                wisps.Update(t, center, wind);
                n += wisps.TakeBirths().Length;
            }
            return n;
        }
        Comprobar.Test("nacen sobre todo con la brisa; en calma, pocos", () =>
        {
            var (s1, _) = Breeze.Window(1L);
            // La calma entre la primera brisa y la segunda: al menos 16 s.
            double calm = births(start + length + 1L, s1 - 1L) / (s1 - start - length - 2L);
            double breeze = births(start, start + length) / length;
            Comprobar.Expect(breeze, Comprobar.GreaterThan(0.8));
            Comprobar.Expect(calm, Comprobar.LessThan(1.6));
            Comprobar.Expect(breeze, Comprobar.GreaterThan(calm));
        });
        Comprobar.Test("la ráfaga puede venir de afuera (el clima)", () =>
        {
            long count(double gust)
            {
                var wisps = new WindWisps();
                long n = 0;
                for (double t = 0.0; t < 20L; t += (double)1L / 30L)
                {
                    wisps.Update(t, center, wind, breeze: gust);
                    n += wisps.TakeBirths().Length;
                }
                return n;
            }
            Comprobar.Expect(count(1.0), Comprobar.GreaterThan(count(0.0)));
        });
        Comprobar.Test("al entrar a otro mundo con el reloj atrás, siguen naciendo", () =>
        {
            var wisps = new WindWisps();
            for (double t = 600.0; t < 610L; t += 0.1) wisps.Update(t, center, wind, breeze: 0.6);
            wisps.TakeBirths();
            for (double t = 150.0; t < 160L; t += 0.1) wisps.Update(t, center, wind, breeze: 0.6);
            Comprobar.Expect(wisps.TakeBirths().Length, Comprobar.GreaterThan(5L));
        });
        Comprobar.Test("si el viajero se va lejos, renacen junto a él", () =>
        {
            var wisps = new WindWisps();
            wisps.Update(inBreeze, center, wind);
            var away = Vector3.Create(40.0, 2500.0, 0.0);
            wisps.Update(inBreeze + 0.1, away, wind);
            Comprobar.Expect(wisps.Active(inBreeze + 0.1).Every((Vector4 w) => w.Xyz.DistanceTo(away) < 16L), Comprobar.IsTrue);
        });
    }
}
