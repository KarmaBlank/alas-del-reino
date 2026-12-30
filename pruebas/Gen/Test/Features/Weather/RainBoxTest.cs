// Traducido de test/features/weather/rain_box_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Weather;

public static partial class RainBoxTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("la gota queda quieta en el mundo aunque la cámara se mueva", () =>
        {
            var box = new RainBox(size: 7.0);
            var @base = Vector3.Create(2.0, 3.0, 0.5);
            // lejos del borde de la caja
            var cam = Vector3.Create(12500.0, 10.0, -3.0);
            var a = box.DropAt(@base, cam);
            // Un poco de cámara (sin salir de la caja): la gota no se mueve.
            var b = box.DropAt(@base, cam + Vector3.Create(0.6, -0.4, 0.3));
            Comprobar.Expect((a - b).Length, Comprobar.LessThan(1e-3));
        });
        Comprobar.Test("la gota siempre se dibuja dentro de la caja alrededor de la cámara", () =>
        {
            var box = new RainBox(size: 7.0);
            var up = Vector3.Create(0.0, 1.0, 0.0);
            for (long k = 0; k < 500; k++)
            {
                box.Update((double)1L / 60L, up, Vector3.Create(0.8, 0.0, 0.2), RainBox.RainFall);
                var cam = Vector3.Create(12500L + k * 0.7, 3.0 * k, (-k) * 0.2);
                var p = box.DropAt(Vector3.Create(1.0, 6.0, 3.0), cam);
                Comprobar.Expect(System.Math.Abs((p.X - cam.X)), Comprobar.LessThanOrEqualTo(3.5 + 1e-6));
                Comprobar.Expect(System.Math.Abs((p.Y - cam.Y)), Comprobar.LessThanOrEqualTo(3.5 + 1e-6));
                Comprobar.Expect(System.Math.Abs((p.Z - cam.Z)), Comprobar.LessThanOrEqualTo(3.5 + 1e-6));
            }
        });
        Comprobar.Test("las gotas caen hacia el centro del planeta", () =>
        {
            var box = new RainBox(size: 7.0);
            var up = Vector3.Create(1.0, 0.0, 0.0);
            var cam = Vector3.Create(12500.0, 0.0, 0.0);
            var before = box.DropAt(Vector3.Create(3.0, 3.0, 3.0), cam);
            box.Update(0.1, up, new Vector3(default(Vector3.CtorZero)), RainBox.RainFall);
            var after = box.DropAt(Vector3.Create(3.0, 3.0, 3.0), cam);
            Comprobar.Expect(after.X - before.X, Comprobar.CloseTo(-0.32, 1e-3));
        });
        Comprobar.Test("tras horas de juego no pierde precisión", () =>
        {
            var box = new RainBox(size: 7.0);
            var up = Vector3.Create(0.0, 1.0, 0.0);
            for (long k = 0; k < 100000; k++)
            {
                box.Update((double)1L / 60L, up, Vector3.Create(1.3, 0.0, 0.4), RainBox.RainFall);
            }
            var s = box.Shift(Vector3.Create(12500.0, 0.0, 0.0));
            Comprobar.Expect(s.X, Comprobar.InInclusiveRange(0L, 7L));
            Comprobar.Expect(s.Y, Comprobar.InInclusiveRange(0L, 7L));
        });
    }
}
