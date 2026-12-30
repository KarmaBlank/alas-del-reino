// Traducido de test/features/weather/rain_shelter_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Weather;

public static partial class RainShelterTestLib
{

    /// <summary>
    /// `clima.md` §10.11: bajo techo no caen gotas; en la boca del túnel la
    /// cortina queda afuera, con fundido.
    /// </summary>
    public static void MainOf()
    {
        const double radius = 12500.0;
        // Un marco plano chico en el ecuador (x este, z norte, h arriba).
        var frame = new BaseFrame(Vector3.Create(radius, 0.0, 0.0), Vector3.Create(1.0, 0.0, 0.0));
        Vector3 at(double x, double z, double h)
        {
            return frame.ToWorld(x, z, h);
        }
        Comprobar.Group("Túnel (lo sólido del picado)", () =>
        {
            // Al oeste (x < 0) el cerro: el suelo de arriba a 5 u; al este, aire.
            double? hill(Vector3 d)
            {
                (double H, double X, double Z) l = frame.ToLocal(d * radius);
                return (l.X < 0L) ? (double?)(frame.ToWorld(l.X, l.Z, 5.0).Length) : (double?)(null);
            }
            var s = new RainShelter();
            s.Build(at(-1.5, 0.0, 0.4), hill);
            Comprobar.Test("adentro no hay gotas", () =>
            {
                foreach (double h in DartList<double>.Of(new double[] { 0.0, 0.8, 2.0, 3.4 }))
                {
                    Comprobar.Expect(s.OpenAt(at(-2.5, 0.3, h)), Comprobar.LessThan(0.01), reason: $"h {D.S(h)}");
                }
            });
            Comprobar.Test("en la boca, afuera sí llueve", () =>
            {
                foreach (double h in DartList<double>.Of(new double[] { 0.0, 1.0, 2.0 }))
                {
                    Comprobar.Expect(s.OpenAt(at(1.2, -0.4, h)), Comprobar.GreaterThan(0.99), reason: $"h {D.S(h)}");
                }
            });
            Comprobar.Test("la cortina de la boca se funde, no se corta", () =>
            {
                double last = -1.0;
                bool middle = false;
                for (double x = -0.8; x <= 0.8; x += 0.05)
                {
                    double o = s.OpenAt(at(x, 0.0, 1.0));
                    Comprobar.Expect(o, Comprobar.GreaterThanOrEqualTo(last - 1e-9), reason: $"x {D.S(x)}");
                    if (o > 0.15 && o < 0.85)
                    {
                        middle = true;
                    }
                    last = o;
                }
                Comprobar.Expect(middle, Comprobar.IsTrue);
            });
        });
        Comprobar.Group("Casa de piezas", () =>
        {
            // Un techo de 3 × 3 celdas sobre el viajero (como lo pisa la obra).
            const double c = 0.7;
            var walk = new WalkSurfaces(D.Build(new DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>(), l1_ =>
            {
                for (long i = -1; i <= 1; i++)
                {
                    for (long j = -1; j <= 1; j++)
                    {
                        l1_.Add((H: 0.0, Id: (i + 1) * 3 + j + 1, Shape: WalkShape.Slab, X: i * c, Yaw: 0.0, Z: j * c));
                    }
                }
            }));
            // Una losa a la altura de un piso alto: el techo de la planta baja.
            var upper = new WalkSurfaces(D.Build(new DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>(), l2_ =>
            {
                for (long i = -1; i <= 1; i++)
                {
                    for (long j = -1; j <= 1; j++)
                    {
                        l2_.Add((H: WalkSurfaces.Level, Id: (i + 1) * 3 + j + 1, Shape: WalkShape.Slab, X: i * c, Yaw: 0.0, Z: j * c));
                    }
                }
            }));
            double? roofs(Vector3 d)
            {
                (double H, double X, double Z) l = frame.ToLocal(d * radius);
                double? a = walk.FloorAt(l.X, l.Z, DartDouble.Infinity);
                double? b = upper.FloorAt(l.X, l.Z, DartDouble.Infinity);
                double? top = b ?? a;
                return (top is null) ? (double?)(null) : (double?)(frame.ToWorld(l.X, l.Z, top.Value).Length);
            }
            var s = new RainShelter();
            s.Build(at(0.0, 0.0, 0.3), roofs);
            double ceiling = WalkSurfaces.Level + WalkSurfaces.SlabTop;
            Comprobar.Test("adentro no llueve", () =>
            {
                foreach (double h in DartList<double>.Of(new double[] { 0.1, 0.35, ceiling - 0.2 }))
                {
                    foreach (var it3_ in DartList<(double, double)>.Of(new (double, double)[] { (0.0, 0.0), (0.5, -0.4), (-0.6, 0.6) }))
                    {
                        double x = it3_.Item1;
                        double z = it3_.Item2;
                        Comprobar.Expect(s.OpenAt(at(x, z, h)), Comprobar.LessThan(0.01), reason: $"{D.S(x)} {D.S(z)} {D.S(h)}");
                    }
                }
            });
            Comprobar.Test("encima del techo y afuera, sí", () =>
            {
                Comprobar.Expect(s.OpenAt(at(0.2, 0.1, ceiling + 0.6)), Comprobar.GreaterThan(0.99));
                Comprobar.Expect(s.OpenAt(at(1.5 * c + 1.0, 0.0, 0.4)), Comprobar.GreaterThan(0.99));
            });
        });
        Comprobar.Test("sin techos, todo al aire", () =>
        {
            var s = new RainShelter();
            s.Build(at(0.0, 0.0, 0.0), (Vector3 _1) => null);
            Comprobar.Expect(s.OpenAt(at(0.5, 0.5, -0.5)), Comprobar.GreaterThan(0.99));
            Comprobar.Expect(s.OpenAt(at(-2.0, 3.0, 2.0)), Comprobar.GreaterThan(0.99));
        });
        Comprobar.Test("se arma de a filas y avisa al terminar", () =>
        {
            var s = new RainShelter();
            var cam = at(0.0, 0.0, 0.0);
            long done = 0;
            long steps = 0;
            while (done == 0)
            {
                steps++;
                if (s.Step(cam, (Vector3 _1) => null, rows: 6L))
                {
                    done++;
                }
            }
            Comprobar.Expect(steps, D.Ceil(((double)s.Cells / 6)));
            Comprobar.Expect(s.Version, 1L);
        });
        Comprobar.Test("un byte guarda el alto con ~3 cm", () =>
        {
            foreach (double h in DartList<double>.Of(new double[] { -3.5, -1.0, 0.0, 0.42, 2.7, 3.9 }))
            {
                Comprobar.Expect(RainShelter.Decode(RainShelter.Encode(h)), Comprobar.CloseTo(h, 0.02));
            }
            // Lo que pasa del rango queda en el borde (tapa toda la caja).
            Comprobar.Expect(RainShelter.Decode(RainShelter.Encode(40.0)), RainShelter.Range);
        });
    }
}
