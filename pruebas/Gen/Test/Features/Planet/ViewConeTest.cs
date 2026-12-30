// Traducido de test/features/planet/view_cone_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class ViewConeTestLib
{

    public static void MainOf()
    {
        var eye = Vector3.Create(0.0, 12500.0, 0.0);
        Comprobar.Test("atrás no se ve; adelante, al borde y encima sí", () =>
        {
            var v = new ViewCone(eye, Vector3.Create(0.0, 0.0, -1.0), 0.9);
            Comprobar.Expect(v.Hides(eye + Vector3.Create(0.0, 0.0, 10.0), 0.5), Comprobar.IsTrue);
            Comprobar.Expect(v.Hides(eye + Vector3.Create(0.0, 0.0, -10.0), 0.5), Comprobar.IsFalse);
            Comprobar.Expect(v.Hides(eye + Vector3.Create(0.2, 0.0, 0.3), 0.5), Comprobar.IsFalse);
            // Una grande de costado asoma aunque su centro quede fuera.
            var side = eye + Vector3.Create(10.0, 0.0, 0.0);
            Comprobar.Expect(v.Hides(side, 0.3), Comprobar.IsTrue);
            Comprobar.Expect(v.Hides(side, 6.0), Comprobar.IsFalse);
        });
        Comprobar.Test("mirando al agua, lo que se refleja cuenta como visto", () =>
        {
            // Mira 60° hacia abajo: lo de arriba adelante sale en el reflejo.
            var f = Vector3.Create(0.0, -System.Math.Sin(1.05), -System.Math.Cos(1.05));
            var v = new ViewCone(eye, f, 0.5);
            Comprobar.Expect(v.Hides(eye + Vector3.Create(0.0, 9.0, -5.0), 0.3), Comprobar.IsFalse);
            Comprobar.Expect(v.Hides(eye + Vector3.Create(0.0, 9.0, 5.0), 0.3), Comprobar.IsTrue);
        });
        Comprobar.Test("nada dentro de la pantalla se da por escondido", () =>
        {
            var rnd = new DartRandom(4L);
            for (long i = 0; i < 4000; i++)
            {
                Vector3 dir()
                {
                    var o1_ = Vector3.Create(rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5);
                    o1_.Normalize();
                    return o1_;
                }
                var f = dir();
                double half = 0.3 + rnd.NextDouble() * 0.8;
                var v = new ViewCone(eye, f, half);
                var c = eye + (dir() * (rnd.NextDouble() * 40L));
                double r = rnd.NextDouble() * 3L;
                var p = c + (dir() * (r * rnd.NextDouble()));
                var to = p - eye;
                if (to.Length < 1e-6)
                {
                    continue;
                }
                if (to.Normalized().Dot(f) > System.Math.Cos(half))
                {
                    Comprobar.Expect(v.Hides(c, r), Comprobar.IsFalse);
                }
            }
        });
    }
}
