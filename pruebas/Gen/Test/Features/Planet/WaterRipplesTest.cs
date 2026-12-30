// Traducido de test/features/planet/water_ripples_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class WaterRipplesTestLib
{

    public static void MainOf()
    {
        var sea = Vector3.Create(0.0, 12500.0, 0.0);
        Vector3 surface(Vector3 p)
        {
            return p.Normalized() * 12500.0;
        }
        Comprobar.Test("un toque hace un anillo que se abre y se apaga", () =>
        {
            var r = new WaterRipples();
            r.Advance(10.0);
            r.Touch(sea, 1.0);
            Comprobar.Expect(r.Active, Comprobar.HasLength(1L));
            // Al segundo, la onda está a ~1,1 u del centro, no en el centro.
            double peak(double t)
            {
                double best = 0.0;
                for (double x = 0.0; x < 3L; x += 0.02)
                {
                    best = (best > System.Math.Abs(r.Height(sea + Vector3.Create(x, 0.0, 0.0), t))) ? best : System.Math.Abs(r.Height(sea + Vector3.Create(x, 0.0, 0.0), t));
                }
                return best;
            }
            Comprobar.Expect(System.Math.Abs(r.Height(sea + Vector3.Create(WaterRipples.Speed, 0.0, 0.0), 11.0)), Comprobar.GreaterThan(System.Math.Abs(r.Height(sea + Vector3.Create(0.1, 0.0, 0.0), 11.0))));
            Comprobar.Expect(peak(10.5), Comprobar.GreaterThan(peak(12.0)));
            r.Advance(10L + WaterRipples.Life + 0.1);
            Comprobar.Expect(r.Active, Comprobar.IsEmpty);
        });
        Comprobar.Test("tocar en cada cuadro el mismo punto no llena la lista", () =>
        {
            var r = new WaterRipples();
            for (long k = 0; k < 4; k++)
            {
                r.Advance((double)k / 60);
                r.Touch(sea, 0.5);
            }
            Comprobar.Expect(r.Active, Comprobar.HasLength(1L));
        });
        Comprobar.Test("llena, reemplaza al más apagado y no pasa del tope", () =>
        {
            var r = new WaterRipples();
            for (long k = 0; k < 60; k++)
            {
                r.Advance(k * 0.05);
                r.Touch(sea + Vector3.Create((double)k, 0.0, 0.0), 0.5);
            }
            Comprobar.Expect(r.Active.Length, WaterRipples.Capacity);
            // El más nuevo está.
            Comprobar.Expect(r.Active.Any((WaterRipple x) => x.Center.X == 59), Comprobar.IsTrue);
        });
        Comprobar.Test("para el shader: vacíos con edad −1 y gotas con +2", () =>
        {
            var r = new WaterRipples();
            r.Advance(1.0);
            r.Touch(sea, 0.4, splash: true);
            var rings = DartList<Vector4>.Generate(WaterRipples.Capacity, (long _1) => new Vector4(default(Vector4.CtorZero)));
            var str = DartList<double>.Filled(WaterRipples.Capacity, 0.0);
            r.Pack(1.5, rings, str);
            Comprobar.Expect(rings[0].W, Comprobar.CloseTo(0.5, 1e-9));
            Comprobar.Expect(str[0], Comprobar.CloseTo(2.4, 1e-9));
            Comprobar.Expect(rings[1].W, -1L);
        });
        Comprobar.Group("estela", () =>
        {
            Comprobar.Test("nadar deja una fila de toques (la V)", () =>
            {
                var r = new WaterRipples();
                var e = new WakeEmitter();
                var p = sea.Clone();
                for (long k = 0; k < 120; k++)
                {
                    r.Advance((double)k / 60);
                    p = p + Vector3.Create(0.05, 0.0, 0.0);
                    // 3 u/s
                    e.Step((double)1L / 60L, p, -0.1, true, r, surface: surface);
                }
                Comprobar.Expect(r.Active.Length, Comprobar.GreaterThan(5L));
                Comprobar.Expect(r.Active.Every((WaterRipple x) => !x.Splash), Comprobar.IsTrue);
            });
            Comprobar.Test("caer al agua salpica con gotas", () =>
            {
                var r = new WaterRipples();
                var e = new WakeEmitter();
                e.Step((double)1L / 60L, sea + Vector3.Create(0.0, 1.0, 0.0), 1.0, false, r, surface: surface);
                r.Advance((double)1L / 60L);
                e.Step((double)1L / 60L, sea + Vector3.Create(0.0, 0.9, 0.0), -0.1, true, r, surface: surface);
                Comprobar.Expect(((WaterRipple)(object)r.Active.Single).Splash, Comprobar.IsTrue);
            });
            Comprobar.Test("volando bajo y rápido, rocío; alto, nada", () =>
            {
                foreach (var it1_ in DartList<(double, bool)>.Of(new (double, bool)[] { (0.6, true), (8.0, false) }))
                {
                    double h = it1_.Item1;
                    bool expectSome = it1_.Item2;
                    var r = new WaterRipples();
                    var e = new WakeEmitter();
                    var p = sea + Vector3.Create(0.0, h, 0.0);
                    for (long k = 0; k < 60; k++)
                    {
                        r.Advance((double)k / 60);
                        p = p + Vector3.Create(0.3, 0.0, 0.0);
                        // 18 u/s
                        e.Step((double)1L / 60L, p, h, false, r, surface: surface, size: 2.0);
                    }
                    Comprobar.Expect(r.Active.IsNotEmpty, expectSome, reason: $"alto {D.S(h)}");
                    if (expectSome)
                    {
                        Comprobar.Expect(r.Active.Any((WaterRipple x) => x.Splash), Comprobar.IsTrue);
                    }
                }
            });
        });
    }
}
